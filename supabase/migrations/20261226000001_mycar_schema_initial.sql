create extension if not exists btree_gist with schema extensions;
create schema if not exists private;
revoke all on schema private from public;
grant usage on schema private to authenticated;

create table public.gerants (
  user_id uuid primary key references auth.users(id) on delete cascade,
  created_at timestamptz not null default now()
);
create table private.installation (id boolean primary key default true check (id), code_hash text not null);
create table private.inscriptions (ip text not null, le timestamptz not null default now());
create index on private.inscriptions (ip, le);
alter table private.installation enable row level security;
alter table private.inscriptions enable row level security;

create function private.est_gerant() returns boolean language sql stable security definer set search_path = '' as
$$ select exists (select 1 from public.gerants g where g.user_id = (select auth.uid())) $$;
revoke execute on function private.est_gerant() from public;
grant execute on function private.est_gerant() to authenticated;

create function private.nb_jours(d timestamptz, f timestamptz) returns integer language sql immutable set search_path = '' as
$$ select greatest(1, ceil(extract(epoch from (f - d)) / 86400.0))::integer $$;
grant execute on function private.nb_jours(timestamptz, timestamptz) to authenticated;

create table public.voitures (
  id uuid primary key default gen_random_uuid(),
  marque text not null check (length(marque) between 1 and 40),
  modele text not null check (length(modele) between 1 and 40),
  annee integer check (annee between 1980 and 2100),
  immatriculation text not null unique check (length(immatriculation) between 3 and 20),
  carburant text not null default 'Essence',
  boite text not null default 'Manuelle',
  places integer not null default 5 check (places between 1 and 60),
  forme text not null default 'citadine' check (forme in ('citadine','berline','suv')),
  couleur text not null default '#2463D1' check (couleur ~ '^#[0-9A-Fa-f]{6}$'),
  prix_jour integer not null check (prix_jour > 0),
  caution integer not null default 0 check (caution >= 0),
  km integer not null default 0 check (km >= 0),
  vidange_dernier_km integer not null default 0 check (vidange_dernier_km >= 0),
  vidange_intervalle integer not null default 10000 check (vidange_intervalle between 1000 and 60000),
  en_entretien boolean not null default false,
  publiee boolean not null default true,
  archivee boolean not null default false,
  created_at timestamptz not null default now()
);
create table public.photos_voiture (
  id uuid primary key default gen_random_uuid(),
  voiture_id uuid not null references public.voitures(id) on delete cascade,
  chemin text not null,
  position integer not null default 0,
  created_at timestamptz not null default now()
);
create index on public.photos_voiture (voiture_id, position);

create table public.profils (
  user_id uuid primary key references auth.users(id) on delete cascade,
  nom text not null default '' check (length(nom) <= 80),
  telephone text not null default '' check (length(telephone) <= 20),
  date_naissance date,
  adresse text not null default '' check (length(adresse) <= 160),
  permis_numero text not null default '' check (length(permis_numero) <= 40),
  permis_date date,
  permis_recto text, permis_verso text, piece_identite text,
  updated_at timestamptz not null default now()
);
create table public.clients (
  id uuid primary key default gen_random_uuid(),
  user_id uuid unique references auth.users(id) on delete set null,
  nom text not null check (length(nom) between 1 and 80),
  telephone text not null default '',
  date_naissance date,
  adresse text not null default '',
  permis_numero text not null default '',
  permis_date date,
  permis_recto text, permis_verso text, piece_identite text,
  created_at timestamptz not null default now()
);
create index on public.clients (telephone);

create table public.locations (
  id uuid primary key default gen_random_uuid(),
  voiture_id uuid not null references public.voitures(id) on delete restrict,
  client_id uuid not null references public.clients(id) on delete restrict,
  statut text not null default 'en_cours' check (statut in ('reservee','en_cours','terminee','annulee')),
  debut timestamptz not null,
  fin_prevue timestamptz not null,
  fin_reelle timestamptz,
  prix_jour integer not null check (prix_jour > 0),
  total integer not null check (total >= 0),
  paye integer not null default 0 check (paye >= 0),
  caution integer not null default 0 check (caution >= 0),
  km_depart integer check (km_depart >= 0),
  km_retour integer check (km_retour >= km_depart),
  carburant_depart text, carburant_retour text,
  remarques_depart text not null default '', remarques_retour text not null default '',
  created_at timestamptz not null default now(),
  check (fin_prevue > debut),
  constraint voiture_deja_louee exclude using gist (voiture_id with =, tstzrange(debut, fin_prevue) with &&) where (statut in ('reservee','en_cours'))
);
create index on public.locations (client_id);
create index on public.locations (voiture_id, debut desc);

create table public.demandes (
  id uuid primary key default gen_random_uuid(),
  type text not null check (type in ('location','renouvellement')),
  user_id uuid not null references auth.users(id) on delete cascade,
  voiture_id uuid not null references public.voitures(id) on delete cascade,
  location_id uuid references public.locations(id) on delete set null,
  debut timestamptz not null,
  fin timestamptz not null check (fin > debut),
  jours integer not null check (jours > 0),
  total integer not null check (total >= 0),
  statut text not null default 'en_attente' check (statut in ('en_attente','acceptee','refusee','annulee')),
  reponse text not null default '',
  created_at timestamptz not null default now(),
  traitee_le timestamptz
);
create index on public.demandes (user_id, created_at desc);
create index on public.demandes (voiture_id);
create index on public.demandes (location_id);
create index on public.demandes (statut) where statut = 'en_attente';

create table public.vidanges (
  id uuid primary key default gen_random_uuid(),
  voiture_id uuid not null references public.voitures(id) on delete cascade,
  km integer not null check (km >= 0),
  cout integer check (cout >= 0),
  fait_le date not null default current_date
);
create index on public.vidanges (voiture_id, km desc);

do $$ declare t text; begin
  foreach t in array array['gerants','voitures','photos_voiture','profils','clients','locations','demandes','vidanges'] loop
    execute format('alter table public.%I enable row level security', t);
    execute format('revoke all on public.%I from anon, authenticated', t);
  end loop;
  foreach t in array array['voitures','photos_voiture','clients','locations','vidanges'] loop
    execute format('grant select, insert, update, delete on public.%I to authenticated', t);
    execute format('create policy gerant_tout on public.%I for all to authenticated using ((select private.est_gerant())) with check ((select private.est_gerant()))', t);
  end loop;
end $$;
grant select on public.gerants to authenticated;
create policy voir_son_role on public.gerants for select to authenticated using (user_id = (select auth.uid()));

grant select, insert, update on public.profils to authenticated;
create policy profil_lire on public.profils for select to authenticated using (user_id = (select auth.uid()) or (select private.est_gerant()));
create policy profil_creer on public.profils for insert to authenticated with check (user_id = (select auth.uid()));
create policy profil_modifier on public.profils for update to authenticated using (user_id = (select auth.uid())) with check (user_id = (select auth.uid()));

grant select, update on public.demandes to authenticated;
create policy demande_lire on public.demandes for select to authenticated using (user_id = (select auth.uid()) or (select private.est_gerant()));
create policy demande_traiter on public.demandes for update to authenticated using ((select private.est_gerant())) with check ((select private.est_gerant()));

insert into storage.buckets (id, name, public, file_size_limit, allowed_mime_types) values
 ('voitures','voitures',true,10485760,array['image/jpeg','image/png','image/webp']),
 ('documents','documents',false,10485760,array['image/jpeg','image/png','image/webp']);
create policy mycar_voitures_gerant on storage.objects for all to authenticated
  using (bucket_id = 'voitures' and (select private.est_gerant())) with check (bucket_id = 'voitures' and (select private.est_gerant()));
create policy mycar_documents_gerant on storage.objects for all to authenticated
  using (bucket_id = 'documents' and (select private.est_gerant())) with check (bucket_id = 'documents' and (select private.est_gerant()));
create policy mycar_documents_lire on storage.objects for select to authenticated
  using (bucket_id = 'documents' and (storage.foldername(name))[1] = (select auth.uid())::text);
create policy mycar_documents_ajouter on storage.objects for insert to authenticated
  with check (bucket_id = 'documents' and (storage.foldername(name))[1] = (select auth.uid())::text);
create policy mycar_documents_remplacer on storage.objects for update to authenticated
  using (bucket_id = 'documents' and (storage.foldername(name))[1] = (select auth.uid())::text)
  with check (bucket_id = 'documents' and (storage.foldername(name))[1] = (select auth.uid())::text);

revoke execute on function public.rls_auto_enable() from public, anon, authenticated;

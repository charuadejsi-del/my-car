-- ===== Propriétaire, sociétés, clés =====
create table public.proprietaires (user_id uuid primary key references auth.users(id) on delete cascade);
create table public.societes (
  id uuid primary key default gen_random_uuid(),
  code text not null unique,
  nom text not null check (length(nom) between 1 and 80),
  gerant_nom text not null check (length(gerant_nom) between 1 and 80),
  telephone text not null, email text not null,
  type text not null check (type in ('demo','abonnement')),
  fin timestamptz not null,
  bloquee boolean not null default false,
  derniere_activite timestamptz,
  created_at timestamptz not null default now()
);
create table public.cles (
  id uuid primary key default gen_random_uuid(),
  code text not null unique,
  type text not null check (type in ('demo','abonnement')),
  jours integer not null check (jours between 1 and 3660),
  note text not null default '' check (length(note) <= 120),
  societe_id uuid references public.societes(id) on delete set null,
  utilisee_le timestamptz, annulee boolean not null default false,
  creee_le timestamptz not null default now()
);
create index on public.cles (societe_id);
create table public.prolongations (
  id uuid primary key default gen_random_uuid(),
  societe_id uuid not null references public.societes(id) on delete cascade,
  type text not null, jours integer not null, origine text not null, le timestamptz not null default now()
);
create index on public.prolongations (societe_id, le desc);

alter table public.gerants add column societe_id uuid not null references public.societes(id) on delete cascade;
create index on public.gerants (societe_id);

create function private.ma_societe() returns uuid language sql stable security definer set search_path = '' as
$$ select g.societe_id from public.gerants g join public.societes s on s.id = g.societe_id where g.user_id = (select auth.uid()) and not s.bloquee $$;
create function private.est_proprietaire() returns boolean language sql stable security definer set search_path = '' as
$$ select exists (select 1 from public.proprietaires p where p.user_id = (select auth.uid())) $$;
create or replace function private.est_gerant() returns boolean language sql stable security definer set search_path = '' as $$ select private.ma_societe() is not null $$;
create function private.code_aleatoire(n integer) returns text language sql volatile set search_path = '' as
$$ select string_agg(substr('ABCDEFGHJKLMNPQRSTUVWXYZ23456789', (get_byte(b, i) % 32) + 1, 1), '') from (select extensions.gen_random_bytes(n) b) x, generate_series(0, n - 1) i $$;
create function private.norm_cle(t text) returns text language sql immutable set search_path = '' as
$$ select array_to_string(regexp_split_to_array(regexp_replace(upper(regexp_replace(coalesce(t, ''), '[^A-Za-z0-9]', '', 'g')), '(.{4})(?=.)', '\1-', 'g'), '\|'), '') $$;
revoke execute on function private.ma_societe(), private.est_proprietaire(), private.code_aleatoire(integer), private.norm_cle(text) from public;
grant execute on function private.ma_societe(), private.est_proprietaire() to authenticated;

-- ===== Chaque donnée appartient à une société =====
drop policy gerant_tout on public.voitures; drop policy gerant_tout on public.photos_voiture; drop policy gerant_tout on public.clients; drop policy gerant_tout on public.locations; drop policy gerant_tout on public.vidanges;
do $$ declare t text; begin
  foreach t in array array['voitures','photos_voiture','clients','locations','demandes','vidanges'] loop
    execute format('alter table public.%I add column societe_id uuid not null default private.ma_societe() references public.societes(id) on delete cascade', t);
  end loop;
end $$;
alter table public.voitures drop constraint voitures_immatriculation_key;
alter table public.voitures add constraint voitures_immatriculation_key unique (societe_id, immatriculation), add constraint voitures_societe_id_id_key unique (societe_id, id);
alter table public.clients drop constraint clients_user_id_key;
alter table public.clients add constraint clients_societe_user_key unique (societe_id, user_id), add constraint clients_societe_id_id_key unique (societe_id, id);
create index on public.clients (user_id);
alter table public.locations add constraint locations_societe_id_id_key unique (societe_id, id);
-- Clés étrangères composées : impossible de relier la voiture d'une société au client d'une autre.
alter table public.photos_voiture drop constraint photos_voiture_voiture_id_fkey, add constraint photos_voiture_voiture_id_fkey foreign key (societe_id, voiture_id) references public.voitures (societe_id, id) on delete cascade;
alter table public.vidanges drop constraint vidanges_voiture_id_fkey, add constraint vidanges_voiture_id_fkey foreign key (societe_id, voiture_id) references public.voitures (societe_id, id) on delete cascade;
alter table public.locations drop constraint locations_voiture_id_fkey, drop constraint locations_client_id_fkey,
  add constraint locations_voiture_id_fkey foreign key (societe_id, voiture_id) references public.voitures (societe_id, id),
  add constraint locations_client_id_fkey foreign key (societe_id, client_id) references public.clients (societe_id, id);
alter table public.demandes drop constraint demandes_voiture_id_fkey, drop constraint demandes_location_id_fkey,
  add constraint demandes_voiture_id_fkey foreign key (societe_id, voiture_id) references public.voitures (societe_id, id) on delete cascade,
  add constraint demandes_location_id_fkey foreign key (societe_id, location_id) references public.locations (societe_id, id) on delete set null (location_id);
create index on public.photos_voiture (societe_id, voiture_id); create index on public.vidanges (societe_id, voiture_id);
create index on public.locations (societe_id, voiture_id); create index on public.locations (societe_id, client_id);
create index on public.demandes (societe_id, voiture_id); create index on public.demandes (societe_id, location_id);

do $$ declare t text; begin
  foreach t in array array['voitures','photos_voiture','clients','locations','vidanges'] loop
    execute format('create policy societe_tout on public.%I for all to authenticated using (societe_id = (select private.ma_societe())) with check (societe_id = (select private.ma_societe()))', t);
  end loop;
  foreach t in array array['proprietaires','societes','cles','prolongations'] loop
    execute format('alter table public.%I enable row level security', t); execute format('revoke all on public.%I from anon, authenticated', t); execute format('grant select on public.%I to authenticated', t);
  end loop;
end $$;
create policy proprietaire_soi on public.proprietaires for select to authenticated using (user_id = (select auth.uid()));
create policy societe_voir on public.societes for select to authenticated using ((select private.est_proprietaire()) or id in (select g.societe_id from public.gerants g where g.user_id = (select auth.uid())));
create policy cle_voir on public.cles for select to authenticated using ((select private.est_proprietaire()));
create policy prolongation_voir on public.prolongations for select to authenticated using ((select private.est_proprietaire()));

drop policy demande_lire on public.demandes; drop policy demande_traiter on public.demandes;
create policy demande_lire on public.demandes for select to authenticated using (user_id = (select auth.uid()) or societe_id = (select private.ma_societe()));
create policy demande_traiter on public.demandes for update to authenticated using (societe_id = (select private.ma_societe())) with check (societe_id = (select private.ma_societe()));
-- Une agence ne voit que les clients qui lui ont fait une demande.
drop policy profil_lire on public.profils;
create policy profil_lire on public.profils for select to authenticated using (user_id = (select auth.uid()) or user_id in (select d.user_id from public.demandes d where d.societe_id = (select private.ma_societe())));

drop policy mycar_voitures_gerant on storage.objects; drop policy mycar_documents_gerant on storage.objects;
create policy mycar_voitures_societe on storage.objects for all to authenticated
  using (bucket_id = 'voitures' and (storage.foldername(name))[1] = (select private.ma_societe())::text) with check (bucket_id = 'voitures' and (storage.foldername(name))[1] = (select private.ma_societe())::text);
create policy mycar_documents_societe on storage.objects for all to authenticated
  using (bucket_id = 'documents' and (storage.foldername(name))[1] = (select private.ma_societe())::text) with check (bucket_id = 'documents' and (storage.foldername(name))[1] = (select private.ma_societe())::text);
create policy mycar_documents_clients on storage.objects for select to authenticated
  using (bucket_id = 'documents' and (storage.foldername(name))[1] in (select d.user_id::text from public.demandes d where d.societe_id = (select private.ma_societe())));

-- ===== Abonnement terminé : plus de nouvelle voiture, location ou demande ; les retours restent possibles =====
create function private.exiger_abonnement() returns trigger language plpgsql security definer set search_path = '' as $$
begin
  if tg_table_name = 'locations' and tg_op = 'UPDATE' then
    if not (new.statut = 'en_cours' and old.statut is distinct from 'en_cours') then return new; end if;
  end if;
  if not exists (select 1 from public.societes s where s.id = new.societe_id and s.fin > now() and not s.bloquee) then
    raise exception '%', case when tg_table_name = 'demandes' then 'Cette agence ne prend pas de demande pour le moment' else 'Votre abonnement est terminé. Entrez une nouvelle clé pour continuer.' end;
  end if;
  return new;
end $$;
create trigger abonnement before insert on public.voitures for each row execute function private.exiger_abonnement();
create trigger abonnement before insert on public.demandes for each row execute function private.exiger_abonnement();
create trigger abonnement before insert or update of statut on public.locations for each row execute function private.exiger_abonnement();

-- ===== Application cliente : une seule agence =====
create function public.trouver_societe(p_code text) returns table (id uuid, code text, nom text, telephone text, ouverte boolean) language sql stable security definer set search_path = '' as
$$ select s.id, s.code, s.nom, s.telephone, s.fin > now() and not s.bloquee from public.societes s where s.code = upper(regexp_replace(coalesce(p_code, ''), '[^A-Za-z0-9]', '', 'g')) $$;
drop function public.voitures_libres(timestamptz, timestamptz);
create function public.voitures_libres(p_societe uuid, p_debut timestamptz, p_fin timestamptz)
returns table (id uuid, marque text, modele text, annee integer, carburant text, boite text, places integer, forme text, couleur text,
  prix_jour integer, caution integer, photos text[], jours integer, total integer, libre boolean, prochaine_reservation timestamptz, nouvelle boolean)
language plpgsql stable security definer set search_path = '' as $$
begin
  if p_debut is null or p_fin is null or p_fin <= p_debut then raise exception 'Choisissez une date de retour après la date de départ'; end if;
  return query
  select v.id, v.marque, v.modele, v.annee, v.carburant, v.boite, v.places, v.forme, v.couleur, v.prix_jour, v.caution,
    array(select p.chemin from public.photos_voiture p where p.voiture_id = v.id order by p.position, p.created_at),
    private.nb_jours(p_debut, p_fin), private.nb_jours(p_debut, p_fin) * v.prix_jour,
    not v.en_entretien and not exists (
      select 1 from public.locations l where l.voiture_id = v.id and l.statut in ('reservee','en_cours')
      and l.debut < p_fin and (case when l.statut = 'en_cours' then greatest(l.fin_prevue, now()) else l.fin_prevue end) > p_debut),
    (select min(l.debut) from public.locations l where l.voiture_id = v.id and l.statut = 'reservee' and l.debut >= p_debut),
    v.created_at > now() - interval '7 days'
  from public.voitures v join public.societes s on s.id = v.societe_id
  where v.societe_id = p_societe and v.publiee and not v.archivee and s.fin > now() and not s.bloquee
  order by v.prix_jour, v.marque;
end $$;

create or replace function public.demander_location(p_voiture uuid, p_debut timestamptz, p_fin timestamptz) returns uuid
language plpgsql security definer set search_path = '' as $$
declare u uuid := auth.uid(); v record; pr public.profils; r uuid; s uuid;
begin
  if u is null then raise exception 'Connectez-vous pour réserver'; end if;
  select * into pr from public.profils where user_id = u;
  if pr.user_id is null or pr.nom = '' or pr.telephone = '' or pr.permis_numero = '' then raise exception 'Complétez votre nom, votre téléphone et votre numéro de permis'; end if;
  if p_debut < now() - interval '1 hour' then raise exception 'La date de départ est déjà passée'; end if;
  if p_fin > p_debut + interval '60 days' then raise exception 'La durée maximale est de 60 jours'; end if;
  if (select count(*) from public.demandes d where d.user_id = u and d.statut = 'en_attente') >= 5 then raise exception 'Vous avez déjà 5 demandes en attente'; end if;
  if exists (select 1 from public.demandes d where d.user_id = u and d.voiture_id = p_voiture and d.statut = 'en_attente' and d.type = 'location') then raise exception 'Vous avez déjà une demande en attente pour cette voiture'; end if;
  select x.societe_id into s from public.voitures x where x.id = p_voiture;
  select * into v from public.voitures_libres(s, p_debut, p_fin) x where x.id = p_voiture;
  if v.id is null or not v.libre then raise exception 'Cette voiture n''est plus libre à ces dates'; end if;
  insert into public.demandes (societe_id, type, user_id, voiture_id, debut, fin, jours, total) values (s, 'location', u, p_voiture, p_debut, p_fin, v.jours, v.total) returning id into r;
  return r;
end $$;

drop function public.mes_locations();
create function public.mes_locations(p_societe uuid)
returns table (id uuid, statut text, debut timestamptz, fin_prevue timestamptz, prix_jour integer, total integer, paye integer,
  marque text, modele text, immatriculation text, forme text, couleur text, photos text[], prochaine_reservation timestamptz, renouvellement_en_attente boolean)
language sql stable security definer set search_path = '' as $$
  select l.id, l.statut, l.debut, l.fin_prevue, l.prix_jour, l.total, l.paye, v.marque, v.modele, v.immatriculation, v.forme, v.couleur,
    array(select p.chemin from public.photos_voiture p where p.voiture_id = v.id order by p.position, p.created_at),
    (select min(n.debut) from public.locations n where n.voiture_id = l.voiture_id and n.id <> l.id and n.statut in ('reservee','en_cours') and n.debut >= l.fin_prevue),
    exists (select 1 from public.demandes d where d.location_id = l.id and d.type = 'renouvellement' and d.statut = 'en_attente')
  from public.locations l join public.clients c on c.id = l.client_id join public.voitures v on v.id = l.voiture_id
  where c.user_id = auth.uid() and l.societe_id = p_societe and l.statut in ('reservee','en_cours') order by l.debut;
$$;
create or replace function public.demander_renouvellement(p_location uuid, p_jours integer) returns uuid
language plpgsql security definer set search_path = '' as $$
declare m record; f timestamptz; r uuid; s uuid;
begin
  if p_jours is null or p_jours not between 1 and 60 then raise exception 'Choisissez entre 1 et 60 jours'; end if;
  select l.societe_id into s from public.locations l where l.id = p_location;
  select * into m from public.mes_locations(s) x where x.id = p_location;
  if m.id is null then raise exception 'Location introuvable'; end if;
  if m.renouvellement_en_attente then raise exception 'Vous avez déjà une demande de renouvellement en attente'; end if;
  f := m.fin_prevue + make_interval(days => p_jours);
  if m.prochaine_reservation is not null and m.prochaine_reservation < f then raise exception 'La voiture est déjà réservée après votre location'; end if;
  insert into public.demandes (societe_id, type, user_id, voiture_id, location_id, debut, fin, jours, total)
  select s, 'renouvellement', auth.uid(), l.voiture_id, l.id, l.fin_prevue, f, p_jours, p_jours * l.prix_jour from public.locations l where l.id = p_location returning id into r;
  return r;
end $$;

create or replace function public.accepter_demande(p_id uuid) returns void language plpgsql set search_path = '' as $$
declare d public.demandes; c uuid; r uuid; pr public.profils; v public.voitures;
begin
  if (select private.ma_societe()) is null then raise exception 'Accès réservé à l''agence'; end if;
  select * into d from public.demandes where id = p_id and statut = 'en_attente' and societe_id = (select private.ma_societe()) for update;
  if d.id is null then raise exception 'Cette demande a déjà été traitée'; end if;
  if d.type = 'location' then
    select * into v from public.voitures where id = d.voiture_id;
    select * into pr from public.profils where user_id = d.user_id;
    insert into public.clients (user_id, nom, telephone, date_naissance, adresse, permis_numero, permis_date, permis_recto, permis_verso, piece_identite)
    values (d.user_id, pr.nom, regexp_replace(pr.telephone, '\D', '', 'g'), pr.date_naissance, pr.adresse, pr.permis_numero, pr.permis_date, pr.permis_recto, pr.permis_verso, pr.piece_identite)
    on conflict (societe_id, user_id) do update set nom = excluded.nom, telephone = excluded.telephone, date_naissance = excluded.date_naissance, adresse = excluded.adresse,
      permis_numero = excluded.permis_numero, permis_date = excluded.permis_date, permis_recto = excluded.permis_recto, permis_verso = excluded.permis_verso, piece_identite = excluded.piece_identite
    returning id into c;
    insert into public.locations (voiture_id, client_id, statut, debut, fin_prevue, prix_jour, total, caution)
    values (d.voiture_id, c, 'reservee', d.debut, d.fin, greatest(1, d.total / d.jours), d.total, v.caution) returning id into r;
    update public.demandes set statut = 'acceptee', location_id = r, traitee_le = now() where id = d.id;
  else
    update public.locations set fin_prevue = d.fin, total = total + d.total where id = d.location_id and statut in ('reservee','en_cours') and fin_prevue = d.debut;
    if not found then raise exception 'La location a changé depuis cette demande, refusez-la'; end if;
    update public.demandes set statut = 'acceptee', traitee_le = now() where id = d.id;
  end if;
exception when exclusion_violation then raise exception 'La voiture n''est plus libre à ces dates';
end $$;

-- ===== Logiciel de l'agence : abonnement =====
create function public.mon_abonnement() returns table (id uuid, code text, nom text, gerant_nom text, type text, fin timestamptz, bloquee boolean, actif boolean) language plpgsql security definer set search_path = '' as $$
declare s uuid;
begin
  select g.societe_id into s from public.gerants g where g.user_id = auth.uid();
  update public.societes x set derniere_activite = now() where x.id = s and (x.derniere_activite is null or x.derniere_activite < now() - interval '10 minutes');
  return query select x.id, x.code, x.nom, x.gerant_nom, x.type, x.fin, x.bloquee, x.fin > now() and not x.bloquee from public.societes x where x.id = s;
end $$;
create function private.prolonger(p_societe uuid, p_type text, p_jours integer, p_origine text) returns timestamptz language plpgsql security definer set search_path = '' as $$
declare f timestamptz;
begin
  update public.societes set fin = greatest(fin, now()) + make_interval(days => p_jours), type = p_type where id = p_societe returning fin into f;
  insert into public.prolongations (societe_id, type, jours, origine) values (p_societe, p_type, p_jours, p_origine);
  return f;
end $$;
revoke execute on function private.prolonger(uuid, text, integer, text) from public;
create function public.utiliser_cle(p_cle text) returns timestamptz language plpgsql security definer set search_path = '' as $$
declare s uuid := private.ma_societe(); k public.cles;
begin
  if s is null then raise exception 'Votre accès est bloqué. Contactez le fournisseur du logiciel.'; end if;
  select * into k from public.cles where code = private.norm_cle(p_cle) and utilisee_le is null and not annulee for update;
  if k.id is null then raise exception 'Clé incorrecte ou déjà utilisée'; end if;
  update public.cles set utilisee_le = now(), societe_id = s where id = k.id;
  return private.prolonger(s, k.type, k.jours, 'cle');
end $$;

-- ===== Application du propriétaire =====
create function public.creer_cle(p_type text, p_jours integer, p_note text) returns public.cles language plpgsql security definer set search_path = '' as $$
declare k public.cles;
begin
  if not private.est_proprietaire() then raise exception 'Accès réservé au propriétaire'; end if;
  insert into public.cles (code, type, jours, note) values (private.norm_cle(private.code_aleatoire(16)), p_type, p_jours, left(coalesce(trim(p_note), ''), 120)) returning * into k;
  return k;
end $$;
create function public.annuler_cle(p_id uuid) returns void language plpgsql security definer set search_path = '' as $$
begin
  if not private.est_proprietaire() then raise exception 'Accès réservé au propriétaire'; end if;
  update public.cles set annulee = true where id = p_id and utilisee_le is null;
  if not found then raise exception 'Cette clé est déjà utilisée'; end if;
end $$;
create function public.prolonger_societe(p_id uuid, p_type text, p_jours integer) returns timestamptz language plpgsql security definer set search_path = '' as $$
begin
  if not private.est_proprietaire() then raise exception 'Accès réservé au propriétaire'; end if;
  if p_jours is null or p_jours not between 1 and 3660 or p_type not in ('demo','abonnement') then raise exception 'Durée incorrecte'; end if;
  if not exists (select 1 from public.societes where id = p_id) then raise exception 'Société introuvable'; end if;
  return private.prolonger(p_id, p_type, p_jours, 'proprietaire');
end $$;
create function public.arreter_abonnement(p_id uuid) returns void language plpgsql security definer set search_path = '' as $$
begin
  if not private.est_proprietaire() then raise exception 'Accès réservé au propriétaire'; end if;
  update public.societes set fin = now() where id = p_id and fin > now();
  if not found then raise exception 'Cet abonnement est déjà terminé'; end if;
  insert into public.prolongations (societe_id, type, jours, origine) values (p_id, 'arret', 0, 'proprietaire');
end $$;
create function public.bloquer_societe(p_id uuid, p_bloquee boolean) returns void language plpgsql security definer set search_path = '' as $$
begin
  if not private.est_proprietaire() then raise exception 'Accès réservé au propriétaire'; end if;
  update public.societes set bloquee = p_bloquee where id = p_id;
  if not found then raise exception 'Société introuvable'; end if;
end $$;
create function public.tableau_societes() returns table (id uuid, code text, nom text, gerant_nom text, telephone text, email text, type text, fin timestamptz, bloquee boolean, derniere_activite timestamptz, created_at timestamptz, voitures bigint, en_cours bigint)
language plpgsql stable security definer set search_path = '' as $$
begin
  if not private.est_proprietaire() then raise exception 'Accès réservé au propriétaire'; end if;
  return query select s.id, s.code, s.nom, s.gerant_nom, s.telephone, s.email, s.type, s.fin, s.bloquee, s.derniere_activite, s.created_at,
    (select count(*) from public.voitures v where v.societe_id = s.id and not v.archivee), (select count(*) from public.locations l where l.societe_id = s.id and l.statut = 'en_cours')
  from public.societes s order by s.fin;
end $$;

-- ===== Activation, appelée uniquement par la fonction serveur « compte » =====
drop function public.installer_gerant(uuid, text); drop function public.verifier_code_gerant(text); drop table private.installation;
create function public.verifier_cle(p_cle text) returns table (type text, jours integer) language sql stable security definer set search_path = '' as
$$ select k.type, k.jours from public.cles k where k.code = private.norm_cle(p_cle) and k.utilisee_le is null and not k.annulee $$;
create function public.activer_societe(p_user uuid, p_cle text, p_nom text, p_societe text, p_telephone text, p_email text) returns boolean language plpgsql security definer set search_path = '' as $$
declare k public.cles; s uuid;
begin
  select * into k from public.cles where code = private.norm_cle(p_cle) and utilisee_le is null and not annulee for update;
  if k.id is null then return false; end if;
  insert into public.societes (code, nom, gerant_nom, telephone, email, type, fin) values (private.code_aleatoire(6), p_societe, p_nom, p_telephone, p_email, k.type, now() + make_interval(days => k.jours)) returning id into s;
  insert into public.gerants (user_id, societe_id) values (p_user, s);
  update public.cles set utilisee_le = now(), societe_id = s where id = k.id;
  insert into public.prolongations (societe_id, type, jours, origine) values (s, k.type, k.jours, 'cle');
  return true;
end $$;
create or replace function public.limiter_inscription(p_ip text) returns boolean language plpgsql security definer set search_path = '' as $$
begin
  delete from private.inscriptions where le < now() - interval '1 hour';
  insert into private.inscriptions (ip) values (p_ip);
  return (select count(*) from private.inscriptions where ip = p_ip) <= 30;
end $$;

do $$ declare f text; begin
  foreach f in array array['trouver_societe(text)','voitures_libres(uuid,timestamptz,timestamptz)'] loop
    execute 'revoke execute on function public.' || f || ' from public'; execute 'grant execute on function public.' || f || ' to anon, authenticated';
  end loop;
  foreach f in array array['mes_locations(uuid)','mon_abonnement()','utiliser_cle(text)','creer_cle(text,integer,text)','annuler_cle(uuid)','prolonger_societe(uuid,text,integer)','arreter_abonnement(uuid)','bloquer_societe(uuid,boolean)','tableau_societes()'] loop
    execute 'revoke execute on function public.' || f || ' from public, anon'; execute 'grant execute on function public.' || f || ' to authenticated';
  end loop;
  foreach f in array array['verifier_cle(text)','activer_societe(uuid,text,text,text,text,text)'] loop
    execute 'revoke execute on function public.' || f || ' from public, anon, authenticated'; execute 'grant execute on function public.' || f || ' to service_role';
  end loop;
end $$;

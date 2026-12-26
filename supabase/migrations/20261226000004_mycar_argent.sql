-- ===== Argent de la société : paiements datés et dépenses =====
create table public.paiements (
  id uuid primary key default gen_random_uuid(),
  societe_id uuid not null default private.ma_societe() references public.societes(id) on delete cascade,
  location_id uuid not null,
  montant integer not null check (montant <> 0),
  recu_le timestamptz not null default now(),
  constraint paiements_location_id_fkey foreign key (societe_id, location_id) references public.locations (societe_id, id) on delete cascade
);
create index on public.paiements (societe_id, recu_le desc);
create index on public.paiements (societe_id, location_id);

create table public.depenses (
  id uuid primary key default gen_random_uuid(),
  societe_id uuid not null default private.ma_societe() references public.societes(id) on delete cascade,
  categorie text not null check (categorie in ('pieces','reparation','vidange','carburant','lavage','assurance','loyer','salaires','materiel','impots','autre')),
  montant integer not null check (montant > 0),
  fait_le date not null default current_date check (fait_le between date '2000-01-01' and date '2100-12-31'),
  note text not null default '' check (length(note) <= 200),
  voiture_id uuid,
  facture text check (length(facture) <= 200),
  vidange_id uuid unique references public.vidanges(id) on delete cascade,
  created_at timestamptz not null default now(),
  constraint depenses_voiture_id_fkey foreign key (societe_id, voiture_id) references public.voitures (societe_id, id) on delete set null (voiture_id)
);
create index on public.depenses (societe_id, fait_le desc);
create index on public.depenses (societe_id, voiture_id);

alter table public.paiements enable row level security;
alter table public.depenses enable row level security;
revoke all on public.paiements, public.depenses from anon, authenticated;
-- Les paiements sont écrits par le serveur ; la société les lit seulement.
grant select on public.paiements to authenticated;
create policy societe_lire on public.paiements for select to authenticated using (societe_id = (select private.ma_societe()));
grant select, delete on public.depenses to authenticated;
grant insert (categorie, montant, fait_le, note, voiture_id, facture), update (categorie, montant, fait_le, note, voiture_id, facture) on public.depenses to authenticated;
create policy societe_tout on public.depenses for all to authenticated using (societe_id = (select private.ma_societe())) with check (societe_id = (select private.ma_societe()));
create trigger abonnement before insert on public.depenses for each row when (new.vidange_id is null) execute function private.exiger_abonnement();

-- Chaque changement de « payé » laisse un paiement daté. La somme des paiements est toujours égale à locations.paye.
create function private.noter_paiement() returns trigger language plpgsql security definer set search_path = '' as $$
declare d integer;
begin
  select new.paye - coalesce(sum(p.montant), 0) into d from public.paiements p where p.societe_id = new.societe_id and p.location_id = new.id;
  if d <> 0 then insert into public.paiements (societe_id, location_id, montant) values (new.societe_id, new.id, d); end if;
  return null;
end $$;
-- Reprise des paiements déjà enregistrés : ils n'avaient pas de date, le début de la location est retenu.
insert into public.paiements (societe_id, location_id, montant, recu_le) select l.societe_id, l.id, l.paye, least(l.debut, now()) from public.locations l where l.paye > 0;
create trigger paiement after insert or update of paye on public.locations for each row execute function private.noter_paiement();

-- Le prix d'une vidange devient une dépense de la voiture.
create function private.noter_vidange() returns trigger language plpgsql security definer set search_path = '' as $$
begin
  if coalesce(new.cout, 0) = 0 then delete from public.depenses where vidange_id = new.id;
  else insert into public.depenses (societe_id, categorie, montant, fait_le, voiture_id, vidange_id) values (new.societe_id, 'vidange', new.cout, new.fait_le, new.voiture_id, new.id)
    on conflict (vidange_id) do update set montant = excluded.montant; end if;
  return null;
end $$;
insert into public.depenses (societe_id, categorie, montant, fait_le, voiture_id, vidange_id) select v.societe_id, 'vidange', v.cout, v.fait_le, v.voiture_id, v.id from public.vidanges v where v.cout > 0;
create trigger depense after insert or update of cout on public.vidanges for each row execute function private.noter_vidange();
revoke execute on function private.noter_paiement(), private.noter_vidange() from public;

create function public.encaisser(p_location uuid, p_montant integer) returns void language plpgsql set search_path = '' as $$
declare l public.locations;
begin
  if p_montant is null or p_montant <= 0 then raise exception 'Indiquez le montant reçu'; end if;
  select * into l from public.locations where id = p_location and statut <> 'annulee' for update;
  if l.id is null then raise exception 'Location introuvable'; end if;
  if p_montant > l.total - l.paye then raise exception 'Le client doit seulement % DA', greatest(0, l.total - l.paye); end if;
  update public.locations set paye = paye + p_montant where id = l.id;
end $$;

create function public.annuler_paiement(p_id uuid) returns void language plpgsql security definer set search_path = '' as $$
declare p public.paiements;
begin
  select * into p from public.paiements where id = p_id and societe_id = private.ma_societe();
  if p.id is null then raise exception 'Paiement introuvable'; end if;
  perform 1 from public.locations where id = p.location_id for update;
  delete from public.paiements where id = p.id;
  if not found then raise exception 'Paiement introuvable'; end if;
  update public.locations set paye = paye - p.montant where id = p.location_id and paye >= p.montant;
  if not found then raise exception 'Ce paiement a déjà été remboursé'; end if;
end $$;

-- Chiffres de la page « Argent ». p_debut inclus, p_fin exclu ; p_decalage : minutes entre l'heure UTC et l'heure du PC.
create function public.bilan(p_debut date, p_fin date, p_decalage integer) returns jsonb language sql stable set search_path = '' set jit = off as $$
with x as materialized (select ((now() at time zone 'UTC') + make_interval(mins => p_decalage))::date as auj, make_interval(mins => p_decalage) as dec),
p as materialized (
  select pa.montant, ((pa.recu_le at time zone 'UTC') + x.dec)::date as jour, l.voiture_id
  from x join public.paiements pa on pa.recu_le >= least(date_trunc('year', p_debut::timestamp), date_trunc('year', x.auj::timestamp) - interval '7 days') - interval '1 day' join public.locations l on l.id = pa.location_id),
d as materialized (select de.montant, de.fait_le as jour, de.categorie, de.voiture_id from public.depenses de where de.fait_le >= date_trunc('year', p_debut::timestamp)),
l as materialized (
  select lo.*, ((lo.debut at time zone 'UTC') + x.dec)::date as d,
    case when lo.statut = 'en_cours' then x.auj else greatest(((lo.debut at time zone 'UTC') + x.dec)::date, ((coalesce(lo.fin_reelle, lo.fin_prevue) at time zone 'UTC') + x.dec)::date - 1) end as f
  from x, public.locations lo where lo.statut <> 'annulee'),
-- Une location du 26 au 27 occupe un jour, le 26. Deux locations le même jour ne comptent qu'une fois.
j as (select l.voiture_id, count(distinct g) as loues from x, l, lateral generate_series(greatest(l.d, p_debut)::timestamp, least(l.f, p_fin - 1, x.auj)::timestamp, interval '1 day') g where l.statut <> 'reservee' group by 1),
pv as (select p.voiture_id, sum(p.montant) as t from p where p.jour >= p_debut and p.jour < p_fin group by 1),
dv as (select d.voiture_id, sum(d.montant) as t from d where d.jour >= p_debut and d.jour < p_fin and d.voiture_id is not null group by 1),
v as (
  select v.id, v.marque || ' ' || v.modele as nom, v.archivee, coalesce(pv.t, 0) as recu, coalesce(dv.t, 0) as depense, coalesce(j.loues, 0) as jours_loues,
    greatest(coalesce(j.loues, 0), case when v.archivee then 0 else least(p_fin - 1, x.auj) - greatest(p_debut, ((v.created_at at time zone 'UTC') + x.dec)::date) + 1 end) as jours_possibles
  from x, public.voitures v left join pv on pv.voiture_id = v.id left join dv on dv.voiture_id = v.id left join j on j.voiture_id = v.id
  where not v.archivee or pv.t is not null or dv.t is not null or j.loues is not null)
select jsonb_build_object(
  'aujourdhui', (select coalesce(sum(p.montant), 0) from p, x where p.jour = x.auj),
  'sept_jours', (select coalesce(sum(p.montant), 0) from p, x where p.jour between x.auj - 6 and x.auj),
  'ce_mois', (select coalesce(sum(p.montant), 0) from p, x where date_trunc('month', p.jour::timestamp) = date_trunc('month', x.auj::timestamp)),
  'cette_annee', (select coalesce(sum(p.montant), 0) from p, x where date_trunc('year', p.jour::timestamp) = date_trunc('year', x.auj::timestamp)),
  'recu', (select coalesce(sum(pv.t), 0) from pv),
  'depense', (select coalesce(sum(d.montant), 0) from d where d.jour >= p_debut and d.jour < p_fin),
  'a_recevoir', (select coalesce(sum(greatest(0, l.total - l.paye)), 0) from l where l.statut <> 'reservee'),
  'reservations', (select coalesce(sum(greatest(0, l.total - l.paye)), 0) from l where l.statut = 'reservee'),
  'cautions', (select coalesce(sum(l.caution), 0) from l where l.statut = 'en_cours'),
  'par_mois', (select jsonb_agg(jsonb_build_object('recu', (select coalesce(sum(p.montant), 0) from p where p.jour >= m and p.jour < m + interval '1 month'), 'depense', (select coalesce(sum(d.montant), 0) from d where d.jour >= m and d.jour < m + interval '1 month')) order by m)
    from generate_series(date_trunc('year', p_debut::timestamp), date_trunc('year', p_debut::timestamp) + interval '11 months', interval '1 month') m),
  'categories', (select coalesce(jsonb_agg(jsonb_build_object('categorie', c.categorie, 'montant', c.t) order by c.t desc), '[]') from (select d.categorie, sum(d.montant) as t from d where d.jour >= p_debut and d.jour < p_fin group by 1) c),
  'voitures', (select coalesce(jsonb_agg(to_jsonb(v) order by v.recu - v.depense desc, v.nom), '[]') from v),
  'dus', (select coalesce(jsonb_agg(to_jsonb(q) order by q.fin), '[]') from (
    select l.id as location_id, c.nom as client, c.telephone, vo.marque || ' ' || vo.modele as voiture, l.total, l.paye, l.statut, l.debut, coalesce(l.fin_reelle, l.fin_prevue) as fin
    from l join public.clients c on c.id = l.client_id join public.voitures vo on vo.id = l.voiture_id where l.statut <> 'reservee' and l.total > l.paye order by coalesce(l.fin_reelle, l.fin_prevue) limit 300) q));
$$;

revoke execute on function public.encaisser(uuid, integer), public.annuler_paiement(uuid), public.bilan(date, date, integer) from public, anon;
grant execute on function public.encaisser(uuid, integer), public.annuler_paiement(uuid), public.bilan(date, date, integer) to authenticated;

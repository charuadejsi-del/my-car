-- ===== Application cliente (security definer : ne renvoient que des champs publics) =====
create function public.voitures_libres(p_debut timestamptz, p_fin timestamptz)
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
  from public.voitures v where v.publiee and not v.archivee
  order by v.prix_jour, v.marque;
end $$;
revoke execute on function public.voitures_libres(timestamptz, timestamptz) from public;
grant execute on function public.voitures_libres(timestamptz, timestamptz) to anon, authenticated;

create function public.demander_location(p_voiture uuid, p_debut timestamptz, p_fin timestamptz) returns uuid
language plpgsql security definer set search_path = '' as $$
declare u uuid := auth.uid(); v record; pr public.profils; r uuid;
begin
  if u is null then raise exception 'Connectez-vous pour réserver'; end if;
  select * into pr from public.profils where user_id = u;
  if pr.user_id is null or pr.nom = '' or pr.telephone = '' or pr.permis_numero = '' then raise exception 'Complétez votre nom, votre téléphone et votre numéro de permis'; end if;
  if p_debut < now() - interval '1 hour' then raise exception 'La date de départ est déjà passée'; end if;
  if p_fin > p_debut + interval '60 days' then raise exception 'La durée maximale est de 60 jours'; end if;
  if (select count(*) from public.demandes d where d.user_id = u and d.statut = 'en_attente') >= 5 then raise exception 'Vous avez déjà 5 demandes en attente'; end if;
  if exists (select 1 from public.demandes d where d.user_id = u and d.voiture_id = p_voiture and d.statut = 'en_attente' and d.type = 'location') then raise exception 'Vous avez déjà une demande en attente pour cette voiture'; end if;
  select * into v from public.voitures_libres(p_debut, p_fin) x where x.id = p_voiture;
  if v.id is null or not v.libre then raise exception 'Cette voiture n''est plus libre à ces dates'; end if;
  insert into public.demandes (type, user_id, voiture_id, debut, fin, jours, total)
  values ('location', u, p_voiture, p_debut, p_fin, v.jours, v.total) returning id into r;
  return r;
end $$;

create function public.mes_locations()
returns table (id uuid, statut text, debut timestamptz, fin_prevue timestamptz, prix_jour integer, total integer, paye integer,
  marque text, modele text, immatriculation text, forme text, couleur text, photos text[], prochaine_reservation timestamptz, renouvellement_en_attente boolean)
language sql stable security definer set search_path = '' as $$
  select l.id, l.statut, l.debut, l.fin_prevue, l.prix_jour, l.total, l.paye, v.marque, v.modele, v.immatriculation, v.forme, v.couleur,
    array(select p.chemin from public.photos_voiture p where p.voiture_id = v.id order by p.position, p.created_at),
    (select min(n.debut) from public.locations n where n.voiture_id = l.voiture_id and n.id <> l.id and n.statut in ('reservee','en_cours') and n.debut >= l.fin_prevue),
    exists (select 1 from public.demandes d where d.location_id = l.id and d.type = 'renouvellement' and d.statut = 'en_attente')
  from public.locations l join public.clients c on c.id = l.client_id join public.voitures v on v.id = l.voiture_id
  where c.user_id = auth.uid() and l.statut in ('reservee','en_cours') order by l.debut;
$$;

create function public.demander_renouvellement(p_location uuid, p_jours integer) returns uuid
language plpgsql security definer set search_path = '' as $$
declare m record; f timestamptz; r uuid;
begin
  if p_jours is null or p_jours not between 1 and 60 then raise exception 'Choisissez entre 1 et 60 jours'; end if;
  select * into m from public.mes_locations() x where x.id = p_location;
  if m.id is null then raise exception 'Location introuvable'; end if;
  if m.renouvellement_en_attente then raise exception 'Vous avez déjà une demande de renouvellement en attente'; end if;
  f := m.fin_prevue + make_interval(days => p_jours);
  if m.prochaine_reservation is not null and m.prochaine_reservation < f then raise exception 'La voiture est déjà réservée après votre location'; end if;
  insert into public.demandes (type, user_id, voiture_id, location_id, debut, fin, jours, total)
  select 'renouvellement', auth.uid(), l.voiture_id, l.id, l.fin_prevue, f, p_jours, p_jours * l.prix_jour from public.locations l where l.id = p_location
  returning id into r;
  return r;
end $$;

create function public.annuler_demande(p_id uuid) returns void language plpgsql security definer set search_path = '' as $$
begin
  update public.demandes set statut = 'annulee', traitee_le = now() where id = p_id and user_id = auth.uid() and statut = 'en_attente';
  if not found then raise exception 'Cette demande a déjà été traitée'; end if;
end $$;

-- ===== Logiciel de l'agence (security invoker : les règles d'accès du gérant s'appliquent) =====
create function public.enregistrer_client(p_client jsonb) returns uuid language plpgsql set search_path = '' as $$
declare c uuid := nullif(p_client->>'id','')::uuid; n text := trim(coalesce(p_client->>'nom','')); t text := regexp_replace(coalesce(p_client->>'telephone',''), '\D', '', 'g');
begin
  if n = '' then raise exception 'Le nom du client est obligatoire'; end if;
  if c is null and t <> '' then select id into c from public.clients where telephone = t and lower(nom) = lower(n) limit 1; end if;
  if c is null then
    insert into public.clients (nom, telephone, date_naissance, adresse, permis_numero, permis_date, permis_recto, permis_verso, piece_identite)
    values (n, t, nullif(p_client->>'date_naissance','')::date, coalesce(p_client->>'adresse',''), coalesce(p_client->>'permis_numero',''), nullif(p_client->>'permis_date','')::date,
      nullif(p_client->>'permis_recto',''), nullif(p_client->>'permis_verso',''), nullif(p_client->>'piece_identite','')) returning id into c;
  else
    update public.clients set nom = n, telephone = t, date_naissance = coalesce(nullif(p_client->>'date_naissance','')::date, date_naissance),
      adresse = coalesce(nullif(p_client->>'adresse',''), adresse), permis_numero = coalesce(nullif(p_client->>'permis_numero',''), permis_numero),
      permis_date = coalesce(nullif(p_client->>'permis_date','')::date, permis_date), permis_recto = coalesce(nullif(p_client->>'permis_recto',''), permis_recto),
      permis_verso = coalesce(nullif(p_client->>'permis_verso',''), permis_verso), piece_identite = coalesce(nullif(p_client->>'piece_identite',''), piece_identite)
    where id = c;
    if not found then raise exception 'Client introuvable'; end if;
  end if;
  return c;
end $$;

create function public.creer_location(p_voiture uuid, p_client jsonb, p_debut timestamptz, p_fin timestamptz, p_paye integer, p_km integer, p_carburant text, p_remarques text, p_depart_immediat boolean)
returns uuid language plpgsql set search_path = '' as $$
declare v public.voitures; c uuid; r uuid; j integer;
begin
  select * into v from public.voitures where id = p_voiture for update;
  if v.id is null then raise exception 'Voiture introuvable'; end if;
  if p_fin <= p_debut then raise exception 'La date de retour doit être après le départ'; end if;
  if p_depart_immediat and v.en_entretien then raise exception 'Cette voiture est en entretien'; end if;
  if p_depart_immediat and coalesce(p_km, 0) < v.km then raise exception 'Le compteur ne peut pas être inférieur à % km', v.km; end if;
  if p_depart_immediat and exists (select 1 from public.locations l where l.voiture_id = v.id and l.statut = 'en_cours') then raise exception 'Cette voiture n''a pas encore été rendue'; end if;
  c := public.enregistrer_client(p_client); j := private.nb_jours(p_debut, p_fin);
  insert into public.locations (voiture_id, client_id, statut, debut, fin_prevue, prix_jour, total, paye, caution, km_depart, carburant_depart, remarques_depart)
  values (v.id, c, case when p_depart_immediat then 'en_cours' else 'reservee' end, p_debut, p_fin, v.prix_jour, v.prix_jour * j, coalesce(p_paye, 0), v.caution,
    case when p_depart_immediat then p_km end, case when p_depart_immediat then p_carburant end, coalesce(p_remarques, '')) returning id into r;
  if p_depart_immediat then update public.voitures set km = p_km where id = v.id; end if;
  return r;
exception when exclusion_violation then raise exception 'Cette voiture est déjà réservée à ces dates';
end $$;

create function public.remettre_voiture(p_location uuid, p_km integer, p_carburant text, p_remarques text, p_paye integer) returns void
language plpgsql set search_path = '' as $$
declare l public.locations; v public.voitures;
begin
  select * into l from public.locations where id = p_location and statut = 'reservee' for update;
  if l.id is null then raise exception 'Réservation introuvable'; end if;
  select * into v from public.voitures where id = l.voiture_id for update;
  if v.en_entretien then raise exception 'Cette voiture est en entretien'; end if;
  if coalesce(p_km, 0) < v.km then raise exception 'Le compteur ne peut pas être inférieur à % km', v.km; end if;
  if exists (select 1 from public.locations x where x.voiture_id = v.id and x.statut = 'en_cours') then raise exception 'Cette voiture n''a pas encore été rendue'; end if;
  update public.locations set statut = 'en_cours', km_depart = p_km, carburant_depart = p_carburant, remarques_depart = coalesce(p_remarques, ''), paye = paye + coalesce(p_paye, 0) where id = l.id;
  update public.voitures set km = p_km where id = v.id;
end $$;

create function public.enregistrer_retour(p_location uuid, p_km integer, p_carburant text, p_remarques text, p_entretien boolean, p_total integer, p_paye integer) returns void
language plpgsql set search_path = '' as $$
declare l public.locations;
begin
  select * into l from public.locations where id = p_location and statut = 'en_cours' for update;
  if l.id is null then raise exception 'Cette location est déjà terminée'; end if;
  if p_km is null or p_km < l.km_depart then raise exception 'Le compteur au retour doit être au moins % km', l.km_depart; end if;
  update public.locations set statut = 'terminee', fin_reelle = now(), km_retour = p_km, carburant_retour = p_carburant, remarques_retour = coalesce(p_remarques, ''),
    total = coalesce(p_total, total), paye = paye + coalesce(p_paye, 0) where id = l.id;
  update public.voitures set km = p_km, en_entretien = coalesce(p_entretien, false) where id = l.voiture_id;
end $$;

create function public.faire_vidange(p_voiture uuid, p_km integer, p_cout integer) returns void language plpgsql set search_path = '' as $$
begin
  if p_km is null or p_km < 0 then raise exception 'Indiquez le compteur'; end if;
  insert into public.vidanges (voiture_id, km, cout) values (p_voiture, p_km, p_cout);
  update public.voitures set vidange_dernier_km = p_km, km = greatest(km, p_km), en_entretien = false where id = p_voiture;
end $$;

create function public.accepter_demande(p_id uuid) returns void language plpgsql set search_path = '' as $$
declare d public.demandes; c uuid; r uuid; pr public.profils; v public.voitures;
begin
  if not (select private.est_gerant()) then raise exception 'Accès réservé à l''agence'; end if;
  select * into d from public.demandes where id = p_id and statut = 'en_attente' for update;
  if d.id is null then raise exception 'Cette demande a déjà été traitée'; end if;
  if d.type = 'location' then
    select * into v from public.voitures where id = d.voiture_id;
    select * into pr from public.profils where user_id = d.user_id;
    insert into public.clients (user_id, nom, telephone, date_naissance, adresse, permis_numero, permis_date, permis_recto, permis_verso, piece_identite)
    values (d.user_id, pr.nom, regexp_replace(pr.telephone, '\D', '', 'g'), pr.date_naissance, pr.adresse, pr.permis_numero, pr.permis_date, pr.permis_recto, pr.permis_verso, pr.piece_identite)
    on conflict (user_id) do update set nom = excluded.nom, telephone = excluded.telephone, date_naissance = excluded.date_naissance, adresse = excluded.adresse,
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

create function public.refuser_demande(p_id uuid, p_reponse text) returns void language plpgsql set search_path = '' as $$
begin
  if not (select private.est_gerant()) then raise exception 'Accès réservé à l''agence'; end if;
  update public.demandes set statut = 'refusee', reponse = coalesce(p_reponse, ''), traitee_le = now() where id = p_id and statut = 'en_attente';
  if not found then raise exception 'Cette demande a déjà été traitée'; end if;
end $$;

-- ===== Comptes (appelées uniquement par la fonction serveur « compte ») =====
create function public.installer_gerant(p_user uuid, p_code text) returns boolean language plpgsql security definer set search_path = '' as $$
begin
  delete from private.installation where code_hash = encode(extensions.digest(upper(trim(p_code)), 'sha256'), 'hex');
  if not found then return false; end if;
  insert into public.gerants (user_id) values (p_user);
  return true;
end $$;
create function public.verifier_code_gerant(p_code text) returns boolean language sql stable security definer set search_path = '' as
$$ select exists (select 1 from private.installation where code_hash = encode(extensions.digest(upper(trim(p_code)), 'sha256'), 'hex')) $$;
create function public.limiter_inscription(p_ip text) returns boolean language plpgsql security definer set search_path = '' as $$
begin
  delete from private.inscriptions where le < now() - interval '1 hour';
  insert into private.inscriptions (ip) values (p_ip);
  return (select count(*) from private.inscriptions where ip = p_ip) <= 10;
end $$;

do $$ declare f text; begin
  foreach f in array array['demander_location(uuid,timestamptz,timestamptz)','mes_locations()','demander_renouvellement(uuid,integer)','annuler_demande(uuid)','enregistrer_client(jsonb)',
    'creer_location(uuid,jsonb,timestamptz,timestamptz,integer,integer,text,text,boolean)','remettre_voiture(uuid,integer,text,text,integer)',
    'enregistrer_retour(uuid,integer,text,text,boolean,integer,integer)','faire_vidange(uuid,integer,integer)','accepter_demande(uuid)','refuser_demande(uuid,text)'] loop
    execute 'revoke execute on function public.' || f || ' from public, anon';
    execute 'grant execute on function public.' || f || ' to authenticated';
  end loop;
  foreach f in array array['installer_gerant(uuid,text)','verifier_code_gerant(text)','limiter_inscription(text)'] loop
    execute 'revoke execute on function public.' || f || ' from public, anon, authenticated';
    execute 'grant execute on function public.' || f || ' to service_role';
  end loop;
end $$;

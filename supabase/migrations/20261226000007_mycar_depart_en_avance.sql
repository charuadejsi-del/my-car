-- Une voiture remise avant la date prévue est occupée dès sa remise, pas seulement à partir de la date réservée.
create or replace function public.remettre_voiture(p_location uuid, p_km integer, p_carburant text, p_remarques text, p_paye integer) returns void
language plpgsql set search_path = '' as $$
declare l public.locations; v public.voitures; d timestamptz; a record;
begin
  select * into l from public.locations where id = p_location and statut = 'reservee' for update;
  if l.id is null then raise exception 'Réservation introuvable'; end if;
  select * into v from public.voitures where id = l.voiture_id for update;
  if v.en_entretien then raise exception 'Cette voiture est en entretien'; end if;
  if coalesce(p_km, 0) < v.km then raise exception 'Le compteur ne peut pas être inférieur à % km', v.km; end if;
  if exists (select 1 from public.locations x where x.voiture_id = v.id and x.statut = 'en_cours') then raise exception 'Cette voiture n''a pas encore été rendue'; end if;
  d := l.debut;
  if now() < l.debut then
    select c.nom into a from public.locations x join public.clients c on c.id = x.client_id where x.voiture_id = v.id and x.id <> l.id and x.statut = 'reservee' and x.debut > now() and x.debut < l.debut order by x.debut limit 1;
    if found then raise exception 'Cette voiture est réservée avant par %. Annulez d''abord cette réservation.', a.nom; end if;
    -- Une réservation déjà commencée mais jamais retirée garde sa place jusqu'à sa fin.
    select greatest(now(), max(x.fin_prevue)) into d from public.locations x where x.voiture_id = v.id and x.id <> l.id and x.statut = 'reservee' and x.fin_prevue > now() and x.fin_prevue <= l.debut;
  end if;
  update public.locations set statut = 'en_cours', debut = d, km_depart = p_km, carburant_depart = p_carburant, remarques_depart = coalesce(p_remarques, ''), paye = paye + coalesce(p_paye, 0) where id = l.id;
  update public.voitures set km = p_km where id = v.id;
end $$;

-- Application cliente : une voiture dehors n'est jamais proposée avant son retour, quelle que soit la date de départ prévue.
do $m$
declare f text := pg_get_functiondef('public.voitures_libres(uuid,timestamptz,timestamptz)'::regprocedure); avant text := 'and l.debut < p_fin and'; apres text := 'and (l.statut = ''en_cours'' or l.debut < p_fin) and';
begin
  if position(avant in f) = 0 then raise exception 'voitures_libres : texte attendu introuvable'; end if;
  execute replace(f, avant, apres);
end $m$;

-- Voitures déjà remises en avance : le départ réel est l'heure du paiement noté à la remise, sinon maintenant.
update public.locations l set debut = coalesce((select min(p.recu_le) from public.paiements p where p.location_id = l.id and p.recu_le between l.created_at and now()), now())
where l.statut = 'en_cours' and l.debut > now();

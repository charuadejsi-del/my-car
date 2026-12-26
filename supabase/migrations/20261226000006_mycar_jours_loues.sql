-- Jours loués : une voiture remise au client avant la date prévue compte dès aujourd'hui, une voiture rendue avant le départ prévu compte le jour du retour.
do $m$
declare f text := pg_get_functiondef('public.bilan(date,date,integer)'::regprocedure);
  avant text := $t$  select lo.*, ((lo.debut at time zone 'UTC') + x.dec)::date as d,
    case when lo.statut = 'en_cours' then x.auj else greatest(((lo.debut at time zone 'UTC') + x.dec)::date, ((coalesce(lo.fin_reelle, lo.fin_prevue) at time zone 'UTC') + x.dec)::date - 1) end as f
  from x, public.locations lo where lo.statut <> 'annulee'),$t$;
  apres text := $t$  select lo.*, least(e.deb, e.fin) as d, case when lo.statut = 'en_cours' then x.auj else greatest(least(e.deb, e.fin), e.fin - 1) end as f
  from x, public.locations lo, lateral (select ((lo.debut at time zone 'UTC') + x.dec)::date as deb, case when lo.statut = 'en_cours' then x.auj else ((coalesce(lo.fin_reelle, lo.fin_prevue) at time zone 'UTC') + x.dec)::date end as fin) e
  where lo.statut <> 'annulee'),$t$;
begin
  if position(avant in f) = 0 then raise exception 'bilan : texte attendu introuvable'; end if;
  execute replace(f, avant, apres);
end $m$;

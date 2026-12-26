-- Un formulaire envoyé avant d'être chargé ne peut plus effacer le nom, le permis ou les documents d'un client.
create function private.proteger_profil() returns trigger language plpgsql set search_path = '' as $$
begin
  new.nom := coalesce(nullif(trim(new.nom), ''), old.nom); new.telephone := coalesce(nullif(trim(new.telephone), ''), old.telephone); new.permis_numero := coalesce(nullif(trim(new.permis_numero), ''), old.permis_numero);
  new.date_naissance := coalesce(new.date_naissance, old.date_naissance); new.permis_date := coalesce(new.permis_date, old.permis_date);
  new.permis_recto := coalesce(new.permis_recto, old.permis_recto); new.permis_verso := coalesce(new.permis_verso, old.permis_verso); new.piece_identite := coalesce(new.piece_identite, old.piece_identite);
  return new;
end $$;
revoke execute on function private.proteger_profil() from public;
create trigger proteger before update on public.profils for each row execute function private.proteger_profil();

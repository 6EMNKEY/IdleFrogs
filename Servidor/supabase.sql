-- IdleFrogs: les taules del servidor (Supabase → SQL Editor → enganxa-ho i Run).
-- Cada jugador només pot llegir i escriure el que és seu (RLS amb auth.uid()).

-- La partida al núvol: una fila per jugador (el joc hi puja el JSON de la partida).
create table if not exists public.partides (
  user_id     uuid primary key references auth.users(id) on delete cascade,
  dades       text not null,
  versio      text,
  actualitzat timestamptz not null default now()
);
alter table public.partides enable row level security;

drop policy if exists "partides: llegir la meva" on public.partides;
create policy "partides: llegir la meva" on public.partides
  for select to authenticated using (auth.uid() = user_id);
drop policy if exists "partides: crear la meva" on public.partides;
create policy "partides: crear la meva" on public.partides
  for insert to authenticated with check (auth.uid() = user_id);
drop policy if exists "partides: actualitzar la meva" on public.partides;
create policy "partides: actualitzar la meva" on public.partides
  for update to authenticated using (auth.uid() = user_id) with check (auth.uid() = user_id);

-- Els esdeveniments de joc (per a l'analítica: on abandonen, què toquen...).
-- El joc només hi pot afegir; llegir-los, des del panell de Supabase o SQL.
create table if not exists public.esdeveniments (
  id          bigint generated always as identity primary key,
  user_id     uuid not null default auth.uid() references auth.users(id) on delete cascade,
  sessio      uuid not null,
  moment      timestamptz not null,
  nom         text not null,
  dades       jsonb not null default '{}'::jsonb,
  versio      text,
  plataforma  text,
  rebut       timestamptz not null default now()
);
create index if not exists esdeveniments_jugador on public.esdeveniments (user_id, moment);
create index if not exists esdeveniments_nom on public.esdeveniments (nom, moment);
alter table public.esdeveniments enable row level security;

drop policy if exists "esdeveniments: afegir els meus" on public.esdeveniments;
create policy "esdeveniments: afegir els meus" on public.esdeveniments
  for insert to authenticated with check (auth.uid() = user_id);

-- Permisos del rol dels jugadors (authenticated, també els anònims). Els projectes
-- nous no en donen sols a les taules creades per SQL: sense això, "permission denied".
-- Les polítiques de dalt continuen limitant cada jugador a les seves files.
grant select, insert, update on public.partides to authenticated;
grant insert on public.esdeveniments to authenticated;
grant usage on all sequences in schema public to authenticated;

-- Els comentaris dels testers (botó "Opinió" dels ajustos), amb el context de la partida.
create table if not exists public.comentaris (
  id          bigint generated always as identity primary key,
  user_id     uuid not null default auth.uid() references auth.users(id) on delete cascade,
  sessio      uuid not null,
  moment      timestamptz not null,
  text        text not null check (char_length(text) between 1 and 2000),
  dades       jsonb not null default '{}'::jsonb,
  versio      text,
  plataforma  text,
  rebut       timestamptz not null default now()
);
alter table public.comentaris enable row level security;
drop policy if exists "comentaris: afegir els meus" on public.comentaris;
create policy "comentaris: afegir els meus" on public.comentaris
  for insert to authenticated with check (auth.uid() = user_id);
grant insert on public.comentaris to authenticated;
grant usage on all sequences in schema public to authenticated;

-- Eliminar el compte des del joc (Apple ho exigeix: Compte → Eliminar el compte).
-- Esborra l'usuari i, en cascada, la seva partida, els esdeveniments i els comentaris.
-- security definer: el jugador no pot tocar auth.users, la funció sí (només la seva fila).
create or replace function public.eliminar_el_meu_compte()
returns void
language plpgsql
security definer
set search_path = ''
as $$
begin
  if auth.uid() is null then
    raise exception 'cal haver entrat';
  end if;
  delete from auth.users where id = auth.uid();
end;
$$;
revoke all on function public.eliminar_el_meu_compte() from public, anon;
grant execute on function public.eliminar_el_meu_compte() to authenticated;

-- Un sol dispositiu per compte (guanya el darrer): cada obertura del joc hi escriu
-- la seva sessió; els altres dispositius ho veuen i deixen de desar al núvol.
create table if not exists public.sessions_actives (
  user_id     uuid primary key references auth.users(id) on delete cascade,
  sessio      text not null,
  dispositiu  text,
  actualitzat timestamptz not null default now()
);
alter table public.sessions_actives enable row level security;
drop policy if exists "sessions: la meva" on public.sessions_actives;
create policy "sessions: la meva" on public.sessions_actives
  for all to authenticated using (auth.uid() = user_id) with check (auth.uid() = user_id);
grant select, insert, update on public.sessions_actives to authenticated;

-- La configuració del joc, que llegeix la pantalla de càrrega (també sense compte).
-- versio_minima: si el joc és més vell, demana actualitzar (buida: no es demana mai).
create table if not exists public.configuracio (
  clau  text primary key,
  valor text
);
alter table public.configuracio enable row level security;
drop policy if exists "configuracio: llegir" on public.configuracio;
create policy "configuracio: llegir" on public.configuracio
  for select to anon, authenticated using (true);
grant select on public.configuracio to anon, authenticated;
insert into public.configuracio (clau, valor) values
  ('versio_minima', ''),
  ('url_ios', 'https://apps.apple.com/app/id0000000000'),
  ('url_android', 'https://play.google.com/store/apps/details?id=com.aresgamescompany.idlefrogs')
on conflict (clau) do nothing;

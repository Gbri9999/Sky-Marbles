-- Apply in the Supabase SQL editor before enabling cloud saves in the game.
-- The database never accepts a user ID supplied by the client.
create table if not exists public.cloud_saves (
  user_id uuid primary key references auth.users(id) on delete cascade,
  revision bigint not null default 1 check (revision > 0),
  snapshot jsonb not null,
  updated_at timestamptz not null default now(),
  check (jsonb_typeof(snapshot) = 'object'),
  check (octet_length(snapshot::text) <= 131072)
);

alter table public.cloud_saves enable row level security;
revoke all on public.cloud_saves from anon, authenticated;

-- These functions run with owner privileges but derive ownership from auth.uid().
-- Restricting table access ensures clients cannot bypass revision checks.
create or replace function public.read_cloud_save()
returns table(revision bigint, snapshot jsonb, updated_at timestamptz)
language sql security definer set search_path = ''
as $$
  select s.revision, s.snapshot, s.updated_at
  from public.cloud_saves as s where s.user_id = auth.uid();
$$;

create or replace function public.write_cloud_save(p_expected_revision bigint, p_snapshot jsonb)
returns table(revision bigint, updated_at timestamptz)
language plpgsql security definer set search_path = ''
as $$
declare
  v_uid uuid := auth.uid();
begin
  if v_uid is null then raise exception 'authentication required' using errcode = '28000'; end if;
  if p_snapshot is null or jsonb_typeof(p_snapshot) <> 'object' or octet_length(p_snapshot::text) > 131072 then
    raise exception 'invalid snapshot' using errcode = '22023';
  end if;
  if p_expected_revision = 0 then
    return query insert into public.cloud_saves as s (user_id, snapshot)
      values (v_uid, p_snapshot) on conflict (user_id) do nothing
      returning s.revision, s.updated_at;
  elsif p_expected_revision > 0 then
    return query update public.cloud_saves as s
      set snapshot = p_snapshot, revision = s.revision + 1, updated_at = now()
      where s.user_id = v_uid and s.revision = p_expected_revision
      returning s.revision, s.updated_at;
  else
    raise exception 'invalid revision' using errcode = '22023';
  end if;
  -- An empty result means another device changed the save; the client must resolve it.
end;
$$;

revoke all on function public.read_cloud_save() from public, anon;
revoke all on function public.write_cloud_save(bigint, jsonb) from public, anon;
grant execute on function public.read_cloud_save() to authenticated;
grant execute on function public.write_cloud_save(bigint, jsonb) to authenticated;

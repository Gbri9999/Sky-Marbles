-- Run AFTER cloud_saves.sql. The trusted Worker handles password + email-code
-- verification before it permits cloud/leaderboard access.
create table if not exists public.account_profiles (
 user_id uuid primary key references auth.users(id) on delete cascade,
 username text not null,
 namekey text not null unique,
 check (username ~ '^[A-Za-z0-9]{1,14}$' and username ~ '[A-Za-z]'),
 check (namekey = lower(username))
);
alter table public.account_profiles enable row level security;
revoke all on public.account_profiles from public, anon, authenticated;
grant all on public.account_profiles to service_role;
grant all on public.cloud_saves to service_role;
-- Password-only and email-only Supabase sessions cannot bypass the Worker.
revoke all on function public.read_cloud_save() from authenticated;
revoke all on function public.write_cloud_save(bigint,jsonb) from authenticated;

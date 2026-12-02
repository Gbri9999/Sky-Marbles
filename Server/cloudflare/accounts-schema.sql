CREATE TABLE IF NOT EXISTS account_challenges (id TEXT PRIMARY KEY, user_id TEXT NOT NULL, email TEXT NOT NULL, purpose TEXT NOT NULL, expires INTEGER NOT NULL, attempts INTEGER NOT NULL DEFAULT 0, used INTEGER NOT NULL DEFAULT 0);
CREATE INDEX IF NOT EXISTS account_challenge_expiry ON account_challenges(expires);
CREATE TABLE IF NOT EXISTS account_sessions (id TEXT PRIMARY KEY, user_id TEXT NOT NULL, expires INTEGER NOT NULL);
CREATE INDEX IF NOT EXISTS account_session_expiry ON account_sessions(expires);
CREATE TABLE IF NOT EXISTS account_players (user_id TEXT PRIMARY KEY, player INTEGER NOT NULL UNIQUE REFERENCES players(id));

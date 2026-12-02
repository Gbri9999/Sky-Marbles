# Código de Sky Marbles

- `Core`: navegación entre escenas y utilidades generales.
- `Gameplay`: jugador, cámara, generación de plataformas, eventos y partes de GameManager.
- `StoryMode`: datos de mundos y niveles, selección, progreso, compra y victoria.
- `UI`: menús, pausa, controles y presentación compartida.
- `Enemies`: enemigos, configuración, aparición y proyectiles.
- `Progression`: monedas, tienda y persistencia.
- `Powers`: poderes y acompañantes.
- `Locker`: selección y arrastre de personajes y amuletos.
- `Audio`: configuración y reproducción de audio.

## Progresión de historia

El mundo 1 es gratuito. Cada WorldData posterior debe referenciar su `previousWorld`.
Comprar un mundo requiere poseer y completar todos los niveles del mundo anterior,
además de tener las monedas necesarias. Los huecos de niveles pendientes impiden
considerar terminado un mundo. Comprar y entrar son acciones independientes.

`LevelProgressSystem.CanEnter` comprueba propiedad, pertenencia del nivel al mundo
y finalización de todos los niveles previos. Esta comprobación se usa tanto en la
selección como al cargar StoryMode. La victoria guarda el progreso inmediatamente.

La interfaz reutiliza los botones, imágenes, textos, fuentes y paneles de las escenas.
Los cambios de estructura de scripts deben mover siempre también sus archivos `.meta`
para conservar los enlaces de Unity.

## Accounts and cloud saves

`Account.unity` is the login scene; `Register.unity` is the registration scene.
`AccountForm` is shared by both and by the game-over login popup. It uses Yoster
Pixel, the existing UI colors, and `googleicon.png` via `AccountVisuals.asset`.
The scenes retain the slow diagonal marble background. Home Settings includes
`ACCOUNT / CLOUD SAVE` and Settings includes `SAVE ONLINE NOW`.

Email registration asks for username, email, and a password of at least eight
characters. Supabase's Confirm sign up email must contain `{{ .Token }}`. Login
checks the password on the server before sending an email security code using the
Magic link or OTP template, which must also contain `{{ .Token }}`. Both steps
must succeed before cloud saves or account leaderboard records can be accessed.
The Worker holds only hashed short-lived challenge identifiers, never passwords.

Google uses browser PKCE and the existing callback page. The player returns to
the same in-game form and pastes the browser return code. The game's verifier is
required to exchange that code. The server checks the authenticated Google session
before permitting cloud access. The callback URL remains
`https://sky-marbles-pit.skymarbles.workers.dev/account/callback` and must be allowed
in Supabase Redirect URLs. Google Cloud redirects to Supabase's own callback.

Server setup:

1. Apply `Server/supabase/cloud_saves.sql` first, then `accounts_v2.sql`.
2. Keep email confirmation enabled and set Supabase's minimum password length to 8.
3. Store the legacy Supabase `service_role` key ONLY as a Cloudflare Worker secret
   named `SUPABASE_SERVICE_ROLE_KEY`. Never place this key in Unity, source control,
   a URL, or chat. The Unity client contains only the public publishable key.
4. Apply `Server/cloudflare/accounts-schema.sql` to the leaderboard D1 database
   and deploy the Worker. The schema adds tables without deleting existing scores.

The v2 SQL revokes authenticated access to the old save RPCs. All v2 cloud writes
pass through the Worker, which validates the Supabase user token and requires a
server-recorded password-plus-code or Google authorization for that session.
Account authorization lasts eight hours; sessions refresh in memory during the
current game run. Restarting the game requires signing in again.

New accounts upload their device save automatically. Existing accounts merge device
and cloud progress without a selection dialog: maximum coins, tutorial progress,
and records; union of purchases, achievements, and completed levels. Currency is
never summed. Device settings/equipment win when present; missing values come from
cloud. The last eight recovery snapshots are kept in `Accounts.Recovery.*` PlayerPrefs records
before combining/replacing data and survive normal game-progress resets.

Changed progress is uploaded every 60 seconds, on manual save, and before scene
activation during the loading screen. Failed network operations preserve the local
save. Revision conflicts preserve a recovery copy and merge on the next retry.
The game does not assume that a final request will finish at application shutdown.

A new leaderboard record invites the player to log in within the existing game-over
scene. Register loads a separate additive scene, leaving the run in memory; completing
or cancelling returns to the original scene. Verified users publish with their account
identity. Existing legacy leaderboard tokens can link old records only when both the
old token and the verified email match; legacy clients remain compatible.

Validation: `Tools > Sky Marbles > Validate account snapshots` checks validation,
ordering, beneficial merging, repeated merges, and preservation of live progress.
`node --test Server/cloudflare/*.test.mjs Server/the-pit/server.test.mjs` covers
password/code gates, replay/expiry limits, ownership/revision checks, callbacks,
legacy ranking behavior, and notification retries. Interactive email/Google login,
cloud transfer across devices, and the full game-over return path still need live
account verification after configuring the server secret and v2 SQL.

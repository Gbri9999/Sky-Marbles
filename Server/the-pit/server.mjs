import { createServer } from 'node:http';
import { DatabaseSync } from 'node:sqlite';
import { createHash, randomBytes } from 'node:crypto';
import { mkdirSync, chmodSync } from 'node:fs';
import { dirname } from 'node:path';
import { pathToFileURL } from 'node:url';

const marbles = new Set(['Bluey', 'Breeze', 'Bouncy', 'Bravy', 'Volty', 'Marinee', 'Loki', 'Goldy', 'Candy', 'Sky', 'Galaxy']);
const hash = value => createHash('sha256').update(value).digest('hex');
export const validName = name => typeof name === 'string' && name.length <= 14 && /^[\p{L}\p{Nd}]+$/u.test(name) && /\p{L}/u.test(name);
export const validEmail = email => typeof email === 'string' && email.length <= 254 && /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email);

export function createPitServer({ dbPath = process.env.DB_PATH || './data/pit.sqlite', sendEmail = deliverEmail } = {}) {
  if (dbPath !== ':memory:') mkdirSync(dirname(dbPath), { recursive: true, mode: 0o700 });
  const db = new DatabaseSync(dbPath);
  if (dbPath !== ':memory:') chmodSync(dbPath, 0o600);
  db.exec(`PRAGMA journal_mode=WAL;
    CREATE TABLE IF NOT EXISTS players (id INTEGER PRIMARY KEY, username TEXT NOT NULL, namekey TEXT NOT NULL UNIQUE, email TEXT NOT NULL, tokenhash TEXT NOT NULL UNIQUE);
    CREATE TABLE IF NOT EXISTS scores (player INTEGER PRIMARY KEY REFERENCES players(id), marble TEXT NOT NULL, meters INTEGER NOT NULL, updated INTEGER NOT NULL);
    CREATE TABLE IF NOT EXISTS runs (id TEXT PRIMARY KEY, player INTEGER NOT NULL);
    CREATE TABLE IF NOT EXISTS outbox (id INTEGER PRIMARY KEY, body TEXT NOT NULL, sent INTEGER NOT NULL DEFAULT 0);
  `);
  const limits = new Map();
  function allow(key, count, period) {
    const now = Date.now();
    let item = limits.get(key);
    if (!item || item.reset < now) { item = { n: 0, reset: now + period }; limits.set(key, item); }
    return ++item.n <= count;
  }
  const cleanup = setInterval(() => { for (const [key, item] of limits) if (item.reset < Date.now()) limits.delete(key); }, 60000).unref();
  let sending = false;
  async function drain() {
    if (sending) return;
    sending = true;
    try {
      for (const row of db.prepare('SELECT id, body FROM outbox WHERE sent=0 ORDER BY id LIMIT 10').all()) {
        try { await sendEmail(row.body, row.id); db.prepare('UPDATE outbox SET sent=1 WHERE id=?').run(row.id); }
        catch { break; } // Retry later without exposing contact details in logs or API responses.
      }
    } finally { sending = false; }
  }
  const mailTimer = setInterval(drain, 30000).unref();
  const server = createServer(async (req, res) => {
    const origin = req.headers.origin;
    const origins = (process.env.ALLOWED_ORIGINS || '').split(',').filter(Boolean);
    if (origin && origins.includes(origin)) res.setHeader('Access-Control-Allow-Origin', origin);
    res.setHeader('Vary', 'Origin');
    res.setHeader('Access-Control-Allow-Headers', 'Content-Type, Authorization');
    res.setHeader('Access-Control-Allow-Methods', 'GET, POST, OPTIONS');
    res.setHeader('Cache-Control', 'no-store');
    const reply = (code, value) => { res.writeHead(code, { 'Content-Type': 'application/json' }); res.end(JSON.stringify(value)); };
    try {
      if (req.method === 'OPTIONS') { res.writeHead(204); res.end(); return; }
      const ip = req.socket.remoteAddress || 'unknown';
      if (!allow(ip, 180, 60000)) return reply(429, { error: 'Too many requests' });
      if (req.method === 'GET' && req.url === '/health') return reply(200, { ok: true });
      if (req.method === 'GET' && req.url === '/scores') {
        const scores = db.prepare(`SELECT p.username, s.marble, s.meters FROM scores s JOIN players p ON p.id=s.player ORDER BY s.meters DESC, s.updated ASC, s.player ASC LIMIT 100`).all();
        return reply(200, { scores });
      }
      if (req.method !== 'POST' || !['/players', '/scores'].includes(req.url)) return reply(404, { error: 'Not found' });
      let raw = '';
      for await (const chunk of req) { raw += chunk; if (Buffer.byteLength(raw) > 4096) return reply(413, { error: 'Body too large' }); }
      let body;
      try { body = JSON.parse(raw); } catch { return reply(400, { error: 'Invalid JSON' }); }
      if (!body || typeof body !== 'object') return reply(400, { error: 'Invalid body' });
      if (req.url === '/players') {
        if (!allow('register:' + ip, 10, 3600000)) return reply(429, { error: 'Registration limit' });
        const username = typeof body.username === 'string' ? body.username.normalize('NFC') : '';
        const email = typeof body.email === 'string' ? body.email.trim() : '';
        if (!validName(username) || !validEmail(email)) return reply(400, { error: 'Invalid username or email' });
        const token = randomBytes(32).toString('hex');
        try { db.prepare('INSERT INTO players(username,namekey,email,tokenhash) VALUES(?,?,?,?)').run(username, username.toLowerCase(), email, hash(token)); }
        catch (error) { if (String(error).includes('UNIQUE')) return reply(409, { error: 'Username taken' }); throw error; }
        return reply(201, { username, token });
      }
      const authorization = req.headers.authorization || '';
      const token = authorization.startsWith('Bearer ') ? authorization.slice(7) : '';
      const player = db.prepare('SELECT * FROM players WHERE tokenhash=?').get(hash(token));
      if (!player) return reply(401, { error: 'Unauthorized' });
      if (!Number.isSafeInteger(body.meters) || body.meters <= 0 || body.meters > 10000000 || !marbles.has(body.marble) || !/^[a-f0-9]{32}$/.test(body.runId || '')) return reply(400, { error: 'Invalid score' });
      db.exec('BEGIN IMMEDIATE');
      try {
        if (!db.prepare('SELECT id FROM runs WHERE id=?').get(body.runId)) {
          const top = db.prepare('SELECT MAX(meters) AS meters FROM scores').get().meters || 0;
          const previous = db.prepare('SELECT meters FROM scores WHERE player=?').get(player.id)?.meters || 0;
          db.prepare('INSERT INTO runs(id,player) VALUES(?,?)').run(body.runId, player.id);
          if (body.meters > previous) {
            db.prepare(`INSERT INTO scores(player,marble,meters,updated) VALUES(?,?,?,?) ON CONFLICT(player) DO UPDATE SET marble=excluded.marble,meters=excluded.meters,updated=excluded.updated`).run(player.id, body.marble, body.meters, Date.now());
            if (body.meters > top) {
              const message = `El usuario "${player.username}", ahora es el nuevo TOP 1 en SKY MARBLES.\n\nMarble usada: ${body.marble}\nMetros: ${body.meters}\nCorreo electrónico: ${player.email}`;
              db.prepare('INSERT INTO outbox(body) VALUES(?)').run(message);
            }
          }
        }
        db.exec('COMMIT');
      } catch (error) { db.exec('ROLLBACK'); throw error; }
      reply(200, { ok: true });
      void drain();
    } catch { if (!res.headersSent) reply(500, { error: 'Server error' }); else res.end(); }
  });
  server.requestTimeout = 15000;
  return { server, db, drain, close: async () => { clearInterval(cleanup); clearInterval(mailTimer); await new Promise(resolve => server.close(resolve)); db.close(); } };
}

async function deliverEmail(body, id) {
  if (!process.env.RESEND_API_KEY || !process.env.MAIL_FROM) throw new Error('Email is not configured');
  const response = await fetch('https://api.resend.com/emails', {
    method: 'POST', headers: { Authorization: `Bearer ${process.env.RESEND_API_KEY}`, 'Content-Type': 'application/json', 'Idempotency-Key': `pit-top-${id}` },
    body: JSON.stringify({ from: process.env.MAIL_FROM, to: ['santililchyn0@gmail.com'], subject: 'Nuevo TOP 1 en SKY MARBLES', text: body }),
    signal: AbortSignal.timeout(12000)
  });
  if (!response.ok) throw new Error('Email delivery failed');
}
if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const app = createPitServer();
  app.server.listen(Number(process.env.PORT || 8080), '0.0.0.0', () => console.log('The Pit leaderboard is listening'));
}

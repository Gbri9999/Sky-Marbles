import { handleAccount, verifiedAccountPlayer } from './accounts.js';
import { accountCallback } from './account-callback.js';
const cors = { 'Access-Control-Allow-Origin': '*', 'Access-Control-Allow-Methods': 'GET, POST, OPTIONS', 'Access-Control-Allow-Headers': 'Content-Type, Authorization', 'Access-Control-Max-Age': '86400' };
const json = (body, status = 200) => Response.json(body, { status, headers: { ...cors, 'Cache-Control': 'no-store' } });
const hash = async value => Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256', new TextEncoder().encode(value))), b => b.toString(16).padStart(2, '0')).join('');
const charmIds = new Set(['Store.DoubleJump','Store.Magnet','Store.Aspirator','Store.PatrickTotem','Store.Cheese','Store.Cyclops','Store.Dash','Store.Shadow','Store.Hamburger','Store.MoneyBag','Store.Pixie']);
const marbles = new Set(['Bluey','Breeze','Bouncy','Bravy','Volty','Marinee','Loki','Goldy', 'Candy', 'Sky', 'Galaxy', 'Creator']);
async function mail(env) {
  if (!env.RESEND_API_KEY || !env.MAIL_FROM) return;
  const { results } = await env.DB.prepare('SELECT id,body,event_key FROM outbox WHERE sent=0 ORDER BY id LIMIT 10').all();
  for (const row of results) {
    try {
      const eventHash = row.event_key || await hash(row.body);
      const response = await fetch('https://api.resend.com/emails', { method:'POST', headers:{ Authorization:`Bearer ${env.RESEND_API_KEY}`, 'Content-Type':'application/json', 'Idempotency-Key':`sky-marbles-cloud-v2-${row.id}-${eventHash}` }, body:JSON.stringify({from:env.MAIL_FROM,to:['santililchyn0@gmail.com'],subject:'Nuevo TOP 1 en SKY MARBLES',text:row.body}) });
      if (!response.ok) { console.error('Resend delivery failed; HTTP status:', response.status); break; }
      await env.DB.prepare('UPDATE outbox SET sent=1 WHERE id=?').bind(row.id).run();
    } catch (error) { console.error("Resend delivery failed:", error.name); break; }
  }
}
export default {
 async scheduled(event,env,ctx) { ctx.waitUntil(mail(env)); },
 async fetch(request,env,ctx) {
  const url = new URL(request.url);
  try {
   if (request.method === 'GET' && url.pathname === '/account/callback') return accountCallback();
   const accountResult = await handleAccount(request,env);
   if (accountResult) return accountResult;
   if (request.method === 'OPTIONS') return new Response(null, { status: 204, headers: cors });
   const ip = request.headers.get('CF-Connecting-IP') || 'unknown';
   if (env.REQUEST_LIMIT && !(await env.REQUEST_LIMIT.limit({key:ip})).success) return json({error:'Too many requests'},429);
   if (request.method === 'GET' && url.pathname === '/health') return json({ok:true});
   if (request.method === 'GET' && url.pathname === '/scores') {
    const result = await env.DB.prepare('SELECT p.username,s.marble,s.meters FROM scores s JOIN players p ON p.id=s.player ORDER BY s.meters DESC,s.updated ASC,s.player ASC LIMIT 100').all();
    return json({scores:result.results});
   }
   if (request.method !== 'POST' || !['/players','/scores'].includes(url.pathname)) return json({error:'Not found'},404);
   const raw=await request.text(); if (new TextEncoder().encode(raw).length>4096) return json({error:'Body too large'},413);
   let body; try { body=JSON.parse(raw); } catch { return json({error:'Invalid JSON'},400); }
   if (!body || typeof body!=='object') return json({error:'Invalid body'},400);
   if (url.pathname==='/players') {
    if (env.REGISTER_LIMIT && !(await env.REGISTER_LIMIT.limit({key:ip})).success) return json({error:'Registration limit'},429);
    const username=typeof body.username==='string'?body.username.normalize('NFC'):''; const email=typeof body.email==='string'?body.email.trim():'';
    if (username.length>14 || !/^[\p{L}\p{Nd}]+$/u.test(username) || !/\p{L}/u.test(username) || email.length>254 || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) return json({error:'Invalid username or email'},400);
    const token=Array.from(crypto.getRandomValues(new Uint8Array(32)),b=>b.toString(16).padStart(2,'0')).join('');
    try { await env.DB.prepare('INSERT INTO players(username,namekey,email,tokenhash) VALUES(?,?,?,?)').bind(username,username.toLowerCase(),email,await hash(token)).run(); } catch(e) { if(String(e).includes('UNIQUE')) return json({error:'Username taken'},409); throw e; }
    return json({username,token},201);
   }
   const token=(request.headers.get('Authorization')||'').replace(/^Bearer /,'');
   let player;
   if(token.includes('.')) {
    const account=await verifiedAccountPlayer(request,env);
    if(!account) return json({error:'Sign in and verify your email to submit records.'},401);
    let link=await env.DB.prepare('SELECT player FROM account_players WHERE user_id=?').bind(account.id).first();
    if(!link && typeof body.legacy_token==='string' && body.legacy_token.length<=256) {
     const old=await env.DB.prepare('SELECT id,email FROM players WHERE tokenhash=?').bind(await hash(body.legacy_token)).first();
     if(old && old.email.toLowerCase()===account.email.toLowerCase()) {
      await env.DB.prepare('INSERT OR IGNORE INTO account_players(user_id,player) VALUES(?,?)').bind(account.id,old.id).run();
      link=await env.DB.prepare('SELECT player FROM account_players WHERE user_id=?').bind(account.id).first();
     }
    }
    if(!link) {
     const marker='account:'+account.id;
     // A deterministic marker and INSERT OR IGNORE make concurrent first submissions idempotent.
     const occupied=await env.DB.prepare('SELECT id,tokenhash FROM players WHERE namekey=?').bind(account.username.toLowerCase()).first();
     const name=occupied && occupied.tokenhash!==marker ? 'Player'+account.id.replaceAll('-','').slice(0,8) : account.username;
     await env.DB.prepare('INSERT OR IGNORE INTO players(username,namekey,email,tokenhash) VALUES(?,?,?,?)').bind(name,name.toLowerCase(),account.email,marker).run();
     const created=await env.DB.prepare('SELECT id FROM players WHERE tokenhash=?').bind(marker).first();
     if(!created) return json({error:'Could not link leaderboard account.'},409);
     await env.DB.prepare('INSERT OR IGNORE INTO account_players(user_id,player) VALUES(?,?)').bind(account.id,created.id).run();
     link=await env.DB.prepare('SELECT player FROM account_players WHERE user_id=?').bind(account.id).first();
    }
    player=await env.DB.prepare('SELECT id,username,email FROM players WHERE id=?').bind(link.player).first();
   } else player=await env.DB.prepare('SELECT id,username,email FROM players WHERE tokenhash=?').bind(await hash(token)).first();
   if(!player) return json({error:'Unauthorized'},401);
   if (!Number.isSafeInteger(body.meters)||body.meters<=0||body.meters>10000000||!marbles.has(body.marble)||!/^[a-f0-9]{32}$/.test(body.runId||'')) return json({error:'Invalid score'},400);
   if(body.charmsRecorded===true && (!Array.isArray(body.charms) || body.charms.length!==3 || body.charms.some(c=>typeof c!=='string' || (c!=='' && !charmIds.has(c))) || new Set(body.charms.filter(Boolean)).size!==body.charms.filter(Boolean).length)) return json({error:'Invalid charms'},400);
   const charms=body.charmsRecorded===true ? JSON.stringify(body.charms) : null;
   // D1 batch runs atomically. The outbox insert uses the pre-update top and duplicate-run check.
   const message=`El usuario "${player.username}", ahora es el nuevo TOP 1 en SKY MARBLES.\n\nMarble usada: ${body.marble}\nMetros: ${body.meters}\nCorreo electrónico: ${player.email}`;
   await env.DB.batch([
    env.DB.prepare('INSERT INTO outbox(body,event_key) SELECT ?,? WHERE ? > COALESCE((SELECT MAX(meters) FROM scores),0) AND NOT EXISTS (SELECT 1 FROM runs WHERE id=?)').bind(message,body.runId,body.meters,body.runId),
    env.DB.prepare('INSERT INTO score_charms(player,charms) SELECT ?,? WHERE ? > COALESCE((SELECT meters FROM scores WHERE player=?),0) AND NOT EXISTS (SELECT 1 FROM runs WHERE id=?) ON CONFLICT(player) DO UPDATE SET charms=excluded.charms').bind(player.id,charms,body.meters,player.id,body.runId),
    env.DB.prepare('INSERT INTO scores(player,marble,meters,updated) SELECT ?,?,?,? WHERE NOT EXISTS (SELECT 1 FROM runs WHERE id=?) ON CONFLICT(player) DO UPDATE SET marble=excluded.marble, meters=excluded.meters, updated=excluded.updated WHERE excluded.meters>scores.meters').bind(player.id,body.marble,body.meters,Date.now(),body.runId),
    env.DB.prepare('INSERT OR IGNORE INTO runs(id,player) VALUES(?,?)').bind(body.runId,player.id)
   ]);
   ctx.waitUntil(mail(env)); return json({ok:true});
  } catch { return json({error:'Server error'},500); }
 }
};

const URL_BASE = 'https://vdjhvvbklueqqctlamvo.supabase.co';
const SESSION_LIFETIME = 30 * 24 * 60 * 60 * 1000;
const CREATOR_KEYS = new Set(['Creators.Seen.Combii','Creators.Seen.Toast','Creators.Seen.Isbh','Creators.Seen.Lastafaidor','Creators.Seen.Sammy']);
const PUBLIC_KEY = 'sb_publishable_lCCoeSgfbio9CMQEc8fc7A_z1wgAn70';
const digest = async value => Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256',new TextEncoder().encode(value))),b=>b.toString(16).padStart(2,'0')).join('');
const random = () => Array.from(crypto.getRandomValues(new Uint8Array(32)),b=>b.toString(16).padStart(2,'0')).join('');
const headers = { 'Access-Control-Allow-Origin':'*','Access-Control-Allow-Headers':'Authorization, Content-Type','Access-Control-Allow-Methods':'GET, POST, OPTIONS','Cache-Control':'no-store' };
const reply = (body,status=200) => Response.json(body,{status,headers});
const fail = (message,status=400) => {throw Object.assign(new Error(message),{status});};
function claims(token) { try {return JSON.parse(atob(token.split('.')[1].replace(/-/g,'+').replace(/_/g,'/')));} catch {return {};} }
export async function handleAccount(request,env,fetcher=fetch) {
 const path=new URL(request.url).pathname;
 if (!path.startsWith('/account/') || path==='/account/callback') return null;
 if(request.method==='OPTIONS') return new Response(null,{status:204,headers});
 try {
  if(!env.SUPABASE_SERVICE_ROLE_KEY) return reply({error:'Account service is not configured yet.'},503);
  const ip=request.headers.get('CF-Connecting-IP')||'unknown';
  if(env.REQUEST_LIMIT && !(await env.REQUEST_LIMIT.limit({key:ip})).success) return reply({error:'Too many requests. Try again later.'},429);
  const limiter = path==='/account/login'||path==='/account/register' ? env.LOGIN_LIMIT : path==='/account/verify'||path==='/account/resend'||path==='/account/google' ? env.VERIFY_LIMIT : null;
  if(limiter && !(await limiter.limit({key:ip})).success) return reply({error:'Too many attempts. Try again later.'},429);
  async function api(route,body,token=null,admin=false,method='POST',extra={}) {
   const key=admin?env.SUPABASE_SERVICE_ROLE_KEY:PUBLIC_KEY;
   const result=await fetcher(URL_BASE+route,{method,headers:{apikey:key,...(admin||token?{Authorization:'Bearer '+(admin?key:token)}:{}),'Content-Type':'application/json',...extra},...(body===undefined?{}:{body:JSON.stringify(body)})});
   let data;try{data=await result.json();}catch{data=null;}
   return {ok:result.ok,status:result.status,data};
  }
  async function authenticated(requireProof=true) {
   const token=(request.headers.get('Authorization')||'').replace(/^Bearer /,'');
   const result=await api('/auth/v1/user',undefined,token,false,'GET');
   if(!result.ok||!result.data?.id) fail('Please sign in again.',401);
   const jwt=claims(token);if(!jwt.session_id||jwt.sub!==result.data.id) fail('Please sign in again.',401);
   if(requireProof) {
    const session=await env.DB.prepare('SELECT user_id FROM account_sessions WHERE id=? AND user_id=? AND expires>?').bind(await digest(jwt.session_id),result.data.id,Date.now()).first();
    if(!session) fail('Please complete email verification again.',401);
    await env.DB.prepare('UPDATE account_sessions SET expires=? WHERE id=? AND user_id=?').bind(Date.now()+SESSION_LIFETIME,await digest(jwt.session_id),result.data.id).run();
   }
   return {user:result.data,token,jwt};
  }
  async function authorize(session) {
   const verified=await api('/auth/v1/user',undefined,session.access_token,false,'GET');
   const jwt=claims(session.access_token);
   if(!verified.ok||verified.data?.id!==session.user?.id||jwt.sub!==session.user.id||!jwt.session_id) fail('Verification failed.',401);
   const profile=await ensureProfile(verified.data);
   await linkLegacyPlayer(verified.data,profile);
   await env.DB.prepare('DELETE FROM account_sessions WHERE expires<?').bind(Date.now()).run();
   await env.DB.prepare('INSERT INTO account_sessions(id,user_id,expires) VALUES(?,?,?) ON CONFLICT(id) DO UPDATE SET expires=excluded.expires').bind(await digest(jwt.session_id),session.user.id,Date.now()+SESSION_LIFETIME).run();
   session.user.user_metadata={...session.user.user_metadata,username:profile.username};
   return session;
  }
  // A matching email is only proof after the one-time code has been verified.
  async function linkLegacyPlayer(user,profile) {
   if(typeof user.email!=='string' || typeof profile.username!=='string') return;
   const player=await env.DB.prepare('SELECT id,email FROM players WHERE namekey=?').bind(profile.username.toLowerCase()).first();
   if(!player || player.email.trim().toLowerCase()!==user.email.trim().toLowerCase()) return;
   await env.DB.prepare('INSERT OR IGNORE INTO account_players(user_id,player) VALUES(?,?)').bind(user.id,player.id).run();
   const link=await env.DB.prepare('SELECT player FROM account_players WHERE user_id=?').bind(user.id).first();
   if(!link || link.player!==player.id) fail('This leaderboard name is already linked to another account.',409);
  }
  async function ensureProfile(user) {
   let r=await api('/rest/v1/account_profiles?user_id=eq.'+encodeURIComponent(user.id),undefined,null,true,'GET');
   if(!r.ok) fail('Profile service unavailable.',503);
   if(r.data?.length) return r.data[0];
   const requested=user.user_metadata?.username;
   let username=typeof requested==='string'&&/^[A-Za-z0-9]{1,14}$/.test(requested)&&/[A-Za-z]/.test(requested)?requested:'Player'+user.id.replaceAll('-','').slice(0,8);
   r=await api('/rest/v1/account_profiles',{user_id:user.id,username,namekey:username.toLowerCase()},null,true,'POST',{'Prefer':'return=representation'});
   if(r.status===409) { username='Player'+user.id.replaceAll('-','').slice(0,8);r=await api('/rest/v1/account_profiles',{user_id:user.id,username,namekey:username.toLowerCase()},null,true,'POST',{'Prefer':'return=representation'}); }
   if(!r.ok||!r.data?.length) fail('Could not create account profile.',503);
   return r.data[0];
  }
  if(path==='/account/health' && request.method==='GET') {
   const profiles=await api('/rest/v1/account_profiles?select=user_id&limit=0',undefined,null,true,'GET');
   const saves=await api('/rest/v1/cloud_saves?select=user_id&limit=0',undefined,null,true,'GET');
   await env.DB.prepare('SELECT id FROM account_challenges LIMIT 0').first();
   await env.DB.prepare('SELECT id FROM account_sessions LIMIT 0').first();
   return reply({ready:profiles.ok&&saves.ok},profiles.ok&&saves.ok?200:503);
  }
  if(path==='/account/profile' && request.method==='GET') {const a=await authenticated();return reply(await ensureProfile(a.user));}
  if(request.method!=='POST') return reply({error:'Not found'},404);
  const raw=await request.text();if(new TextEncoder().encode(raw).length>140000) return reply({error:'Request too large'},413);
  let body;try{body=JSON.parse(raw);}catch{return reply({error:'Invalid request'},400);}
  if(!body||typeof body!=='object'||Array.isArray(body)) return reply({error:'Invalid request'},400);
  if(path==='/account/public-profile') {
   const username=typeof body.username==='string'?body.username.normalize('NFC'):'';
   if(username.length>14 || !/^[\p{L}\p{Nd}]+$/u.test(username) || !/\p{L}/u.test(username)) fail('Invalid player name.');
   const score=await env.DB.prepare('SELECT p.username,s.player,s.meters,s.updated,c.charms,ap.user_id FROM players p JOIN scores s ON s.player=p.id LEFT JOIN score_charms c ON c.player=s.player LEFT JOIN account_players ap ON ap.player=p.id WHERE p.namekey=?').bind(username.toLowerCase()).first();
   if(!score) fail('Player not found.',404);
   const ahead=await env.DB.prepare('SELECT COUNT(*) AS total FROM scores WHERE meters>? OR (meters=? AND (updated<? OR (updated=? AND player<?)))').bind(score.meters,score.meters,score.updated,score.updated,score.player).first();
   const result={username:score.username,meters:score.meters,rank:ahead.total+1,achievements:-1,achievementTotal:12};
   if(score.charms) { try { const c=JSON.parse(score.charms); if(Array.isArray(c)&&c.length===3&&c.every(v=>typeof v==='string')) result.charms=c; } catch {} }
   if(score.user_id) {
    // Only the aggregate is public; never return the cloud snapshot or account identifier.
    try {
     const save=await api('/rest/v1/cloud_saves?user_id=eq.'+encodeURIComponent(score.user_id)+'&select=snapshot',undefined,null,true,'GET');
     const snapshot=save.ok && save.data?.[0]?.snapshot;
     if(snapshot?.version===1 && Array.isArray(snapshot.entries)) {
      const ids=new Set(['Bluey','Breeze','Bouncy','Bravy','Volty','Marinee','Loki','Goldy','Candy','Sky','Galaxy']);
      const earned=new Set();
      const foundCreators=new Set();
      for(const e of snapshot.entries) if(e?.kind===0 && e.value==='1' && typeof e.key==='string') {
       if(e.key.startsWith('Achievement.') && ids.has(e.key.slice(12))) earned.add(e.key);
       if(CREATOR_KEYS.has(e.key)) foundCreators.add(e.key);
      }
      result.achievements=earned.size+(foundCreators.size===CREATOR_KEYS.size?1:0);
     }
    } catch {}
   }
   return reply(result);
  }
  if(path==='/account/login' || path==='/account/register') {
   const email=typeof body.email==='string'?body.email.trim().toLowerCase():'';
   const password=typeof body.password==='string'?body.password:'';
   const signup=path.endsWith('/register');
   if(!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)||email.length>254||password.length<8||password.length>1024) fail(signup?'Use a valid email and a password of at least 8 characters.':'Invalid email or password.',signup?400:401);
   if(env.LOGIN_LIMIT && !(await env.LOGIN_LIMIT.limit({key:'email:'+await digest(email)})).success) fail('Too many attempts. Try again later.',429);
   let user;
   if(signup) {
    const username=typeof body.username==='string'?body.username:'';
    if(!/^[A-Za-z0-9]{1,14}$/.test(username)||!/[A-Za-z]/.test(username)) fail('Username must contain 1-14 letters/numbers and at least one letter.');
    const exists=await api('/rest/v1/account_profiles?namekey=eq.'+encodeURIComponent(username.toLowerCase()),undefined,null,true,'GET');
    if(!exists.ok) fail('Account service unavailable.',503);
    const player=await env.DB.prepare('SELECT id,email FROM players WHERE namekey=?').bind(username.toLowerCase()).first();
    const linked=player ? await env.DB.prepare('SELECT user_id FROM account_players WHERE player=?').bind(player.id).first() : null;
    const ownsLegacy=player && !linked && player.email.trim().toLowerCase()===email;
    if(exists.data?.length || (player && !ownsLegacy)) fail('Username is already taken.',409);
    const result=await api('/auth/v1/signup',{email,password,data:{username}});
    if(!result.ok) fail('Could not register. Check your details or try signing in.',400);
    if(result.data?.access_token) fail('Email confirmation must be enabled before registration can be used.',503);
    user=result.data?.user||result.data;
    if(!user?.id||!user.identities?.length) fail('Email already in use or registration unavailable. Try signing in.');
   } else {
    const result=await api('/auth/v1/token?grant_type=password',{email,password});
    if(!result.ok||!result.data?.user?.id) fail('Invalid email or password.',401);
    user=result.data.user;
    const sent=await api('/auth/v1/otp',{email,create_user:false});
    if(!sent.ok) fail('Could not send a security code. Please try again later.',429);
   }
   const challenge=random();
   await env.DB.prepare('DELETE FROM account_challenges WHERE expires<?').bind(Date.now()).run();
   await env.DB.prepare('INSERT INTO account_challenges(id,user_id,email,purpose,expires) VALUES(?,?,?,?,?)').bind(await digest(challenge),user.id,email,signup?'signup':'email',Date.now()+10*60*1000).run();
   return reply({challenge,email});
  }
  if(path==='/account/resend') {
   const challenge=typeof body.challenge==='string'?body.challenge:'';
   if(!/^[a-f0-9]{64}$/.test(challenge)) fail('Verification expired. Start again.',401);
   const id=await digest(challenge);
   const row=await env.DB.prepare('SELECT user_id,email,purpose FROM account_challenges WHERE id=? AND used=0 AND attempts<5 AND expires>?').bind(id,Date.now()).first();
   if(!row) fail('Verification expired. Start again.',401);
   if(env.LOGIN_LIMIT && !(await env.LOGIN_LIMIT.limit({key:'email:'+await digest(row.email)})).success) fail('Too many attempts. Try again later.',429);
   const sent=row.purpose==='signup'
    ? await api('/auth/v1/resend',{type:'signup',email:row.email})
    : await api('/auth/v1/otp',{email:row.email,create_user:false});
   if(!sent.ok) fail('Could not resend the code. Please wait and try again.',429);
   const updated=await env.DB.prepare('UPDATE account_challenges SET expires=? WHERE id=? AND used=0 AND attempts<5 RETURNING id').bind(Date.now()+10*60*1000,id).first();
   if(!updated) fail('Verification expired. Start again.',401);
   return reply({ok:true});
  }
  if(path==='/account/verify') {
   const challenge=typeof body.challenge==='string'?body.challenge:'';
   const code=typeof body.code==='string'?body.code:'';
   if(!/^[a-f0-9]{64}$/.test(challenge)||!/^\d{6,12}$/.test(code)) fail('Invalid or expired security code.',401);
   const id=await digest(challenge);
   const row=await env.DB.prepare('UPDATE account_challenges SET attempts=attempts+1 WHERE id=? AND used=0 AND attempts<5 AND expires>? RETURNING *').bind(id,Date.now()).first();
   if(!row) fail('Invalid or expired security code. Sign in again.',401);
   const result=await api('/auth/v1/verify',{email:row.email,token:code,type:row.purpose});
   if(!result.ok||result.data?.user?.id!==row.user_id) fail('Invalid or expired security code.',401);
   const consumed=await env.DB.prepare('UPDATE account_challenges SET used=1 WHERE id=? AND used=0 RETURNING id').bind(id).first();
   if(!consumed) fail('This code was already used.',401);
   return reply(await authorize(result.data));
  }
  if(path==='/account/google') {
   const a=await authenticated(false);
   if(!a.jwt.amr?.some(v=>v.method==='oauth')||!a.user.identities?.some(v=>v.provider==='google')) fail('Complete Google sign-in first.',401);
   const profile=await ensureProfile(a.user);
   await env.DB.prepare('INSERT INTO account_sessions(id,user_id,expires) VALUES(?,?,?) ON CONFLICT(id) DO UPDATE SET expires=excluded.expires').bind(await digest(a.jwt.session_id),a.user.id,Date.now()+SESSION_LIFETIME).run();
   return reply(profile);
  }
  if(path==='/account/rename') {
   const a=await authenticated();
   const username=typeof body.username==='string'?body.username.trim():'';
   if(!/^[A-Za-z0-9]{1,14}$/.test(username)||!/[A-Za-z]/.test(username)) fail('Username must contain 1-14 letters/numbers and at least one letter.');
   const profile=await ensureProfile(a.user);
   const existing=await api('/rest/v1/account_profiles?namekey=eq.'+encodeURIComponent(username.toLowerCase()),undefined,null,true,'GET');
   if(!existing.ok) fail('Account service unavailable.',503);
   if(existing.data?.some(p=>p.user_id!==a.user.id)) fail('Username is already taken.',409);
   const occupied=await env.DB.prepare('SELECT id FROM players WHERE namekey=?').bind(username.toLowerCase()).first();
   const link=await env.DB.prepare('SELECT player FROM account_players WHERE user_id=?').bind(a.user.id).first();
   const previous=link ? await env.DB.prepare('SELECT username,namekey FROM players WHERE id=?').bind(link.player).first() : null;
   if(link && !previous) fail('Leaderboard profile unavailable.',503);
   if(occupied && (!link || occupied.id!==link.player)) fail('Username is already taken.',409);
   if(link) {
    try { await env.DB.prepare('UPDATE players SET username=?,namekey=? WHERE id=?').bind(username,username.toLowerCase(),link.player).run(); }
    catch { fail('Username is already taken.',409); }
   }
   const changed=await api('/rest/v1/account_profiles?user_id=eq.'+encodeURIComponent(a.user.id),{username,namekey:username.toLowerCase()},null,true,'PATCH',{'Prefer':'return=representation'});
   if(!changed.ok || !changed.data?.length) {
    if(link) await env.DB.prepare('UPDATE players SET username=?,namekey=? WHERE id=?').bind(previous.username,previous.namekey,link.player).run();
    fail(changed.status===409?'Username is already taken.':'Could not update username.',changed.status===409?409:503);
   }
   return reply({username});
  }
  if(path==='/account/ranking') {
   const a=await authenticated();
   const score=await env.DB.prepare('SELECT s.player,s.meters,s.updated,c.charms FROM scores s JOIN account_players ap ON ap.player=s.player LEFT JOIN score_charms c ON c.player=s.player WHERE ap.user_id=?').bind(a.user.id).first();
   if(!score) return reply({rank:0,meters:0});
   const ahead=await env.DB.prepare('SELECT COUNT(*) AS total FROM scores WHERE meters>? OR (meters=? AND (updated<? OR (updated=? AND player<?)))').bind(score.meters,score.meters,score.updated,score.updated,score.player).first();
   const result={rank:ahead.total+1,meters:score.meters};
   if(score.charms) { try { result.charms=JSON.parse(score.charms); } catch {} }
   return reply(result);
  }
  if(path==='/account/logout') {const a=await authenticated();await env.DB.prepare('DELETE FROM account_sessions WHERE id=?').bind(await digest(a.jwt.session_id)).run();return reply({ok:true});}
  if(path==='/account/cloud/read'||path==='/account/cloud/write') {
   const a=await authenticated();
   const unsupported = new Set([...(body.p_creators===true ? [] : CREATOR_KEYS), ...(body.p_creator_marble===true ? [] : ['Store.Creator'])]);
   if(path.endsWith('/read')) {
    const result=await api('/rest/v1/cloud_saves?user_id=eq.'+encodeURIComponent(a.user.id)+'&select=revision,snapshot,updated_at',undefined,null,true,'GET');
    if(!result.ok) fail('Cloud save unavailable.',503);
    if(unsupported.size===0) return reply(result.data);
    return reply(result.data.map(r=>({...r,snapshot:r.snapshot && Array.isArray(r.snapshot.entries) ? {...r.snapshot,entries:r.snapshot.entries.filter(e=>!unsupported.has(e?.key))} : r.snapshot})));
   }
   let snapshot=body.p_snapshot; const rev=body.p_expected_revision;
   if(!Number.isSafeInteger(rev)||rev<0||!snapshot||snapshot.version!==1||!Array.isArray(snapshot.entries)||snapshot.entries.length>256||new TextEncoder().encode(JSON.stringify(snapshot)).length>131072) fail('Invalid save.');
   if(unsupported.size>0) {
    // Previous game versions cannot read these keys. Keep server-side progress when they save.
    snapshot={...snapshot,entries:snapshot.entries.filter(e=>!unsupported.has(e?.key))};
    if(rev>0) {
     const prior=await api('/rest/v1/cloud_saves?user_id=eq.'+encodeURIComponent(a.user.id)+'&revision=eq.'+rev+'&select=revision,snapshot',undefined,null,true,'GET');
     if(!prior.ok) fail('Cloud save unavailable.',503);
     if(!prior.data?.length) return reply([]);
     const entries=prior.data[0].snapshot?.entries;
     if(!Array.isArray(entries)) fail('Cloud save unavailable.',503);
     snapshot.entries.push(...entries.filter(e=>unsupported.has(e?.key)));
    }
    if(snapshot.entries.length>256 || new TextEncoder().encode(JSON.stringify(snapshot)).length>131072) fail('Invalid save.');
   }
   const result=rev===0
    ? await api('/rest/v1/cloud_saves?on_conflict=user_id',{user_id:a.user.id,snapshot},null,true,'POST',{'Prefer':'resolution=ignore-duplicates,return=representation'})
    : await api('/rest/v1/cloud_saves?user_id=eq.'+encodeURIComponent(a.user.id)+'&revision=eq.'+rev,{snapshot,revision:rev+1,updated_at:new Date().toISOString()},null,true,'PATCH',{'Prefer':'return=representation'});
   if(!result.ok) fail('Cloud save unavailable.',503);
   return reply(result.data.map(r=>({revision:r.revision,updated_at:r.updated_at})));
  }
  return reply({error:'Not found'},404);
 }catch(e){return reply({error:e.status?e.message:'Account service unavailable. Try again later.'},e.status||503);}
}
export async function verifiedAccountPlayer(request,env,fetcher=fetch) {
 const check=await handleAccount(new Request(new URL('/account/profile',request.url),{headers:request.headers}),env,fetcher);
 if(!check?.ok) return null;
 const profile=await check.json();
 const token=(request.headers.get('Authorization')||'').replace(/^Bearer /,'');
 const user=await fetcher(URL_BASE+'/auth/v1/user',{headers:{apikey:PUBLIC_KEY,Authorization:'Bearer '+token}});
 if(!user.ok) return null;const data=await user.json();
 return {id:data.id,username:profile.username,email:data.email};
}

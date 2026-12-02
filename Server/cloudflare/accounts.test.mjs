import { test } from 'node:test';
import assert from 'node:assert/strict';
import { DatabaseSync } from 'node:sqlite';
import { readFileSync } from 'node:fs';
import { handleAccount } from './accounts.js';

const jwt=(uid,sid,method='password')=>'e30.'+Buffer.from(JSON.stringify({sub:uid,session_id:sid,amr:[{method}]})).toString('base64url')+'.test';
function fixture() {
 const db=new DatabaseSync(':memory:');db.exec(readFileSync(new URL('./schema.sql',import.meta.url),'utf8'));db.exec(readFileSync(new URL('./accounts-schema.sql',import.meta.url),'utf8'));
 const env={SUPABASE_SERVICE_ROLE_KEY:'server-only-test-key',DB:{prepare(sql){return {args:[],bind(...args){this.args=args;return this;},async first(){return db.prepare(sql).get(...this.args)||null;},async run(){return db.prepare(sql).run(...this.args);}}}}};
 const profiles=new Map();const calls=[];const tokens=new Map();const cloud=new Map();
 const user={id:'user-1',email:'player@example.com',user_metadata:{username:'PlayerOne'},identities:[{provider:'email'}]};
 const passwordToken=jwt(user.id,'password-session');const otpToken=jwt(user.id,'otp-session');const googleToken=jwt(user.id,'google-session','oauth');
 tokens.set(passwordToken,user);tokens.set(otpToken,user);tokens.set(googleToken,{...user,identities:[{provider:'google'}]});
 const session=token=>({access_token:token,refresh_token:'refresh',expires_in:3600,user});
 const fetcher=async(url,options)=>{
  const u=new URL(url);const body=options.body?JSON.parse(options.body):null;calls.push({path:u.pathname,body,options});
  if(u.pathname==='/auth/v1/token')return body.password==='correct-password'?Response.json(session(passwordToken)):Response.json({error:'bad'},{status:400});
  if(u.pathname==='/auth/v1/otp'||u.pathname==='/auth/v1/resend')return Response.json({});
  if(u.pathname==='/auth/v1/verify')return body.token==='123456'?Response.json(session(otpToken)):Response.json({error:'bad'},{status:403});
  if(u.pathname==='/auth/v1/user'){const token=options.headers.Authorization?.slice(7);return tokens.has(token)?Response.json(tokens.get(token)):Response.json({error:'bad'},{status:401});}
  if(u.pathname==='/auth/v1/signup')return Response.json(user);
  if(u.pathname==='/rest/v1/account_profiles'){
   assert.equal(options.headers.apikey,env.SUPABASE_SERVICE_ROLE_KEY);
   if(options.method==='GET')return Response.json([...profiles.values()].filter(p=>u.searchParams.has('user_id')?p.user_id===u.searchParams.get('user_id').slice(3):p.namekey===u.searchParams.get('namekey')?.slice(3)));
   if(options.method==='PATCH'){const uid=u.searchParams.get('user_id').slice(3);const prior=profiles.get(uid);if(!prior)return Response.json([]);const updated={...prior,...body};profiles.set(uid,updated);return Response.json([updated]);}
   profiles.set(body.user_id,body);return Response.json([body]);
  }
  if(u.pathname==='/rest/v1/cloud_saves'){
   assert.equal(options.headers.apikey,env.SUPABASE_SERVICE_ROLE_KEY);
   const uid=u.searchParams.get('user_id')?.slice(3)||body?.user_id;
   if(options.method==='GET'){const row=cloud.get(uid);const rev=u.searchParams.get('revision');return Response.json(row && (!rev || row.revision===Number(rev.slice(3)))?[row]:[]);}
   if(options.method==='POST'){if(cloud.has(uid))return Response.json([]);cloud.set(uid,{...body,revision:1});return Response.json([cloud.get(uid)]);}
   if(options.method==='PATCH'){if(cloud.get(uid)?.revision!==Number(u.searchParams.get('revision').slice(3)))return Response.json([]);cloud.set(uid,{...cloud.get(uid),...body});return Response.json([cloud.get(uid)]);}
  }
  throw Error('unexpected route '+url);
 };
 const send=(path,body={},token=null)=>handleAccount(new Request('https://example.com/account/'+path,{method:'POST',headers:{'Content-Type':'application/json',...(token?{Authorization:'Bearer '+token}:{})},body:JSON.stringify(body)}),env,fetcher);
 return {env,db,send,calls,profiles,cloud,user,otpToken,passwordToken,googleToken};
}

test('wrong or missing password never sends a code and never exposes a session',async()=>{
 const f=fixture();let r=await f.send('login',{email:f.user.email,password:'wrong-password'});assert.equal(r.status,401);assert.match((await r.json()).error,/Invalid email or password/);
 r=await f.send('login',{email:f.user.email,password:'short'});assert.equal(r.status,401);
 assert.equal(f.calls.filter(c=>c.path==='/auth/v1/otp').length,0);
});
test('password alone cannot read/write cloud; password + OTP authorizes the verified session',async()=>{
 const f=fixture();assert.equal((await f.send('cloud/read',{},f.passwordToken)).status,401);
 const r=await f.send('login',{email:f.user.email,password:'correct-password'});assert.equal(r.status,200);const challenge=await r.json();assert.equal(challenge.access_token,undefined);assert.equal(f.calls.filter(c=>c.path==='/auth/v1/otp').length,1);
 let verified=await f.send('verify',{challenge:challenge.challenge,code:'000000'});assert.equal(verified.status,401);
 verified=await f.send('verify',{challenge:challenge.challenge,code:'123456'});assert.equal(verified.status,200);const session=await verified.json();assert.equal(session.access_token,f.otpToken);assert.equal(session.user.user_metadata.username,'PlayerOne');
 assert.equal((await f.send('cloud/read',{},f.otpToken)).status,200);
 assert.equal((await f.send('cloud/read',{},f.passwordToken)).status,401);
 assert.equal((await f.send('verify',{challenge:challenge.challenge,code:'123456'})).status,401);
});
test('challenge attempts, expiry and user mismatch are enforced',async()=>{
 const f=fixture();let r=await f.send('login',{email:f.user.email,password:'correct-password'});const {challenge}=await r.json();
 for(let i=0;i<5;i++)assert.equal((await f.send('verify',{challenge,code:'000000'})).status,401);
 assert.equal((await f.send('verify',{challenge,code:'123456'})).status,401);
 r=await f.send('login',{email:f.user.email,password:'correct-password'});const another=await r.json();f.db.prepare("UPDATE account_challenges SET user_id='different-user' WHERE used=0 AND attempts=0").run();
 assert.equal((await f.send('verify',{challenge:another.challenge,code:'123456'})).status,401);
 f.db.prepare('UPDATE account_challenges SET expires=0').run();
 assert.equal((await f.send('verify',{challenge:another.challenge,code:'123456'})).status,401);
});
test('cloud writes are owned by verified user and use compare-and-swap revisions',async()=>{
 const f=fixture();await f.send('google',{},f.googleToken);
 const snapshot={version:1,entries:[]};let r=await f.send('cloud/write',{user_id:'victim',p_expected_revision:0,p_snapshot:snapshot},f.googleToken);
 assert.equal(r.status,200);assert.equal((await r.json())[0].revision,1);assert.equal(f.cloud.has('victim'),false);assert.equal(f.cloud.has(f.user.id),true);
 r=await f.send('cloud/write',{p_expected_revision:0,p_snapshot:snapshot},f.googleToken);assert.deepEqual(await r.json(),[]);
 r=await f.send('cloud/write',{p_expected_revision:1,p_snapshot:snapshot},f.googleToken);assert.equal((await r.json())[0].revision,2);
 assert.equal((await f.send('cloud/write',{p_expected_revision:-1,p_snapshot:snapshot},f.googleToken)).status,400);
 await f.send('logout',{},f.googleToken);assert.equal((await f.send('cloud/read',{},f.googleToken)).status,401);
});
test('Google authorization rejects password sessions, registration enforces 8 characters',async()=>{
 const f=fixture();assert.equal((await f.send('google',{},f.passwordToken)).status,401);
 assert.equal((await f.send('register',{email:f.user.email,password:'short',username:'Name'})).status,400);
 assert.equal((await f.send('register',{email:f.user.email,password:'long-password',username:'###'})).status,400);
});
test('account service fails closed without the server secret',async()=>{
 const r=await handleAccount(new Request('https://example.com/account/login',{method:'POST',body:'{}'}),{});assert.equal(r.status,503);
});

test('registration sends the signup confirmation flow and still withholds session until code',async()=>{
 const f=fixture();let r=await f.send('register',{email:f.user.email,password:'eight-plus-password',username:'PlayerOne'});
 assert.equal(r.status,200);const body=await r.json();assert.ok(body.challenge);assert.equal(body.access_token,undefined);
 assert.equal(f.calls.filter(c=>c.path==='/auth/v1/otp').length,0);
 r=await f.send('verify',{challenge:body.challenge,code:'123456'});assert.equal(r.status,200);
 assert.equal(f.calls.find(c=>c.path==='/auth/v1/verify').body.type,'signup');
});

test('legacy name is reclaimed only after email verification and cannot be claimed by another account',async()=>{
 const f=fixture(); f.user.user_metadata.username='Duck';
 f.db.prepare('INSERT INTO players(username,namekey,email,tokenhash) VALUES(?,?,?,?)').run('Duck','duck','Player@Example.com','old-token-hash');
 f.db.prepare('INSERT INTO scores(player,marble,meters,updated) VALUES(?,?,?,?)').run(1,'Bluey',420,1);
 const base={email:f.user.email,password:'correct-password',username:'duck'};
 assert.equal((await f.send('register',{...base,email:'other@example.com'})).status,409);
 const registration=await f.send('register',base); assert.equal(registration.status,200);
 const {challenge}=await registration.json();
 assert.equal(f.db.prepare('SELECT * FROM account_players').all().length,0);
 assert.equal((await f.send('verify',{challenge,code:'000000'})).status,401);
 assert.equal(f.db.prepare('SELECT * FROM account_players').all().length,0);
 assert.equal((await f.send('verify',{challenge,code:'123456'})).status,200);
 assert.equal(f.db.prepare('SELECT player FROM account_players WHERE user_id=?').get(f.user.id).player,1);
 assert.deepEqual(await (await f.send('ranking',{},f.otpToken)).json(),{rank:1,meters:420});
 assert.equal((await f.send('register',base)).status,409);
});
test('legacy name already linked or held by an account cannot be registered',async()=>{
 const f=fixture();
 f.db.prepare('INSERT INTO players(username,namekey,email,tokenhash) VALUES(?,?,?,?)').run('Duck','duck',f.user.email,'old-token-hash');
 const base={email:f.user.email,password:'correct-password',username:'Duck'};
 f.db.prepare('INSERT INTO account_players(user_id,player) VALUES(?,?)').run('existing-user',1);
 assert.equal((await f.send('register',base)).status,409);
 f.db.prepare('DELETE FROM account_players').run();
 f.profiles.set('existing-user',{user_id:'existing-user',username:'Duck',namekey:'duck'});
 assert.equal((await f.send('register',base)).status,409);
});

test('account ranking uses the complete leaderboard and stable tie order',async()=>{
 const f=fixture(); await f.send('google',{},f.googleToken);
 assert.deepEqual(await (await f.send('ranking',{},f.googleToken)).json(),{rank:0,meters:0});
 f.db.prepare('INSERT INTO players(username,namekey,email,tokenhash) VALUES(?,?,?,?)').run('One','one','a@b.c','a');
 f.db.prepare('INSERT INTO players(username,namekey,email,tokenhash) VALUES(?,?,?,?)').run('Two','two','a@b.c','b');
 f.db.prepare('INSERT INTO scores(player,marble,meters,updated) VALUES(?,?,?,?)').run(1,'Bluey',100,1);
 f.db.prepare('INSERT INTO scores(player,marble,meters,updated) VALUES(?,?,?,?)').run(2,'Bluey',100,2);
 f.db.prepare('INSERT INTO account_players(user_id,player) VALUES(?,?)').run(f.user.id,2);
 assert.deepEqual(await (await f.send('ranking',{},f.googleToken)).json(),{rank:2,meters:100});
 assert.equal((await f.send('ranking',{},f.passwordToken)).status,401);
});

test('renaming updates the verified account and linked leaderboard while preserving its score',async()=>{
 const f=fixture(); await f.send('google',{},f.googleToken);
 f.db.prepare('INSERT INTO players(username,namekey,email,tokenhash) VALUES(?,?,?,?)').run('PlayerOne','playerone',f.user.email,'hash');
 f.db.prepare('INSERT INTO scores(player,marble,meters,updated) VALUES(?,?,?,?)').run(1,'Bluey',420,1);
 f.db.prepare('INSERT INTO account_players(user_id,player) VALUES(?,?)').run(f.user.id,1);
 assert.equal((await f.send('rename',{username:'NewName'},f.passwordToken)).status,401);
 assert.equal((await f.send('rename',{username:'bad name'},f.googleToken)).status,400);
 let r=await f.send('rename',{username:'NewName'},f.googleToken);assert.equal(r.status,200);
 assert.equal((await r.json()).username,'NewName');assert.equal(f.profiles.get(f.user.id).username,'NewName');
 assert.equal(f.db.prepare('SELECT username FROM players WHERE id=1').get().username,'NewName');
 assert.deepEqual(await (await f.send('ranking',{},f.googleToken)).json(),{rank:1,meters:420});
 f.db.prepare('INSERT INTO players(username,namekey,email,tokenhash) VALUES(?,?,?,?)').run('Taken','taken','other@example.com','hash2');
 assert.equal((await f.send('rename',{username:'Taken'},f.googleToken)).status,409);
 assert.equal(f.profiles.get(f.user.id).username,'NewName');
});

test('verified sessions survive restarts and extend on use, while expired and signed-out sessions fail',async()=>{
 const f=fixture();
 await f.send('google',{},f.googleToken);
 let row=f.db.prepare('SELECT expires FROM account_sessions WHERE user_id=?').get(f.user.id);
 assert.ok(row.expires > Date.now()+29*24*60*60*1000);
 f.db.prepare('UPDATE account_sessions SET expires=? WHERE user_id=?').run(Date.now()+1000,f.user.id);
 assert.equal((await f.send('cloud/read',{},f.googleToken)).status,200);
 row=f.db.prepare('SELECT expires FROM account_sessions WHERE user_id=?').get(f.user.id);
 assert.ok(row.expires > Date.now()+29*24*60*60*1000);
 f.db.prepare('UPDATE account_sessions SET expires=0 WHERE user_id=?').run(f.user.id);
 assert.equal((await f.send('cloud/read',{},f.googleToken)).status,401);
 await f.send('google',{},f.googleToken); await f.send('logout',{},f.googleToken);
 assert.equal((await f.send('cloud/read',{},f.googleToken)).status,401);
});

test('ranking returns recorded charms only when the score has them',async()=>{
 const f=fixture(); await f.send('google',{},f.googleToken);
 f.db.prepare('INSERT INTO players(username,namekey,email,tokenhash) VALUES(?,?,?,?)').run('PlayerOne','playerone',f.user.email,'rank-token');
 f.db.prepare('INSERT INTO scores(player,marble,meters,updated) VALUES(?,?,?,?)').run(1,'Bluey',420,1);
 f.db.prepare('INSERT INTO account_players(user_id,player) VALUES(?,?)').run(f.user.id,1);
 assert.deepEqual(await (await f.send('ranking',{},f.googleToken)).json(),{rank:1,meters:420});
 f.db.prepare('INSERT INTO score_charms(player,charms) VALUES(?,?)').run(1,JSON.stringify(['Store.Magnet','','Store.Pixie']));
 assert.deepEqual(await (await f.send('ranking',{},f.googleToken)).json(),{rank:1,meters:420,charms:['Store.Magnet','','Store.Pixie']});
});

test('public leaderboard profile exposes only score, rank, charms, and achievement aggregate',async()=>{
 const f=fixture();
 f.db.prepare('INSERT INTO players(username,namekey,email,tokenhash) VALUES(?,?,?,?)').run('Duck','duck','private@example.com','private-token');
 f.db.prepare('INSERT INTO players(username,namekey,email,tokenhash) VALUES(?,?,?,?)').run('Other','other','other@example.com','another-token');
 f.db.prepare('INSERT INTO scores(player,marble,meters,updated) VALUES(?,?,?,?)').run(1,'Bluey',100,2);
 f.db.prepare('INSERT INTO scores(player,marble,meters,updated) VALUES(?,?,?,?)').run(2,'Loki',100,1);
 f.db.prepare('INSERT INTO score_charms(player,charms) VALUES(?,?)').run(1,JSON.stringify(['Store.Pixie','','Store.Magnet']));
 f.db.prepare('INSERT INTO account_players(user_id,player) VALUES(?,?)').run(f.user.id,1);
 f.cloud.set(f.user.id,{snapshot:{version:1,entries:[
  {key:'Achievement.Bluey',value:'1',kind:0},{key:'Achievement.Bluey',value:'1',kind:0},
  {key:'Achievement.Sky',value:'1',kind:0},{key:'Achievement.Galaxy',value:'0',kind:0},
  {key:'Achievement.Unknown',value:'1',kind:0},{key:'SaveCoins',value:'999',kind:0},
  {key:'Accounts.Session',value:'private',kind:1}
 ]}});
 let r=await f.send('public-profile',{username:'DUCK'});assert.equal(r.status,200);
 assert.deepEqual(await r.json(),{username:'Duck',meters:100,rank:2,achievements:2,achievementTotal:12,charms:['Store.Pixie','','Store.Magnet']});
 assert.equal((await f.send('public-profile',{username:'missing'})).status,404);
 assert.equal((await f.send('public-profile',{username:'bad name'})).status,400);
 r=await f.send('public-profile',{username:'Other'});assert.deepEqual(await r.json(),{username:'Other',meters:100,rank:1,achievements:-1,achievementTotal:12});
 f.cloud.clear();r=await f.send('public-profile',{username:'Duck'});assert.equal((await r.json()).achievements,-1);
});

test('resending uses the existing verification challenge without granting a session',async()=>{
 const f=fixture();
 let r=await f.send('register',{email:f.user.email,password:'correct-password',username:'PlayerOne'});
 const {challenge}=await r.json();
 r=await f.send('resend',{challenge});assert.equal(r.status,200);assert.deepEqual(await r.json(),{ok:true});
 const resend=f.calls.find(c=>c.path==='/auth/v1/resend');assert.deepEqual(resend.body,{type:'signup',email:f.user.email});
 assert.equal((await f.send('cloud/read',{},f.passwordToken)).status,401);
 assert.equal((await f.send('verify',{challenge,code:'123456'})).status,200);
 assert.equal((await f.send('resend',{challenge})).status,401);
 const g=fixture();r=await g.send('login',{email:g.user.email,password:'correct-password'});const login=await r.json();
 assert.equal((await g.send('resend',{challenge:login.challenge})).status,200);
 assert.equal(g.calls.filter(c=>c.path==='/auth/v1/otp').length,2);
 g.db.prepare('UPDATE account_challenges SET expires=0').run();
 assert.equal((await g.send('resend',{challenge:login.challenge})).status,401);
});

test('public achievement count awards the creator achievement only for five different creators',async()=>{
 const f=fixture();
 f.db.prepare('INSERT INTO players(username,namekey,email,tokenhash) VALUES(?,?,?,?)').run('Duck','duck','player@example.com','token');
 f.db.prepare('INSERT INTO scores(player,marble,meters,updated) VALUES(?,?,?,?)').run(1,'Bluey',100,1);
 f.db.prepare('INSERT INTO account_players(user_id,player) VALUES(?,?)').run(f.user.id,1);
 const entries=['Combii','Toast','Isbh','Lastafaidor'].map(id=>({key:'Creators.Seen.'+id,value:'1',kind:0}));
 entries.push({key:'Creators.Seen.Combii',value:'1',kind:0});
 f.cloud.set(f.user.id,{snapshot:{version:1,entries}});
 let body=await (await f.send('public-profile',{username:'Duck'})).json();assert.equal(body.achievements,0);assert.equal(body.achievementTotal,12);
 entries.push({key:'Creators.Seen.Sammy',value:'1',kind:0});
 body=await (await f.send('public-profile',{username:'Duck'})).json();assert.equal(body.achievements,1);
});

test('older clients cannot erase discovered creators when they save',async()=>{
 const f=fixture();await f.send('google',{},f.googleToken);
 const snapshot={version:1,entries:[{key:'SaveCoins',value:'100',kind:0},{key:'Creators.Seen.Combii',value:'1',kind:0},{key:'Creators.Seen.Toast',value:'1',kind:0}]};
 let r=await f.send('cloud/write',{p_expected_revision:0,p_creators:true,p_snapshot:snapshot},f.googleToken);assert.equal(r.status,200);
 let legacy=await (await f.send('cloud/read',{},f.googleToken)).json();assert.deepEqual(legacy[0].snapshot.entries,[snapshot.entries[0]]);
 let modern=await (await f.send('cloud/read',{p_creators:true},f.googleToken)).json();assert.equal(modern[0].snapshot.entries.length,3);
 r=await f.send('cloud/write',{p_expected_revision:1,p_snapshot:{version:1,entries:[{key:'SaveCoins',value:'75',kind:0}]}},f.googleToken);
 assert.equal((await r.json())[0].revision,2);assert.equal(f.cloud.get(f.user.id).snapshot.entries.length,3);
 assert.equal(f.cloud.get(f.user.id).snapshot.entries.find(e=>e.key==='SaveCoins').value,'75');
 r=await f.send('cloud/write',{p_expected_revision:1,p_snapshot:{version:1,entries:[]}},f.googleToken);assert.deepEqual(await r.json(),[]);
});

test('creator marble purchases survive saves from earlier clients',async()=>{
 const f=fixture();await f.send('google',{},f.googleToken);
 const snapshot={version:1,entries:[{key:'SaveCoins',value:'100',kind:0},{key:'Store.Creator',value:'1',kind:0},{key:'Creators.Seen.Toast',value:'1',kind:0}]};
 let r=await f.send('cloud/write',{p_expected_revision:0,p_creators:true,p_creator_marble:true,p_snapshot:snapshot},f.googleToken);assert.equal(r.status,200);
 let old=await (await f.send('cloud/read',{p_creators:true},f.googleToken)).json();assert.equal(old[0].snapshot.entries.some(e=>e.key==='Store.Creator'),false);assert.equal(old[0].snapshot.entries.some(e=>e.key==='Creators.Seen.Toast'),true);
 r=await f.send('cloud/write',{p_expected_revision:1,p_creators:true,p_snapshot:old[0].snapshot},f.googleToken);assert.equal((await r.json())[0].revision,2);
 let modern=await (await f.send('cloud/read',{p_creators:true,p_creator_marble:true},f.googleToken)).json();assert.equal(modern[0].snapshot.entries.find(e=>e.key==='Store.Creator').value,'1');
});

import { test } from 'node:test';
import assert from 'node:assert/strict';
import worker from './worker.js';

test('accepts a Candy record and rejects invalid scores', async () => {
  let batches = 0;
  const db = {
    prepare(sql) {
      return {
        bind() { return this; },
        async first() { return { id: 1, username: 'Player', email: 'player@example.com' }; }
      };
    },
    async batch(statements) { batches++; assert.equal(statements.length, 4); }
  };
  const env = { DB: db };
  const ctx = { waitUntil() {} };
  const send = body => worker.fetch(new Request('https://example.com/scores', {
    method: 'POST', headers: { Authorization: 'Bearer token', 'Content-Type': 'application/json' },
    body: JSON.stringify(body)
  }), env, ctx);
  const run = { runId: '9774748eb3b7492c8abc90f42b0d708c', marble: 'Candy', meters: 6967 };
  assert.equal((await send(run)).status, 200);
  assert.equal(batches, 1);
  assert.equal((await send({ ...run, marble: 'Creator' })).status, 200);
  assert.equal((await send({ ...run, marble: 'Unknown' })).status, 400);
  assert.equal((await send({ ...run, meters: 0 })).status, 400);
  assert.equal(batches, 2);
});

test('Google callback is uncached, self contained, and does not reflect query strings', async () => {
  const response = await worker.fetch(new Request('https://example.com/account/callback?code=%3Cscript%3Eattack%3C/script%3E'), {}, {});
  assert.equal(response.status, 200);
  assert.equal(response.headers.get('Cache-Control'), 'no-store');
  assert.equal(response.headers.get('Referrer-Policy'), 'no-referrer');
  assert.match(response.headers.get('Content-Security-Policy'), /frame-ancestors 'none'/);
  const page = await response.text();
  assert.match(page, /history.replaceState/);
  assert.doesNotMatch(page, /attack/);
  assert.doesNotMatch(page, /<script src=/);
});

test('charms follow the best score, with retries and old clients kept compatible', async () => {
  const { DatabaseSync } = await import('node:sqlite');
  const { readFileSync } = await import('node:fs');
  const db = new DatabaseSync(':memory:');
  db.exec(readFileSync(new URL('./schema.sql',import.meta.url),'utf8'));
  const token='legacy-token';
  const tokenHash=Buffer.from(await crypto.subtle.digest('SHA-256',new TextEncoder().encode(token))).toString('hex');
  db.prepare('INSERT INTO players(username,namekey,email,tokenhash) VALUES(?,?,?,?)').run('Player','player','player@example.com',tokenHash);
  const d1={prepare(sql){ return {sql,args:[],bind(...args){this.args=args;return this;},async first(){return db.prepare(sql).get(...this.args)||null;}}; }, async batch(stmts){db.exec('BEGIN');try{for(const s of stmts)db.prepare(s.sql).run(...s.args);db.exec('COMMIT');}catch(e){db.exec('ROLLBACK');throw e;}}};
  const send=body=>worker.fetch(new Request('https://example.com/scores',{method:'POST',headers:{Authorization:'Bearer '+token,'Content-Type':'application/json'},body:JSON.stringify(body)}),{DB:d1},{waitUntil(){}});
  const run=(id,meters,charms,known=true)=>({runId:id.toString(16).padStart(32,'0'),marble:'Bluey',meters,charmsRecorded:known,charms});
  const selected=['Store.Pixie','','Store.Magnet'];
  assert.equal((await send(run(1,100,selected))).status,200);
  assert.equal(db.prepare('SELECT charms FROM score_charms').get().charms,JSON.stringify(selected));
  assert.equal((await send(run(2,90,['Store.Dash','','']))).status,200);
  assert.equal((await send(run(3,100,['Store.Dash','','']))).status,200);
  assert.equal(db.prepare('SELECT charms FROM score_charms').get().charms,JSON.stringify(selected));
  assert.equal((await send(run(4,200,['Store.Dash','','']))).status,200);
  assert.equal(db.prepare('SELECT charms FROM score_charms').get().charms,JSON.stringify(['Store.Dash','','']));
  assert.equal((await send(run(4,300,selected))).status,200);
  assert.equal(db.prepare('SELECT meters FROM scores').get().meters,200);
  assert.equal((await send(run(5,300,['invalid','','']))).status,400);
  assert.equal((await send(run(5,300,['Store.Pixie','Store.Pixie','']))).status,400);
  assert.equal((await send(run(5,300,null,false))).status,200);
  assert.equal(db.prepare('SELECT charms FROM score_charms').get().charms,null);
});

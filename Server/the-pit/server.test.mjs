import { test } from 'node:test';
import assert from 'node:assert/strict';
import { createPitServer, validName } from './server.mjs';

test('registration, personal records, rankings and private top-one notifications', async () => {
  const sent = [];
  const app = createPitServer({ dbPath: ':memory:', sendEmail: async body => { sent.push(body); } });
  await new Promise(resolve => app.server.listen(0, '127.0.0.1', resolve));
  const base = `http://127.0.0.1:${app.server.address().port}`;
  const post = async (path, body, token) => fetch(base + path, { method: 'POST', headers: { 'Content-Type': 'application/json', ...(token ? { Authorization: `Bearer ${token}` } : {}) }, body: JSON.stringify(body) });
  try {
    assert.equal(validName('123'), false); assert.equal(validName('A123'), true); assert.equal(validName('A!'), false);
    assert.equal(validName('A'.repeat(15)), false); assert.equal(validName('É2'), true);
    assert.equal((await post('/players', { username: '123', email: 'a@b.com' })).status, 400);
    const a = await (await post('/players', { username: 'Player1', email: 'private@example.com' })).json();
    const b = await (await post('/players', { username: 'Player2', email: 'second@example.com' })).json();
    assert.equal((await post('/players', { username: 'player1', email: 'other@example.com' })).status, 409);
    const run = (n, meters, marble = 'Bluey') => ({ runId: n.toString(16).padStart(32, '0'), meters, marble });
    assert.equal((await post('/scores', run(1, 100))).status, 401);
    assert.equal((await post('/scores', run(1, -1), a.token)).status, 400);
    await post('/scores', run(1, 100), a.token); await app.drain();
    await post('/scores', run(1, 100), a.token); // duplicate must not send again
    await post('/scores', run(2, 90), a.token); // lower score must not overwrite
    await post('/scores', run(3, 100), b.token); // tied top is not a new record
    await post('/scores', run(4, 200, 'Loki'), b.token); await app.drain();
    assert.equal(sent.length, 2); assert.match(sent[1], /Player2/); assert.match(sent[1], /second@example.com/);
    const ranking = await (await fetch(base + '/scores')).json();
    assert.deepEqual(ranking.scores.map(s => s.meters), [200, 100]);
    assert.equal(ranking.scores[0].marble, 'Loki');
    assert.ok(!JSON.stringify(ranking).includes('@')); assert.ok(!JSON.stringify(ranking).includes('token'));
    assert.equal((await post('/players/1', { username: 'Changed' }, a.token)).status, 404);
  } finally { await app.close(); }
});

test('failed email delivery is retained and retried', async () => {
  let fail = true; let deliveries = 0;
  const app = createPitServer({ dbPath: ':memory:', sendEmail: async () => { if (fail) throw Error(); deliveries++; } });
  app.db.prepare('INSERT INTO outbox(body) VALUES(?)').run('test');
  await app.drain(); assert.equal(deliveries, 0);
  fail = false; await app.drain(); await app.drain(); assert.equal(deliveries, 1);
  await app.close();
});

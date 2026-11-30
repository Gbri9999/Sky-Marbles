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
    async batch(statements) { batches++; assert.equal(statements.length, 3); }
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
  assert.equal((await send({ ...run, marble: 'Unknown' })).status, 400);
  assert.equal((await send({ ...run, meters: 0 })).status, 400);
  assert.equal(batches, 1);
});

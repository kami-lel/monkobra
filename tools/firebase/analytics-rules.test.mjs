import assert from 'node:assert/strict';
import { test } from 'node:test';

// Requires the local demo project; these tests never contact production.
const host = process.env.FIRESTORE_EMULATOR_HOST;
const authHost = process.env.FIREBASE_AUTH_EMULATOR_HOST;
assert.ok(host && authHost, 'Run through firebase emulators:exec');
const root = 'projects/demo-monkobra/databases/(default)/documents';
const api = `http://${host}/v1/${root}`;
const authApi = `http://${authHost}/identitytoolkit.googleapis.com/v1`;
const sessionStart = '2026-12-02_10_30_00';

async function request(url, body, token, method = 'POST') {
  const headers = { 'Content-Type': 'application/json' };
  if (token) headers.Authorization = `Bearer ${token}`;
  return fetch(url, {
    method,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
  });
}

async function player() {
  const response = await request(`${authApi}/accounts:signUp?key=demo-api-key`,
    { returnSecureToken: true });
  assert.equal(response.status, 200);
  return response.json();
}

function runFields(uid, overrides = {}) {
  const fields = {
    uid: { stringValue: uid },
    sessionStart: { stringValue: sessionStart },
    run: { integerValue: '1' },
    appVersion: { stringValue: '1.0.0' },
    source: { stringValue: 'release' },
    platform: { stringValue: 'WindowsPlayer' },
    json: { stringValue: '{}' },
    ...overrides,
  };
  for (const key of Object.keys(fields)) {
    if (fields[key] === undefined) delete fields[key];
  }
  return fields;
}

// Server time fills updatedAt, so the rule's request.time check passes.
function runCommit(docId, fields) {
  return { writes: [{
    update: {
      name: `${root}/analyticsRuns/${docId}`,
      fields,
    },
    updateMask: { fieldPaths: Object.keys(fields) },
    updateTransforms: [{
      fieldPath: 'updatedAt', setToServerValue: 'REQUEST_TIME',
    }],
  }] };
}

function runId(uid, run = 1, start = sessionStart) {
  return `${uid}_${start}_${run}`;
}

test('analytics run writes: own create and update, fields, paths', async () => {
  await fetch(`http://${host}/emulator/v1/projects/demo-monkobra/databases/(default)/documents`,
    { method: 'DELETE' });
  const owner = await player();
  const other = await player();
  const id = runId(owner.localId);

  // Own create and update succeed with the exact field set.
  const created = await request(`${api}:commit`,
    runCommit(id, runFields(owner.localId)), owner.idToken);
  assert.equal(created.status, 200, await created.text());
  const updated = await request(`${api}:commit`,
    runCommit(id, runFields(owner.localId, {
      json: { stringValue: '{"runs":2}' },
    })), owner.idToken);
  assert.equal(updated.status, 200, await updated.text());

  // Every Design field value is accepted when valid.
  for (const source of ['editor', 'development', 'release']) {
    const response = await request(`${api}:commit`,
      runCommit(runId(owner.localId, 2), runFields(owner.localId, {
        run: { integerValue: '2' },
        source: { stringValue: source },
      })), owner.idToken);
    assert.equal(response.status, 200, `${source}: ${await response.text()}`);
  }

  const forbidden = [
    ['anonymous create', runCommit(runId(owner.localId, 9),
      runFields(owner.localId)), undefined],
    ['foreign uid in own path', runCommit(runId(other.localId, 1),
      runFields(owner.localId)), owner.idToken],
    ['write as other player', runCommit(runId(other.localId, 1),
      runFields(other.localId)), owner.idToken],
    ['path not matching fields', runCommit(runId(owner.localId, 5),
      runFields(owner.localId)), owner.idToken],
    ['sessionStart bad format', runCommit(
      runId(owner.localId, 3, '2026-12-02 10:30:00'),
      runFields(owner.localId, {
        sessionStart: { stringValue: '2026-12-02 10:30:00' },
      })), owner.idToken],
    ['run zero', runCommit(runId(owner.localId, 0),
      runFields(owner.localId, { run: { integerValue: '0' } })),
      owner.idToken],
    ['unknown source', runCommit(runId(owner.localId, 4),
      runFields(owner.localId, { run: { integerValue: '4' },
        source: { stringValue: 'cheat' } })), owner.idToken],
    ['extra field', runCommit(runId(owner.localId, 6),
      runFields(owner.localId, { run: { integerValue: '6' },
        score: { integerValue: '999' } })), owner.idToken],
    ['missing field', runCommit(runId(owner.localId, 7),
      runFields(owner.localId, { run: { integerValue: '7' },
        platform: undefined })), owner.idToken],
    ['oversize json', runCommit(runId(owner.localId, 8),
      runFields(owner.localId, { run: { integerValue: '8' },
        json: { stringValue: 'x'.repeat(500001) } })), owner.idToken],
  ];
  for (const [label, body, token] of forbidden) {
    const response = await request(`${api}:commit`, body, token);
    assert.equal(response.status, 403, `${label}: ${await response.text()}`);
  }

  // Updating another player's run is refused.
  const foreignUpdate = await request(`${api}:commit`,
    runCommit(id, runFields(owner.localId, {
      json: { stringValue: '{"hacked":true}' },
    })), other.idToken);
  assert.equal(foreignUpdate.status, 403);

  // Deleting an own run is refused.
  const deletion = await request(
    `${api}/analyticsRuns/${id}`, undefined, owner.idToken, 'DELETE');
  assert.equal(deletion.status, 403);
});

test('analytics run reads: reader only, readers collection closed', async () => {
  const writer = await player();
  const reader = await player();
  const id = runId(writer.localId, 1);
  // The emulator's "owner" token bypasses rules: it seeds the data.
  const seed = await request(`${api}:commit`,
    runCommit(id, runFields(writer.localId)), 'owner');
  assert.equal(seed.status, 200, await seed.text());
  const readerDoc = `${api}/analyticsReaders/${reader.localId}`;
  const grant = await request(readerDoc, { fields: {
    enabled: { booleanValue: true } } }, 'owner', 'PATCH');
  assert.equal(grant.status, 200, await grant.text());

  const runUrl = `${api}/analyticsRuns/${id}`;
  const runQuery = `${api}/analyticsRuns:runQuery`;
  const listQuery = { structuredQuery: {
    from: [{ collectionId: 'analyticsRuns' }] } };

  // A reader reads a run by ID and lists runs.
  const byId = await request(runUrl, undefined, reader.idToken, 'GET');
  assert.equal(byId.status, 200, await byId.text());
  const listed = await request(runQuery, listQuery, reader.idToken);
  assert.equal(listed.status, 200, await listed.text());

  // A signed-in non-reader and an anonymous client read nothing.
  const outsider = await player();
  for (const token of [outsider.idToken, undefined]) {
    const denied = await request(runUrl, undefined, token, 'GET');
    assert.equal(denied.status, 403, await denied.text());
    const deniedList = await request(runQuery, listQuery, token);
    assert.equal(deniedList.status, 403, await deniedList.text());
  }

  // The writer, not listed as reader, cannot read their own runs back.
  const ownerRead = await request(runUrl, undefined, writer.idToken, 'GET');
  assert.equal(ownerRead.status, 403);

  // Clients can neither read nor write analyticsReaders.
  const selfRead = await request(
    `${api}/analyticsReaders/${reader.localId}`,
    undefined, reader.idToken, 'GET');
  assert.equal(selfRead.status, 403);
  const selfGrant = await request(
    `${api}/analyticsReaders/${outsider.localId}`,
    { fields: { enabled: { booleanValue: true } } },
    outsider.idToken, 'PATCH');
  assert.equal(selfGrant.status, 403);
  const anonGrant = await request(
    `${api}/analyticsReaders/${outsider.localId}`,
    { fields: { enabled: { booleanValue: true } } }, undefined, 'PATCH');
  assert.equal(anonGrant.status, 403);
});

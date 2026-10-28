// Firestore Rules tests. They need the emulator:
//   firebase emulators:exec --project lumo-dev "npm --prefix functions test"
// Without FIRESTORE_EMULATOR_HOST they are skipped (plain `npm test` still runs the unit tests).
import { after, before, beforeEach, describe, test } from 'node:test';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import {
  assertFails,
  assertSucceeds,
  initializeTestEnvironment,
  RulesTestEnvironment,
} from '@firebase/rules-unit-testing';
import { doc, getDoc, setDoc, updateDoc, deleteDoc, serverTimestamp } from 'firebase/firestore';

const emulator = process.env.FIRESTORE_EMULATOR_HOST;
let env: RulesTestEnvironment;

describe('firestore.rules', { skip: !emulator && 'FIRESTORE_EMULATOR_HOST is not set' }, () => {
  before(async () => {
    const [host, port] = (emulator as string).split(':');
    env = await initializeTestEnvironment({
      projectId: 'lumo-rules-test',
      firestore: { rules: readFileSync(join(__dirname, '..', '..', '..', '..', 'firebase', 'firestore.rules'), 'utf8'), host, port: Number(port) },
    });
  });

  after(async () => {
    await env?.cleanup();
  });

  beforeEach(async () => {
    await env.clearFirestore();
    await env.withSecurityRulesDisabled(async (ctx) => {
      const db = ctx.firestore();
      await setDoc(doc(db, 'players/alice'), { displayName: 'Cesur Martı 42', ageBand: '13plus', costume: 'default', flags: { banned: false } });
      await setDoc(doc(db, 'players/alice/ledger/e1'), { delta: 10, reason: 'level' });
      await setDoc(doc(db, 'leaderboards/level:01-03:v1/entries/alice'), { score: 200432, moves: 2 });
      await setDoc(doc(db, 'daily/2026-10-28'), { par: 5 });
    });
  });

  const alice = () => env.authenticatedContext('alice').firestore();
  const bob = () => env.authenticatedContext('bob').firestore();
  const guest = () => env.unauthenticatedContext().firestore();

  test('players: owner reads, others do not', async () => {
    await assertSucceeds(getDoc(doc(alice(), 'players/alice')));
    await assertFails(getDoc(doc(bob(), 'players/alice')));
    await assertFails(getDoc(doc(guest(), 'players/alice')));
  });

  test('players: only costume and lastSeenAt may change', async () => {
    await assertSucceeds(updateDoc(doc(alice(), 'players/alice'), { costume: 'pirate', lastSeenAt: serverTimestamp() }));
    await assertFails(updateDoc(doc(alice(), 'players/alice'), { displayName: 'Typed Name' }));
    await assertFails(updateDoc(doc(alice(), 'players/alice'), { ageBand: 'under13', costume: 'x' }));
    await assertFails(updateDoc(doc(alice(), 'players/alice'), { 'flags.banned': true }));
    await assertFails(updateDoc(doc(bob(), 'players/alice'), { costume: 'pirate' }));
    // Players are created by Functions.
    await assertFails(setDoc(doc(bob(), 'players/bob'), { displayName: 'x' }));
    await assertFails(deleteDoc(doc(alice(), 'players/alice')));
  });

  test('cloud save: owner with a valid shape', async () => {
    const save = { schemaVersion: 1, progress: { '01-01': { stars: 3 } }, settings: { sound: true }, updatedAt: serverTimestamp() };
    await assertSucceeds(setDoc(doc(alice(), 'players/alice/save/main'), save));
    await assertSucceeds(getDoc(doc(alice(), 'players/alice/save/main')));
    await assertFails(setDoc(doc(bob(), 'players/alice/save/main'), save));
    await assertFails(getDoc(doc(bob(), 'players/alice/save/main')));
    // Unknown key: no personal data can ride along.
    await assertFails(setDoc(doc(alice(), 'players/alice/save/main'), { ...save, email: 'a@b.c' }));
    await assertFails(setDoc(doc(alice(), 'players/alice/save/main'), { ...save, schemaVersion: '1' }));
    // Only save/main exists.
    await assertFails(setDoc(doc(alice(), 'players/alice/save/other'), save));
  });

  test('ledger: owner reads, nobody writes', async () => {
    await assertSucceeds(getDoc(doc(alice(), 'players/alice/ledger/e1')));
    await assertFails(getDoc(doc(bob(), 'players/alice/ledger/e1')));
    await assertFails(setDoc(doc(alice(), 'players/alice/ledger/e2'), { delta: 1000, reason: 'cheat' }));
    await assertFails(updateDoc(doc(alice(), 'players/alice/ledger/e1'), { delta: 1000 }));
  });

  test('entitlements and meta are closed to clients', async () => {
    await assertFails(setDoc(doc(alice(), 'players/alice/entitlements/all_islands'), { active: true }));
    await assertFails(getDoc(doc(alice(), 'players/alice/meta/rate')));
  });

  test('leaderboards: signed-in players read, nobody writes', async () => {
    await assertSucceeds(getDoc(doc(bob(), 'leaderboards/level:01-03:v1/entries/alice')));
    await assertFails(getDoc(doc(guest(), 'leaderboards/level:01-03:v1/entries/alice')));
    await assertFails(setDoc(doc(alice(), 'leaderboards/level:01-03:v1/entries/alice'), { score: 1 }));
    await assertFails(setDoc(doc(alice(), 'leaderboards/level:01-03:v1'), { meta: {} }));
  });

  test('daily and duels: read only', async () => {
    await assertSucceeds(getDoc(doc(alice(), 'daily/2026-10-28')));
    await assertFails(setDoc(doc(alice(), 'daily/2026-10-29'), { par: 1 }));
    await assertFails(setDoc(doc(alice(), 'duels/ABC234'), { levelId: '01-01' }));
    await assertFails(setDoc(doc(alice(), 'duels/ABC234/results/alice'), { moves: 1 }));
  });

  test('unlisted collections are closed', async () => {
    await assertFails(setDoc(doc(alice(), 'chat/room1'), { text: 'hi' }));
    await assertFails(getDoc(doc(alice(), 'admin/config')));
  });
});

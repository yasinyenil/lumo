import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync } from 'node:fs';
import { join } from 'node:path';
import { loadLevel } from '../src/levels';
import { levelBoardId, LEVEL_BOARD, validateReplay } from '../src/replay';
import { Move, MoveKind, parseLevel } from '../src/sim';
import { SubmitScoreInput } from '../src/submitScore';

const LEVELS = join(__dirname, '..', '..', 'levels');
const tap = (piece: number): Move => ({ piece, kind: MoveKind.Rotate, arg: 0 });

// docs/05 example: two "\" mirrors that both need flipping, par 2.
const DOC_EXAMPLE = parseLevel({
  id: '01-03', version: 1, island: 1, size: { w: 5, h: 7 }, par: 2,
  pieces: [
    { type: 'source', x: 0, y: 3, dir: 'E', fixed: true },
    { type: 'mirror', x: 2, y: 3, state: 1 },
    { type: 'wall', x: 2, y: 0 },
    { type: 'mirror', x: 2, y: 6, state: 1 },
    { type: 'lamp', x: 4, y: 6 },
  ],
});

test('a correct solution is accepted and scored moves first, then time', () => {
  const r = validateReplay(DOC_EXAMPLE, 1, [tap(1), tap(3)], 4_321);
  assert.deepEqual(r, { ok: true, moves: 2, timeMs: 4_321, score: 2 * 100_000 + 432 });
});

test('extra moves are fine, they only cost score', () => {
  const r = validateReplay(DOC_EXAMPLE, 1, [tap(1), tap(1), tap(1), tap(3)], 10_000);
  assert.equal(r.ok, true);
});

test('rejections', () => {
  assert.deepEqual(validateReplay(DOC_EXAMPLE, 2, [tap(1), tap(3)], 5_000), { ok: false, reason: 'version_mismatch', suspicious: false });
  assert.deepEqual(validateReplay(DOC_EXAMPLE, 1, [tap(1)], 5_000), { ok: false, reason: 'not_solved', suspicious: true });
  assert.deepEqual(validateReplay(DOC_EXAMPLE, 1, [tap(0), tap(1), tap(3)], 5_000), { ok: false, reason: 'illegal_move', suspicious: true }, 'fixed source');
  assert.deepEqual(validateReplay(DOC_EXAMPLE, 1, [tap(1), tap(3)], 299), { ok: false, reason: 'too_fast', suspicious: true });
  assert.deepEqual(validateReplay(DOC_EXAMPLE, 1, [tap(1), tap(3)], 3 * 60 * 60 * 1000), { ok: false, reason: 'too_slow', suspicious: false });
  assert.deepEqual(validateReplay(DOC_EXAMPLE, 1, new Array(501).fill(tap(1)), 1e6), { ok: false, reason: 'too_many_moves', suspicious: true });
  assert.deepEqual(validateReplay(DOC_EXAMPLE, 1, [{ piece: 1, kind: MoveKind.Wait, arg: 0 }, tap(1), tap(3)], 5_000),
    { ok: false, reason: 'illegal_move', suspicious: true }, 'no clock in this level');
});

test('a stale par below the real minimum is caught', () => {
  const stale = { ...DOC_EXAMPLE, par: 3 };
  assert.deepEqual(validateReplay(stale, 1, [tap(1), tap(3)], 5_000), { ok: false, reason: 'below_par', suspicious: true });
});

test('every shipped level loads from functions/levels', () => {
  let n = 0;
  for (const island of readdirSync(LEVELS)) {
    for (const f of readdirSync(join(LEVELS, island))) {
      const level = loadLevel(f.replace('.json', ''), LEVELS);
      assert.ok(level, f);
      assert.ok(level.par > 0, `${f} has a par`);
      n++;
    }
  }
  assert.ok(n >= 15, `only ${n} levels`);
});

test('board ids', () => {
  assert.equal(levelBoardId('03-07', 2), 'level:03-07:v2');
  assert.match('level:03-M2:v1', LEVEL_BOARD);
  assert.doesNotMatch('daily:2026-10-26', LEVEL_BOARD);
});

test('request schema', () => {
  const ok = {
    boardId: 'level:01-03:v1', levelId: '01-03', levelVersion: 1, timeMs: 4000, clientBuild: 12,
    moves: [{ piece: 1, kind: 0, arg: 0 }, { piece: -1, kind: 3, arg: 0 }],
  };
  assert.equal(SubmitScoreInput.safeParse(ok).success, true);
  assert.equal(SubmitScoreInput.safeParse({ ...ok, levelId: '../../etc' }).success, false);
  assert.equal(SubmitScoreInput.safeParse({ ...ok, levelId: '06-N1' }).success, false, 'night levels have no leaderboard');
  assert.equal(SubmitScoreInput.safeParse({ ...ok, moves: [{ piece: 1, kind: 9, arg: 0 }] }).success, false);
  assert.equal(SubmitScoreInput.safeParse({ ...ok, timeMs: 1.5 }).success, false);
  assert.equal(SubmitScoreInput.safeParse({ ...ok, extra: 'name' }).success, true, 'unknown keys are dropped by zod');
});

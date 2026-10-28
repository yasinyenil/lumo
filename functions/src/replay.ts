import { apply, buildCells, initialStates, leaderboardScore, Level, Move, trace } from './sim';

/** Human limit: nobody makes a move faster than this on average (docs/07, step 6). */
export const MIN_MS_PER_MOVE = 150;
export const MAX_TIME_MS = 2 * 60 * 60 * 1000;
export const MAX_MOVES = 500;

export type RejectReason =
  | 'version_mismatch'
  | 'too_many_moves'
  | 'illegal_move'
  | 'not_solved'
  | 'below_par'
  | 'too_fast'
  | 'too_slow';

export type ReplayResult =
  | { ok: true; moves: number; timeMs: number; score: number }
  | { ok: false; reason: RejectReason; suspicious: boolean };

/**
 * Replays a submitted solution on the server's copy of the level (docs/07 "submitScore doğrulama", steps 3-6).
 * Pure: no Firestore, so it is unit-tested and shared by daily, weekly and duel boards.
 */
export function validateReplay(level: Level, levelVersion: number, moves: Move[], timeMs: number): ReplayResult {
  if (levelVersion !== level.version) return { ok: false, reason: 'version_mismatch', suspicious: false };
  if (moves.length > MAX_MOVES) return { ok: false, reason: 'too_many_moves', suspicious: true };

  const cells = buildCells(level);
  const states = initialStates(level);
  for (const move of moves) {
    if (!apply(level, cells, states, move)) return { ok: false, reason: 'illegal_move', suspicious: true };
  }
  if (!trace(level, cells, states).solved) return { ok: false, reason: 'not_solved', suspicious: true };

  // The solver's par is the minimum; fewer moves cannot happen with a legal replay, so this means the level files
  // differ (stale par) or something is badly wrong. Either way it must not reach the board.
  if (level.par >= 0 && moves.length < level.par) return { ok: false, reason: 'below_par', suspicious: true };
  if (timeMs < moves.length * MIN_MS_PER_MOVE) return { ok: false, reason: 'too_fast', suspicious: true };
  if (timeMs > MAX_TIME_MS) return { ok: false, reason: 'too_slow', suspicious: false };

  return { ok: true, moves: moves.length, timeMs, score: leaderboardScore(moves.length, timeMs) };
}

/** Board ids: level:01-03:v1 | daily:2026-10-26 | weekly:2026-W44 (docs/07). */
export const LEVEL_BOARD = /^level:(\d{2}-(?:\d{2}|M\d+)):v(\d+)$/;

export function levelBoardId(levelId: string, version: number): string {
  return `level:${levelId}:v${version}`;
}

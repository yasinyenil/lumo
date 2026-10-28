import { getFirestore, FieldValue, Timestamp, Transaction } from 'firebase-admin/firestore';
import { HttpsError, onCall } from 'firebase-functions/v2/https';
import { logger } from 'firebase-functions';
import { z } from 'zod';
import { loadLevel } from './levels';
import { LEVEL_BOARD, MAX_MOVES, validateReplay } from './replay';
import { MoveKind } from './sim';

export const RATE_LIMIT_PER_MINUTE = 10;

/** Request: { boardId, levelId, levelVersion, moves, timeMs, clientBuild } (docs/07). */
export const SubmitScoreInput = z.object({
  boardId: z.string().regex(LEVEL_BOARD),
  levelId: z.string().regex(/^\d{2}-(\d{2}|M\d+)$/),
  levelVersion: z.number().int().min(1),
  moves: z
    .array(
      z.object({
        piece: z.number().int().min(-1).max(255),
        kind: z.nativeEnum(MoveKind),
        arg: z.number().int().min(0).max(10_000),
      }),
    )
    .max(MAX_MOVES),
  timeMs: z.number().int().min(0),
  clientBuild: z.number().int().min(0),
});

export type SubmitScoreInput = z.infer<typeof SubmitScoreInput>;

export interface SubmitScoreResult {
  status: 'accepted' | 'rejected';
  improved?: boolean;
  reason?: string;
}

/**
 * Validates a story-level score and keeps the player's best on leaderboards/{boardId}/entries/{uid}.
 * Daily and weekly boards reuse validateReplay with their own level source and time window.
 */
export const submitScore = onCall({ enforceAppCheck: true, region: 'europe-west1' }, async (req): Promise<SubmitScoreResult> => {
  const uid = req.auth?.uid;
  if (!uid) throw new HttpsError('unauthenticated', 'sign in first');

  const parsed = SubmitScoreInput.safeParse(req.data);
  if (!parsed.success) throw new HttpsError('invalid-argument', 'bad request');
  const input = parsed.data;

  const board = LEVEL_BOARD.exec(input.boardId);
  if (!board || board[1] !== input.levelId || Number(board[2]) !== input.levelVersion)
    throw new HttpsError('invalid-argument', 'board does not match level');

  const db = getFirestore();
  const playerRef = db.doc(`players/${uid}`);
  const player = await playerRef.get();
  if (!player.exists) throw new HttpsError('failed-precondition', 'unknown player');
  if (player.get('flags.banned') === true) throw new HttpsError('permission-denied', 'banned');

  await checkRateLimit(uid);

  const level = loadLevel(input.levelId);
  if (!level) return { status: 'rejected', reason: 'unknown_level' };

  const result = validateReplay(level, input.levelVersion, input.moves, input.timeMs);
  if (!result.ok) {
    if (result.suspicious) {
      logger.warn('submitScore rejected', { uid, levelId: input.levelId, reason: result.reason });
      await playerRef.set({ flags: { suspicious: FieldValue.increment(1) } }, { merge: true });
    }
    return { status: 'rejected', reason: result.reason };
  }

  const entryRef = db.doc(`leaderboards/${input.boardId}/entries/${uid}`);
  const improved = await db.runTransaction(async (tx: Transaction) => {
    const current = await tx.get(entryRef);
    if (current.exists && (current.get('score') as number) <= result.score) return false;
    tx.set(entryRef, {
      score: result.score,
      moves: result.moves,
      timeMs: result.timeMs,
      displayName: player.get('displayName') ?? '',
      costume: player.get('costume') ?? 'default',
      submittedAt: FieldValue.serverTimestamp(),
    });
    tx.set(
      db.doc(`leaderboards/${input.boardId}`),
      { meta: { type: 'level', levelId: input.levelId, version: input.levelVersion } },
      { merge: true },
    );
    return true;
  });

  return { status: 'accepted', improved };
});

/** At most RATE_LIMIT_PER_MINUTE submissions per player per minute (docs/07, step 7). */
async function checkRateLimit(uid: string): Promise<void> {
  const db = getFirestore();
  const ref = db.doc(`players/${uid}/meta/rate`);
  const minute = Math.floor(Date.now() / 60_000);
  const allowed = await db.runTransaction(async (tx: Transaction) => {
    const snap = await tx.get(ref);
    const sameMinute = snap.exists && snap.get('minute') === minute;
    const count = sameMinute ? (snap.get('count') as number) : 0;
    if (count >= RATE_LIMIT_PER_MINUTE) return false;
    tx.set(ref, { minute, count: count + 1, at: Timestamp.now() });
    return true;
  });
  if (!allowed) throw new HttpsError('resource-exhausted', 'too many submissions');
}

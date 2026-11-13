import { readFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import { Level, parseLevel } from './sim';

/** functions/levels/<island>/<id>.json, copied from unity/Assets/Levels at build time (scripts/copy-levels.mjs). */
const LEVELS_DIR = join(__dirname, '..', '..', 'levels');
// Story (01-03), Master (03-M2) and night (06-N1) levels. Which of them may reach a leaderboard is
// submitScore's input schema's decision (night levels may not, docs/04 "Gece Bulmacaları").
const ID = /^(\d{2})-(\d{2}|M\d+|N\d+)$/;
const cache = new Map<string, Level>();

export function loadLevel(levelId: string, dir: string = LEVELS_DIR): Level | null {
  const m = ID.exec(levelId);
  if (!m) return null;
  const key = `${dir}|${levelId}`;
  const hit = cache.get(key);
  if (hit) return hit;
  const path = join(dir, m[1], `${levelId}.json`);
  if (!existsSync(path)) return null;
  const level = parseLevel(readFileSync(path, 'utf8'));
  cache.set(key, level);
  return level;
}

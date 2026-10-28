import { readFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import { Level, parseLevel } from './sim';

/** functions/levels/<island>/<id>.json, copied from unity/Assets/Levels at build time (scripts/copy-levels.mjs). */
const LEVELS_DIR = join(__dirname, '..', '..', 'levels');
const ID = /^(\d{2})-(\d{2}|M\d+)$/;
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

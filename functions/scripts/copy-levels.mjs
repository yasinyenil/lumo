// Copies the level corpus (single source: unity/Assets/Levels) into functions/levels for the server replay.
import { cpSync, mkdirSync, readdirSync, rmSync, statSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const src = join(here, '..', '..', 'unity', 'Assets', 'Levels');
const dst = join(here, '..', 'levels');

rmSync(dst, { recursive: true, force: true });
let n = 0;
for (const island of readdirSync(src)) {
  const dir = join(src, island);
  if (!statSync(dir).isDirectory()) continue;
  mkdirSync(join(dst, island), { recursive: true });
  for (const f of readdirSync(dir)) {
    if (!f.endsWith('.json')) continue;
    cpSync(join(dir, f), join(dst, island, f));
    n++;
  }
}
console.log(`copied ${n} levels to ${dst}`);

// Replays the C# fixtures (dump/Program.cs) with the TypeScript simulation and requires identical results.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = join(here, '..', '..', '..');
const require = createRequire(import.meta.url);
const sim = require(join(repo, 'functions', 'lib', 'src', 'sim', 'index.js'));
const fixtures = JSON.parse(readFileSync(process.env.PARITY_FIXTURES ?? join(here, '..', 'fixtures.json'), 'utf8'));

const toMove = ([piece, kind, arg]) => ({ piece, kind, arg });

function snapshot(level, cells, states) {
  const beam = sim.trace(level, cells, states);
  return {
    states: [...states],
    solved: beam.solved,
    satisfied: beam.satisfied,
    hits: [...beam.hits.entries()].sort((a, b) => a[0] - b[0]).map(([i, c]) => [i, c, beam.strength.get(i)]),
    segments: beam.segments.map((s) => [s.sx, s.sy, s.ex, s.ey, s.dir, s.color, s.intensity, s.end]),
  };
}

test('fixtures cover the corpus', () => {
  assert.ok(fixtures.length >= 15);
});

for (const fx of fixtures) {
  test(fx.file, () => {
    const level = sim.parseLevel(readFileSync(join(repo, fx.file), 'utf8'));
    const cells = sim.buildCells(level);
    fx.walks.forEach((walk, w) => {
      const states = sim.initialStates(level);
      assert.deepEqual(snapshot(level, cells, states), walk.start, `walk ${w} start`);
      walk.steps.forEach((step, s) => {
        for (const [m, legal] of step.probes)
          assert.equal(sim.isLegal(level, cells, states, toMove(m)), legal, `walk ${w} step ${s} probe ${m}`);
        assert.ok(sim.apply(level, cells, states, toMove(step.move)), `walk ${w} step ${s} move ${step.move} must be legal`);
        assert.deepEqual(snapshot(level, cells, states), step.after, `walk ${w} step ${s} after ${step.move}`);
      });
    });
  });
}

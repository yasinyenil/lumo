# sim-parity

The server replays every submitted solution with `functions/src/sim`, a TypeScript port of `Lumo.Core`.
If the two ever disagree, honest scores get rejected. This check plays seeded random move sequences on every
level in C# (`dump/`), records legality probes, piece states and the full beam after each step, and replays them
in TypeScript (`test/parity.test.mjs`), requiring identical results.

```bash
npm --prefix tools/sim-parity test
```
`fixtures.json` is generated and not committed.

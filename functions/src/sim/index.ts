// TypeScript port of the Lumo.Core simulation (unity/Assets/_Project/Scripts/Core).
// It must behave exactly like the C# code: tools/sim-parity replays the whole level corpus in both and compares.
// When a rule changes in Core, change it here in the same PR (CLAUDE.md, golden rule 2).

export enum Dir { N = 0, E = 1, S = 2, W = 3 }

const DX = [0, 1, 0, -1];
const DY = [1, 0, -1, 0];
const cw = (d: Dir): Dir => ((d + 1) & 3) as Dir;

/** Bit mask of the three primaries; mixing is OR. */
export enum LightColor { None = 0, Red = 1, Yellow = 2, Orange = 3, Blue = 4, Purple = 5, Green = 6, White = 7 }

const COLORS: Record<string, LightColor> = {
  white: LightColor.White, red: LightColor.Red, yellow: LightColor.Yellow, blue: LightColor.Blue,
  orange: LightColor.Orange, green: LightColor.Green, purple: LightColor.Purple,
};

export const satisfies = (required: LightColor, received: LightColor): boolean =>
  required === LightColor.White ? received !== LightColor.None : received === required;

/** Intensity.cs: a source's strength; every ray of the source carries it. */
export enum Intensity { Dim = 0, Soft = 1, Bright = 2 }

const INTENSITIES: Record<string, Intensity> = { bright: Intensity.Bright, soft: Intensity.Soft, dim: Intensity.Dim };

/** SourceState: facing in bits 0-1, dimming steps (0 bright, 1 soft, 2 dim) in bits 2-3. */
const sourceState = (dir: Dir, intensity: Intensity): number => dir | ((Intensity.Bright - intensity) << 2);
const sourceFacing = (state: number): Dir => (state & 3) as Dir;
const sourceIntensity = (state: number): Intensity => (Intensity.Bright - (state >> 2)) as Intensity;
const sourceTurn = (state: number): number => (state & ~3) | ((state + 1) & 3);
const sourceDim = (state: number): number => (state & 3) | ((((state >> 2) + 1) % 3) << 2);

export type PieceType =
  | 'source' | 'lamp' | 'wall' | 'mirror' | 'fog' | 'rotor' | 'prism' | 'glass' | 'slot' | 'ice' | 'portal' | 'timedLamp'
  | 'gate' | 'sisli' | 'shade';

export interface Piece {
  type: PieceType;
  x: number;
  y: number;
  dir: Dir;
  /** Mirror/rotor orientation (0 "/", 1 "\"), ice (0, 1, or 2 = solid), timed lamp phase. */
  state: number;
  color: LightColor;
  fixed: boolean;
  running: boolean;
  pair: string;
  period: number;
  windowFrom: number;
  windowTo: number;
  /** Source: starting intensity. */
  intensity: Intensity;
  /** Source: the player can dim it. */
  dimmable: boolean;
  /** Lamp or gate: weakest light that lights it. */
  minIntensity: Intensity;
  /** Gate: place in the sequence, from 1. */
  order: number;
}

export interface Level {
  id: string;
  version: number;
  island: number;
  width: number;
  height: number;
  par: number;
  slack: number;
  pieces: Piece[];
}

export enum MoveKind { Rotate = 0, Place = 1, Slide = 2, Wait = 3, Dim = 4 }

export interface Move {
  piece: number;
  kind: MoveKind;
  arg: number;
}

export class LevelFormatError extends Error {}

// ---------------------------------------------------------------------------------------------------------------
// Level JSON (same defaults as LevelJson.cs)

const DIRS: Record<string, Dir> = { N: Dir.N, E: Dir.E, S: Dir.S, W: Dir.W };

function int(v: unknown, what: string): number {
  if (typeof v !== 'number' || !Number.isInteger(v)) throw new LevelFormatError(`${what} must be an integer`);
  return v;
}

function bool(v: unknown, fallback: boolean, what: string): boolean {
  if (v === undefined || v === null) return fallback;
  if (typeof v !== 'boolean') throw new LevelFormatError(`${what} must be true or false`);
  return v;
}

function intensity(v: unknown, fallback: Intensity, what: string): Intensity {
  if (v === undefined || v === null) return fallback;
  if (typeof v !== 'string' || !(v in INTENSITIES)) throw new LevelFormatError(`${what}: intensity must be bright, soft or dim`);
  return INTENSITIES[v];
}

function color(v: unknown, fallback: string | null, what: string): LightColor {
  const name = v ?? fallback;
  if (typeof name !== 'string' || !(name in COLORS)) throw new LevelFormatError(`${what}: bad color`);
  return COLORS[name];
}

export function parseLevel(json: string | object): Level {
  const o = (typeof json === 'string' ? JSON.parse(json) : json) as Record<string, unknown>;
  if (!o || typeof o !== 'object') throw new LevelFormatError('level must be an object');
  const size = o.size as Record<string, unknown>;
  const level: Level = {
    id: String(o.id),
    version: o.version === undefined ? 1 : int(o.version, 'version'),
    island: o.island === undefined ? 0 : int(o.island, 'island'),
    width: int(size?.w, 'size.w'),
    height: int(size?.h, 'size.h'),
    par: o.par === undefined ? -1 : int(o.par, 'par'),
    slack: o.slack === undefined ? -1 : int(o.slack, 'slack'),
    pieces: [],
  };
  const pieces = o.pieces;
  if (!Array.isArray(pieces)) throw new LevelFormatError('pieces must be an array');
  pieces.forEach((raw, i) => level.pieces.push(parsePiece(raw as Record<string, unknown>, `piece ${i}`)));
  return level;
}

function parsePiece(p: Record<string, unknown>, ctx: string): Piece {
  const piece: Piece = {
    type: p.type as PieceType, x: int(p.x, `${ctx} x`), y: int(p.y, `${ctx} y`),
    dir: Dir.N, state: 0, color: LightColor.White, fixed: true, running: false, pair: '',
    period: 1, windowFrom: 0, windowTo: 0,
    intensity: Intensity.Bright, dimmable: false, minIntensity: Intensity.Dim, order: 0,
  };
  const dir = (name: unknown, fallback?: string): Dir => {
    const n = name ?? fallback;
    if (typeof n !== 'string' || !(n in DIRS)) throw new LevelFormatError(`${ctx}: bad dir`);
    return DIRS[n];
  };
  switch (piece.type) {
    case 'source':
      piece.dir = dir(p.dir);
      piece.fixed = bool(p.fixed, true, ctx);
      piece.intensity = intensity(p.intensity, Intensity.Bright, ctx);
      piece.dimmable = bool(p.dimmable, false, ctx);
      break;
    case 'lamp':
      piece.color = color(p.color, 'white', ctx);
      piece.minIntensity = intensity(p.needs, Intensity.Dim, ctx);
      break;
    case 'gate':
      piece.color = color(p.color, 'white', ctx);
      piece.minIntensity = intensity(p.needs, Intensity.Dim, ctx);
      piece.order = int(p.order, `${ctx} order`);
      if (piece.order < 1) throw new LevelFormatError(`${ctx}: gate order starts at 1`);
      break;
    case 'wall':
    case 'fog':
    case 'slot':
    case 'sisli':
    case 'shade':
      break;
    case 'mirror':
      piece.state = p.state === undefined ? 0 : int(p.state, `${ctx} state`);
      if (piece.state !== 0 && piece.state !== 1) throw new LevelFormatError(`${ctx}: mirror state must be 0 or 1`);
      piece.fixed = bool(p.fixed, false, ctx);
      break;
    case 'rotor':
      piece.state = p.state === undefined ? 0 : int(p.state, `${ctx} state`);
      if (piece.state !== 0 && piece.state !== 1) throw new LevelFormatError(`${ctx}: rotor state must be 0 or 1`);
      piece.running = bool(p.running, true, ctx);
      piece.fixed = bool(p.fixed, false, ctx);
      break;
    case 'prism':
      piece.dir = dir(p.dir, 'S');
      piece.fixed = bool(p.fixed, false, ctx);
      break;
    case 'glass':
      piece.color = color(p.color, null, ctx);
      if (piece.color === LightColor.White) throw new LevelFormatError(`${ctx}: glass cannot be white`);
      piece.fixed = bool(p.fixed, false, ctx);
      break;
    case 'ice':
      if (p.mirror === undefined || p.mirror === null) piece.state = 2;
      else if (p.mirror === '/') piece.state = 0;
      else if (p.mirror === '\\') piece.state = 1;
      else throw new LevelFormatError(`${ctx}: ice mirror must be "/" or "\\"`);
      piece.fixed = bool(p.fixed, false, ctx);
      break;
    case 'portal':
      if (typeof p.pair !== 'string' || p.pair === '') throw new LevelFormatError(`${ctx}: portal needs a pair`);
      piece.pair = p.pair;
      piece.fixed = bool(p.fixed, true, ctx);
      break;
    case 'timedLamp': {
      piece.color = color(p.color, 'white', ctx);
      piece.period = int(p.period, `${ctx} period`);
      const w = p.window;
      if (!Array.isArray(w) || w.length !== 2) throw new LevelFormatError(`${ctx}: window must be [from, to]`);
      piece.windowFrom = int(w[0], `${ctx} window`);
      piece.windowTo = int(w[1], `${ctx} window`);
      piece.state = p.phase === undefined ? 0 : int(p.phase, `${ctx} phase`);
      const { period, windowFrom: from, windowTo: to, state: phase } = piece;
      if (period < 2 || from < 0 || to < from || to >= period || phase < 0 || phase >= period)
        throw new LevelFormatError(`${ctx}: bad timed lamp`);
      break;
    }
    default:
      throw new LevelFormatError(`${ctx}: unknown piece type '${String(p.type)}'`);
  }
  return piece;
}

// ---------------------------------------------------------------------------------------------------------------
// Piece properties (PieceData.cs, LevelData.cs)

const isMobile = (p: Piece): boolean => p.type === 'glass' || p.type === 'ice' || p.type === 'portal';
const canTouch = (p: Piece): boolean =>
  !p.fixed && (p.type === 'mirror' || p.type === 'source' || p.type === 'rotor' || p.type === 'prism');
const canCarry = (p: Piece): boolean => !p.fixed && (p.type === 'glass' || p.type === 'portal');
const canSlide = (p: Piece): boolean => !p.fixed && p.type === 'ice';
const canDim = (p: Piece): boolean => p.type === 'source' && p.dimmable;
const isTarget = (p: Piece): boolean =>
  p.type === 'lamp' || p.type === 'timedLamp' || p.type === 'gate' || p.type === 'sisli' || p.type === 'shade';
const isAwake = (p: Piece, state: number): boolean =>
  p.type !== 'timedLamp' || (state >= p.windowFrom && state <= p.windowTo);

function tapStateCount(p: Piece): number {
  if (p.type === 'mirror') return 2;
  return 4; // source, prism
}

/** Starting states, with gates already lit at the start latched open (Board.InitialStates). */
export function initialStates(level: Level): number[] {
  const states = level.pieces.map((p) => {
    if (isMobile(p)) return p.y * level.width + p.x;
    switch (p.type) {
      case 'source':
        return sourceState(p.dir, p.intensity);
      case 'prism':
        return p.dir;
      case 'mirror':
        return p.state;
      case 'rotor':
        return (p.state & 1) | (p.running ? 2 : 0);
      case 'timedLamp':
        return p.state;
      default:
        return 0;
    }
  });
  latch(level, buildCells(level), states);
  return states;
}

/** Static cell index (Board.BuildCellIndex): glass, ice and portals are left out, they live in the states. */
export function buildCells(level: Level): number[] {
  const { width: w, height: h } = level;
  if (w <= 0 || h <= 0) throw new LevelFormatError('size must be positive');
  const cells = new Array<number>(w * h).fill(-1);
  level.pieces.forEach((p, i) => {
    if (p.x < 0 || p.y < 0 || p.x >= w || p.y >= h) throw new LevelFormatError(`piece ${i} is outside the grid`);
    if (isMobile(p)) return;
    const c = p.y * w + p.x;
    if (cells[c] >= 0) throw new LevelFormatError(`pieces ${cells[c]} and ${i} share a cell`);
    cells[c] = i;
  });
  level.pieces.forEach((p, i) => {
    if (!isMobile(p)) return;
    level.pieces.forEach((q, j) => {
      if (j !== i && q.x === p.x && q.y === p.y && !(p.type !== 'ice' && q.type === 'slot'))
        throw new LevelFormatError(`pieces ${Math.min(i, j)} and ${Math.max(i, j)} share a cell`);
    });
  });
  level.pieces.forEach((p) => {
    if (p.type !== 'portal') return;
    const same = level.pieces.filter((q) => q.type === 'portal' && q.pair === p.pair).length;
    if (same !== 2) throw new LevelFormatError(`portal pair '${p.pair}' has ${same} portals`);
  });
  const gates = level.pieces.filter((p) => p.type === 'gate').length;
  for (let order = 1; order <= gates; order++) {
    const same = level.pieces.filter((p) => p.type === 'gate' && p.order === order).length;
    if (same !== 1) throw new LevelFormatError(`gates must be numbered 1..${gates} once each`);
  }
  return cells;
}

// ---------------------------------------------------------------------------------------------------------------
// Moves (Rules.cs)

const hasSlots = (level: Level): boolean => level.pieces.some((p) => p.type === 'slot');
const hasClock = (level: Level): boolean => level.pieces.some((p) => p.type === 'timedLamp');

function mobileAt(level: Level, states: number[], cell: number, except: number): number {
  for (let g = 0; g < level.pieces.length; g++)
    if (g !== except && isMobile(level.pieces[g]) && states[g] === cell) return g;
  return -1;
}

export function slideTarget(level: Level, cells: number[], states: number[], piece: number, dir: Dir): number {
  const { width: w, height: h } = level;
  let x = states[piece] % w;
  let y = Math.floor(states[piece] / w);
  for (;;) {
    const nx = x + DX[dir];
    const ny = y + DY[dir];
    if (nx < 0 || ny < 0 || nx >= w || ny >= h) break;
    const c = ny * w + nx;
    if (cells[c] >= 0 || mobileAt(level, states, c, piece) >= 0) break;
    x = nx;
    y = ny;
  }
  return y * w + x;
}

export function isLegal(level: Level, cells: number[], states: number[], move: Move): boolean {
  if (move.kind === MoveKind.Wait) return hasClock(level);
  const i = move.piece;
  if (!Number.isInteger(i) || i < 0 || i >= level.pieces.length) return false;
  const p = level.pieces[i];
  switch (move.kind) {
    case MoveKind.Rotate:
      return canTouch(p);
    case MoveKind.Dim:
      return canDim(p);
    case MoveKind.Slide:
      return canSlide(p) && move.arg >= 0 && move.arg < 4 && slideTarget(level, cells, states, i, move.arg) !== states[i];
    case MoveKind.Place: {
      if (!canCarry(p) || !Number.isInteger(move.arg) || move.arg < 0 || move.arg >= cells.length || move.arg === states[i])
        return false;
      const there = cells[move.arg];
      if (there >= 0 ? level.pieces[there].type !== 'slot' : hasSlots(level)) return false;
      return mobileAt(level, states, move.arg, i) < 0;
    }
    default:
      return false;
  }
}

/** Applies one move and the clock tick after it. Returns false and leaves the states alone if illegal. */
export function apply(level: Level, cells: number[], states: number[], move: Move): boolean {
  if (!isLegal(level, cells, states, move)) return false;
  const pieces = level.pieces;
  const i = move.piece;
  if (move.kind === MoveKind.Place) states[i] = move.arg;
  else if (move.kind === MoveKind.Slide) states[i] = slideTarget(level, cells, states, i, move.arg);
  else if (move.kind === MoveKind.Dim) states[i] = sourceDim(states[i]);
  else if (move.kind === MoveKind.Rotate) {
    if (pieces[i].type === 'rotor') states[i] ^= 2;
    else if (pieces[i].type === 'source') states[i] = sourceTurn(states[i]);
    else states[i] = (states[i] + 1) % tapStateCount(pieces[i]);
  }
  for (let r = 0; r < pieces.length; r++) {
    if (pieces[r].type === 'rotor' && (states[r] & 2) !== 0) states[r] ^= 1;
    else if (pieces[r].type === 'timedLamp') states[r] = (states[r] + 1) % pieces[r].period;
  }
  latch(level, cells, states);
  return true;
}

/** Rules.Latch: opens, in order, every lit gate whose lower-numbered gates are open; stops at the first that is not. */
export function latch(level: Level, cells: number[], states: number[]): void {
  if (!level.pieces.some((p) => p.type === 'gate')) return;
  const beam = trace(level, cells, states);
  for (let order = 1; ; order++) {
    const g = level.pieces.findIndex((p) => p.type === 'gate' && p.order === order);
    if (g < 0) return;
    if (states[g] === 1) continue;
    if (!isLit(level.pieces[g], beam.hits.get(g) ?? LightColor.None, beam.strength.get(g))) return;
    states[g] = 1;
  }
}

// ---------------------------------------------------------------------------------------------------------------
// Beam (BeamTracer.cs)

export enum BeamEnd { Reflected = 0, Blocked = 1, Exited = 2, Faded = 3, Looped = 4, Recolored = 5, Teleported = 6, Split = 7 }

export interface Segment {
  sx: number; sy: number; ex: number; ey: number; dir: Dir; color: LightColor; intensity: Intensity; end: BeamEnd;
}

export interface BeamResult {
  segments: Segment[];
  /** Target piece index -> mixed color that reached it. */
  hits: Map<number, LightColor>;
  /** Target piece index -> strongest intensity that reached it. */
  strength: Map<number, Intensity>;
  /** Number of targets (lamps, gates, Sisli, shades). */
  lampCount: number;
  satisfied: number;
  solved: boolean;
}

const isLit = (p: Piece, received: LightColor, strength: Intensity | undefined): boolean =>
  satisfies(p.color, received) && strength !== undefined && strength >= p.minIntensity;

function isSatisfied(p: Piece, state: number, received: LightColor, strength: Intensity | undefined): boolean {
  switch (p.type) {
    case 'gate': return state === 1;
    case 'sisli': return strength !== undefined && strength <= Intensity.Soft;
    case 'shade': return strength === undefined || strength === Intensity.Dim;
    default: return isAwake(p, state) && isLit(p, received, strength);
  }
}

const FOG_LIMIT = 2;

function reflect(d: Dir, state: number): Dir {
  if (state === 0) return [Dir.E, Dir.N, Dir.W, Dir.S][d];
  return [Dir.W, Dir.S, Dir.E, Dir.N][d];
}

function mirrorOrientation(p: Piece, state: number): number {
  if (p.type === 'rotor') return state & 1;
  if (p.type === 'ice') return p.state;
  return state;
}

function partner(level: Level, portal: number): number {
  const pair = level.pieces[portal].pair;
  for (let i = 0; i < level.pieces.length; i++)
    if (i !== portal && level.pieces[i].type === 'portal' && level.pieces[i].pair === pair) return i;
  return portal;
}

interface Ray { x: number; y: number; dir: Dir; color: LightColor; power: Intensity; fog: number }

export function trace(level: Level, staticCells: number[], states: number[]): BeamResult {
  const pieces = level.pieces;
  let cells = staticCells;
  pieces.forEach((p, i) => {
    if (!isMobile(p)) return;
    if (cells === staticCells) cells = staticCells.slice();
    cells[states[i]] = i;
  });

  const segments: Segment[] = [];
  const hits = new Map<number, LightColor>();
  const strength = new Map<number, Intensity>();
  const visited = new Set<number>();

  pieces.forEach((p, i) => {
    if (p.type !== 'source') return;
    visited.clear();
    const pending: Ray[] = [{
      x: p.x, y: p.y, dir: sourceFacing(states[i]), color: LightColor.White, power: sourceIntensity(states[i]), fog: 0,
    }];
    while (pending.length > 0) traceRay(level, cells, states, pending.pop() as Ray, pending, segments, hits, strength, visited);
  });

  let targets = 0;
  let satisfied = 0;
  pieces.forEach((p, i) => {
    if (!isTarget(p)) return;
    targets++;
    if (isSatisfied(p, states[i], hits.get(i) ?? LightColor.None, strength.get(i))) satisfied++;
  });

  return { segments, hits, strength, lampCount: targets, satisfied, solved: targets > 0 && satisfied === targets };
}

function hit(hits: Map<number, LightColor>, strength: Map<number, Intensity>, pi: number, color: LightColor, power: Intensity): void {
  hits.set(pi, (hits.get(pi) ?? LightColor.None) | color);
  const was = strength.get(pi);
  if (was === undefined || power > was) strength.set(pi, power);
}

function traceRay(level: Level, cells: number[], states: number[], ray: Ray, pending: Ray[],
  segments: Segment[], hits: Map<number, LightColor>, strength: Map<number, Intensity>, visited: Set<number>): void {
  const { width: w, height: h } = level;
  let { x, y, dir, color, fog } = ray;
  const { power } = ray;
  let sx = x;
  let sy = y;
  const seg = (ex: number, ey: number, end: BeamEnd) => segments.push({ sx, sy, ex, ey, dir, color, intensity: power, end });

  for (;;) {
    const nx = x + DX[dir];
    const ny = y + DY[dir];
    if (nx < 0 || ny < 0 || nx >= w || ny >= h) {
      seg(nx, ny, BeamEnd.Exited);
      return;
    }
    const key = (((ny * w + nx) * 4 + dir) * FOG_LIMIT + fog) * 8 + color;
    if (visited.has(key)) {
      seg(nx, ny, BeamEnd.Looped);
      return;
    }
    visited.add(key);

    x = nx;
    y = ny;
    const pi = cells[y * w + x];
    if (pi < 0) continue;
    const p = level.pieces[pi];

    switch (p.type) {
      case 'ice':
        if (p.state === 2) {
          seg(x, y, BeamEnd.Blocked);
          return;
        }
      // falls through: an ice block with a frozen mirror reflects
      case 'mirror':
      case 'rotor':
        seg(x, y, BeamEnd.Reflected);
        dir = reflect(dir, mirrorOrientation(p, states[pi]));
        sx = x;
        sy = y;
        break;
      case 'wall':
      case 'source':
        seg(x, y, BeamEnd.Blocked);
        return;
      case 'lamp':
      case 'timedLamp':
      case 'gate':
      case 'shade':
        hit(hits, strength, pi, color, power);
        break;
      case 'sisli':
        hit(hits, strength, pi, color, power);
        seg(x, y, BeamEnd.Blocked);
        return;
      case 'fog':
        if (++fog >= FOG_LIMIT) {
          seg(x, y, BeamEnd.Faded);
          return;
        }
        break;
      case 'portal': {
        const q = partner(level, pi);
        seg(x, y, BeamEnd.Teleported);
        x = states[q] % w;
        y = Math.floor(states[q] / w);
        sx = x;
        sy = y;
        break;
      }
      case 'glass':
        if (p.color === color) break;
        seg(x, y, BeamEnd.Recolored);
        color = p.color;
        sx = x;
        sy = y;
        break;
      case 'prism':
        if (dir !== cw(cw(states[pi] as Dir))) {
          seg(x, y, BeamEnd.Blocked);
          return;
        }
        seg(x, y, BeamEnd.Split);
        pending.push({ x, y, dir: cw(cw(cw(dir))), color, power, fog });
        pending.push({ x, y, dir: cw(dir), color, power, fog });
        return;
      default:
        break;
    }
  }
}

// ---------------------------------------------------------------------------------------------------------------
// Scoring (Scoring.cs)

export const effectiveSlack = (level: Level, par: number): number => (level.slack >= 0 ? level.slack : Math.max(1, Math.floor((par + 1) / 2)));

export function stars(moves: number, par: number, slack: number): number {
  if (moves <= par) return 3;
  if (moves <= par + slack) return 2;
  return 1;
}

export const leaderboardScore = (moves: number, timeMs: number): number =>
  moves * 100000 + Math.min(Math.floor(Math.max(timeMs, 0) / 10), 99999);

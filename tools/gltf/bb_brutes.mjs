// The ogre, the bog troll and the limbs the brutes share. Writes blockbench/production/beast_ogre, beast_troll and beast_brute_limbs.
//   node bb_brutes.mjs
// Slots are what UnitMatTable.FillBeast defines: 0 tusk, 3 eye, 4 iron, 9 pale hide, 10 shaded hide, 11 hide, 12 pelt, 13 the kind's trim.
import { Mesh, saveModel, V } from './bb_kit.mjs';
import { writeFileSync } from 'node:fs';
const prod = f => new URL('./blockbench/production/' + f, import.meta.url).pathname;
/// A ring round the spine: height, centre z, half width, depth in front, depth behind.
const ring = (y, cz, rx, rf, rb, n = 12, pow = 1) => Array.from({ length: n }, (_, k) => {
  const a = (k + 0.5) / n * Math.PI * 2, s = Math.sin(a), c = Math.cos(a), e = v => Math.sign(v) * Math.abs(v) ** pow;
  return [e(s) * rx, y, cz + e(c) * (c > 0 ? rf : rb)];
});
const front = (j, n, w) => { const a = (j + 1) / n * 2; return Math.min(a, 2 - a) < w; };

// ---------- Limbs: unit bones along +Y (16 units long), toes and knuckles +Z ----------
const bone = (name, rows, opt = {}) => { const m = new Mesh(name); m.loft(rows.map(([y, r, d = r, cz = 0]) => ring(y, cz, r, d, d, opt.n ?? 8, 0.85)), opt.mat ?? 11, { capA: opt.mat ? opt.mat(0) : 11, capB: opt.mat ? opt.mat(rows.length - 2) : 11 }); return m; };
const arm = bone('brute_arm', [[-0.9, 1.5], [1.2, 2.5, 2.4], [5, 2.6, 2.7, 0.15], [9.5, 2.1], [13.5, 2.2, 2.3], [16.6, 1.5]]);
const leg = bone('brute_leg', [[-0.9, 1.5], [1.5, 2.3, 2.2, 0.2], [6, 2.3, 2.3, -0.4], [11, 1.7, 1.7], [13.6, 2.1, 2.3, 0.3]]);
leg.loft([ring(13.2, 0.4, 2.2, 2.5, 2.2, 8, 0.8), ring(14.8, 0.8, 2.6, 3.3, 2.4, 8, 0.7), ring(16.2, 0.8, 2.8, 3.5, 2.5, 8, 0.7)], 11, { capA: 11, capB: 11 });
for (const x of [-1.7, 0, 1.7]) leg.slab([[x - 0.55, 14.9, 3.6], [x + 0.55, 14.9, 3.6], [x + 0.55, 16.2, 3.8], [x - 0.55, 16.2, 3.8]], [0, 0.1, 0.9], 0, 0, false);

/// A fist at the end of a forearm: the hand block and the curled fingers in front.
function fist(m, y, r, skin) {
  m.loft([ring(y - 1.2, 0, r * 0.82, r * 0.8, r * 0.8, 8, 0.75), ring(y + 0.4, 0.2, r * 1.1, r * 1.05, r, 8, 0.65), ring(y + 2.6, 0.3, r * 1.05, r * 1.0, r * 0.9, 8, 0.65)], skin, { capA: skin, capB: skin });
  for (const k of [-1, 0, 1]) { const x = k * r * 0.66, w = r * 0.28;
    m.slab([[x - w, y + 0.9, r * 1.0], [x + w, y + 0.9, r * 1.0], [x + w, y + 2.9, r * 0.8], [x - w, y + 2.9, r * 0.8]], [0, 0.2, r * 0.5], skin, skin, false);
  }
}
const ofore = new Mesh('ogre_forearm');
ofore.loft([[-0.9, 1.5], [1.6, 2.6], [5.4, 3.0], [9.6, 2.2], [13, 2.0]].map(([y, r]) => ring(y, 0.1, r, r, r, 8, 0.85)), 11, { capA: 11 });
ofore.loft([ring(8.2, 0.1, 2.75, 2.75, 2.75, 8, 0.85), ring(12.6, 0.1, 2.4, 2.4, 2.4, 8, 0.85)], 12, { capA: 12, capB: 12 });
ofore.loft([ring(9.6, 0.1, 2.85, 2.85, 2.85, 8, 0.85), ring(10.9, 0.1, 2.75, 2.75, 2.75, 8, 0.85)], 4, { capA: 4, capB: 4 });
fist(ofore, 13.6, 2.2, 11);
const tfore = new Mesh('troll_forearm');
tfore.loft([[-0.9, 1.5], [1.4, 2.5], [5.6, 3.1], [10, 2.9], [13.2, 2.3]].map(([y, r]) => ring(y, 0, r, r * 0.95, r, 8, 0.85)), 11, { capA: 11 });
for (const [y, h, w] of [[3.4, 3.6, 2.0], [6.8, 4.2, 2.3], [10.6, 3.4, 1.9]]) // slate growing out of the back of the arm, each over the next
  tfore.loft([[[-w, y - h * 0.5, -1.4], [0, y - h * 0.65, -2.6], [w, y - h * 0.5, -1.4]], [[-w * 0.9, y + h * 0.5, -2.2], [0, y + h * 0.75, -4.4], [w * 0.9, y + h * 0.5, -2.2]]], 10, { closed: false, inside: () => [0, y, 0] }),
  tfore.f([[-w * 0.9, y + h * 0.5, -2.2], [0, y + h * 0.75, -4.4], [w * 0.9, y + h * 0.5, -2.2], [0, y + h * 0.5, -1.2]], 10, [0, y, -2]);
fist(tfore, 13.4, 2.6, 9);
for (const k of [-1, 0, 1]) { const x = k * 1.7; tfore.tube([[x, 15.4, 2.9], [x, 16.6, 4.4], [x, 18.0, 3.6]], [0.75, 0.55, 0.06], 0, { n: 4, capA: false, capB: false }); }

// ---------- Ogre ----------
const ob = new Mesh('ogre_body');
{
  const R = [[-3.4, 0, 4.6, 4.2, 4.0], [-0.6, 0.4, 5.8, 5.6, 4.6], [2.6, 0.8, 6.6, 6.9, 4.8], [5.8, 0.6, 6.7, 6.4, 5.0], [8.6, 0.2, 7.2, 5.2, 5.4], [11.6, -0.2, 7.4, 4.7, 5.2], [13.8, -0.2, 5.6, 3.8, 4.4], [15.6, 0.6, 2.8, 2.6, 2.8]];
  ob.loft(R.map(([y, z, x, f, b]) => ring(y, z, x, f, b, 12, 0.9)), (i, j) => i >= 1 && i <= 3 && front(j, 12, 0.36) ? 9 : 11, { capA: 12, capB: 11 });
  // Slabs of chest over the gut.
  ob.both(q => { const o = [[0.4, 8.4, 5.6], [3.2, 7.6, 5.9], [5.9, 8.6, 4.4], [5.6, 11.6, 3.6], [2.6, 12.9, 4.0], [0.4, 12.4, 4.4]], c = [2.9, 10.2, 6.9];
    o.forEach((p, i) => ob.f([q(p), q(o[(i + 1) % o.length]), q(c)], 11, q([2.5, 10, 0]))); });
  // Belt: a broad ring and an iron buckle plate with one boss.
  ob.loft([ring(-1.6, 0.4, 6.3, 6.4, 5.1, 12, 0.9), ring(1.2, 0.5, 6.9, 7.2, 5.3, 12, 0.9)], 12, { capA: 12, capB: 12 });
  ob.slab([[-2.2, -1.9, 6.5], [2.2, -1.9, 6.5], [2.9, 0.2, 7.0], [1.6, 2.2, 7.4], [-1.6, 2.2, 7.4], [-2.9, 0.2, 7.0]], [0, 0, 0.9], 4, 4, false);
  ob.slab([[-0.9, -0.7, 7.5], [0.9, -0.7, 7.5], [0.9, 1.0, 7.9], [-0.9, 1.0, 7.9]], [0, 0, 0.6], 13, 13, false);
  // War kilt: hide panels of uneven length.
  const k0 = ring(-1.2, 0.4, 6.2, 6.1, 4.9, 12, 0.9), len = [6.6, 5.4, 4.6, 5.6, 4.6, 5.4, 6.0, 5.2, 4.8, 5.6, 4.4, 5.6];
  const k1 = k0.map(([x, y, z], i) => [x * 1.12, y - len[i], z * 1.12]);
  ob.loft([k0, k1], (i, j) => j % 3 === 0 ? 13 : 12, { inside: () => [0, -3, 0.4] });
  ob.loft([k0, k1.map(([x, y, z]) => [x * 0.97, y, z * 0.97])].map(r => r.map(([x, y, z]) => [x * 0.97, y, z * 0.97])), 12, { inside: () => [0, -3, 20] });
  // Baldric from the left shoulder to the right hip, front and back, lying on the body.
  const strap = [[5.2, 13.6, 2.6], [2.6, 11.9, 5.8], [-0.4, 8.6, 7.1], [-3.6, 5.0, 6.8], [-6.0, 1.4, 4.2]], back = [[5.2, 13.6, -2.4], [1.8, 11.6, -5.8], [-2.4, 7.4, -5.8], [-6.2, 1.4, -3.2]];
  for (const s of [strap, back]) ob.loft([s.map(([x, y, z]) => [x - 0.8, y + 0.9, z * 1.06]), s.map(([x, y, z]) => [x + 0.8, y - 0.9, z * 1.06])], 12, { closed: false, inside: () => [0, 7, 0] });
  // One great pauldron over the club arm, two lames and a spike; the other shoulder stays bare.
  const lame = (x0, y, r, h, s) => { const cup = (g, dy) => Array.from({ length: 7 }, (_, k) => { const a = k / 6 * Math.PI; return [x0 + Math.sin(a) * 0.5 + (g - r) * 0.5 + dy * 0.16, y - dy, Math.cos(a) * g]; });
    ob.loft([Array(7).fill([x0 - 1.6, y + h, 0]), cup(r * 0.86, 0).map(([x, yy, z], k) => [x + Math.sin(k / 6 * Math.PI) * 2.8, yy + 0.6, z * 1.1]), cup(r, 2.6).map(([x, yy, z], k) => [x + Math.sin(k / 6 * Math.PI) * 4.4, yy, z * 1.15]), cup(r * 1.02, 3.3).map(([x, yy, z], k) => [x + Math.sin(k / 6 * Math.PI) * 4.6, yy, z * 1.15])], i => i === 2 ? s : 4, { closed: false, inside: () => [x0 - 2, y - 2, 0] }); };
  lame(7.2, 11.4, 4.4, 3.4, 13); lame(5.6, 14.2, 3.9, 2.2, 13);
  ob.tube([[7.2, 13.6, 0], [9.6, 17.4, 0]], [1.1, 0.06], 0, { n: 5, capA: false, capB: false });
}
const oh = new Mesh('ogre_head');
{
  // Skull and a great undershot jaw.
  const R = [[-2.4, 0.4, 2.4, 2.2, 2.2], [-0.4, 0.7, 3.4, 3.4, 2.8], [1.4, 0.4, 3.3, 3.0, 3.0], [3.2, 0.2, 3.1, 2.8, 3.1], [4.8, 0, 2.9, 2.6, 2.9], [6.2, -0.2, 1.8, 1.6, 1.8]];
  oh.loft(R.map(([y, z, x, f, b]) => ring(y, z, x, f, b, 10, 0.85)), 11, { capA: 11, capB: 11 });
  oh.loft([ring(-2.6, 1.8, 2.0, 1.8, 1.6, 8, 0.75), ring(-1.2, 1.9, 3.0, 2.6, 2.2, 8, 0.75), ring(0.5, 1.8, 2.9, 2.3, 2.0, 8, 0.75)], 9, { capA: 9, capB: 10 });
  oh.both(q => {
    oh.tube([[2.0, 0.0, 3.5], [2.4, 1.5, 4.1], [2.1, 3.0, 3.9]].map(q), [0.6, 0.42, 0.05], 0, { n: 5, capA: false, capB: false });
    oh.f([[0.6, 2.5, 3.3], [2.0, 2.7, 2.95], [1.9, 3.3, 2.95], [0.7, 3.1, 3.3]].map(q), 3, [0, 2, 0]);
    oh.slab([[3.0, 3.2, 0.3], [4.4, 3.8, -0.4], [5.2, 2.6, -0.8], [4.0, 1.2, -0.2], [3.0, 1.2, 0.3]].map(q), [0, 0, -0.5], 11, 11);
  });
  oh.slab([[-0.9, 1.0, 3.2], [0.9, 1.0, 3.2], [0.5, 2.8, 3.1], [-0.5, 2.8, 3.1]], [0, -0.3, 1.1], 9, 11, false);   // a flat broken nose
  oh.slab([[-2.9, 3.2, 2.4], [2.9, 3.2, 2.4], [2.6, 4.2, 2.5], [-2.6, 4.2, 2.5]], [0, -0.2, 1.1], 10, 10, false);   // brow
  // Battered skullcap: rim, dome in eight plates, nasal and a cheek guard hanging on one side only.
  oh.loft([ring(3.9, 0, 3.6, 3.5, 3.6, 10, 0.85), ring(4.7, 0, 3.6, 3.5, 3.6, 10, 0.85)], 13, { capA: 13 });
  oh.loft([ring(4.7, 0, 3.3, 3.1, 3.3, 10, 0.85), ring(6.0, -0.1, 2.8, 2.6, 2.8, 10, 0.85), ring(7.1, -0.2, 1.2, 1.1, 1.2, 10, 0.85)], 4, { capB: 4 });
  oh.slab([[-0.45, 2.1, 3.9], [0.45, 2.1, 3.9], [0.55, 4.6, 3.4], [-0.55, 4.6, 3.4]], [0, 0, 0.5], 4, 4, false);
  oh.slab([[3.5, 4.0, 1.6], [3.5, 4.0, -0.6], [3.5, 0.6, 0.2], [3.5, 1.0, 1.6]], [0.4, 0, 0], 4, 4, false);
}
// Club: a trunk with two iron bands and spikes.
const oc = new Mesh('ogre_cleaver');
oc.tube([[0, -2.4, 0], [0, -1.2, 0], [0, 4, 0], [0, 11, 0.2], [0.2, 18, 0.3], [0.1, 22.6, 0.1], [0, 23.4, 0]], [1.0, 0.8, 0.9, 1.5, 2.5, 2.9, 1.9], i => i < 2 ? 10 : 12, { n: 7 });
for (const [y, r] of [[14.2, 2.2], [19.4, 2.95]]) oc.tube([[0.1, y, 0.25], [0.15, y + 1.5, 0.25]], [r, r + 0.15], 4, { n: 7 });
for (const [y, a, r] of [[17.6, 0.2, 2.2], [17.6, 2.3, 2.2], [17.6, 4.4, 2.2], [22, 1.3, 2.6], [22, 3.4, 2.6], [22, 5.5, 2.6]]) { const c = Math.cos(a), s = Math.sin(a); oc.tube([[c * r, y, s * r + 0.2], [c * (r + 1.8), y + 0.4, s * (r + 1.8) + 0.2]], [0.6, 0.05], 0, { n: 4, capA: false, capB: false }); }

// ---------- Bog troll: spine along +Y, belly toward +Z, back toward -Z ----------
const tb = new Mesh('troll_body');
{
  const R = [[-4.0, 0.2, 3.4, 3.0, 3.0], [-1.0, 0.2, 5.0, 4.4, 4.0], [2.6, 0.6, 5.6, 5.4, 4.6], [6.4, 0.2, 6.6, 5.2, 6.0], [10.0, -0.4, 7.8, 4.8, 7.0], [13.0, -0.4, 7.0, 4.2, 6.2], [15.4, 0.6, 4.2, 3.4, 4.2], [17.0, 1.8, 2.4, 2.2, 2.2]];
  tb.loft(R.map(([y, z, x, f, b]) => ring(y, z, x, f, b, 12, 0.9)), (i, j) => i >= 1 && i <= 4 && front(j, 12, 0.36) ? 9 : 11, { capA: 11, capB: 11 });
  // Slates bedded in the back like roof tiles, biggest over the shoulders; moss between them.
  const slate = (x, y, z, w, h, t, tilt) => tb.slab([[x - w, y - h * 0.5, z + 0.8], [x - w * 0.75, y + h * 0.5, z - tilt], [x + w * 0.1, y + h * 0.75, z - tilt - 0.4], [x + w * 0.85, y + h * 0.45, z - tilt], [x + w, y - h * 0.5, z + 0.8]], [0, 0.3, -t], 10, 10, false);
  slate(0, 12.8, -6.6, 2.6, 4.6, 1.4, -1.6); slate(-4.0, 11.4, -5.8, 2.4, 4.4, 1.4, -1.0); slate(4.2, 11.0, -5.8, 2.2, 3.8, 1.4, -1.0);
  slate(0.4, 8.4, -6.4, 2.8, 4.2, 1.1, 0.5); slate(-3.8, 6.6, -5.0, 2.0, 3.6, 1.0, 0.5); slate(3.9, 6.4, -5.0, 2.1, 3.4, 1.0, 0.5);
  slate(0, 4.4, -5.2, 2.2, 3.4, 0.9, 0.4); slate(0, 0.8, -4.2, 1.7, 2.8, 0.8, 0.3);
  // A shawl of hanging roots down the back of the shoulders, ragged, longer on the left.
  const behind = ps => ps.slice(3, 9), top = ring(14.2, 0, 6.2, 4.2, 5.4, 12, 0.9), low = ring(11.4, -0.2, 8.4, 5.4, 7.6, 12, 0.9).map(([x, y, z], i) => [x, y - [0.4, 2.6, 0.6, 3.4, 0.4, 1.6, 0.6, 2.4, 0.2, 4.4, 1.0, 2.6][i], z]);
  tb.loft([behind(top), behind(low)], 12, { closed: false, inside: () => [0, 11, 0] });
  // Loincloth of hide on a rope.
  tb.loft([ring(-0.6, 0.2, 5.3, 4.8, 4.3, 12, 0.9), ring(0.5, 0.3, 5.5, 5.0, 4.5, 12, 0.9)], 13, { capA: 13, capB: 13 });
  const l0 = ring(-0.4, 0.2, 5.1, 4.6, 4.1, 12, 0.9);
  tb.loft([l0, l0.map(([x, y, z], i) => [x * 1.05, y - [5, 3, 2.2, 2.4, 3.4, 4.2, 4.6, 3.4, 2.4, 2.0, 3, 5.2][i], z * 1.05])], 12, { inside: () => [0, -2, 0] });
}
const th = new Mesh('troll_head');
{
  // Low skull, long drooping nose, a jaw that juts past it.
  const sec = (z, y, rx, up, dn) => Array.from({ length: 10 }, (_, k) => { const a = (k + 0.5) / 10 * Math.PI * 2, c = Math.cos(a), s = Math.sin(a), e = v => Math.sign(v) * Math.abs(v) ** 0.85; return [e(s) * rx, y + e(c) * (c > 0 ? up : dn), z]; });
  th.loft([sec(-3.2, 1.0, 2.0, 1.8, 1.8), sec(-1.2, 1.2, 3.3, 2.8, 2.6), sec(1.0, 1.2, 3.5, 2.8, 2.4), sec(3.0, 0.8, 2.9, 2.0, 1.4), sec(4.4, 0.4, 2.0, 1.2, 0.9)], 11, { capA: 11, capB: 11 });
  th.loft([sec(-0.6, -0.8, 2.6, 1.2, 1.6), sec(2.4, -1.4, 3.1, 1.1, 1.6), sec(5.2, -1.5, 2.6, 1.0, 1.2), sec(6.2, -1.3, 1.4, 0.7, 0.8)], 9, { capA: 9, capB: 9 });
  th.slab([[-2.4, -0.3, 2.0], [2.4, -0.3, 2.0], [1.9, -0.3, 5.0], [-1.9, -0.3, 5.0]], [0, 0.15, 0], 12, 12, false);
  th.tube([[0, 2.4, 2.8], [0, 1.6, 4.8], [0, 0.0, 6.0], [0, -1.0, 6.3]], [0.8, 1.2, 1.35, 0.7], i => i < 1 ? 11 : 9, { n: 6, capA: false });
  th.slab([[-3.0, 3.1, 1.6], [3.0, 3.1, 1.6], [2.4, 4.2, 1.2], [-2.4, 4.2, 1.2]], [0, 0.5, 1.5], 11, 11, false);
  th.both(q => {
    th.f([[0.9, 1.5, 4.0], [2.6, 1.7, 3.5], [2.7, 3.0, 2.9], [1.0, 2.8, 3.4]].map(q), 3, [0, 1, 0]);
    th.tube([[2.1, -0.8, 4.4], [2.8, 0.1, 5.0], [2.7, 1.3, 5.0]].map(q), [0.6, 0.4, 0.05], 0, { n: 5, capA: false, capB: false });
  });
  // Ears: broad and torn, the left one notched.
  th.slab([[3.0, 2.4, 0.4], [3.0, 0.2, 0.2], [5.6, -0.6, -1.2], [8.0, 1.2, -2.2], [6.2, 2.6, -1.6], [4.4, 3.4, -0.8]], [0, 0.1, -0.5], 11, 11);
  th.slab([[-3.0, 2.4, 0.4], [-3.0, 0.2, 0.2], [-5.4, -0.8, -1.2], [-5.6, 0.8, -1.6], [-7.6, 1.6, -2.2], [-4.4, 3.4, -0.8]], [0, 0.1, -0.5], 11, 11);
  th.loft([[[-2.0, 3.4, 1.4], [0, 4.2, 1.8], [2.0, 3.4, 1.4]], [[-3.0, 3.2, -1.0], [0, 4.8, -0.8], [3.0, 3.2, -1.0]], [[-2.4, 0.6, -3.6], [0.2, 1.6, -4.8], [2.4, 1.2, -3.8]]], 12, { closed: false, inside: () => [0, 0, 0] }); // moss for hair
  const a = 34 * Math.PI / 180, c = Math.cos(a), n = Math.sin(a); // the rig carries the head tipped back: set the face level
  th.verts = th.verts.map(([x, y, z]) => [x * 1.12, (y * c - z * n) * 1.12, (y * n + z * c) * 1.12]);
}

const local = (n, x = 0) => [n, { meshes: [n], mode: 'local', pivot: [x, 0, 0] }];
function model(file, meshes) {
  meshes.forEach((m, i) => m.shift(i * 28));
  saveModel(prod(file + '.bbmodel'), file, meshes);
  writeFileSync(prod(file + '.manifest.json'), JSON.stringify({ scale: 0.0625, parts: Object.fromEntries(meshes.map((m, i) => local(m.name, i * 28))) }, null, 2) + '\n');
}
model('beast_ogre', [ob, oh, oc, ofore]);
model('beast_troll', [tb, th, tfore]);
model('beast_brute_limbs', [arm, leg]);

// The warhorse's barding: caparison, half barding, lamellar, pelt. Writes blockbench/production/mount_warhorse_barded.bbmodel.
//   node bb_barding.mjs
import { Mesh, readFaces, saveModel, V } from './bb_kit.mjs';
const src = new URL('./blockbench/production/mount_warhorse.bbmodel', import.meta.url).pathname;
const body = readFaces(src, 'horse_body'), neck = readFaces(src, 'horse_neck'), head = readFaces(src, 'horse_head');
const A = [0, 15.84, 11.52], P = [0, 26.08, 17.92], M = [0, 21.28, 24.96];
const nU = V.norm(V.sub(P, A)), nF = [0, -nU[2], nU[1]], hF = V.norm(V.sub(M, P)), hU = [0, hF[2], -hF[1]];
const N = (t, f, x) => [x, A[1] + nU[1]*t + nF[1]*f, A[2] + nU[2]*t + nF[2]*f];   // neck space: along, throatward, across
const H = (t, u, x) => [x, P[1] + hF[1]*t + hU[1]*u, P[2] + hF[2]*t + hU[2]*u];   // head space: toward the muzzle, up, across

// The barrel, front to back: z, spine, half width of back, flank height, half width of flank.
const line = [[15.4, 16.6, 1.0, 14.0, 2.8], [13.4, 18.3, 1.6, 14.4, 5.0], [9.4, 19.1, 2.0, 14.6, 6.0], [5, 18.8, 2.0, 14.4, 6.0], [1.4, 18.3, 2.0, 14.2, 6.0],
  [-2, 18.2, 2.0, 14.2, 5.9], [-5.4, 18.5, 2.0, 14.4, 5.8], [-9.4, 19.2, 2.0, 14.7, 6.0], [-13.4, 19.1, 1.7, 15.0, 5.2], [-15.6, 17.2, 1.0, 14.6, 2.8]];
const half = (z, top, b, fy, fx) => [[0, top, z], [b, top - 0.35, z], [fx * 0.80, fy + 2.6, z], [fx, fy, z]];
const full = h => [...h.slice(1).reverse().map(([x, y, z]) => [-x, y, z]), ...h];
const barrel = i => [0, 14, line[i][0] * 0.8];

function saddle(m, out) { m.take(body, s => s !== 11, p => Math.abs(p[0]) > 4.6 ? [p[0] + Math.sign(p[0]) * out, p[1], p[2]] : p); }
function ends(m, r, mat, yLow, i) { // close the chest or the rump between the two sides
  const k = r.length; for (let j = 0; j < Math.floor(k / 2); j++) m.f([r[j], r[j + 1], r[k - 2 - j], r[k - 1 - j]], mat, [0, 14, 0]);
}

// Caparison: full cloth to the knee, dagged hem in trim, steel peytral over the chest.
const cap = new Mesh('horse_body_barded');
{
  const rings = line.map((s, i) => {
    const [z, , , , fx] = s, dag = i % 2 ? 6.2 : 7.9, e = i === 0 || i === 9 ? 1.25 : 1;
    const zz = i === 0 ? z + 0.3 : i === 9 ? z - 0.3 : z;
    return full([...half(...s), [fx * 1.06 * e, 11, zz], [fx * 1.10 * e, dag + 1.7, zz], [fx * 1.12 * e, dag, zz]]);
  });
  const k = rings[0].length;
  cap.loft(rings, (i, j) => j === 0 || j === k - 2 ? 3 : j === 1 || j === k - 3 ? 1 : (i === 0 && j > 2 && j < k - 4) ? 4 : j === Math.floor(k / 2) || j === Math.floor(k / 2) - 1 ? 2 : 1, { closed: false, inside: barrel });
  const mid = r => r.slice(2, k - 2);
  ends(cap, mid(rings[0]), 4); ends(cap, mid(rings[9]), 1);
  cap.both(q => cap.f([[5.5, 14.6, 13.6], [6.3, 14.2, 9.4], [6.45, 12.2, 9.6], [5.9, 12.0, 13.5]].map(q), 4, [0, 13, 10])); // peytral wings
  saddle(cap, 1.3);
}

// Half barding: bare quarters, a cloth skirt on the forehand and two steel lames across the breast.
const hb = new Mesh('horse_body_half');
{
  hb.take(body, s => s === 11);
  const st = line.slice(0, 4);
  const rings = st.map((s, i) => full([...half(...s), [s[4] * 1.06, 11.4, s[0]], [s[4] * 1.1, i % 2 ? 9.2 : 10.4, s[0]], [s[4] * 1.1, i % 2 ? 8.0 : 9.2, s[0]]]));
  const k = rings[0].length;
  hb.loft(rings, (i, j) => j === 0 || j === k - 2 ? 3 : 1, { closed: false, inside: barrel });
  ends(hb, rings[0].slice(2, k - 2), 1);
  for (const [y0, y1, o] of [[16.4, 13.8, 0.45], [14.1, 11.2, 0.85]]) {
    const arc = (y, g) => [[-6.1 - g, y, 8.2], [-5.4 - g, y, 13.0], [-2.9 - g * 0.6, y - 0.5, 15.5 + g], [0, y - 0.9, 16.3 + g], [2.9 + g * 0.6, y - 0.5, 15.5 + g], [5.4 + g, y, 13.0], [6.1 + g, y, 8.2]];
    hb.loft([arc(y0, o * 0.5), arc(y1 + 0.7, o), arc(y1, o + 0.12)], i => i ? 6 : 4, { closed: false, inside: () => [0, 13, 8] });
  }
  saddle(hb, 0.25);
}

// Lamellar: three stepped tiers down the flanks, each hem standing proud of the next, brass bound.
const sc = new Mesh('horse_body_scale');
{
  const back = line.map(s => full(half(...s)));
  sc.loft(back, 5, { closed: false, inside: barrel });
  ends(sc, back[0], 5); ends(sc, back[9], 5);
  const tiers = [[15.2, 11.9, 1.10], [12.5, 9.3, 1.18], [9.9, 7.0, 1.24]];
  tiers.forEach(([y0, y1, w], t) => sc.both(q => {
    const at = (y, g) => line.map(([z, , , , fx], i) => q([fx * g, y + (i === 0 || i === 9 ? 0.7 : 0), i === 0 ? z + 0.25 * t : i === 9 ? z - 0.25 * t : z]));
    sc.loft([at(y0, w - 0.13), at(y1 + 0.6, w), at(y1, w + 0.01)], i => i ? (t === 2 ? 6 : 2) : 5, { closed: false, inside: () => [0, 12, 0] });
  }));
  for (const [z, d] of [[15.7, 1], [-15.9, -1]]) sc.slab([[-2.9, 14.6, z], [2.9, 14.6, z], [3.3, 10.6, z], [-3.3, 10.6, z]], [0, 0, 0.35 * d], 5, 6, false);
  saddle(sc, 1.5);
}

// Pelt: a shaggy hide over the back, ragged below, with a ruff across the shoulders.
const fur = new Mesh('horse_body_fur');
{
  fur.take(body, s => s === 11);
  const st = line.slice(1, 9);
  const rings = st.map((s, i) => full([...half(s[0], s[1] + 0.3, s[2], s[3] + 0.2, s[4] * 1.06), [s[4] * 1.12, i % 2 ? 9.4 : 12.2, s[0] + (i % 2 ? -0.8 : 0.4)]]));
  fur.loft(rings, (i, j) => j === 0 || j === rings[0].length - 2 ? 13 : 12, { closed: false, inside: i => [0, 14, st[i][0]] });
  const ruff = (z, g) => [[-5.6 - g, 12.8, z - 0.4], [-5.5 - g, 15.6, z], [-3.6 - g * 0.6, 18.3 + g, z], [0, 19.0 + g, z], [3.6 + g * 0.6, 18.3 + g, z], [5.5 + g, 15.6, z], [5.6 + g, 12.8, z - 0.4]];
  fur.loft([ruff(13.6, -0.6), ruff(11.6, 1.0), ruff(8.2, 0.5)], i => i ? 12 : 10, { closed: false, inside: () => [0, 13, 11] });
  saddle(fur, 0.9);
}

// Crinets: lames down the crest, each over the next, above a cloth or mail throat.
function crinet(name, lame, edge, throat) {
  const m = new Mesh(name);
  m.take(neck, s => s === 12);
  const S = [[-1.8, 3.0, 4.2, 4.0], [0.9, 2.9, 4.1, 3.7], [5.6, 2.3, 4.2, 3.1], [9.8, 1.9, 3.6, 2.7], [12.2, 1.9, 2.4, 2.2]]; // along, throat, crest, half width
  const skin = S.map(([t, a, c, w]) => [N(t, a, 0), N(t, a * 0.72, w * 0.62), N(t, -0.6, w * 0.96), N(t, -c * 0.8, w * 0.62), N(t, -c, 0), N(t, -c * 0.8, -w * 0.62), N(t, -0.6, -w * 0.96), N(t, a * 0.72, -w * 0.62)]);
  m.loft(skin, throat, { capB: 11 });
  const lerp = t => { let i = 0; while (i < S.length - 2 && S[i + 1][0] < t) i++; const u = (t - S[i][0]) / (S[i + 1][0] - S[i][0]); return S[i].map((v, k) => v + (S[i + 1][k] - v) * u); };
  for (let l = 0; l < 4; l++) {
    const arch = (t, g) => { const [, , c, w] = lerp(t); return [N(t, 0.1, w * g + 0.1), N(t, -c * 0.72, w * 0.74 * g), N(t, -c * g - 0.25, 0.5), N(t, -c * g - 0.25, -0.5), N(t, -c * 0.72, -w * 0.74 * g), N(t, 0.1, -w * g - 0.1)]; };
    const t1 = 10.6 - l * 2.9, t0 = t1 - 3.1; // the poll end tucks under the lame above
    m.loft([arch(t1, 1.04), arch(t0 + 0.5, 1.16), arch(t0, 1.18)], i => i ? edge : lame, { closed: false, inside: () => N((t0 + t1) / 2, -1, 0) });
  }
  return m;
}
// Chamfrons: a ridged plate down the face, cheek pieces, flared eye guards and a spike or a brow crest.
function chamfron(name, plate, edge, spike) {
  const m = new Mesh(name);
  m.take(head, s => s !== 4 && s !== 6);
  const at = (t, u, w, d) => [H(t, u - d, w + 0.25), H(t, u - 0.15, w * 0.62), H(t, u + 0.45, 0), H(t, u - 0.15, -w * 0.62), H(t, u - d, -w - 0.25)];
  const R = [at(-0.6, 2.2, 1.7, 1.2), at(1.0, 2.45, 2.1, 1.5), at(2.6, 2.2, 2.15, 1.7), at(4.8, 1.95, 1.6, 1.3), at(7.0, 1.85, 1.45, 0.9), at(7.6, 1.8, 1.4, 0.8)];
  m.loft(R, i => i === 4 ? edge : plate, { closed: false, inside: () => H(3, 0, 0) });
  m.both(q => {
    m.f([H(0.4, 1.0, 2.35), H(3.2, 0.6, 2.4), H(3.4, -1.5, 1.75), H(0.8, -1.7, 1.8)].map(q), plate, H(2, 0, 0));
    m.f([H(1.2, 1.5, 2.2), H(2.6, 1.3, 2.3), H(2.3, 1.7, 3.1), H(1.5, 1.9, 3.0)].map(q), edge, H(2, 0, 0));
  });
  if (spike) m.tube([H(1.4, 2.5, 0), H(1.5, 3.1, 0), H(2.3, 6.6, 0)], [0.9, 0.5, 0.06], i => i ? plate : edge, { n: 5, capA: false });
  else m.slab([H(-0.8, 2.4, -0.18), H(0.4, 3.9, -0.18), H(2.4, 3.4, -0.18), H(3.4, 2.4, -0.18)], [0.36, 0, 0], edge, plate);
  return m;
}
const meshes = [cap, crinet('horse_neck_barded', 4, 6, 1), chamfron('horse_head_barded', 4, 6, true), hb.shift(28),
  sc.shift(56), crinet('horse_neck_scale', 5, 6, 2).shift(56), chamfron('horse_head_scale', 5, 6, false).shift(56), fur.shift(84)];
saveModel(new URL('./blockbench/production/mount_warhorse_barded.bbmodel', import.meta.url).pathname, 'mount_warhorse_barded', meshes);

// The Eyries' lances and blades (docs/pre-demo/TROOP_DESIGN.md): `talon` (a clawed shoulder guard, a lance with a
// hooked head), `lancer` (scale coat, three-clawed lance head, feather streamers), `shrike` (a black eye mask, a thin curved
// sword) and `butcher` (a black mask band, a red throat scarf, a longer one with a thorn on its back). Their swords are
// thin and curved.
// Called with a kit's name by preview_eyrie.js. Shared pieces come from gen_eyrie.js.
async (repo, sink, shared, name) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  const lib = shared ?? load('bb_brevon_lib.js')(sink);
  const S = await load('gen_eyrie.js')(repo, sink, lib, 'eyas');
  const { into, add, sub, mul, norm, mix, loft, ring, arc, limb, tube, box, plate, cloth } = lib;
  const T = S.tools;
  const { mirrored, feather, standIn, cap, nape, band, earWings, chest, skirt, belt, strap, flap, lure, scales, tails, chevron, mantle, crest,
    upper, fore, bracer, fist, gauntlet, thigh, shin, boot, tall, kneeCop, held, palm } = T;
  const HY = S.head;

  // ---------- shared ----------
  /// A hooked claw from p: out along `out`, curling round to `curl`.
  const claw = (p, out, curl, r = 0.4, mat = 'bone') => {
    const pts = [p, add(p, add(out, mul(curl, 0.1))), add(p, add(mul(out, 1.25), mul(curl, 0.5))), add(p, add(mul(out, 1.05), curl))];
    tube(pts, [r, r * 0.85, r * 0.55, 0.05], mat, 6, { capA: mat });
  };
  /// The shoulder guard: a shell with three claws hooked down over the arm.
  const talonPad = (J, shell, rim, nail = 'bone', big = 1) => {
    into('pad');
    const s = J.side;
    limb(J.shoulder, J.elbow, [[-0.34, 0.4 * big], [-0.2, 1.7 * big], [0.06, 2.1 * big], [0.28, 2.05 * big]], shell, 10, { capA: shell });
    limb(J.shoulder, J.elbow, [[0.26, 2.18 * big], [0.38, 2.12 * big]], rim, 10);
    for (const z of [-1.25, 0, 1.25]) claw(add(J.shoulder, [s * (1.25 - Math.abs(z) * 0.2) * big, 0.95 - Math.abs(z) * 0.2, z * big]), [s * 1.5 * big, 0.1, z * 0.2], [s * 0.1, -3.0 * big, 0], 0.5 * big, nail);
  };
  /// Arms: a clawed guard on the weapon shoulder, the falconer's glove on the other.
  const arms = (sleeve, forearm, glove, pad) => J => {
    upper(J, sleeve);
    if (pad) pad(J);
    fore(J, forearm);
    if (J.side > 0) gauntlet(J, glove, 'leatherdk'); else { bracer(J, glove, 'leatherdk', 0.3); fist(J, 'leather'); }
  };
  const jerkin = (under, over) => { chest(under); skirt(under, 10.0); chest(over, 0.2, 0, 5); };

  // ---------- lances ----------
  const lance = held(palm, norm([-0.1, 1, 0.12]), [-1, -0.1, 0.1]);
  lance.grip.lift = 0.48; // the game holds a lance that far up from its butt (Puppet3D)
  const socket = v => limb(lance.at(v - 1.4), lance.at(v + 0.4), [[0, 0.66], [1, 0.52]], 'steeldk', 8);
  const point = (v, l, w) => {
    socket(v);
    lance.head([[-0.45, v], [-w, v + l * 0.36], [0, v + l], [w, v + l * 0.36], [0.45, v]]);
    lance.line([[0, v], [0, v + l * 0.85]], 0.14, 'steeldk', 0.26);
  };
  /// A hook off the side of the head.
  const hook = (v, s = 1, big = 1, mat = 'steel') => lance.head([[0.3, v + 1.2], [2.2, v + 2.0], [3.6, v + 0.6], [3.5, v - 2.0], [2.6, v], [1.7, v + 0.2], [0.3, v - 0.4]].map(([u, y]) => [s * u * big, v + (y - v) * big]), mat);
  /// A long streamer of cloth in the colour, forked at the end.
  const streamer = (v, l, mat = 'blue') => {
    const along = (t, up) => lance.at(v + up - t * 2.4 + Math.sin(t * 5) * 0.4, 0.4 + t * l);
    cloth([[along(0, 1.1), along(0.35, 0.9), along(0.7, 0.55), along(1, 0.25)], [along(0, -0.7), along(0.35, -0.8), along(0.65, -0.6), along(0.85, -0.2)]], mat, lance.flat, 0.12);
  };
  const quills = (v, mat, tip, n = 3) => {
    limb(lance.at(v - 0.35), lance.at(v + 0.35), [[0, 0.66], [1, 0.66]], 'leather', 8);
    for (let k = 0; k < n; k++) feather(lance.at(v - 0.2, 0.45 + k * 0.2), add(mul(lance.edge, 0.4 + k * 0.45), mul(lance.along, -1)), 4.8 - k * 0.8, 0.72, mat, tip, lance.flat);
  };

  // ===================================================== Talon Riders
  const skull = (mat, trim) => { standIn(); cap(mat, 0.9); band(trim, 0.85); nape(mat, -2.4); };
  const talon = {
    helm: {
      a: () => { skull('leather', 'plume'); claw([0, HY + 1.6, 2.35], [0, 0.4, 1.2], [0, -1.9, 0.2], 0.55); crest(['barred', 'plume'], 'slate', 8.2); },
      b: () => { skull('steel', 'leather'); mirrored(s => claw([s * 2.3, HY + 1.4, 1.0], [s * 0.9, 0.7, 0], [0, 1.2, 1.4], 0.46)); crest(['plume'], 'slate', 8.8); },
      c: () => { skull('leatherdk', 'blue'); mirrored(s => plate([[1.6, 0.9], [-0.6, 0.9], [-0.4, -1.8], [0.9, -2.4]], (z, y, t) => [s * 2.55 + t, HY + y, z], 0.15, 'leather', 'leatherdk')); crest(['plume', 'barred'], 'slate', 8.0); },
    },
    torso: {
      a: () => { jerkin('blue', 'blue'); chevron('plume', 'barred'); belt(); for (const x of [-1.9, 1.9]) claw([x, 14.0, 2.5], [x * 0.1, -0.6, 0.3], [0, -1.4, -0.2], 0.35); },
      b: () => { jerkin('blue', 'blue'); chevron('plume', 'plume'); flap(1, 'navy', 'bone', 8.2); belt('leather'); lure(1.9); },
      c: () => { jerkin('blue', 'navy'); chevron('plume', 'slate'); flap(1, 'blue', 'plume', 8.4); belt('leatherdk'); lure(-1.9); },
    },
    arms: {
      a: arms('linen', 'leather', 'leather', J => { if (J.side < 0) talonPad(J, 'leather', 'leatherdk'); }),
      b: arms('blue', 'linen', 'leatherdk', J => { if (J.side < 0) talonPad(J, 'steeldk', 'leather'); }),
      c: arms('blue', 'leather', 'leather', J => { if (J.side < 0) talonPad(J, 'leatherdk', 'plume', 'bone'); }),
    },
    legs: {
      a: J => { thigh(J, 'leatherdk'); shin(J, 'leather'); tall(J, 'leather', 'leatherdk'); boot(J, 'leather'); },
      b: J => { thigh(J, 'navy'); shin(J, 'leatherdk'); tall(J, 'leatherdk', 'leather'); kneeCop(J, 'leather'); boot(J, 'leatherdk'); },
      c: J => { thigh(J, 'russet'); shin(J, 'leather'); for (const t of [0.35, 0.62, 0.88]) limb(J.knee, J.ankle, [[t, 1.62 - t * 0.55], [t + 0.1, 1.58 - t * 0.55]], 'leatherdk'); boot(J, 'leatherdk'); },
    },
    weapon: {
      a: () => { lance.haft(-11.0, 22.0); point(22.0, 6.0, 1.1); hook(21.2); quills(19.2, 'barred', 'slate', 1); },
      b: () => { lance.haft(-11.0, 22.4, { wrap: 'leather' }); point(22.4, 5.2, 0.9); hook(21.6, 1, 1.25); streamer(19.0, 5.0); },
      c: () => { lance.haft(-11.0, 21.6, { wrap: 'blue' }); point(21.6, 6.6, 1.3); hook(20.8, 1, 0.9, 'steeldk'); hook(20.8, -1, 0.65, 'steeldk'); quills(18.8, 'plume', 'slate', 2); },
    },
  };

  // ===================================================== Talon Lancers
  const scaleCoat = (mats, l = 6.0) => { chest('mail'); scales([[20.3, 3.5, 2.3, 2.7, 14], [18.5, 3.25, 2.35, 2.6, 14], [16.7, 3.0, 2.2, 2.5, 14]], mats); skirt('mail', 10.2); tails(mats, l, 14); };
  const helmet = () => { standIn(); cap('steel', 0.9, 1.05); band('steeldk', 0.85, 2.65); nape('mail', -3.0); };
  /// Three claws over the helm, brow to crown.
  const crown = (mat = 'bone') => { for (const x of [-1.2, 0, 1.2]) claw([x, HY + 3.0 - Math.abs(x) * 0.3, -0.4], [x * 0.25, 1.3, 0.7], [x * 0.2, -0.6, 2.6], 0.46, mat); };
  const streamers = () => { streamer(20.6, 8.0); streamer(18.6, 6.2, 'navy'); quills(21.8, 'plume', 'slate', 2); };
  /// The head: three claws, one straight and two hooked out and up.
  const trident = (v, reach, rise, mat = 'steel') => {
    socket(v);
    limb(lance.at(v), lance.at(v + rise + 2.0), [[0, 0.55], [0.5, 0.38], [1, 0.04]], mat, 6);
    for (const s of [-1, 1]) claw(lance.at(v - 0.2, s * 0.4), mul(lance.edge, s * reach), mul(lance.along, rise), 0.56, mat);
  };
  const lancer = {
    helm: {
      a: () => { helmet(); crown(); crest(['blue', 'plume', 'blue'], 'slate', 9.0); mirrored(s => plate([[1.9, 0.8], [0.0, 0.8], [-0.2, -1.5], [1.1, -2.3], [2.1, -1.0]], (z, y, t) => [s * 2.58 + t, HY + y, z], 0.16, 'steel', 'steeldk')); },
      b: () => { helmet(); crown(); crest(['plume', 'blue'], 'slate', 9.6); box([0, HY - 0.1, 2.5], [0.24, 1.1, 0.16], 'steeldk'); earWings(2, 4.0, 'barred', 'slate'); },
      c: () => { helmet(); crown(); mirrored(s => claw([s * 2.45, HY - 0.9, 0.9], [s * 0.4, -0.5, 1.2], [-s * 0.5, -1.0, 0.8], 0.45, 'steel')); crest(['blue', 'blue', 'blue'], 'plume', 8.6); },
    },
    torso: {
      a: () => { scaleCoat(['steel', 'steeldk']); belt('leather'); flap(1, 'blue', 'plume', 7.0, 2.1); flap(-1, 'blue', 'plume', 7.6); chevron('plume', 'blue', 3.05); },
      b: () => { scaleCoat(['steel', 'steeldk', 'steeldk']); strap(-1, 'blue', 0.55, 0.75); flap(1, 'blue', 'plume', 7.2, 2.0); belt(); chevron('plume', 'plume', 3.15); },
      c: () => { scaleCoat(['steel', 'steel', 'steeldk'], 5.4); belt('leatherdk'); flap(1, 'blue', 'bone', 7.2, 2.0); flap(-1, 'blue', 'plume', 7.6, 1.5); loft([ring(22.9, 2.1, 1.7), ring(21.5, 3.6, 2.5)], 'plume'); chevron('blue', 'plume', 3.05); },
    },
    arms: {
      a: arms('mail', 'steel', 'leatherdk', J => { if (J.side < 0) talonPad(J, 'steel', 'steeldk', 'steel', 1.1); }),
      b: arms('mail', 'mail', 'leatherdk', J => talonPad(J, 'steeldk', 'leather', 'bone', J.side < 0 ? 1.05 : 0.8)),
      c: arms('blue', 'steel', 'leather', J => { if (J.side < 0) talonPad(J, 'steel', 'blue', 'bone', 1.1); }),
    },
    legs: {
      a: J => { thigh(J, 'mail'); shin(J, 'steel'); kneeCop(J, 'steel'); boot(J, 'steeldk'); },
      b: J => { thigh(J, 'mail'); shin(J, 'mail'); tall(J, 'leatherdk', 'steel'); kneeCop(J, 'steeldk'); boot(J, 'leatherdk'); },
      c: J => { thigh(J, 'navy'); shin(J, 'steel'); tall(J, 'leather', 'blue'); claw(add(J.knee, [0, 0.2, 1.1]), [0, 0.2, 1.0], [0, -1.8, 0.4], 0.45); boot(J, 'leather'); },
    },
    weapon: {
      a: () => { lance.haft(-11.5, 23.0, { r: 0.44 }); trident(23.0, 2.2, 4.2); streamers(); },
      b: () => { lance.haft(-11.5, 22.6, { r: 0.44, wrap: 'blue' }); trident(22.6, 3.0, 3.4); streamer(20.0, 9.0); quills(21.4, 'barred', 'slate', 3); },
      c: () => { lance.haft(-11.5, 23.0, { r: 0.44, wrap: 'leather' }); trident(23.0, 1.8, 5.4, 'steeldk'); streamer(20.8, 6.4, 'navy'); streamer(19.2, 7.6); quills(21.9, 'plume', 'blue', 2); },
    },
  };

  // ===================================================== swords, held up and a little out
  const sword = held(palm, norm([-0.38, 1, 0.42]), [-1, -0.2, 0.2]);
  const hilt = (guard = 'steeldk', wrap = 'leatherdk') => {
    limb(sword.at(-1.9), sword.at(1.2), [[0, 0.34], [1, 0.32]], wrap, 8);
    limb(sword.at(-2.5, 0.25), sword.at(-1.9), [[0, 0.24], [0.5, 0.5], [1, 0.34]], guard, 8, { capA: guard });
    sword.head([[-1.0, 1.15], [1.0, 1.15], [1.25, 1.75], [-1.25, 1.75]], guard, guard, 0.36);
  };
  /// A thin curved sword: `long` to the point, swept back `bend`, `wide` across; a pale line down its edge.
  const sabre = (long, bend, wide, mat = 'steel') => {
    const side = (s, k) => { const t = k / 8, w = wide * (t < 0.75 ? 1 : 1 - (t - 0.75) * 3.6); return [-bend * t * t + s * w / 2, 1.7 + t * (long - 1.7)]; };
    const spine = Array.from({ length: 9 }, (_, k) => side(-1, k)), edge = Array.from({ length: 9 }, (_, k) => side(1, k));
    sword.head([...spine, ...[...edge].reverse()], mat, 'steeldk', 0.16);
    sword.line(edge, 0.15, 'plume');
  };

  // ===================================================== Shrikes: a pale head, a black bandit's band across it
  /// The shrike's black mask across his eyes, edged in steel so it reads as a band and not a shadow.
  const mask = () => {
    loft([arc(HY - 0.7, 2.34, -108, 108, 12), arc(HY + 0.1, 2.44, -108, 108, 12), arc(HY + 0.85, 2.34, -108, 108, 12)], 'black', { closed: false });
    for (const x of [-0.8, 0.8]) box([x, HY + 0.1, 2.48], [0.36, 0.18, 0.08], 'plume');
    mirrored(s => plate([[-0.1, 0.85], [-2.4, 1.9], [-0.8, -0.1]], (z, y, t) => [s * 2.42 + t, HY + y, z], 0.1, 'black'));
  };
  /// A pale cap and nape for the black to sit against.
  const pale = (mat = 'plume') => { standIn(); cap(mat, 0.9, 1.07); band('steel', 0.85, 2.7); nape(mat, -2.8); };
  const shrike = {
    helm: {
      a: () => { pale(); mask(); crest(['slate', 'plume', 'slate'], 'black', 8.2); },
      b: () => { pale('linen'); loft([arc(HY - 3.2, 3.1, 62, 298, 10), arc(HY - 0.8, 2.8, 78, 282, 10), arc(HY + 1.0, 2.75, 78, 282, 10)], 'linen', { closed: false }); mask(); crest(['plume', 'slate'], 'black', 8.8); },
      c: () => { pale(); mask(); crest(['slate', 'slate', 'slate'], 'plume', 7.6); },
    },
    torso: {
      a: () => { jerkin('blue', 'blue'); strap(1, 'leatherdk', 0.4, 0.45); chevron('plume', 'slate'); belt('leatherdk'); mantle('slate', 'black', 'plume'); },
      b: () => { jerkin('blue', 'blue'); flap(1, 'navy', 'plume', 8.0); chevron('plume', 'plume'); belt('leather'); mantle('plume', 'black', 'slate'); lure(1.9); },
      c: () => { jerkin('blue', 'navy'); for (const y of [15.9, 17.4]) loft([ring(y, 3.2, 2.45), ring(y + 0.5, 3.25, 2.48)], 'leatherdk'); chevron('plume', 'slate'); flap(1, 'blue', 'plume', 8.4); belt('leatherdk'); mantle('slate', 'plume'); },
    },
    arms: { a: arms('blue', 'leatherdk', 'leatherdk'), b: arms('navy', 'leather', 'leather'), c: arms('linen', 'leatherdk', 'leatherdk') },
    legs: {
      a: J => { thigh(J, 'leatherdk'); shin(J, 'leatherdk'); tall(J, 'leatherdk', 'leather'); boot(J, 'leatherdk'); },
      b: J => { thigh(J, 'navy'); shin(J, 'leather'); tall(J, 'leather', 'blue'); boot(J, 'leather'); },
      c: J => { thigh(J, 'slate'); shin(J, 'leatherdk'); for (const t of [0.35, 0.6, 0.85]) limb(J.knee, J.ankle, [[t, 1.62 - t * 0.55], [t + 0.1, 1.58 - t * 0.55]], 'leather'); boot(J, 'leatherdk'); },
    },
    weapon: {
      a: () => { hilt(); sabre(15.5, 3.4, 1.15); },
      b: () => { hilt('steel', 'blue'); sabre(14.6, 4.4, 1.05); },
      c: () => { hilt(); sabre(16.4, 2.8, 1.2); limb(sword.at(1.9, -0.7), sword.at(2.9, -2.1), [[0, 0.3], [1, 0.03]], 'steeldk', 5); },
    },
  };

  // ===================================================== Butcherbirds
  /// A steel helm with a black iron mask across it and a pale hooked beak: three bands that read from far off.
  const ironFace = () => {
    cap('steel', 0.8, 1.05); nape('steel', -2.8); band('steeldk', 0.85, 2.7);
    loft([arc(HY - 2.3, 2.05, -95, 95, 10), arc(HY - 0.75, 2.4, -100, 100, 10)], 'steel', { closed: false });
    loft([arc(HY - 0.75, 2.46, -105, 105, 12), arc(HY + 0.1, 2.56, -105, 105, 12), arc(HY + 0.9, 2.46, -105, 105, 12)], 'black', { closed: false });
    mirrored(s => {
      plate([[-0.1, 0.9], [-2.6, 2.2], [-0.8, -0.2]], (z, y, t) => [s * 2.52 + t, HY + y, z], 0.1, 'black');
      box([s * 1.1, HY + 0.15, 2.45], [0.55, 0.2, 0.16], 'red', norm([1, s * 0.3, -s * 0.5]));
      box([s * 0.7, HY - 1.55, 2.2], [0.14, 0.5, 0.12], 'black');
    });
    tube([[0, HY + 0.75, 2.55], [0, HY - 0.1, 3.7], [0, HY - 1.2, 3.95], [0, HY - 2.1, 3.15]], [0.6, 0.68, 0.46, 0.05], 'bone', 6, { capA: 'bone' });
  };
  /// A tall comb of red feathers, brow to nape.
  const redComb = (n, long, tip = 'red') => { for (let k = 0; k < n; k++) feather([0, HY + 3.2 - k * k * 0.09, 1.7 - k * 0.8], [0, 1 - k * 0.09, -0.45 - k * 0.2], long - Math.abs(k - 1.5) * 0.5, 0.95, k % 2 ? 'reddk' : 'red', tip, [1, 0, 0], 0.18); };
  const scarf = (tail = 6.5) => {
    const was = into('collar');
    loft([ring(23.4, 1.9, 1.85), ring(22.8, 2.75, 2.45), ring(21.9, 3.0, 2.55), ring(21.4, 2.9, 2.4)], 'red', { capA: 'red' });
    for (const [x, l] of [[-1.2, tail], [0.2, tail - 1.4]]) cloth([[[x - 0.8, 22.4, -2.5], [x + 0.8, 22.4, -2.5]], [[x - 1.6, 20.6, -4.2], [x + 0.4, 20.9, -4.3]], [[x - 2.2 - l * 0.2, 22.2 - l * 0.7, -5.0 - l * 0.45], [x - 0.2 - l * 0.2, 22.4 - l * 0.6, -5.2 - l * 0.45]]], 'red', [0, 0.4, -1], 0.14, 'reddk');
    into(was);
  };
  /// Thorns, as the butcherbird hangs its catch on them.
  const thorns = (y, n, l = 1.7) => { for (let k = 0; k < n; k++) { const a = (k + 0.5) * 2 * Math.PI / n, o = [Math.sin(a), 0, Math.cos(a)]; limb([o[0] * 3.1, y, o[2] * 2.3], [o[0] * (3.1 + l), y - l * 0.45, o[2] * (2.3 + l)], [[0, 0.42], [1, 0.03]], 'bone', 5); } };
  const thornPad = J => {
    into('pad');
    limb(J.shoulder, J.elbow, [[-0.34, 0.4], [-0.18, 1.75], [0.3, 1.9]], 'soot', 10, { capA: 'soot' });
    for (const [x, y, z] of [[1.4, 1.1, 0], [1.2, 0.5, 1.2], [1.2, 0.5, -1.2]]) limb(add(J.shoulder, [J.side * x, y, z]), add(J.shoulder, [J.side * (x + 1.7), y + 1.5, z * 1.6]), [[0, 0.55], [1, 0.03]], 'bone', 5);
  };
  const spike = (v, l = 3.4) => limb(sword.at(v, -0.6), sword.at(v + 1.2, -0.6 - l), [[0, 0.45], [0.45, 0.26], [1, 0.03]], 'steeldk', 6);
  const butcher = {
    helm: {
      a: () => { ironFace(); redComb(5, 6.0); },
      b: () => { ironFace(); redComb(6, 5.2, 'black'); mirrored(s => limb([s * 2.4, HY + 1.4, 0.4], [s * 4.8, HY + 3.4, -0.6], [[0, 0.55], [1, 0.03]], 'bone', 5)); },
      c: () => { ironFace(); redComb(4, 7.2); mirrored(s => feather([s * 2.6, HY + 0.6, -0.2], [s * 0.3, 0.35, -1], 5.4, 0.85, 'slate', 'red', [s, 0, 0])); },
    },
    torso: {
      a: () => { chest('mail'); skirt('mail', 9.8); chest('steel', 0.24, 1, 5); chevron('black', 'slate', 3.0); flap(1, 'blue', 'red', 7.2); flap(-1, 'blue', 'red', 7.6); thorns(14.0, 8); belt(); scarf(); mantle('slate', 'red'); },
      b: () => { chest('mail'); skirt('mail', 9.8); chest('steel', 0.2, 0, 5); for (const y of [16.4, 18.2, 20.0]) loft([ring(y, 3.3, 2.55), ring(y + 0.55, 3.45, 2.65)], 'soot'); flap(1, 'red', 'slate', 7.0); flap(-1, 'blue', 'red', 7.6); thorns(14.2, 6, 1.4); belt('leather'); scarf(8.0); mantle('slate', 'red', 'black'); },
      c: () => { chest('mail'); chest('steel', 0.2, 1, 5); scales([[19.8, 3.55, 2.45, 2.7, 12], [17.6, 3.25, 2.4, 2.6, 12]], ['steel']); skirt('navy', 10.0); flap(1, 'blue', 'red', 7.2, 1.7); chevron('black', 'black', 3.25); belt(); scarf(5.6); mantle('slate', 'red', 'slate'); },
    },
    arms: {
      a: arms('mail', 'steel', 'leatherdk', J => { if (J.side < 0) thornPad(J); }),
      b: arms('blue', 'steel', 'leatherdk', thornPad),
      c: arms('mail', 'steel', 'leatherdk', J => { if (J.side < 0) thornPad(J); }),
    },
    legs: {
      a: J => { thigh(J, 'mail'); shin(J, 'steel'); kneeCop(J, 'steel'); boot(J, 'soot'); },
      b: J => { thigh(J, 'leatherdk'); shin(J, 'mail'); tall(J, 'leatherdk', 'red'); boot(J, 'leatherdk'); },
      c: J => { thigh(J, 'mail'); shin(J, 'steel'); limb(add(J.knee, [0, 0, 1.0]), add(J.knee, [J.side * 0.4, 0.8, 3.0]), [[0, 0.6], [1, 0.03]], 'steeldk', 5); kneeCop(J, 'steel'); boot(J, 'leatherdk'); },
    },
    weapon: {
      a: () => { hilt('soot'); sabre(19.0, 4.2, 1.35); spike(6.0, 2.2); },
      b: () => { hilt('soot', 'red'); sabre(18.0, 5.2, 1.25); spike(5.0, 1.8); spike(8.4, 1.8); },
      c: () => { hilt('soot'); sabre(20.0, 3.6, 1.3); spike(7.2, 2.4); },
    },
  };

  const KITS = {
    talon: { SLOTS: talon, grip: lance.grip, horse: ['plain', 'dun', 'mane', 'barred'] },
    lancer: { SLOTS: lancer, grip: lance.grip, horse: ['plain', 'dun', 'mane', 'blue'] },
    shrike: { SLOTS: shrike, grip: sword.grip, horse: ['plain', 'dun', 'mane', 'plume'] },
    butcher: { SLOTS: butcher, grip: sword.grip, horse: ['plain', 'dun', 'mane', 'red'] },
  };
  const kit = KITS[name];
  return { lib, SLOTS: kit.SLOTS, head: HY, R: S.R, L: S.L, SEAT: S.SEAT, grip: kit.grip, mount: () => T.mount(...kit.horse) };
}

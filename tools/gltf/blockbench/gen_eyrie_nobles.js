// The Eyries' younger nobles (docs/pre-demo/TROOP_DESIGN.md): `heir` (Hooded Heirs: a gilded leather hood and plume,
// a bow, a plain wing blade) and `gyrfalcon` (Gyrfalcon Riders: a white feather cloak, a winged helm, a hawk on the
// shoulder). The Stormwing is in gen_eyrie.js.
// Called with a kit's name by preview_eyrie.js. Shared pieces come from gen_eyrie.js.
async (repo, sink, shared, name) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  const lib = shared ?? load('bb_brevon_lib.js')(sink);
  const S = await load('gen_eyrie.js')(repo, sink, lib, 'eyas');
  const { into, add, mul, norm, loft, ring, arc, limb, tube, box, plate } = lib;
  const T = S.tools;
  const { mirrored, feather, standIn, cap, nape, band, beak, earWings, chest, skirt, belt, strap, flap, quiver, scales, tails,
    upper, fore, bracer, fist, gauntlet, featherPad, thigh, shin, boot, tall, kneeCop, blade, chevron } = T;
  const HY = S.head;

  /// His bow, cased behind the right hip, its upper limb standing out.
  const bowCase = (mat, trim) => {
    const was = into('belt');
    const a = [-3.7, 14.8, -1.4], b = [-5.0, 8.2, -4.2];
    limb(a, b, [[0, 0.95], [0.6, 1.2], [1, 0.35]], mat, 6, { capA: 'leatherdk' });
    for (const t of [0.03, 0.55]) limb(a, b, [[t, 1.1 + t * 0.35], [t + 0.08, 1.12 + t * 0.35]], trim, 6);
    tube([a, [-3.6, 17.6, -2.4], [-3.9, 19.8, -4.4], [-4.1, 20.4, -6.0]], [0.42, 0.34, 0.26, 0.08], 'wood', 6);
    tube([[-4.1, 20.4, -6.0], [-3.9, 14.9, -2.0]], [0.08, 0.08], 'linen', 4);
    into(was);
  };
  /// The nobles' plain wing blade: the Stormwing's shape, shorter, with one feather or none.
  const wing = (outline, edge, ridge, quills = [], wrap = 'blue', trim = 'gold') => {
    blade.haft(-8.5, 15.0, { r: 0.44, wrap, grips: [-1.2, 5.0] });
    limb(blade.at(12.6), blade.at(15.8), [[0, 0.58], [0.6, 0.78], [1, 0.66]], 'steeldk', 8, { capB: 'steeldk' });
    blade.head(outline, 'steel', 'steeldk', 0.24);
    blade.line(edge, 0.24, 'plume');
    mirrored(s => blade.line(ridge, 0.15, 'steeldk', s * 0.28));
    for (const [u, v, l] of quills) feather(blade.at(v, u), add(blade.edge, mul(blade.along, -0.75)), l, 0.58, 'plume', 'slate', blade.flat, 0.18);
    for (const s of [12.4, 15.6]) limb(blade.at(s), blade.at(s + 0.55), [[0, 0.92], [1, 0.92]], trim, 8);
  };
  const arms = (sleeve, forearm, glove, trim, pad) => J => {
    upper(J, sleeve);
    if (pad) pad(J);
    fore(J, forearm);
    if (J.side > 0) gauntlet(J, glove, trim); else { bracer(J, glove, trim, 0.25); fist(J, 'leather'); }
  };

  // ===================================================== Hooded Heirs
  /// A hawk's hood: leather panels, gilded seams, a tall plume off the top.
  const gilded = (mat = 'leather') => {
    standIn(); cap(mat, 0.9, 1.07);
    loft([arc(HY - 3.1, 3.0, 55, 305, 12), arc(HY - 1.0, 2.75, 50, 310, 12), arc(HY + 1.0, 2.72, 45, 315, 12)], mat, { closed: false });
    loft([arc(HY + 0.75, 2.84, 45, 315, 12), arc(HY + 1.3, 2.84, 45, 315, 12)], 'gold', { closed: false });
    loft([ring(HY + 0.95, 2.74, 2.74), ring(HY + 1.5, 2.7, 2.7)], 'gold');
    loft([arc(HY - 3.15, 3.08, 55, 305, 12), arc(HY - 2.7, 3.02, 55, 305, 12)], 'gold', { closed: false });
    tube([[0, HY + 1.2, 2.75], [0, HY + 3.05, 1.65], [0, HY + 3.75, 0], [0, HY + 3.05, -1.65], [0, HY + 1.2, -2.75]], [0.22, 0.24, 0.28, 0.24, 0.2], 'gold', 6);
    box([0, HY + 4.0, 0], [0.4, 0.45, 0.4], 'gold');
  };
  const plume = (mats, l = 6.4) => mats.forEach((m, k) => feather([(k - (mats.length - 1) / 2) * 0.5, HY + 4.1, -0.1], [(k - (mats.length - 1) / 2) * 0.35, 1, -0.75 - Math.abs(k - 1) * 0.15], l - Math.abs(k - (mats.length - 1) / 2) * 1.2, 0.85, m, 'gold', [1, 0, 0]));
  const brigandine = (mat, studs = 'gold') => {
    chest(mat); skirt(mat, 10.0);
    for (const y of [16.0, 17.7, 19.4]) for (const x of [-1.9, -0.65, 0.65, 1.9]) box([x, y, 2.42 - Math.abs(x) * 0.14 + (y - 16) * 0.07], [0.22, 0.22, 0.16], studs);
    loft([ring(10.45, 3.94, 2.86), ring(9.95, 3.98, 2.9)], studs);
  };
  const capelet = (mat, tip) => {
    const was = into('collar');
    loft([ring(23.2, 2.15, 1.78), ring(22.1, 3.4, 2.5)], 'gold');
    for (let k = 0; k < 16; k++) { const a = k * Math.PI / 8, o = [Math.sin(a), 0, Math.cos(a)]; feather([o[0] * 3.2, 22.3, o[2] * 2.4], [o[0] * 0.62, -1, o[2] * 0.42], 3.2, 0.85, k % 2 ? mat : 'barred', tip, add(o, [0, 0.55, 0]), 0.12); }
    into(was);
  };
  const heir = {
    helm: {
      a: () => { gilded(); plume(['plume', 'blue', 'plume']); },
      b: () => { gilded('leatherdk'); plume(['blue', 'plume', 'blue'], 7.2); },
      c: () => { gilded(); plume(['barred', 'plume', 'barred'], 5.8); earWings(1, 3.6, 'plume', 'gold'); },
    },
    torso: {
      a: () => { brigandine('blue'); chevron('plume', 'gold', 2.95); belt('leatherdk', 'gold'); quiver('blue', 'gold', 'plume'); bowCase('leather', 'gold'); capelet('plume', 'gold'); },
      b: () => { brigandine('blue'); chevron('plume', 'plume', 2.95); belt('leather', 'gold'); flap(1, 'blue', 'gold', 7.6); quiver('leatherdk', 'gold', 'plume'); bowCase('leatherdk', 'gold'); capelet('plume', 'slate'); },
      c: () => { brigandine('blue'); chevron('gold', 'plume', 2.95); tails(['blue', 'plume'], 5.4); belt('leatherdk', 'gold'); quiver('leather', 'gold', 'barred'); bowCase('blue', 'gold'); capelet('barred', 'slate'); },
    },
    arms: {
      a: arms('mail', 'leather', 'leather', 'gold'),
      b: arms('blue', 'leather', 'leatherdk', 'gold', J => { into('pad'); limb(J.shoulder, J.elbow, [[-0.3, 0.4], [-0.14, 1.6], [0.28, 1.65]], 'leather', 10, { capA: 'leather' }); limb(J.shoulder, J.elbow, [[0.26, 1.75], [0.38, 1.72]], 'gold', 10); }),
      c: arms('mail', 'leatherdk', 'leather', 'gold'),
    },
    legs: {
      a: J => { thigh(J, 'mail'); shin(J, 'leather'); tall(J, 'leather', 'gold'); boot(J, 'leather'); },
      b: J => { thigh(J, 'navy'); shin(J, 'leatherdk'); tall(J, 'leatherdk', 'gold'); kneeCop(J, 'gold'); boot(J, 'leatherdk'); },
      c: J => { thigh(J, 'blue'); shin(J, 'leather'); tall(J, 'leather', 'gold'); boot(J, 'leatherdk'); },
    },
    weapon: {
      a: () => wing(
        [[-0.6, 15.4], [-1.5, 19.4], [-1.3, 23.4], [0.4, 27.0], [4.4, 30.0], [2.4, 26.4], [1.4, 22.4], [1.2, 18.4], [0.6, 15.4]],
        [[-0.6, 15.4], [-1.5, 19.4], [-1.3, 23.4], [0.4, 27.0], [4.4, 30.0]], [[0, 15.8], [-0.2, 21.0], [0.6, 25.0], [2.2, 27.6]]),
      b: () => wing(
        [[-0.6, 15.4], [-1.8, 20.0], [-1.8, 24.6], [-0.2, 28.0], [3.2, 29.4], [4.8, 28.4], [2.4, 25.8], [1.4, 21.4], [0.6, 15.4]],
        [[-0.6, 15.4], [-1.8, 20.0], [-1.8, 24.6], [-0.2, 28.0], [3.2, 29.4], [4.8, 28.4]], [[0, 15.8], [-0.4, 21.6], [0.2, 25.6], [2.8, 27.8]], [], 'leather'),
      c: () => wing(
        [[-0.6, 15.4], [-1.2, 20.4], [-0.6, 25.0], [1.6, 28.6], [5.6, 30.4], [2.8, 26.6], [1.8, 22.0], [1.4, 18.0], [0.6, 15.4]],
        [[-0.6, 15.4], [-1.2, 20.4], [-0.6, 25.0], [1.6, 28.6], [5.6, 30.4]], [[0, 15.8], [0.2, 22.0], [1.2, 26.0], [3.4, 28.4]], [[1.2, 18.6, 3.6]]),
    },
  };

  // ===================================================== Gyrfalcon Riders
  /// The white cloak: courses of long feathers to below the saddle.
  const whiteCloak = (alt, tip, rows = 4) => {
    const was = into('collar');
    loft([ring(23.2, 2.2, 1.8), ring(21.9, 3.8, 2.65)], 'plume');
    for (let r = 0; r < rows; r++) {
      const n = 6 + (r % 2) + (r > 1 ? 1 : 0), y = 22.1 - r * 3.1, w = 3.4 + r * 0.65;
      for (let k = 0; k < n; k++) {
        const u = -1 + 2 * k / (n - 1);
        feather([u * w, y - u * u * 0.7, -2.8 - r * 0.5 + u * u * 0.8], [u * 0.18, -1, -0.15], 5.6 + (r === rows - 1 ? 1.6 : 0), 1.08, (k + r * 2) % 5 ? 'plume' : alt, tip, [-u * 0.4, 0, -1], 0.14);
      }
    }
    mirrored(s => { for (let k = 0; k < 4; k++) feather([s * (2.5 + k * 0.4), 22.8 - k * 0.3, 1.0 - k * 0.7], [s * 0.75, -1, 0], 4.0, 0.85, 'plume', tip, [s, 0.9, 0], 0.14); });
    into(was);
  };
  /// The gyrfalcon on his left shoulder, white with dark bars, looking where he looks.
  const hawk = (turn = 0) => {
    const was = into('collar');
    const at = [4.9, 24.9, -0.3];
    const body = [[-1.3, -1.7, 0.45], [-0.5, -0.9, 1.05], [0.6, -0.1, 1.15], [1.5, 0.55, 0.7], [1.9, 0.85, 0.45]];
    loft(body.map(([y, z, r]) => ring(at[1] + y, r, r * 1.05, 10, at[0], at[2] + z)), 'plume', { capA: 'barred', capB: 'plume' });
    const head = add(at, [turn * 0.5, 2.4, 1.05]);
    loft([[-0.65, 0.5], [-0.2, 0.78], [0.35, 0.75], [0.75, 0.35]].map(([y, r]) => ring(head[1] + y, r, r, 10, head[0], head[2])), 'plume', { capA: 'plume', capB: 'barred' });
    tube([add(head, [turn * 0.4, 0.05, 0.6]), add(head, [turn * 0.7, -0.05, 1.15]), add(head, [turn * 0.8, -0.55, 1.2])], [0.34, 0.22, 0.04], 'gold', 6);
    mirrored(s => {
      box(add(head, [s * 0.62 + turn * 0.2, 0.16, 0.4]), [0.13, 0.15, 0.15], 'black');
      feather(add(at, [s * 1.1, 1.0, -0.1]), [s * 0.05, -0.75, -0.85], 3.9, 0.82, 'barred', 'slate', [s, 0.1, 0], 0.14);
      tube([add(at, [s * 0.45, -0.9, 0]), add(at, [s * 0.5, -1.85, 0.15]), add(at, [s * 0.5, -2.05, 0.75])], [0.24, 0.2, 0.08], 'gold', 5);
    });
    for (const x of [-0.45, 0, 0.45]) feather(add(at, [x, -0.9, -1.6]), [x * 0.3, -0.75, -0.75], 2.9, 0.45, 'barred', 'slate', [0, 0.7, -0.7], 0.12);
    into(was);
  };
  const winged = () => { standIn(); cap('steel', 0.9, 1.05); nape('steel', -2.8); band('gold', 0.85, 2.7); };
  const cheekPlates = () => mirrored(s => plate([[1.9, 0.8], [0.0, 0.8], [-0.2, -1.5], [1.1, -2.3], [2.1, -1.0]], (z, y, t) => [s * 2.58 + t, HY + y, z], 0.16, 'steel', 'gold'));
  const scaleArmour = (mats, low) => { chest('mail'); scales([[20.3, 3.5, 2.3, 2.7, 14], [18.5, 3.25, 2.35, 2.6, 14], [16.7, 3.0, 2.2, 2.5, 14]], mats); skirt('mail', 10.4); tails(low, 5.8, 14); };
  const gyrfalcon = {
    helm: {
      a: () => { winged(); cheekPlates(); earWings(3, 6.4, 'plume', 'plume'); },
      b: () => { winged(); beak(0.65, 'steel', 'gold'); earWings(3, 5.8, 'plume', 'slate'); },
      c: () => { winged(); cheekPlates(); earWings(2, 6.8, 'plume', 'barred'); feather([0, HY + 3.1, -0.6], [0, 0.7, -1], 6.2, 0.9, 'plume', 'gold', [1, 0, 0]); },
    },
    torso: {
      a: () => { scaleArmour(['steel'], ['steel', 'blue']); flap(1, 'blue', 'gold', 7.0, 2.0); chevron('plume', 'gold', 3.05); belt('leatherdk', 'gold'); bowCase('blue', 'gold'); quiver('blue', 'gold', 'plume'); whiteCloak('plume', 'slate'); hawk(0); },
      b: () => { scaleArmour(['steel', 'steel', 'gold'], ['steel']); strap(-1, 'blue', 0.55, 0.75); flap(1, 'blue', 'gold', 7.2, 2.0); belt('leather', 'gold'); bowCase('leather', 'gold'); quiver('leather', 'gold', 'plume'); whiteCloak('barred', 'slate'); hawk(-0.7); },
      c: () => { scaleArmour(['steel', 'steeldk'], ['steel', 'blue', 'steel']); flap(1, 'blue', 'gold', 7.4); mirrored(s => { for (let k = 0; k < 3; k++) feather([s * 0.35, 19.2 - k * 0.6, 3.1 + k * 0.04], [s, 0.65 - k * 0.3, -0.24], 4.0 - k * 0.45, 0.55, k === 1 ? 'gold' : 'plume', 'gold', [0, 0, 1], 0.14); }); belt('leatherdk', 'gold'); bowCase('blue', 'gold'); quiver('leatherdk', 'gold', 'plume'); whiteCloak('plume', 'plume'); hawk(0.7); },
    },
    arms: {
      a: arms('mail', 'steel', 'leather', 'gold', J => { if (J.side < 0) featherPad(J, ['steel'], 4.2); }),
      b: arms('mail', 'steel', 'leatherdk', 'gold', J => { if (J.side < 0) featherPad(J, ['steel', 'plume', 'steel'], 4.4); }),
      c: arms('blue', 'steel', 'leather', 'gold', J => { if (J.side < 0) featherPad(J, ['plume', 'steel', 'plume'], 4.0); }),
    },
    legs: {
      a: J => { thigh(J, 'mail'); shin(J, 'steel'); kneeCop(J, 'steel'); boot(J, 'steel', 'steeldk'); },
      b: J => { thigh(J, 'mail'); shin(J, 'steel'); tall(J, 'steel', 'gold'); kneeCop(J, 'gold'); boot(J, 'steel', 'steeldk'); },
      c: J => { thigh(J, 'navy'); shin(J, 'steel'); tall(J, 'steel', 'gold'); boot(J, 'steel', 'steeldk'); },
    },
    weapon: {
      a: () => wing(
        [[-0.7, 15.4], [-1.8, 20.0], [-1.7, 24.6], [-0.1, 28.8], [2.8, 31.8], [6.4, 33.2], [3.8, 30.0], [2.2, 26.4], [1.6, 22.0], [1.4, 18.4], [0.7, 15.4]],
        [[-0.7, 15.4], [-1.8, 20.0], [-1.7, 24.6], [-0.1, 28.8], [2.8, 31.8], [6.4, 33.2]], [[0, 15.8], [-0.2, 22.0], [0.6, 26.4], [2.8, 30.2]], [[1.2, 18.4, 4.2], [1.3, 21.4, 3.2]]),
      b: () => wing(
        [[-0.7, 15.4], [-2.1, 20.2], [-2.2, 25.4], [-0.8, 29.8], [1.8, 33.6], [2.4, 29.8], [5.0, 31.4], [3.0, 26.6], [1.8, 21.0], [0.7, 15.4]],
        [[-0.7, 15.4], [-2.1, 20.2], [-2.2, 25.4], [-0.8, 29.8], [1.8, 33.6]], [[0, 15.8], [-0.4, 22.6], [0.2, 27.2], [1.4, 30.4]], [[1.4, 18.6, 4.0], [1.7, 21.6, 3.0]]),
      c: () => wing(
        [[-0.7, 15.4], [-2.4, 20.0], [-2.7, 24.6], [-1.2, 28.6], [2.0, 31.2], [6.0, 31.6], [3.5, 28.0], [2.1, 23.8], [1.9, 19.0], [0.7, 15.4]],
        [[-0.7, 15.4], [-2.4, 20.0], [-2.7, 24.6], [-1.2, 28.6], [2.0, 31.2], [6.0, 31.6]], [[0, 15.8], [-0.6, 21.6], [0.2, 26.2], [3.0, 29.2]], [[1.7, 19.2, 3.8]], 'leather'),
    },
  };

  const KITS = {
    heir: { SLOTS: heir, horse: ['light', 'grey', 'plume', 'blue'] },
    gyrfalcon: { SLOTS: gyrfalcon, horse: ['full', 'grey', 'plume', 'blue'] },
  };
  const kit = KITS[name];
  return { lib, SLOTS: kit.SLOTS, head: HY, R: S.R, L: S.L, SEAT: S.SEAT, grip: blade.grip, mount: () => T.mount(...kit.horse) };
}

// A mockup, not in the game: a bandit band, every man his own mix from one big pile of looted gear (docs/pre-demo/TROOP_DESIGN.md "Bandit
// styling": scavengers, defaced heraldry, earth colours with the bandit king's rag). Run through Blockbench's MCP server:
//   eval(requireNativeModule('fs').readFileSync('<repo>/tools/gltf/blockbench/preview_bandits.js','utf8'))('<repo>')
// Writes .shots/bandits_blockbench/band.png and band_back.png.
async repo => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  newProject(Formats.free);
  const lib = load('bb_brevon_lib.js')(null);
  const { add, mul, sub, norm, part, paint, speckle, loft, ring, arc, limb, tube, box, plate, cloth, dye, face } = lib;
  await new Promise(done => setTimeout(done, 800));
  const rough = (key, base, n = 520) => paint(key, 'm0_' + key, base, px => speckle(px, n, [0.82, 0.9, 1.1, 1.18]));
  rough('earth', '#6b5238'); rough('earthdk', '#43331f'); rough('ash', '#6f6a60'); rough('grime', '#9d8f70');
  rough('fade', '#465670'); rough('rag', '#a23a24'); rough('rust', '#7a5a48', 800); rough('dull', '#8b8c88', 800);
  const S = await load('gen_brevon_stonewall.js')(repo, null, lib);
  const T = S.tools, HY = S.head, { R, L } = S;
  await new Promise(done => setTimeout(done, 800));

  /// Brevon's own piece after a year on a thief's back: rusted, faded, patched.
  const looted = build => dye({ steel: 'dull', steeldk: 'rust', blue: 'fade', navy: 'earthdk', white: 'grime', leather: 'earth', leatherdk: 'earthdk', mail: 'rust', gold: 'rust' }, build);
  /// A stripe of paint daubed across something flat at depth z: from a to b, `w` wide.
  const daub = (a, b, w, at, mat = 'rag') => {
    const d = [b[0] - a[0], b[1] - a[1]], l = Math.hypot(...d), n = [-d[1] / l * w / 2, d[0] / l * w / 2];
    const p = (q, k) => at(q[0] + n[0] * k, q[1] + n[1] * k, 0);
    const m = [(a[0] + b[0]) / 2 + n[0] * 0.5, (a[1] + b[1]) / 2 + n[1] * 0.5];
    plate([[a[0] + n[0] * 0.5, a[1] + n[1] * 0.5], [m[0] + n[0] * 0.8, m[1] + n[1] * 0.8], [b[0] + n[0], b[1] + n[1]],
      [b[0] - n[0] * 0.6, b[1] - n[1] * 0.6], [m[0] - n[0] * 1.3, m[1] - n[1] * 1.3], [a[0] - n[0], a[1] - n[1]]], at, 0.08, mat);
  };
  const front = z => (u, v, t) => [u, v, z + t];
  const back = z => (u, v, t) => [u, v, -z - t];
  /// The king's rag, knotted round the upper arm, its tails hanging.
  const armRag = J => {
    limb(J.shoulder, J.elbow, [[0.42, 1.55], [0.62, 1.5]], 'rag');
    const c = add(J.shoulder, mul(sub(J.elbow, J.shoulder), 0.55));
    for (const [dz, len] of [[-0.3, 2.6], [0.5, 1.8]])
      cloth([0, 0.5, 1].map(k => [-0.4, 0.4].map(u => add(c, [J.side * (1.6 + k * 0.5), -k * len, dz + u * (1 - k * 0.5)]))), 'rag', [J.side, 0, 0], 0.1);
  };
  const rags = (low, mat) => { // a torn hem: tongues of cloth of uneven length
    for (let k = 0; k < 11; k++) {
      const a0 = k * 360 / 11, a1 = a0 + 30, drop = [1.6, 0.6, 2.2, 1.0, 0.3, 1.8, 0.8, 2.0, 0.5, 1.4, 1.1][k];
      const top = arc(low, 3.55, a0, a1, 1).map(p => [p[0], p[1], p[2] * 0.76]);
      const mid = arc(low - drop, 3.8, a0 + 9, a1 - 9, 1).map(p => [p[0], p[1], p[2] * 0.76]);
      const out = [Math.sin((a0 + 15) * Math.PI / 180), 0, Math.cos((a0 + 15) * Math.PI / 180)];
      cloth([top, mid], mat, out, 0.1);
    }
  };
  const tunic = (mat, under, low = 10.6) => {
    loft(T.CHEST.map(([y, x, z]) => ring(y, x - 0.1, z - 0.05)), mat, { capB: under });
    loft([[14.4, 2.85, 2.05], [12.4, 3.2, 2.35], [low, 3.5, 2.6]].map(([y, x, z]) => ring(y, x, z)), mat);
    rags(low + 0.1, mat);
    loft([ring(13.9, 3.0, 2.2), ring(14.9, 3.0, 2.2)], 'earthdk'); // a rope of a belt
    box([2.6, 13.0, 1.7], [0.8, 1.0, 0.7], 'earthdk');
  };
  const patch = (u, v, w, h, mat, z = 2.45) => { plate([[u - w, v - h], [u + w, v - h * 0.7], [u + w * 0.8, v + h], [u - w * 0.9, v + h * 0.8]], front(z), 0.09, mat, 'earthdk'); };
  const sleeve = (mat, bare) => J => {
    limb(J.shoulder, J.elbow, [[-0.08, 0.6], [0.08, 1.35], [0.6, 1.14], [1.05, 0.98]], mat, 8, { capA: mat, capB: mat });
    limb(J.elbow, J.wrist, [[-0.06, 0.94], [0.25, 1.0], [0.62, 0.82], [1.0, 0.68]], bare ? 'skin' : mat, 8, { capA: mat });
    if (bare) limb(J.elbow, J.wrist, [[0.5, 0.95], [0.95, 0.76]], 'earthdk');
    const d = norm(sub(J.wrist, J.elbow));
    box(add(J.wrist, mul(d, 0.7)), [0.7, 0.75, 0.75], 'skin');
  };
  const wraps = (hose, wrap) => J => {
    T.thigh(J, hose);
    limb(J.knee, J.ankle, [[-0.04, 1.12], [0.22, 1.15], [1.1, 0.9]], hose, 8, { capA: hose });
    for (const t of [0.3, 0.5, 0.7, 0.9]) limb(J.knee, J.ankle, [[t, 1.3 - t * 0.28], [t + 0.12, 1.26 - t * 0.28]], wrap);
    dye({ leather: 'earthdk', leatherdk: 'black' }, () => T.foot(J));
  };
  /// The face wrapped to the eyes.
  const scarf = mat => {
    loft([ring(HY - 2.9, 2.5, 2.4), ring(HY - 1.9, 2.3, 2.3), ring(HY - 0.55, 2.22, 2.28)], mat);
    cloth([[HY - 2.4, -2.2], [HY - 4.6, -2.9]].map(([y, z]) => [-0.9, 0.2].map(u => [u, y, z])), mat, [0, 0, -1], 0.1);
  };
  const hood = mat => {
    T.standIn();
    loft([arc(HY - 2.6, 2.6, 40, 320, 10), arc(HY, 2.55, 55, 305, 10), arc(HY + 1.7, 2.45, 45, 315, 10)], mat, { closed: false });
    loft([ring(HY + 1.6, 2.5, 2.5), ring(HY + 2.9, 1.8, 2.0, 12, 0, -0.3), ring(HY + 3.3, 0.5, 0.7, 12, 0, -0.9)], mat, { capB: mat });
    scarf('rag');
    const was = lib.into('collar');
    loft([ring(22.6, 2.3, 2.0), ring(21.4, 3.9, 2.8), ring(20.0, 4.5, 3.0)], mat);
    lib.into(was);
  };

  // ---- weapons, in the right hand ----
  const at = T.at, edge = T.edge, up = T.up, flat = T.flat;
  const haft = (from, to, r = 0.34) => limb(at(from), at(to), [[0, r], [1, r]], 'wood', 6, { capA: 'earthdk', capB: 'earthdk' });
  const cudgel = () => {
    limb(at(-2.2), at(9.5), [[0, 0.32], [0.55, 0.45], [0.8, 1.0], [1, 0.7]], 'wood', 7, { capA: 'earthdk', capB: 'wood' });
    for (const [y, k] of [[7.0, 1], [8.0, -1], [9.0, 1]]) box(add(at(y), mul(edge, 1.0 * k)), [0.14, 0.14, 0.7], 'rust', flat, up, edge);
  };
  const axe = big => () => {
    haft(-3, big ? 13 : 9.5, big ? 0.4 : 0.34);
    const y = big ? 11.4 : 8, k = big ? 1.45 : 1;
    for (const s of big ? [1, -1] : [1]) plate([[0.2, -1.2], [2.6, -2.2], [3.0, 0.1], [2.3, 1.7], [0.2, 0.9]], (u, v, t) => add(at(y + v * k), add(mul(edge, s * u * k), mul(flat, t))), 0.2, 'dull', 'rust');
  };

  const on = (u, v, t) => T.onShield(u, v, 0.66 + t);
  const pauldron = J => { // one looted shoulder of Brevon steel
    looted(() => {
      limb(J.shoulder, J.elbow, [[-0.28, 0.3], [-0.18, 1.45], [0.02, 1.95], [0.3, 1.9]], 'steel', 10, { capA: 'steel' });
      limb(J.shoulder, J.elbow, [[0.3, 2.0], [0.42, 1.96]], 'blue', 10);
    });
  };
  // ---- the pile ----
  rough('green', '#4a5a3c'); rough('teal', '#3f6263'); rough('plum', '#574260'); rough('crimson', '#6e3230'); rough('mustard', '#8a7234'); rough('fur', '#59483a', 900); rough('furpale', '#9a8c76', 900); rough('hairb', '#2c2019'); rough('hairr', '#7a4524'); rough('hairg', '#8d8880'); rough('straw', '#a89258', 900); rough('oldmail', '#5d5a55', 1400);
  await new Promise(done => setTimeout(done, 900));
  let seed = 11;
  const rand = () => (seed = (seed * 16807) % 2147483647) / 2147483647;
  const pick = a => a[rand() * a.length | 0];
  const earths = ['earth', 'earthdk', 'ash', 'grime'], realms = ['fade', 'green', 'teal', 'plum', 'crimson', 'mustard'];
  /// Another realm's cloth on a Brevon pattern.
  const from = (c, build) => dye({ steel: 'dull', steeldk: 'rust', blue: c, navy: 'earthdk', white: 'grime', leather: 'earth', leatherdk: 'earthdk', gold: 'rust', mail: 'oldmail' }, build);
  const skull = hair => {
    loft([ring(HY - 2.3, 1.5, 1.5), ring(HY - 1.2, 2.0, 1.9), ring(HY + 0.6, 2.05, 2.0), ring(HY + 1.8, 1.3, 1.3), ring(HY + 2.05, 0.3, 0.3)], 'skin', { capB: 'skin' });
    T.standIn();
    if (!hair) return;
    loft([arc(HY - 1.3, 2.25, 75, 285, 9), arc(HY + 0.9, 2.3, 75, 285, 9)], hair, { closed: false });
    loft([ring(HY + 0.9, 2.3, 2.25), ring(HY + 2.0, 1.65, 1.6), ring(HY + 2.45, 0.4, 0.4)], hair, { capB: hair });
  };
  const beard = m => loft([arc(HY - 2.9, 1.0, -55, 55, 4), arc(HY - 1.7, 2.3, -65, 65, 5), arc(HY - 1.1, 2.25, -70, 70, 5)], m, { closed: false });
  const cap = (mat, h = 3.2, r = 2.45) => loft([[0.8, r], [1.7, r * 0.96], [h - 0.5, r * 0.65], [h, 0.2]].map(([y, q]) => ring(HY + y, q, q)), mat, { capB: mat });
  const brim = (mat, r, y = 1.0) => loft([ring(HY + y - 0.3, r, r), ring(HY + y, r, r), ring(HY + y + 0.35, 2.3, 2.3)], mat, { capA: mat });
  const HEADS = [
    c => { skull(pick(['hairb', 'hairr', 'hairg'])); if (rand() < 0.6) beard(pick(['hairb', 'hairr', 'hairg'])); },
    c => { skull(); beard(pick(['hairb', 'hairr'])); box([-0.75, HY + 0.1, 2.25], [0.5, 0.4, 0.1], 'black'); loft([ring(HY + 0.45, 2.12, 2.08), ring(HY + 0.7, 2.12, 2.08)], 'black'); },
    c => { hood(pick(earths)); },
    c => { skull(); const m = pick(['rag', 'mustard', 'grime', 'green']); cap(m, 2.8, 2.2); cloth([[HY + 1.4, -2.2], [HY - 1.6, -3.0]].map(([y, z]) => [-0.8, 0.3].map(u => [u, y, z])), m, [0, 0, -1], 0.1); },
    c => { skull(pick(['hairb', 'hairr'])); cap('straw', 3.0, 2.3); brim('straw', 4.4, 1.3); },
    c => { skull(); cap('fur', 3.6, 2.6); loft([ring(HY + 0.7, 2.75, 2.75), ring(HY + 1.6, 2.7, 2.7)], 'furpale'); for (const x of [-2.3, 2.3]) box([x, HY - 0.3, -0.2], [0.35, 1.3, 0.9], 'fur'); },
    c => { skull(); cap('dull', 3.6); brim('rust', 3.6); if (rand() < 0.5) scarf('rag'); },
    c => { skull(); cap('rust', 4.2, 2.35); box([0, HY + 0.2, 2.35], [0.28, 1.1, 0.14], 'rust'); beard('hairb'); },
    c => { from(c, () => S.SLOTS.helm.b()); },
    c => { from(c, () => S.SLOTS.helm.a()); },
    c => { from(c, () => S.SLOTS.helm.c()); },
    c => { skull(); cap('earthdk', 2.6, 2.2); brim('earthdk', 3.1, 1.2); box([2.2, HY + 3.0, -0.5], [0.12, 1.6, 0.4], 'crimson'); scarf(pick(earths)); },
  ];
  const belted = () => { loft([ring(13.9, 3.05, 2.25), ring(14.9, 3.05, 2.25)], pick(['earthdk', 'black', 'rag'])); box([pick([-2.6, 2.6]), 13.0, 1.7], [0.8, 1.0, 0.7], 'earthdk'); };
  const skirtOf = (mat, low) => { loft([[14.4, 2.85, 2.05], [12.4, 3.2, 2.35], [low, 3.5, 2.6]].map(([y, x, z]) => ring(y, x, z)), mat); rags(low + 0.1, mat); };
  const shell = (mat, grow = 0) => loft(T.CHEST.map(([y, x, z]) => ring(y, x - 0.1 + grow, z - 0.05 + grow)), mat, { capB: mat });
  const TORSOS = [
    c => { const m = pick(earths); tunic(m, 'grime'); patch(pick([-1.3, 1.3]), pick([17, 19]), 0.9, 0.9, pick(realms)); },
    c => { shell(pick(['grime', 'earth'])); shell('earthdk', 0.18); plate([[-1.0, 14.6], [1.0, 14.6], [1.7, 21.6], [-1.7, 21.6]], front(2.55), 0.1, 'grime', 'earthdk'); belted(); skirtOf(pick(earths), 11.4); },
    c => { shell('skin'); beltAcross(); shell('fur', 0.0001); loft([ring(22.6, 2.4, 2.0), ring(21.2, 4.6, 3.1), ring(19.4, 4.3, 3.0)], pick(['fur', 'furpale'])); belted(); skirtOf('fur', 11.6); },
    c => { shell('skin'); for (const [x, h] of [[-1.3, 19.3], [1.3, 19.3]]) box([x, h, 2.25], [1.0, 0.7, 0.15], 'skin'); beltAcross(); belted(); skirtOf(pick(earths), 11); },
    c => { shell(c); for (let y = 15.2; y < 21; y += 1.5) loft([ring(y, 3.45, 2.45), ring(y + 0.18, 3.45, 2.45)], 'earthdk'); belted(); skirtOf(c, 10.4); },
    c => { from(c, () => S.SLOTS.torso.a()); daub([-2.4, 20.6], [2.3, 15.2], 1.2, front(2.62)); },
    c => { from(c, () => S.SLOTS.torso.b()); if (rand() < 0.5) daub([2.3, 20.4], [-2.0, 15.6], 1.0, front(2.75)); },
    c => { from(c, () => S.SLOTS.torso.c()); },
    c => { shell('rust'); skirtOf(pick(earths), 11); plate([[-2.4, 15.2], [2.4, 15.2], [2.9, 20.6], [-2.9, 20.6]], front(2.55), 0.22, 'dull', 'rust'); belted(); },
    c => { shell(c); tunic(c, 'grime', 8.0); cloth([[21.8, -2.8, 2.4], [18, -0.4, 2.65], [14.4, 2.8, 2.4]].map(([y, x, z]) => [-0.6, 0.6].map(u => [x + u, y, z])), 'earthdk', [0, 0, 1], 0.14); },
  ];
  const beltAcross = () => cloth([[21.8, -2.8, 2.3], [18, -0.2, 2.6], [14.6, 2.8, 2.3]].map(([y, x, z]) => [-0.45, 0.45].map(u => [x + u, y, z])), 'earthdk', [0, 0, 1], 0.14);
  const ARMS = [
    (J, c) => sleeve(pick(earths), true)(J),
    (J, c) => sleeve(c, rand() < 0.5)(J),
    (J, c) => { dye({ mail: 'skin', earthdk: 'skin' }, () => sleeve('skin', true)(J)); limb(J.elbow, J.wrist, [[0.35, 1.05], [0.9, 0.82]], 'earthdk'); },
    (J, c) => from(c, () => S.SLOTS.arms.a(J)),
    (J, c) => from(c, () => S.SLOTS.arms.c(J)),
    (J, c) => from(c, () => S.SLOTS.arms.b(J)),
  ];
  const LEGS = [
    J => wraps(pick(earths), pick(earths))(J),
    J => wraps(pick(realms), 'earth')(J),
    J => { T.thigh(J, pick([...earths, ...realms])); limb(J.knee, J.ankle, [[-0.04, 1.15], [0.3, 1.2], [1.1, 0.9]], pick(earths), 8); dye({ leather: 'earthdk', leatherdk: 'black' }, () => T.foot(J)); limb(J.knee, J.ankle, [[0.35, 1.5], [0.55, 1.45]], 'earthdk'); },
    J => { wraps('earthdk', 'fur')(J); limb(J.knee, J.ankle, [[0.1, 1.5], [0.85, 1.25]], 'fur'); },
    J => from(pick(realms), () => S.SLOTS.legs.a(J)),
    J => from(pick(realms), () => S.SLOTS.legs.b(J)),
  ];
  const circle = r => [-1, -0.75, -0.35, 0, 0.35, 0.75, 1].map(k => [k * r, r * Math.sqrt(1 - k * k * 0.92)]);
  const SHIELDS = [
    c => { T.shieldBody(circle(4.6), () => 'wood', true); box(T.onShield(0, 0, 1.0), [1.1, 1.1, 0.5], 'rust'); },
    c => { T.shieldBody(circle(3.4), () => c, true); daub([-2.4, -2.0], [2.2, 2.0], 1.0, on); box(T.onShield(0, 0, 1.0), [0.8, 0.8, 0.4], 'dull'); },
    c => { T.shieldBody([[-6.6, 3.0], [0, 3.2], [6.4, 2.9]], () => 'wood', true); for (const v of [-3.5, 2.5]) box(T.onShield(0, v, 0.9), [3.2, 0.45, 0.2], 'rust'); },
    c => { T.shieldBody([[-7.0, 0.7], [-4.6, 2.6], [-1.0, 3.8], [4.6, 3.9]], () => c, true); daub([-3.0, 3.6], [2.2, -4.2], 1.3, on); },
    c => { T.shieldBody([[-8.0, 3.4], [-2.0, 4.0], [6.2, 3.6]], () => c, true); daub([-3.0, 4.6], [3.0, -5.6], 1.5, (u, v, t) => T.onShield(u, v, 0.8 + t)); daub([3.0, 4.4], [-3.0, -5.0], 1.2, (u, v, t) => T.onShield(u, v, 0.92 + t)); },
  ];
  const head2 = (pts, y, side, mat = 'dull', half = 0.2) => plate(pts, (u, v, t) => add(at(y + v), add(mul(edge, side * u), mul(flat, t))), half, mat, 'rust');
  const WEAPONS = [
    cudgel, axe(false), axe(true),
    () => { haft(-9, 17, 0.3); for (const x of [-1.2, 0, 1.2]) limb(add(at(17), mul(edge, x)), add(at(21.5), mul(edge, x)), [[0, 0.22], [1, 0.05]], 'rust', 5); box(at(17), [1.5, 0.25, 0.25], 'rust', edge, up, flat); },
    () => { haft(-10, 16, 0.3); head2([[-0.7, 0], [0.7, 0], [0.9, 1.5], [0, 4.6], [-0.9, 1.5]], 15.6, 1); },
    () => { haft(-6, 12); head2([[-0.3, -0.5], [1.8, 0.4], [3.0, 2.8], [2.2, 4.4], [1.5, 2.6], [-0.3, 1.6]], 10.6, 1); },
    () => { haft(-2.4, 1.2); head2([[-0.6, 1.2], [1.6, 1.2], [1.9, 7.0], [0.2, 8.2], [-0.6, 6.0]], 0, 1); },
    () => { haft(-2.4, 1.2); box(at(1.6), [2.0, 0.3, 0.4], 'rust', edge, up, flat); head2([[-0.55, 0], [0.55, 0], [0.5, 9.5], [0, 11.5], [-0.5, 9.5]], 2, 1, 'dull', 0.14); },
    () => { haft(-3, 6); tube([at(6), add(at(7.5), mul(edge, 1.4)), add(at(6.4), mul(edge, 2.8)), add(at(4.2), mul(edge, 3.2))], [0.12, 0.12, 0.12, 0.12], 'rust', 4); const b = add(at(3.0), mul(edge, 3.3)); box(b, [1.0, 1.0, 1.0], 'rust'); for (const d of [[1.5, 0, 0], [-1.5, 0, 0], [0, -1.5, 0], [0, 0, 1.5]]) box(add(b, d), [0.3, 0.3, 0.3], 'dull'); },
    () => { haft(-3, 9); box(at(9.4), [1.9, 1.2, 1.2], 'rust', edge, up, flat); },
    () => { haft(-7, 13, 0.3); head2([[0, -0.3], [3.4, 0.6], [4.6, 2.6], [3.0, 2.0], [0, 1.0]], 11.6, 1); },
  ];
  /// What hangs off a man: a sack, a bow and quiver, a bedroll, a cape, loot on the belt.
  const EXTRAS = [
    c => loft([ring(12.5, 0.6, 0.6, 8, -3.0, -3.6), ring(14, 2.6, 2.0, 8, -2.6, -4.0), ring(17, 2.3, 1.8, 8, -1.8, -3.8), ring(19, 0.5, 0.5, 8, -0.6, -3.0)], pick(['grime', 'earth'])),
    c => { tube([[4.5, 29, -3], [6, 23, -3.6], [5, 17, -3.8], [1.5, 9, -3.4]], [0.2, 0.4, 0.4, 0.2], 'wood', 6); tube([[-2.5, 14, -3.6], [-4.5, 24, -3.6]], [0.9, 1.0], 'earthdk', 7, { capA: 'earthdk' }); for (const x of [-4.9, -4.3, -3.9]) box([x, 25.2, -3.6], [0.3, 1.0, 0.1], 'grime'); },
    c => { tube([[-3.6, 21.6, -3.2], [3.6, 22.6, -3.2]], [1.3, 1.3], c, 8, { capA: 'earthdk', capB: 'earthdk' }); },
    c => cloth([[22.2, 3.0, -2.7], [15, 4.0, -3.5], [8, 4.6, -4.1]].map(([y, w, z]) => [-1, -0.45, 0, 0.45, 1].map((u, j) => [u * w, y + (y < 9 && j % 2 ? 2.4 : 0), z + u * u * 1.1])), pick([...realms, ...earths, 'fur']), [0, 0, -1], 0.14),
    c => { loft([[0, 1.4], [0.9, 1.25], [1.7, 0.7], [1.9, 0.2]].map(([y, r]) => ring(11.0 + y, r, r, 8, -4.0, 1.0)), 'dull', { capA: 'black', capB: 'dull' }); },
    c => { for (const [x, m] of [[2.4, 'rag'], [3.1, c], [3.7, 'grime']]) cloth([[13.9, 2.9], [10, 3.3]].map(([y, z]) => [-0.35, 0.35].map(u => [x + u, y, z])), m, [0, 0, 1], 0.1); },
  ];

  // ---- the band: every man rolls every slot ----
  const men = 24, per = 8;
  /// Each list is dealt like cards, so nothing repeats until the pile is through.
  const deal = list => { let pile = []; return () => { if (!pile.length) pile = [...list].sort(() => rand() - 0.5); return pile.pop(); }; };
  const dh = deal(HEADS), dt = deal(TORSOS), da = deal(ARMS), dl = deal(LEGS), dw = deal(WEAPONS), ds = deal([...SHIELDS, null, null, null, null]), dx = deal([...EXTRAS, null, null]);
  for (let i = 0; i < men; i++) {
    const x = (i % per - (per - 1) / 2) * 16 + (i / per | 0) * 5 - 5, z = 24 - (i / per | 0) * 26;
    const c = pick(realms), shield = ds(), extra = dx(), weapon = dw(), arm = da(), other = rand() < 0.45 ? da() : arm, leg = dl();
    const tall = 0.9 + rand() * 0.17, wide = 0.88 + rand() * 0.3;
    const m = part('m' + i, [x, 0, z], () => {
      dh()(c); dt()(c); arm(R, c); other(L, c); leg(R); leg(L); weapon(); if (shield) dye({ steel: 'rust' }, () => shield(c)); extra?.(c);
      if (rand() < 0.7) armRag(rand() < 0.5 ? R : L);
      if (rand() < 0.22) from(pick(realms), () => pauldron(rand() < 0.5 ? R : L));
    });
    for (const v of Object.values(m.vertices)) { v[0] = x + (v[0] - x) * wide; v[1] *= tall; v[2] = z + (v[2] - z) * wide; }
    m.preview_controller.updateGeometry(m);
  }
  const renderer = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
  renderer.setClearColor(0x565b66);
  const shots = repo + '/.shots/bandits_blockbench/';
  fs.mkdirSync(shots, { recursive: true });
  const shot = (name, way) => {
    Canvas.updateAll();
    renderer.setSize(2100, 1200);
    const cam = new THREE.PerspectiveCamera(30, 2100 / 1200, 1, 3000), target = [0, 12, -2];
    cam.position.set(...add(target, mul(norm(way), 225)));
    cam.lookAt(new THREE.Vector3(...target));
    Project.model_3d.updateMatrixWorld(true);
    renderer.render(Project.model_3d, cam);
    fs.writeFileSync(shots + name + '.png', renderer.domElement.toDataURL().split(',')[1], 'base64');
  };
  shot('band', [-0.12, 0.55, 1]);
  shot('band_back', [0.2, 0.42, -1]);
  renderer.dispose();
  renderer.forceContextLoss();
  return 'ok';
}

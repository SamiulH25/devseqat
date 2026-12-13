// Vespra's shared pieces (docs/pre-demo/TROOP_DESIGN.md): the petal (rounded lames lapped on shoulders, hems and helms),
// slashed and puffed sleeves, soft caps and kettle hats, thorns and the wavy flamberge for the Black Flame. Built on the
// Stonewall Blade's pose and the pieces Brevon's men are cut from (gen_brevon_stonewall.js, bb_brevon_cloth.js). The kits
// are gen_vespra.js, gen_vespra_pole.js, gen_vespra_horse.js and gen_vespra_flame.js, which call this.
// 16 units = 1 m, +Y up, +Z forward, his right hand at -X. Colours are the game's slots: `blue` and `navy` are the
// company's main colour, `white` its second, `red` the city's crimson (the kit's accent), `shirt` and `linen` undyed cloth,
// `soot` black iron, `ember` the Black Flame's seams, `bone` the pale of its tabards.
async (repo, sink, shared) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  const lib = shared ?? load('bb_brevon_lib.js')(sink);
  const S = await load('gen_brevon_stonewall.js')(repo, sink, lib);
  const C = load('bb_brevon_cloth.js')(lib, S);
  const { into, sub, add, mul, dot, cross, len, norm, mix, mean, face, loft, ring, arc, around, limb, tube, box, plate, cloth, dye } = lib;
  const T = S.tools, HY = S.head, CHEST = T.CHEST;
  const { standIn } = T;
  const LV = sink?.level ?? 0;
  /// Fewer of a thing the further off it is seen.
  const few = n => Math.max(4, Math.round(n * [1, 0.7, 0.5][LV]));

  // the stuffs Brevon has no pixels for: the game borrows pixels for them (export_vespra_kits.js)
  if (!lib.vespraPainted) {
    lib.vespraPainted = true;
    const weave = px => { for (let x = 0; x < 64; x += 8) px(x + 5, 0, 0.93, 1, 64); lib.speckle(px, 200, [0.94, 1.05]); };
    lib.paint('shirt', 'm0_shirt', '#e2ddcd', weave);
    lib.paint('bone', 'm0_bone', '#d9cba6', px => lib.speckle(px, 140, [0.92, 1.05]));
    lib.paint('ember', 'm0_ember', '#e8741e', px => lib.speckle(px, 160, [0.82, 1.1, 1.25]));
    // black iron: dark, but with a sheen along its planes or it reads as a hole
    lib.paint('char', 'm0_char', '#5c5654', px => {
      for (let x = 0; x < 64; x += 16) { px(x + 3, 0, 1.3, 2, 64); px(x + 5, 0, 1.12, 1, 64); px(x + 11, 0, 0.8, 3, 64); }
      lib.speckle(px, 90, [0.85, 1.15, 1.3]);
    });
    if (!sink) await new Promise(done => setTimeout(done, 1000)); // the textures load on their own time
  }

  // ================= poses =================
  const REACH = [4.5, 3.8]; // upper arm and forearm
  /// An arm out to a wrist at `wrist`, the elbow bent towards `pole`.
  const reach = (J, wrist, pole) => {
    const [l1, l2] = REACH, d = sub(wrist, J.shoulder), dn = norm(d), D = Math.min(len(d), l1 + l2 - 0.05);
    const a = (l1 * l1 - l2 * l2 + D * D) / (2 * D), h = Math.sqrt(Math.max(0, l1 * l1 - a * a));
    const across = norm(sub(pole, mul(dn, dot(pole, dn))));
    return { ...J, elbow: add(J.shoulder, add(mul(dn, a), mul(across, h))), wrist: add(J.shoulder, mul(dn, D)) };
  };
  /// An arm with its hand (the middle of the fist) at `hand`.
  const armTo = (J, hand, pole) => {
    const first = reach(J, hand, pole);
    return reach(J, sub(hand, mul(norm(sub(hand, first.elbow)), 0.72)), pole);
  };
  const gripOf = J => add(J.wrist, mul(norm(sub(J.wrist, J.elbow)), 0.72));
  const POSES = {
    // sword and shield, as the Stonewall Blade stands
    guard: { R: S.R, L: S.L },
    // a two-hander upright before him, right hand under the guard, left hand below it
    // (Puppet3D puts the off hand OffHandOffset = 0.24 m = 3.84 units below the main hand, towards the pommel)
    two: (() => { const lo = [0.4, 15.6, 3.6]; return { R: armTo(S.R, add(lo, mul(norm([-0.4, 0.9, 0.1]), 3.84)), [-1, -1, -0.4]), L: armTo(S.L, lo, [1, -1, -0.5]) }; })(),
    // a polearm upright in both hands
    pole: { R: armTo(S.R, [-3.6, 14.6, 4.0], [-1, -1, -0.4]), L: armTo(S.L, [-3.0, 18.6, 4.3], [1, -1, -0.5]) },
  };

  // ================= the petal =================
  const frameAt = (base, rad, tan, dir = null) => ({ base, rad: norm(rad), tan: norm(tan), dir });
  /// Places on a level ellipse at height y, from angle a0 to a1 degrees (0 the front, 90 his left).
  const ellipse = (y, rx, rz, n, a0 = 0, a1 = 360, cx = 0, cz = 0) => Array.from({ length: n }, (_, k) => {
    const a = (a0 + (a1 - a0) * (k + 0.5) / n) * Math.PI / 180;
    return frameAt([cx + rx * Math.sin(a), y, cz + rz * Math.cos(a)], [Math.sin(a) / rx, 0, Math.cos(a) / rz], [rx * Math.cos(a), 0, -rz * Math.sin(a)]);
  });
  /// Places on a ring about the axis `dir` through p.
  const circle = (p, dir, r, n) => around(p, dir, r, n).map(q => { const rad = sub(q, p); return frameAt(q, rad, cross(norm(dir), rad)); });
  const perimeter = (rx, rz) => Math.PI * (3 * (rx + rz) - Math.sqrt((3 * rx + rz) * (rx + 3 * rz)));
  /// Petals hung from the places, each `w` half wide and `h` long, dropping along `dir` and leaning out `lean` as they fall,
  /// alternate ones in `alt`. They are single skins over something solid: `inside` is a point within it.
  const petals = (places, dir, w, h, lean, mat, inside, alt = mat) => places.forEach((f, k) => {
    const d = f.dir ?? dir, ww = typeof w === 'function' ? w(k) : w, hh = typeof h === 'function' ? h(k) : h;
    const to = (u, v) => add(f.base, add(mul(f.tan, u), add(mul(d, -v), mul(f.rad, -v * lean))));
    const [p0, p1, p2, p3, p4, p5, p6] = [[-ww, 0], [ww, 0], [ww * 1.05, -hh * 0.4], [ww * 0.55, -hh * 0.82], [0, -hh], [-ww * 0.55, -hh * 0.82], [-ww * 1.05, -hh * 0.4]].map(([u, v]) => to(u, v));
    const m = k % 2 ? alt : mat;
    if (LV === 2) { face([p0, p1, p4], m, inside); return; }
    face([p0, p1, p2, p6], m, inside);
    face([p6, p2, p3, p5], m, inside);
    face([p5, p3, p4], m, inside);
  });
  /// A hem of petals round an ellipse at height y, hanging `drop` below it.
  const hem = (y, rx, rz, drop, { n = 14, mat, alt = mat, lean = 0.12, a0 = 0, a1 = 360, inside = null } = {}) => {
    const m = few(n);
    petals(ellipse(y, rx, rz, m, a0, a1), [0, -1, 0], perimeter(rx, rz) * (a1 - a0) / 360 / m / 2 * 1.2, drop, lean, mat, inside ?? [0, y - 2, 0], alt);
  };
  /// A thorn: a four-sided spike from p along d.
  const thorn = (p, d, l, r, mat = 'soot') => limb(p, add(p, mul(norm(d), l)), [[0, r], [1, 0.02]], mat, 4, { capA: mat });
  /// A cloth rosette on the side of a cap: a dome, scalloped, with a bone button.
  const rosette = (p, out, r = 1.55, mat = 'red', heart = 'bone') => {
    const o = norm(out);
    limb(p, add(p, mul(o, 0.42)), [[0, r], [0.55, r * 0.9], [1, r * 0.55]], mat, 8, { capB: mat });
    if (LV < 2) circle(add(p, mul(o, 0.1)), o, r * 1.02, few(8)).forEach(f => limb(f.base, add(f.base, mul(f.rad, 0.34)), [[0, 0.3], [1, 0.1]], mat, 4, { capB: mat }));
    limb(add(p, mul(o, 0.38)), add(p, mul(o, 0.7)), [[0, r * 0.4], [1, r * 0.3]], heart, 6, { capB: heart });
  };
  /// A hanging tassel from p.
  const tassel = (p, mat = 'red', l = 2.6, r = 0.55) => {
    box(p, [0.22, 0.22, 0.22], 'leatherdk');
    tube([add(p, [0, -0.2, 0]), add(p, [0, -l * 0.35, 0.05]), add(p, [0, -l, 0.1])], [r * 0.5, r, r * 0.35], mat, 6, { capB: mat });
  };

  // ================= heads =================
  /// A soft cap pulled over the brow: its crown swelling over a band, cocked to one side. cock > 0 tips it to his left.
  const softCap = ({ mat = 'blue', band = 'leatherdk', swell = 1.35, cock = 0.7, high = 3.3, cord = null, roll = false } = {}) => {
    const rows = [[0.55, 2.62, 0], [1.05, 2.8, 0.08], [1.8, 2.55 * swell, 0.45], [2.6, 2.7 * swell, 0.85], [3.1, 2.3 * swell, 1], [high, 1.55 * swell, 1], [high + 0.4, 0.6 * swell, 1]];
    loft(rows.map(([y, r, k]) => ring(HY + y, r, r * 0.96, 12, cock * k * swell, -0.25 * k)), mat, { capB: mat });
    loft([ring(HY + 0.5, 2.64, 2.68), ring(HY + 1.1, 2.7, 2.74)], band);
    if (roll) loft([ring(HY + 0.4, 2.95, 3.0), ring(HY + 0.85, 3.12, 3.17), ring(HY + 1.3, 2.9, 2.95)], band);
    if (cord) loft([ring(HY + 1.2, 2.84, 2.88), ring(HY + 1.4, 2.84, 2.88)], cord);
  };
  /// A coif over the head and shoulders, the face bare.
  const coif = mat => {
    loft([arc(HY - 2.2, 2.34, 48, 312, 10), arc(HY - 0.2, 2.40, 48, 312, 10), arc(HY + 1.1, 2.36, 48, 312, 10)], mat, { closed: false });
    loft([ring(HY - 3.0, 2.30, 2.34), ring(HY - 1.4, 2.34, 2.40).map(([x, y, z]) => [x, y - Math.max(0, z / 2.4) ** 2, z])], mat);
    T.drape(HY - 2.5, mat);
  };
  /// Where the cap's side is, for a rosette: out to his left, a little forward.
  const capSide = (up = 1.5, k = 1) => [2.95 * k, HY + up, 0.8];
  /// A broad felt hat: a brim and a crown over a coif.
  const felt = ({ coif = 'linen', shell = 'russet', band = 'red', brim = 4.3, under = 'leatherdk' } = {}) =>
    C.bellHat({ coif, shell, band, brim, brimY: 0.35, under, knob: false });
  /// A kettle hat over a coif: wide brim, rounded crown. Rivets, a nasal and a petalled brim are the options.
  const kettle = ({ coif = 'mail', shell = 'steel', band = 'red', brim = 3.9, petal = null, rivets = false, nasal = false, cheeks = null, tuft = null, ridge = false } = {}) => {
    C.bellHat({ coif, shell, band, brim, brimY: 0.4, knob: false, nasal, cheeks, rivets, tuft });
    if (petal) hem(HY + 0.45, brim, brim, 0.8, { n: 16, mat: petal, lean: 0.4, inside: [0, HY + 1.4, 0] });
    if (ridge) tube([[0, HY + 3.05, 1.2], [0, HY + 3.85, 0.3], [0, HY + 3.9, -0.8], [0, HY + 3.2, -1.6]], [0.22, 0.3, 0.3, 0.22], shell, 5);
  };

  // ================= torsos =================
  /// The chest's half width and depth at height y.
  const chestAt = y => {
    for (let i = 0; i + 1 < CHEST.length; i++)
      if (y <= CHEST[i + 1][0]) { const t = (y - CHEST[i][0]) / (CHEST[i + 1][0] - CHEST[i][0]); return [CHEST[i][1] + (CHEST[i + 1][1] - CHEST[i][1]) * t, CHEST[i][2] + (CHEST[i + 1][2] - CHEST[i][2]) * t]; }
    return [CHEST[CHEST.length - 1][1], CHEST[CHEST.length - 1][2]];
  };
  /// A doublet to the hip over a short skirt, hemmed in petals. stripe(i, j) picks the cloth; the yoke is above the arms.
  const doublet = (stripe, { yoke = null, low = 11.4, hemMat = 'blue', alt = 'shirt', sash = null, lace = false } = {}) => {
    loft(CHEST.map(([y, x, z]) => ring(y, x + 0.05, z + 0.05)), yoke ? (i, j) => i >= 3 ? yoke : stripe(i, j) : stripe, { capB: yoke ?? 'linen' });
    loft([[14.45, 2.9, 2.05], [12.9, 3.4, 2.5], [low, 3.75, 2.8]].map(([y, x, z]) => ring(y, x, z)), stripe);
    V.hem(low, 3.77, 2.82, 1.7, { n: 14, mat: hemMat, alt, lean: 0.14 });
    if (lace) tube([[0, 14.6, 2.1], [0, 17.5, 2.4], [0, 20.8, 2.2]], [0.13, 0.13, 0.13], 'leatherdk', 4);
    T.belt();
    if (sash) C.strap(1, sash, 0.2);
  };
  /// A brigandine: cloth over plates, rivet heads in rows down the front, a short skirt of the same.
  const brigandine = (mat, { stud = 'steel', rows = [16.3, 18.0, 19.7], low = 11.4, hemMat = mat, alt = 'shirt' } = {}) => {
    loft(CHEST.map(([y, x, z]) => ring(y, x + 0.12, z + 0.12)), mat, { capB: mat });
    loft([[14.45, 2.97, 2.12], [12.9, 3.45, 2.55], [low, 3.78, 2.85]].map(([y, x, z]) => ring(y, x, z)), mat);
    rows.forEach(y => {
      const [x, z] = V.chestAt(y);
      ring(y, x + 0.16, z + 0.16, 12).forEach((p, j) => { if ([0, 1, 2, 9, 10, 11].includes(j)) box(p, [0.15, 0.15, 0.15], stud); });
    });
    V.hem(low, 3.8, 2.87, 1.6, { n: 14, mat: hemMat, alt, lean: 0.14 });
    T.belt();
  };

  /// A quilted jack in the guild's colour, its skirt hemmed in petals.
  const jack = (a, b, { hem = 'white', hemMat = a, alt = 'red', tabard = null, straps = false, sword = false } = {}) => {
    C.gambeson({ a, b, hem, tabard, straps, sword });
    V.hem(10.1, 3.92, 2.9, 1.5, { n: 14, mat: hemMat, alt, lean: 0.14 });
  };
  /// The company's tabard over plate or mail, front and back, its hem in petals.
  const tabard = (mat, { trim = null, low = 8.6, petal = mat, alt = petal, edge = null, drop = 1.7 } = {}) => {
    for (const s of [1, -1]) {
      const rows = [[21.3, 1.5, 2.38], [19.1, 1.85, 2.68], [17.0, 1.85, 2.6], [14.8, 1.9, 2.6], [12.0, 2.15, 2.95], [low + drop, 2.4, 3.22]];
      cloth(rows.map(([y, w, z]) => [-1, -0.34, 0.34, 1].map(u => [u * w, y, s * (z - u * u * 0.3)])), (i, j) => edge && (j === 0 || j === 2) ? edge : mat, [0, 0, s], 0.1, 'navy');
      const n = few(5), w = 2.4 / n * 1.18;
      petals(Array.from({ length: n }, (_, k) => { const u = -1 + (k + 0.5) * 2 / n; return frameAt([u * 2.4, low + drop, s * (3.22 - u * u * 0.3)], [0, 0, s], [1, 0, 0]); }),
        [0, -1, 0], w, drop, 0.1, petal, [0, low, 0], alt);
      if (trim) cloth([[-1, 0, 1].map(u => [u * 2.4, low + drop + 0.05, s * (3.24 - u * u * 0.3)]), [-1, 0, 1].map(u => [u * 2.4, low + drop - 0.4, s * (3.24 - u * u * 0.3)])], trim, [0, 0, s], 0.1);
    }
  };

  // ================= arms =================
  /// A sleeve puffed and slashed: stripes of `a` and `b` swelling between bands, the forearm close in `fore`.
  const puffSleeve = (J, { a = 'blue', b = 'shirt', puff = 1, fore = 'shirt', band = 'red', cuff = 'leatherdk', glove = false, bracer = null } = {}) => {
    const stripe = (i, j) => j % 2 ? b : a;
    limb(J.shoulder, J.elbow, [[-0.1, 0.6], [0.06, 1.3 * puff], [0.18, 1.72 * puff], [0.3, 1.58 * puff], [0.36, 1.18 * puff], [0.42, 1.55 * puff], [0.52, 1.75 * puff], [0.62, 1.5 * puff], [0.68, 1.16 * puff], [0.76, 1.15], [0.92, 1.02], [1.05, 0.96]], stripe, 10, { capA: a, capB: a });
    for (const t of [0.36, 0.68]) limb(J.shoulder, J.elbow, [[t - 0.025, 1.3 * puff], [t + 0.025, 1.3 * puff]], band, 10);
    into('farm');
    limb(J.elbow, J.wrist, [[-0.06, 0.95], [0.25, 1.08], [0.62, 0.88], [0.98, 0.66]], fore, 8, { capA: fore });
    if (bracer) {
      limb(J.elbow, J.wrist, [[0.32, 1.17], [0.96, 0.9]], bracer, 8, { capA: bracer });
      for (const t of [0.44, 0.7]) limb(J.elbow, J.wrist, [[t, 1.26 - t * 0.3], [t + 0.07, 1.24 - t * 0.3]], 'leatherdk');
    }
    limb(J.elbow, J.wrist, [[0.9, 0.78], [0.98, 0.78]], cuff);
    if (glove) T.gauntlet(J); else C.bareHand(J);
  };
  /// Courses of steel petals lapping down from the shoulder, over a cap on the joint.
  const pauldron = (J, { mat = 'steel', rim = 'red', courses = 3, big = 1, alt = mat, sharp = 1 } = {}) => {
    into('pad');
    const d = norm(sub(J.elbow, J.shoulder)), at = t => mix(J.shoulder, J.elbow, t);
    limb(J.shoulder, J.elbow, [[-0.28, 0.3 * big], [-0.18, 1.35 * big], [0.02, 1.78 * big], [0.14, 1.84 * big]], mat, 10, { capA: mat });
    limb(J.shoulder, J.elbow, [[0.13, 1.88 * big], [0.19, 1.88 * big]], rim, 10);
    for (let k = 0; k < Math.min(courses, [9, 3, 2][LV]); k++) {
      const t = 0.17 + k * 0.15, r = (1.9 + k * 0.08) * big;
      petals(circle(at(t), d, r, few(10)), d, 0.66 * big / sharp, 1.15 * big * sharp, 0.2 + (sharp - 1) * 0.35, k % 2 ? alt : mat, at(t), alt);
      if (LV < 2) limb(J.shoulder, J.elbow, [[t - 0.015, r * 1.0], [t + 0.015, r * 1.0]], k % 2 ? mat : rim, 10);
    }
  };

  // ================= weapons =================
  /// A weapon's own measures: held in `grip`, its haft running `along`, its edge towards `belly`.
  const held = (grip, along, belly) => {
    const edge = norm(sub(belly, mul(along, dot(belly, along))));
    const flat = norm(cross(along, edge));
    const at = (s, e = 0, t = 0) => add(grip, add(mul(along, s), add(mul(edge, e), mul(flat, t))));
    const onBlade = (u, v, t) => at(v, u, t); // u out along the edge, v along the haft
    const haft = (from, top, { wrap = 'leatherdk', butt = 'steeldk', r = 0.38, grips = [-1.1], mat = 'wood' } = {}) => {
      limb(at(from), at(top), [[0, r], [1, r]], mat, 8, { capA: butt, capB: butt });
      limb(at(from - 0.5), at(from + 0.5), [[0, r * 0.5], [0.5, r * 1.6], [1, r * 1.05]], butt, 8, { capA: butt });
      for (const s of grips) limb(at(s), at(s + 2.2), [[0, r + 0.14], [1, r + 0.14]], wrap, 8);
    };
    const head = (outline, mat = 'steel', rim = 'steeldk', half = 0.26) => plate(outline, onBlade, half, mat, rim);
    const line = (pts, r, mat, t = 0) => tube(pts.map(p => onBlade(p[0], p[1], t)), pts.map(() => r), mat, 5);
    return { edge, flat, along, at, onBlade, haft, head, line, grip: { at: grip, x: mul(flat, -1), y: along, z: edge, lift: 0 } };
  };
  /// A blade down a held weapon: [along, back edge, cutting edge] stations, a ridge down its middle.
  const blade = (h, stations, { mat = 'steel', dark = 'steeldk', tip = null } = {}) => loft(stations.map(([s, a, b]) => {
    const m = a + (b - a) * 0.5;
    return [h.at(s, a), h.at(s, m, 0.17), h.at(s, b), h.at(s, m, -0.17)];
  }), (i, j) => (j === 1 || j === 2) ? mat : dark, { capA: dark, capB: tip ?? mat });


  // ================= plate =================
  const BREAST = [[14.3, 2.75, 1.95], [16.0, 2.80, 2.10], [17.5, 3.15, 2.35], [19.4, 3.55, 2.50], [21.0, 3.50, 2.15], [22.3, 2.30, 1.55]];
  /// A steel collar with petals fanned over the shoulders.
  const gorget = (mat = 'steel', rim = 'red', alt = 'steeldk') => {
    const was = into('collar');
    loft([ring(21.5, 3.45, 2.45), ring(22.4, 2.85, 2.40), ring(23.2, 2.30, 2.25)], mat);
    loft([ring(21.35, 3.55, 2.52), ring(21.65, 3.48, 2.48)], rim);
    hem(21.45, 3.52, 2.52, 1.1, { n: 12, mat, alt, lean: 0.35, inside: [0, 19, 0] });
    into(was);
  };
  /// Half-plate: a ridged breastplate, courses of petal tassets, a collar of petals.
  const halfPlate = ({ mat = 'steel', alt = 'steeldk', rim = 'red', ridge = true, tassets = 2, collar = true } = {}) => {
    loft(BREAST.map(([y, x, z]) => ring(y, x, z)), mat, { capB: mat });
    if (ridge) tube([[0, 14.6, 2.0], [0, 17.0, 2.42], [0, 19.4, 2.62], [0, 21.0, 2.25]], [0.2, 0.25, 0.25, 0.2], alt, 5);
    loft([ring(14.35, 2.78, 1.97), ring(13.3, 3.02, 2.18)], mat);
    loft([ring(13.45, 3.05, 2.21), ring(13.3, 3.08, 2.24)], rim);
    for (let k = 0; k < Math.min(tassets, [3, 2, 1][LV]); k++)
      hem(13.2 - k * 1.3, 3.1 + k * 0.2, 2.25 + k * 0.18, 1.9, { n: 12, mat: k % 2 ? alt : mat, alt: k % 2 ? mat : alt, lean: 0.12 });
    if (collar) gorget(mat, rim, alt);
    T.belt();
  };
  /// An arm in plate: sleeve, couter, vambrace, gauntlet, and (if `courses`) petal pauldrons.
  const plateArm = (J, { mat = 'steel', alt = 'steeldk', rim = 'red', under = null, courses = 3, glove = 'steel', big = 1, padAlt = mat, sharp = 1 } = {}) => {
    const u = under ?? mat;
    limb(J.shoulder, J.elbow, [[-0.08, 0.55], [0.06, 1.3], [0.35, 1.28], [0.75, 1.06], [1.05, 0.96]], u, 8, { capA: u, capB: u });
    limb(J.shoulder, J.elbow, [[0.84, 1.08], [0.96, 1.44], [1.1, 1.4], [1.17, 0.88]], mat);
    for (const s of T.outer(J)) box(add(J.elbow, [s * 1.4, 0, 0]), [0.14, 0.6, 0.6], alt);
    into('farm');
    limb(J.elbow, J.wrist, [[-0.06, 0.95], [0.25, 1.12], [0.62, 0.92], [0.98, 0.7]], mat, 8, { capA: mat });
    limb(J.elbow, J.wrist, [[0.26, 1.16], [0.32, 1.16]], rim);
    limb(J.elbow, J.wrist, [[0.9, 0.76], [0.96, 0.76]], rim);
    T.gauntlet(J, glove, alt);
    if (courses) pauldron(J, { mat, rim, alt: padAlt, courses, big, sharp });
  };
  /// A steel shoe, pointed.
  const sabaton = (J, mat = 'steel', long = 3.5) => {
    const [x, , z] = J.ankle;
    const st = [[-1.1, 0.70, 1.45], [-0.5, 1.0, 2.05], [0.5, 1.05, 1.65], [1.8, 0.8, 1.05], [long, 0.1, 0.55]];
    const cut = ([dz, w, h]) => [[x - w, 0.3, z + dz], [x + w, 0.3, z + dz], [x + w * 0.92, h * 0.7, z + dz], [x + w * 0.5, h, z + dz], [x - w * 0.5, h, z + dz], [x - w * 0.92, h * 0.7, z + dz]];
    loft(st.map(cut), mat, { capA: mat, capB: mat });
    const sole = ([dz, w]) => [[x - w - 0.08, 0, z + dz], [x + w + 0.08, 0, z + dz], [x + w + 0.08, 0.32, z + dz], [x - w - 0.08, 0.32, z + dz]];
    loft(st.map(sole), 'leatherdk', { capA: 'leatherdk', capB: 'leatherdk' });
  };
  /// A leg in plate over mail: cuisse, a poleyn with a fan of petals, greave, and a steel shoe (or the Stonewall's leather one).
  const plateLeg = (J, { mat = 'steel', alt = 'steeldk', rim = 'red', under = 'mail', shoe = 'steel', fan = true } = {}) => {
    limb(J.hip, J.knee, [[-0.05, 1.45], [0.2, 1.68], [0.68, 1.38], [1.04, 1.14]], mat, 8, { capA: under, capB: under });
    limb(J.hip, J.knee, [[0.72, 1.42], [0.78, 1.4]], rim);
    limb(add(J.knee, [0, 0, 0.1]), add(J.knee, [0, 0, 1.7]), [[0, 1.28], [0.55, 1.06], [0.85, 0.6], [1, 0.12]], mat, 8, { capB: mat });
    if (fan && LV < 2) for (const s of T.outer(J)) {
      const c = add(J.knee, [s * 1.45, 0.5, 0.2]);
      petals([-0.9, 0, 0.9].map((z, k) => frameAt(add(c, [0, 0, z]), [s, 0, 0], [0, 0, 1])), [0, -1, 0], 0.5, 1.6, 0.15, alt, add(J.knee, [0, 0, 0]), mat);
    }
    into('shin');
    limb(J.knee, J.ankle, [[-0.04, 1.12], [0.22, 1.22], [0.8, 0.9]], under, 8, { capA: under });
    limb(J.knee, J.ankle, [[0.1, 1.28], [0.3, 1.4], [0.7, 1.1], [0.96, 1.02]], mat);
    limb(J.knee, J.ankle, [[0.93, 1.1], [1.0, 1.1]], rim);
    if (shoe === 'steel') sabaton(J, mat); else T.foot(J);
  };

  const tools = {
    reach, armTo, gripOf, POSES, frameAt, ellipse, circle, perimeter, petals, hem, thorn, rosette, tassel, softCap, coif, capSide, felt, kettle,
    chestAt, doublet, brigandine, jack, tabard, puffSleeve, pauldron, held, blade, few, BREAST, gorget, halfPlate, plateArm, sabaton, plateLeg,
  };
  return { lib, S, C, T, tools, HY, CHEST };
}

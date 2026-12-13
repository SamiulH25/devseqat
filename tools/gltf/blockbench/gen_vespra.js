// Vespra's sword line (docs/pre-demo/TROOP_DESIGN.md): the Civic Militia (`militia`), Ward Swordsmen (`ward`), Greatswords
// (`greatsword`) and Rose Blades (`roseblade`): slashed and puffed cloth, soft caps and kettle hats, brigandines, then coats
// of plates and half-plate lapped in petals. Called with a kit's name by preview_vespra.js and export_vespra_kits.js;
// returns its three of every part. Shared pieces come from gen_vespra_base.js.
async (repo, sink, shared, name) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  const lib = shared ?? load('bb_brevon_lib.js')(sink);
  const B = await load('gen_vespra_base.js')(repo, sink, lib);
  const { S, C, T, tools: V, HY, CHEST } = B;
  const { into, add, sub, mul, norm, mix, face, loft, ring, arc, limb, tube, box, plate, cloth } = lib;
  const { standIn, belt, scabbard, onShield, shieldBody, sx, sz } = T;
  const W = S.SLOTS;
  const LV = sink?.level ?? 0;

  // ---------- shields ----------
  const ROUND = [[-4.4, 0.8], [-3.6, 2.8], [-1.9, 4.1], [0, 4.4], [1.9, 4.1], [3.6, 2.8], [4.4, 0.8]];
  const BUCK = [[-2.7, 0.5], [-2.2, 1.7], [-1.1, 2.55], [0, 2.8], [1.1, 2.55], [2.2, 1.7], [2.7, 0.5]];
  const boss = (r, h, mat = 'steel', up = 0.4) => limb(onShield(0, 0, up), onShield(0, 0, up + h), [[0, r], [0.3, r * 0.82], [0.75, r * 0.55], [1, 0.1]], mat, 10, { capB: mat });
  /// Petals lapped round a round shield's face, their points to the middle.
  const rimPetals = (r, drop, mat, alt, lift = 0.66, n = 12) => {
    const m = V.few(n);
    V.petals(Array.from({ length: m }, (_, k) => {
      const a = (k + 0.5) * 2 * Math.PI / m, rad = add(mul(sx, Math.cos(a)), [0, Math.sin(a), 0]), tan = add(mul(sx, -Math.sin(a)), [0, Math.cos(a), 0]);
      return V.frameAt(onShield(r * Math.cos(a), r * Math.sin(a), lift), rad, tan, mul(rad, -1));
    }), null, r * Math.PI / m * 1.25, drop, 0, mat, onShield(0, 0, -0.3), alt);
  };
  const shieldOf = (rows, field, { bare = false, studs = 0 } = {}) => {
    shieldBody(rows, field, bare);
    if (studs) for (let k = 0; k < studs; k++) { const a = k * 2 * Math.PI / studs, r = rows[3][1] * 0.82; box(onShield(r * Math.cos(a), r * Math.sin(a), 0.55), [0.18, 0.18, 0.16], 'steeldk', sx, [0, 1, 0], sz); }
  };

  // ---------- swords, in the Stonewall Blade's grip ----------
  const { at, up, edge, flat } = T;
  // bright on both faces, and a little broader than Brevon's: seen edge-on a dark half made them needles
  const bladeOf = st => V.blade({ at }, st, { mat: 'steel', dark: 'steel' });
  const pommel = (r = 0.5, mat = 'steeldk') => box(at(-2.05), [r, r * 0.85, r], mat, edge, up, flat);
  const guard = (w, mat = 'steeldk', t = 0.34) => box(at(1.4), [w, 0.22, t], mat, edge, up, flat);
  const quillons = (w, mat = 'steel') => { for (const s of [-1, 1]) box(at(1.4, s * w), [0.36, 0.36, 0.36], mat, edge, up, flat); };
  const sword = {
    // an arming sword, a ring of steel round the hilt
    a: () => {
      T.grip(); pommel(0.5); guard(2.0); quillons(2.1);
      tube([at(1.3, 0.2, 0.0), at(0.4, 1.7, 0.0), at(-0.9, 1.9, 0.0), at(-1.7, 0.9, 0.0)], [0.18, 0.18, 0.18, 0.18], 'steel', 4);
      bladeOf([[1.6, -0.9, 0.9], [6.0, -0.82, 0.82], [10.8, -0.66, 0.66], [13.8, -0.03, 0.03]]);
    },
    // a broad short blade with a disc pommel
    b: () => {
      T.grip(); pommel(0.65, 'steel'); guard(1.7, 'steeldk', 0.3);
      limb(at(-2.2), at(-1.8), [[0, 0.8], [1, 0.8]], 'steeldk', 8, { capA: 'steel', capB: 'steel' });
      bladeOf([[1.6, -1.6, 1.6], [4.6, -1.7, 1.7], [8.4, -1.3, 1.3], [11.6, -0.04, 0.04]]);
      tube([at(2.0, 0, 0.22), at(9.6, 0, 0.22)], [0.12, 0.12], 'steeldk', 4);
    },
    // a falchion, a rosette of petals on the hilt
    c: () => {
      T.grip(); pommel(0.45); guard(1.3, 'steeldk', 0.42);
      box(at(1.6, 0, 0.75), [0.2, 0.2, 0.55], 'steeldk', edge, up, flat);
      V.rosette(at(-2.0, 0, 0.1), mul(flat, 1), 0.7);
      bladeOf([[1.6, -0.62, 0.8], [4.6, -0.66, 1.05], [7.8, -0.72, 1.6], [10.2, -0.7, 2.1], [11.4, -0.82, 1.4], [12.4, -0.95, -0.7]]);
    },
  };

  // ---------- two-handers: held upright before him, the right hand low and the left over the guard ----------
  // The game puts the main hand under the guard and the off hand 3.84 units below it (OffHandOffset), so the model is
  // measured from the off hand and its grip frame is the main hand's, 3.84 up.
  const TWO = V.POSES.two, lower = V.gripOf(TWO.L), upper = V.gripOf(TWO.R);
  const two = V.held(lower, norm(sub(upper, lower)), [-1, -0.25, 0.35]);
  const twoGrip = { ...two.grip, at: two.at(3.84) };
  const hilt = (wrap = 'leatherdk', pom = 0.6, pomMat = 'steeldk') => {
    limb(two.at(-2.0), two.at(5.1), [[0, 0.36], [1, 0.36]], wrap, 8, { capA: 'steeldk' });
    limb(two.at(-3.0), two.at(-1.9), [[0, pom * 0.5], [0.45, pom], [1, pom * 0.7]], pomMat, 8, { capA: pomMat });
  };
  const crossbar = (w, mat = 'steeldk', y = 5.5, r = 0.32) => limb(two.at(y, -w), two.at(y, w), [[0, r * 0.8], [0.5, r], [1, r * 0.8]], mat, 8, { capA: mat, capB: mat });
  const longBlade = (st, o) => V.blade(two, st, o);
  const STRAIGHT = [[5.7, -0.85, 0.85], [8.4, -0.85, 0.85], [9.2, -1.15, 1.15], [17, -1.1, 1.1], [23, -0.8, 0.8], [26, -0.04, 0.04]];
  const greatswords = {
    // plain, a long cross and lugs below it
    a: () => {
      hilt('leatherdk', 0.7); crossbar(2.6);
      for (const s of [-1, 1]) two.head([[s * 0.3, 7.1], [s * 1.7, 7.4], [s * 1.8, 8.5], [s * 0.3, 8.3]], 'steeldk');
      longBlade(STRAIGHT);
      tube([two.at(9.4, 0, 0.2), two.at(20, 0, 0.2)], [0.13, 0.13], 'steeldk', 4);
    },
    // a ring either side of the blade's root
    b: () => {
      hilt('red', 0.55, 'steel'); crossbar(2.3, 'steel');
      for (const s of [-1, 1]) tube([two.at(5.6, s * 0.5), two.at(6.7, s * 2.0), two.at(8.3, s * 1.9), two.at(8.9, s * 0.55)], [0.2, 0.2, 0.2, 0.2], 'steel', 4);
      longBlade(STRAIGHT);
    },
    // a broad cross and a pommel that is a rosette
    c: () => {
      hilt('leather', 0.6, 'steeldk'); crossbar(2.9, 'steel', 5.5, 0.38);
      V.rosette(two.at(-3.0, 0, 0), mul(two.along, -1), 0.8);
      two.head([[-0.6, 5.8], [-2.4, 6.4], [-2.8, 7.2], [-0.6, 7.0]], 'steeldk'); two.head([[0.6, 5.8], [2.4, 6.4], [2.8, 7.2], [0.6, 7.0]], 'steeldk');
      longBlade([[5.7, -0.9, 0.9], [9.0, -0.9, 0.9], [10.0, -1.25, 1.25], [18, -1.2, 1.2], [23.5, -0.85, 0.85], [26.2, -0.04, 0.04]]);
    },
  };
  const roseSwords = {
    // a guard of petals, the grip wrapped in crimson
    a: () => {
      hilt('red', 0.62, 'steel'); crossbar(2.4, 'steel');
      for (const s of [-1, 1]) two.head([[s * 0.5, 5.3], [s * 1.9, 4.9], [s * 3.0, 5.5], [s * 2.1, 6.5], [s * 0.5, 6.0]], 'steel', 'red');
      longBlade(STRAIGHT);
      tube([two.at(9.4, 0, 0.2), two.at(21, 0, 0.2)], [0.13, 0.13], 'steeldk', 4);
    },
    // down-curved quillons, balls at their ends
    b: () => {
      hilt('leatherdk', 0.6, 'steel'); crossbar(2.5, 'steel');
      for (const s of [-1, 1]) { tube([two.at(5.5, s * 2.5), two.at(4.7, s * 3.0)], [0.3, 0.26], 'steel', 5); box(two.at(4.5, s * 3.1), [0.4, 0.4, 0.4], 'red', two.edge, two.along, two.flat); }
      longBlade([[5.7, -0.85, 0.85], [8.4, -0.85, 0.85], [9.2, -1.2, 1.2], [18, -1.15, 1.15], [23.5, -0.8, 0.8], [26.4, -0.04, 0.04]]);
    },
    // a cross of three petals each side
    c: () => {
      hilt('leatherdk', 0.65, 'steel'); crossbar(1.9, 'steel');
      for (const s of [-1, 1]) for (const [a, b, r] of [[1.5, 2.6, 0.9], [0.4, 1.6, 0.7]])
        two.head([[s * a, 5.4], [s * b, 5.9 + r * 0.4], [s * (b + 0.5), 6.7 + r * 0.5], [s * a, 6.3]], 'steel', 'red');
      V.rosette(two.at(-3.0, 0, 0), mul(two.along, -1), 0.8, 'red');
      longBlade(STRAIGHT);
    },
  };

  // ---------- the burgonet: a skull, a peak, cheek plates, a tail of petals and a comb of them ----------
  const burgonet = ({ mat = 'steel', alt = 'steeldk', rim = 'red', comb = 7, big = 1.1, combMat = mat, cheeks = true, crest = null } = {}) => {
    standIn();
    loft([[0.4, 2.55], [1.1, 2.72], [2.2, 2.62], [3.1, 2.15], [3.65, 1.3], [3.9, 0.5]].map(([y, r]) => ring(HY + y, r, r * 1.02)), mat, { capB: mat });
    loft([ring(HY + 0.4, 2.76, 2.8), ring(HY + 0.78, 2.8, 2.84)], rim);
    plate([[-2.4, 0], [2.4, 0], [1.9, 1.5], [0, 2.2], [-1.9, 1.5]], (u, v, t) => [u, HY + 0.95 + v * 0.12 + t, 2.1 + v], 0.12, mat, rim);
    if (cheeks) for (const s of [-1, 1]) plate([[2.1, 0.8], [0.1, 0.8], [-0.1, -1.4], [0.9, -2.1], [1.9, -1.0]], (z, y, t) => [s * 2.52 + t, HY + y, z], 0.14, mat, alt);
    V.hem(HY + 0.1, 2.78, 2.78, 2.3, { n: 10, mat, alt, lean: 0.28, a0: 120, a1: 240, inside: [0, HY - 1, 0] });
    const n = comb === 0 ? 0 : Math.min(comb, [9, 6, 4][LV]);
    for (let k = 0; k < n; k++) {
      // petals lapped along the crown from brow to nape, each leaning back like a roof tile and rolled a little to either side
      const th = (-60 + 120 * k / Math.max(1, n - 1)) * Math.PI / 180, c = Math.cos(th), sn = Math.sin(th), r = 2.78, lean = -0.4;
      const base = [0, HY + 0.8 + r * c, r * sn], R = [0, c, sn], Tn = [0, -sn, c];
      const out0 = add(mul(R, Math.cos(lean)), mul(Tn, Math.sin(lean))), width = add(mul(R, -Math.sin(lean)), mul(Tn, Math.cos(lean)));
      const ph = (k % 2 ? 1 : -1) * 0.2, out = add(mul(out0, Math.cos(ph)), [Math.sin(ph), 0, 0]), nrm = add([Math.cos(ph), 0, 0], mul(out0, -Math.sin(ph)));
      const w = 0.95 * big, h = 1.55 * big;
      plate([[-w, 0], [w, 0], [w * 1.05, h * 0.45], [w * 0.55, h * 0.85], [0, h], [-w * 0.55, h * 0.85], [-w * 1.05, h * 0.45]],
        (u, v, t) => add(base, add(mul(width, u), add(mul(out, v), mul(nrm, t)))), 0.09, k % 2 ? combMat : mat, k % 2 ? alt : rim);
    }
    if (crest) tube([[0, HY + 3.7, 1.2], [0, HY + 4.5, 0], [0, HY + 4.3, -1.8], [0, HY + 2.6, -3.0]], [0.3, 0.8, 0.7, 0.2], crest, 6, { capA: crest });
  };

  const KITS = {
    // ===================================================== Civic Militia: felt bonnet and rosette, slashed doublet, buckler
    militia: {
      SLOTS: {
        helm: {
          // a felt bonnet, the city's rosette on its side
          a: () => { standIn(); V.softCap({ mat: 'russet', band: 'leatherdk', swell: 1.05, cock: 0.5, high: 3.0, roll: true }); V.rosette(V.capSide(1.9), [1, 0.1, 0.25]); },
          // the company's colour on a cap over a linen coif
          b: () => { standIn(); V.coif('linen'); V.softCap({ mat: 'blue', band: 'navy', swell: 1.3, cock: -0.7, high: 3.4 }); V.rosette(V.capSide(1.6, -1), [-1, 0.1, 0.25]); },
          // a broad felt hat, the rosette on its band
          c: () => { V.felt({ coif: 'linen', shell: 'leatherdk', band: 'red', brim: 4.5 }); V.rosette([2.55, HY + 1.5, 0.9], [1, 0.2, 0.3], 0.85); },
        },
        torso: {
          a: () => { V.doublet(() => 'linen', { hemMat: 'blue', alt: 'linen', sash: 'blue', lace: true }); scabbard(); },
          b: () => { V.doublet((i, j) => j % 2 ? 'linen' : 'blue', { yoke: 'blue', hemMat: 'linen', alt: 'blue' }); scabbard(); },
          c: () => { V.doublet((i, j) => j < 6 ? 'blue' : 'linen', { hemMat: 'red', alt: 'linen', sash: 'red' }); scabbard(); },
        },
        arms: {
          a: J => V.puffSleeve(J, { a: 'blue', b: 'shirt' }),
          b: J => V.puffSleeve(J, { a: 'shirt', b: 'red', fore: 'linen', puff: 1.1 }),
          c: J => V.puffSleeve(J, { a: 'linen', b: 'blue', fore: 'leather', bracer: 'leather' }),
        },
        legs: {
          a: J => C.hose(J, { leg: 'blue', shin: 'linen', boot: true }),
          b: J => C.hose(J, { leg: 'linen', wraps: 'leather', knee: 'leather' }),
          c: J => C.hose(J, { leg: 'russet', boot: true, knee: 'red' }),
        },
        shield: {
          // plain iron with a tall boss
          a: () => { shieldOf(BUCK, () => 'steeldk', { bare: true }); boss(1.15, 1.5); },
          // painted in the company's colours
          b: () => { shieldOf(BUCK, (i, j) => j < 2 ? 'white' : 'blue'); boss(0.8, 0.9); },
          // rimmed in petals, a spike in the middle
          c: () => { shieldOf(BUCK, () => 'leather', { bare: true }); rimPetals(2.15, 0.9, 'steel', 'steeldk'); boss(0.85, 2.2, 'steel'); },
        },
        weapon: sword,
      },
      grip: S.grip,
    },

    // ===================================================== Ward Swordsmen: kettle hat, brigandine, rotella
    ward: {
      SLOTS: {
        helm: {
          a: () => V.kettle({ coif: 'mail', band: 'red', brim: 3.9, rivets: true }),
          b: () => V.kettle({ coif: 'linen', band: 'blue', brim: 4.3, petal: 'red' }),
          c: () => V.kettle({ coif: 'mail', shell: 'steeldk', band: 'white', brim: 3.6, nasal: true, cheeks: 'steeldk', ridge: true }),
        },
        torso: {
          a: () => { V.brigandine('blue'); scabbard(); },
          b: () => { V.brigandine('red', { stud: 'steel', hemMat: 'blue', alt: 'shirt' }); C.strap(-1, 'blue', 0.3); scabbard(); },
          c: () => {
            loft(CHEST.map(([y, x, z]) => ring(y, x + 0.1, z + 0.1)), 'steel', { capB: 'steel' });
            tube([[0, 14.8, 2.24], [0, 17.5, 2.5], [0, 19.5, 2.62], [0, 21.0, 2.3]], [0.17, 0.2, 0.2, 0.16], 'steeldk', 5);
            loft([[14.45, 2.95, 2.12], [12.9, 3.45, 2.55], [11.4, 3.78, 2.85]].map(([y, x, z]) => ring(y, x, z)), (i, j) => j % 2 ? 'shirt' : 'blue');
            V.hem(11.4, 3.8, 2.87, 1.7, { n: 14, mat: 'blue', alt: 'shirt', lean: 0.14 });
            belt(); scabbard();
          },
        },
        arms: {
          a: J => V.puffSleeve(J, { a: 'blue', b: 'shirt', bracer: 'steel' }),
          b: J => { V.puffSleeve(J, { a: 'shirt', b: 'blue', fore: 'mail', glove: true }); },
          c: J => V.puffSleeve(J, { a: 'red', b: 'shirt', bracer: 'steel', puff: 1.12 }),
        },
        legs: {
          a: J => C.hose(J, { leg: 'blue', boot: true }),
          b: J => W.legs.a(J),
          c: J => W.legs.b(J),
        },
        shield: {
          // a round shield with the company's arms
          a: () => { shieldOf(ROUND, () => 'blue'); rimPetals(3.5, 1.2, 'red', 'steel'); boss(1.0, 0.9); },
          // bare steel, engraved: rings and a petal rim
          b: () => { shieldOf(ROUND, (i, j) => i % 2 ? 'steel' : 'steeldk', { bare: true }); rimPetals(3.6, 1.3, 'steel', 'steeldk'); boss(1.15, 1.0); },
          c: () => { shieldOf(ROUND, (i, j) => j < 2 ? 'white' : 'blue', { studs: 8 }); boss(1.0, 0.8); },
        },
        weapon: sword,
      },
      grip: S.grip,
    },

    // ===================================================== Greatswords: a puffed beret, a coat of plates, big sleeves, the two-hander
    greatsword: {
      R: TWO.R, L: TWO.L,
      SLOTS: {
        helm: {
          a: () => { standIn(); V.softCap({ mat: 'blue', band: 'leatherdk', swell: 1.7, cock: 0.8, high: 3.2, roll: true }); V.rosette(V.capSide(1.6), [1, 0.1, 0.3], 1.45); },
          b: () => { standIn(); V.softCap({ mat: 'red', band: 'white', swell: 1.55, cock: -0.9, high: 3.4 }); V.rosette(V.capSide(1.6, -1), [-1, 0.1, 0.3], 1.4, 'blue', 'bone'); },
          c: () => { standIn(); V.coif('mail'); V.softCap({ mat: 'navy', band: 'blue', swell: 1.6, cock: 0.6, high: 3.0, roll: true }); V.rosette(V.capSide(1.8), [1, 0.1, 0.3], 1.4); },
        },
        torso: {
          a: () => { V.brigandine('steeldk', { stud: 'steel', rows: [15.9, 17.5, 19.1, 20.5], low: 10.2, hemMat: 'steeldk', alt: 'steel' }); V.tabard('blue', { petal: 'blue', alt: 'red', low: 8.6 }); },
          b: () => { V.brigandine('red', { stud: 'steel', rows: [15.9, 17.5, 19.1, 20.5], low: 10.4, hemMat: 'red', alt: 'blue' }); C.strap(1, 'leather', 0.3); },
          c: () => { V.brigandine('leather', { stud: 'steel', rows: [16.3, 18.0, 19.7], low: 10.2, hemMat: 'white', alt: 'blue' }); V.tabard('white', { petal: 'white', alt: 'blue', edge: 'blue', low: 8.8 }); },
        },
        arms: {
          a: J => V.puffSleeve(J, { a: 'blue', b: 'shirt', puff: 1.22, bracer: 'steel', glove: true }),
          b: J => V.puffSleeve(J, { a: 'red', b: 'shirt', puff: 1.28, fore: 'mail', glove: true, band: 'blue' }),
          c: J => V.puffSleeve(J, { a: 'shirt', b: 'blue', puff: 1.3, bracer: 'leather', band: 'white', glove: true }),
        },
        legs: {
          a: J => W.legs.a(J),
          b: J => C.hose(J, { leg: 'red', shin: 'mail', boot: true, knee: 'steel' }),
          c: J => W.legs.b(J),
        },
        weapon: greatswords,
      },
      grip: twoGrip,
    },

    // ===================================================== Rose Blades: a burgonet with a comb of petals, half-plate, petal pauldrons
    roseblade: {
      R: TWO.R, L: TWO.L,
      SLOTS: {
        helm: {
          a: () => burgonet({ comb: 7, combMat: 'red' }),
          b: () => burgonet({ comb: 5, big: 1.25, combMat: 'blue', rim: 'blue' }),
          c: () => burgonet({ comb: 0, crest: 'red', cheeks: true, rim: 'red' }),
        },
        torso: {
          a: () => { V.halfPlate({ tassets: 2 }); V.tabard('blue', { petal: 'blue', alt: 'red', low: 8.8 }); },
          b: () => { V.halfPlate({ tassets: 3, rim: 'red' }); C.strap(-1, 'blue', 0.32); },
          c: () => { V.halfPlate({ tassets: 2, alt: 'steel' }); V.tabard('white', { petal: 'white', alt: 'red', edge: 'blue', low: 9.0 }); },
        },
        arms: {
          a: J => V.plateArm(J, { courses: 3 }),
          b: J => V.plateArm(J, { under: 'blue', courses: 4, big: 1.1, padAlt: 'steeldk', glove: 'leather' }),
          c: J => V.plateArm(J, { under: 'mail', courses: 3, padAlt: 'red' }),
        },
        legs: {
          a: J => V.plateLeg(J),
          b: J => V.plateLeg(J, { under: 'blue', shoe: 'leather' }),
          c: J => V.plateLeg(J, { rim: 'steel', fan: false }),
        },
        weapon: roseSwords,
      },
      grip: twoGrip,
    },
  };

  const kit = KITS[name];
  return { lib, head: HY, R: kit.R ?? S.R, L: kit.L ?? S.L, ...kit };
}

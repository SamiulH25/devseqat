// Vespra's riders (docs/pre-demo/TROOP_DESIGN.md), the men without their horses: the Hobilars (`hobilar`: open kettle hat,
// guild jack, spear) and the Ward Lancers (`lancer`: sallet, half-plate with petal pauldrons, heater shield, lance). The
// horse is the game's own in the company's cloth. The lance's banner is the company's (Puppet3D.Kits.cs): the pennons built
// here are only for the Blockbench preview. Called with a kit's name by preview_vespra.js and export_vespra_kits.js;
// returns its three of every part. Shared pieces come from gen_vespra_base.js.
async (repo, sink, shared, name) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  const lib = shared ?? load('bb_brevon_lib.js')(sink);
  const B = await load('gen_vespra_base.js')(repo, sink, lib);
  const { S, C, T, tools: V, HY, CHEST } = B;
  const { into, add, sub, mul, dot, cross, norm, mix, face, loft, ring, arc, limb, tube, box, plate, cloth } = lib;
  const { standIn, belt, scabbard, onShield, shieldBody, sx, sz } = T;
  const W = S.SLOTS;

  // ---------- the pose: the lance upright in the right hand, the shield on the left arm ----------
  const R = { ...S.R, shoulder: [-3.8, 21.3, 0], elbow: [-5.8, 17.2, -0.3], wrist: [-6.3, 15.7, 2.5] };
  const L = { ...S.L, shoulder: [3.8, 21.3, 0], elbow: [5.4, 17.2, 0.2], wrist: [4.1, 16.3, 3.3] };
  const hand = V.gripOf(R);
  const up = norm([-0.10, 1, 0.05]);
  const fly = norm(sub([-1, 0, 0.12], mul(up, dot([-1, 0, 0.12], up))));
  const onLance = s => add(hand, mul(up, s));
  const lanceGrip = { at: hand, x: mul(fly, -1), y: up, z: cross(fly, up), lift: 0.48 }; // the game holds a lance 0.48 m up from its butt

  /// The lance: banded shafts, a hand guard in petals if he has one, a plain steel head.
  const lance = ({ one = 'wood', two = 'wood', vamp = null, tip = 'steel', trim = 'steeldk', pennon = 'red' } = {}) => {
    limb(onLance(-11.5), onLance(1.4), [[0, 0.30], [0.55, 0.48], [1, 0.42]], one, 8, { capA: trim });
    limb(onLance(-12.1), onLance(-11.2), [[0, 0.2], [0.5, 0.5], [1, 0.34]], trim, 8, { capA: trim });
    limb(onLance(-1.0), onLance(1.0), [[0, 0.56], [1, 0.56]], 'leatherdk');
    if (vamp) {
      limb(onLance(1.2), onLance(3.9), [[0, 1.75], [0.12, 1.62], [0.55, 0.95], [1, 0.48]], vamp, 10, { capA: trim });
      if (LV() < 2) V.petals(V.circle(onLance(1.25), up, 1.76, 8), up, 0.8, 1.1, 0.3, 'red', onLance(2.5), vamp);
    }
    for (let s = vamp ? 3.9 : 1.2, i = 0; s < 31; s += 3.9, i++) limb(onLance(s), onLance(Math.min(31, s + 3.9)), [[0, 0.43 - i * 0.024], [1, 0.43 - (i + 1) * 0.024]], i % 2 ? two : one, 8);
    limb(onLance(30.6), onLance(31.6), [[0, 0.5], [1, 0.42]], trim, 8);
    limb(onLance(31.5), onLance(36.0), [[0, 0.28], [0.25, 0.85], [0.6, 0.55], [1, 0.03]], tip, 4);
    if (sink) return;
    // a small forked pennon, standing in for the company's banner
    const front = cross(fly, up);
    const at = (u, v) => add(onLance(v), add(mul(fly, u + 0.35), mul(front, Math.sin(u * 0.75) * 0.4 * Math.min(1, u / 4))));
    cloth([[at(0, 29.0), at(3, 28.7), at(6, 28.3)], [at(0, 26.8), at(3, 27.0), at(5.2, 27.3)]], pennon, [0, 0, 1], 0.12);
  };
  const LV = () => sink?.level ?? 0;

  // ---------- a rider's shield: rows of [height, half width] from the point up ----------
  const HEATER = [[-6.4, 0.25], [-4.7, 1.9], [-2.2, 3.25], [0.8, 3.75], [3.9, 3.75]];
  const KITE = [[-9.0, 0.2], [-6.2, 1.4], [-2.8, 2.7], [0.8, 3.45], [3.4, 3.4], [4.9, 2.5], [5.6, 1.1]];
  const ARCH = [[-5.8, 0.3], [-4.0, 2.4], [-1.4, 3.6], [2.0, 3.7], [4.0, 3.0], [5.2, 1.2]];
  const shieldShape = (rows, field, { stud = null, petals = null } = {}) => () => {
    shieldBody(rows, field, false);
    if (stud) for (const v of [rows[rows.length - 1][0] - 0.9, rows[1][0] + 0.6]) box(onShield(0, v, 0.75), [0.4, 0.4, 0.18], stud, sx, [0, 1, 0], sz);
    if (petals) {
      // a row of petals across the top edge
      const top = rows[rows.length - 1], n = V.few(6);
      V.petals(Array.from({ length: n }, (_, k) => { const u = (-1 + (k + 0.5) * 2 / n) * (top[1] - 0.3); return V.frameAt(onShield(u, top[0] - 0.2, 0.66), [0, 0, 1], [1, 0, 0], [0, -1, 0]); }), null, top[1] / n * 1.1, 1.3, 0, petals, onShield(0, 0, -0.3), 'steel');
    }
  };

  // ---------- the sallet: a skull, a long tail, a raised visor ----------
  const sallet = ({ mat = 'steel', alt = 'steeldk', rim = 'red', visor = true, bevor = false, coif = null, tailPetal = null } = {}) => {
    standIn();
    if (coif) V.coif(coif);
    loft([[0.2, 2.5], [1.2, 2.78], [2.5, 2.62], [3.4, 2.0], [3.9, 0.8]].map(([y, r]) => ring(HY + y, r, r * 1.04, 12, 0, -0.15)), mat, { capB: mat });
    loft([ring(HY + 0.2, 2.64, 2.72), ring(HY + 0.62, 2.82, 2.9)], rim);
    plate([[-1.0, 0.9], [-2.8, 0.8], [-5.0, -1.5], [-3.2, -1.0], [-1.0, -0.8]], (z, y, t) => [t, HY + y, z], 1.25, mat, alt);
    if (visor) {
      loft([arc(HY + 1.5, 3.05, -64, 64, 8), arc(HY + 2.8, 2.7, -64, 64, 8)], mat, { closed: false });
      loft([arc(HY + 1.45, 3.1, -64, 64, 8), arc(HY + 1.75, 3.08, -64, 64, 8)], rim, { closed: false });
      for (const s of [-1, 1]) box([s * 2.7, HY + 1.5, 1.3], [0.3, 0.4, 0.4], alt);
    }
    if (bevor) {
      loft([arc(HY - 2.7, 2.78, -88, 88, 8), arc(HY - 1.55, 2.64, -88, 88, 8)], mat, { closed: false });
      loft([arc(HY - 1.6, 2.72, -88, 88, 8), arc(HY - 1.38, 2.7, -88, 88, 8)], rim, { closed: false });
    }
    if (tailPetal) V.hem(HY + 0.15, 2.8, 2.8, 2.0, { n: 10, mat: tailPetal, alt: mat, lean: 0.25, a0: 130, a1: 230, inside: [0, HY - 1, 0] });
  };

  // ---------- a hobilar's spear: shorter than a lance, a leaf head and a rag in the guild's colour ----------
  const spearHand = V.gripOf(V.armTo(S.R, [-6.6, 16.2, 3.4], [-1, -1, 0.2]));
  const spear = V.held(spearHand, norm([-0.1, 1, 0.12]), [-1, -0.1, 0.1]);
  const point = (v, len, w, mat = 'steel') => {
    limb(spear.at(v - 1.2), spear.at(v + 0.4), [[0, 0.56], [1, 0.44]], 'steeldk', 8);
    spear.head([[-0.42, v], [-w, v + len * 0.38], [0, v + len], [w, v + len * 0.38], [0.42, v]], mat);
    spear.line([[0, v], [0, v + len * 0.85]], 0.14, 'steeldk', 0.26);
  };
  const rag = (v, mat, n = 2) => {
    limb(spear.at(v - 0.35), spear.at(v + 0.35), [[0, 0.6], [1, 0.6]], 'leather', 8);
    for (let k = 0; k < n; k++) cloth([[spear.at(v, 0.4 + k * 0.1), spear.at(v - 1.4 - k * 0.6, 1.6 + k * 0.6)], [spear.at(v - 0.5, 0.4 + k * 0.1), spear.at(v - 2.2 - k * 0.6, 1.4 + k * 0.5)]], mat, spear.flat, 0.12);
  };
  const spears = {
    a: () => { spear.haft(-10, 18.2, { r: 0.36 }); point(18.2, 5.6, 1.15); rag(16.4, 'red'); },
    b: () => { spear.haft(-10, 18.0, { r: 0.36, wrap: 'leather' }); point(18.0, 6.4, 0.9); rag(16.2, 'blue', 3); },
    c: () => {
      spear.haft(-10, 18.2, { r: 0.38 }); point(18.2, 5.0, 1.0);
      spear.head([[0.35, 17.4], [2.0, 18.0], [2.6, 16.4], [2.3, 15.0], [1.7, 16.4], [0.35, 16.0]], 'steeldk');
      rag(14.6, 'white');
    },
  };

  const KITS = {
    // ===================================================== Hobilars: an open kettle hat, a guild jack, a spear
    hobilar: {
      R: V.armTo(S.R, [-6.6, 16.2, 3.4], [-1, -1, 0.2]), L: { ...S.L, wrist: [2.8, 16.2, 3.8], elbow: [5.4, 17.2, 0.4] },
      SLOTS: {
        helm: {
          a: () => V.kettle({ coif: 'mail', band: 'red', brim: 3.9 }),
          b: () => V.kettle({ coif: 'linen', band: 'blue', brim: 4.2, rivets: true }),
          c: () => V.kettle({ coif: 'navy', shell: 'steeldk', band: 'white', brim: 3.7, nasal: true, petal: 'red' }),
        },
        torso: {
          a: () => V.jack('blue', 'navy', { hem: 'white', straps: true }),
          b: () => V.jack('navy', 'blue', { hem: null, hemMat: 'navy', alt: 'red', tabard: 'blue' }),
          c: () => V.jack('linen', 'russet', { hem: 'blue', hemMat: 'blue', alt: 'linen' }),
        },
        arms: {
          a: J => C.sleeve(J, { a: 'blue', b: 'navy', bracer: 'leather', glove: false }),
          b: J => V.puffSleeve(J, { a: 'blue', b: 'shirt', fore: 'linen' }),
          c: J => C.sleeve(J, { a: 'linen', b: 'russet', patch: 'blue', glove: false }),
        },
        legs: {
          a: J => C.hose(J, { leg: 'navy', boot: true }),
          b: J => C.hose(J, { leg: 'linen', boot: true, knee: 'leather' }),
          c: J => C.hose(J, { leg: 'blue', shin: 'russet', boot: true }),
        },
        weapon: spears,
      },
      grip: spear.grip,
    },

    // ===================================================== Ward Lancers: a sallet, half-plate with petal pauldrons, a heater, a lance
    lancer: {
      R, L,
      SLOTS: {
        helm: {
          a: () => sallet({ visor: true }),
          b: () => sallet({ visor: true, bevor: true, rim: 'blue', alt: 'steel' }),
          c: () => sallet({ visor: false, coif: 'mail', tailPetal: 'red' }),
        },
        torso: {
          a: () => { V.halfPlate({ tassets: 2 }); V.tabard('blue', { petal: 'blue', alt: 'red', low: 9.0 }); },
          b: () => { V.halfPlate({ tassets: 2, rim: 'blue' }); V.tabard('white', { petal: 'white', alt: 'blue', edge: 'blue', low: 9.2 }); },
          c: () => { V.halfPlate({ tassets: 3 }); C.strap(1, 'red', 0.3); },
        },
        arms: {
          a: J => V.plateArm(J, { courses: 3, glove: 'leather' }),
          b: J => V.plateArm(J, { under: 'blue', courses: 3, padAlt: 'red', glove: 'leather' }),
          c: J => V.plateArm(J, { under: 'mail', courses: 4, big: 1.08, glove: 'leather' }),
        },
        legs: {
          a: J => V.plateLeg(J, { shoe: 'leather' }),
          b: J => V.plateLeg(J, { shoe: 'leather', under: 'blue' }),
          c: J => V.plateLeg(J, { shoe: 'leather', fan: false, rim: 'steel' }),
        },
        shield: {
          a: shieldShape(HEATER, () => 'blue', { stud: 'steel', petals: 'red' }),
          b: shieldShape(KITE, (i, j) => j < 2 ? 'white' : 'blue', { stud: 'steel' }),
          c: shieldShape(ARCH, i => i === 2 ? 'white' : 'blue', { stud: 'steel', petals: 'red' }),
        },
        lance: {
          a: () => lance({ one: 'blue', two: 'white', vamp: 'steel' }),
          b: () => lance({ one: 'white', two: 'blue', vamp: 'steel' }),
          c: () => lance({ one: 'wood', two: 'blue', vamp: 'steeldk', pennon: 'blue' }),
        },
      },
      grip: lanceGrip,
    },
  };

  const kit = KITS[name];
  return { lib, head: HY, ...kit };
}

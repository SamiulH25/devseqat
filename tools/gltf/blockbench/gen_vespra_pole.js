// Vespra's polearms and bows (docs/pre-demo/TROOP_DESIGN.md): the Guild Billmen (`billman`), Guild Partisans (`partisan`),
// Commons Bowmen (`bowman`) and Longbowmen (`longbow`). Brimmed kettle hats, guild-coloured gambesons and mail, the bill and
// the tasselled partisan; the bowmen carry a bundle of stakes on the back. Called with a kit's name by preview_vespra.js and
// export_vespra_kits.js; returns its three of every part. Shared pieces come from gen_vespra_base.js.
async (repo, sink, shared, name) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  const lib = shared ?? load('bb_brevon_lib.js')(sink);
  const B = await load('gen_vespra_base.js')(repo, sink, lib);
  const { S, C, T, tools: V, HY, CHEST } = B;
  const { into, add, sub, mul, norm, mix, face, loft, ring, arc, limb, tube, box, plate, cloth } = lib;
  const { standIn, belt, scabbard } = T;
  const W = S.SLOTS;

  // ---------- what the poleaxe men and the archers wear ----------
  /// Mail to the knee under whatever is worn over it.
  const mailCoat = ({ hemMat = 'blue', alt = 'red', sash = null, over = null } = {}) => {
    loft(CHEST.map(([y, x, z]) => ring(y, x, z)), 'mail', { capB: 'mail' });
    loft([[14.4, 2.85, 2.0], [11.4, 3.55, 2.6], [8.9, 3.95, 2.95]].map(([y, x, z]) => ring(y, x, z)), 'mail');
    V.hem(8.9, 3.97, 2.97, 1.4, { n: 14, mat: hemMat, alt, lean: 0.14 });
    if (over) V.tabard(over, { petal: over, alt, low: 9.6 });
    if (sash) C.strap(1, sash, 0.2);
    belt();
  };
  /// A bundle of sharpened stakes slung on his back.
  const stakes = (n = 6, mat = 'wood', tie = 'leatherdk') => {
    const was = into('belt');
    for (let k = 0; k < n; k++) {
      const x = (k - (n - 1) / 2) * 0.62, z = -3.25 - (k % 2) * 0.55;
      limb([x, 8.5, z], [x * 0.8, 28.0, z - 0.5], [[0, 0.02], [0.05, 0.3], [0.94, 0.3], [1, 0.14]], mat, 5, { capB: mat });
    }
    for (const y of [11.5, 20.0]) box([0, y, -3.45], [2.0, 0.28, 1.0], tie);
    tube([[-2.6, 21.8, 0.3], [-1.9, 21.0, -3.0]], [0.18, 0.18], tie, 4);
    tube([[2.6, 14.0, 0.5], [1.9, 14.4, -3.0]], [0.18, 0.18], tie, 4);
    into(was);
  };
  /// A quiver on his hip, arrows fletched in white.
  const quiver = (mat = 'leather') => {
    const was = into('belt');
    limb([3.4, 7.6, -1.8], [3.0, 16.6, -2.6], [[0, 0.8], [0.5, 0.95], [1, 0.9]], mat, 8, { capA: mat });
    limb([3.0, 16.4, -2.6], [3.0, 16.9, -2.6], [[0, 1.0], [1, 1.0]], 'leatherdk', 8);
    for (const [x, z] of [[2.5, -2.7], [3.1, -2.2], [3.5, -2.9]]) {
      tube([[x, 16.8, z], [x * 0.98, 19.4, z - 0.1]], [0.12, 0.12], 'wood', 4);
      box([x, 19.4, z - 0.1], [0.1, 0.5, 0.4], 'white');
    }
    into(was);
  };

  // ---------- polearms: held upright in both hands ----------
  const P = V.POSES.pole, grip = V.gripOf(P.R);
  const pole = V.held(grip, norm([0.1, 1, 0.1]), [-1, 0, 0.1]);
  const shaft = (r = 0.4) => pole.haft(-11, 25, { r, grips: [-1.1, 4.8] });
  const socket = (v = 24, r = 0.55) => limb(pole.at(v), pole.at(v + 2.4), [[0, r], [1, r * 0.8]], 'steeldk', 8, { capA: 'steeldk' });
  const langets = (v = 24) => { for (const s of [-1, 1]) pole.head([[s * 0.5, v - 6], [s * 0.5, v + 0.4], [s * 0.7, v + 0.4], [s * 0.7, v - 6]], 'steeldk'); };
  const spike = (v0, v1, mat = 'steel', r = 0.32) => limb(pole.at(v0), pole.at(v1), [[0, r], [1, 0.03]], mat, 5);
  const bills = {
    // a billhook: a hooked blade, a spike on top and a spur behind
    a: () => {
      shaft(); socket(); langets();
      pole.head([[0.4, 25.2], [2.0, 25.8], [3.0, 27.4], [3.0, 29.6], [2.2, 31.4], [0.9, 32.2], [0.2, 31.4], [1.0, 30.2], [1.6, 28.6], [1.4, 27.2], [0.4, 26.8]]);
      pole.head([[-0.3, 27.0], [-1.8, 27.7], [-0.3, 28.7]]);
      spike(26.0, 35.2);
    },
    // a forest bill: a long curved blade and a long spike
    b: () => {
      shaft(); socket(); langets();
      pole.head([[0.4, 25.0], [1.4, 25.6], [2.8, 27.2], [3.6, 29.4], [3.4, 31.6], [2.4, 33.2], [1.4, 32.6], [1.0, 31.0], [0.8, 28.8], [0.4, 27.0]]);
      spike(26.0, 37.0, 'steel', 0.3);
      limb(pole.at(24.0), pole.at(25.2), [[0, 0.7], [1, 0.7]], 'red', 8);
    },
    // a broad blade, a hook behind, a crimson tassel
    c: () => {
      shaft(0.42); socket(24, 0.6); langets();
      pole.head([[0.4, 25.2], [2.6, 26.0], [3.2, 28.4], [2.0, 30.6], [0.2, 31.8], [0.6, 29.4], [0.4, 27.0]]);
      pole.head([[-0.3, 27.4], [-2.0, 28.2], [-2.8, 29.6], [-2.0, 29.0], [-1.2, 28.8], [-0.3, 29.0]]);
      spike(26.5, 35.0);
      V.tassel(pole.at(23.0, 0.6), 'red', 3.2, 0.7);
    },
  };
  const partisans = {
    // a broad blade with ears, a tassel under it
    a: () => {
      shaft(); socket();
      pole.head([[-0.5, 25.4], [-1.6, 27.2], [-1.2, 29.6], [0, 32.6], [1.2, 29.6], [1.6, 27.2], [0.5, 25.4]]);
      for (const s of [-1, 1]) pole.head([[s * 0.4, 24.8], [s * 2.2, 25.6], [s * 2.6, 27.4], [s * 1.6, 26.6], [s * 0.4, 26.0]]);
      V.tassel(pole.at(23.4, 0.7), 'red', 3.6, 0.8); V.tassel(pole.at(23.4, -0.7), 'blue', 3.0, 0.7);
    },
    // a long narrow blade with crescent wings
    b: () => {
      shaft(0.38); socket();
      pole.head([[-0.35, 25.4], [-0.9, 27.6], [-0.7, 30.6], [0, 34.0], [0.7, 30.6], [0.9, 27.6], [0.35, 25.4]]);
      for (const s of [-1, 1]) pole.head([[s * 0.3, 25.0], [s * 1.9, 24.6], [s * 3.0, 26.2], [s * 2.9, 28.2], [s * 2.0, 26.8], [s * 0.3, 26.2]]);
      V.tassel(pole.at(23.4, 0.7), 'red', 3.8, 0.85);
    },
    // a spetum: a blade between two short ones
    c: () => {
      shaft(0.4); socket(24, 0.6);
      pole.head([[-0.4, 25.4], [-1.1, 27.4], [-0.8, 30.2], [0, 33.2], [0.8, 30.2], [1.1, 27.4], [0.4, 25.4]]);
      for (const s of [-1, 1]) pole.head([[s * 0.4, 25.0], [s * 1.8, 25.6], [s * 2.4, 28.4], [s * 1.9, 30.0], [s * 1.2, 28.0], [s * 0.4, 27.2]]);
      limb(pole.at(22.6), pole.at(23.5), [[0, 0.64], [1, 0.64]], 'red', 8);
      V.tassel(pole.at(22.4, 0.7), 'red', 3.0, 0.7);
    },
  };

  // ---------- longbows, upright in the right hand ----------
  const BOW = { R: V.armTo(S.R, [-6.4, 17.0, 3.6], [-1, -1, 0.3]), L: S.L };
  const bow = V.held(V.gripOf(BOW.R), norm([-0.18, 1, 0.12]), [-1, 0.1, 0.45]);
  const stave = (half, r, { mat = 'wood', horn = 'bone', wrap = 'leather', back = 1 } = {}) => {
    for (const s of [-1, 1]) {
      const pts = [[0, 0.1], [0.25, 0], [0.55, -0.4], [0.8, -1.2], [0.93, -2.0], [1.0, -2.5]].map(([t, e]) => bow.at(s * t * half, e * back));
      tube(pts, [r * 1.5, r * 1.45, r * 1.3, r, r * 0.75, r * 0.3], mat, 6, { capB: mat });
      tube([pts[4], pts[5]], [r * 0.7, r * 0.25], horn, 6, { capB: horn });
    }
    if (!sink) tube([bow.at(-half, -2.55 * back), bow.at(half, -2.55 * back)], [0.12, 0.12], 'linen', 4); // the game draws its own string
    limb(bow.at(-1.4), bow.at(1.4), [[0, r * 1.7], [1, r * 1.7]], wrap, 8);
  };
  const longbows = {
    a: () => stave(14, 0.46),
    // horn nocks, a crimson cord wound above the grip
    b: () => { stave(14.3, 0.44, { wrap: 'leatherdk', horn: 'bone' }); limb(bow.at(1.5), bow.at(2.6), [[0, 0.8], [1, 0.8]], 'red', 8); },
    // bound in the guild's colour, steel-shod
    c: () => { stave(13.8, 0.5, { mat: 'wood', horn: 'steel', wrap: 'blue' }); for (const t of [3.5, -3.5]) limb(bow.at(t - 0.3), bow.at(t + 0.3), [[0, 0.78], [1, 0.78]], 'blue', 8); },
  };
  /// A sword on the hip, for when the arrows are gone: in his grip it is the weapon slot's, so the bow is here and the sword is only drawn.
  const hipSword = (mat = 'leatherdk') => scabbard();

  const KITS = {
    // ===================================================== Guild Billmen: brimmed kettle hat, a guild-coloured jack, a billhook
    billman: {
      R: P.R, L: P.L,
      SLOTS: {
        helm: {
          a: () => V.kettle({ coif: 'linen', band: 'blue', brim: 4.4 }),
          b: () => V.kettle({ coif: 'blue', shell: 'steeldk', band: 'red', brim: 4.6, rivets: true }),
          c: () => V.kettle({ coif: 'mail', band: 'white', brim: 4.2, petal: 'blue' }),
        },
        torso: {
          a: () => V.jack('blue', 'navy', { hem: 'white', straps: true }),
          b: () => V.jack('linen', 'linen', { hem: 'blue', tabard: 'blue', hemMat: 'blue', alt: 'linen' }),
          c: () => V.jack('navy', 'blue', { hem: null, hemMat: 'navy', alt: 'blue', straps: true }),
        },
        arms: {
          a: J => C.sleeve(J, { a: 'blue', b: 'navy', bracer: 'leather', glove: false }),
          b: J => V.puffSleeve(J, { a: 'blue', b: 'shirt', fore: 'linen' }),
          c: J => C.sleeve(J, { a: 'linen', b: 'linen', patch: 'blue', fore: 'leather', glove: false }),
        },
        legs: {
          a: J => C.hose(J, { leg: 'navy', boot: true }),
          b: J => C.hose(J, { leg: 'linen', wraps: 'leather' }),
          c: J => C.hose(J, { leg: 'blue', shin: 'russet', knee: 'leather', boot: true }),
        },
        weapon: bills,
      },
      grip: pole.grip,
    },

    // ===================================================== Guild Partisans: mail, a brimmed kettle hat with a red tassel, a partisan
    partisan: {
      R: P.R, L: P.L,
      SLOTS: {
        helm: {
          a: () => { V.kettle({ coif: 'mail', band: 'red', brim: 4.3 }); V.tassel([1.1, HY + 3.4, 0.4], 'red', 3.6, 0.8); },
          b: () => { V.kettle({ coif: 'mail', shell: 'steeldk', band: 'blue', brim: 4.0, ridge: true }); V.tassel([-1.2, HY + 3.3, 0.5], 'red', 3.4, 0.8); },
          c: () => { V.kettle({ coif: 'navy', band: 'white', brim: 4.5, petal: 'red', rivets: true }); V.tassel([1.0, HY + 3.4, 0.3], 'red', 3.8, 0.8); },
        },
        torso: {
          a: () => mailCoat({ sash: 'blue' }),
          b: () => mailCoat({ over: 'blue', hemMat: 'blue', alt: 'red' }),
          c: () => { mailCoat({ hemMat: 'red', alt: 'white' }); V.brigandine('red', { rows: [17.0, 18.6], low: 11.6, hemMat: 'red', alt: 'white' }); },
        },
        arms: {
          a: J => W.arms.a(J),
          b: J => V.puffSleeve(J, { a: 'blue', b: 'shirt', fore: 'mail', glove: true, band: 'red' }),
          c: J => V.puffSleeve(J, { a: 'red', b: 'shirt', bracer: 'steel' }),
        },
        legs: {
          a: J => W.legs.a(J),
          b: J => C.hose(J, { leg: 'blue', shin: 'mail', boot: true }),
          c: J => W.legs.b(J),
        },
        weapon: partisans,
      },
      grip: pole.grip,
    },

    // ===================================================== Commons Bowmen: a cap, a tunic, a longbow, stakes on the back
    bowman: {
      R: BOW.R, L: BOW.L,
      SLOTS: {
        helm: {
          a: () => { standIn(); V.softCap({ mat: 'russet', band: 'leatherdk', swell: 1.0, cock: 0.4, high: 3.0 }); },
          b: () => { standIn(); V.coif('linen'); V.softCap({ mat: 'blue', band: 'navy', swell: 1.08, cock: -0.4, high: 3.0 }); },
          c: () => { standIn(); V.softCap({ mat: 'leather', band: 'leatherdk', swell: 1.1, cock: 0.2, high: 3.4, roll: true }); },
        },
        torso: {
          a: () => { V.doublet(() => 'linen', { hemMat: 'linen', alt: 'russet', low: 10.4 }); stakes(6); },
          b: () => { V.doublet(() => 'russet', { yoke: 'linen', hemMat: 'russet', alt: 'linen', low: 10.4, sash: 'blue' }); stakes(5); },
          c: () => { V.doublet(() => 'blue', { hemMat: 'blue', alt: 'linen', low: 10.4 }); C.strap(-1, 'leather', 0.3); stakes(7); },
        },
        arms: {
          a: J => C.sleeve(J, { a: 'linen', b: 'linen', glove: false }),
          b: J => C.sleeve(J, { a: 'russet', b: 'russet', fore: 'linen', glove: false, roll: true }),
          c: J => C.sleeve(J, { a: 'blue', b: 'blue', bracer: 'leather', glove: false }),
        },
        legs: {
          a: J => C.hose(J, { leg: 'russet', boot: true }),
          b: J => C.hose(J, { leg: 'linen', wraps: 'leather' }),
          c: J => C.hose(J, { leg: 'leatherdk', shin: 'russet', knee: 'linen', boot: true }),
        },
        weapon: longbows,
      },
      grip: bow.grip,
    },

    // ===================================================== Longbowmen: a cap and rosette, a gambeson, a quiver and stakes
    longbow: {
      R: BOW.R, L: BOW.L,
      SLOTS: {
        helm: {
          a: () => { standIn(); V.softCap({ mat: 'blue', band: 'leatherdk', swell: 1.12, cock: 0.5, high: 3.1, roll: true }); V.rosette(V.capSide(1.7), [1, 0.1, 0.25]); },
          b: () => { standIn(); V.coif('mail'); V.softCap({ mat: 'navy', band: 'blue', swell: 1.1, cock: -0.5, high: 3.1 }); V.rosette(V.capSide(1.7, -1), [-1, 0.1, 0.25]); },
          c: () => { standIn(); V.softCap({ mat: 'red', band: 'white', swell: 1.15, cock: 0.3, high: 3.2 }); V.rosette(V.capSide(1.7), [1, 0.1, 0.25], 1.5, 'blue', 'bone'); },
        },
        torso: {
          a: () => { V.jack('blue', 'navy', { hem: null, hemMat: 'blue', alt: 'linen', straps: true }); stakes(6); quiver(); },
          b: () => { V.jack('linen', 'russet', { hem: null, hemMat: 'linen', alt: 'blue', tabard: 'blue' }); stakes(5); quiver('leatherdk'); },
          c: () => { V.jack('navy', 'blue', { hem: 'white', hemMat: 'navy', alt: 'red' }); C.strap(1, 'leather', 0.3); stakes(7); quiver(); },
        },
        arms: {
          a: J => C.sleeve(J, { a: 'blue', b: 'navy', bracer: 'leather', glove: false }),
          b: J => V.puffSleeve(J, { a: 'linen', b: 'blue', fore: 'linen', band: 'blue' }),
          c: J => C.sleeve(J, { a: 'navy', b: 'blue', fore: 'leather', glove: false, puff: 1.12 }),
        },
        legs: {
          a: J => C.hose(J, { leg: 'navy', boot: true }),
          b: J => C.hose(J, { leg: 'blue', wraps: 'linen' }),
          c: J => C.hose(J, { leg: 'russet', shin: 'leather', boot: true, knee: 'blue' }),
        },
        weapon: longbows,
      },
      grip: bow.grip,
    },
  };

  const kit = KITS[name];
  return { lib, head: HY, ...kit };
}

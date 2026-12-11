// Brevon's foot below and beside the Stonewall Blade (docs/pre-demo/TROOP_DESIGN.md): the Bellcall Levy, the Hedge and
// Bulwark Spearmen and the Shire Blade. Rank reads as cloth, then mail.
// Called with a kit's name by preview_brevon.js and export_brevon_kits.js; returns its three of every part.
async (repo, sink, shared, name) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  const lib = shared ?? load('bb_brevon_lib.js')(sink);
  const S = await load('gen_brevon_stonewall.js')(repo, sink, lib);
  const C = load('bb_brevon_cloth.js')(lib, S);
  const { add, sub, mul, cross, norm, loft, ring, limb, tube, box, plate, cloth, dye } = lib;
  const { bellHat, hood, smock, gambeson, sleeve, hose } = C;
  const { at: onBlade, grip: hilt, blade, up: bUp, edge, flat } = S.tools;
  const W = S.SLOTS, HY = S.head;

  // ---------- spears: held upright, s along the shaft from the hand, u across it ----------
  const hand = S.tools.hand;
  const up = norm([-0.07, 1, 0.14]);
  const across = norm(sub([1, 0, 0], mul(up, up[0])));
  const front = norm(cross(across, up));
  const at = (s, u = 0, t = 0) => add(hand, add(mul(up, s), add(mul(across, u), mul(front, t))));
  const spearGrip = { at: hand, x: cross(front, up), y: up, z: front, lift: 0 };
  const shaft = (r = 0.34, butt = 'steeldk') => {
    limb(at(-12.0), at(24.5), [[0, r], [1, r * 0.85]], 'wood', 6);
    limb(at(-12.9), at(-11.7), [[0, 0.14], [0.5, r + 0.1], [1, r + 0.04]], butt, 6, { capA: butt });
    limb(at(-1.1), at(1.1), [[0, r + 0.1], [1, r + 0.1]], 'leatherdk', 6);
  };
  /// A flat head from an outline of [across, along] points.
  const head = outline => plate(outline, (u, s, t) => at(s, u, t), 0.17, 'steel', 'steeldk');
  const socket = (r = 0.5) => limb(at(23.4), at(25.8), [[0, r], [1, r * 0.72]], 'steeldk', 8, { capA: 'steeldk' });
  const leaf = (w, tip = 31.2) => head([[-0.35, 25.4], [-w, 27.0], [-w * 0.75, 28.5], [0, tip], [w * 0.75, 28.5], [w, 27.0], [0.35, 25.4]]);
  /// Both lugs under a winged head.
  const wings = outline => { for (const s of [-1, 1]) head(outline.map(([u, v]) => [s * u, v])); };
  const tie = (s, mat, drop = 1.3) => cloth([[at(s, 0.35), at(s - 0.3, 3.0)], [at(s - drop, 0.35), at(s - drop - 0.7, 2.6)]], mat, front, 0.12);

  const plain = {
    a: () => { shaft(); socket(); leaf(0.95); },
    // a long thin point, a rag tied under it
    b: () => { shaft(0.32); socket(0.42); leaf(0.55, 31.8); limb(at(22.6), at(23.5), [[0, 0.55], [0.5, 0.68], [1, 0.52]], 'russet', 6); tie(23.2, 'linen', 1.0); },
    // a short broad blade nailed on
    c: () => {
      shaft(0.38, 'wood'); socket(0.55);
      head([[-0.4, 25.4], [-1.35, 26.4], [-1.1, 28.2], [0, 29.8], [1.1, 28.2], [1.35, 26.4], [0.4, 25.4]]);
      for (const s of [23.9, 24.9]) box(at(s, 0, 0.5), [0.18, 0.18, 0.18], 'steel');
    },
  };
  const winged = {
    a: () => { shaft(); socket(); leaf(0.95); wings([[0.3, 24.4], [2.1, 25.0], [2.35, 26.4], [1.5, 25.8], [0.3, 25.6]]); },
    // a boar spear with a crossbar
    b: () => {
      shaft(0.36); socket(); leaf(1.15, 30.6);
      limb(at(24.4, -2.3), at(24.4, 2.3), [[0, 0.3], [1, 0.3]], 'steeldk', 6, { capA: 'steel', capB: 'steel' });
      tie(23.6, 'blue');
    },
    // wings swept down into hooks
    c: () => { shaft(); socket(); leaf(0.8, 31.6); wings([[0.3, 25.6], [1.8, 25.5], [2.5, 22.9], [1.7, 24.3], [0.3, 24.4]]); tie(22.4, 'white'); },
  };
  const heavy = {
    a: () => {
      shaft(0.4); socket(0.6); leaf(1.25, 32.0);
      wings([[0.35, 24.2], [2.6, 25.0], [2.9, 27.0], [1.9, 26.0], [0.35, 25.6]]);
      tie(23.3, 'blue', 1.8); tie(21.4, 'white', 1.0);
    },
    // a bell for a collar under the blade
    b: () => {
      shaft(0.4); leaf(1.0, 31.8);
      limb(at(23.0), at(25.7), [[0, 1.45], [0.2, 1.05], [0.65, 0.8], [1, 0.4]], 'steel', 10, { capA: 'steeldk' });
      wings([[0.6, 25.1], [2.3, 25.5], [2.2, 26.6], [0.6, 25.9]]);
    },
    // a broad partizan with crescent wings
    c: () => {
      shaft(0.42); socket(0.65);
      head([[-0.5, 25.4], [-1.25, 27.2], [-0.8, 29.2], [0, 31.6], [0.8, 29.2], [1.25, 27.2], [0.5, 25.4]]);
      wings([[0.4, 24.3], [2.2, 24.7], [3.1, 26.2], [3.0, 28.0], [2.2, 26.4], [0.4, 25.5]]);
      limb(at(22.6), at(23.4), [[0, 0.62], [1, 0.62]], 'blue', 8);
    },
  };

  // ---------- falchions, in the Stonewall Blade's grip ----------
  const pommel = () => box(onBlade(-2.05), [0.45, 0.40, 0.45], 'steeldk', edge, bUp, flat);
  const falchions = {
    // a square-ended cleaver
    a: () => {
      hilt(); pommel();
      box(onBlade(1.42), [1.15, 0.22, 0.38], 'steeldk', edge, bUp, flat);
      blade([[1.6, -0.50, 0.60], [5.0, -0.55, 1.05], [9.6, -0.65, 1.75], [10.8, -0.45, 1.45]]);
    },
    // a long single edge with a nail guard
    b: () => {
      hilt(); pommel();
      box(onBlade(1.42), [1.5, 0.2, 0.34], 'wood', edge, bUp, flat);
      box(onBlade(1.6, 0, 0.75), [0.2, 0.2, 0.55], 'steeldk', edge, bUp, flat);
      blade([[1.6, -0.50, 0.55], [7.0, -0.55, 0.78], [10.6, -0.80, 1.05], [12.8, -0.90, -0.65]]);
    },
    // a bill-backed chopper
    c: () => {
      hilt(); pommel();
      box(onBlade(1.42), [1.3, 0.24, 0.42], 'steeldk', edge, bUp, flat);
      blade([[1.6, -0.50, 0.62], [5.8, -0.55, 0.95], [9.2, -0.70, 1.85], [11.4, -0.35, 0.85]]);
      limb(onBlade(8.6, -0.5), onBlade(10.4, -2.3), [[0, 0.45], [1, 0.06]], 'steel', 4);
    },
  };

  const shields = rim => Object.fromEntries(['a', 'b', 'c'].map(v => [v, () => dye({ steel: rim, steeldk: 'leatherdk' }, W.shield[v])]));
  const clothLegs = {
    a: J => hose(J, { boot: true }),
    b: J => hose(J, { leg: 'navy', wraps: 'leather' }),
    c: J => dye({ blue: 'linen', navy: 'russet' }, () => W.legs.c(J)),
  };

  // ---------- the levy's boards: round, bare planks, no company's arms on them ----------
  /// A round shield of rows of [height, half width], with a boss and one daub of paint.
  const board = (rows, field, daub) => () => {
    const { shieldBody, onShield, sx, sz } = S.tools;
    dye({ steel: 'leatherdk' }, () => shieldBody(rows, field, true)); // a rawhide rim
    daub(onShield);
    box(onShield(0, 0, 0.75), [0.75, 0.75, 0.28], 'steeldk', sx, [0, 1, 0], sz);
  };
  const ROUND = [[-4.4, 0.8], [-3.6, 2.8], [-1.9, 4.1], [0, 4.4], [1.9, 4.1], [3.6, 2.8], [4.4, 0.8]];
  const boards = {
    // a blue bar across
    a: board(ROUND, i => i === 2 || i === 3 ? 'blue' : 'wood', () => {}),
    // halved
    b: board(ROUND, (i, j) => j < 2 ? 'blue' : 'wood', () => {}),
    // plain planks, a white cross roughly painted
    c: board(ROUND, () => 'wood', on => {
      for (const [w, h] of [[0.5, 3.4], [3.4, 0.5]]) plate([[-w, h], [w, h], [w, -h], [-w, -h]], (u, v, t) => on(u, v, 0.62 + t), 0.07, 'white', 'linen');
    }),
  };

  const KITS = {
    levy: {
      SLOTS: {
        helm: { a: () => hood({ point: true }), b: () => hood({ tail: true, dags: true }), c: () => hood({ hat: true }) },
        torso: { a: () => smock({ patch: true }), b: () => smock({ vest: true }), c: () => smock({ sash: 'blue', bag: true }) },
        arms: {
          a: J => sleeve(J, { a: 'linen', b: 'linen', glove: false }),
          b: J => sleeve(J, { a: 'linen', b: 'linen', fore: 'skin', glove: false, roll: true }),
          c: J => sleeve(J, { a: 'blue', b: 'blue', bracer: 'russet', glove: false }),
        },
        legs: { a: J => hose(J), b: J => hose(J, { wraps: 'linen' }), c: J => hose(J, { leg: 'leatherdk', shin: 'russet', knee: 'linen', boot: true }) },
        shield: boards,
        weapon: plain,
      },
      grip: spearGrip,
    },
    hedge: {
      SLOTS: {
        helm: {
          a: () => bellHat({ coif: 'navy' }),
          b: () => bellHat({ coif: 'linen', brim: 3.65, rivets: true }),
          c: () => bellHat({ coif: 'blue', shell: 'leather', band: 'steel', under: 'leatherdk', cheeks: 'leather' }),
        },
        torso: {
          a: () => gambeson(),
          b: () => gambeson({ a: 'linen', b: 'linen', hem: 'blue', tabard: 'blue' }),
          c: () => gambeson({ a: 'white', b: 'linen', hem: 'blue', straps: true }),
        },
        arms: {
          a: J => sleeve(J, { bracer: 'leather' }),
          b: J => sleeve(J, { a: 'linen', b: 'linen', patch: 'blue' }),
          c: J => sleeve(J, { a: 'blue', b: 'white', fore: 'leather', puff: 1.18 }),
        },
        legs: clothLegs,
        shield: shields('wood'),
        weapon: winged,
      },
      grip: spearGrip,
    },
    shire: {
      SLOTS: {
        helm: {
          a: () => bellHat({ coif: 'navy', nasal: true }),
          b: () => bellHat({ coif: 'leather', brim: 3.3, band: 'white' }),
          c: () => bellHat({ coif: 'linen', brim: 2.7, band: 'navy', cheeks: 'steeldk', rivets: true }),
        },
        torso: {
          a: () => gambeson({ a: 'blue', b: 'blue', straps: true, sword: true }),
          b: () => gambeson({ a: 'navy', b: 'blue', hem: null, tabard: 'white', sword: true }),
          c: () => gambeson({ a: 'linen', b: 'russet', hem: 'blue', tabard: 'blue', sword: true }),
        },
        arms: {
          a: J => sleeve(J, { a: 'blue', b: 'blue', bracer: 'leather', puff: 1.12 }),
          b: J => sleeve(J, { a: 'navy', b: 'blue', fore: 'leather' }),
          c: J => sleeve(J, { a: 'linen', b: 'russet', bracer: 'leather', patch: 'leather' }),
        },
        legs: {
          a: J => hose(J, { leg: 'navy', boot: true }),
          b: J => hose(J, { leg: 'russet', wraps: 'leather', knee: 'leather' }),
          c: J => W.legs.a(J),
        },
        shield: shields('leather'),
        weapon: falchions,
      },
      grip: S.grip,
    },
    // the Stonewall Blade's mail with the colours turned about, taller crests and the heavy spears
    bulwark: {
      SLOTS: {
        helm: {
          a: () => { W.helm.a(); tube([[0, HY + 4.2, 0], [0, HY + 5.8, -0.3], [0, HY + 5.9, -1.8], [0, HY + 4.4, -3.0]], [0.4, 0.75, 0.55, 0.1], 'white', 6, { capA: 'white' }); },
          b: () => {
            W.helm.b();
            for (const s of [-1, 1]) plate([[2.1, 0.8], [0.1, 0.8], [-0.1, -1.4], [0.9, -2.1], [1.9, -1.0]], (z, y, t) => [s * 2.55 + t, HY + y, z], 0.14, 'steel', 'steeldk');
          },
          c: () => { W.helm.c(); plate([[1.9, 3.2], [1.1, 4.7], [-0.9, 5.2], [-2.6, 4.2], [-2.7, 2.7], [-1.2, 3.4]], (z, y, t) => [t, HY + y, z], 0.3, 'blue', 'white'); },
        },
        torso: Object.fromEntries(['a', 'b', 'c'].map(v => [v, () => dye({ blue: 'white', white: 'blue' }, W.torso[v])])),
        arms: {
          a: J => { W.arms.a(J); lib.into('uarm'); limb(J.shoulder, J.elbow, [[0.12, 1.50], [0.34, 1.46]], 'white'); },
          b: J => dye({ blue: 'white' }, () => W.arms.b(J)),
          c: J => dye({ blue: 'white' }, () => W.arms.c(J)),
        },
        legs: { a: W.legs.a, b: W.legs.b, c: J => dye({ blue: 'white' }, () => W.legs.c(J)) },
        shield: W.shield,
        weapon: heavy,
      },
      grip: spearGrip,
    },
  };

  return { lib, head: HY, R: S.R, L: S.L, ...KITS[name] };
}

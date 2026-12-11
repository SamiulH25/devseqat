// The Marchers, Brevon's watch-fire folk on the eastern border (docs/pre-demo/TROOP_DESIGN.md): Beacon Watch on foot,
// then Ember Scout and Wildfire Outrider, light riders with javelins. Soot-blackened bell caps, long russet cloaks with
// one blue stripe, leather and padding; a horn or a lantern at the belt. `red` is their ember orange (MeshKit3D.AccentOf).
// Called with a kit's name by preview_brevon.js and export_brevon_kits.js; returns its three of every part.
async (repo, sink, shared, name) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  const lib = shared ?? load('bb_brevon_lib.js')(sink);
  const S = await load('gen_brevon_stonewall.js')(repo, sink, lib);
  const O = await load('gen_brevon_oriflamme.js')(repo, sink, lib);
  const C = load('bb_brevon_cloth.js')(lib, S);
  const { into, add, sub, mul, cross, norm, loft, ring, limb, tube, box, plate, cloth, dye } = lib;
  const { bellHat, hood, strap, smock, gambeson, sleeve, hose } = C;
  const { at: onBlade, grip: hilt, up: bUp, edge, flat, belt, shieldBody, onShield, sx, sz, hand, CHEST } = S.tools;
  const HY = S.head;

  // ================= heads =================
  /// The blackened bell cap over a russet coif: a smaller brim than the army's, nothing on it that shines.
  const cap = (o = {}) => bellHat({ coif: 'russet', shell: 'soot', band: 'leatherdk', under: 'black', brim: 2.75, ...o });
  /// The hood up, russet.
  const cowl = o => dye({ blue: 'russet', navy: 'leatherdk', linen: 'soot', russet: 'leather' }, () => hood(o));
  /// Three tongues of flame along the crown.
  const flames = (k = 1) => plate([[1.7, 3.0], [1.2, 3.4 + 1.6 * k], [0.3, 3.7], [-0.6, 3.7 + 2.2 * k], [-1.4, 3.8], [-2.8, 3.3 + 1.7 * k], [-2.3, 2.6], [-0.2, 3.2]],
    (z, y, t) => [t, HY + y, z], 0.22, 'red', 'reddk');

  // ================= cloaks and what hangs at the belt =================
  /// The long cloak down his back with its one blue stripe. `stripe`: a column from his right, or 'hem' for a band.
  const cloak = ({ low = 7.4, stripe = 1, ragged = false } = {}) => {
    const rows = [[22.1, 2.4, -1.9], [20.8, 4.1, -2.7], [18.0, 3.9, -2.9], [14.8, 3.9, -2.95], [11.0, 4.4, -3.55], [low + 1.5, 4.7, -3.9], [low, 4.85, -4.05]];
    const cols = [-1, -0.55, -0.2, 0.2, 0.55, 1];
    cloth(rows.map(([y, w, z], i) => cols.map((u, j) => [u * w, y + (ragged && i === rows.length - 1 && j % 2 ? 1.0 : 0), z + u * u * 1.0])),
      (i, j) => (stripe === 'hem' ? i === rows.length - 2 : j === stripe) ? 'blue' : 'russet', [0, 0, -1], 0.14, 'leatherdk');
    box([1.9, 20.5, 2.75], [0.4, 0.4, 0.25], 'steel');
  };
  const horn = () => {
    const was = into('belt');
    tube([[3.1, 13.9, 1.7], [3.9, 12.5, 1.6], [4.1, 11.2, 0.7], [3.8, 10.9, -0.6]], [0.8, 0.62, 0.4, 0.14], 'linen', 6, { capA: 'black' });
    tube([[3.15, 13.75, 1.7], [3.4, 13.3, 1.66]], [0.9, 0.84], 'leatherdk', 6);
    box([3.1, 14.4, 1.7], [0.2, 0.6, 0.2], 'leatherdk');
    into(was);
  };
  const lantern = () => {
    const was = into('belt');
    const c = [3.75, 11.9, 1.0];
    box(c, [0.66, 0.72, 0.66], 'red');
    for (const y of [-0.85, 0.85]) box(add(c, [0, y, 0]), [0.82, 0.2, 0.82], 'soot');
    for (const x of [-0.68, 0.68]) for (const z of [-0.68, 0.68]) box(add(c, [x, 0, z]), [0.13, 0.8, 0.13], 'soot');
    box(add(c, [0, 1.3, 0]), [0.4, 0.28, 0.4], 'soot');
    box(add(c, [-0.3, 2.0, 0]), [0.16, 0.7, 0.16], 'leatherdk');
    into(was);
  };

  // ================= coats =================
  /// A mail shirt to the thigh, a leather jerkin over it if asked.
  const mailShirt = ({ jerkin = false, sash = false } = {}) => {
    loft(CHEST.map(([y, x, z]) => ring(y, x, z)), 'mail', { capB: 'mail' });
    loft([[14.4, 2.9, 2.05], [12.2, 3.45, 2.5], [9.8, 3.75, 2.75]].map(([y, x, z]) => ring(y, x, z)), 'mail');
    loft([ring(10.1, 3.79, 2.79), ring(9.65, 3.84, 2.84)], 'leather');
    if (jerkin) loft(CHEST.slice(0, 5).map(([y, x, z]) => ring(y, x + 0.13, z + 0.13)), (i, j) => j === 11 ? 'leatherdk' : 'leather');
    if (sash) strap(1, 'russet', 0.3);
    belt();
  };

  // ================= javelins: held upright, s along the shaft from the hand =================
  const up = norm([-0.07, 1, 0.14]);
  const across = norm(sub([1, 0, 0], mul(up, up[0])));
  const front = norm(cross(across, up));
  const at = (s, u = 0, t = 0) => add(hand, add(mul(up, s), add(mul(across, u), mul(front, t))));
  const throwGrip = { at: hand, x: cross(front, up), y: up, z: front, lift: 0 };
  const shaft = () => {
    limb(at(-8.0), at(13.0), [[0, 0.2], [0.5, 0.3], [1, 0.22]], 'wood', 6, { capA: 'wood' });
    limb(at(-1.1), at(1.1), [[0, 0.38], [1, 0.38]], 'leatherdk', 6);
  };
  const point = outline => plate(outline, (u, s, t) => at(s, u, t), 0.14, 'steel', 'steeldk');
  const rag = (s, mat, drop = 1.2) => cloth([[at(s, 0.25), at(s - 0.3, 2.4)], [at(s - drop, 0.25), at(s - drop - 0.6, 2.1)]], mat, front, 0.1);
  const socket = () => limb(at(12.4), at(14.0), [[0, 0.42], [1, 0.28]], 'steeldk', 6, { capA: 'steeldk' });
  const javelins = {
    a: () => { shaft(); socket(); point([[-0.22, 13.8], [-0.75, 15.0], [0, 17.8], [0.75, 15.0], [0.22, 13.8]]); rag(12.2, 'russet'); },
    // a long barbed head
    b: () => { shaft(); socket(); point([[-0.18, 13.8], [-0.18, 16.2], [-0.95, 15.4], [0, 18.6], [0.95, 15.4], [0.18, 16.2], [0.18, 13.8]]); },
    // flights at the tail, a blue rag at the neck
    c: () => {
      shaft(); socket(); point([[-0.22, 13.8], [-0.55, 15.4], [0, 18.0], [0.55, 15.4], [0.22, 13.8]]); rag(12.0, 'blue', 0.9);
      for (const s of [-1, 1]) point([[s * 0.2, -7.6], [s * 1.0, -8.4], [s * 0.9, -6.2], [s * 0.2, -5.4]]);
    },
  };
  /// The same with a pitch-soaked wrap, burning colour under the head.
  const fired = Object.fromEntries(['a', 'b', 'c'].map(v => [v, () => {
    javelins[v]();
    limb(at(10.4), at(12.4), [[0, 0.4], [0.4, 0.68], [1, 0.44]], 'red', 6);
    limb(at(11.2), at(11.6), [[0, 0.74], [1, 0.74]], 'soot', 6);
  }]));

  // ================= axes, in the Stonewall Blade's grip =================
  const haft = () => { limb(onBlade(-2.4), onBlade(9.4), [[0, 0.4], [0.1, 0.32], [1, 0.36]], 'wood', 6, { capA: 'wood', capB: 'wood' }); hilt(); };
  const bit = outline => plate(outline, (e, s, t) => onBlade(s, e, t), 0.19, 'steel', 'steeldk');
  const axes = {
    // bearded
    a: () => { haft(); bit([[-0.5, 6.9], [0.6, 7.0], [1.6, 6.5], [2.4, 4.8], [3.0, 7.0], [2.7, 9.4], [1.2, 8.9], [-0.5, 8.9]]); },
    // broad, a spike behind
    b: () => { haft(); bit([[-0.4, 7.0], [1.0, 6.9], [2.6, 5.6], [3.3, 7.8], [2.6, 10.1], [1.0, 8.9], [-0.4, 8.8]]); bit([[-0.4, 7.4], [-2.2, 8.0], [-0.4, 8.5]]); },
    // a wood hatchet, bound with a rag
    c: () => {
      haft(); bit([[-1.2, 7.0], [1.0, 7.1], [2.5, 6.6], [2.7, 9.0], [1.0, 8.6], [-1.2, 8.7]]);
      limb(onBlade(5.8), onBlade(6.8), [[0, 0.5], [1, 0.5]], 'russet', 6);
    },
  };

  // ================= round shields, painted their own way =================
  const ROUND = [[-4.4, 0.8], [-3.6, 2.8], [-1.9, 4.1], [0, 4.4], [1.9, 4.1], [3.6, 2.8], [4.4, 0.8]];
  const board = (field, daub = false, k = 1) => () => {
    dye({ steel: 'leatherdk' }, () => shieldBody(ROUND.map(([v, w]) => [v * k, w * k]), field, true));
    if (daub) plate([[-1.7, -2.0], [-2.2, 0.4], [-1.0, -0.3], [-0.4, 2.7], [0.5, 0.4], [1.7, 1.7], [1.8, -1.0], [0.4, -2.3]],
      (u, v, t) => onShield(u * k, v * k, 0.64 + t), 0.07, 'red', 'reddk');
    box(onShield(0, -0.7 * k, 0.75), [0.6, 0.6, 0.28], 'steeldk', sx, [0, 1, 0], sz);
  };

  const spurred = legs => J => { legs(J); dye({ gold: 'steel', golddk: 'steeldk' }, () => O.tools.spur(J)); };

  const KITS = {
    beacon: {
      SLOTS: {
        helm: { a: () => cap(), b: () => cowl({ point: true }), c: () => cowl({ hat: true }) },
        torso: {
          a: () => { gambeson({ a: 'leather', b: 'leatherdk', hem: 'linen' }); cloak({ low: 8.6 }); horn(); },
          b: () => { gambeson({ a: 'linen', b: 'russet', hem: 'leather', straps: true }); cloak({ low: 8.2, stripe: 'hem' }); lantern(); },
          c: () => { smock({ vest: true }); cloak({ low: 9.0, stripe: 3, ragged: true }); horn(); },
        },
        arms: {
          a: J => sleeve(J, { a: 'linen', b: 'russet', glove: false }),
          b: J => sleeve(J, { a: 'leather', b: 'leatherdk', fore: 'linen', glove: false }),
          c: J => sleeve(J, { a: 'russet', b: 'russet', bracer: 'leather', glove: false }),
        },
        legs: {
          a: J => hose(J, { wraps: 'leather' }),
          b: J => hose(J, { leg: 'leatherdk', boot: true }),
          c: J => hose(J, { leg: 'linen', shin: 'russet', knee: 'leather', boot: true }),
        },
        shield: { a: board(i => i === 2 || i === 3 ? 'russet' : 'wood'), b: board((i, j) => j === 1 ? 'blue' : 'leather'), c: board(() => 'wood', true) },
        weapon: axes,
      },
      grip: S.grip,
    },
    ember: {
      SLOTS: {
        helm: {
          a: () => cap({ tuft: 'red' }),
          b: () => cap({ coif: 'leather', cheeks: 'leatherdk', brim: 3.0, band: 'russet' }),
          c: () => cap({ nasal: true, band: 'blue', brim: 2.6 }),
        },
        torso: {
          a: () => { gambeson({ a: 'leather', b: 'leatherdk', hem: 'linen', straps: true }); cloak(); horn(); },
          b: () => { gambeson({ a: 'linen', b: 'russet', hem: 'leather' }); cloak({ stripe: 3, ragged: true }); lantern(); },
          c: () => { gambeson({ a: 'russet', b: 'leatherdk', hem: 'linen', straps: true }); cloak({ stripe: 'hem' }); horn(); },
        },
        arms: {
          a: J => sleeve(J, { a: 'leather', b: 'leatherdk', bracer: 'leather' }),
          b: J => sleeve(J, { a: 'linen', b: 'russet', bracer: 'leather' }),
          c: J => sleeve(J, { a: 'russet', b: 'leatherdk', patch: 'blue' }),
        },
        legs: {
          a: J => hose(J, { leg: 'leatherdk', boot: true }),
          b: J => hose(J, { leg: 'russet', knee: 'leather', boot: true }),
          c: J => hose(J, { leg: 'linen', shin: 'russet', wraps: 'leather', boot: true }),
        },
        weapon: javelins,
      },
      grip: throwGrip,
    },
    wildfire: {
      SLOTS: {
        helm: {
          a: () => { cap({ coif: 'mail', cheeks: 'soot', brim: 3.0, knob: false }); flames(); },
          b: () => { cap({ nasal: true, rivets: true, brim: 3.2, knob: false }); flames(0.65); },
          c: () => {
            cap({ coif: 'mail', cheeks: 'soot', slits: true, band: 'blue', brim: 3.1, knob: false });
            for (const s of [-1, 1]) tube([[s * 1.6, HY + 3.0, 0], [s * 2.3, HY + 4.6, -0.5], [s * 2.2, HY + 5.4, -2.0], [s * 1.8, HY + 5.0, -3.4]], [0.35, 0.6, 0.45, 0.06], 'red', 6);
          },
        },
        torso: {
          a: () => { mailShirt({ jerkin: true }); cloak({ low: 6.8 }); horn(); },
          b: () => { mailShirt({ sash: true }); cloak({ low: 6.8, stripe: 3 }); lantern(); },
          c: () => { gambeson({ a: 'leather', b: 'soot', hem: 'red', straps: true }); cloak({ low: 6.6, stripe: 'hem', ragged: true }); lantern(); },
        },
        arms: {
          a: J => sleeve(J, { a: 'mail', b: 'mail', bracer: 'leather' }),
          b: J => sleeve(J, { a: 'leather', b: 'leatherdk', bracer: 'soot', puff: 1.12 }),
          c: J => sleeve(J, { a: 'mail', b: 'mail', fore: 'leather', patch: 'russet' }),
        },
        legs: {
          a: spurred(J => hose(J, { leg: 'leatherdk', knee: 'soot', boot: true })),
          b: spurred(J => hose(J, { leg: 'mail', shin: 'leather', boot: true })),
          c: spurred(J => hose(J, { leg: 'russet', knee: 'steeldk', boot: true })),
        },
        shield: {
          a: board(() => 'soot', true, 0.85),
          b: board((i, j) => j === 1 ? 'blue' : 'soot', false, 0.85),
          c: board(i => i === 2 || i === 3 ? 'russet' : 'soot', true, 0.85),
        },
        weapon: fired,
      },
      grip: throwGrip,
    },
  };

  return { lib, head: HY, R: S.R, L: S.L, ...KITS[name] };
}

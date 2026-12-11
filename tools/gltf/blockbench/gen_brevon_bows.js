// Brevon's crossbowmen (docs/pre-demo/TROOP_DESIGN.md): the Belfry Crossbow in cloth and the Rampart Arbalest in mail,
// both under extra-wide brims, with a big shield laid like blue roof slates.
// Called with a kit's name by preview_brevon.js and export_brevon_kits.js; returns its three of every part.
async (repo, sink, shared, name) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  const lib = shared ?? load('bb_brevon_lib.js')(sink);
  const S = await load('gen_brevon_stonewall.js')(repo, sink, lib);
  const C = load('bb_brevon_cloth.js')(lib, S);
  const { into, add, sub, mul, cross, norm, loft, ring, arc, limb, tube, box, plate, dye } = lib;
  const { bellHat, gambeson, sleeve, hose } = C;
  const { onShield, shieldBody, sx, sz } = S.tools;
  const W = S.SLOTS, HY = S.head;

  // ---------- helms: the widest brims in the army ----------
  /// A steel chin guard under the brim.
  const bevor = (mat = 'steel') => {
    loft([arc(HY - 2.6, 2.75, -85, 85, 8), arc(HY - 1.55, 2.62, -85, 85, 8)], mat, { closed: false });
    loft([arc(HY - 1.6, 2.70, -85, 85, 8), arc(HY - 1.38, 2.68, -85, 85, 8)], 'steeldk', { closed: false });
  };

  // ---------- what hangs from the belt ----------
  /// A case of bolts on the left hip and the spanning hook in front.
  const bolts = (mat = 'leather', flight = 'white') => {
    const was = into('belt');
    box([3.55, 11.9, -0.7], [0.75, 2.1, 1.15], mat);
    box([3.58, 13.7, -0.7], [0.84, 0.35, 1.24], 'leatherdk');
    for (const [x, z] of [[3.3, -1.3], [3.85, -0.75], [3.4, -0.15]]) {
      tube([[x, 13.8, z], [x + 0.15, 15.5, z]], [0.16, 0.16], 'wood', 4);
      box([x + 0.16, 15.7, z], [0.1, 0.55, 0.42], flight);
    }
    tube([[-0.9, 14.1, 2.5], [-0.9, 12.7, 2.75], [-0.9, 12.3, 2.5], [-0.9, 12.7, 2.35]], [0.2, 0.2, 0.2, 0.14], 'steeldk', 5);
    into(was);
  };

  // ---------- the slate shield ----------
  const TILES = {
    square: (w, h) => [[-w, h], [w, h], [w, -h], [-w, -h]],
    round: (w, h) => [[-w, h], [w, h], [w, -h * 0.2], [w * 0.55, -h * 0.85], [0, -h], [-w * 0.55, -h * 0.85], [-w, -h * 0.2]],
    point: (w, h) => [[-w, h], [w, h], [w, -h * 0.15], [0, -h], [-w, -h * 0.15]],
  };
  /// A tall shield tiled in courses, each lapping over the one under it. It keeps its slates: no arms are painted on.
  const pavise = (rows, shape, rim, crest) => {
    const level = lib.sink?.level ?? 0;
    shieldBody(rows, i => i % 2 ? 'navy' : 'blue', true);
    if (level < 2) {
      const courses = level ? 3 : 6, across = level ? 2 : 4, low = rows[0][0] + 0.9, high = rows[rows.length - 1][0] - 1.0;
      const h = (high - low) / courses / 2, w = 8.2 / across / 2;
      for (let r = 0; r < courses; r++)
        for (let c = 0; c < across + r % 2; c++) {
          const u = -4.1 + w + c * w * 2 - (r % 2) * w, v = low + h + r * h * 2;
          const outline = TILES[shape](w * 0.95, h * 1.2).map(([a, b]) => [Math.max(-4.1, Math.min(4.1, u + a)), v + b]);
          plate(outline, (a, b, t) => onShield(a, b, 0.58 + r * 0.035 + t), 0.07, (r * 5 + c * 3) % 4 === 0 ? 'navy' : 'blue', 'white');
        }
    }
    crest();
  };
  const ridge = (v, w) => box(onShield(0, v, 0.55), [w, 0.34, 0.4], 'white', sx, [0, 1, 0], sz);
  const pavises = {
    // flat-headed, square slates
    a: () => pavise([[-9.2, 4.4], [-6.0, 4.5], [0, 4.5], [4.0, 4.5], [7.2, 4.5]], 'square', 'steel', () => ridge(7.0, 4.7)),
    // rounded slates under an arched head
    b: () => pavise([[-9.2, 4.3], [-6.0, 4.5], [0, 4.5], [4.6, 4.35], [6.6, 3.3], [7.8, 1.2]], 'round', 'steel', () => ridge(-9.0, 4.5)),
    // pointed slates under a gable
    c: () => pavise([[-9.2, 4.4], [-5.0, 4.5], [0, 4.5], [4.8, 4.5], [8.6, 0.4]], 'point', 'steel', () => {
      for (const s of [-1, 1]) tube([onShield(s * 4.8, 4.8, 0.5), onShield(0, 9.0, 0.5)], [0.4, 0.4], 'white', 5);
      box(onShield(0, 9.5, 0.3), [0.4, 0.55, 0.4], 'steel', sx, [0, 1, 0], sz);
    }),
  };

  // ---------- crossbows: f along the stock, s across, t up ----------
  const hand = S.tools.hand;
  const fwd = norm([0.18, -0.12, 1]);
  const side = norm(cross([0, 1, 0], fwd));
  const top = norm(cross(fwd, side));
  const at = (f, s = 0, t = 0) => add(hand, add(mul(fwd, f), add(mul(side, s), mul(top, t))));
  const crossbowGrip = { at: hand, x: cross(top, fwd), y: fwd, z: top, lift: 0 };
  const stock = (mat, r) => {
    const cut = (f, w, lo, hi) => [at(f, -w, lo), at(f, w, lo), at(f, w, hi), at(f, -w, hi)];
    loft([cut(-3.4, r * 1.25, -1.3, 0.35), cut(-1.6, r * 0.8, -0.55, 0.35), cut(2.0, r, -0.45, 0.45), cut(9.6, r * 0.85, -0.35, 0.4)], mat, { capA: 'leatherdk', capB: mat });
    box(at(3.4, 0, 0.55), [r * 0.7, 0.2, 0.35], 'steeldk', side, top, fwd);
    tube([at(2.8, 0, -0.5), at(1.2, 0, -1.5), at(-0.6, 0, -1.2)], [0.2, 0.2, 0.16], 'steeldk', 5);
  };
  /// The bow itself, its tips swept back, and the string drawn to the nut.
  const prod = (span, mat, r) => {
    tube([at(7.2, -span, 0), at(8.5, -span * 0.6, 0), at(9.2, 0, 0), at(8.5, span * 0.6, 0), at(7.2, span, 0)], [r * 0.5, r * 0.8, r, r * 0.8, r * 0.5], mat, 6, { capA: mat, capB: mat });
    for (const s of [-1, 1]) tube([at(7.3, s * span, 0.15), at(3.5, 0, 0.55)], [0.12, 0.12], 'white', 4);
  };
  const stirrup = (w, mat) => tube([at(9.5, -w * 0.6), at(11.0, -w), at(11.9, 0), at(11.0, w), at(9.5, w * 0.6)], [0.24, 0.24, 0.24, 0.24, 0.24], mat, 5);
  const crossbows = {
    // plain stock, steel bow
    a: () => { stock('wood', 0.48); prod(5.0, 'steel', 0.42); stirrup(1.2, 'steeldk'); },
    // a wooden bow bound in white, a bell-mouthed stirrup
    b: () => {
      stock('leather', 0.46); prod(5.5, 'wood', 0.48); stirrup(1.7, 'steel');
      for (const s of [-2.6, 2.6]) box(at(8.7, s, 0), [0.35, 0.55, 0.55], 'white', side, top, fwd);
    },
    // the heavy one, wound with a crank
    c: () => {
      stock('wood', 0.6); prod(5.6, 'steeldk', 0.55); stirrup(1.4, 'steeldk');
      limb(at(-1.6, -1.35, 0.6), at(-1.6, 1.35, 0.6), [[0, 0.5], [1, 0.5]], 'steel', 8, { capA: 'steeldk', capB: 'steeldk' });
      for (const s of [-1, 1]) tube([at(-1.6, s * 1.4, 0.6), at(-1.6, s * 1.55, 2.1), at(-0.7, s * 1.75, 2.1)], [0.2, 0.2, 0.28], 'steeldk', 5);
      box(at(9.1, 0, 0), [0.8, 0.5, 0.5], 'steel', side, top, fwd);
    },
  };

  const KITS = {
    belfry: {
      SLOTS: {
        helm: {
          a: () => bellHat({ coif: 'navy', brim: 4.7, brimY: 0.7 }),
          b: () => bellHat({ coif: 'linen', brim: 4.4, brimY: 0.25, slits: true, band: 'white' }),
          c: () => bellHat({ coif: 'blue', brim: 4.6, brimY: 0.75, segments: 'blue', band: 'white' }),
        },
        torso: {
          a: () => { gambeson({ a: 'blue', b: 'navy', straps: true }); bolts(); },
          b: () => { gambeson({ a: 'linen', b: 'linen', hem: 'blue', tabard: 'blue' }); bolts('russet'); },
          c: () => { gambeson({ a: 'russet', b: 'leather', hem: 'blue' }); C.strap(1, 'blue', 0.2); bolts('leatherdk', 'blue'); },
        },
        arms: {
          a: J => sleeve(J, { bracer: 'leather' }),
          b: J => sleeve(J, { a: 'linen', b: 'linen', patch: 'blue', fore: 'blue' }),
          c: J => sleeve(J, { a: 'russet', b: 'leather', bracer: 'leatherdk', puff: 1.12 }),
        },
        legs: {
          a: J => hose(J, { leg: 'navy', boot: true }),
          b: J => hose(J, { leg: 'russet', wraps: 'linen' }),
          c: J => hose(J, { leg: 'blue', shin: 'russet', knee: 'leather', boot: true }),
        },
        shield: pavises,
        weapon: crossbows,
      },
    },
    rampart: {
      SLOTS: {
        helm: {
          a: () => { bellHat({ coif: 'mail', brim: 5.1, brimY: 0.7, rivets: true }); bevor(); },
          b: () => { bellHat({ coif: 'mail', brim: 4.8, brimY: 0.25, slits: true, rivets: true }); bevor('steeldk'); },
          c: () => bellHat({ coif: 'mail', brim: 5.0, brimY: 0.75, segments: 'steeldk', band: 'white', cheeks: 'steel' }),
        },
        torso: {
          a: () => { W.torso.c(); bolts(); },
          b: () => { dye({ white: 'navy' }, W.torso.a); bolts('leatherdk'); },
          c: () => { dye({ blue: 'navy', white: 'blue' }, W.torso.b); bolts('russet', 'blue'); },
        },
        arms: W.arms,
        legs: W.legs,
        shield: pavises,
        weapon: crossbows,
      },
    },
  };

  return { lib, head: HY, R: S.R, L: S.L, grip: crossbowGrip, ...KITS[name] };
}

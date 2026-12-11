// Brevon's riders (docs/pre-demo/TROOP_DESIGN.md), the men without their horses. Sergeants wear mail to the knees and
// open bell helms (Spur Rider, Ironspur Sergeant, Warspur Lancer); nobles polished plate with gold trim (Gilded Squire,
// Sunsteel Knight, under the Oriflamme Knight). Their pennants are the company's own banner (Puppet3D.Kits.cs): the ones
// built here are only for the Blockbench preview.
// Called with a kit's name by preview_brevon.js and export_brevon_kits.js; returns its three of every part.
async (repo, sink, shared, name) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  const lib = shared ?? load('bb_brevon_lib.js')(sink);
  const S = await load('gen_brevon_stonewall.js')(repo, sink, lib);
  const O = await load('gen_brevon_oriflamme.js')(repo, sink, lib);
  const C = load('bb_brevon_cloth.js')(lib, S);
  const { into, add, loft, ring, arc, limb, tube, box, plate, cloth, dye } = lib;
  const { bellHat, gambeson, sleeve, hose } = C;
  const { belt, scabbard, CHEST } = S.tools;
  const { gorget, fauld, slit, spur, onShield, shieldBody, sx, sz, onLance, flag, front, BREAST } = O.tools;
  const W = S.SLOTS, P = O.SLOTS, HY = S.head;

  /// The same piece with its gilding turned to steel.
  const ungilt = build => dye({ gold: 'steel', golddk: 'steeldk' }, build);
  const spurred = legs => J => { legs(J); ungilt(() => spur(J)); };

  // ================= sergeants =================
  /// Mail to the knees under whatever is worn over it.
  const hauberk = ({ over = null, band = null, halved = null, jerkin = false, breast = false, low = 7.6 } = {}) => {
    loft(CHEST.map(([y, x, z]) => ring(y, x, z)), 'mail', { capB: 'mail' });
    loft([[14.4, 2.85, 2.00], [11.4, 3.55, 2.60], [low, 3.95, 2.95]].map(([y, x, z]) => ring(y, x, z)), 'mail');
    loft([ring(low + 0.4, 3.97, 2.97), ring(low - 0.05, 4.02, 3.02)], 'leather');
    if (jerkin) loft(CHEST.slice(0, 5).map(([y, x, z]) => ring(y, x + 0.13, z + 0.13)), (i, j) => j === 11 ? 'leatherdk' : 'leather');
    if (over) for (const s of [1, -1]) {
      const rows = [[21.2, 2.2, 2.38], [19.1, 2.5, 2.66], [17.0, 2.2, 2.56], [14.6, 2.25, 2.52], [11.4, 2.55, 2.98], [low + 1.1, 2.75, 3.28], [low + 0.5, 2.8, 3.34]];
      cloth(rows.map(([y, w, z]) => [-1, -0.5, 0, 0.5, 1].map(u => [u * w, y, s * (z - u * u * 0.45)])),
        (i, j) => i === 5 ? 'white' : band && i === 1 ? band : halved && (j < 2) === (s > 0) ? halved : over, [0, 0, s], 0.1, 'navy');
    }
    if (breast) {
      loft(BREAST.slice(1).map(([y, x, z]) => ring(y, x + 0.14, z + 0.14)), 'steel', { capB: 'steel' });
      for (const [y, y1, x, z] of [[16.0, 14.9, 3.0, 2.3], [15.0, 13.9, 3.12, 2.42]]) loft([ring(y, x, z), ring(y1, x + 0.22, z + 0.18)], 'steel');
      for (const s of [-1, 1]) box([s * 1.7, 20.6, 2.55], [0.25, 0.25, 0.2], 'steeldk');
    }
    belt();
    scabbard();
  };

  /// The sergeant's lance: a painted shaft, a plain head, and a hand guard if he has earned one.
  const lance = ({ one = 'wood', two = 'wood', vamp = null, tip = 'steel', trim = 'steeldk' } = {}) => {
    limb(onLance(-11.5), onLance(1.4), [[0, 0.30], [0.55, 0.48], [1, 0.42]], one, 8, { capA: trim });
    limb(onLance(-12.1), onLance(-11.2), [[0, 0.2], [0.5, 0.5], [1, 0.34]], trim, 8, { capA: trim });
    limb(onLance(-1.0), onLance(1.0), [[0, 0.56], [1, 0.56]], 'leatherdk');
    if (vamp) limb(onLance(1.2), onLance(3.9), [[0, 1.75], [0.12, 1.62], [0.55, 0.95], [1, 0.48]], vamp, 10, { capA: trim });
    for (let s = vamp ? 3.9 : 1.2, i = 0; s < 31; s += 3.9, i++) limb(onLance(s), onLance(Math.min(31, s + 3.9)), [[0, 0.43 - i * 0.024], [1, 0.43 - (i + 1) * 0.024]], i % 2 ? two : one, 8);
    limb(onLance(30.6), onLance(31.6), [[0, 0.5], [1, 0.42]], trim, 8);
    limb(onLance(31.5), onLance(36.0), [[0, 0.28], [0.25, 0.85], [0.6, 0.55], [1, 0.03]], tip, 4);
    if (lib.sink) return;
    // a small forked pennant in blue and white, standing in for the company's
    for (const [v0, v1, mat] of [[27.0, 28.9, 'blue'], [28.9, 30.8, 'white']]) {
      const at = (u, v) => flag(u, v + (28.9 - v) * u * 0.055);
      cloth([[at(0, v0), at(3, v0), at(6, v0)], [at(0, v1), at(3, v1), at(6, v1)]], mat, front, 0.12);
    }
  };

  /// A rider's shield: rows of [height, half width] from the point up.
  const shieldShape = (rows, field, rim, stud) => () => {
    shieldBody(rows, field, rim);
    if (stud) for (const v of [rows[rows.length - 1][0] - 0.9, rows[1][0] + 0.6]) box(onShield(0, v, 0.75), [0.4, 0.4, 0.18], stud, sx, [0, 1, 0], sz);
  };
  const HEATER = [[-6.4, 0.25], [-4.7, 1.9], [-2.2, 3.25], [0.8, 3.75], [3.9, 3.75]];
  const KITE = [[-9.0, 0.2], [-6.2, 1.4], [-2.8, 2.7], [0.8, 3.45], [3.4, 3.4], [4.9, 2.5], [5.6, 1.1]];
  const ARCH = [[-5.8, 0.3], [-4.0, 2.4], [-1.4, 3.6], [2.0, 3.7], [4.0, 3.0], [5.2, 1.2]];
  const NOTCHED = [[-6.6, 0.25], [-4.6, 2.3], [-1.6, 3.6], [1.6, 3.1], [2.6, 3.8], [4.3, 3.9]];

  // ================= nobles =================
  /// A sun: a boss and its rays, laid on by to(u, v, t).
  const sun = (to, r, mat = 'gold', rays = 10) => {
    for (let k = 0; k < rays; k++) {
      const a = k * 2 * Math.PI / rays, w = Math.PI / rays * 0.75, long = k % 2 ? r : r * 1.35;
      plate([[Math.sin(a - w) * r * 0.5, Math.cos(a - w) * r * 0.5], [Math.sin(a) * long, Math.cos(a) * long], [Math.sin(a + w) * r * 0.5, Math.cos(a + w) * r * 0.5]], to, 0.1, mat);
    }
    plate(Array.from({ length: 8 }, (_, k) => [Math.sin(k * Math.PI / 4) * r * 0.55, Math.cos(k * Math.PI / 4) * r * 0.55]), (u, v, t) => to(u, v, t + 0.06), 0.16, mat, 'golddk');
  };
  /// A closed bell of plate: slit, breaths and a gilt band.
  const closedBell = (band = 'gold') => {
    loft([[-2.6, 3.0], [-1.9, 2.60], [-0.3, 2.55], [1.4, 2.50], [2.7, 2.00], [3.4, 0.95]].map(([y, r]) => ring(HY + y, r, r)), 'steel', { capB: 'steel' });
    loft([ring(HY - 2.65, 3.06, 3.06), ring(HY - 2.3, 2.84, 2.84)], band);
    loft([ring(HY + 0.75, 2.62, 2.62), ring(HY + 1.2, 2.60, 2.60)], band);
    slit(HY + 0.05, 2.63);
    for (const x of [-1.25, -0.7, 0.7, 1.25]) box([x, HY - 1.2, x * x > 1 ? 2.22 : 2.46], [0.11, 0.55, 0.18], 'black');
  };
  /// Bare polished plate, faulds to the thigh and a gilt belt.
  const cuirass = (courses = 3) => {
    loft(BREAST.map(([y, x, z]) => ring(y, x, z)), 'steel', { capB: 'steel' });
    gorget();
    [[14.3, 13.15, 2.85, 2.05], [13.2, 12.1, 3.05, 2.2], [12.15, 11.1, 3.25, 2.38]].slice(0, courses).forEach((f, i) => fauld(i, ...f));
  };

  const KITS = {
    spur: {
      SLOTS: {
        helm: {
          a: () => bellHat({ coif: 'mail' }),
          b: () => bellHat({ coif: 'leather', brim: 2.75, band: 'white' }),
          c: () => bellHat({ coif: 'mail', band: 'navy', cheeks: 'leather', brim: 3.1 }),
        },
        torso: {
          a: () => hauberk({ over: 'blue', low: 8.6 }),
          b: () => hauberk({ jerkin: true, low: 8.2 }),
          c: () => hauberk({ over: 'blue', halved: 'white', low: 8.6 }),
        },
        arms: {
          a: W.arms.a,
          b: J => sleeve(J, { bracer: 'leather' }),
          c: J => sleeve(J, { a: 'mail', b: 'mail', patch: 'leather' }),
        },
        legs: {
          a: spurred(J => hose(J, { leg: 'navy', boot: true })),
          b: spurred(W.legs.a),
          c: spurred(J => hose(J, { leg: 'russet', knee: 'leather', boot: true })),
        },
        lance: { a: () => lance(), b: () => lance({ one: 'blue', two: 'wood' }), c: () => lance({ one: 'white', two: 'wood' }) },
      },
    },
    ironspur: {
      SLOTS: {
        helm: {
          a: () => bellHat({ nasal: true, rivets: true }),
          b: () => bellHat({ cheeks: 'steel', tuft: 'blue' }),
          c: () => bellHat({ nasal: true, cheeks: 'steeldk', band: 'white', brim: 3.2 }),
        },
        torso: {
          a: () => hauberk({ over: 'blue', band: 'white' }),
          b: () => hauberk({ over: 'white', halved: 'blue' }),
          c: () => { hauberk({ over: 'blue' }); C.strap(1, 'leather', 0.35); C.strap(-1, 'leather', 0.35); },
        },
        arms: W.arms,
        legs: { a: spurred(W.legs.a), b: spurred(W.legs.b), c: spurred(W.legs.c) },
        shield: {
          a: shieldShape(HEATER, () => 'blue', 'steel'),
          b: shieldShape(KITE, (i, j) => j < 2 ? 'white' : 'blue', 'steel'),
          c: shieldShape(ARCH, i => i === 2 ? 'white' : 'blue', 'steel', 'steel'),
        },
        lance: { a: () => lance({ one: 'blue', two: 'white' }), b: () => lance({ one: 'blue', two: 'wood', vamp: 'leather' }), c: () => lance({ one: 'white', two: 'blue' }) },
      },
    },
    warspur: {
      SLOTS: {
        helm: {
          a: () => bellHat({ nasal: true, cheeks: 'steel', tuft: 'white', brim: 3.2, band: 'blue', rivets: true }),
          b: () => {
            bellHat({ cheeks: 'steel', brim: 3.3, band: 'white', knob: false });
            plate([[2.0, 2.9], [1.2, 4.8], [-1.0, 5.5], [-2.9, 4.4], [-3.2, 2.4], [-1.4, 3.4]], (z, y, t) => [t, HY + y, z], 0.32, 'blue', 'white');
          },
          c: () => { W.helm.a(); tube([[0, HY + 4.2, 0], [0, HY + 6.0, -0.3], [0, HY + 6.1, -2.0], [0, HY + 4.2, -3.2]], [0.45, 0.85, 0.65, 0.1], 'blue', 6, { capA: 'blue' }); },
        },
        torso: {
          a: () => hauberk({ breast: true, low: 7.4 }),
          b: () => { W.torso.c(); loft([[11.2, 3.75, 2.9], [7.6, 4.05, 3.05]].map(([y, x, z]) => ring(y, x, z)), 'mail'); },
          c: () => { hauberk({ over: 'white', band: 'blue', low: 7.2 }); gorget(); },
        },
        arms: { a: W.arms.b, b: J => ungilt(() => P.arms.a(J)), c: J => ungilt(() => P.arms.b(J)) },
        legs: { a: spurred(W.legs.b), b: J => ungilt(() => P.legs.c(J)), c: J => ungilt(() => P.legs.a(J)) },
        shield: {
          a: shieldShape(NOTCHED, () => 'blue', 'steel', 'steel'),
          b: shieldShape(HEATER, (i, j) => (i < 2) === (j < 2) ? 'white' : 'blue', 'steel'),
          c: () => ungilt(P.shield.c),
        },
        lance: {
          a: () => lance({ one: 'blue', two: 'white', vamp: 'steel' }),
          b: () => lance({ one: 'white', two: 'blue', vamp: 'steel' }),
          c: () => lance({ one: 'navy', two: 'white', vamp: 'steeldk' }),
        },
      },
    },
    squire: {
      SLOTS: {
        helm: {
          // the visor pushed up off his face
          a: () => {
            bellHat({ coif: 'mail', band: 'gold', brim: 2.85, knob: true });
            loft([arc(HY + 1.35, 3.05, -62, 62, 8), arc(HY + 2.5, 2.75, -62, 62, 8)], 'steel', { closed: false });
            loft([arc(HY + 1.3, 3.1, -62, 62, 8), arc(HY + 1.55, 3.05, -62, 62, 8)], 'gold', { closed: false });
            for (const s of [-1, 1]) box([s * 2.65, HY + 1.4, 1.3], [0.28, 0.4, 0.4], 'gold');
          },
          b: () => { closedBell(); S.tools.loop(3.75); },
          // a sallet with a long tail
          c: () => {
            closedBell();
            plate([[-1.0, 0.7], [-2.6, 0.6], [-4.7, -1.2], [-2.5, -0.9], [-1.0, -0.8]], (z, y, t) => [t, HY + y, z], 1.3, 'steel', 'gold');
            box([0, HY + 3.55, -0.2], [0.25, 0.35, 1.5], 'gold');
          },
        },
        torso: {
          a: () => dye({ gold: 'white' }, P.torso.a),
          b: () => { cuirass(); tube([[0, 14.6, 2.2], [0, 17.5, 2.55], [0, 19.5, 2.70], [0, 21.2, 2.35]], [0.12, 0.16, 0.16, 0.12], 'gold', 5); belt(); scabbard(); },
          c: () => dye({ gold: 'white' }, P.torso.c),
        },
        arms: { a: P.arms.a, b: J => ungilt(() => P.arms.b(J)), c: J => ungilt(() => P.arms.c(J)) },
        legs: { a: P.legs.a, b: J => ungilt(() => P.legs.b(J)), c: J => ungilt(() => P.legs.c(J)) },
        shield: { a: () => ungilt(P.shield.a), b: shieldShape(NOTCHED, () => 'blue', 'steel', 'gold'), c: shieldShape(ARCH, (i, j) => j < 2 ? 'white' : 'blue', 'steel', 'gold') },
        lance: {
          a: () => lance({ one: 'white', two: 'blue', vamp: 'steel', trim: 'gold' }),
          b: () => lance({ one: 'blue', two: 'white', vamp: 'steel', trim: 'gold' }),
          c: () => lance({ one: 'white', two: 'white', vamp: 'steel', trim: 'gold' }),
        },
      },
    },
    sunsteel: {
      SLOTS: {
        helm: {
          // a risen sun over the bell
          a: () => { closedBell(); sun((u, v, t) => [u, HY + 5.0 + v, t], 1.9, 'gold', 12); box([0, HY + 3.5, 0], [0.4, 0.4, 0.4], 'golddk'); },
          // the beaked armet, white and blue plumes
          b: () => dye({ gold: 'steel', golddk: 'gold', red: 'white' }, P.helm.b),
          // a sun on the brow and a long white plume
          c: () => {
            closedBell();
            sun((u, v, t) => [u, HY + 1.8 + v, 2.75 + t], 0.95);
            tube([[0, HY + 3.3, 0], [0, HY + 5.4, -0.6], [0, HY + 5.6, -3.0], [0, HY + 3.4, -4.8], [0, HY + 0.8, -5.3]], [0.4, 1.0, 1.1, 0.75, 0.1], 'white', 6, { capA: 'white' });
          },
        },
        torso: {
          // the sun on his breast
          a: () => { cuirass(); sun((u, v, t) => [u, 18.6 + v, 2.75 + t], 1.35); belt(); loft([ring(14.35, 3.22, 2.4), ring(14.85, 3.22, 2.4)], 'gold'); scabbard(); },
          // a white cloak
          b: () => dye({ blue: 'white', navy: 'white', red: 'blue' }, P.torso.b),
          c: () => { dye({ blue: 'white', navy: 'blue' }, P.torso.a); sun((u, v, t) => [u, 18.3 + v, 2.9 + t], 0.9); },
        },
        arms: {
          a: P.arms.a,
          b: J => dye({ gold: 'steel', golddk: 'gold' }, () => P.arms.b(J)),
          c: J => dye({ blue: 'white', white: 'blue' }, () => P.arms.c(J)),
        },
        legs: P.legs,
        shield: {
          a: () => { shieldShape(HEATER, () => 'blue', 'gold')(); if (!lib.sink) sun((u, v, t) => onShield(u, v + 0.2, 0.7 + t), 1.6); },
          b: shieldShape(NOTCHED, (i, j) => j < 2 ? 'white' : 'blue', 'gold', 'gold'),
          c: shieldShape(KITE, () => 'blue', 'gold', 'gold'),
        },
        lance: {
          a: () => lance({ one: 'white', two: 'gold', vamp: 'gold', trim: 'gold' }),
          b: () => lance({ one: 'blue', two: 'gold', vamp: 'gold', trim: 'gold' }),
          c: () => lance({ one: 'white', two: 'blue', vamp: 'gold', trim: 'gold' }),
        },
      },
    },
  };

  return { lib, head: HY, R: O.R, L: O.L, grip: O.grip, ...KITS[name] };
}

// Hero studies, TROOP_DESIGN.md. Use the Eyries' actual joints, tailoring and preview head.
async (repo, sink, lib, colours = {}) => {
  const fs = requireNativeModule('fs');
  const eyrie = eval(fs.readFileSync(repo + '/tools/gltf/blockbench/gen_eyrie.js', 'utf8'));
  const { R, L, SEAT, tools: t } = await eyrie(repo, sink, lib, 'eyas');
  const { paint, speckle, loft, ring, limb, box, tube, into } = lib;
  // Match export_brevon_kits and UnitMatTable.Fill: main, its shadow, and secondary.
  const main = colours.main ?? '#d58b30', second = colours.second ?? '#f1dfb9';
  if (![main, second].every(c => /^#[0-9a-f]{6}$/i.test(c))) throw Error('Expected #RRGGBB livery colours');
  const shadow = main.replace(/[0-9a-f]{2}/gi, h => Math.round(parseInt(h, 16) * 0.55).toString(16).padStart(2, '0'));
  const weave = px => {
    for (let y = 0; y < 64; y += 4) px(0, y, 0.92, 64, 1);
    speckle(px, 270, [0.83, 1.14]);
  };
  paint('blue', 'm1_blue', main, weave);
  paint('navy', 'm2_navy', shadow, weave);
  paint('white', 'm14_white', second, weave);
  for (const [key, colour] of Object.entries({ ink: '#202b42', ivory: '#eee5cf', brass: '#c39756',
    glass: '#506878', iron: '#25262e', fold: '#35435a', lens: '#17222b', glint: '#a6c1bd' })) {
    paint(key, 'm0_' + key, colour, px => speckle(px, 260, [0.84, 0.94, 1.12, 1.2]));
  }
  const shell = (mat, rows, n = 12) => loft(rows.map(([y, x, z = x]) => ring(y, x, z, n)), mat, { capB: mat });
  const band = (mat, y, h, x, z = x) => loft([ring(y, x, z), ring(y + h, x, z)], mat);
  const seal = (x, y, z, r, face) => {
    const a = [x, y, z], b = [x, y, z + 0.32];
    limb(a, b, [[0, r], [0.7, r], [1, r * 0.86]], 'brass', 12, { capB: 'brass' });
    limb(a, b, [[1, r * 0.73], [1.3, r * 0.7]], face, 12, { capB: face });
  };
  // A tipped meridian through the Proofmaster's three horizontal circles.
  const meridian = () => {
    const pts = Array.from({ length: 21 }, (_, i) => {
      const a = Math.PI * i / 10;
      return [2.76 * Math.cos(a), 29.33 + 3.2 * Math.sin(a), 1.04 * Math.cos(a)];
    });
    tube(pts, pts.map(() => 0.155), 'brass', 5);
    seal(0, 31.72, 0, 0.48, 'glass');
  };
  const helm = master => {
    t.standIn();
    t.nape('ivory');
    shell(master ? 'iron' : 'glass', [[26, 2.55], [27, 2.5], [28.3, 1.95], [master ? 31.5 : 30.1, 0.32]]);
    // Step the hoops away from the crown so that sky shows through in profile.
    for (let i = 0; i < (master ? 3 : 2); i++) {
      const y = 26.15 + i * 1.52, r = 2.96 - i * 0.27;
      loft([[y, r - 0.22], [y, r], [y + 0.28, r], [y + 0.28, r - 0.22], [y, r - 0.22]].map(([h, w]) => ring(h, w, w, 16)), 'brass');
    }
    for (const s of [-1, 1]) {
      tube([[s * 2.6, 26, 0], [s * 2.32, 27.9, 0], [s * (master ? 2.2 : 0.25), master ? 29.4 : 30, 0],
        [0, master ? 31.6 : 30.35, 0]], [0.17, 0.16, 0.14, 0.13], 'brass', 5);
      if (!master) {
        seal(s * 0.98, 25.42, 2.18, 0.97, 'lens');
        box([s * 0.98 - 0.2, 25.69, 2.61], [0.2, 0.09, 0.04], 'glint');
      }
    }
    if (master) {
      meridian();
      for (const s of [-1, 1]) {
        tube([[s * 1.98, 26, 1.42], [s * 1.91, 24.6, 1.48], [s * 1.4, 23.65, 1.58]], [0.48, 0.49, 0.18], 'iron', 6);
        seal(s * 1.96, 25.72, 1.81, 0.39, 'glass');
      }
    } else {
      box([0, 25.55, 2.33], [0.31, 0.13, 0.14], 'brass');
      band('leatherdk', 25.12, 0.52, 2.51);
      shell('fold', [[22.7, 1.84], [24.1, 2.32], [24.68, 2.36]]);
      loft([23.1, 23.95, 24.16].map((y, i) => ring(y, 2.44, 2.46).map(([x, h, z]) => [x, h + x * 0.18, z])), i => i ? 'ivory' : 'ink');
    }
  };
  const flask = x => {
    const y = 18 + x * 0.6, z = 3.19 - x * x * 0.115;
    const layer = (mat, rows) => loft(rows.map(([dy, r]) => ring(y + dy, r, r, 8, x, z)), mat, { capA: mat, capB: mat });
    layer('glass', [[-1.55, 0.31], [-1.33, 0.54], [-0.65, 0.54], [-0.33, 0.26], [0, 0.26]]);
    layer('brass', [[-1.4, 0.5], [-1.25, 0.56]]);
    layer('brass', [[-0.23, 0.34], [0.12, 0.34]]);
    box([x - 0.13, y - 0.93, z + 0.51], [0.08, 0.28, 0.045], 'glint');
  };
  const coat = master => {
    t.chest('ink');
    // Fluted coat panels, dipped behind, with the colour border following the folds.
    const rows = [[14.5, 2.92, 2.08], [12.3, 3.54, 2.56], [7.2, 4, 3], [7, 4.02, 3.02],
      [6.12, 4.13, 3.08], [5.92, 4.16, 3.1], [5.53, 4.2, 3.12]];
    loft(rows.map(([y, w, d], i) => ring(y, w, d, 20).map(([x, h, z], j) => {
      const fold = i < 2 ? 1 : j % 2 ? 1.055 : 0.975;
      return [x * fold, h + (i < 2 ? 0 : z * 0.29 + Math.abs(x) * 0.13), z * fold];
    })), (i, j) => [j % 4 === 1 ? 'fold' : 'ink', j % 4 === 1 ? 'fold' : 'ink', 'white', 'blue', 'navy', master ? 'brass' : 'linen'][i]);
    // Sash ends on the hip, not over the middle of the coat.
    into('belt');
    for (const s of [-1, 1]) {
      const path = [[14.5, 1.45, 2.31], [12.4, 1.85, 2.63], [9.4 + s, 2.32, 2.87], [9.14 + s, 2.36, 2.9], [8.53 + s, 2.5, 2.95]];
      lib.cloth(path.map(([y, x, z]) => [-0.68, 0, 0.68].map(dx => [s * (x + dx), y + dx * 0.37, z - dx * 0.41 - Math.abs(dx) * 0.19])),
        i => ['blue', 'blue', 'white', 'navy'][i], [0, 0, 1], 0.09, 'navy');
    }
    t.belt('blue', 'brass');
    band('navy', 13.86, 0.29, 3.3, 2.42);
    band('white', 15, 0.16, 3.3, 2.42);
    seal(0, 14.5, 2.56, 0.6, 'ink');
    into('collar');
    shell('ink', [[21.8, 2.36], [23.38, 2.28]]);
    band('ivory', 23.24, 0.2, 2.32);
    if (master) {
      into('torso');
      t.chest('iron', 0.18, 1);
      for (const [y, w, d] of [[15.9, 3.19, 2.37], [17.4, 3.42, 2.57], [19, 3.68, 2.65]]) band('brass', y, 0.25, w, d);
      into('collar');
      // Layered mantle cut to a point at the back, with a contrasting woven edge.
      loft([[22.89, 2.45, 2.4], [21.68, 4.73, 2.89], [20.7, 5.48, 3.14], [20.48, 5.51, 3.17],
        [20.08, 5.58, 3.23], [19.9, 5.61, 3.26]].map(([y, w, d], i) => ring(y, w, d, 16).map(([x, h, z]) =>
          [x, h - (i < 2 ? 0 : z < 0 ? 0.39 * z * z : 0.11 * z * z), z])), i => ['ivory', 'ivory', 'brass', 'blue', 'white'][i]);
      seal(0, 20.72, 3, 1.06, 'ink');
      seal(0, 20.72, 3.4, 0.43, 'ivory');
    } else {
      into('torso');
      for (const s of [-1, 1]) {
        tube([[s * 1.9, 21.98, 1.48], [s * 2.47, 19.4, 1.8], [s * 2.15, 15.26, 1.67]], [0.12, 0.13, 0.1], 'ivory', 5);
      }
      t.strap(1, 'leatherdk', 0.46, 0.52);
      for (let i = -2; i <= 2; i++) flask(i * 1.24);
    }
  };
  const hero = (master, sides = [R, L]) => ({
    helm: () => helm(master), coat: () => coat(master),
    arms: () => sides.forEach(j => {
      t.upper(j, 'ink');
      limb(j.shoulder, j.elbow, [[0.13, 1.62], [0.47, 1.48], [0.53, 1.5], [0.61, 1.41]],
        i => [master ? 'iron' : 'fold', 'brass', 'ivory'][i], 8);
      t.fore(j, 'ink');
      t.bracer(j, master ? 'iron' : 'leatherdk', 'brass', 0.18); t.fist(j, 'leatherdk');
    }),
    legs: () => sides.forEach(j => {
      t.thigh(j, 'ink'); t.shin(j, 'leatherdk'); t.tall(j, 'leatherdk', 'brass'); t.boot(j, 'leatherdk');
    }),
  });
  return { hero, R, L, SEAT, t, shell, band, seal, flask };
}

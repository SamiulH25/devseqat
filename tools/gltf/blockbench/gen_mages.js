// Every people's casters (docs/pre-demo/TROOP_DESIGN.md), each dressed as its troop tree already looks. Long robes over
// the shared cloth pieces; rank reads as hood, then headwear, then a mantle. Called by export_mages.js with a kit's name
// (<people><rank>); the staff is not here (Data/weapons.json), nor is the people's sign on it (focus_<culture>).
async (repo, sink, shared, name) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  const lib = shared ?? load('bb_brevon_lib.js')(sink);
  const S = await load('gen_brevon_stonewall.js')(repo, sink, lib);
  const C = load('bb_brevon_cloth.js')(lib, S);
  const { into, add, mul, mix, face, loft, ring, arc, limb, tube, box, plate, cloth } = lib;
  const { sleeve, hose, strap } = C;
  const { standIn, CHEST } = S.tools;
  const HY = S.head;

  // ================= bodies =================
  /// The long robe: chest, a skirt to the shin, a standing collar and a cord or belt. `front`: a panel down the middle.
  const robe = ({ main, fold = main, hem = null, front = null, sash = 'leather', low = 4.4, ragged = false }) => {
    const m = (i, j) => j % 3 === 1 ? fold : main;
    loft(CHEST.map(([y, x, z]) => ring(y, x, z)), m, { capB: main });
    const skirt = [[14.4, 2.92, 2.10], [11.4, 3.55, 2.65], [8.0, 4.0, 3.05], [low, 4.5, 3.45]].map(([y, x, z]) => ring(y, x, z));
    if (ragged) skirt[3] = skirt[3].map(([x, y, z], j) => [x, y + (j % 2 ? 1.3 : 0), z]);
    loft(skirt, m);
    if (hem) loft([ring(low + 1.3, 4.42, 3.38), ring(low + 0.6, 4.5, 3.46)], hem);
    if (front) {
      cloth([[21.0, 1.0, 2.38], [19.0, 1.1, 2.68], [16.0, 1.1, 2.42], [14.4, 1.1, 2.36], [11.4, 1.2, 2.95], [8.0, 1.35, 3.35], [low + 0.4, 1.5, 3.75]]
        .map(([y, w, z]) => [[-w, y, z], [0, y, z + 0.08], [w, y, z]]), front, [0, 0, 1], 0.1);
    }
    const col = into('collar');
    loft([ring(21.6, 3.15, 2.2), ring(22.7, 2.0, 1.65)], fold);
    into('belt');
    loft([ring(14.0, 3.1, 2.3), ring(14.8, 3.1, 2.3)], sash);
    tube([[0.9, 14.2, 2.4], [1.1, 12.0, 2.95], [1.2, 10.4, 3.25]], [0.24, 0.2, 0.32], sash, 5);
    into(col);
  };
  /// A stole: two bands from the neck to the knee.
  const stole = (mat, end = 'gold', low = 8.4) => {
    for (const s of [-1, 1]) {
      cloth([[22.2, 1.5, 1.9], [20.6, 1.7, 2.62], [17.5, 1.7, 2.58], [14.6, 1.65, 2.5], [11.4, 1.95, 3.0], [low, 2.15, 3.35]]
        .map(([y, x, z]) => [[s * (x - 0.55), y, z + 0.14], [s * (x + 0.45), y, z + 0.02]]), mat, [0, 0, 1], 0.1);
      box([s * 2.1, low - 0.2, 3.45], [0.55, 0.3, 0.14], end);
    }
  };
  /// A cape on the shoulders. `jag`: its hem cut into points; `deep`: how far down the back it hangs.
  const mantle = (mat, { edge = null, jag = false, wide = 1 } = {}) => {
    const was = into('collar');
    const rows = [ring(22.7, 2.3, 2.0), ring(21.7, 3.9 * wide, 2.75), ring(19.8, 4.75 * wide, 3.1)];
    loft(rows, mat);
    if (edge) loft([ring(20.2, 4.72 * wide, 3.12), ring(19.7, 4.8 * wide, 3.16)], edge);
    if (jag) rows[2].forEach((p, j) => { const q = rows[2][(j + 1) % rows[2].length], c = mix(p, q, 0.5); face([p, q, [c[0] * 1.08, 17.9, c[2] * 1.08]], edge ?? mat, [0, 19, 0]); });
    into(was);
  };
  const backCloth = (mat, low = 6, edge = null) => cloth([[22.0, 2.6, -2.4], [18.0, 3.9, -3.2], [12.0, 4.4, -3.9], [low + 1.4, 4.8, -4.3], [low, 4.9, -4.45]]
    .map(([y, w, z]) => [-1, -0.45, 0, 0.45, 1].map(u => [u * w, y, z + u * u * 1.1])), (i) => edge && i === 3 ? edge : mat, [0, 0, -1], 0.14);
  /// Wide sleeves for a robe, a cuff of another stuff.
  const arm = (J, main, cuff, fur = null) => {
    sleeve(J, { a: main, b: main, glove: false, puff: 1.04 });
    limb(J.elbow, J.wrist, [[0.34, 1.05], [0.72, 1.3], [0.86, 1.5]], main, 8, { capA: main });
    limb(J.elbow, J.wrist, [[0.82, 1.52], [0.92, 1.56]], cuff, 8, { capA: cuff, capB: cuff });
    if (fur) { into('uarm'); limb(J.shoulder, J.elbow, [[0.0, 1.6], [0.25, 1.75], [0.4, 1.3]], fur, 8, { capA: fur, capB: fur }); }
  };
  const legs = (leg, wraps = null) => J => hose(J, { leg, boot: true, wraps });

  // ================= headwear (the man's own face shows) =================
  const hood = (mat, rim = null, peak = 0) => {
    standIn();
    loft([arc(HY - 1.6, 2.4, 48, 312, 10), arc(HY - 0.2, 2.5, 48, 312, 10), arc(HY + 1.3, 2.48, 48, 312, 10)], mat, { closed: false });
    loft([ring(HY + 1.25, 2.5, 2.56), ring(HY + 2.3, 2.15, 2.25), ring(HY + 3.0, 1.3, 1.4), ring(HY + 3.3, 0.3, 0.35)], mat, { capB: mat });
    if (rim) loft([arc(HY + 1.15, 2.62, -66, 66, 6), arc(HY + 1.65, 2.64, -66, 66, 6)], rim, { closed: false });
    loft([ring(HY - 3.0, 2.34, 2.38), ring(HY - 1.5, 2.4, 2.46).map(([x, y, z]) => [x, y - Math.max(0, z / 2.4) ** 2, z])], mat);
    if (peak) tube([[0, HY + 2.8, -0.7], [0, HY + 3.0 + peak * 0.3, -2.0 - peak], [0, HY + 1.6, -3.2 - peak]], [1.0, 0.55, 0.12], mat, 6);
  };
  /// A round cap that sits above the brows, hair and face bare.
  const coifCap = (mat, band) => { standIn(); loft([ring(HY + 1.15, 2.42, 2.48), ring(HY + 1.7, 2.46, 2.52)], band); loft([ring(HY + 1.7, 2.4, 2.45), ring(HY + 2.7, 1.9, 1.95), ring(HY + 3.2, 0.6, 0.6)], mat, { capB: mat }); };
  /// A brimmed hat, its crown `tall`, over whatever was built first.
  const hat = (mat, band, brim = 3.9, tall = 2.4, bend = 0) => {
    loft([ring(HY + 1.45, brim, brim), ring(HY + 1.75, 2.55, 2.6)], mat);
    loft([ring(HY + 1.45, brim, brim), ring(HY + 1.35, 2.3, 2.3)], band);
    loft([ring(HY + 1.75, 2.55, 2.6), ring(HY + 2.4, 2.35, 2.4)], band);
    loft([ring(HY + 2.4, 2.3, 2.35), ring(HY + 2.4 + tall * 0.55, 1.6, 1.65, 12, 0, -bend * 0.4), ring(HY + 2.4 + tall, 0.45, 0.45, 12, 0, -bend)], mat, { capB: mat });
  };
  const feather = (x, y, z, h, mat, lean = -1.4, side = 0) => plate([[0, 0], [0.55, h * 0.45], [0.25, h], [-0.35, h * 0.6]], (u, v, t) => [x + t + side * v / h, y + v, z + u + lean * v / h], 0.1, mat, mat);
  const horns = (mat, k = 1) => [-1, 1].forEach(s => tube([[s * 2.3, HY + 1.6, 0.2], [s * 3.9 * k, HY + 2.3, 0.1], [s * 4.3 * k, HY + 4.3 * k, 0.4], [s * 3.7 * k, HY + 5.6 * k, 0.9]], [0.75, 0.55, 0.36, 0.06], mat, 6, { capA: mat }));
  const antlers = (mat, k = 1) => [-1, 1].forEach(s => {
    const t = [[s * 1.8, HY + 2.5, 0], [s * 3.0 * k, HY + 4.6 * k, -0.4], [s * 4.6 * k, HY + 6.0 * k, -0.3], [s * 5.0 * k, HY + 8.0 * k, 0.3]];
    tube(t, [0.42, 0.34, 0.26, 0.08], mat, 5);
    tube([t[1], [s * 2.6 * k, HY + 6.4 * k, 0.6]], [0.28, 0.06], mat, 5);
    tube([t[2], [s * 6.2 * k, HY + 6.4 * k, 0.6]], [0.22, 0.06], mat, 5);
  });
  /// A beast's upper skull over the brow.
  const skull = mat => {
    loft([ring(HY + 1.7, 1.5, 1.4, 10, 0, 1.5), ring(HY + 2.6, 1.4, 1.3, 10, 0, 1.3), ring(HY + 3.0, 0.8, 0.7, 10, 0, 1.0)], mat, { capB: mat });
    loft([ring(HY + 1.75, 0.8, 0.75, 8, 0, 2.9), ring(HY + 2.3, 0.6, 0.55, 8, 0, 2.95)], mat, { capA: mat, capB: mat });
    for (const s of [-1, 1]) { box([s * 0.65, HY + 2.35, 2.72], [0.34, 0.28, 0.12], 'black'); box([s * 0.55, HY + 1.45, 3.35], [0.14, 0.45, 0.14], mat); }
  };
  /// A disc of rays behind the head: the highest rank's.
  const halo = (mat, r = 4.6, n = 9) => {
    for (let i = 0; i < n; i++) {
      const a = (-108 + 216 * i / (n - 1)) * Math.PI / 180, l = i % 2 ? r * 0.82 : r;
      tube([[Math.sin(a) * 2.2, HY + 0.8 + Math.cos(a) * 2.2, -2.3], [Math.sin(a) * l, HY + 0.8 + Math.cos(a) * l, -2.5]], [0.34, 0.07], mat, 4);
    }
    const bow = k => Array.from({ length: 11 }, (_, i) => { const a = (-108 + 21.6 * i) * Math.PI / 180; return [Math.sin(a) * k, HY + 0.8 + Math.cos(a) * k, -2.4]; });
    tube(bow(3.0), Array(11).fill(0.26), mat, 4);
  };

  // ================= what they carry =================
  const onBelt = build => { const was = into('belt'); build(); into(was); };
  const book = (x, cover) => onBelt(() => { box([x, 12.2, 1.4], [0.55, 1.25, 1.0], cover); box([x, 12.2, 1.5], [0.62, 1.05, 0.85], 'linen'); box([x, 12.2, 1.35], [0.66, 0.2, 1.08], 'gold'); });
  const flask = (x, y, mat, z = 2.9) => onBelt(() => { loft([ring(y, 0.35, 0.35, 8, x, z), ring(y + 0.5, 0.72, 0.72, 8, x, z), ring(y + 1.2, 0.55, 0.55, 8, x, z), ring(y + 1.6, 0.22, 0.22, 8, x, z)], mat, { capA: mat }); box([x, y + 1.85, z], [0.24, 0.24, 0.24], 'leatherdk'); });
  const pouch = (x, mat) => onBelt(() => { box([x, 12.6, 0.9], [0.7, 1.15, 1.1], mat); box([x, 13.5, 0.9], [0.78, 0.4, 1.18], 'leatherdk'); });
  const charms = (mat, n = 5) => { for (let i = 0; i < n; i++) { const x = -2.4 + 4.8 * i / (n - 1), y = 19.4 - 1.2 * Math.sin(i / (n - 1) * Math.PI); tube([[x, 21.4, 2.3], [x, y, 2.85]], [0.09, 0.09], 'leatherdk', 4); box([x, y - 0.5, 2.95], [0.24, 0.55, 0.18], mat); } };
  const bandolier = (mat, bottle) => { strap(1, mat, 0.2); for (const [x, y] of [[-1.7, 16.4], [-0.2, 17.4], [1.3, 18.4]]) { box([x, y, 2.85], [0.4, 0.75, 0.36], bottle); box([x, y + 0.95, 2.85], [0.18, 0.22, 0.18], 'leatherdk'); } };
  /// A frame drum slung on the back.
  const drum = (hide, hoop) => {
    const c = [0, 17.6, -4.3];
    loft([-0.8, 0.5].map(dz => Array.from({ length: 14 }, (_, k) => { const a = k / 14 * Math.PI * 2; return [c[0] + 3.6 * Math.sin(a), c[1] + 3.6 * Math.cos(a), c[2] + dz]; })), hoop, { capA: hide, capB: hide });
    tube([[2.5, 20.2, -3.9], [3.2, 22.6, -1.0], [2.4, 21.4, 2.4]], [0.25, 0.25, 0.25], 'leather', 5);
    box([c[0], c[1], c[2] - 0.95], [0.3, 2.2, 0.14], 'reddk'); box([c[0], c[1], c[2] - 0.95], [2.2, 0.3, 0.14], 'reddk');
  };
  const retort = () => {
    box([0, 17.8, -3.7], [2.3, 2.9, 1.0], 'wood');
    for (const [x, m] of [[-1.3, 'glass'], [0, 'brass'], [1.3, 'glass']]) { loft([ring(20.6, 0.55, 0.55, 8, x, -3.7), ring(21.6, 0.85, 0.85, 8, x, -3.7), ring(22.8, 0.3, 0.3, 8, x, -3.7)], m, { capA: m, capB: m }); }
    tube([[0, 22.6, -3.7], [1.6, 24.0, -3.4], [2.7, 22.2, -2.2], [2.5, 19.6, 1.9]], [0.2, 0.2, 0.2, 0.2], 'brass', 5);
  };
  const wings = (a, b) => [-1, 1].forEach(s => {
    for (let i = 0; i < 6; i++) {
      const x0 = s * (1.2 + i * 0.75), len = 6.5 + i * 1.5 - (i > 4 ? 2 : 0), ang = s * (0.25 + i * 0.2);
      plate([[0, 0], [0.75, len * 0.55], [0.15, len], [-0.5, len * 0.6]], (u, v, t) => [x0 + u * Math.cos(ang) + v * Math.sin(ang), 21.0 - u * Math.sin(ang) + v * Math.cos(ang) * (i > 3 ? 0.5 : 0.8), -3.4 - i * 0.12 + t], 0.1, i % 2 ? b : a, b);
    }
  });

  // ================= the kits: [helm, torso, arms, legs], v = the make (0..2) =================
  const pick = (v, ...a) => a[v];
  const KITS = {
    // ---- Brevon: the Vigil. Blue and linen, white and gold as they rise, the sun behind the master.
    azure1: v => [() => hood(pick(v, 'blue', 'blue', 'linen'), pick(v, 'linen', null, 'blue'), v === 1 ? 0.6 : 0),
      () => { robe({ main: pick(v, 'linen', 'russet', 'linen'), sash: 'blue', hem: 'blue', low: 5 }); mantle('blue'); book(pick(v, 3.4, -3.4, 3.4), 'leather'); if (v === 2) stole('blue', 'linen', 11); },
      J => arm(J, pick(v, 'linen', 'russet', 'linen'), 'blue'), legs('leatherdk')],
    azure2: v => [() => coifCap(pick(v, 'white', 'steel', 'white'), 'blue'),
      () => { robe({ main: 'blue', fold: 'navy', hem: 'white', sash: 'leatherdk' }); stole('white'); mantle(pick(v, 'navy', 'navy', 'white'), { edge: 'white' }); book(3.4, 'russet'); pouch(-3.3, 'leather'); },
      J => arm(J, 'blue', 'white'), legs('navy')],
    azure3: v => [() => { coifCap('white', 'gold'); hat('white', 'blue', pick(v, 4.0, 3.6, 4.3), pick(v, 1.3, 1.9, 1.1)); },
      () => { robe({ main: 'blue', fold: 'navy', hem: 'gold', front: 'white', sash: 'gold' }); mantle('white', { edge: 'gold', jag: v === 1 }); backCloth('blue', 6, 'gold'); book(3.5, 'leatherdk'); if (v === 2) charms('gold', 4); },
      J => arm(J, 'blue', 'gold'), legs('navy')],
    azure4: v => [() => { coifCap('white', 'gold'); halo('gold', pick(v, 5.2, 4.7, 5.6), pick(v, 9, 7, 11)); box([0, HY + 2.3, 2.5], [0.5, 0.7, 0.2], 'gold'); },
      () => { robe({ main: 'white', fold: 'linen', hem: 'gold', front: 'blue', sash: 'gold', low: 3.6 }); stole('gold', 'blue', 6.5); mantle('blue', { edge: 'gold', wide: 1.1 }); backCloth('blue', 4, 'gold'); book(3.6, 'blue'); plate([[0, 0.9], [0.9, 0], [0, -0.9], [-0.9, 0]], (u, y, t) => [u, 19.8 + y, 2.95 + t], 0.2, 'gold', 'golddk'); },
      J => arm(J, 'white', 'gold'), legs('linen')],

    // ---- Vespra: the hedge. Russet and black wraps, plumed hats, crimson as they go to war.
    crimson1: v => [() => { coifCap(pick(v, 'russet', 'leather', 'linen'), 'red'); if (v === 1) feather(2.3, HY + 1.6, 0, 3.0, 'red'); },
      () => { robe({ main: pick(v, 'linen', 'blue', 'linen'), sash: 'red', low: 6, hem: 'russet' }); mantle('russet', { jag: true }); pouch(3.3, 'russet'); pouch(-3.3, 'leather'); charms('herb', 4); },
      J => arm(J, pick(v, 'linen', 'blue', 'linen'), 'russet'), legs('russet', 'leather')],
    crimson2: v => [() => { coifCap('black', 'red'); hat(pick(v, 'russet', 'black', 'leatherdk'), 'red', pick(v, 4.3, 3.9, 4.6), 3.4, pick(v, 1.6, 0.6, 2.6)); },
      () => { robe({ main: 'black', fold: 'russet', ragged: true, sash: 'red', front: pick(v, 'blue', 'russet', 'blue'), low: 4 }); mantle('russet', { edge: 'red', jag: true }); charms(pick(v, 'herb', 'bone', 'herb')); flask(3.3, 11.2, 'glass', 1.6); pouch(-3.3, 'leather'); },
      J => arm(J, 'black', 'red'), legs('black', 'russet')],
    crimson3: v => [() => { coifCap('black', 'gold'); hat('black', 'red', 4.8, pick(v, 3.8, 3.0, 4.4), pick(v, 2.0, 0.8, 2.8)); feather(2.6, HY + 2.0, 0.4, 5.2, 'red', -2.4); feather(2.9, HY + 1.8, -0.5, 4.2, 'white', -2.8, 0.8); },
      () => { robe({ main: 'red', fold: 'reddk', hem: 'gold', front: 'blue', sash: 'black', low: 3.8 }); loft(CHEST.slice(2).map(([y, x, z]) => ring(y, x + 0.16, z + 0.18)), 'steel', { capB: 'steel' }); mantle('black', { edge: 'red', wide: 1.12 }); backCloth('reddk', 4.5, 'gold'); flask(3.5, 11.2, 'ember', 1.4); },
      J => arm(J, 'red', 'black', v === 1 ? 'black' : null), legs('black')],

    // ---- Brinemere: the stills. Leather aprons and cloth over the mouth, then brass, glass and the fish's fin.
    league1: v => [() => { hood(pick(v, 'linen', 'blue', 'linen')); box([0, HY - 1.55, 2.3], [1.5, 0.75, 0.35], 'leather'); },
      () => { robe({ main: pick(v, 'linen', 'russet', 'linen'), sash: 'leatherdk', low: 6 }); loft([[17.6, 2.0], [14.4, 2.5], [8.6, 2.9]].map(([y, w]) => arc(y, w + 0.75, -48, 48, 6)), 'leather', { closed: false }); mantle('blue'); flask(3.3, 11.4, 'glass'); pouch(-3.3, 'russet'); },
      J => arm(J, pick(v, 'linen', 'russet', 'linen'), 'leather'), legs('leatherdk')],
    league2: v => [() => { coifCap('leather', 'blue'); hat(pick(v, 'leatherdk', 'blue', 'russet'), 'linen', 4.6, pick(v, 1.2, 1.6, 0.9)); },
      () => { robe({ main: 'blue', fold: 'navy', hem: 'linen', sash: 'leather', low: 3.8 }); mantle('leatherdk'); bandolier('leather', pick(v, 'glass', 'ember', 'glass')); flask(3.4, 11.0, 'glass', 1.8); flask(-3.4, 11.0, 'brew', 1.8); },
      J => arm(J, 'blue', 'leather'), legs('leatherdk')],
    league3: v => [() => { hood('leatherdk', 'brass'); for (const s of [-1, 1]) loft([ring(HY + 1.55, 0.62, 0.3, 8, s * 0.85, 2.5), ring(HY + 2.25, 0.62, 0.3, 8, s * 0.85, 2.55)], 'brass', { capA: 'glass', capB: 'glass' }); tube([[0, HY - 1.2, 2.3], [0, HY - 1.9, 3.9], [0, HY - 2.9, 4.6]], [1.0, 0.6, 0.12], pick(v, 'linen', 'leather', 'white'), 7); },
      () => { robe({ main: 'leatherdk', fold: 'leather', hem: 'brass', front: 'blue', sash: 'brass', low: 3.6 }); mantle('blue', { edge: 'white' }); bandolier('russet', 'glass'); flask(3.5, 10.8, pick(v, 'brew', 'ember', 'glass'), 1.8); book(-3.4, 'blue'); },
      J => arm(J, 'leatherdk', 'brass'), legs('black')],
    league4: v => [() => { coifCap('brass', 'blue'); plate([[2.3, 2.0], [1.4, 4.6], [0, 5.6], [-1.8, 5.0], [-3.0, 3.0], [-2.4, 1.8]], (z, y, t) => [t, HY + y, z], 0.2, pick(v, 'blue', 'white', 'blue'), 'brass'); box([0, HY - 1.55, 2.3], [1.5, 0.75, 0.35], 'brass'); for (const s of [-1, 1]) plate([[0, 0], [1.6, 1.2], [1.4, -0.8]], (u, y, t) => [s * (2.45 + u), HY + 0.4 + y, t], 0.14, 'blue', 'brass'); },
      () => { robe({ main: 'white', fold: 'linen', hem: 'brass', front: 'blue', sash: 'brass', low: 3.6 }); mantle('navy', { edge: 'brass', jag: true, wide: 1.1 }); retort(); bandolier('leatherdk', pick(v, 'ember', 'glass', 'brew')); flask(3.5, 10.8, 'glass', 1.8); },
      J => arm(J, 'white', 'brass'), legs('navy')],

    // ---- the Skarlands: the runes. Fur and hide, carved bone, then horn, pelt and the antlered skull.
    northern1: v => [() => hood(pick(v, 'fur', 'hide', 'fur'), pick(v, 'frost', 'fur', 'hide')),
      () => { robe({ main: pick(v, 'russet', 'hide', 'russet'), sash: 'blue', hem: 'blue', low: 6, ragged: v === 2 }); mantle('fur', { jag: true }); charms('bone', 4); pouch(3.3, 'leather'); },
      J => arm(J, pick(v, 'russet', 'hide', 'russet'), 'fur'), legs('leatherdk', 'fur')],
    northern2: v => [() => { coifCap('leather', 'bone'); loft([arc(HY - 2.0, 2.55, 70, 290, 10), arc(HY + 0.6, 2.62, 70, 290, 10), arc(HY + 2.2, 2.4, 70, 290, 10)], pick(v, 'fur', 'hide', 'fur'), { closed: false }); for (const s of [-1, 1]) box([s * 1.7, HY + 3.0, 0], [0.45, 0.75, 0.3], 'fur'); },
      () => { robe({ main: 'hide', fold: 'russet', front: 'blue', sash: 'leatherdk', low: 5, ragged: true }); mantle(pick(v, 'fur', 'fur', 'frost'), { jag: true, wide: 1.1 }); charms('bone', 6); pouch(3.3, 'leather'); flask(-3.4, 11.2, 'bone', 1.6); },
      J => arm(J, 'russet', 'hide', 'fur'), legs('russet', 'leather')],
    northern3: v => [() => { coifCap('steeldk', 'bone'); horns('bone', pick(v, 1.0, 0.85, 1.15)); },
      () => { robe({ main: 'blue', fold: 'navy', hem: 'bone', sash: 'leather', low: 4.6 }); mantle('fur', { edge: 'hide', jag: true, wide: 1.2 }); backCloth(pick(v, 'fur', 'hide', 'fur'), 5); charms('bone', 5); pouch(-3.3, 'leather'); },
      J => arm(J, 'blue', 'bone', 'fur'), legs('russet', 'fur')],
    northern4: v => [() => { coifCap('frost', 'bone'); skull('bone'); antlers('bone', pick(v, 1.0, 0.88, 1.12)); },
      () => { robe({ main: 'navy', fold: 'blue', hem: 'bone', front: 'frost', sash: 'leatherdk', low: 3.6, ragged: true }); mantle('frost', { jag: true, wide: 1.25 }); backCloth('frost', 3.6, 'bone'); charms('bone', 7); flask(3.6, 11.0, 'bone', 1.6); },
      J => arm(J, 'navy', 'frost', 'frost'), legs('black', 'frost')],

    // ---- the Naryn Eyries: the sky. Deels, fur caps, feathers, the drum, and at last the wings.
    steppe1: v => [() => { coifCap(pick(v, 'russet', 'blue', 'linen'), 'fur'); loft([ring(HY + 1.0, 2.65, 2.7), ring(HY + 1.9, 2.6, 2.65)], 'fur'); feather(1.8, HY + 2.6, -0.4, pick(v, 3.2, 2.6, 3.8), pick(v, 'plume', 'barred', 'plume')); },
      () => { robe({ main: pick(v, 'blue', 'russet', 'blue'), hem: 'fur', sash: 'linen', low: 6.2 }); tube([[-2.4, 22.0, 2.0], [0.4, 18.8, 2.75], [2.9, 15.2, 2.4]], [0.3, 0.3, 0.3], 'linen', 5); pouch(3.3, 'leather'); },
      J => arm(J, pick(v, 'blue', 'russet', 'blue'), 'fur'), legs('leatherdk')],
    steppe2: v => [() => { coifCap('leather', 'red'); loft([ring(HY + 1.0, 2.7, 2.75), ring(HY + 2.0, 2.65, 2.7)], 'fur'); [-1.5, 0, 1.5].forEach((x, i) => feather(x, HY + 2.9, -0.3, i === 1 ? 4.4 : 3.2, i === v ? 'plume' : 'barred', -1.4, x * 0.5)); },
      () => { robe({ main: 'russet', fold: 'leather', hem: 'blue', sash: 'red', low: 5 }); mantle('fur'); drum(pick(v, 'linen', 'hide', 'linen'), 'wood'); charms('bone', 4); },
      J => arm(J, 'russet', 'blue', 'fur'), legs('leatherdk', 'leather')],
    steppe3: v => [() => { coifCap('barred', 'bone'); for (let i = -3; i <= 3; i++) feather(i * 0.85, HY + 2.0, 0.3 - Math.abs(i) * 0.3, 4.8 - Math.abs(i) * 0.6, (i + 3 + v) % 2 ? 'plume' : 'barred', -1.0, i * 0.7); for (let i = -2; i <= 2; i++) tube([[i * 0.85, HY + 1.5, 2.55 - Math.abs(i) * 0.3], [i * 0.9, HY + 0.3, 2.8 - Math.abs(i) * 0.35]], [0.1, 0.1], 'bone', 4); },
      () => { robe({ main: 'slate', fold: 'blue', front: 'barred', sash: 'red', low: 4, ragged: true }); mantle('barred', { edge: 'plume', jag: true, wide: 1.18 }); backCloth('slate', 4, 'plume'); charms('bone', 6); pouch(3.3, 'russet'); },
      J => arm(J, 'slate', 'plume', 'barred'), legs('black', 'leather')],
    steppe4: v => [() => { coifCap('slate', 'gold'); box([0, HY + 2.35, 2.45], [1.5, 0.55, 0.2], 'bone'); tube([[0, HY + 2.3, 2.6], [0, HY + 1.55, 3.5]], [0.5, 0.06], 'gold', 6); for (const s of [-1, 1]) { feather(s * 2.0, HY + 2.2, -0.2, 6.0, pick(v, 'plume', 'barred', 'plume'), -2.2, s * 2.0); feather(s * 1.2, HY + 2.8, -0.4, 4.5, 'plume', -1.8, s); } },
      () => { robe({ main: 'blue', fold: 'navy', hem: 'gold', front: 'plume', sash: 'gold', low: 3.6 }); mantle('plume', { edge: 'barred', jag: true, wide: 1.15 }); wings(pick(v, 'plume', 'barred', 'plume'), pick(v, 'barred', 'plume', 'slate')); charms('gold', 5); },
      J => arm(J, 'blue', 'gold', 'plume'), legs('navy')],

    // ---- Tarn: the choir. Undyed grey, a white scapular, a little bell.
    order1: v => [() => hood(pick(v, 'wool', 'wooldk', 'wool'), 'linen'),
      () => { robe({ main: pick(v, 'wool', 'wool', 'wooldk'), fold: 'wooldk', front: 'white', sash: 'leatherdk', low: 4.6 }); mantle('wooldk'); onBelt(() => { loft([ring(10.2, 0.75, 0.75, 8, 3.3, 2.0), ring(11.4, 0.45, 0.45, 8, 3.3, 2.0), ring(11.8, 0.12, 0.12, 8, 3.3, 2.0)], 'brass', { capA: 'black' }); tube([[3.1, 14.0, 1.8], [3.3, 11.8, 2.0]], [0.12, 0.12], 'leatherdk', 4); }); if (v === 2) book(-3.4, 'leatherdk'); },
      J => arm(J, pick(v, 'wool', 'wool', 'wooldk'), 'white'), legs('wooldk')],
  };

  const make = (slot, v) => J => {
    const parts = KITS[name](v);
    if (slot === 2) parts[2](J); else if (slot === 3) parts[3](J); else parts[slot]();
  };
  const three = slot => ({ a: make(slot, 0), b: make(slot, 1), c: make(slot, 2) });
  return { lib, head: HY, grip: S.grip, SLOTS: { helm: three(0), torso: three(1), arms: three(2), legs: three(3) } };
}

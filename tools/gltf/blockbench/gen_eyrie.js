// The Eyries of Naryn (docs/pre-demo/TROOP_DESIGN.md): falconers, every one of them mounted. Their shape is the wing:
// swept crests, feathered capes, plates cut like feathers, a falconer's glove on the left arm. Rank reads as leather,
// feathers, scale, silver. Here `eyas` (Eyas Riders) and `stormwing` (Stormwings), three of every part, and their horse.
// Called with a kit's name by preview_eyrie.js. 16 units = 1 m, +Y up, +Z forward, his right hand at -X.
async (repo, sink, shared, name) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const lib = shared ?? eval(fs.readFileSync(dir + 'bb_brevon_lib.js', 'utf8'))(sink);
  const { paint, speckle, into, sub, add, mul, dot, cross, norm, mix, loft, ring, arc, limb, tube, box, plate, cloth } = lib;

  // ---------- the Eyries' stuffs (once a lib) ----------
  if (!lib.eyriePainted) {
    lib.eyriePainted = true;
    let s = 31;
    const r = n => (s = (s * 16807) % 2147483647) % n;
    const weave = px => { for (let y = 0; y < 64; y += 4) px(0, y, 0.9, 64, 1); speckle(px, 300, [0.88, 0.95, 1.1]); };
    // the army's colours; the game recolours these slots
    paint('blue', 'm1_blue', '#b5702a', weave);
    paint('navy', 'm2_navy', '#6e3f1c', weave);
    // feathers: fine barbs, some barred like a hawk's
    const barbs = bars => px => {
      for (let y = -32; y < 64; y += 7) for (let x = 0; x < 64; x++) { const v = y + (x % 16 < 8 ? x % 8 : 7 - x % 8); if (v >= 0 && v < 64) px(x, v, 0.94); }
      if (bars) for (let y = 2; y < 64; y += 11) px(0, y, 0.45, 64, 4);
      speckle(px, 100, [0.93, 1.05]);
    };
    paint('plume', 'm0_plume', '#e8e1cf', barbs(false));
    paint('barred', 'm0_barred', '#b89c74', barbs(true));
    paint('slate', 'm0_slate', '#444753', barbs(false));
    paint('bay', 'm0_bay', '#7a4526', px => speckle(px, 420, [0.88, 0.94, 1.08]));
    paint('grey', 'm0_grey', '#c3c4c8', px => { speckle(px, 420, [0.9, 0.95, 1.06]); for (let i = 0; i < 40; i++) px(r(62), r(62), 0.84, 2, 2); });
    paint('mane', 'm0_mane', '#2a1d16', barbs(false));
    paint('dun', 'm0_dun', '#b8915f', px => speckle(px, 420, [0.9, 0.95, 1.07]));
    paint('bone', 'm0_bone', '#d9cba6', px => speckle(px, 200, [0.84, 0.93, 1.07]));
    if (!sink) await new Promise(done => setTimeout(done, 1000)); // the textures load on their own time
  }

  // ---------- the pose: weapon upright in his right hand, reins in the gloved left ----------
  const HY = 25.4;
  const R = { shoulder: [-3.7, 21.3, 0], elbow: [-6.0, 17.4, -0.2], wrist: [-7.0, 16.0, 2.8], hip: [-1.8, 13.2, 0], knee: [-2.45, 7.1, -0.2], ankle: [-3.0, 1.7, -1.1], side: -1 };
  const L = { shoulder: [3.7, 21.3, 0], elbow: [5.4, 17.2, 0.4], wrist: [2.8, 16.2, 3.8], hip: [1.8, 13.2, 0], knee: [2.35, 7.2, 0.7], ankle: [2.8, 1.7, 1.0], side: 1 };
  /// In the saddle.
  const SEAT = {
    R: { ...R, hip: [-2.4, 13.2, 0], knee: [-5.7, 9.6, 4.4], ankle: [-6.0, 4.0, 2.4] },
    L: { ...L, hip: [2.4, 13.2, 0], knee: [5.7, 9.6, 4.4], ankle: [6.0, 4.0, 2.4] },
  };

  const mirrored = build => { build(1); build(-1); };
  /// One feather: from p, going `d`, `l` long, `w` half wide, its flat looking along `n`.
  /// Men here wear feathers by the hundred, so a feather is two flat skins with no edge (a centimetre nobody sees), and
  /// from far off a plain point.
  const feather = (p, d, l, w, mat = 'plume', tip = mat, n = [0, 0, 1], half = 0.1) => {
    const a = norm(d), s = norm(cross(n, a)), f = norm(cross(a, s));
    const to = (u, v, t) => add(p, add(mul(s, u), add(mul(a, v), mul(f, t))));
    const skins = (pts, m) => { for (const t of [-half, half]) lib.face(pts.map(([u, v]) => to(u, v, t)), m, to(0, l * 0.5, -t)); };
    if (sink?.level) skins([[-w * 0.35, 0], [-w, l * 0.5], [w, l * 0.5], [w * 0.35, 0]], mat);
    else {
      skins([[-w * 0.35, 0], [-w, l * 0.34], [w, l * 0.34], [w * 0.35, 0]], mat);
      skins([[-w, l * 0.34], [-w * 0.78, l * 0.68], [w * 0.78, l * 0.68], [w, l * 0.34]], mat);
    }
    skins(sink?.level ? [[-w, l * 0.5], [0, l], [w, l * 0.5]] : [[-w * 0.78, l * 0.68], [0, l], [w * 0.78, l * 0.68]], tip);
  };

  // ================= heads =================
  /// A stand-in face for the preview; in the game the man's own head shows here.
  const standIn = () => {
    if (sink) return;
    loft([ring(HY - 2.7, 1.2, 1.2), ring(HY - 1.8, 1.9, 1.95), ring(HY - 0.2, 2.1, 2.12), ring(HY + 0.9, 2.0, 2.0)], 'skin', { capA: 'skin', capB: 'skin' });
    for (const x of [-0.75, 0.75]) { box([x, HY + 0.05, 2.08], [0.3, 0.17, 0.12], 'black'); box([x, HY + 0.45, 2.12], [0.6, 0.14, 0.14], 'leatherdk'); }
    box([0, HY - 0.6, 2.15], [0.25, 0.45, 0.2], 'skin');
    box([0, HY - 1.4, 2.0], [0.55, 0.12, 0.12], 'leatherdk');
  };
  const cap = (mat, low = 0.7, r = 1) => loft([[low, 2.5], [1.5, 2.45], [2.5, 2.05], [3.15, 1.2], [3.4, 0.3]].map(([y, w]) => ring(HY + y, w * r, w * r)), mat, { capB: mat });
  const nape = (mat, low = -2.4) => loft([arc(HY + low, 2.6, 70, 290, 10), arc(HY - 0.5, 2.45, 70, 290, 10), arc(HY + 0.9, 2.48, 70, 290, 10)], mat, { closed: false });
  const band = (mat, y = 0.75, r = 2.58) => loft([ring(HY + y, r, r), ring(HY + y + 0.55, r, r)], mat);
  /// A hawk's hooked beak jutting from the brow.
  const beak = (lift, mat = 'steel', trim = 'steeldk') => {
    const sect = ([z, w, h, y]) => [[-w, y, z], [-w * 0.5, y + h, z], [w * 0.5, y + h, z], [w, y, z], [0, y - h * 0.55, z]].map(p => [p[0], p[1] + HY + lift, p[2]]);
    loft([[2.0, 1.5, 0.95, 0.9], [3.2, 1.05, 0.8, 0.75], [4.2, 0.6, 0.6, 0.3]].map(sect), mat, { capA: mat });
    loft([[4.2, 0.6, 0.6, 0.3], [4.65, 0.34, 0.4, -0.35], [4.55, 0.06, 0.1, -1.2]].map(sect), trim, { capB: trim });
  };
  /// Wings swept back from the temples.
  const earWings = (n, long, mat = 'plume', tip = 'slate') => mirrored(s => {
    for (let k = 0; k < n; k++) feather([s * (2.55 + k * 0.1), HY + 0.3 + k * 0.45, 0.9 - k * 0.2], [s * (0.18 + 0.08 * k), 0.25 + 0.38 * k, -1], long - k * 0.5, 0.78, mat, tip, [s, 0.1, 0.1]);
  });

  // ================= bodies =================
  const CHEST = [[14.3, 2.85, 2.00], [16.0, 2.90, 2.10], [17.5, 3.12, 2.28], [19.1, 3.40, 2.38], [20.9, 3.50, 2.10], [22.3, 2.30, 1.55]];
  const chest = (mat, g = 0, from = 0, to = CHEST.length) => loft(CHEST.slice(from, to).map(([y, x, z]) => ring(y, x + g, z + g)), mat, { capB: mat });
  const skirt = (mat, low, flare = 1) => loft([[14.4, 2.85, 2.0], [12.2, 3.5 * flare, 2.5 * flare], [low, 3.9 * flare, 2.8 * flare]].map(([y, x, z]) => ring(y, x, z)), mat);
  const belt = (mat = 'leatherdk', buckle = 'steel') => {
    const was = into('belt');
    loft([ring(13.7, 3.08, 2.22), ring(13.9, 3.24, 2.38), ring(15.1, 3.24, 2.38), ring(15.3, 3.08, 2.22)], mat);
    box([0, 14.5, 2.45], [0.65, 0.55, 0.18], buckle);
    into(was);
  };
  const strap = (s, mat, g = 0.3, wide = 0.45) => {
    const at = dy => ring(0, 3.2 + g, 2.3 + g).map(p => [p[0], 18.0 + s * p[0] * 0.6 + dy, p[2]]);
    loft([at(-wide), at(wide)], mat);
  };
  const flap = (s, mat, hem, low, w = 1.7) => {
    const rows = [[14.2, w, 2.65], [11.6, w * 1.08, 3.05], [low + 0.9, w * 0.95, 3.25], [low, w * 0.8, 3.3]];
    cloth(rows.map(([y, wide, z]) => [-1, -0.34, 0.34, 1].map(u => [u * wide, y, s * (z - u * u * 0.3)])), i => i === 2 ? hem : mat, [0, 0, s], 0.12, 'navy');
  };
  /// The falconer's lure: a leather pad with two wings, swinging from the belt.
  const lure = x => {
    const was = into('belt');
    tube([[x, 13.9, 2.0], [x * 1.15, 12.2, 3.0], [x * 1.2, 10.8, 3.3]], [0.15, 0.15, 0.15], 'leatherdk', 5);
    box([x * 1.2, 10.1, 3.35], [0.55, 0.75, 0.35], 'leather');
    for (const s of [-1, 1]) feather([x * 1.2 + s * 0.35, 10.5, 3.45], [s * 0.55, -1, 0.05], 3.0, 0.65, 'barred', 'slate');
    into(was);
  };
  /// A case of arrows on the left hip, flights up.
  const quiver = (mat, trim, flight = 'plume') => {
    const was = into('belt');
    const a = [3.7, 15.2, -1.0], b = [4.9, 8.0, -3.6];
    limb(a, b, [[0, 1.15], [1, 0.85]], mat, 8, { capA: 'leatherdk', capB: mat });
    for (const t of [0.04, 0.5, 0.94]) limb(a, b, [[t, 1.28 - t * 0.3], [t + 0.07, 1.26 - t * 0.3]], trim);
    for (const [x, z] of [[-0.5, 0.2], [0.35, -0.4], [0.2, 0.55], [-0.2, -0.55]]) {
      const top = add(a, [x - 0.4, 2.2, z + 0.9]);
      tube([add(a, [x, 0, z]), top], [0.13, 0.13], 'wood', 4);
      feather(add(a, [x - 0.2, 0.9, z + 0.45]), sub(top, a), 2.0, 0.42, flight, 'slate', [1, 0, 0.3]);
    }
    into(was);
  };
  /// Rows of feather-cut scales right round him.
  const scales = (rows, mats) => rows.forEach(([y, rx, rz, l, n], i) => {
    for (let k = 0; k < n; k++) {
      const a = (k + (i % 2) * 0.5) * 2 * Math.PI / n, out = norm([Math.sin(a) / rx, 0, Math.cos(a) / rz]);
      const p = [Math.sin(a) * (rx + 0.22), y, Math.cos(a) * (rz + 0.22)];
      const m = mats[(k + i) % mats.length];
      feather(p, [out[0] * 0.2, -1, out[2] * 0.2], l, 0.82, m, m === 'steel' ? 'steeldk' : m, out, 0.12);
    }
  });
  /// Long feathers hung from the belt in place of tassets.
  const tails = (mats, l, n = 12) => {
    for (let k = 0; k < n; k++) {
      const a = (k + 0.5) * 2 * Math.PI / n, out = [Math.sin(a), 0, Math.cos(a)];
      const m = mats[k % mats.length];
      feather([out[0] * 3.35, 14.2, out[2] * 2.6], [out[0] * 0.32, -1, out[2] * 0.32], l * (k % 2 ? 0.86 : 1), 1.0, m, 'steeldk', out, 0.14);
    }
  };
  /// The two wings off his back, rising a little over his helm: a silver spar each, hung with feathers.
  const wings = (mat, tip, { n = 8, wide = 1, high = 0, spar = 'steel' } = {}) => {
    const was = into('collar');
    mirrored(s => {
      const p0 = [s * 1.2, 17.5, -2.7], p1 = [s * 2.1 * wide, 30.2 + high, -5.6], p2 = [s * 7.0 * wide, 33.0 + high, -4.7];
      const at = t => add(add(mul(p0, (1 - t) ** 2), mul(p1, 2 * t * (1 - t))), mul(p2, t * t));
      const pts = Array.from({ length: 9 }, (_, k) => at(k / 8));
      tube(pts, pts.map((_, k) => 0.52 - k * 0.047), spar, 6, { capA: spar, capB: spar });
      for (let k = 0; k < n; k++) {
        const t = 0.3 + 0.7 * k / (n - 1), p = add(at(t), [0, 0, -0.15 - k * 0.07]);
        feather(p, [s * (0.3 + 0.55 * t), -1 + 0.85 * t * t, -0.18], 4.4 + 2.8 * t, 0.86, mat, tip, [0, 0, -1]);
        if (k % 2 === 0) feather(add(p, [0, 0.1, -0.35]), [s * (0.3 + 0.55 * t), -1 + 0.85 * t * t, -0.2], 2.4 + 1.0 * t, 0.72, 'barred', 'barred', [0, 0, -1]);
      }
      feather(p2, [s * 1, 0.55, 0], 4.3, 0.74, mat, tip, [0, 0, -1]);
    });
    plate([[-1.8, 18.0], [0, 20.8], [1.8, 18.0], [0, 15.8]], (u, v, t) => [u, v, -2.75 + t], 0.35, spar, 'steeldk');
    into(was);
  };

  // ---------- flourishes: what makes a man read from far off ----------
  /// A pale wing spread across his breast.
  const chevron = (mat = 'plume', alt = 'barred', z = 2.8) => mirrored(s => {
    for (let k = 0; k < 4; k++) feather([s * 0.2, 19.6 - k * 0.75, z + k * 0.03], [s, 0.75 - k * 0.2, -0.26], 4.6 - k * 0.6, 0.55, k % 2 ? alt : mat, 'slate', [0, 0, 1], 0.14);
  });
  /// Shoulders flared like half-opened wings, well past his own.
  const mantle = (mat, tip, alt = mat) => {
    const was = into('collar');
    mirrored(s => {
      // broad faces to the front, each course drooping further: a folded wing, not a row of spikes
      for (let k = 0; k < 4; k++) feather([s * (2.0 + k * 0.12), 23.2 - k * 0.45, 1.5 - k * 0.75], [s * 0.85, -0.5 - k * 0.24, -0.1 - k * 0.1], 6.0 - k * 0.35, 1.25, k % 2 ? alt : mat, tip, [s * 0.4, 0.55, 0.75], 0.16);
      for (let k = 0; k < 3; k++) feather([s * 2.2, 23.5 - k * 0.1, 1.5 - k * 0.8], [s, -0.5, -0.1 - k * 0.1], 3.6, 0.95, alt, alt, [s * 0.35, 0.8, 0.55], 0.18);
    });
    into(was);
  };
  /// A hawk's crest: long feathers swept back off the crown.
  const crest = (mats, tip, long = 9.0) => mats.forEach((m, k) => {
    const u = k - (mats.length - 1) / 2;
    feather([u * 0.7, HY + 3.0 - Math.abs(u) * 0.3, 0.7], [u * 0.22, 0.85 - Math.abs(u) * 0.25, -1], long - Math.abs(u) * 1.6, 1.05, m, tip, [1, 0, 0], 0.16);
  });

  // ================= limbs =================
  const upper = (J, mat, r = 1) => { into('uarm'); limb(J.shoulder, J.elbow, [[-0.12, 0.6], [0.08, 1.45 * r], [0.45, 1.22 * r], [1.05, 1.0 * r]], mat, 8, { capA: mat, capB: mat }); };
  const fore = (J, mat, r = 1) => { into('farm'); limb(J.elbow, J.wrist, [[-0.06, 1.0 * r], [0.25, 1.1 * r], [1.0, 0.72 * r]], mat, 8, { capA: mat }); };
  const bracer = (J, mat, trim, from = 0.4) => {
    into('farm');
    limb(J.elbow, J.wrist, [[from, 1.18], [0.98, 0.88]], mat, 8, { capA: trim });
    for (const t of [from + 0.04, 0.85]) limb(J.elbow, J.wrist, [[t, 1.38 - t * 0.5], [t + 0.09, 1.36 - t * 0.5]], trim);
  };
  const fist = (J, glove) => {
    into('farm');
    const d = norm(sub(J.wrist, J.elbow)), h = add(J.wrist, mul(d, 0.72));
    const x = norm(cross([0, 1, 0], d)), y = norm(cross(d, x));
    box(h, [0.72, 0.8, 0.82], glove, x, y, d);
    box(add(h, add(mul(x, -J.side * 0.76), mul(y, 0.3))), [0.26, 0.34, 0.58], glove, x, y, d);
  };
  /// The falconer's glove, on the left arm: thick to the elbow, a wide flared cuff, a jess hanging from it.
  const gauntlet = (J, mat, trim) => {
    into('farm');
    limb(J.elbow, J.wrist, [[0.1, 1.9], [0.3, 1.45], [0.75, 1.15], [1.05, 1.02]], mat, 10, { capA: trim });
    limb(J.elbow, J.wrist, [[0.09, 2.02], [0.2, 1.88]], trim, 10);
    const p = mix(J.elbow, J.wrist, 0.8);
    tube([add(p, [0.9, -0.4, 0]), add(p, [1.2, -2.0, 0.1]), add(p, [1.1, -3.2, -0.2])], [0.16, 0.14, 0.1], trim, 4);
    fist(J, mat);
  };
  /// A shoulder of three overlapping feathers.
  const featherPad = (J, mats, long = 4.6) => {
    into('pad');
    const s = J.side;
    limb(J.shoulder, J.elbow, [[-0.32, 0.4], [-0.16, 1.55], [0.14, 1.75]], mats[0], 10, { capA: mats[0] });
    [-1.15, 1.15, 0].forEach((z, k) => feather(add(J.shoulder, [s * (1.15 + (k === 2 ? 0.45 : 0)), 1.25, z]), [s * 0.5, -1, z * 0.18], long + (k === 2 ? 0.8 : 0), 1.15, mats[k % mats.length], 'steeldk', [s, 0.5, 0], 0.18));
    feather(add(J.shoulder, [s * 0.9, 1.5, -0.4]), [s * 1, 0.55, -0.5], 3.6, 0.7, 'steel', 'steeldk', [0, 0.3, 1], 0.16);
  };
  const thigh = (J, mat, r = 1) => { into('thigh'); limb(J.hip, J.knee, [[-0.05, 1.5 * r], [0.22, 1.7 * r], [0.66, 1.35 * r], [1.04, 1.12 * r]], mat, 8, { capA: mat, capB: mat }); };
  const shin = (J, mat) => { into('shin'); limb(J.knee, J.ankle, [[-0.04, 1.14], [0.26, 1.26], [0.78, 0.92], [1.12, 0.92]], mat, 8, { capA: mat }); };
  const boot = (J, mat, sole = 'leatherdk') => {
    into('shin');
    const [x, ay, z] = J.ankle, g = ay - 1.7;
    const shoe = [[-1.3, 0.85, 1.9], [-0.65, 1.15, 2.4], [0.5, 1.22, 1.9], [1.75, 1.05, 1.3], [3.0, 0.35, 0.8]];
    const section = ([dz, w, h]) => [[x - w, g + 0.3, z + dz], [x + w, g + 0.3, z + dz], [x + w * 0.9, g + h * 0.7, z + dz], [x + w * 0.5, g + h, z + dz], [x - w * 0.5, g + h, z + dz], [x - w * 0.9, g + h * 0.7, z + dz]];
    loft(shoe.map(section), mat, { capA: mat, capB: mat });
    const under = ([dz, w]) => [[x - w - 0.1, g, z + dz], [x + w + 0.1, g, z + dz], [x + w + 0.1, g + 0.35, z + dz], [x - w - 0.1, g + 0.35, z + dz]];
    loft(shoe.map(under), sole, { capA: sole, capB: sole });
  };
  const tall = (J, mat, cuff) => {
    into('shin');
    limb(J.knee, J.ankle, [[0.14, 1.5], [0.35, 1.4], [0.8, 1.1], [1.08, 1.05]], mat);
    limb(J.knee, J.ankle, [[0.1, 1.68], [0.22, 1.62]], cuff);
  };
  const kneeCop = (J, mat) => {
    into('shin');
    limb(add(J.knee, [0, 0, 0.3]), add(J.knee, [0, 0, 1.75]), [[0, 1.3], [0.6, 1.0], [1, 0.15]], mat, 8, { capB: mat });
    const s = J.side;
    for (const [dy, dz, l] of [[0.9, -0.2, 3.2], [0.0, -0.1, 2.6]]) feather(add(J.knee, [s * 1.35, dy, 0.8 + dz]), [s * 0.15, 0.45, -1], l, 0.6, mat, 'steeldk', [s, 0, 0]);
  };

  // ================= weapons =================
  /// A weapon's own measures: held in `grip`, its haft running `along`, its edge towards `belly`.
  const held = (grip, along, belly) => {
    const edge = norm(sub(belly, mul(along, dot(belly, along))));
    const flat = norm(cross(along, edge));
    const at = (s, e = 0, t = 0) => add(grip, add(mul(along, s), add(mul(edge, e), mul(flat, t))));
    const onBlade = (u, v, t) => at(v, u, t); // u out along the edge, v along the haft
    const haft = (from, top, { wrap = 'leatherdk', butt = 'steeldk', r = 0.38, grips = [-1.1] } = {}) => {
      limb(at(from), at(top), [[0, r], [1, r]], 'wood', 8, { capA: butt, capB: butt });
      limb(at(from - 0.5), at(from + 0.5), [[0, r * 0.5], [0.5, r * 1.6], [1, r * 1.05]], butt, 8, { capA: butt });
      for (const s of grips) limb(at(s), at(s + 2.2), [[0, r + 0.14], [1, r + 0.14]], wrap, 8);
    };
    const head = (outline, mat = 'steel', rim = 'steeldk', half = 0.26) => plate(outline, onBlade, half, mat, rim);
    const line = (pts, r, mat, t = 0) => tube(pts.map(p => onBlade(p[0], p[1], t)), pts.map(() => r), mat, 5);
    return { edge, flat, along, at, onBlade, haft, head, line, grip: { at: grip, x: mul(flat, -1), y: along, z: edge, lift: 0 } };
  };
  const palm = add(R.wrist, mul(norm(sub(R.wrist, R.elbow)), 0.72));

  // ===================================================== Eyas Rider: leather cap with one feather, plain tunic, short spear
  const spear = held(palm, norm([-0.1, 1, 0.12]), [-1, -0.1, 0.1]);
  const point = (v, len, w) => {
    limb(spear.at(v - 1.2), spear.at(v + 0.4), [[0, 0.56], [1, 0.44]], 'steeldk', 8);
    spear.head([[-0.42, v], [-w, v + len * 0.38], [0, v + len], [w, v + len * 0.38], [0.42, v]]);
    spear.line([[0, v], [0, v + len * 0.85]], 0.14, 'steeldk', 0.26);
  };
  const tied = (v, mat, tip, n = 2) => {
    limb(spear.at(v - 0.35), spear.at(v + 0.35), [[0, 0.6], [1, 0.6]], 'leather', 8);
    for (let k = 0; k < n; k++) feather(spear.at(v - 0.2, 0.4 + k * 0.2), add(mul(spear.edge, 0.55 + k * 0.45), mul(spear.along, -1)), 4.8 - k * 0.9, 0.75, mat, tip, spear.flat);
  };
  const eyas = {
    helm: {
      a: () => { standIn(); cap('leather'); nape('leather'); band('plume'); crest(['barred'], 'slate', 8.4); },
      b: () => {
        standIn(); cap('leatherdk', 0.8); band('blue', 0.8);
        mirrored(s => plate([[1.3, 0.9], [-1.4, 0.9], [-1.0, -1.7], [0.2, -2.5]], (z, y, t) => [s * 2.5 + t, HY + y, z], 0.15, 'leather', 'leatherdk'));
        nape('leather', -1.6);
        crest(['plume'], 'slate', 8.0);
      },
      c: () => {
        standIn(); cap('blue', 0.9, 1.05);
        loft([arc(HY - 3.2, 3.05, 55, 305, 12), arc(HY - 1.0, 2.75, 48, 312, 12), arc(HY + 1.0, 2.68, 40, 320, 12)], 'blue', { closed: false });
        loft([arc(HY - 3.25, 3.12, 55, 305, 12), arc(HY - 2.75, 3.06, 55, 305, 12)], 'navy', { closed: false });
        tube([[0, HY + 2.6, -1.6], [0, HY + 2.0, -3.3], [0, HY + 0.4, -4.2]], [1.2, 0.7, 0.1], 'blue', 7);
        feather([-2.55, HY + 1.2, 0.2], [-0.25, 0.85, -0.6], 7.6, 0.95, 'plume', 'slate', [1, 0, -0.2]);
      },
    },
    torso: {
      a: () => { chest('blue'); skirt('blue', 10.0); loft([ring(10.45, 3.9, 2.84), ring(9.95, 3.94, 2.86)], 'plume'); strap(1, 'plume', 0.28, 0.55); belt('leather'); lure(-1.9); },
      b: () => {
        chest('blue'); skirt('blue', 10.0); chest('leather', 0.2, 0, 5);
        for (const y of [16.2, 17.8, 19.4]) box([0, y, 2.75], [0.55, 0.18, 0.16], 'plume');
        loft([ring(14.0, 3.15, 2.3), ring(11.4, 3.85, 2.8)], 'leather');
        belt(); lure(1.9);
      },
      c: () => {
        chest('blue'); skirt('blue', 10.2);
        loft([ring(22.7, 2.2, 1.75), ring(21.3, 3.85, 2.6), ring(19.8, 3.75, 2.75)], 'leather');
        for (let k = 0; k < 14; k++) { const a = k * Math.PI / 7, o = [Math.sin(a), 0, Math.cos(a)]; feather([o[0] * 3.85, 20.2, o[2] * 2.85], [o[0] * 0.2, -1, o[2] * 0.2], 1.9, 0.62, 'barred', 'slate', o); }
        flap(1, 'blue', 'plume', 8.0); belt(); lure(-1.9);
      },
    },
    arms: {
      a: J => { upper(J, 'linen'); fore(J, 'linen'); if (J.side > 0) gauntlet(J, 'leather', 'leatherdk'); else { bracer(J, 'leather', 'leatherdk', 0.5); fist(J, 'skin'); } },
      b: J => { upper(J, 'blue'); into('uarm'); limb(J.shoulder, J.elbow, [[0.72, 1.35], [0.9, 1.32]], 'navy'); fore(J, 'linen'); if (J.side > 0) gauntlet(J, 'leatherdk', 'leather'); else { bracer(J, 'leather', 'leatherdk', 0.35); fist(J, 'leather'); } },
      c: J => { upper(J, 'linen', 1.05); into('uarm'); limb(J.shoulder, J.elbow, [[0.8, 1.5], [1.0, 1.45]], 'linen'); fore(J, 'skin', 0.95); if (J.side > 0) gauntlet(J, 'leather', 'blue'); else { bracer(J, 'leatherdk', 'leather', 0.58); fist(J, 'skin'); } },
    },
    legs: {
      a: J => { thigh(J, 'navy'); shin(J, 'leather'); tall(J, 'leather', 'leatherdk'); boot(J, 'leather'); },
      b: J => { thigh(J, 'russet'); shin(J, 'linen'); for (const t of [0.3, 0.5, 0.7, 0.88]) limb(J.knee, J.ankle, [[t, 1.5 - t * 0.55], [t + 0.1, 1.46 - t * 0.55]], 'leather'); boot(J, 'leatherdk'); },
      c: J => { thigh(J, 'leatherdk'); shin(J, 'leatherdk'); tall(J, 'leatherdk', 'blue'); boot(J, 'leatherdk'); },
    },
    weapon: {
      a: () => { spear.haft(-10.0, 13.4); point(13.4, 5.2, 1.2); tied(11.8, 'barred', 'slate', 1); },
      b: () => { spear.haft(-10.0, 13.0, { wrap: 'leather' }); point(13.0, 6.0, 0.95); tied(11.4, 'plume', 'slate', 3); },
      c: () => {
        spear.haft(-10.0, 13.4, { wrap: 'blue' }); point(13.4, 4.8, 1.0);
        spear.head([[0.35, 12.6], [2.0, 13.2], [2.7, 11.6], [2.4, 10.2], [1.8, 11.6], [0.35, 11.2]], 'steeldk');
        cloth([[spear.at(10.2, 0.4), spear.at(9.8, 3.0), spear.at(8.6, 5.2)], [spear.at(8.6, 0.4), spear.at(8.4, 2.4), spear.at(7.9, 4.6)]], 'blue', spear.flat, 0.12);
      },
    },
  };

  // ===================================================== Stormwing: silver feathered plate, two wings, the great wing blade
  const blade = held(palm, norm([-0.55, 1, 0.3]), [-1, -0.55, 0]);
  /// A wing blade: a pole ending in a long curved blade, bright along its outer edge, steel feathers swept off its back.
  const wingBlade = (outline, edge, ridge, quills) => {
    blade.haft(-8.5, 15.0, { r: 0.46, wrap: 'blue', grips: [-1.2, 5.0] });
    limb(blade.at(12.6), blade.at(15.8), [[0, 0.6], [0.6, 0.85], [1, 0.7]], 'steeldk', 8, { capB: 'steeldk' });
    blade.head(outline, 'steel', 'steeldk', 0.26);
    blade.line(edge, 0.27, 'plume');
    mirrored(s => blade.line(ridge, 0.17, 'steeldk', s * 0.3));
    for (const [u, v, l] of quills) feather(blade.at(v, u), add(blade.edge, mul(blade.along, -0.75)), l, 0.62, 'slate', 'plume', blade.flat, 0.18);
    for (const s of [12.4, 15.6]) limb(blade.at(s), blade.at(s + 0.6), [[0, 1.0], [1, 1.0]], 'blue', 8);
    feather(blade.at(12.2, -0.4), add(mul(blade.edge, -0.6), mul(blade.along, -1)), 4.6, 0.7, 'plume', 'slate', blade.flat);
  };
  const featherHead = {
    helm: {
      // the closed helm: a hawk's beak for a visor
      a: () => {
        cap('steel'); loft([ring(HY - 2.7, 2.1, 2.1), ring(HY - 1.7, 2.45, 2.5), ring(HY + 0.7, 2.52, 2.55)], 'steel', { capA: 'steeldk' });
        beak(-0.1);
        mirrored(s => box([s * 1.25, HY + 0.2, 2.5], [0.7, 0.16, 0.2], 'black', norm([1, s * 0.25, -s * 0.5])));
        band('blue', 0.95, 2.6); earWings(3, 6.2);
        feather([0, HY + 3.1, 0.4], [0, 0.6, -1], 6.0, 0.9, 'blue', 'navy', [1, 0, 0]);
      },
      // open faced, the beak over his brow, three long plumes
      b: () => {
        standIn(); cap('steel', 0.9); nape('steel', -2.8); beak(0.65); band('steeldk', 0.85);
        mirrored(s => plate([[1.9, 0.8], [0.2, 0.8], [-0.1, -1.4], [1.2, -2.3], [2.2, -1.0]], (z, y, t) => [s * 2.55 + t, HY + y, z], 0.16, 'steel', 'steeldk'));
        for (const [x, up, l] of [[-0.7, 0.9, 7.0], [0, 1.25, 8.4], [0.7, 0.9, 7.0]]) feather([x, HY + 2.9, -0.6], [x * 0.35, up, -1], l, 0.85, 'plume', 'blue', [1, 0, 0]);
        earWings(2, 4.6);
      },
      // a fan of feathers brow to nape
      c: () => {
        cap('steel'); loft([ring(HY - 2.5, 2.2, 2.2), ring(HY + 0.7, 2.52, 2.52)], 'steeldk');
        beak(0.1, 'steel', 'steeldk');
        mirrored(s => box([s * 1.2, HY + 0.25, 2.55], [0.65, 0.15, 0.18], 'black'));
        box([0, HY - 1.1, 2.55], [0.14, 0.8, 0.12], 'black');
        for (let k = 0; k < 8; k++) { const a = (55 + k * 17) * Math.PI / 180; feather([0, HY + 0.9 + Math.sin(a) * 2.2, Math.cos(a) * 2.2], [0, Math.sin(a) + 0.15, Math.cos(a) - 0.65], 3.8 + (k < 5 ? k * 0.2 : 0.8), 0.7, k % 2 ? 'plume' : 'blue', 'slate', [1, 0, 0]); }
        earWings(2, 5.0, 'plume', 'plume');
      },
    },
  };
  const stormwing = {
    helm: featherHead.helm,
    torso: {
      a: () => {
        chest('steel'); scales([[20.2, 3.5, 2.3, 2.6, 14], [18.4, 3.25, 2.35, 2.5, 14], [16.6, 3.0, 2.2, 2.4, 14]], ['steel']);
        skirt('mail', 10.6); tails(['steel', 'blue'], 6.4); flap(1, 'blue', 'plume', 6.8, 2.0); belt('leatherdk', 'plume'); quiver('blue', 'steel');
        wings('plume', 'slate');
      },
      b: () => {
        chest('steel'); skirt('mail', 10.2); strap(-1, 'blue', 0.34, 0.7);
        mirrored(s => { for (let k = 0; k < 4; k++) feather([s * 0.35, 19.0 - k * 0.55, 2.75 + k * 0.04], [s * 1, 0.7 - k * 0.28, -0.22 - k * 0.03], 4.2 - k * 0.45, 0.55, k % 2 ? 'steel' : 'plume', 'steeldk', [0, 0, 1], 0.14); });
        box([0, 18.4, 2.95], [0.5, 1.2, 0.25], 'steeldk');
        loft([ring(22.9, 2.1, 1.7), ring(21.6, 3.5, 2.45)], 'steel');
        tails(['blue', 'blue', 'steel'], 7.0); flap(1, 'blue', 'plume', 6.4, 1.8); belt(); quiver('leatherdk', 'steel');
        wings('plume', 'blue', { n: 7, wide: 0.9, high: 0.8 });
      },
      c: () => {
        chest('mail'); scales([[19.6, 3.45, 2.4, 3.0, 12], [17.2, 3.1, 2.25, 2.9, 12], [14.9, 2.95, 2.15, 3.0, 12]], ['steel', 'steel', 'steeldk']);
        skirt('navy', 10.0); tails(['steel'], 5.0, 14); flap(1, 'blue', 'slate', 6.6, 2.0);
        for (let k = 0; k < 16; k++) { const a = k * Math.PI / 8, o = [Math.sin(a), 0, Math.cos(a)]; feather([o[0] * 2.6, 23.0, o[2] * 2.0], [o[0] * 0.85, -0.65, o[2] * 0.7], 3.4, 0.75, 'plume', 'slate', add(o, [0, 1.2, 0]), 0.14); }
        belt('leather', 'steel'); quiver('blue', 'plume');
        wings('barred', 'slate', { n: 9, wide: 1.08, high: -0.5 });
      },
    },
    arms: {
      a: J => { upper(J, 'mail'); featherPad(J, ['steel']); fore(J, 'steel'); if (J.side > 0) gauntlet(J, 'steel', 'blue'); else { bracer(J, 'steel', 'steeldk', 0.18); fist(J, 'steel'); } },
      b: J => { upper(J, 'blue'); featherPad(J, ['steel', 'plume', 'steel'], 4.2); fore(J, 'steel'); if (J.side > 0) gauntlet(J, 'leatherdk', 'steel'); else { bracer(J, 'steel', 'blue', 0.2); fist(J, 'steel'); } },
      c: J => {
        upper(J, 'mail', 1.05); featherPad(J, ['steel', 'steeldk', 'steel'], 5.2);
        for (let k = 0; k < 3; k++) { const p = mix(J.shoulder, J.elbow, 0.45 + k * 0.22); into('uarm'); feather(add(p, [J.side * 1.25, 0.8, 0]), [J.side * 0.15, -1, -0.35], 2.8, 0.7, 'plume', 'slate', [J.side, 0, 0]); }
        fore(J, 'steeldk'); if (J.side > 0) gauntlet(J, 'steel', 'steeldk'); else { bracer(J, 'steel', 'steeldk', 0.25); fist(J, 'steeldk'); }
      },
    },
    legs: {
      a: J => { thigh(J, 'mail'); shin(J, 'steel'); kneeCop(J, 'steel'); boot(J, 'steel', 'steeldk'); },
      b: J => { thigh(J, 'navy'); shin(J, 'steel'); tall(J, 'steel', 'blue'); kneeCop(J, 'steel'); boot(J, 'steel', 'steeldk'); },
      c: J => { thigh(J, 'mail'); shin(J, 'mail'); tall(J, 'steeldk', 'steel'); kneeCop(J, 'steel'); boot(J, 'steeldk'); },
    },
    weapon: {
      // the long sweep
      a: () => wingBlade(
        [[-0.7, 15.4], [-1.9, 20.0], [-1.8, 25.0], [-0.2, 29.6], [2.8, 33.0], [7.4, 35.0], [4.2, 31.4], [2.4, 27.6], [1.7, 23.0], [1.5, 18.6], [0.7, 15.4]],
        [[-0.7, 15.4], [-1.9, 20.0], [-1.8, 25.0], [-0.2, 29.6], [2.8, 33.0], [7.4, 35.0]],
        [[0, 15.8], [-0.2, 22.0], [0.6, 27.0], [3.0, 31.4]],
        [[1.2, 18.4, 4.6], [1.3, 21.6, 3.8], [1.4, 24.8, 3.0]]),
      // a hooked sweep that splits at the tip like pinions
      b: () => wingBlade(
        [[-0.7, 15.4], [-2.2, 20.4], [-2.4, 26.0], [-1.0, 31.0], [1.6, 35.4], [2.2, 31.4], [4.6, 33.8], [4.0, 29.4], [6.8, 30.6], [3.4, 26.0], [1.9, 21.0], [0.7, 15.4]],
        [[-0.7, 15.4], [-2.2, 20.4], [-2.4, 26.0], [-1.0, 31.0], [1.6, 35.4]],
        [[0, 15.8], [-0.4, 23.0], [0.2, 28.0], [1.4, 31.4]],
        [[1.4, 18.6, 4.4], [1.8, 21.8, 3.6]]),
      // broad and heavy, a hook behind to catch what it passes
      c: () => {
        wingBlade(
          [[-0.7, 15.4], [-2.6, 20.0], [-3.0, 25.0], [-1.4, 29.4], [2.0, 32.4], [6.6, 33.0], [3.8, 29.0], [2.2, 24.4], [2.0, 19.0], [0.7, 15.4]],
          [[-0.7, 15.4], [-2.6, 20.0], [-3.0, 25.0], [-1.4, 29.4], [2.0, 32.4], [6.6, 33.0]],
          [[0, 15.8], [-0.6, 22.0], [0.2, 27.0], [3.0, 30.4]],
          [[1.7, 19.4, 4.2], [1.9, 22.8, 3.4]]);
        blade.head([[-0.9, 17.6], [-3.4, 18.4], [-5.2, 16.6], [-5.4, 13.8], [-3.8, 15.8], [-1.0, 15.2]], 'steel', 'steeldk', 0.22);
      },
    },
  };

  // ================= the horse: lean, deep in the chest, long in the neck; a noble's wears wings =================
  /// style: 'plain' (tassels only), 'light' (a silver face and breast), 'full' (wings everywhere).
  /// dress: a long cloth in the colour with a hem of feathers, and a plume of the named stuff between the ears.
  /// Tagged for the game (export_eyrie_kits.js, which keeps the same NECK, POLL and MUZZLE): `hbody`, `hneck` and `hhead`
  /// become its horse's parts; the legs, tail (`hleg`) and reins (`hrein`) are the game's own.
  const mount = (style, coat = 'dun', hair = 'mane', dress = null) => {
    const LV = sink?.level ?? 0;
    const was = into('hbody');
    const tagged = (t, build) => { const back = into(t); build(); into(back); };
    const lerp = (a, b, t) => a + (b - a) * t;
    const rad = d => d * Math.PI / 180;

    // ---------- frames: the body along z, the neck along its bone, the head from the poll ----------
    const NECK = [20.2, 8.6], POLL = [31.6, 15.4], MUZZLE = [25.8, 22.0]; // (y, z)
    const dirOf = (a, b) => { const l = Math.hypot(b[0] - a[0], b[1] - a[1]); return [(b[0] - a[0]) / l, (b[1] - a[1]) / l]; };
    /// A frame in the y-z plane: `s` along `d` from `at`, `v` up from that line (the side that is the top), `x` out.
    const frame = (at, d) => { const up = [d[1], -d[0]]; return { d, up, pt: (s, v = 0, x = 0) => [x, at[0] + d[0] * s + up[0] * v, at[1] + d[1] * s + up[1] * v] }; };
    const BF = frame([0, 0], [0, 1]), NK = frame(NECK, dirOf(NECK, POLL)), HD = frame(POLL, dirOf(POLL, MUZZLE));
    /// A solid along a frame: stations [s, up, down, half width, mid], every ring two half ellipses meeting at its widest.
    const solid = (fr, stations, mat, { n = 12, ...o } = {}) => loft(stations.map(([s, up, down, w, mid = 0]) => Array.from({ length: n }, (_, k) => {
      const a = (k + 0.5) * 2 * Math.PI / n, c = Math.cos(a);
      return fr.pt(s, mid + (c > 0 ? up : down) * c, w * Math.sin(a));
    })), mat, o);
    /// The stations' numbers at `s`, blended.
    const between = (stations, s) => {
      let i = stations.findIndex(r => r[0] >= s);
      i = i < 0 ? stations.length - 1 : Math.max(i, 1);
      const a = stations[i - 1], b = stations[i], t = Math.max(0, Math.min(1, (s - a[0]) / (b[0] - a[0])));
      return a.map((v, k) => lerp(v, b[k], t));
    };
    /// A point on a solid at `s`, `deg` degrees round from its top (negative: the other side), standing `g` off it.
    const onSolid = (fr, stations, s, deg, g = 0) => {
      const [, up, down, w, mid = 0] = between(stations, s), a = rad(deg), c = Math.cos(a);
      return fr.pt(s, mid + ((c > 0 ? up : down) + g) * c, (w + g) * Math.sin(a));
    };

    // ---------- the body: [z, top, bottom, half width], widest a little above the middle ----------
    const SPINE = [
      [-13.9, 22.6, 18.2, 1.2], [-12.6, 23.6, 15.8, 3.2], [-10.0, 24.4, 14.6, 4.5], [-6.5, 24.2, 15.3, 4.4], [-2.5, 23.7, 14.0, 4.2],
      [1.5, 23.5, 12.8, 4.2], [5.0, 24.2, 12.4, 4.1], [7.5, 25.2, 12.6, 3.7], [9.8, 24.4, 13.4, 3.2], [11.6, 22.4, 14.6, 2.4], [12.4, 20.8, 16.0, 1.4],
    ].map(([z, top, bot, w]) => { const c = bot + 0.56 * (top - bot); return [z, top - c, c - bot, w, c]; });
    const onBody = (z, deg, g = 0) => onSolid(BF, SPINE, z, deg, g);
    /// A band over the body between the given z, from one angle round to another.
    const sling = (zs, from, to, g, mat) => loft(zs.map(z => Array.from({ length: 13 }, (_, k) => onBody(z, lerp(from, to, k / 12), g))), mat, { closed: false });
    solid(BF, SPINE, coat, { n: 14, capA: coat, capB: coat });
    if (LV < 2) mirrored(s => {
      // the muscle that stands out of the barrel: the haunch behind, the shoulder in front
      limb([s * 2.7, 21.0, -10.0], [s * 2.7, 14.0, -11.4], [[0, 1.5], [0.25, 2.5], [0.7, 2.2], [1, 1.3]], coat, 8, { capB: coat });
      limb([s * 2.5, 21.5, 8.4], [s * 2.5, 13.4, 9.4], [[0, 1.3], [0.3, 2.0], [0.75, 1.7], [1, 1.1]], coat, 8, { capB: coat });
    });

    // ---------- the neck: arched at the crest, slender at the throat ----------
    const NECKS = [[-1.6, 4.7, 5.0, 3.0], [1.4, 4.5, 4.2, 2.7], [4.6, 4.1, 3.1, 2.1], [8.0, 3.4, 2.5, 1.65], [11.0, 2.8, 2.1, 1.4], [13.4, 2.3, 1.8, 1.3]];
    tagged('hneck', () => solid(NK, NECKS, coat, { n: 12, capA: coat, capB: coat }));

    // ---------- the head: a deep jaw, a straight nose, a blunt muzzle ----------
    const HEADS = [[-0.9, 1.45, 2.0, 1.3], [0.6, 1.55, 2.9, 1.65], [2.4, 1.5, 2.5, 1.55], [4.4, 1.3, 1.7, 1.18], [6.2, 1.15, 1.25, 0.98], [7.8, 1.08, 1.05, 0.93], [8.8, 0.88, 0.82, 0.76]];
    const onHead = (s, deg, g = 0) => onSolid(HD, HEADS, s, deg, g);
    tagged('hhead', () => {
      solid(HD, HEADS, coat, { n: 10, capA: coat, capB: 'leatherdk' });
      mirrored(s => {
        const root = HD.pt(-0.4, 1.45, s * 0.72); // ears, pricked
        limb(root, add(root, [s * 0.4, 2.7, 0.8]), [[0, 0.62], [0.55, 0.5], [1, 0.05]], coat, 6, { capA: coat });
        box(HD.pt(2.3, 1.05, s * 1.46), [0.16, 0.2, 0.52], coat); // the brow over the eye
        box(HD.pt(2.3, 0.35, s * 1.55), [0.1, 0.3, 0.4], 'black');
        box(HD.pt(8.45, 0.15, s * 0.62), [0.14, 0.2, 0.24], 'black'); // a nostril
      });
      // the forelock
      for (const x of [-0.45, 0.45]) limb(HD.pt(0.1, 1.55, x), HD.pt(2.0, 0.9, x * 1.5), [[0, 0.5], [0.6, 0.42], [1, 0.05]], hair, 5, { capA: hair });
    });

    // ---------- the mane: strands draped over the crest, barred feathers tied in; an armoured horse wears a crest of feathers ----------
    into('hneck');
    const crest = s => NK.pt(s, between(NECKS, s)[1] * 0.92);
    if (style === 'full') {
      const n = [9, 6, 4][LV];
      for (let k = 0; k < n; k++) {
        const t = k / (n - 1);
        feather(crest(0.9 + t * 11.8), [(k % 2 ? 1 : -1) * 0.32, 0.8, -0.55 - 0.25 * t], lerp(6.6, 4.2, t), 0.78, hair, k % 3 === 0 ? 'blue' : 'slate', [1, 0, 0], 0.14);
      }
    } else {
      const strands = [12, 7, 4][LV];
      for (let k = 0; k < strands; k++) {
        const t = k / (strands - 1), base = crest(0.6 + (k + 0.5) * 12.4 / strands), side = k % 2 ? 1 : -1;
        const len = lerp(4.6, 3.0, t), r = lerp(0.85, 0.6, t);
        const mid = add(base, [side * 0.35, len * 0.5, -len * 0.32]), tip = add(mid, [side * 0.8, -len * 0.3, -len * 0.42]);
        tube([base, mid, tip], [r, r * 0.85, 0.06], hair, 5, { capA: hair });
      }
      if (LV < 2) for (const [s, side] of [[2.6, 1], [5.2, -1], [8.0, 1]]) feather(add(crest(s), [side * 0.5, -0.4, 0]), [side * 0.3, -0.3, -1], 4.4, 0.55, 'barred', 'slate', [1, 0, 0], 0.12);
    }

    // ---------- legs and tail: the game draws its own, these are here to look at ----------
    into('hleg');
    const oval = (z, cy, rx, ry, n = 14) => Array.from({ length: n }, (_, k) => { const a = (k + 0.5) * 2 * Math.PI / n; return [rx * Math.sin(a), cy + ry * Math.cos(a), z]; });
    const leg = (pts, radii) => { tube(pts, radii, coat, 8, { capA: coat }); };
    const hoof = p => loft([ring(p[1] - 1.5, 1.05, 1.2, 8, p[0], p[2] + 0.3), ring(p[1], 0.75, 0.85, 8, p[0], p[2])], 'black', { capA: 'black', capB: 'black' });
    leg([[-2.6, 19.0, 8.4], [-2.7, 14.0, 8.8], [-2.7, 9.2, 8.9], [-2.7, 8.0, 8.8], [-2.7, 2.8, 8.7], [-2.7, 1.4, 9.0]], [2.2, 1.35, 0.95, 0.7, 0.58, 0.72]); hoof([-2.7, 1.5, 9.0]);
    leg([[2.6, 19.0, 8.4], [2.7, 14.4, 10.6], [2.7, 10.8, 13.2], [2.7, 9.6, 13.4], [2.7, 5.6, 11.4], [2.7, 4.4, 11.0]], [2.2, 1.35, 0.95, 0.7, 0.58, 0.72]); hoof([2.7, 4.5, 11.0]);
    mirrored(s => {
      const z = s > 0 ? -0.8 : 0.8;
      leg([[s * 2.6, 21.0, -9.6], [s * 3.0, 16.0, -8.0 + z], [s * 2.8, 11.6, -10.6 + z], [s * 2.8, 9.4, -12.0 + z], [s * 2.7, 2.8, -10.8 + z], [s * 2.7, 1.4, -10.3 + z]], [3.2, 2.3, 1.15, 0.85, 0.6, 0.74]);
      hoof([s * 2.7, 1.5, -10.3 + z]);
    });
    tube([[0, 23.4, -13.0], [0, 23.0, -16.0], [0, 18.5, -17.8], [0, 12.0, -17.4], [0, 8.4, -18.6]], [0.9, 1.5, 1.9, 1.35, 0.15], hair, 8);

    // ---------- saddle cloth, saddle, girth ----------
    into('hbody');
    if (!dress) sling([-7.6, -3.0, 2.0, 5.2], -118, 118, 0.28, (i, j) => j === 0 || j >= 11 ? 'plume' : 'blue');
    else {
      sling([-11.4, -8.0, -4.0, 0.0, 3.4, 6.0], -120, 120, 0.42, (i, j) => j === 0 || j >= 11 ? 'plume' : j === 1 || j === 10 ? 'navy' : 'blue');
      mirrored(s => {
        for (let k = 0; k < 14; k++) {
          const z = -11.4 + k * 17.4 / 13, p = onBody(z, s * 120, 0.5);
          feather([p[0], p[1] + 0.35, z], [s * 0.1, -1, -0.1], k % 2 ? 3.4 : 4.2, 0.95, k % 2 ? 'blue' : 'plume', k % 2 ? 'navy' : 'slate', [s, 0, 0], 0.12);
        }
      });
      // an armoured face carries its own plume
      if (style === 'plain') tagged('hhead', () => { for (let k = 0; k < 3; k++) feather(HD.pt(0.2 - k * 0.3, 1.6), [0, 1 - k * 0.3, -0.3 - k * 0.4], 6.6 - k * 0.7, 0.95, dress, 'slate', [1, 0, 0], 0.16); });
    }
    loft([[-4.8, 23.9, 1.9, 1.4], [-3.4, 24.0, 2.3, 0.75], [0.0, 23.8, 2.2, 0.65], [2.6, 24.3, 1.2, 0.95]].map(([z, y, rx, ry]) => oval(z, y, rx, ry, 10)), 'leather', { capA: 'leatherdk', capB: 'leatherdk' });
    sling([0.4, 1.8], -180, 180, 0.45, 'leatherdk');

    // ---------- bridle, reins, breast strap ----------
    mirrored(s => {
      tagged('hhead', () => {
        tube([HD.pt(0.2, 1.3, s * 1.45), HD.pt(2.4, -0.5, s * 1.72), HD.pt(6.8, -0.5, s * 1.08)], [0.2, 0.2, 0.2], 'leatherdk', 5); // cheek strap
        tube([HD.pt(0.3, 1.5, s * 1.3), HD.pt(0.3, 1.62, 0)], [0.18, 0.18], 'leatherdk', 5); // browband
      });
      tagged('hrein', () => tube([HD.pt(6.8, -0.5, s * 1.08), [s * 2.6, 25.4, 13.0], [s * 1.8, 27.0, 4.2]], [0.14, 0.14, 0.14], 'leatherdk', 4));
      tube([onBody(4.0, s * 78, 0.3), onBody(8.6, s * 84, 0.3), onBody(11.6, s * 62, 0.3), [0, 18.0, 12.9]], [0.28, 0.28, 0.28, 0.28], 'leatherdk', 5);
    });
    tagged('hhead', () => loft([HD.pt(5.9, 0, 0), HD.pt(6.4, 0, 0)].map(p => lib.around(p, [0, HD.d[0], HD.d[1]], 1.06, 10, 1.2)), 'leatherdk'));
    // feather tassels at breast and cheek
    const tassel = (p, n = 3, l = 3.4) => {
      box(p, [0.34, 0.34, 0.34], 'steel');
      for (let k = 0; k < n; k++) feather(p, [(k - (n - 1) / 2) * 0.35, -1, 0.12], l - Math.abs(k - (n - 1) / 2) * 0.6, 0.55, k === 1 ? 'plume' : 'barred', 'slate');
    };
    tassel([0, 17.6, 12.9], 3, 4.4);
    for (const x of [-2.2, 2.2]) tassel([x, 18.6, 11.9], 3, 3.2);
    tagged('hhead', () => mirrored(s => tassel(HD.pt(6.8, -0.9, s * 1.15), 2, 2.8)));
    if (style === 'plain') { into(was); return; }

    // ---------- a silver face: a shell over nose and brow, a ridge down its middle, a crest between the ears ----------
    tagged('hhead', () => {
      loft([-0.2, 1.4, 3.4, 5.4, 7.2, 8.5].map(s => Array.from({ length: 7 }, (_, k) => onHead(s, lerp(-70, 70, k / 6), 0.22))), 'steel', { closed: false });
      tube([0.3, 2.6, 5.0, 7.4, 8.6].map(s => onHead(s, 0, 0.42)), [0.2, 0.26, 0.22, 0.18, 0.12], 'steeldk', 5);
      for (let k = 0; k < 3; k++) feather(HD.pt(0.2 - k * 0.3, 1.6), [0, 1 - k * 0.28, -0.4 - k * 0.4], 5.4 - k * 0.5, 0.8, k === 1 ? 'blue' : 'plume', 'slate', [1, 0, 0], 0.16);
    });
    // a bib of feathers across the breast
    into('hbody');
    const bib = (xs, y0, long, mats) => xs.forEach((x, k) => {
      const m = mats[k % mats.length];
      feather([x, y0 - Math.abs(x) * 0.7, 12.5 - Math.abs(x) * 0.4], [x * 0.04, -1, 0.1], long - Math.abs(x) * 0.4, 0.8, m, m === 'steel' ? 'blue' : 'steeldk', [x * 0.12, 0.1, 1], 0.2);
    });
    bib([-2.4, -1.2, 0, 1.2, 2.4], 20.4, 6.0, ['steel', 'steeldk']);
    if (style === 'light') { into(was); return; }
    bib([-1.8, -0.6, 0.6, 1.8], 17.4, 4.4, ['steeldk', 'steel']);

    // ---------- full: lames down the neck, a wing folded over the shoulder and the haunch, a crupper over the rump ----------
    into('hneck');
    const lame = (s, g) => Array.from({ length: 13 }, (_, j) => onSolid(NK, NECKS, s, lerp(-118, 118, j / 12), g));
    for (let k = 0; k < 6; k++) { const s = 0.4 + k * 2.1; loft([lame(s + 2.3, 0.28), lame(s, 0.6)], k % 2 ? 'steeldk' : 'steel', { closed: false }); }
    into('hbody');
    mirrored(s => {
      // the wings trail back; the plate leans in where the barrel narrows behind the haunch; a rib runs out to each feather tip
      const wing = (x, outline, hinge, tips) => {
        const at = (u, v, t = 0) => [s * (x - 0.45 * Math.max(0, -u - 9.0) + t), v, u];
        plate(outline, (u, v, t) => at(u, v, t), 0.2, 'steel', 'steeldk');
        for (const [u, v] of tips) tube([at(...hinge, 0.3), at(u, v, 0.3)], [0.17, 0.12], 'steeldk', 4);
      };
      wing(4.75, [[10.6, 22.0], [11.4, 19.6], [10.8, 16.8], [9.6, 14.6], [8.4, 14.0], [7.6, 15.6], [6.4, 14.6], [5.8, 16.6], [4.6, 16.2], [5.6, 18.4], [7.0, 20.2], [8.8, 22.4]], [10.2, 20.6], [[8.4, 14.0], [6.4, 14.6], [4.6, 16.2]]);
      wing(5.4, [[-7.8, 22.2], [-8.6, 19.0], [-9.4, 16.2], [-10.6, 13.8], [-11.6, 15.0], [-12.2, 12.8], [-12.9, 14.6], [-13.6, 13.8], [-13.0, 17.4], [-12.0, 20.4], [-10.2, 22.6]], [-8.8, 20.6], [[-10.6, 13.8], [-12.2, 12.8], [-13.6, 13.8]]);
    });
    sling([-13.7, -12.2, -9.6, -7.4], -105, 105, dress ? 0.62 : 0.15, 'steel');
    into(was);
  };

  const KITS = { eyas: { SLOTS: eyas, grip: spear.grip, horse: ['plain', 'dun'] }, stormwing: { SLOTS: stormwing, grip: blade.grip, horse: ['full', 'grey', 'plume', 'blue'] } };
  const kit = KITS[name];
  // the pieces the other generators are made of
  const tools = {
    mirrored, feather, standIn, cap, nape, band, beak, earWings, chest, skirt, belt, strap, flap, lure, quiver, scales, tails,
    upper, fore, bracer, fist, gauntlet, featherPad, thigh, shin, boot, tall, kneeCop, held, palm, blade, wingBlade, mount,
    chevron, mantle, crest,
  };
  return { lib, SLOTS: kit.SLOTS, head: HY, R, L, SEAT, grip: kit.grip, mount: () => mount(...kit.horse), tools };
}

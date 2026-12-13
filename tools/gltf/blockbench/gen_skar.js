// Skar's troops (docs/pre-demo/TROOP_DESIGN.md): big men, bare arms, hide, fur, iron and bone, and the tusk as their
// shape: an upward hook in blades, cheek guards and shoulder pieces. Built like Brevon's (gen_brevon_stonewall.js):
// three of every part, any mix of them. Here the shared pieces, `gatesplitter` and `winterbear`; the others are in
// gen_skar_foot.js, gen_skar_shields.js and gen_skar_riders.js.
// Called with a kit's name by preview_skar.js. 16 units = 1 m, +Y up, +Z forward, his right hand at -X.
async (repo, sink, shared, name) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const lib = shared ?? eval(fs.readFileSync(dir + 'bb_brevon_lib.js', 'utf8'))(sink);
  const { paint, speckle, into, sub, add, mul, dot, cross, len, norm, mix, face, loft, ring, arc, limb, tube, box, plate, cloth } = lib;

  // ---------- Skar's stuffs (once a lib) ----------
  if (!lib.skarPainted) {
    lib.skarPainted = true;
    let s = 11;
    const r = n => (s = (s * 16807) % 2147483647) % n;
    const weave = px => {
      for (let y = 0; y < 64; y += 4) px(0, y, 0.9, 64, 1);
      speckle(px, 300, [0.88, 0.95, 1.1]);
    };
    // the army's colours; the game recolours these slots
    paint('blue', 'm1_blue', '#2f6b57', weave);
    paint('navy', 'm2_navy', '#1d3f36', weave);
    const strands = (px, n, ks) => { for (let i = 0; i < n; i++) { const x = r(64), y = r(64), k = ks[r(ks.length)]; px(x, y, k, 1, 3 + r(4)); px((x + 1) % 64, y + 2, k, 1, 2); } };
    paint('fur', 'm0_fur', '#6a4a32', px => strands(px, 420, [0.62, 0.78, 1.22, 1.42]));
    paint('frost', 'm0_frost', '#ded8ca', px => strands(px, 420, [0.78, 0.88, 1.08, 1.14]));
    paint('hide', 'm0_hide', '#8b6440', px => { speckle(px, 480, [0.82, 0.9, 1.12]); for (let y = 9; y < 64; y += 21) for (let x = 0; x < 64; x += 5) px(x, y, 0.55, 3, 1); });
    paint('bone', 'm0_bone', '#d9cba6', px => { speckle(px, 200, [0.84, 0.93, 1.07]); for (let i = 0; i < 14; i++) px(r(64), r(60), 0.7, 1, 4 + r(8)); });
    paint('iron', 'm4_iron', '#7d828c', px => {
      for (let i = 0; i < 60; i++) { const x = r(60), y = r(60); px(x, y, 1.1, 3, 1); px(x, y + 1, 0.9, 4, 2); }
      speckle(px, 120, [0.86, 1.14]);
    });
    if (!sink) await new Promise(done => setTimeout(done, 800)); // the textures load on their own time
  }

  // ---------- the pose: feet wide, the haft across him in both hands ----------
  const HY = 25.4;
  const R = { shoulder: [-4.2, 21.3, 0], elbow: [-6.4, 17.4, 0.2], wrist: [-3.9, 15.6, 3.7], hip: [-1.9, 13.2, 0], knee: [-3.2, 7.1, 0.1], ankle: [-4.1, 1.7, -0.8], side: -1 };
  const L = { shoulder: [4.2, 21.3, 0], elbow: [6.0, 17.6, 0.9], wrist: [3.0, 18.5, 4.2], hip: [1.9, 13.2, 0], knee: [3.2, 7.2, 0.9], ankle: [3.9, 1.7, 1.2], side: 1 };
  const hand = [-3.2, 16.1, 4.4];
  const up = norm([0.86, 0.50, 0.05]); // along the haft, from the right hand to the left and on over his shoulder

  const mirrored = build => { build(1); build(-1); };
  const outer = J => sink ? [-1, 1] : [J.side];

  /// A tusk: a tapering hook from p, going `out` and then curling `rise`.
  const tusk = (p, out, rise, r = 0.5, mat = 'bone') => {
    const o = norm(out), u = norm(rise), l = len(rise);
    const pts = [p, add(p, add(mul(o, len(out) * 0.75), mul(u, l * 0.08))), add(p, add(mul(o, len(out)), mul(u, l * 0.45))), add(p, add(mul(o, len(out) * 0.85), mul(u, l)))];
    tube(pts, [r, r * 0.85, r * 0.55, 0.06], mat, 6, { capA: mat });
  };

  /// Shaggy fur: a band of rings, with tufts hanging off its lower edge.
  const pelt = (rings, mat, tuft = 1.1, from = 0) => {
    loft(rings, mat);
    if (sink?.level === 2) return; // the tufts are lost far off
    const hem = rings[rings.length - 1], c = lib.mean(hem);
    hem.forEach((p, j) => {
      if (j % 1 !== 0 || p[2] > from && from < 0) return;
      const q = hem[(j + 1) % hem.length], m = mix(p, q, 0.5), out = sub(m, c);
      const tip = add(m, [out[0] * 0.07, -tuft * (j % 2 ? 1 : 1.65), out[2] * 0.07]);
      face([p, q, tip], mat, c);
      face([p, q, add(tip, mul(norm(out), -0.25))], mat, add(m, mul(norm(out), 2)));
    });
  };

  // ================= heads =================
  /// A stand-in face and beard for the preview; in the game the man's own head shows here.
  const standIn = () => {
    if (sink) return;
    loft([arc(HY - 1.75, 1.95, -75, 75, 6), arc(HY - 0.2, 2.12, -75, 75, 6), arc(HY + 0.9, 2.05, -75, 75, 6)], 'skin', { closed: false });
    loft([ring(HY - 2.6, 1.7, 1.7), ring(HY - 1.6, 1.95, 1.95)], 'skin');
    for (const x of [-0.75, 0.75]) {
      box([x, HY + 0.05, 2.06], [0.3, 0.17, 0.12], 'black');
      box([x, HY + 0.45, 2.12], [0.6, 0.15, 0.14], 'fur');
    }
    loft([[HY - 0.9, 1.1, 0.35, 2.05], [HY - 2.0, 1.75, 0.7, 1.75], [HY - 3.3, 1.2, 0.65, 2.1], [HY - 4.5, 0.2, 0.2, 2.6]].map(([y, x, z, cz]) => ring(y, x, z, 8, 0, cz)), 'fur', { capA: 'fur', capB: 'fur' });
  };
  const dome = (mat = 'iron', band = 'blue') => {
    const crown = [[0.7, 2.62], [1.3, 2.56], [2.4, 2.18], [3.2, 1.45], [3.65, 0.35]];
    loft(crown.map(([y, r]) => ring(HY + y, r, r)), i => i === 0 ? band : mat, { capB: mat });
    loft([ring(HY + 0.45, 2.7, 2.7), ring(HY + 0.85, 2.72, 2.72)], 'iron');
  };
  /// Cheek plates that sweep down and out into tusks.
  const cheeks = (reach, rise, mat = 'iron', tip = 'bone') => mirrored(s => {
    plate([[1.9, 0.75], [0.1, 0.75], [-0.2, -1.2], [0.9, -2.0], [2.1, -1.2]], (z, y, t) => [s * 2.55 + t, HY + y, z], 0.16, mat);
    tusk([s * 2.7, HY - 1.5, 1.4], [s * reach * 1.25, -0.6, 1.6], [0, rise * 1.2, 0], 0.74, tip);
  });
  const back = (mat, low = -2.8) => loft([arc(HY + low, 2.65, 70, 290, 10), arc(HY - 0.6, 2.52, 70, 290, 10), arc(HY + 0.9, 2.50, 70, 290, 10)], mat, { closed: false });

  // ================= bodies =================
  const CHEST = [[14.3, 2.95, 2.10], [16.0, 3.05, 2.22], [17.5, 3.40, 2.45], [19.1, 3.85, 2.62], [20.9, 4.05, 2.30], [22.4, 2.45, 1.65]];
  const chest = (mat, g = 0, from = 0, to = CHEST.length) => loft(CHEST.slice(from, to).map(([y, x, z]) => ring(y, x + g, z + g)), mat, { capB: to === CHEST.length ? mat : null });
  const belt = (mat = 'leatherdk', boss = 'iron') => {
    const was = into('belt');
    loft([ring(13.7, 3.2, 2.34), ring(13.9, 3.36, 2.50), ring(15.3, 3.36, 2.50), ring(15.5, 3.2, 2.34)], mat);
    plate([[-1.15, 14.6], [-0.7, 15.45], [0.7, 15.45], [1.15, 14.6], [0.7, 13.75], [-0.7, 13.75]], (u, v, t) => [u, v, 2.6 + t], 0.18, boss);
    for (const x of [-0.45, 0.45]) tusk([x, 14.2, 2.85], [x, 0, 0.15], [0, 0.9, 0], 0.2);
    into(was);
  };
  const skirt = (mat, low, flare = 1) => loft([[14.4, 2.95, 2.10], [12.0, 3.65 * flare, 2.65 * flare], [low, 4.05 * flare, 2.95 * flare]].map(([y, x, z]) => ring(y, x, z)), mat);
  const flap = (s, mat, hem, low, w = 1.9) => {
    const rows = [[14.2, w, 2.75], [11.6, w * 1.08, 3.15], [low + 0.9, w * 0.95, 3.35], [low, w * 0.8, 3.4]];
    cloth(rows.map(([y, wide, z]) => [-1, -0.34, 0.34, 1].map(u => [u * wide, y, s * (z - u * u * 0.3)])), i => i === 2 ? hem : mat, [0, 0, s], 0.12, 'navy');
  };
  /// A sash slung from one shoulder to the other hip.
  const strap = (s, mat, g = 0.3, wide = 0.45) => {
    const at = dy => ring(0, 3.65 + g, 2.55 + g).map(p => [p[0], 18.0 + s * p[0] * 0.58 + dy, p[2]]);
    loft([at(-wide), at(wide)], mat);
  };
  /// A heap of fur on one shoulder.
  const shoulderPelt = (s, mat) => {
    const was = into('collar');
    pelt([ring(23.2, 0.5, 0.7, 10, s * 3.1), ring(22.7, 1.7, 2.1, 10, s * 3.4), ring(21.4, 2.35, 2.75, 10, s * 3.7), ring(20.3, 2.2, 2.85, 10, s * 3.8)], mat, 1.2);
    into(was);
  };
  /// A fur mantle over both shoulders.
  const mantle = (mat, big = 1) => {
    const was = into('collar');
    loft([ring(23.9, 2.35, 2.3), ring(23.2, 3.5 * big, 2.9 * big)], mat);
    pelt([ring(23.2, 3.5 * big, 2.9 * big, 16), ring(22.0, 5.1 * big, 3.45 * big, 16), ring(20.7, 5.45 * big, 3.6 * big, 16)], mat, 1.3);
    pelt([ring(21.9, 4.9 * big, 3.5 * big, 16), ring(21.2, 5.35 * big, 3.75 * big, 16)], mat, 0.7);
    into(was);
  };
  const cloak = (mat, edge) => {
    const was = into('collar');
    const rows = [[22.6, 3.4, -2.7], [19.0, 4.1, -3.4], [14.0, 4.4, -4.0], [9.0, 5.0, -4.5], [5.6, 5.4, -4.8]];
    cloth(rows.map(([y, w, z], i) => [-1, -0.6, -0.2, 0.2, 0.6, 1].map((u, j) => [u * w, y - (i === 4 && j % 2 ? 1.2 : 0), z + u * u * 0.9])), (i) => i === 3 ? edge : mat, [0, 0, -1], 0.35, edge);
    into(was);
  };

  // ================= limbs =================
  const fist = (J, glove = 'skin') => {
    into('farm');
    const d = norm(sub(J.wrist, J.elbow)), h = add(J.wrist, mul(d, 0.75));
    const x = norm(cross([0, 1, 0], d)), y = norm(cross(d, x));
    box(h, [0.82, 0.90, 0.92], glove, x, y, d);
    box(add(h, add(mul(x, -J.side * 0.86), mul(y, 0.36))), [0.3, 0.38, 0.66], glove, x, y, d);
  };
  /// The bare arm, thick with muscle.
  const bare = J => {
    limb(J.shoulder, J.elbow, [[-0.10, 0.6], [0.08, 1.55], [0.32, 1.40], [0.58, 1.55], [0.86, 1.08], [1.05, 1.02]], 'skin', 8, { capA: 'skin', capB: 'skin' });
    into('farm');
    limb(J.elbow, J.wrist, [[-0.06, 1.02], [0.22, 1.28], [0.62, 0.95], [1.0, 0.72]], 'skin', 8, { capA: 'skin' });
  };
  const bracer = (J, mat, trim, from = 0.38) => {
    into('farm');
    limb(J.elbow, J.wrist, [[from, 1.36], [0.70, 1.14], [0.98, 0.90]], mat, 8, { capA: trim });
    for (const t of [from + 0.04, 0.86]) limb(J.elbow, J.wrist, [[t, 1.52 - t * 0.55], [t + 0.09, 1.50 - t * 0.55]], trim);
  };
  const ringOn = (J, t, mat, r = 1.66) => { into('uarm'); limb(J.shoulder, J.elbow, [[t, r], [t + 0.12, r]], mat); };
  /// A shoulder plate hooked up into a tusk.
  const tuskPad = (J, shell, rim, big = 1) => {
    into('pad');
    limb(J.shoulder, J.elbow, [[-0.34, 0.4 * big], [-0.22, 1.65 * big], [0.04, 2.15 * big], [0.28, 2.2 * big]], shell, 10, { capA: shell });
    limb(J.shoulder, J.elbow, [[0.26, 2.3 * big], [0.40, 2.24 * big]], rim, 10);
    for (const s of outer(J)) tusk(add(J.shoulder, [s * 1.45 * big, 0.55, 0]), [s * 1.9 * big, 0, 0], [0, 3.1 * big, 0], 0.62 * big);
  };

  const boot = (J, mat, sole = 'leatherdk') => {
    const [x, , z] = J.ankle;
    const shoe = [[-1.35, 0.9, 1.65], [-0.65, 1.28, 2.4], [0.5, 1.36, 2.0], [1.75, 1.22, 1.40], [2.75, 0.65, 0.85]];
    const section = ([dz, w, h]) => [[x - w, 0.35, z + dz], [x + w, 0.35, z + dz], [x + w * 0.92, h * 0.7, z + dz], [x + w * 0.5, h, z + dz], [x - w * 0.5, h, z + dz], [x - w * 0.92, h * 0.7, z + dz]];
    loft(shoe.map(section), mat, { capA: mat, capB: mat });
    const under = ([dz, w]) => [[x - w - 0.12, 0, z + dz], [x + w + 0.12, 0, z + dz], [x + w + 0.12, 0.4, z + dz], [x - w - 0.12, 0.4, z + dz]];
    loft([[-1.42, 0.9], [-0.65, 1.28], [0.5, 1.36], [1.75, 1.22], [2.85, 0.65]].map(under), sole, { capA: sole, capB: sole });
  };
  const thigh = (J, mat, r = 1) => limb(J.hip, J.knee, [[-0.05, 1.60 * r], [0.22, 1.95 * r], [0.66, 1.55 * r], [1.04, 1.22 * r]], mat, 8, { capA: mat, capB: mat });
  const shin = (J, mat) => { into('shin'); limb(J.knee, J.ankle, [[-0.04, 1.24], [0.26, 1.42], [0.78, 1.02], [1.16, 1.0]], mat, 8, { capA: mat }); };
  const wraps = (J, mat) => { for (const t of [0.30, 0.48, 0.66, 0.84]) limb(J.knee, J.ankle, [[t, 1.62 - t * 0.55], [t + 0.10, 1.58 - t * 0.55]], mat); };
  /// A fur cuff round the top of a boot.
  const furTop = (J, mat) => {
    const d = sub(J.ankle, J.knee);
    pelt([lib.around(mix(J.knee, J.ankle, 0.50), mul(d, -1), 1.55, 10), lib.around(mix(J.knee, J.ankle, 0.28), mul(d, -1), 1.9, 10)].reverse(), mat, 0.8);
  };

  // ================= weapons =================
  /// A weapon's own measures: held in `grip`, its haft running `up`, its edge towards `belly`.
  const held = (grip, along, belly = [0.1, 1, 0.25]) => {
    const edge = norm(sub(belly, mul(along, dot(belly, along))));
    const flat = norm(cross(along, edge));
    const at = (s, e = 0, t = 0) => add(grip, add(mul(along, s), add(mul(edge, e), mul(flat, t))));
    const onBlade = (u, v, t) => at(v, u, t); // u out along the edge, v along the haft
    const haft = (top, { wrap = 'leatherdk', band = 'iron', butt = 'iron', from = -5.2, grips = [-1.3, 6.2], r = 0.5 } = {}) => {
      limb(at(from), at(top), [[0, r - 0.02], [1, r + 0.02]], 'wood', 8, { capA: butt, capB: butt });
      limb(at(from - 0.6), at(from + 0.6), [[0, r * 0.5], [0.5, r * 1.56], [1, r * 1.04]], butt, 8, { capA: butt });
      for (const s of grips) limb(at(s), at(s + 2.2), [[0, r + 0.14], [1, r + 0.14]], wrap, 8);
      if (band) limb(at(top - 4.4), at(top - 3.8), [[0, r + 0.24], [1, r + 0.24]], band, 8);
    };
    const head = (outline, mat = 'steeldk', rim = 'iron', half = 0.3) => plate(outline, onBlade, half, mat, rim);
    /// The bright cutting edge laid along a blade.
    const bright = pts => pts.forEach((p, i) => i + 1 < pts.length && tube([onBlade(p[0], p[1], 0), onBlade(pts[i + 1][0], pts[i + 1][1], 0)], [0.34, 0.34], 'steel', 4));
    return { edge, flat, at, onBlade, haft, head, bright, grip: { at: grip, x: mul(flat, -1), y: along, z: edge, lift: 0 } };
  };
  const { edge, flat, at, onBlade, haft, head, bright, grip } = held(hand, up);

  // ===================================================== Gatesplitter: mail, half helm with tusk cheek guards, bearded great axe
  const gatesplitter = {
    helm: {
      // the plain half helm, spectacle guard and short tusks
      a: () => {
        standIn(); dome(); back('mail');
        for (const x of [-0.8, 0.8]) loft([ring(HY - 0.25, 0.75, 0.2, 8, x, 2.5), ring(HY + 0.05, 0.75, 0.2, 8, x, 2.5)], 'iron');
        box([0, HY - 0.15, 2.68], [0.22, 0.75, 0.14], 'iron');
        cheeks(0.9, 2.4);
        tube([[0, HY + 0.8, 2.65], [0, HY + 2.9, 1.9], [0, HY + 3.85, 0], [0, HY + 2.9, -1.9], [0, HY + 0.8, -2.65]], [0.28, 0.28, 0.32, 0.28, 0.28], 'iron', 6);
      },
      // an iron cap with a fur roll and long swept tusks
      b: () => {
        standIn(); dome('iron', 'blue'); back('mail');
        pelt([ring(HY + 1.15, 2.85, 2.85), ring(HY + 2.0, 3.0, 3.0), ring(HY + 2.35, 2.5, 2.5)].reverse(), 'fur', 0.35);
        cheeks(1.9, 3.6);
        box([0, HY + 0.0, 2.65], [0.26, 1.0, 0.14], 'iron');
      },
      // an iron cap with two tusks off the brow and a mail veil at the sides
      c: () => {
        standIn(); dome('iron', 'iron'); back('mail', -3.4);
        mirrored(s => tusk([s * 1.5, HY + 1.4, 2.05], [s * 2.6, 0.2, 0.7], [0, 3.0, 0], 0.6));
        plate([[-0.9, 0.7], [0.9, 0.7], [0, -1.1]], (u, v, t) => [u, HY + v, 2.72 + t], 0.14, 'iron');
        loop(3.7);
        cheeks(0.35, 1.0, 'iron', 'iron');
      },
    },
    torso: {
      // mail to the thigh, a pelt on one shoulder, the colour hanging from the belt
      a: () => {
        chest('mail'); skirt('mail', 9.0);
        loft([ring(9.45, 4.12, 3.02), ring(8.9, 4.18, 3.06)], 'leather');
        strap(-1, 'leather');
        shoulderPelt(1, 'fur');
        flap(1, 'blue', 'bone', 7.2); flap(-1, 'blue', 'bone', 7.6);
        belt();
      },
      // mail under an open hide vest, a sash in the colour
      b: () => {
        chest('mail'); skirt('mail', 9.0);
        loft([ring(9.45, 4.12, 3.02), ring(8.9, 4.18, 3.06)], 'leather');
        chest((i, j) => j >= 10 || j === 0 ? 'mail' : 'hide', 0.16, 0, 5);
        strap(1, 'blue', 0.42, 0.7);
        shoulderPelt(-1, 'fur');
        belt();
      },
      // an iron breast disc on crossed straps over bare mail, a split war kilt
      c: () => {
        chest('mail'); skirt('mail', 10.2);
        strap(1, 'hide', 0.22, 0.6); strap(-1, 'hide', 0.22, 0.6);
        plate(Array.from({ length: 10 }, (_, k) => [Math.sin(k * Math.PI / 5) * 1.6, 18.3 + Math.cos(k * Math.PI / 5) * 1.6]), (u, v, t) => [u, v, 3.0 + t], 0.22, 'iron', 'steeldk');
        mirrored(s => tusk([s * 0.35, 17.8, 3.35], [s * 0.8, 0, 0.1], [0, 1.4, 0], 0.28));
        for (const a of [0, 0.95, -0.95, 2.2, -2.2, Math.PI]) {
          const out = [Math.sin(a), 0, Math.cos(a)], across = [Math.cos(a), 0, -Math.sin(a)];
          const to = (u, v, t) => add([out[0] * (3.45 + (14.2 - v) * 0.2 + t), v, out[2] * (2.6 + (14.2 - v) * 0.2 + t)], mul(across, u));
          plate([[-1.35, 14.2], [1.35, 14.2], [1.45, 8.9], [0, 7.8], [-1.45, 8.9]], to, 0.14, 'blue', 'leather');
          box(to(0, 9.6, 0.25), [0.28, 0.28, 0.2], 'iron');
        }
        shoulderPelt(-1, 'hide');
        belt('hide');
      },
    },
    arms: {
      // short mail sleeve, bare muscle, a strapped bracer
      a: J => {
        bare(J);
        into('uarm'); limb(J.shoulder, J.elbow, [[-0.14, 0.7], [0.06, 1.85], [0.40, 1.74]], 'mail', 8, { capA: 'mail' });
        ringOn(J, 0.38, 'leather', 1.80);
        bracer(J, 'leather', 'leatherdk');
        fist(J);
      },
      // a cloth tie in the colour, forearm wound in hide
      b: J => {
        bare(J);
        ringOn(J, 0.44, 'blue'); ringOn(J, 0.58, 'navy', 1.64);
        into('farm');
        for (const [t, r] of [[0.30, 1.38], [0.47, 1.24], [0.64, 1.10], [0.81, 0.98]]) limb(J.elbow, J.wrist, [[t, r], [t + 0.13, r - 0.08]], 'hide');
        fist(J);
      },
      // a tusked shoulder plate and an iron vambrace
      c: J => {
        bare(J);
        tuskPad(J, 'iron', 'leather');
        bracer(J, 'iron', 'leatherdk', 0.30);
        fist(J);
      },
    },
    legs: {
      // dark trousers, fur-topped boots
      a: J => { thigh(J, 'navy'); shin(J, 'leather'); furTop(J, 'fur'); boot(J, 'leather'); },
      // hide trousers wound to the knee
      b: J => { thigh(J, 'hide'); shin(J, 'hide'); wraps(J, 'leatherdk'); boot(J, 'leatherdk'); },
      // an iron knee with a tusk on it, strapped greaves
      c: J => {
        thigh(J, 'leatherdk'); shin(J, 'mail');
        limb(add(J.knee, [0, 0, 0.2]), add(J.knee, [0, 0, 2.0]), [[0, 1.4], [0.55, 1.15], [1, 0.15]], 'iron', 8, { capB: 'iron' });
        tusk(add(J.knee, [0, 0.4, 1.7]), [0, 0.1, 0.8], [0, 1.4, 0], 0.32);
        limb(J.knee, J.ankle, [[0.30, 1.62], [0.72, 1.20], [1.0, 1.12]], 'iron');
        for (const t of [0.40, 0.80]) limb(J.knee, J.ankle, [[t, 1.72 - t * 0.6], [t + 0.08, 1.69 - t * 0.6]], 'leather');
        boot(J, 'leather');
      },
    },
    weapon: {
      // the bearded axe
      a: () => {
        haft(17.0);
        head([[0.2, 16.4], [2.2, 17.2], [5.0, 18.6], [6.0, 15.6], [5.8, 12.4], [4.6, 8.6], [3.4, 11.8], [1.8, 13.0], [0.2, 12.8]]);
        bright([[5.0, 18.6], [6.0, 15.6], [5.8, 12.4], [4.6, 8.6]]);
        tusk(at(15.0, -0.4), mul(edge, -2.0), mul(up, 2.4), 0.5, 'iron');
        limb(at(17.0), at(19.6), [[0, 0.45], [1, 0.04]], 'iron', 4);
      },
      // two bits, each hooked up like a pair of tusks
      b: () => {
        haft(17.0);
        for (const s of [1, -1]) {
          head([[s * 0.2, 15.8], [s * 2.2, 15.9], [s * 4.1, 17.3], [s * 4.6, 20.0], [s * 5.9, 16.8], [s * 5.6, 13.6], [s * 4.0, 11.2], [s * 2.0, 12.9], [s * 0.2, 13.1]]);
          bright([[s * 4.6, 20.0], [s * 5.9, 16.8], [s * 5.6, 13.6], [s * 4.0, 11.2]]);
        }
        limb(at(16.6), at(18.2), [[0, 0.7], [1, 0.3]], 'iron', 8, { capB: 'iron' });
      },
      // a broad crescent, a boar's tusk lashed behind
      c: () => {
        haft(16.4, { wrap: 'hide' });
        head([[0.2, 15.6], [2.4, 16.4], [4.2, 19.4], [6.0, 17.0], [6.5, 14.2], [5.8, 11.2], [3.8, 9.2], [2.4, 12.2], [0.2, 13.0]]);
        bright([[4.2, 19.4], [6.0, 17.0], [6.5, 14.2], [5.8, 11.2], [3.8, 9.2]]);
        tusk(at(13.8, -0.5), mul(edge, -3.4), mul(up, 3.6), 0.72);
        for (const s of [13.0, 14.6]) limb(at(s), at(s + 0.5), [[0, 0.9], [1, 0.9]], 'hide', 8);
      },
    },
  };

  /// A small iron loop on top of a helm.
  function loop(y) {
    for (const x of [-0.4, 0.4]) box([x, HY + y, 0], [0.16, 0.3, 0.2], 'iron');
    box([0, HY + y + 0.35, 0], [0.56, 0.15, 0.2], 'iron');
  }

  // ===================================================== Winterbear Jarl: bear skull over the helm, white bearskin, bone and gold
  /// A bear's skull worn as a cap, its upper jaw out over his brow.
  const bearSkull = (lift = 0, big = 1) => {
    const y = HY + 2.2 + lift;
    const sect = ([z, w, h, dy]) => [[-w * 0.6, y + dy - h * 0.55, z], [w * 0.6, y + dy - h * 0.55, z], [w, y + dy, z], [w * 0.62, y + dy + h, z], [-w * 0.62, y + dy + h, z], [-w, y + dy, z]].map(p => [p[0] * big, p[1], p[2] * big]);
    loft([[-1.4, 2.3, 1.1, 0.1], [0.6, 2.75, 1.6, 0.2], [2.2, 2.3, 1.45, 0.1], [3.2, 1.35, 1.0, -0.1], [4.9, 1.05, 0.7, -0.35], [5.4, 0.7, 0.4, -0.5]].map(sect), 'bone', { capA: 'bone', capB: 'bone' });
    mirrored(s => {
      box([s * 1.3 * big, y + 0.65, 2.75 * big], [0.52, 0.4, 0.4], 'black'); // eye sockets
      box([s * 0.4 * big, y - 0.35, 5.38 * big], [0.2, 0.22, 0.1], 'black'); // nostrils
      limb([s * 0.85 * big, y - 0.55, 4.7 * big], [s * 0.95 * big, y - 2.2, 4.85 * big], [[0, 0.36], [1, 0.04]], 'bone', 5); // fangs
      for (const z of [3.3, 3.9]) box([s * 0.85 * big, y - 0.95, z * big], [0.18, 0.28, 0.16], 'bone');
      tube([[s * 2.1 * big, y + 1.1, -0.2], [s * 2.8 * big, y + 2.3, -0.4], [s * 2.5 * big, y + 3.0, -0.5]], [0.85, 0.6, 0.15], 'frost', 6); // ears
    });
  };
  /// The bear's own hide falling from the skull down the neck.
  const hoodFur = () => {
    back('frost', -3.2);
    loft([arc(HY + 0.8, 2.85, 62, 298, 10), arc(HY + 2.2, 2.75, 62, 298, 10), arc(HY + 3.2, 1.7, 62, 298, 10)], 'frost', { closed: false });
  };
  const goldBrow = () => loft([ring(HY + 0.65, 2.76, 2.76), ring(HY + 1.15, 2.74, 2.74)], 'gold');
  const mask = mat => {
    loft([arc(HY - 2.4, 2.3, -72, 72, 8), arc(HY - 0.95, 2.45, -72, 72, 8)], mat, { closed: false });
    loft([arc(HY - 0.95, 2.1, -72, 72, 8), arc(HY - 0.25, 2.12, -72, 72, 8)], 'black', { closed: false });
    loft([arc(HY - 0.25, 2.5, -72, 72, 8), arc(HY + 0.75, 2.6, -72, 72, 8)], mat, { closed: false });
    box([0, HY - 0.6, 2.5], [0.26, 0.55, 0.14], mat);
    for (const x of [-1.0, -0.4, 0.4, 1.0]) box([x, HY - 1.7, x * x > 0.5 ? 2.2 : 2.4], [0.1, 0.45, 0.14], 'black');
  };
  /// Rows of small plates, gilt along each lower edge.
  const lamellar = (mat = 'iron') => {
    chest('mail');
    for (const [lo, hi, x, z] of [[14.6, 16.7, 3.28, 2.46], [16.4, 18.6, 3.66, 2.70], [18.3, 20.6, 4.12, 2.80]]) {
      loft([ring(lo, x + 0.12, z + 0.12, 16), ring(hi, x, z, 16)], (i, j) => j % 2 ? mat : 'steeldk');
      loft([ring(lo - 0.12, x + 0.22, z + 0.22, 16), ring(lo + 0.22, x + 0.2, z + 0.2, 16)], 'gold');
    }
  };
  const claws = (y = 21.0, r = 3.0) => {
    const was = into('collar');
    for (let k = -3; k <= 3; k++) {
      const a = k * 0.27, p = [Math.sin(a) * (r + 1.1), y + k * k * 0.22, Math.cos(a) * (r + 0.55)];
      limb(p, add(p, [Math.sin(a) * 0.3, -1.9, 0.55]), [[0, 0.36], [1, 0.03]], 'bone', 5, { capA: 'bone' });
      box(p, [0.34, 0.34, 0.34], 'gold');
    }
    into(was);
  };
  const noblePlates = () => {
    for (const a of [0.6, -0.6, 1.8, -1.8]) {
      const out = [Math.sin(a), 0, Math.cos(a)], across = [Math.cos(a), 0, -Math.sin(a)];
      const to = (u, v, t) => add([out[0] * (3.6 + (14.2 - v) * 0.22 + t), v, out[2] * (2.75 + (14.2 - v) * 0.22 + t)], mul(across, u));
      plate([[-1.4, 14.2], [1.4, 14.2], [1.5, 10.6], [0, 9.3], [-1.5, 10.6]], to, 0.18, 'iron', 'gold');
      box(to(0, 11.4, 0.28), [0.3, 0.3, 0.2], 'gold');
    }
  };
  /// A paw hanging off the mantle.
  const paw = (s, z) => {
    const was = into('collar');
    tube([[s * 3.2, 21.6, z], [s * 2.5, 19.0, z + 0.5], [s * 2.1, 17.0, z + 0.4]], [0.95, 0.7, 0.85], 'frost', 6, { capB: 'frost' });
    for (const dx of [-0.45, 0, 0.45]) limb([s * 2.1 + dx, 16.7, z + 0.7], [s * 2.1 + dx, 15.6, z + 1.0], [[0, 0.2], [1, 0.02]], 'bone', 4);
    into(was);
  };

  const winterbear = {
    helm: {
      // the whole skull over an open helm
      a: () => { standIn(); dome('iron', 'gold'); hoodFur(); goldBrow(); bearSkull(0.55, 1.08); cheeks(1.0, 2.6, 'gold'); },
      // an iron face under the skull
      b: () => { dome('iron', 'gold'); hoodFur(); mask('iron'); goldBrow(); bearSkull(0.45); mirrored(s => tusk([s * 2.3, HY - 1.7, 1.4], [s * 1.5, -0.3, 1.4], [0, 3.4, 0], 0.66)); },
      // no skull: a gilt helm crowned with great tusks
      c: () => {
        standIn(); dome('gold', 'iron'); back('frost', -3.4); goldBrow();
        cheeks(1.3, 3.0, 'gold');
        mirrored(s => {
          tusk([s * 2.3, HY + 1.5, 0.4], [s * 3.2, 0.8, 0], [0, 5.2, 0], 0.9);
          tusk([s * 1.2, HY + 2.9, 0.9], [s * 1.0, 0.8, 0.2], [0, 2.4, 0], 0.45);
        });
        box([0, HY + 0.0, 2.7], [0.3, 1.0, 0.16], 'gold');
        box([0, HY + 4.1, 0], [0.45, 0.7, 0.45], 'gold');
      },
    },
    torso: {
      // the great white mantle over gilt lamellar, cloak to the calf
      a: () => {
        lamellar(); skirt('mail', 9.6); noblePlates(); flap(1, 'blue', 'gold', 6.8, 1.7);
        belt('leather', 'gold'); mantle('frost', 1.06); claws(); cloak('frost', 'frost');
      },
      // ribs of bone strapped across a hide coat
      b: () => {
        chest('hide'); skirt('hide', 8.8, 1.05);
        loft([ring(9.4, 4.28, 3.12), ring(8.75, 4.36, 3.18)], 'frost');
        for (const [y, w] of [[16.3, 2.3], [17.8, 2.8], [19.3, 3.1]]) mirrored(s => tube([[s * 0.35, y, 2.95], [s * w * 0.7, y + 0.25, 2.85], [s * (w + 0.55), y + 1.1, 1.7]], [0.42, 0.34, 0.08], 'bone', 5, { capA: 'bone' }));
        box([0, 18.2, 2.9], [0.4, 2.3, 0.2], 'bone');
        flap(1, 'blue', 'gold', 7.4, 1.6); flap(-1, 'blue', 'gold', 7.4);
        belt('leatherdk', 'gold'); mantle('frost', 0.98); paw(1, 2.9); paw(-1, 2.9); cloak('blue', 'frost');
      },
      // a gilt war disc, claw necklace and a bear's pelt over one side
      c: () => {
        lamellar('steel'); skirt('mail', 9.2); noblePlates();
        strap(-1, 'blue', 0.55, 0.8);
        plate(Array.from({ length: 12 }, (_, k) => [Math.sin(k * Math.PI / 6) * 1.75, 18.1 + Math.cos(k * Math.PI / 6) * 1.75]), (u, v, t) => [u, v, 3.25 + t], 0.24, 'gold', 'golddk');
        mirrored(s => tusk([s * 0.4, 17.5, 3.65], [s * 0.9, 0, 0.1], [0, 1.6, 0], 0.32));
        belt('leather', 'gold'); shoulderPelt(1, 'frost'); shoulderPelt(-1, 'frost'); claws(21.2, 2.6); cloak('frost', 'frost');
      },
    },
    arms: {
      // bare, ringed with gold, a bone vambrace
      a: J => {
        bare(J);
        ringOn(J, 0.40, 'gold', 1.70); ringOn(J, 0.62, 'gold', 1.62);
        bracer(J, 'leather', 'gold', 0.30);
        for (const s of outer(J)) { into('farm'); tube([add(mix(J.elbow, J.wrist, 0.3), [s * 1.45, 0, 0]), add(mix(J.elbow, J.wrist, 0.65), [s * 1.35, 0, 0]), add(mix(J.elbow, J.wrist, 0.95), [s * 1.0, 0, 0])], [0.42, 0.36, 0.12], 'bone', 5, { capA: 'bone' }); }
        fist(J);
      },
      // gilt tusk shoulders, iron to the wrist
      b: J => {
        bare(J);
        tuskPad(J, 'iron', 'gold', 1.08);
        bracer(J, 'iron', 'gold', 0.18);
        fist(J, 'leather');
      },
      // white fur at shoulder and wrist
      c: J => {
        bare(J);
        into('pad');
        pelt([lib.around(mix(J.shoulder, J.elbow, -0.28), sub(J.shoulder, J.elbow), 0.6, 10), lib.around(mix(J.shoulder, J.elbow, 0.0), sub(J.shoulder, J.elbow), 2.0, 10), lib.around(mix(J.shoulder, J.elbow, 0.32), sub(J.shoulder, J.elbow), 2.05, 10)], 'frost', 0.9);
        ringOn(J, 0.56, 'gold', 1.68);
        bracer(J, 'iron', 'gold');
        into('farm');
        pelt([lib.around(mix(J.elbow, J.wrist, 0.20), sub(J.elbow, J.wrist), 1.4, 10), lib.around(mix(J.elbow, J.wrist, 0.44), sub(J.elbow, J.wrist), 1.75, 10)], 'frost', 0.6);
        fist(J);
      },
    },
    legs: {
      // gilt knees over mail, white fur boots
      a: J => {
        thigh(J, 'mail'); shin(J, 'leather');
        limb(add(J.knee, [0, 0, 0.2]), add(J.knee, [0, 0, 2.1]), [[0, 1.45], [0.55, 1.2], [1, 0.15]], 'gold', 8, { capB: 'gold' });
        furTop(J, 'frost'); boot(J, 'leather');
      },
      // iron from knee to ankle with a gilt rim and a bone tusk
      b: J => {
        thigh(J, 'leatherdk'); shin(J, 'mail');
        limb(J.knee, J.ankle, [[-0.08, 1.2], [0.12, 1.75], [0.40, 1.68], [0.98, 1.15]], 'iron', 8, { capA: 'iron' });
        for (const t of [0.12, 0.90]) limb(J.knee, J.ankle, [[t, 1.86 - t * 0.64], [t + 0.08, 1.83 - t * 0.64]], 'gold');
        tusk(add(J.knee, [0, 0.1, 1.55]), [0, 0.1, 1.0], [0, 2.0, 0], 0.4);
        boot(J, 'iron');
      },
      // white fur leggings bound with gold
      c: J => {
        thigh(J, 'hide'); shin(J, 'frost'); wraps(J, 'leather');
        limb(J.knee, J.ankle, [[-0.02, 1.62], [0.14, 1.62]], 'gold');
        furTop(J, 'frost'); boot(J, 'hide');
      },
    },
    weapon: {
      // the jarl's tusk axe
      a: () => {
        haft(17.4, { band: 'gold', butt: 'gold' });
        head([[0.2, 16.6], [2.4, 17.0], [4.4, 18.8], [4.7, 22.0], [6.6, 18.0], [6.6, 14.0], [5.0, 8.8], [3.2, 12.0], [0.2, 12.8]], 'steeldk', 'gold', 0.36);
        bright([[4.7, 22.0], [6.6, 18.0], [6.6, 14.0], [5.0, 8.8]]);
        head([[1.0, 15.6], [3.4, 15.0], [1.0, 13.8]], 'gold', 'gold', 0.46);
        tusk(at(14.8, -0.5), mul(edge, -3.0), mul(up, 3.6), 0.7);
        limb(at(17.4), at(20.4), [[0, 0.5], [1, 0.04]], 'gold', 4);
      },
      // a long boar spear, two tusks for wings
      b: () => {
        haft(18.0, { band: 'gold', butt: 'gold' });
        limb(at(17.8), at(19.4), [[0, 0.75], [1, 0.6]], 'gold', 8);
        plate([[-0.7, 19.2], [-2.0, 22.4], [-1.3, 25.6], [0, 28.4], [1.3, 25.6], [2.0, 22.4], [0.7, 19.2]], onBlade, 0.32, 'steel', 'iron');
        bright([[0, 19.4], [0, 27.6]]);
        for (const s of [1, -1]) tusk(at(18.6, s * 0.5), mul(edge, s * 3.2), mul(up, 3.4), 0.6);
      },
      // a bear's jaw of a maul, spiked with bone
      c: () => {
        haft(16.6, { wrap: 'hide', band: 'gold', butt: 'gold' });
        box(at(16.0), [2.7, 2.2, 1.7], 'iron', edge, up, flat);
        for (const v of [14.0, 18.0]) box(at(v), [2.95, 0.28, 1.95], 'gold', edge, up, flat);
        for (const s of [1, -1]) for (const v of [15.1, 16.9]) limb(at(v, s * 2.6), at(v + 0.5, s * 5.2), [[0, 0.62], [1, 0.04]], 'bone', 5);
        limb(at(18.2), at(21.0), [[0, 0.7], [1, 0.04]], 'bone', 5);
      },
    },
  };

  const KITS = { gatesplitter, winterbear };
  // what Skar's other troops are cut from
  const tools = {
    held, twoHand: { R, L, hand, up }, mirrored, outer, tusk, pelt, standIn, dome, cheeks, back, loop,
    CHEST, chest, belt, skirt, flap, strap, shoulderPelt, mantle, cloak, fist, bare, bracer, ringOn, tuskPad,
    boot, thigh, shin, wraps, furTop, lamellar, claws,
  };
  return { lib, SLOTS: KITS[name], head: HY, R, L, grip, tools };
}

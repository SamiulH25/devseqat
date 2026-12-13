// Builds the weapon parts (docs/archive/WEAPON_PARTS.md) as meshes in Blockbench and saves them. Run in Blockbench through its
// MCP server (risky_eval) in an empty "free" project:
//   eval(requireNativeModule('fs').readFileSync('<repo>/tools/gltf/blockbench/gen_weapon_parts.js','utf8'))('<repo>')
// then:  node tools/gltf/bbmodel_to_imsh.mjs tools/gltf/blockbench/production/weapon_parts.bbmodel Data/meshes/weaponparts.bin --verify
// A mesh is named wp_<part id> (Data/weapons.json), in metres x16, its lower end at the origin, +Y along the weapon. Sword parts
// are drawn with their edges along +-X (the game turns them for curved blades); axe and polearm heads cut toward +Z.
(repo) => {
  const slots = { 1: '#2a62b0', 3: '#dcd4b8', 4: '#c8ccd4', 5: '#6e737c', 6: '#b8934a', 7: '#5a3a26', 8: '#7a5a36' };
  [...Mesh.all].forEach(m => m.remove());
  const tex = {};
  for (const [slot, colour] of Object.entries(slots)) {
    let t = Texture.all.find(x => x.name === 'm' + slot);
    if (!t) {
      const c = document.createElement('canvas'); c.width = c.height = 16;
      const g = c.getContext('2d'); g.fillStyle = colour; g.fillRect(0, 0, 16, 16);
      t = new Texture({ name: 'm' + slot }).fromDataURL(c.toDataURL()).add(false);
    }
    tex[slot] = t;
  }

  let mesh;
  const verts = pts => mesh.addVertices(...pts.map(p => p.map(v => +(v * 16).toFixed(4))));
  const face = (keys, mat) => mesh.addFaces(new MeshFace(mesh, { vertices: keys, texture: tex[mat].uuid }));
  // rings: [y, half x, half z, centre x, centre z]
  const loft = (rings, n, mat, turn = 0) => {
    const R = rings.map(([y, hx, hz, cx = 0, cz = 0]) => verts(Array.from({ length: n }, (_, k) => {
      const a = turn + k * 2 * Math.PI / n;
      return [cx + hx * Math.cos(a), y, cz + hz * Math.sin(a)];
    })));
    for (let i = 0; i + 1 < R.length; i++)
      for (let k = 0; k < n; k++) { const l = (k + 1) % n; face([R[i][k], R[i + 1][k], R[i + 1][l], R[i][l]], mat); }
    for (let k = 1; k + 1 < n; k++) {
      face([R[0][0], R[0][k], R[0][k + 1]], mat);
      const top = R[R.length - 1]; face([top[0], top[k + 1], top[k]], mat);
    }
  };
  const box = (cx, cy, cz, sx, sy, sz, mat, tiltZ = 0) => {
    const c = Math.cos(tiltZ), s = Math.sin(tiltZ);
    const at = (x, y, z) => [cx + x * c - y * s, cy + x * s + y * c, cz + z];
    const x = sx / 2, y = sy / 2, z = sz / 2;
    const v = verts([at(-x, -y, -z), at(x, -y, -z), at(x, -y, z), at(-x, -y, z), at(-x, y, -z), at(x, y, -z), at(x, y, z), at(-x, y, z)]);
    for (const q of [[0, 1, 2, 3], [4, 7, 6, 5], [1, 5, 6, 2], [0, 3, 7, 4], [3, 2, 6, 7], [0, 4, 5, 1]]) face(q.map(i => v[i]), mat);
  };
  // A flat piece: a polygon in (z, y), `half` thick each side of x = 0. Ears are clipped, so it may be hooked or hollow.
  const plate = (poly, half, mat, turnX = false) => {
    let p = poly.map(([z, y]) => [z, y]);
    const area = p.reduce((a, [u, v], i) => { const [u2, v2] = p[(i + 1) % p.length]; return a + u * v2 - u2 * v; }, 0);
    if (area > 0) p.reverse();
    const at = (x, [z, y]) => turnX ? [z, y, -x] : [x, y, z];
    const front = verts(p.map(q => at(half, q))), back = verts(p.map(q => at(-half, q)));
    const cross = (a, b, c) => (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0]);
    const left = p.map((_, i) => i);
    while (left.length > 2) {
      let cut = false;
      for (let n = 0; n < left.length && !cut; n++) {
        const i = left[(n + left.length - 1) % left.length], j = left[n], k = left[(n + 1) % left.length];
        if (cross(p[i], p[j], p[k]) >= 0) continue;
        if (left.some(m => m !== i && m !== j && m !== k && cross(p[i], p[j], p[m]) <= 0 && cross(p[j], p[k], p[m]) <= 0 && cross(p[k], p[i], p[m]) <= 0)) continue;
        face([front[i], front[j], front[k]], mat);
        face([back[k], back[j], back[i]], mat);
        left.splice(n, 1); cut = true;
      }
      if (!cut) throw new Error('cannot triangulate ' + mesh.name);
    }
    for (let i = 0; i < p.length; i++) { const j = (i + 1) % p.length; face([front[i], back[i], back[j], front[j]], mat); }
  };
  const part = (id, build) => {
    mesh = new Mesh({ name: 'wp_' + id, vertices: {} });
    build();
    mesh.init();
  };
  const T = 0.001;

  // ---- grips (centred on x, z; lower end at y 0)
  for (const [id, len] of [['grip_short', 0.17], ['grip_long', 0.28], ['grip_great', 0.36]])
    part(id, () => loft([[0, 0.019, 0.022], [len * 0.45, 0.022, 0.026], [len, 0.019, 0.022]], 6, 7));
  // ---- guards
  part('guard_cross', () => { box(0, 0.015, 0, 0.27, 0.028, 0.03, 4); box(-0.138, 0.015, 0, 0.022, 0.038, 0.038, 4); box(0.138, 0.015, 0, 0.022, 0.038, 0.038, 4); });
  part('guard_curved', () => { box(0, 0.014, 0, 0.12, 0.028, 0.032, 6); box(0.095, 0.03, 0, 0.09, 0.022, 0.026, 6, 0.42); box(-0.095, 0.03, 0, 0.09, 0.022, 0.026, 6, -0.42); });
  part('guard_ring', () => {
    box(0, 0.015, 0, 0.18, 0.026, 0.034, 5);
    for (const s of [-1, 1]) {
      box(s * 0.075, -0.045, 0.028, 0.018, 0.11, 0.018, 5, s * -0.35);
      box(s * 0.075, -0.045, -0.028, 0.018, 0.11, 0.018, 5, s * -0.35);
      box(s * 0.055, -0.1, 0, 0.018, 0.018, 0.075, 5);
    }
  });
  part('guard_lugged', () => { box(0, 0.02, 0, 0.38, 0.034, 0.034, 4); for (const s of [-1, 1]) { box(s * 0.19, 0.035, 0, 0.034, 0.06, 0.036, 4); box(s * 0.055, 0.17, 0, 0.07, 0.022, 0.018, 4, s * 0.4); } });
  // ---- pommels (they hang below the grip: y 0 is their lower end)
  part('pommel_disc', () => loft([[0, 0.012, 0.012], [0.013, 0.034, 0.018], [0.037, 0.034, 0.018], [0.05, 0.016, 0.018]], 8, 4));
  part('pommel_lobed', () => { box(0, 0.032, 0, 0.09, 0.02, 0.032, 5); for (const x of [-0.028, 0, 0.028]) box(x, x ? 0.015 : 0.011, 0, 0.026, x ? 0.022 : 0.026, 0.028, 5); box(0, 0.046, 0, 0.05, 0.01, 0.03, 6); });
  part('pommel_stopper', () => loft([[0, T, T], [0.014, 0.024, 0.024], [0.035, 0.031, 0.031], [0.07, 0.015, 0.018]], 6, 6));
  part('pommel_ring', () => { box(0, 0.052, 0, 0.044, 0.016, 0.03, 4); box(-0.027, 0.03, 0, 0.014, 0.044, 0.022, 4); box(0.027, 0.03, 0, 0.014, 0.044, 0.022, 4); box(0, 0.008, 0, 0.056, 0.016, 0.022, 4); });
  // ---- blades: [fraction up, half width, half thickness, centre x]
  const blade = (id, len, rows) => part(id, () => loft(rows.map(([f, w, t, x = 0]) => [f * len, w, t, x]), 4, 4));
  blade('blade_arming', 0.76, [[0, 0.034, 0.012], [0.72, 0.029, 0.01], [0.9, 0.022, 0.008], [1, T, T]]);
  blade('blade_viking', 0.74, [[0, 0.043, 0.012], [0.75, 0.038, 0.01], [0.93, 0.028, 0.008], [1, T, T]]);
  blade('blade_tapered', 0.84, [[0, 0.04, 0.015], [0.4, 0.027, 0.013], [0.8, 0.015, 0.011], [1, T, T]]);
  blade('blade_broad', 0.74, [[0, 0.05, 0.013], [0.6, 0.044, 0.011], [0.88, 0.032, 0.009], [1, T, T]]);
  blade('blade_sabre', 0.8, [[0, 0.03, 0.012], [0.35, 0.031, 0.011, -0.008], [0.65, 0.034, 0.01, -0.036], [0.85, 0.029, 0.009, -0.072], [1, T, T, -0.118]]);
  blade('blade_scimitar', 0.76, [[0, 0.028, 0.012], [0.4, 0.032, 0.011, -0.012], [0.68, 0.052, 0.01, -0.035], [0.85, 0.045, 0.009, -0.075], [1, T, T, -0.14]]);
  blade('blade_falchion', 0.68, [[0, 0.032, 0.012], [0.45, 0.04, 0.011, 0.006], [0.78, 0.066, 0.01, 0.018], [0.92, 0.05, 0.008, -0.002], [1, T, T, -0.045]]);
  blade('blade_long', 1.03, [[0, 0.036, 0.013], [0.7, 0.029, 0.011], [0.9, 0.021, 0.009], [1, T, T]]);
  blade('blade_long_taper', 1.1, [[0, 0.038, 0.016], [0.45, 0.024, 0.014], [0.85, 0.012, 0.01], [1, T, T]]);
  part('blade_great', () => {
    loft([[0, 0.026, 0.014], [0.2, 0.026, 0.014], [0.24, 0.048, 0.013], [1.0, 0.04, 0.011], [1.18, 0.03, 0.009], [1.3, T, T]], 4, 4);
    for (const s of [-1, 1]) box(s * 0.052, 0.225, 0, 0.056, 0.022, 0.018, 4, s * 0.35);
  });
  part('blade_flame', () => {
    const rows = [[0, 0.028, 0.014], [0.2, 0.028, 0.014]];
    for (let i = 0; i <= 9; i++) rows.push([0.24 + i * 0.1, i % 2 ? 0.062 : 0.036, 0.011]);
    rows.push([1.28, T, T]);
    loft(rows, 4, 4);
    for (const s of [-1, 1]) box(s * 0.052, 0.225, 0, 0.056, 0.022, 0.018, 4, s * 0.35);
  });
  // ---- hafts and butts
  const haft = (id, len, r, wrap) => part(id, () => {
    loft([[0, r, r * 1.15], [len * 0.5, r * 1.04, r * 1.2], [len, r * 0.98, r * 1.1]], 6, 8);
    if (wrap) loft([[len * wrap - 0.1, r * 1.16, r * 1.32], [len * wrap + 0.1, r * 1.16, r * 1.32]], 6, 7);
  });
  haft('haft_hand', 0.98, 0.019, 0.2);
  haft('haft_two', 2.05, 0.022, 0.3);
  haft('haft_pole', 2.25, 0.022, 0);
  haft('haft_spear', 2.4, 0.019, 0);
  haft('haft_pike', 3.2, 0.019, 0);
  haft('haft_lance', 3.1, 0.026, 0.25);
  part('butt_cap', () => loft([[0, T, T], [0.015, 0.022, 0.025], [0.05, 0.024, 0.028]], 6, 5));
  part('butt_spike', () => loft([[0, T, T], [0.11, 0.016, 0.016], [0.16, 0.026, 0.03]], 6, 5));

  // ---- heads (y 0 their lower end; the haft's top is `seat` above it)
  const socket = (from, to, w = 0.056, d = 0.068) => box(0, (from + to) / 2, 0, w, to - from, d, 5);
  part('head_axe', () => { socket(0.03, 0.19); plate([[0.03, 0.055], [0.13, 0], [0.19, 0.07], [0.19, 0.15], [0.13, 0.2], [0.03, 0.155]], 0.013, 4); });
  part('head_bearded', () => { socket(0.1, 0.27); plate([[0.03, 0.13], [0.14, 0], [0.2, 0.09], [0.215, 0.18], [0.17, 0.27], [0.03, 0.24]], 0.013, 4); });
  part('head_tabarzin', () => { socket(0.02, 0.17, 0.05, 0.06); plate([[0.03, 0.05], [0.13, 0], [0.2, 0.055], [0.215, 0.12], [0.15, 0.18], [0.03, 0.13]], 0.012, 4); box(0, 0.09, -0.07, 0.022, 0.03, 0.08, 6); });
  part('head_daneaxe', () => { socket(0.17, 0.33); plate([[0.03, 0.19], [0.2, 0], [0.33, 0.07], [0.375, 0.17], [0.31, 0.29], [0.2, 0.34], [0.03, 0.25]], 0.014, 4); });
  part('head_bardiche', () => { socket(0.1, 0.18); socket(0.42, 0.52); plate([[0.03, 0.09], [0.09, 0], [0.19, 0.13], [0.235, 0.32], [0.2, 0.49], [0.07, 0.6], [0.06, 0.47], [0.03, 0.44]], 0.012, 4); });
  part('head_mace', () => loft([[0, 0.028, 0.028], [0.04, 0.07, 0.07], [0.11, 0.07, 0.07], [0.15, 0.025, 0.025]], 8, 5));
  part('head_flanged', () => {
    loft([[0, 0.028, 0.028], [0.18, 0.024, 0.024]], 6, 5);
    const wing = [[0.02, 0.02], [0.075, 0.07], [0.075, 0.12], [0.02, 0.16]];
    plate(wing, 0.008, 5); plate(wing.map(([z, y]) => [-z, y]), 0.008, 5);
    plate(wing, 0.008, 5, true); plate(wing.map(([z, y]) => [-z, y]), 0.008, 5, true);
    loft([[0.16, 0.02, 0.02], [0.2, T, T]], 6, 6);
  });
  part('head_star', () => {
    loft([[0, 0.03, 0.03], [0.045, 0.062, 0.062], [0.105, 0.062, 0.062], [0.14, 0.03, 0.03]], 8, 5);
    for (let i = 0; i < 4; i++) {
      const a = i * Math.PI / 2, c = Math.cos(a), s = Math.sin(a);
      const spike = [[0.05, 0.055], [0.125, 0.075], [0.05, 0.095]];
      if (i % 2) plate(spike.map(([z, y]) => [z * s, y]), 0.01, 4, true); else plate(spike.map(([z, y]) => [z * c, y]), 0.01, 4);
    }
    loft([[0.13, 0.022, 0.022], [0.2, T, T]], 4, 4);
  });
  part('head_hammer', () => { socket(0.02, 0.14, 0.066, 0.08); box(0, 0.08, 0.09, 0.062, 0.08, 0.12, 5); plate([[-0.03, 0.05], [-0.22, 0.062], [-0.03, 0.11]], 0.012, 4); });
  part('head_maul', () => { box(0, 0.11, 0, 0.11, 0.17, 0.2, 5); for (const z of [-0.11, 0.11]) box(0, 0.11, z, 0.122, 0.185, 0.034, 4); });
  // spear-like heads: edges along +-X
  const leaf = (id, len, w, extra) => part(id, () => {
    loft([[0, 0.025, 0.027], [len * 0.26, 0.018, 0.019]], 6, 5);
    loft([[len * 0.22, 0.014, 0.01], [len * 0.48, w, 0.012], [len, T, T]], 4, 4);
    if (extra) extra();
  });
  leaf('head_spear', 0.34, 0.055);
  leaf('head_winged', 0.38, 0.052, () => { for (const s of [-1, 1]) box(s * 0.06, 0.06, 0, 0.09, 0.024, 0.016, 5, s * 0.35); });
  leaf('head_boar', 0.4, 0.074, () => box(0, 0.045, 0, 0.23, 0.026, 0.03, 5));
  leaf('head_narrow', 0.3, 0.026);
  leaf('head_pike', 0.26, 0.036);
  leaf('head_lance', 0.28, 0.042);
  leaf('head_lance_hook', 0.32, 0.042, () => plate([[0.015, 0.07], [0.16, 0.05], [0.14, -0.005], [0.12, 0.045], [0.015, 0.04]], 0.01, 4));
  leaf('head_lance_pennon', 0.3, 0.042, () => { plate([[0, -0.02], [-0.3, -0.07], [-0.17, -0.12], [-0.3, -0.19], [0, -0.22]].map(([x, y]) => [x, y]), 0.004, 1, true); });
  part('head_fork', () => {
    loft([[0, 0.025, 0.027], [0.1, 0.02, 0.02]], 6, 5);
    box(0, 0.11, 0, 0.18, 0.03, 0.026, 5);
    for (const x of [-0.085, 0.085]) loft([[0.11, 0.018, 0.012, x], [0.28, 0.015, 0.01, x], [0.36, T, T, x]], 4, 4);
  });
  part('head_halberd', () => {
    socket(0.06, 0.3);
    plate([[0.03, 0.12], [0.2, 0.02], [0.27, 0.14], [0.26, 0.25], [0.03, 0.24]], 0.012, 4);
    plate([[-0.03, 0.2], [-0.19, 0.14], [-0.14, 0.21], [-0.03, 0.25]], 0.011, 4);
    loft([[0.28, 0.02, 0.02], [0.5, T, T]], 4, 4);
  });
  part('head_bill', () => {
    socket(0.04, 0.26);
    plate([[-0.02, 0.16], [0.1, 0.16], [0.12, 0.3], [0.1, 0.36], [0.15, 0.39], [0.23, 0.36], [0.22, 0.27], [0.26, 0.4], [0.16, 0.46], [0.03, 0.43], [-0.02, 0.34]], 0.012, 4);
    plate([[-0.03, 0.22], [-0.18, 0.25], [-0.03, 0.29]], 0.01, 4);
    loft([[0.4, 0.016, 0.016], [0.5, T, T]], 4, 4);
  });
  part('head_glaive', () => { socket(0, 0.12, 0.05, 0.06); plate([[-0.025, 0.1], [0.07, 0.17], [0.125, 0.34], [0.09, 0.47], [-0.06, 0.6], [-0.035, 0.4]], 0.011, 4); });
  part('head_poleaxe', () => {
    socket(0.04, 0.26);
    plate([[0.03, 0.1], [0.17, 0.05], [0.23, 0.15], [0.17, 0.25], [0.03, 0.2]], 0.014, 4);
    box(0, 0.15, -0.095, 0.05, 0.07, 0.11, 5);
    loft([[0.24, 0.022, 0.022], [0.4, T, T]], 4, 4);
  });
  part('head_partisan', () => {
    loft([[0, 0.027, 0.03], [0.1, 0.022, 0.024]], 6, 5);
    plate([[-0.035, 0.08], [-0.2, 0.03], [-0.15, 0.12], [-0.065, 0.14], [-0.06, 0.34], [0, 0.52], [0.06, 0.34], [0.065, 0.14], [0.15, 0.12], [0.2, 0.03], [0.035, 0.08]], 0.01, 4, true);
    box(0, 0.075, 0, 0.07, 0.03, 0.05, 6);
  });
  part('head_lucerne', () => {
    socket(0.05, 0.22);
    for (const y of [0.09, 0.14, 0.19]) box(0, y, 0.09, 0.03, 0.03, 0.12, 5);
    plate([[-0.03, 0.11], [-0.21, 0.13], [-0.03, 0.18]], 0.012, 4);
    loft([[0.2, 0.022, 0.022], [0.42, T, T]], 4, 4);
  });

  // ---- bows: a limb is drawn upward from the grip (the game mirrors it below), curving back to the string at -Z
  part('grip_bow', () => loft([[0, 0.028, 0.03], [0.16, 0.028, 0.03]], 6, 7));
  const limb = (id, len, w, curve, mat = 8) => part(id, () => {
    loft(curve.map(([f, z]) => [f * len, w * (1 - f * 0.55), w * (1 - f * 0.5), 0, z]), 6, 8);
    const [, tip] = curve[curve.length - 1];
    box(0, len - 0.02, tip, w, 0.03, w, mat);
  });
  limb('limb_plain', 0.62, 0.022, [[0, 0], [0.3, -0.028], [0.65, -0.09], [1, -0.17]]);
  limb('limb_long', 0.74, 0.024, [[0, 0], [0.3, -0.02], [0.65, -0.075], [1, -0.17]]);
  limb('limb_recurve', 0.55, 0.023, [[0, 0], [0.35, -0.08], [0.62, -0.17], [0.82, -0.2], [1, -0.14]], 6);
  limb('limb_horn', 0.6, 0.026, [[0, 0], [0.3, -0.045], [0.6, -0.13], [0.85, -0.18], [1, -0.16]], 5);
  part('bow_string', () => box(0, 0.7, -0.2, 0.008, 1.4, 0.008, 3));
  // ---- crossbows: the stock holds the nut and trigger; the prod brings its string, bolt and stirrup
  const stock = (id, len, w, plate_) => part(id, () => {
    loft([[0, w * 0.75, w * 1.4], [len * 0.23, w * 0.9, w * 1.2], [len * 0.57, w, w * 1.2], [len, w * 0.83, w * 1.05]], 8, 8);
    box(0, 0.3, 0.026, 0.036, 0.044, 0.018, 6);
    box(0, 0.2, -0.038, 0.012, 0.095, 0.022, 6);
    if (plate_) { box(0, 0.015, 0, w * 2, 0.03, w * 2.9, 5); box(0, 0.4, 0, w * 2.3, 0.04, w * 2.6, 5); }
  });
  stock('stock_plain', 0.6, 0.022, false);
  stock('stock_heavy', 0.62, 0.027, true);
  const prod = (id, half, r, mat) => part(id, () => {
    const bar = (ax, ay, bx, by, thick, m) => box((ax + bx) / 2, (ay + by) / 2, 0.01, Math.hypot(bx - ax, by - ay), thick, thick, m, Math.atan2(by - ay, bx - ax));
    for (const s of [-1, 1]) {
      bar(0, 0.062, s * half * 0.55, 0.045, r * 2, mat);
      bar(s * half * 0.55, 0.045, s * half, -0.025, r * 1.4, mat);
      box(s * half / 2, -0.132, 0.03, Math.hypot(half, 0.215), 0.007, 0.007, 3, Math.atan2(s * 0.215, half));
    }
    box(0, 0.05, 0.004, 0.064, 0.056, 0.064, 5);
    box(-0.045, 0.12, 0, 0.014, 0.09, 0.018, 5); box(0.045, 0.12, 0, 0.014, 0.09, 0.018, 5); box(0, 0.165, 0, 0.1, 0.016, 0.018, 5);
    box(0, -0.06, 0.038, 0.012, 0.34, 0.012, 8);
    loft([[0.11, 0.014, 0.014, 0, 0.038], [0.17, T, T, 0, 0.038]], 4, 4);
  });
  prod('prod_wood', 0.31, 0.018, 8);
  prod('prod_steel', 0.34, 0.017, 4);
  prod('prod_great', 0.4, 0.021, 4);

  // ---- thrown, swung and odd gear (the weapons that had no recipe)
  part('grip_pot', () => loft([[0, 0.02, 0.02], [0.12, 0.02, 0.02]], 6, 7));
  part('grip_sling', () => loft([[0, 0.022, 0.022], [0.05, 0.022, 0.022]], 6, 7));
  haft('haft_javelin', 1.3, 0.014, 0.45);
  haft('haft_staff', 2.3, 0.022, 0.31);
  haft('haft_club', 0.85, 0.024, 0.18);
  part('head_club', () => { loft([[0, 0.027, 0.03], [0.14, 0.055, 0.06], [0.32, 0.075, 0.08], [0.4, 0.035, 0.04]], 8, 8); for (const [x, z] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) box(x * 0.075, 0.27, z * 0.08, 0.045, 0.025, 0.025, 5); });
  part('head_staffcap', () => loft([[0, 0.028, 0.03], [0.05, 0.045, 0.05], [0.1, 0.028, 0.03], [0.13, T, T]], 8, 5));
  part('head_pot', () => { loft([[0, 0.05, 0.05], [0.06, 0.115, 0.115], [0.15, 0.11, 0.11], [0.21, 0.045, 0.045], [0.25, 0.055, 0.055]], 8, 8); box(0, 0.28, 0.01, 0.02, 0.07, 0.02, 3, 0.3); box(0, 0.325, 0.01, 0.04, 0.05, 0.04, 6); });
  part('butt_net', () => { for (let k = -3; k <= 3; k++) { box(k * 0.035, 0.09, 0, 0.008, 0.18, 0.008, 3, k * 0.22); if (Math.abs(k) % 2 === 1) box(k * 0.055, 0.0, 0, 0.026, 0.03, 0.026, 5); } for (const [y, w] of [[0.05, 0.22], [0.11, 0.16]]) box(0, y, 0, w, 0.008, 0.008, 3); });
  part('head_sling', () => { for (const s of [-1, 1]) box(s * 0.018, 0.23, 0.02, 0.008, 0.47, 0.008, 3, s * 0.035); loft([[0.45, 0.02, 0.015, 0, 0.02], [0.5, 0.038, 0.035, 0, 0.035], [0.55, 0.018, 0.014, 0, 0.02]], 6, 7); loft([[0.47, 0.02, 0.02, 0, 0.05], [0.53, 0.02, 0.02, 0, 0.05]], 6, 5); });
  const barbed = (id, len, pairs) => part(id, () => {
    loft([[0, 0.022, 0.024], [len * 0.2, 0.012, 0.012], [len * 0.72, 0.012, 0.012]], 6, 5);
    plate([[0, len * 0.66], [0.06, len * 0.66], [0, len]], 0.008, 4, true); plate([[0, len * 0.66], [-0.06, len * 0.66], [0, len]], 0.008, 4, true);
    for (let i = 0; i < pairs; i++) for (const s of [-1, 1]) box(s * 0.038, len * (0.62 - i * 0.14), 0, 0.085, 0.018, 0.012, 4, s * -0.75);
    loft([[len * 0.12, 0.03, 0.032], [len * 0.2, 0.03, 0.032]], 6, 3);
  });
  barbed('head_harpoon', 0.42, 2);
  barbed('head_harpoon_great', 0.55, 3);
  part('head_trident', () => {
    loft([[0, 0.025, 0.027], [0.14, 0.018, 0.018]], 6, 5);
    box(0, 0.15, 0, 0.2, 0.028, 0.026, 5);
    for (const [x, h] of [[-0.09, 0.38], [0, 0.46], [0.09, 0.38]]) { loft([[0.15, 0.012, 0.012, x], [h - 0.07, 0.01, 0.01, x], [h, T, T, x]], 4, 4); box(x + 0.016, h - 0.1, 0, 0.04, 0.012, 0.012, 4, -0.7); }
  });
  part('head_halberd_tassel', () => {
    socket(0.06, 0.34);
    plate([[0.03, 0.13], [0.24, 0.0], [0.33, 0.16], [0.3, 0.32], [0.03, 0.27]], 0.012, 4);
    plate([[-0.03, 0.22], [-0.23, 0.17], [-0.17, 0.24], [-0.03, 0.28]], 0.011, 4);
    loft([[0.32, 0.022, 0.022], [0.62, T, T]], 4, 4);
    loft([[-0.14, 0.085, 0.085], [-0.04, 0.07, 0.07], [0.05, 0.03, 0.03]], 8, 1);
    loft([[0.02, 0.045, 0.045], [0.07, 0.045, 0.045]], 8, 6);
  });
  // ---- the gonne: a long iron barrel on a short stock
  stock('stock_gonne', 0.55, 0.028, false);
  part('head_barrel', () => { loft([[0, 0.034, 0.034], [0.04, 0.03, 0.03], [0.46, 0.028, 0.028], [0.49, 0.04, 0.04], [0.53, 0.038, 0.038]], 8, 5); for (const y of [0.1, 0.27]) loft([[y, 0.038, 0.038], [y + 0.035, 0.038, 0.038]], 8, 6); box(0, 0.05, 0.045, 0.02, 0.03, 0.03, 5); });
  // ---- Tarn's holy things
  part('butt_bell', () => { loft([[0, 0.1, 0.1], [0.025, 0.092, 0.092], [0.1, 0.06, 0.06], [0.17, 0.05, 0.05], [0.2, 0.02, 0.02]], 10, 6); loft([[-0.035, 0.018, 0.018], [0.01, 0.018, 0.018]], 6, 5); });
  part('head_lamp', () => {
    loft([[0, 0.025, 0.027], [0.3, 0.018, 0.018]], 6, 5);
    box(0.07, 0.29, 0, 0.17, 0.025, 0.025, 5); box(0.14, 0.255, 0, 0.012, 0.06, 0.012, 5);
    loft([[0.11, 0.055, 0.055, 0.14], [0.2, 0.055, 0.055, 0.14]], 6, 6);
    loft([[0.2, 0.072, 0.072, 0.14], [0.25, T, T, 0.14]], 6, 5); loft([[0.085, 0.03, 0.03, 0.14], [0.11, 0.068, 0.068, 0.14]], 6, 5);
  });
  part('head_arch', () => {
    socket(0, 0.12, 0.05, 0.05);
    plate([[-0.17, 0.1], [-0.16, 0.34], [0, 0.52], [0.16, 0.34], [0.17, 0.1], [0.12, 0.1], [0.11, 0.31], [0, 0.44], [-0.11, 0.31], [-0.12, 0.1]], 0.014, 5, true);
    box(0, 0.12, 0, 0.32, 0.03, 0.028, 5); loft([[0.18, T, T], [0.25, 0.035, 0.035], [0.32, T, T]], 6, 6);
  });

  Canvas.updateAll();
  const out = repo + '/tools/gltf/blockbench/production/weapon_parts.bbmodel';
  requireNativeModule('fs').writeFileSync(out, Codecs.project.compile());
  // the converter's part list: every mesh is its own part, as drawn
  requireNativeModule('fs').writeFileSync(out.replace('.bbmodel', '.manifest.json'),
    JSON.stringify({ parts: Object.fromEntries(Mesh.all.map(m => [m.name, { meshes: [m.name], mode: 'local' }])) }, null, 1));
  return { parts: Mesh.all.length, out };
}

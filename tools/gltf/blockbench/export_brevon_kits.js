// Brevon's Blockbench troops (gen_brevon_*.js; preview_brevon.js shows them) cut into the parts the game poses.
// Run in Blockbench through its MCP server (risky_eval); the open project is not touched:
//   eval(requireNativeModule('fs').readFileSync('<repo>/tools/gltf/blockbench/export_brevon_kits.js','utf8'))('<repo>')
// Writes Data/meshes/brevon.bin, parts named kit_<kit>_<slot>_<a|b|c>_<part> with coarser builds `__far` and `__tiny`
// (built coarse, never decimated), and brevon_tex.png: the pixel textures, which the game lays into the last two rows of
// its painted atlas (Shading.cs). The models carry no colours: every face names a slot the game fills (Mesh3D.cs).
// `shieldarms` is a bare patch the game covers with the company's arms.
async (repo) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const FOOT = 'gen_brevon_foot.js', BOWS = 'gen_brevon_bows.js', RIDERS = 'gen_brevon_riders.js', MARCH = 'gen_brevon_march.js';
  // kit brevon_<name>: the file that builds it
  const KITS = {
    levy: FOOT, hedge: FOOT, bulwark: FOOT, shire: FOOT, stonewall: 'gen_brevon_stonewall.js', belfry: BOWS, rampart: BOWS,
    spur: RIDERS, ironspur: RIDERS, warspur: RIDERS, squire: RIDERS, sunsteel: RIDERS, oriflamme: 'gen_brevon_oriflamme.js',
    beacon: MARCH, ember: MARCH, wildfire: MARCH,
  };
  const LEVELS = ['', '__far', '__tiny'];
  // texture -> [the slot the game colours, the texture whose base is that slot's plain colour, a fixed colour for slot 0,
  // another texture whose pixels it borrows (the atlas's two rows are full)]
  const MATERIALS = {
    blue: [1, 'blue'], navy: [2, 'navy'], white: [14, 'white'], steel: [4, 'steel'], steeldk: [4, 'steel'], mail: [5, 'mail'],
    gold: [6, 'gold'], golddk: [6, 'gold'], leather: [7, 'leather'], leatherdk: [7, 'leather'], wood: [8, 'wood'], skin: [9, 'skin'],
    red: [13, 'red'], reddk: [13, 'red'], linen: [0, 'linen', [196, 180, 142]], russet: [0, 'russet', [118, 80, 56]], black: [0, null],
    soot: [0, null, [56, 50, 46], 'steeldk'],
  };
  const PAINTED = Object.keys(MATERIALS).filter(k => MATERIALS[k][1]);
  const FIRST_CELL = 112; // the atlas's last two rows of eight (Shading.cs)
  const START = { helm: 'helm', torso: 'torso', arms: 'uarm', legs: 'thigh', shield: 'shield', weapon: 'weapon', lance: 'weapon' };

  const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
  const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
  const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  const unit = a => { const l = Math.hypot(...a) || 1; return a.map(v => v / l); };

  /// A man standing straight, to cut limbs from. side -1: his right.
  const rest = side => ({
    side, shoulder: [side * 3.7, 21.3, 0], elbow: [side * 3.7, 16.4, 0], wrist: [side * 3.7, 12.5, 0.01],
    hip: [side * 1.8, 13.2, 0], knee: [side * 1.8, 6.6, 0], ankle: [side * 1.8, 1.7, 0],
  });

  // From the model (16 units a metre, his right at -X) into each part's own frame (his right at +X): Puppet3D's numbers.
  const torso = p => [-p[0] / 16 / 0.84, (p[1] / 16 - 0.16) / 0.96, p[2] / 16 / 0.88];
  const bone = (a, b, radial) => p => [(p[0] - a[0]) / 16 / radial, (a[1] - p[1]) / (a[1] - b[1]), (p[2] - a[2]) / 16 / radial];
  const pad = at => p => [-(p[0] - at[0]) / 16, (p[1] - at[1]) / 16, p[2] / 16];
  const shield = p => [-p[0] / 16 / 1.12, p[1] / 16 / 1.12, p[2] / 16];
  const frames = (model, J) => {
    const hand = [J.wrist[0], J.wrist[1] - 0.72, J.wrist[2]], g = model.grip;
    const grip = p => { const d = sub(p, g.at); return [dot(d, g.x) / 16, dot(d, g.y) / 16 + g.lift, dot(d, g.z) / 16]; };
    return {
      helm: p => [-p[0] / 16 / 0.88, (p[1] - model.head) / 16 / 0.88, p[2] / 16 / 0.88],
      collar: torso, chest: torso, skirt: torso, belt: torso,
      uarm: bone(J.shoulder, J.elbow, 0.85), farm: bone(J.elbow, hand, 0.85),
      thigh: bone(J.hip, J.knee, 0.86), shin: bone(J.knee, [J.ankle[0], 0, J.ankle[2]], 0.86),
      pad_l: pad(J.shoulder), pad_r: pad(J.shoulder),
      shield, shieldarms: shield, weapon: grip,
    };
  };

  /// One part's faces as IMSH triangles.
  const pack = (faces, frame) => {
    const verts = [];
    for (const f of faces) {
      // every frame mirrors the model, so the corners go round the other way
      const ps = f.ps.map(frame).reverse(), uvs = [...f.uvs].reverse();
      const out = f.ps.length === 4 ? cross(sub(f.ps[2], f.ps[0]), sub(f.ps[3], f.ps[1])) : cross(sub(f.ps[1], f.ps[0]), sub(f.ps[2], f.ps[0]));
      const ao = 0.88 + 0.12 * Math.max(0, Math.min(1, unit(out)[1] * 0.5 + 0.5));
      const n = unit(ps.length === 4 ? cross(sub(ps[2], ps[0]), sub(ps[3], ps[1])) : cross(sub(ps[1], ps[0]), sub(ps[2], ps[0])));
      const arms = f.tag.endsWith('arms');
      const [slot, plain, fixed, borrow] = arms ? [3, null] : MATERIALS[f.mat];
      const rgb = (slot === 0 ? fixed ?? [24, 20, 18] : [255, 255, 255]).map(v => Math.round(v * ao));
      const cell = plain || borrow ? FIRST_CELL + PAINTED.indexOf(borrow ?? f.mat) : -1;
      const q = x => Math.min(511, Math.max(0, Math.round(x / 64 * 256)));
      const aux = uv => cell < 0 ? 0 : (cell < 64 ? 1 : -1) * (1 + (cell & 63) + q(uv[0]) * 64 + q(uv[1]) * 32768);
      for (let i = 1; i + 1 < ps.length; i++)
        for (const k of [0, i, i + 1]) verts.push([...ps[k], ...n, slot, aux(uvs[k]), ...rgb]);
    }
    const buf = Buffer.alloc(verts.length * 36);
    verts.forEach((v, i) => {
      for (let k = 0; k < 8; k++) buf.writeFloatLE(v[k], i * 36 + k * 4);
      for (let k = 0; k < 3; k++) buf[i * 36 + 32 + k] = v[8 + k];
      buf[i * 36 + 35] = 255;
    });
    return buf;
  };

  const parts = [], tris = {};
  let canvases;
  for (const [name, file] of Object.entries(KITS)) {
    const kit = 'brevon_' + name;
    for (let level = 0; level < LEVELS.length; level++) {
      const sink = { level, faces: [], canvases: {} };
      const model = await eval(fs.readFileSync(dir + file, 'utf8'))(repo, sink, null, name);
      canvases = sink.canvases;
      for (const [slot, variants] of Object.entries(model.SLOTS))
        for (const [v, build] of Object.entries(variants)) {
          const byPart = new Map();
          const run = (J, keep) => {
            sink.faces = [];
            model.lib.into(START[slot]);
            build(J);
            const f = frames(model, J);
            const grouped = new Map();
            for (const face of sink.faces) {
              let name = face.tag;
              if (name === 'torso') name = face.ps.reduce((s, p) => s + p[1], 0) / face.ps.length < 14.2 ? 'skirt' : 'chest';
              if (name === 'pad') name = J.side > 0 ? 'pad_l' : 'pad_r';
              if (!keep(name)) continue;
              if (!f[name]) throw new Error(`${kit} ${slot} ${v}: no frame for '${name}'`);
              grouped.set(name, [...(grouped.get(name) ?? []), face]);
            }
            for (const [name, faces] of grouped) byPart.set(name, pack(faces, f[name]));
          };
          if (slot === 'arms') { run(rest(-1), () => true); run(rest(1), n => n === 'pad_l'); }
          else run(rest(-1), () => true);
          const owner = slot === 'lance' ? 'weapon' : slot;
          for (const [name, buf] of byPart) {
            parts.push([`kit_${kit}_${owner}_${v}_${name}${LEVELS[level]}`, buf]);
            const key = `${kit}${LEVELS[level]}`;
            tris[key] = (tris[key] ?? 0) + buf.length / 36 / 3 / 3; // a man wears one of the three
          }
        }
    }
  }

  const head = Buffer.alloc(12);
  head.write('IMSH'); head.writeUInt32LE(1, 4); head.writeUInt32LE(parts.length, 8);
  const chunks = [head];
  for (const [name, buf] of parts) {
    const n = Buffer.alloc(2 + name.length + 4);
    n.writeUInt16LE(name.length, 0); n.write(name, 2); n.writeUInt32LE(buf.length / 36, 2 + name.length);
    chunks.push(n, buf);
  }
  fs.writeFileSync(repo + '/Data/meshes/brevon.bin', Buffer.concat(chunks));

  // The textures as the game multiplies them over a slot's colour: texel / plain colour, mid grey = unchanged.
  const atlas = document.createElement('canvas'); atlas.width = 512; atlas.height = 128;
  const g = atlas.getContext('2d');
  g.fillStyle = 'rgb(128,128,128)'; g.fillRect(0, 0, 512, 128);
  PAINTED.forEach((key, i) => {
    const base = canvases[MATERIALS[key][1]].base;
    const plain = [1, 3, 5].map(k => parseInt(base.slice(k, k + 2), 16));
    const img = canvases[key].canvas.getContext('2d').getImageData(0, 0, 64, 64);
    for (let o = 0; o < img.data.length; o += 4)
      for (let k = 0; k < 3; k++) img.data[o + k] = Math.min(255, Math.round(img.data[o + k] / plain[k] * 128));
    g.putImageData(img, (i % 8) * 64, Math.floor(i / 8) * 64);
  });
  fs.writeFileSync(repo + '/Data/meshes/brevon_tex.png', atlas.toDataURL().split(',')[1], 'base64');

  return { parts: parts.length, trianglesAMan: Object.fromEntries(Object.entries(tris).map(([k, v]) => [k, Math.round(v)])) };
}

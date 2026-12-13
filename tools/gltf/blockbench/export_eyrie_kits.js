// The Eyries' Blockbench troops (gen_eyrie*.js; preview_eyrie.js shows them) cut into the parts the game poses, by
// export_brevon_kits.js, and their horses cut into the game horse's body, neck and head (its legs and tail stay the
// game's). Run in Blockbench through its MCP server (risky_eval); the open project is not touched:
//   eval(requireNativeModule('fs').readFileSync('<repo>/tools/gltf/blockbench/export_eyrie_kits.js','utf8'))('<repo>')
// Writes Data/meshes/eyrie.bin (kit_eyrie_<kit>_..., kit_eyriehorse_<horse>_...) and eyrie_tex.png: two feather
// textures, which go into the two cells of the atlas nobody else uses (Mesh3D.Kits.cs). Everything else borrows pixels.
async (repo) => {
  const fs = requireNativeModule('fs');
  const SHARED = 'gen_eyrie.js', BOWS = 'gen_eyrie_bows.js', LINES = 'gen_eyrie_lines.js', NOBLES = 'gen_eyrie_nobles.js';
  const sabre = [LINES, 'shrike'];
  const kits = {
    eyas: SHARED,
    // the bows put them up for a thin curved sword
    kestrel: { file: BOWS, blade: sabre }, goshawk: { file: BOWS, blade: sabre }, peregrine: { file: BOWS, blade: sabre },
    talon: LINES, lancer: LINES, shrike: LINES, butcher: LINES,
    // the nobles are modelled with the wing blade in hand; each takes a bow from the bow line
    heir: { file: NOBLES, bow: [BOWS, 'goshawk'] }, gyrfalcon: { file: NOBLES, bow: [BOWS, 'peregrine'] },
    stormwing: { file: SHARED, bow: [BOWS, 'peregrine'] },
  };
  // as in export_brevon_kits.js: [the slot the game colours, the texture whose base is its plain colour, the colour of
  // slot 0, another texture whose pixels it borrows]. Slots 11 and 12 are the horse's coat and mane.
  const materials = {
    plume: [0, 'plume', [232, 225, 207]], barred: [0, 'barred', [184, 156, 116]], slate: [0, null, [68, 71, 83], 'plume'],
    bone: [0, null, [217, 203, 166], 'skin'], dun: [11, null, null, 'leather'], grey: [11, null, null, 'linen'], mane: [12, null, null, 'plume'],
  };
  // which kit's horse each horse is
  const HORSES = { young: [SHARED, 'eyas'], hunt: [BOWS, 'kestrel'], butcher: [LINES, 'butcher'], grey: [BOWS, 'peregrine'], light: [NOBLES, 'heir'], full: [SHARED, 'stormwing'] };

  // From the model into the game horse's parts (Puppet3D.DrawHorse3D): the body about (0, 0.85, 0), its saddle at the
  // game's height; the neck along its bone, base to poll; the head from the poll toward the muzzle.
  const body = p => [-p[0] / 16, p[1] / 16 - 1.157, (p[2] + 0.7) / 16];
  const along = (a, b) => { const l = Math.hypot(b[0] - a[0], b[1] - a[1]); return { l, d: [(b[0] - a[0]) / l, (b[1] - a[1]) / l] }; };
  const NECK = [20.2, 8.6], POLL = [31.6, 15.4], MUZZLE = [25.8, 22.0]; // (y, z)
  const n = along(NECK, POLL), h = along(POLL, MUZZLE);
  const neck = p => [-p[0] / 16, ((p[1] - NECK[0]) * n.d[0] + (p[2] - NECK[1]) * n.d[1]) / n.l, (-(p[1] - NECK[0]) * n.d[1] + (p[2] - NECK[1]) * n.d[0]) / 16];
  const head = p => [-p[0] / 16, ((p[1] - POLL[0]) * h.d[1] - (p[2] - POLL[1]) * h.d[0]) / 16, ((p[1] - POLL[0]) * h.d[0] + (p[2] - POLL[1]) * h.d[1]) / 16];
  const PARTS = { hbody: ['body', body], hneck: ['neck', neck], hhead: ['head', head] };

  const extra = async ({ pack, canvases, load, LEVELS }) => {
    const parts = [];
    for (const [horse, [file, kit]] of Object.entries(HORSES))
      for (let level = 0; level < LEVELS.length; level++) {
        const sink = { level, faces: [], canvases: {} };
        const model = await load(file)(repo, sink, null, kit);
        Object.assign(canvases, sink.canvases);
        sink.faces = [];
        model.mount();
        for (const [tag, [name, frame]] of Object.entries(PARTS)) {
          const faces = sink.faces.filter(f => f.tag === tag);
          // on a horse the red is not the army's accent: it stays red
          if (faces.length) parts.push([`kit_eyriehorse_${horse}_${name}${LEVELS[level]}`, pack(faces, frame, { red: [0, 'red', [166, 40, 34]], reddk: [0, 'red', [108, 26, 24]] })]);
        }
      }
    return parts;
  };

  return eval(fs.readFileSync(repo + '/tools/gltf/blockbench/export_brevon_kits.js', 'utf8'))(repo, { name: 'eyrie', kits, materials, own: ['plume', 'barred'], cells: [103, 111], extra });
}

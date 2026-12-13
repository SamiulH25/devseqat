// Run via Blockbench MCP. Build in a fresh tab, leaving the user's existing projects intact.
// Optional second argument: { main: '#32736a', second: '#f3cb79' }.
// Third argument 0, 1 or 2 builds the entire roster in that make instead of the hero pair.
// Pass 'mix' to preview independently selected equipment on each troop.
async (repo, colours, variant = null) => {
  if (!newProject(Formats.free)) throw Error('Could not create a free project');
  const roster = variant !== null;
  Project.name = roster ? 'qadir_roster_' + (variant === 'mix' ? 'mix' : 'abc'[variant]) + (colours ? '_custom' : '') : colours ? 'qadir_custom' : 'qadir_heroes';
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  const lib = load('bb_brevon_lib.js')(null);
  const { add, mul, norm, part } = lib;
  const shared = await load('gen_qadir.js')(repo, null, lib, colours);
  const out = repo + '/.shots/qadir_blockbench/' + (roster ? Project.name + '/' : '');
  const tris = ms => ms.reduce((s, x) => s + Object.values(x.faces).reduce((t, f) => t + f.vertices.length - 2, 0), 0);
  const renderer = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
  renderer.setClearColor(0x565b66);
  const shot = (file, w, h, target, way, dist) => {
    if (!roster) Canvas.updateAll();
    renderer.setSize(w, h);
    const span = dist * 0.26;
    const cam = roster ? new THREE.OrthographicCamera(-span * w / h, span * w / h, span, -span, 1, 3000)
      : new THREE.PerspectiveCamera(30, w / h, 1, 3000);
    cam.position.set(...add(target, mul(norm(way), dist)));
    cam.lookAt(new THREE.Vector3(...target));
    Project.model_3d.updateMatrixWorld(true);
    renderer.render(Project.model_3d, cam);
    fs.mkdirSync(file.slice(0, file.lastIndexOf('/')), { recursive: true });
    fs.writeFileSync(file, renderer.domElement.toDataURL().split(',')[1], 'base64');
  };
  const counts = {};
  const rows = roster ? {
    infantry: ['levy', 'gatefoot', 'warden'], ranged: ['slinger', 'archer', 'scout', 'rider'],
    glass: ['runner', 'potter', 'fire', 'crew'], college: ['cadet', 'provost', 'proofmaster'],
    scholars: ['student', 'reader', 'astrologer'], rimal: ['nomad', 'skirmisher', 'raider'],
  } : { heroes: ['fire', 'proofmaster'] };
  const lines = load('gen_qadir_lines.js')(lib, shared);
  const groups = [];
  for (const [row, names] of Object.entries(rows)) {
    const y = -48 * groups.length;
    const members = [];
    for (const [i, name] of names.entries()) {
      const x = (i - (names.length - 1) / 2) * 18;
      const slots = !roster ? shared.hero(x > 0) : variant === 'mix'
        ? lines.mix(name, { helm: (i + 1) % 3, coat: (i + 2) % 3, arms: i % 3, legs: (i + 1) % 3,
            ...(row === 'infantry' ? { roundel: (i + 2) % 3 } : {}) })
        : lines.make(name, variant);
      const parts = Object.entries(slots).map(([slot, build]) => part(name + '_' + slot, [x, y, 0], build));
      counts[name] = tris(parts);
      members.push(...parts);
    }
    groups.push({ row, y, members, width: names.length * 520 + (row === 'infantry' ? 240 : 0) });
  }
  if (roster) {
    const tack = load('gen_qadir_tack.js')(lib, shared, variant === 'mix' ? 1 : variant);
    const y = -48 * groups.length;
    const members = Object.entries(tack).map(([name, build], i) => part('tack_' + name, [(i - 1) * 39, y, 0], build));
    groups.push({ row: 'tack', y, members, width: 2460 });
  }
  // Keep only the active paints, not the parent kits' identically named defaults.
  const used = new Set(Mesh.all.flatMap(m => Object.values(m.faces).map(f => f.texture)));
  for (const tex of [...Texture.all]) if (!used.has(tex.uuid)) tex.remove(true);
  await new Promise(resolve => setTimeout(resolve, 250));
  if (roster) {
    Canvas.updateAll();
    for (const { row, y, members, width } of groups) {
      for (const m of Mesh.all) m.mesh.visible = members.includes(m);
      const tack = row === 'tack';
      shot(out + row + '.png', width, 1080, [0, y + 16, 0], tack ? [0.44, 0.19, 1] : [-0.18, 0.09, 1], tack ? 119 : 73);
    }
    for (const m of Mesh.all) m.mesh.visible = true;
  } else {
    shot(out + (colours ? 'custom.png' : 'heroes.png'), 1500, 1400, [0, 16, 0], [-0.22, 0.14, 1], 72);
    shot(out + (colours ? 'custom_back.png' : 'back.png'), 1500, 1400, [0, 16, 0], [0.42, 0.18, -1], 72);
  }
  renderer.dispose();
  fs.writeFileSync(out + Project.name + '.bbmodel', Codecs.project.compile());
  return counts;
}

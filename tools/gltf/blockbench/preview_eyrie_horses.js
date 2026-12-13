// The Eyries' six horses (`mount` in gen_eyrie.js) built alone in Blockbench to look at. Run through its MCP server
// (risky_eval) with a "free" project open; the project is cleared.
//   eval(requireNativeModule('fs').readFileSync('<repo>/tools/gltf/blockbench/preview_eyrie_horses.js','utf8'))('<repo>', ['young'], 'dir')
// (all six if none is named; `dir` is the folder under .shots, default eyrie_horses)
// For each horse, in .shots/<dir>/<horse>/: side, front, back (three-quarters), head (close, front three-quarters),
// seat (from above and behind: the saddle cloth) and rider (the kit's own man up, side). Returns the triangle count of
// each horse's body, neck and head: what the game draws (the legs and tail are its own).
async (repo, names = null, out = 'eyrie_horses') => {
  const SHARED = 'gen_eyrie.js', BOWS = 'gen_eyrie_bows.js', LINES = 'gen_eyrie_lines.js', NOBLES = 'gen_eyrie_nobles.js';
  // which kit's horse each horse is (the same table as export_eyrie_kits.js)
  const HORSES = { young: [SHARED, 'eyas'], hunt: [BOWS, 'kestrel'], butcher: [LINES, 'butcher'], grey: [BOWS, 'peregrine'], light: [NOBLES, 'heir'], full: [SHARED, 'stormwing'] };
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  const lib = load('bb_brevon_lib.js')(null);
  const { add, mul, norm, part } = lib;
  const SADDLE = 11.9; // as preview_eyrie.js: how far up the saddle lifts the man
  const tris = m => Object.values(m.faces).reduce((t, f) => t + f.vertices.length - 2, 0);
  const renderer = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
  renderer.setClearColor(0x565b66);
  const shot = (file, w, h, target, way, dist) => {
    Canvas.updateAll();
    renderer.setSize(w, h);
    const cam = new THREE.PerspectiveCamera(30, w / h, 1, 3000);
    cam.position.set(...add(target, mul(norm(way), dist)));
    cam.lookAt(new THREE.Vector3(...target));
    Project.model_3d.updateMatrixWorld(true);
    renderer.render(Project.model_3d, cam);
    fs.mkdirSync(file.slice(0, file.lastIndexOf('/')), { recursive: true });
    fs.writeFileSync(file, renderer.domElement.toDataURL().split(',')[1], 'base64');
  };
  const done = {};
  for (const name of names ?? Object.keys(HORSES)) {
    const [file, kit] = HORSES[name];
    const m = await load(file)(repo, null, lib, kit);
    const shots = `${repo}/.shots/${out}/${name}/`;
    const horse = part(name + '_horse', [0, 0, 0], m.mount);
    done[name] = tris(horse);
    shot(shots + 'side.png', 1100, 900, [0, 19, 3], [-1, 0.04, 0.02], 112);
    shot(shots + 'front.png', 1100, 900, [0, 20, 4], [-0.75, 0.16, 1], 108);
    shot(shots + 'back.png', 1100, 900, [0, 20, 0], [0.7, 0.2, -1], 112);
    shot(shots + 'head.png', 1100, 900, [0, 29, 18], [-1, 0.12, 0.6], 44);
    shot(shots + 'seat.png', 1100, 900, [0, 20, -2], [-0.5, 1, -0.7], 100);
    horse.remove();
    // the kit's own man up, to see the horse as the game shows it
    const man = Object.entries(m.SLOTS).map(([slot, variants]) => part(`man_${slot}`, [0, SADDLE, -1.0], () => {
      if (slot === 'arms' || slot === 'legs') { variants.a(m.SEAT.R); variants.a(m.SEAT.L); } else variants.a();
    }));
    const mount = part(name + '_horse', [0, 0, 0], m.mount);
    shot(shots + 'rider.png', 1100, 1100, [-2, 26, 2], [-1, 0.06, 0.03], 135);
    man.forEach(x => x.remove());
    mount.remove();
  }
  Canvas.updateAll();
  renderer.dispose();
  renderer.forceContextLoss();
  return done;
}

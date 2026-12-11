// Builds Brevon's troops (docs/pre-demo/TROOP_DESIGN.md) in Blockbench to look at. Run through its MCP server
// (risky_eval) with a "free" project open; the project is cleared.
//   eval(requireNativeModule('fs').readFileSync('<repo>/tools/gltf/blockbench/preview_brevon.js','utf8'))('<repo>', ['levy'])
// For each kit named (all of them if none): production/brevon_<kit>.bbmodel, with the three sets side by side, a mesh a
// part, named <slot>_<a|b|c>; renders of the sets and of mixed men in .shots/brevon_blockbench/<kit>/.
// `tree` renders one man of every troop, laid out as the tree is.
async (repo, names = null, tree = false) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  const lib = load('bb_brevon_lib.js')(null);
  const { add, mul, norm, part } = lib;
  await new Promise(done => setTimeout(done, 800)); // the textures load on their own time

  const KITS = {
    levy: 'gen_brevon_foot.js', hedge: 'gen_brevon_foot.js', bulwark: 'gen_brevon_foot.js', shire: 'gen_brevon_foot.js', stonewall: 'gen_brevon_stonewall.js',
    belfry: 'gen_brevon_bows.js', rampart: 'gen_brevon_bows.js',
    spur: 'gen_brevon_riders.js', ironspur: 'gen_brevon_riders.js', warspur: 'gen_brevon_riders.js',
    squire: 'gen_brevon_riders.js', sunsteel: 'gen_brevon_riders.js', oriflamme: 'gen_brevon_oriflamme.js',
    beacon: 'gen_brevon_march.js', ember: 'gen_brevon_march.js', wildfire: 'gen_brevon_march.js',
  };
  const model = name => load(KITS[name])(repo, null, lib, name);
  const man = (m, choice, at, tag) => Object.entries(m.SLOTS).map(([slot, variants]) => {
    const v = choice[slot] ?? choice.weapon;
    return part(tag ? `${tag}_${slot}_${v}` : `${slot}_${v}`, at, () => {
      if (slot === 'arms' || slot === 'legs') { variants[v](m.R); variants[v](m.L); }
      else variants[v]();
    });
  });
  const all = (m, v) => Object.fromEntries(Object.keys(m.SLOTS).map(k => [k, v]));
  const tris = ms => ms.reduce((s, x) => s + Object.values(x.faces).reduce((t, f) => t + f.vertices.length - 2, 0), 0);

  const renderer = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
  renderer.setClearColor(0x565b66);
  /// A picture of what is there: looking at `target` from `way`, `dist` off.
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
  const clear = ms => ms.forEach(m => m.remove());
  const shots = repo + '/.shots/brevon_blockbench/';

  const done = {};
  for (const name of names ?? Object.keys(KITS)) {
    const m = await model(name);
    const mounted = !!m.SLOTS.lance;
    const sets = ['a', 'b', 'c'].map((v, i) => man(m, all(m, v), [(i - 1) * 24, 0, 0], ''));
    const mid = mounted ? 22 : 18;
    shot(`${shots}${name}/sets.png`, 1500, 1000, [-1, mid, 0], [-0.25, 0.16, 1], mounted ? 140 : 125);
    shot(`${shots}${name}/sets_back.png`, 1500, 1000, [-1, mid, 0], [0.4, 0.16, -1], mounted ? 140 : 125);
    done[name] = sets.map(tris);
    if (!['stonewall', 'oriflamme'].includes(name)) fs.writeFileSync(`${dir}production/brevon_${name}.bbmodel`, Codecs.project.compile());
    clear(sets.flat());
  }
  if (tree) {
    // columns are tiers I to V, rows the lines
    const TREE = [['levy', 1, 2], ['hedge', 2, 0], ['bulwark', 3, 0], ['shire', 2, 1], ['stonewall', 3, 1], ['belfry', 2, 2], ['rampart', 3, 2],
      ['spur', 2, 3], ['ironspur', 3, 3], ['warspur', 4, 3], ['squire', 3, 4], ['sunsteel', 4, 4], ['oriflamme', 5, 4], ['beacon', 1, 5], ['ember', 2, 5], ['wildfire', 3, 5]];
    const every = [];
    for (const [name, tier, line] of TREE) {
      const m = await model(name);
      every.push(...man(m, all(m, 'a'), [(tier - 3) * 28, (5 - line) * 46, 0], name));
    }
    shot(`${shots}tree.png`, 1500, 2750, [0, 135, 0], [-0.12, 0.04, 1], 575);
    clear(every);
  }
  Canvas.updateAll();
  renderer.dispose();
  renderer.forceContextLoss();
  return done;
}

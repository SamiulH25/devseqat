// Builds Vespra's troops (gen_vespra*.js; docs/pre-demo/TROOP_DESIGN.md) in Blockbench to look at. Run through its MCP server
// (risky_eval) with a "free" project open; the project is cleared.
//   eval(requireNativeModule('fs').readFileSync('<repo>/tools/gltf/blockbench/preview_vespra.js','utf8'))('<repo>', ['militia'])
// (all of them if none is named; a third argument `true` also lays the whole tree out)
// For each kit named, in .shots/vespra_blockbench/<kit>/: its three sets (front and back), mixed men, and every slot's makes;
// production/vespra_<kit>.bbmodel holds the three sets, a mesh a part. .shots/vespra_blockbench/tree.png is one man of each.
async (repo, names = null, tree = false) => {
  const KITS = {
    militia: 'gen_vespra.js', ward: 'gen_vespra.js', greatsword: 'gen_vespra.js', roseblade: 'gen_vespra.js',
    billman: 'gen_vespra_pole.js', partisan: 'gen_vespra_pole.js', bowman: 'gen_vespra_pole.js', longbow: 'gen_vespra_pole.js',
    hobilar: 'gen_vespra_horse.js', lancer: 'gen_vespra_horse.js',
    cadet: 'gen_vespra_flame.js', squire: 'gen_vespra_flame.js', knight: 'gen_vespra_flame.js',
  };
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  const lib = load('bb_brevon_lib.js')(null);
  const { add, mul, norm, part } = lib;
  await new Promise(done => setTimeout(done, 800)); // the textures load on their own time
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
  const shots = repo + '/.shots/vespra_blockbench/';
  const MIXES = [['a', 'b', 'c', 'a', 'b', 'c'], ['b', 'c', 'a', 'c', 'a', 'b'], ['c', 'a', 'b', 'b', 'c', 'a'], ['a', 'c', 'b', 'a', 'c', 'b'], ['b', 'a', 'c', 'c', 'b', 'a']];

  const done = {};
  for (const name of names ?? Object.keys(KITS)) {
    const m = await model(name);
    const mounted = !!m.SLOTS.lance;
    const sets = ['a', 'b', 'c'].map((v, i) => man(m, all(m, v), [(i - 1) * 24, 0, 0], ''));
    const mid = mounted ? 22 : 18;
    shot(`${shots}${name}/sets.png`, 1500, 1000, [-1, mid, 0], [-0.25, 0.16, 1], mounted ? 140 : 125);
    shot(`${shots}${name}/sets_back.png`, 1500, 1000, [-1, mid, 0], [0.4, 0.16, -1], mounted ? 140 : 125);
    shot(`${shots}${name}/heads.png`, 1500, 600, [-1, mounted ? 29 : 23.5, 0], [-1, 0.14, 0.3], 62);
    done[name] = sets.map(tris);
    fs.writeFileSync(`${dir}production/vespra_${name}.bbmodel`, Codecs.project.compile());
    clear(sets.flat());
    const slots = Object.keys(m.SLOTS);
    const mixed = MIXES.flatMap((mix, i) => man(m, Object.fromEntries(slots.map((k, j) => [k, mix[j % mix.length]])), [(i - 2) * 18, 0, 0], 'mix' + i));
    shot(`${shots}${name}/mixes.png`, 1800, 800, [-1, mounted ? 20 : 15, 0], [-0.25, 0.18, 1], mounted ? 140 : 135);
    clear(mixed);
  }
  if (tree) {
    // columns are tiers I to V, rows the lines
    const TREE = [['militia', 1, 0], ['ward', 2, 0], ['greatsword', 3, 0], ['roseblade', 4, 0], ['billman', 2, 1], ['partisan', 3, 1],
      ['bowman', 2, 2], ['longbow', 3, 2], ['hobilar', 2, 3], ['lancer', 3, 3], ['cadet', 3, 4], ['squire', 4, 4], ['knight', 5, 4]];
    const every = [];
    for (const [name, tier, line] of TREE) {
      if (!KITS[name]) continue;
      let m; try { m = await model(name); } catch (e) { continue; }
      every.push(...man(m, all(m, 'a'), [(tier - 3) * 28, (4 - line) * 46, 0], name));
    }
    shot(`${shots}tree.png`, 1500, 1800, [0, 100, 0], [-0.12, 0.04, 1], 470);
    clear(every);
  }
  Canvas.updateAll();
  renderer.dispose();
  renderer.forceContextLoss();
  return done;
}

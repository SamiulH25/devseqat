// Builds Skar's troops (gen_skar.js) in Blockbench to look at. Run through its MCP server (risky_eval) with a "free"
// project open; the project is cleared.
//   eval(requireNativeModule('fs').readFileSync('<repo>/tools/gltf/blockbench/preview_skar.js','utf8'))('<repo>', ['gatesplitter'])
// (all of them if none is named)
// For each kit named: production/skar_<kit>.bbmodel with the three sets side by side, a mesh a part, named
// <slot>_<a|b|c>; renders of the sets (front and back) and of mixed men in .shots/skar_blockbench/<kit>/, and one man
// of each in .shots/skar_blockbench/tree/<kit>.png.
async (repo, names = null) => {
  const KITS = {
    kinsman: 'gen_skar_foot.js', treefeller: 'gen_skar_foot.js', gatesplitter: 'gen_skar.js', reaver: 'gen_skar_foot.js',
    sleet: 'gen_skar_shields.js', hailbreaker: 'gen_skar_shields.js',
    hamstringer: 'gen_skar_foot.js', horsereaper: 'gen_skar_foot.js',
    tusksworn: 'gen_skar_riders.js', ironbristle: 'gen_skar_riders.js', winterbear: 'gen_skar.js',
    snare: 'gen_skar_holt.js', deadfall: 'gen_skar_holt.js', widowmaker: 'gen_skar_holt.js',
  };
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  const lib = load('bb_brevon_lib.js')(null);
  const { add, mul, norm, part } = lib;
  const man = (m, choice, at, tag) => Object.entries(m.SLOTS).map(([slot, variants]) => {
    const v = choice[slot];
    return part(tag ? `${tag}_${slot}_${v}` : `${slot}_${v}`, at, () => {
      if (slot === 'arms' || slot === 'legs') { variants[v](m.R); variants[v](m.L); }
      else variants[v]();
    });
  });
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
  const done = {};
  for (const name of names ?? Object.keys(KITS)) {
    const m = await load(KITS[name])(repo, null, lib, name);
    const shots = `${repo}/.shots/skar_blockbench/${name}/`;
    const all = v => Object.fromEntries(Object.keys(m.SLOTS).map(k => [k, v]));
    const MIXES = [['a', 'b', 'c', 'a', 'b'], ['c', 'a', 'b', 'c', 'a'], ['b', 'c', 'a', 'b', 'c']];
    const mixed = MIXES.map((mix, i) => man(m, Object.fromEntries(Object.keys(m.SLOTS).map((k, j) => [k, mix[j % mix.length]])), [(i - 1) * 30, 0, 0], 'mix' + i));
    shot(shots + 'mixes.png', 1700, 1000, [0, 18, 0], [-0.25, 0.16, 1], 108);
    mixed.flat().forEach(x => x.remove());
    const sets = ['a', 'b', 'c'].map((v, i) => man(m, all(v), [(i - 1) * 30, 0, 0], ''));
    shot(shots + 'sets.png', 1700, 1000, [0, 18, 0], [-0.25, 0.16, 1], 108);
    shot(shots + 'sets_back.png', 1700, 1000, [0, 18, 0], [0.4, 0.16, -1], 108);
    shot(shots + 'front.png', 800, 1000, [-30, 18, 0], [-0.3, 0.1, 1], 75);
    done[name] = sets.map(tris);
    fs.writeFileSync(`${dir}production/skar_${name}.bbmodel`, Codecs.project.compile());
    sets.flat().forEach(x => x.remove());
    const one = man(m, all('a'), [0, 0, 0], 'one');
    shot(`${repo}/.shots/skar_blockbench/tree/${name}.png`, 700, 800, [0, 21.5, 0], [-0.3, 0.1, 1], 100);
    one.forEach(x => x.remove());
  }
  Canvas.updateAll();
  renderer.dispose();
  renderer.forceContextLoss();
  return done;
}

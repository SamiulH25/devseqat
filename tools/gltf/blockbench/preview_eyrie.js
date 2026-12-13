// Builds the Eyries' troops (gen_eyrie.js) in Blockbench to look at. Run through its MCP server (risky_eval) with a "free"
// project open; the project is cleared.
//   eval(requireNativeModule('fs').readFileSync('<repo>/tools/gltf/blockbench/preview_eyrie.js','utf8'))('<repo>', ['eyas'])
// (all of them if none is named)
// For each kit named, in .shots/eyrie_blockbench/<kit>/: its three sets on foot (front and back), three mixed riders, and
// one rider from the front, side and back. production/eyrie_<kit>.bbmodel holds the three sets, a mesh a part.
// .shots/eyrie_blockbench/tree/<kit>.png is one rider, every kit framed alike.
async (repo, names = null) => {
  const KITS = {
    eyas: 'gen_eyrie.js',
    kestrel: 'gen_eyrie_bows.js', goshawk: 'gen_eyrie_bows.js', peregrine: 'gen_eyrie_bows.js',
    talon: 'gen_eyrie_lines.js', lancer: 'gen_eyrie_lines.js', shrike: 'gen_eyrie_lines.js', butcher: 'gen_eyrie_lines.js',
    heir: 'gen_eyrie_nobles.js', gyrfalcon: 'gen_eyrie_nobles.js', stormwing: 'gen_eyrie.js',
  };
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  const lib = load('bb_brevon_lib.js')(null);
  const { add, mul, norm, part } = lib;
  const SADDLE = 11.9; // how far up the saddle lifts him
  const man = (m, choice, at, tag, seated = false) => Object.entries(m.SLOTS).map(([slot, variants]) => {
    const v = choice[slot];
    return part(tag ? `${tag}_${slot}_${v}` : `${slot}_${v}`, at, () => {
      if (slot === 'arms' || slot === 'legs') { const J = seated ? m.SEAT : m; variants[v](J.R); variants[v](J.L); }
      else variants[v]();
    });
  });
  const rider = (m, choice, at, tag) => [part(tag + '_horse', at, m.mount), ...man(m, choice, add(at, [0, SADDLE, -1.0]), tag, true)];
  const tris = ms => ms.reduce((s, x) => s + Object.values(x.faces).reduce((t, f) => t + f.vertices.length - 2, 0), 0);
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
  for (const name of names ?? Object.keys(KITS)) {
    const m = await load(KITS[name])(repo, null, lib, name);
    const shots = `${repo}/.shots/eyrie_blockbench/${name}/`;
    const all = v => Object.fromEntries(Object.keys(m.SLOTS).map(k => [k, v]));
    const wide = name === 'stormwing' ? 44 : 30;
    const sets = ['a', 'b', 'c'].map((v, i) => man(m, all(v), [(i - 1) * wide, 0, 0], ''));
    const far = name === 'stormwing' ? 190 : 120;
    shot(shots + 'sets.png', 1600, 900, [-4, 21, 0], [-0.2, 0.14, 1], far);
    shot(shots + 'sets_back.png', 1600, 900, [0, 21, 0], [0.3, 0.16, -1], far);
    done[name] = sets.map(tris);
    fs.writeFileSync(`${dir}production/eyrie_${name}.bbmodel`, Codecs.project.compile());
    sets.flat().forEach(x => x.remove());
    const one = rider(m, all('a'), [0, 0, 0], 'one');
    shot(shots + 'hero.png', 1200, 1200, [-5, 28, 2], [-0.75, 0.2, 1], 138);
    shot(shots + 'side.png', 1200, 1100, [-2, 28, 0], [-1, 0.08, 0.04], 140);
    shot(shots + 'back.png', 1200, 1100, [0, 26, 0], [0.6, 0.22, -1], 122);
    shot(`${repo}/.shots/eyrie_blockbench/tree/${name}.png`, 800, 900, [-4, 27, 2], [-0.75, 0.2, 1], 132);
    one.forEach(x => x.remove());
    const three = [['a', 'b', 'c', 'a', 'b'], ['c', 'a', 'b', 'c', 'a'], ['b', 'c', 'a', 'b', 'c']].map((mix, i) =>
      rider(m, Object.fromEntries(Object.keys(m.SLOTS).map((k, j) => [k, mix[j % mix.length]])), [(i - 1) * (wide + 8), 0, 0], 'mix' + i));
    shot(shots + 'riders.png', 1700, 900, [-5, 27, 0], [-0.4, 0.18, 1], far + 45);
    three.flat().forEach(x => x.remove());
  }
  Canvas.updateAll();
  renderer.dispose();
  renderer.forceContextLoss();
  return done;
}

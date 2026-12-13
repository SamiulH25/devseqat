// The knight orders' troops (gen_orders.js) rendered to look at: a picture an order, ranks IV to VI left to right, weapons
// left out (they are Data/weapons.json's). Run through Blockbench's MCP server (risky_eval); it opens a project of its own.
//   eval(requireNativeModule('fs').readFileSync('<repo>/tools/gltf/blockbench/preview_orders.js','utf8'))('<repo>')
// Writes .shots/orders_blockbench/<order>.png and <order>_back.png.
async (repo, only = null) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  newProject(Formats.free);
  const lib = load('bb_brevon_lib.js')(null);
  const { add, mul, norm, part, paint, speckle } = lib;
  await new Promise(done => setTimeout(done, 800));
  // the exporter's own stuffs, and each realm's colours for the army's cloth
  const own = {};
  for (const [, k, r, g, b] of fs.readFileSync(dir + 'export_orders.js', 'utf8').matchAll(/(\w+): own\(\[(\d+), (\d+), (\d+)\]/g)) own[k] = '#' + [r, g, b].map(v => (+v).toString(16).padStart(2, '0')).join('');
  const colours = { pyre: ['#2c55a4', '#1b2f66'], wolf: ['#2f6b45', '#1d432b'], wing: ['#23858c', '#155358'], pearl: ['#70409a', '#472860'] };
  const flat = (key, name, base) => paint(key, name, base, px => speckle(px, 220, [0.93, 1.07]));
  const troops = fs.readFileSync(repo + '/Data/troops.json', 'utf8');
  const E = await load('gen_eyrie.js')(repo, null, lib, 'eyas');
  const SADDLE = 11.9;
  const man = (m, at, tag, seated) => Object.entries(m.SLOTS).filter(([k, v]) => v && (k !== 'shield' || m.shield)).map(([slot, variants]) =>
    part(tag + '_' + slot, at, () => {
      const make = variants.a;
      if (slot === 'arms' || slot === 'legs') { const J = seated ? E.SEAT : E; make(J.R); make(J.L); } else make();
    }));
  const renderer = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
  renderer.setClearColor(0x565b66);
  const shot = (file, target, way, dist) => {
    Canvas.updateAll();
    renderer.setSize(2100, 1100);
    const cam = new THREE.PerspectiveCamera(30, 2100 / 1100, 1, 3000);
    cam.position.set(...add(target, mul(norm(way), dist)));
    cam.lookAt(new THREE.Vector3(...target));
    Project.model_3d.updateMatrixWorld(true);
    renderer.render(Project.model_3d, cam);
    fs.mkdirSync(file.slice(0, file.lastIndexOf('/')), { recursive: true });
    fs.writeFileSync(file, renderer.domElement.toDataURL().split(',')[1], 'base64');
  };
  const done = [];
  for (const order of only ?? Object.keys(colours)) {
    const models = [];
    for (const rank of [1, 2, 3]) {
      // only the troops that carry one in the game show a shield (Data/troops.json)
      const m = await load('gen_orders.js')(repo, null, lib, order + rank);
      models.push({ ...m, shield: troops.includes(`order_${order}${rank}_shield`) });
    }
    for (const [k, c] of Object.entries(own)) flat(k, 'm0_' + k, c);
    flat('blue', 'm1_' + order, colours[order][0]);
    flat('navy', 'm2_' + order, colours[order][1]);
    await new Promise(d => setTimeout(d, 800));
    const mounted = models.map(m => !!m.mount);
    const gap = order === 'wing' ? 42 : 34;
    const built = models.flatMap((m, i) => {
      const at = [(i - 1) * gap, 0, 0];
      return mounted[i] ? [part('h' + i, at, m.mount), ...man(m, add(at, [0, SADDLE, -1]), 'r' + i, true)] : man(m, at, 'f' + i, false);
    });
    const high = mounted.some(Boolean), mid = high ? 25 : 20, far = order === 'wing' ? 235 : high ? 200 : 165;
    const shots = repo + '/.shots/orders_blockbench/';
    shot(shots + order + '.png', [0, mid, 0], [-0.45, 0.14, 1], far);
    shot(shots + order + '_back.png', [0, mid, 0], [0.55, 0.2, -1], far);
    built.forEach(x => x.remove());
    done.push(order);
  }
  renderer.dispose();
  renderer.forceContextLoss();
  return done;
}

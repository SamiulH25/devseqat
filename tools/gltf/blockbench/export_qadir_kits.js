// Run through Blockbench MCP as for export_eyrie_kits.js. Reuse the existing atlas.
async repo => {
  const fs = requireNativeModule('fs');
  const load = file => eval(fs.readFileSync(repo + '/tools/gltf/blockbench/' + file + '.js','utf8'));
  const sink = { level: 0, faces: [], canvases: {} };
  const lib = load('bb_brevon_lib')(sink);
  const shared = await load('gen_qadir')(repo,sink,lib);
  const names = Object.keys(load('gen_qadir_lines')(lib,shared).tiers);
  const materials = {};
  for (const [key, borrow] of Object.entries({ ink:'navy', ivory:'white', brass:'golddk', glass:'steeldk', iron:'steeldk', fold:'navy', lens:'steeldk', glint:'steel', slate:'navy' })) {
    const base = sink.canvases[key].base;
    materials[key] = [0, null, [1,3,5].map(i => parseInt(base.slice(i,i+2),16)), borrow];
  }
  const extra = ({ pack, LEVELS }) => {
    const parts = [];
    LEVELS.forEach((suffix,level) => {
      const s = { level, faces: [], canvases: {} }, l = load('bb_brevon_lib')(s);
      for (const [v, key] of ['a','b','c'].entries()) {
        const tack = load('gen_qadir_tack')(l, { seal: (x,y,z,r,mat) => l.limb([x,y,z],[x,y,z+0.42],[[0,r],[1,r]],'brass',12,{capB:mat}) }, v);
        for (const [name,build] of Object.entries(tack)) {
          s.faces = []; l.into('tack'); build();
          parts.push(['kit_qadir_tack_' + name + '_' + key + suffix,pack(s.faces, ([x,y,z]) => [-x/16,(y-(name === 'tower' ? 0 : 13.6))/16,z/16])]);
        }
      }
    });
    return parts;
  };
  return load('export_brevon_kits')(repo,{ name:'qadir', own:[], materials, extra, kits:Object.fromEntries(names.map(k => [k,'gen_qadir_kit.js'])) });
}

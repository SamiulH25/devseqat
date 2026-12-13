// Run through Blockbench MCP as for export_brevon_kits.js. Writes Data/meshes/bandit.bin: the outlaws' three sorts of kit
// (gen_bandit_kit.js). No pixels of its own: every stuff is a fixed earth colour over a borrowed grain; only the rag takes
// the band's colour.
async repo => {
  const fs = requireNativeModule('fs');
  const load = file => eval(fs.readFileSync(repo + '/tools/gltf/blockbench/' + file + '.js', 'utf8'));
  const own = (hex, grain = 'linen') => [0, null, [1, 3, 5].map(i => parseInt(hex.slice(i, i + 2), 16)), grain];
  const materials = {
    earth: own('#6b5238'), earthdk: own('#43331f'), ash: own('#6f6a60'), grime: own('#9d8f70'), fade: own('#465670'),
    green: own('#4a5a3c'), teal: own('#3f6263'), plum: own('#574260'), crimson: own('#6e3230'), mustard: own('#8a7234'),
    fur: own('#59483a', 'wood'), furpale: own('#9a8c76', 'wood'), hairb: own('#2c2019', 'wood'), hairr: own('#7a4524', 'wood'),
    hairg: own('#8d8880', 'wood'), straw: own('#a89258', 'wood'), rust: own('#7a5a48', 'steeldk'), dull: own('#8b8c88', 'steel'),
    oldmail: own('#5d5a55', 'steeldk'), rag: [1, null, null, 'blue'],
  };
  const kits = Object.fromEntries(['rags', 'loot', 'spoils'].map(k => [k, 'gen_bandit_kit.js']));
  return (await load('export_brevon_kits')(repo, { name: 'bandit', own: [], materials, kits })).trianglesAMan;
}

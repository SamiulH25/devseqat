// Skar's Blockbench troops (gen_skar*.js; preview_skar.js shows them) cut into the parts the game poses, by
// export_brevon_kits.js. Run in Blockbench through its MCP server (risky_eval); the open project is not touched:
//   eval(requireNativeModule('fs').readFileSync('<repo>/tools/gltf/blockbench/export_skar_kits.js','utf8'))('<repo>')
// Writes Data/meshes/skar.bin (kit_skar_<kit>_...) and skar_tex.png, Skar's own stuffs: the atlas's row above Brevon's
// two (Shading.cs). Everything else they wear takes Brevon's pixels in the army's colours.
async (repo) => {
  const fs = requireNativeModule('fs');
  const FOOT = 'gen_skar_foot.js', SHIELDS = 'gen_skar_shields.js', RIDERS = 'gen_skar_riders.js', HOLT = 'gen_skar_holt.js', FIRST = 'gen_skar.js';
  const kits = {
    kinsman: FOOT, treefeller: FOOT, gatesplitter: FIRST, reaver: FOOT, sleet: SHIELDS, hailbreaker: SHIELDS,
    hamstringer: FOOT, horsereaper: FOOT, tusksworn: RIDERS, ironbristle: RIDERS, winterbear: FIRST,
    snare: HOLT, deadfall: HOLT, widowmaker: HOLT,
  };
  // as in export_brevon_kits.js: [the slot the game colours, the texture whose base is its plain colour, the colour of slot 0]
  const materials = {
    fur: [0, 'fur', [106, 74, 50]], frost: [0, 'frost', [222, 216, 202]], hide: [0, 'hide', [139, 100, 64]],
    bone: [0, 'bone', [217, 203, 166]], iron: [4, 'steel'], boar: [0, 'boar', [75, 58, 49]], moss: [0, 'moss', [60, 74, 46]],
  };
  return eval(fs.readFileSync(repo + '/tools/gltf/blockbench/export_brevon_kits.js', 'utf8'))(repo, { name: 'skar', kits, materials, firstCell: 104 });
}

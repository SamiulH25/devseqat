// Bridge the costume studies to the shared kit exporter's straight rest pose.
async (repo, sink, lib, name) => {
  const fs = requireNativeModule('fs');
  const load = file => eval(fs.readFileSync(repo + '/tools/gltf/blockbench/' + file + '.js', 'utf8'));
  lib ??= load('bb_brevon_lib')(sink);
  const shared = await load('gen_qadir')(repo, sink, lib);
  const lines = load('gen_qadir_lines')(lib, shared);
  const { ring, loft, limb, tube, box } = lib;
  const SLOTS = {};
  const grip = { at: [0,0,0], x: [-1,0,0], y: [0,1,0], z: [0,0,1], lift: 0 };
  const guns = { cadet: 1, provost: 2, proofmaster: 3 };
  const level = sink?.level ?? 0;
  const n = [8, 6, 4][level];
  const column = (rows, mat, x = 0, z = 0) => loft(rows.map(([y,r]) => ring(y,r,r,n,x,z)), mat,
    { capA: 'leatherdk', capB: 'iron' });
  // The Collegium's fantasy gonne: a heavy stock, brass-muzzled barrels set apart so rank counts, a brass wheel.
  const gonne = v => {
    const count = guns[name];
    const end = 15 + v * 0.75;
    box([0,2,0], [1.3,6,1.3], v === 1 ? 'leatherdk' : 'wood');
    for (let i = 0; i < count; i++) {
      const x = (i - (count - 1) / 2) * 1.9;
      column(level === 2 ? [[4,0.75],[end-2,0.72],[end-1,1.0],[end,1.0]]
          : [[4,0.82],[6,0.8],[6.6,0.66],[end-2.6,0.62],[end-1.8,1.02],[end,1.02]],
        i => i === 1 || i >= (level === 2 ? 2 : 3) ? 'brass' : 'iron', x);
    }
    if (count > 1) box([0,end-4,0], [(count-1)*1.9+0.6,0.7,0.6], 'brass');
    if (level < 2) {
      const dial = 2.1 + v * 0.13, side = (count - 1) * 0.95 + 0.7;
      limb([side,4,0],[side+0.8,4,0],[[0,dial],[1,dial]],'brass',n,{capA:'glass',capB:'brass'});
      if (!level) box([side+0.95,4.4,0],[0.15,1.5,0.25],'ivory');
    }
  };
  const hand = v => {
    const length = 1 + (v - 1) * 0.06;
    if (guns[name]) return gonne(v);
    if (['runner','potter','fire','crew'].includes(name)) {
      column([[-1.44,0.77],[-0.67,1.48*length],[0.9,1.37*length],[1.48,0.52],[2.11,0.51]],
        i => i === 3 ? 'brass' : name === 'runner' ? 'russet' : 'glass');
    } else if (name === 'archer') {
      tube([[0,-11*length,-2],[0,-8,-0.1],[0,0,0],[0,8,-0.1],[0,11*length,-2]], [0.19,0.39,0.47,0.39,0.19], 'wood', n);
      if (!level) tube([[0,-11*length,-2],[0,11*length,-2]],[0.08,0.08],'linen',4);
    } else if (name === 'slinger') {
      tube([[-0.35,0,0],[-1,6*length,0],[1,6*length,0],[0.35,0,0]],[0.22,0.31,0.31,0.22],'leather',5);
      box([0,6*length,0],[1.18,0.56,0.51],'leatherdk');
    } else if (['gatefoot','warden','raider'].includes(name)) {
      box([0,0,0],[0.36,2,0.36],'leatherdk'); box([0,1.78,0],[1.91,0.22,0.31],'brass');
      loft([[1.91,0,0.56],[9,0.43,0.71],[13,1.15,0.82],[16*length,2.08,0.04]].map(([y,x,r]) => ring(y,r,0.19,4,x,0)), 'steel', {capB:'steel'});
    } else {
      const mage = ['student','reader','astrologer'].includes(name);
      const top = (mage ? 17 : ['nomad','skirmisher'].includes(name) ? 12 : 21)*length;
      column([[-10,0.31],[top,0.36]],'wood');
      if (mage) {
        column([[top,0.5],[top+1.6,1.51],[top+3.1,0.28]],'glass');
        column([[top+1.29,1.63],[top+1.78,1.63]],'brass');
      } else column([[top,0.39],[top+1,0.81],[top+5,0.05]], 'steel');
    }
  };
  for (const [v, key] of ['a','b','c'].entries()) {
    for (const slot of Object.keys(lines.make(name,v))) {
      const owner = { coat: 'torso', roundel: 'shield' }[slot] ?? slot;
      (SLOTS[owner] ??= {})[key] = joint => lines.make(name,v,false,joint)[slot]();
    }
    (SLOTS.weapon ??= {})[key] = () => hand(v);
    if (guns[name]) (SLOTS.blade ??= {})[key] = () => {
      column([[-2,0.34],[7+v,0.41]],'leatherdk');
      column([[6+v,0.51],[7+v,1.26],[9+v,1.07],[9.56+v,0.44]], i => i === 1 ? 'iron' : 'brass');
    };
  }
  return { lib, SLOTS, grip, head: 25.4 };
}

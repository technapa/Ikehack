// Run from the repository root with node tests/workshop.cjs.
const assert=require("node:assert/strict");
global.window=global.self=global;
for (const moduleName of ["bygga-runtime","bygga-catalog","joinery","workshop-model"]) require("../Assets/"+moduleName+".js");
const M=WorkshopModel, catalog=__BYGGA_REQUIRE__(18687);
for(const entry of catalog.z){
  const p=M.fromSpec(catalog.i(entry.slug));
  try { M.design(p); } catch(e){throw Error(entry.slug+": "+e.message);}
}
console.log("Initialisation depuis le catalogue :",catalog.z.length);
const p=M.project("Bibliothèque",M.cabinet(1875,2430,450));
Object.assign(p.units[0],{cols:3,doors:true,rows:2,levels:"550, 1700"});
const d=M.design(p);
assert.deepEqual(d.openings[0],{spans:[601,601,601],levels:[550,1700],inner:429,gaps:[532,1132,694]});
assert.equal(d.cuts.length,16);
assert.deepEqual(d.cuts.find(c=>c.name==="Façade 1"),{name:"Façade 1",label:"C1-07",l:2426,w:621,t:18,m:0,key:"0-18"});
assert.deepEqual(M.design(JSON.parse(JSON.stringify(p))),d);
assert.throws(()=>M.design({...p,units:[{...p.units[0],levels:"550,555"}]}));
assert.throws(()=>M.design({...p,units:[{...p.units[0],cols:1000}]}));
assert.throws(()=>M.design({...p,version:2}));
for(const key of d.materials.keys())p.stock.push({key,l:2800,w:2070,price:50,owned:0,scraps:[]});
const base=M.layout(p,d);
assert.equal(base.missing.length,0);
assert.equal(base.cost,base.sheets.length*50);
p.stock[0].owned=1;
assert.equal(M.layout(p,d).cost,base.cost-50);
p.stock[0].scraps=[{l:2800,w:2070}];
assert.equal(M.layout(p,d).cost,base.cost-100);
p.stock[0].l=400;
assert.ok(M.layout(p,d).missing.length);
for(let n=0;n<100;n++){
  const unit=M.cabinet(710+13*n,1200+9*n,250+3*n);
  Object.assign(unit,{cols:1+n%5,rows:n%9,back:n%2===0,doors:n%3===0,t:14+n%12});
  const q=M.project("Test",unit);
  if(n%7===0)q.units.push(M.cabinet());
  q.kerf=n%5+.2;q.margin=n%9;q.grain=n%2===0;
  const design=M.design(q);
  for(const key of design.materials.keys())q.stock.push({key,l:2800,w:2070,price:20,owned:0,scraps:[{l:800,w:800}]});
  const r=M.layout(q,design);
  assert.equal(r.missing.length,0);
  assert.deepEqual(r.sheets.flatMap(s=>s.placed.map(c=>c.label)).sort(),design.cuts.map(c=>c.label).sort());
  for(const s of r.sheets)for(const [i,c] of s.placed.entries()){
    assert.equal(c.key,s.key);
    assert.ok(c.x>=q.margin&&c.y>=q.margin&&c.x+c.l<=s.l-q.margin+1e-6&&c.y+c.w<=s.w-q.margin+1e-6);
    if(q.grain)assert.ok(c.l>=c.w);
    const k=q.kerf-1e-6;
    for(const a of s.placed.slice(0,i))
      assert.ok(c.x+c.l+k<=a.x||c.y+c.w+k<=a.y||a.x+a.l+k<=c.x||a.y+a.w+k<=c.y);
  }
  for(const [i,c] of design.plan.items.entries()){
    const size=design.plan.parts[i].size;
    const cut=design.cuts[i];
    assert.deepEqual([...size].sort((a,b)=>a-b),[cut.l,cut.w,cut.t].sort((a,b)=>a-b));
    for(const [j,a] of design.plan.items.slice(0,i).entries())
      assert.ok(a.final.pos.some((v,axis)=>Math.abs(v-c.final.pos[axis])>=(size[axis]+design.plan.parts[j].size[axis])/2));
  }
}
console.log("100 agencements vérifiés : volumes, débit, fil, marges et trait de scie.");

function fixture(changes){
  return M.design(M.project("Atelier",{...M.cabinet(1875,2430,450),cols:3,doors:true,rows:3,...changes}));
}
const library=fixture({});
assert.equal(library.bores.length,137);
assert.equal(library.bores.filter(b=>b.kind==="Boîtier").length,9);
assert.equal(library.bores.filter(b=>b.kind==="Platine").length,18);
assert.equal(library.bores.filter(b=>b.kind==="Poignée").length,6);
assert.equal(library.hardware.find(([k])=>k.startsWith("Tourillon"))[1],52);
for(const model of [library,fixture({drawers:2}),fixture({drawers:1,doors:false,cols:1}),fixture({t:20,rows:1,cols:2,drawers:3})]){
  assert.deepEqual(model.errors,[]);
  const joints=new Map();
  for(const [i,it] of model.plan.items.entries()){
    const part=model.plan.parts[i];
    for(const h of it.holes){
      const axis=h.n.findIndex(Boolean);
      assert.equal(h.p[axis],part.size[axis]*h.n[axis]/2);
      assert.ok(h.depth<=part.size[axis]);
      if(h.kind==="Tourillon"){
        const arr=joints.get(h.link)||[];
        arr.push({n:h.n,xyz:h.p.map((v,k)=>v+it.final.pos[k]),depth:h.depth});
        joints.set(h.link,arr);
      }
    }
    for(const [j,a] of model.plan.items.slice(0,i).entries())
      assert.ok(a.final.pos.some((v,k)=>Math.abs(v-it.final.pos[k])>=(part.size[k]+model.plan.parts[j].size[k])/2));
  }
  for(const pair of joints.values()){
    assert.equal(pair.length,2);
    const [a,b]=pair;
    assert.deepEqual(a.xyz,b.xyz);
    assert.ok(a.n.every((n,i)=>n+b.n[i]===0));
    assert.equal(a.depth+b.depth,32);
  }
}
assert.equal(fixture({drawers:2}).cuts.length,49);
assert.throws(()=>fixture({drawers:1,runner:500}));
assert.ok(fixture({cupDepth:18}).errors.length);
assert.ok(fixture({cupInset:12}).errors.length);
assert.ok(fixture({d:90}).errors.length);
assert.ok(fixture({pitch:0}).bores.filter(b=>b.kind==="Poignée").length===3);
assert.ok(fixture({drawers:1,slideRating:1,doorRating:1}).warnings.filter(s=>s.includes("dépassée")).length===2);
const light=fixture({payload:0}).analysis[0], loaded=fixture({payload:150}).analysis[0];
assert.ok(loaded.sag[0].def>light.sag[0].def);
const strong=fixture({payload:150,elastic:6000}).analysis[0];
assert.equal(loaded.sag[0].def,2*strong.sag[0].def);
assert.ok(fixture({push:500}).warnings.some(w=>w.includes("Basculement")));
assert.equal(fixture({join:false,pulls:false,doors:false}).bores.length,0);
console.log("Assemblages appairés, tiroirs, charnières, conflits et contrôles mécaniques vérifiés.");

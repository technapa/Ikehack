// Run from the repository root with node tests/workshop.cjs.
const assert=require("node:assert/strict");
global.window=global.self=global;
for (const moduleName of ["bygga-runtime","bygga-catalog","workshop-model"]) require("../Assets/"+moduleName+".js");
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

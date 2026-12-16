// All dimensions are finished millimetres. X across, Y up, Z towards the front.
(function (root) {
  "use strict";
  const finishes = ["Mélaminé blanc", "Chêne", "Contreplaqué", "MDF", "HDF"];
  const check = (v, msg) => { if (!v) throw new Error(msg); };
  function number(v, min, max, label, factor = 1) {
    check(Number.isFinite(v) && v >= min && v <= max &&
      Math.abs(v * factor - Math.round(v * factor)) < 1e-6,
      label + " hors limites (" + min + " à " + max + ").");
    return v;
  }
  function cabinet(w=800,h=2000,d=400) {
    return {w,h,d,t:18,cols:1,rows:4,doors:false,back:true,finish:0,levels:""};
  }
  function project(name, unit) {
    return {version:1,name,units:[unit],kerf:3,margin:5,grain:false,extras:0,
      stock:[],notes:"",loose:[]};
  }
  function materialKey(m,t) { return m+"-"+t; }
  function design(p) {
    check(p?.version===1 && Array.isArray(p.units) && p.units.length && p.units.length<=12 &&
      Array.isArray(p.loose) && p.loose.length<=60 && Array.isArray(p.stock) && p.stock.length<=120,
      "Projet incompatible ou trop volumineux.");
    check(typeof p.name==="string" && p.name.trim() && p.name.length<=70 &&
      typeof p.notes==="string" && p.notes.length<=3000, "Vérifiez le titre et les notes.");
    number(p.kerf,0,15,"Trait de scie",10);
    number(p.margin,0,100,"Marge");
    number(p.extras,0,999999,"Frais annexes",100);
    check(typeof p.grain==="boolean","Sens du fil incorrect.");
    const parts=[],items=[],cuts=[],openings=[];
    let width=0,height=0,depth=0;
    for (const u of p.units) {
      Joinery.validate(u,number,check);
      number(u.w,150,6000,"Largeur"); number(u.h,150,4000,"Hauteur");
      number(u.d,80,1500,"Profondeur"); number(u.t,8,60,"Épaisseur");
      number(u.cols,1,10,"Colonnes"); number(u.rows,0,20,"Tablettes");
      number(u.finish,0,3,"Matériau");
      check(typeof u.doors==="boolean" && typeof u.back==="boolean" &&
        typeof u.levels==="string" && u.levels.length<=150,"Options du caisson incorrectes.");
      width+=u.w; height=Math.max(height,u.h); depth=Math.max(depth,u.d);
    }
    const plan={spec:{workshopMm:true,slug:"atelier",name:p.name,variant:"Atelier",size:{w:width/10,h:height/10,d:depth/10}},
      parts,items,hardware:[],steps:[],tools:[]};
    let left=-width/2;
    p.units.forEach((u,index)=>{
      const {w,h,d,t,cols,rows,finish}=u;
      const c=Joinery.options(u);
      const back=u.back?3:0, door=u.doors?t:0, inner=d-back-door;
      check(!c.drawers||inner>=c.runner+t+5,"Coulisses trop longues. Réduisez leur longueur ou augmentez la profondeur.");
      check(!c.drawers||!door||rows>0,"Prévoyez une tablette de séparation sous les portes.");
      const inside=h-2*t, free=w-(cols+1)*t;
      check(inner>=50 && free>=cols*50 && inside-rows*t>=50*(rows+1),
        "Caisson "+(index+1)+" trop petit pour ces épaisseurs ou ces subdivisions.");
      const base=-depth/2, z=base+back+inner/2;
      const levels=u.levels.trim()?u.levels.trim().split(/[ ,;]+/).map(Number):
        Array.from({length:rows},(_,j)=>Math.round((j+1)*(inside+t)/(rows+1)));
      check(levels.length===rows && levels.every((v,i)=>Number.isInteger(v) &&
        v>=(i?levels[i-1]+t:t)+20 && v+t<=h-t-20),
        "Indiquez une cote par tablette, dans l’ordre croissant, avec au moins 20 mm libres.");
      let sequence=0;
      // Keep unique physical references, even for equal dimensions.
      function add(name,size,pos,axis,mat=finish) {
        const label="C"+(index+1)+"-"+String(++sequence).padStart(2,"0");
        const flat=size.filter((_,i)=>i!==axis).sort((a,b)=>b-a);
        cuts.push({label,name,l:flat[0],w:flat[1],t:size[axis],m:mat});
        parts.push({id:label,label,name,size,shape:"box",material:mat===4?"back":mat===1?"wood":"board",qty:1});
        items.push({key:label,ref:label,kind:"part",final:{pos,rot:[0,0,0]},states:[],holes:[]});
        return parts.at(-1);
      }
      add("Côté gauche",[t,h,inner],[left+t/2,h/2,z],0);
      add("Côté droit",[t,h,inner],[left+w-t/2,h/2,z],0);
      for(const y of [t/2,h-t/2])add(y===t/2?"Dessous":"Dessus",[w-2*t,t,inner],[left+w/2,y,z],1);
      const spans=[];
      for(let j=0;j<cols;j++){
        const start=t+j*t+Math.round(j*free/cols);
        const span=Math.round((j+1)*free/cols)-Math.round(j*free/cols);
        spans.push(span);
        if(j) add("Cloison "+j,[t,inside,inner],[left+start-t/2,h/2,z],0);
        levels.forEach((y,k)=>add("Tablette "+(j+1)+"."+(k+1),[span,t,inner],[left+start+span/2,y+t/2,z],1));
        Joinery.drawerSet({add,c,u,span,x:left+start+span/2,front:base+back+inner,bottom:t,top:levels[0]??h-t,column:j,check});
        if(door){
          const a=Math.round(j*w/cols)+2,b=Math.round((j+1)*w/cols)-2;
          const low=c.drawers?levels[0]:0;
          add("Façade "+(j+1),[b-a,h-low-4,t],[left+(a+b)/2,(h+low)/2,base+d-t/2],2);
        }
      }
      if(back)add("Fond rapporté",[w,h,back],[left+w/2,h/2,base+back/2],2,4);
      openings.push({spans,levels,inner,gaps:[...levels,h-t].map((y,i)=>y-(i?levels[i-1]+t:t))});
      left+=w;
    });
    p.loose.forEach((v,i)=>{
      number(v.l,10,6000,"Longueur");number(v.w,10,4000,"Largeur");number(v.t,1,100,"Épaisseur");
      number(v.m,0,4,"Matière");number(v.qty,1,100,"Quantité");
      for(let j=1;j<=v.qty;j++)cuts.push({label:"P"+(i+1)+"-"+j,name:"Pièce libre",l:Math.max(v.l,v.w),w:Math.min(v.l,v.w),t:v.t,m:v.m});
    });
    check(cuts.length<=600,"Maximum de 600 pièces par dossier.");
    const materials=new Map();
    for(const c of cuts){
      c.key=materialKey(c.m,c.t);
      materials.set(c.key,finishes[c.m]+" · "+c.t+" mm");
    }
    const ids=new Set();
    for(const s of p.stock){
      check(typeof s.key==="string" && /^[0-4]-[1-9]\d{0,2}$/.test(s.key) && !ids.has(s.key),"Référence de stock incorrecte.");
      ids.add(s.key);
      number(s.l,100,6500,"Longueur du panneau"); number(s.w,100,4500,"Largeur du panneau");
      number(s.price,0,99999,"Prix",100); number(s.owned,0,600,"Stock");
      check(Array.isArray(s.scraps)&&s.scraps.length<=30,"Liste de chutes incorrecte.");
      for(const a of s.scraps){number(a.l,10,6500,"Longueur de chute");number(a.w,10,4500,"Largeur de chute");}
    }
    const data={plan,cuts,materials,openings,width,height,depth};
    return {...data,...Joinery.analyse(p,data)};
  }

  // Guillotine cuts. Try several orders and both first-cut directions.
  function pack(cuts,s,p,order,vertical) {
    const sheets=[],missing=[],k=p.kerf,r=p.margin;
    function sheet(l,w,source) {
      const o={l,w,source,key:s.key,placed:[],free:[{x:r,y:r,l:l-2*r,w:w-2*r}]};
      sheets.push(o);return o;
    }
    for(const a of s.scraps)sheet(a.l,a.w,"Chute");
    const sorted=cuts.slice().sort((a,b)=>order(b)-order(a));
    let full=0;
    for(const part of sorted){
      const modes=[[part.l,part.w]];
      if(!p.grain && part.l!==part.w)modes.push([part.w,part.l]);
      let best;
      function consider(sh){
        for(const f of sh.free)for(const [l,w] of modes){
          if(l>f.l+1e-7||w>f.w+1e-7)continue;
          const score=f.l*f.w-l*w;
          if(!best||score<best.score)best={sh,f,l,w,score};
        }
      }
      for(const sh of sheets)consider(sh);
      if(!best){
        if(!modes.some(([l,w])=>l<=s.l-2*r&&w<=s.w-2*r)){missing.push(part);continue;}
        consider(sheet(s.l,s.w,++full<=s.owned?"Stock":"Achat"));
      }
      const {sh,f,l,w}=best,{x,y}=f;
      sh.placed.push({...part,x,y,l,w});
      sh.free.splice(sh.free.indexOf(f),1);
      const right=f.l-l-k, bottom=f.w-w-k;
      if(right>1e-7)sh.free.push({x:x+l+k,y,l:right,w:vertical?f.w:w});
      if(bottom>1e-7)sh.free.push({x,y:y+w+k,l:vertical?l:f.l,w:bottom});
    }
    const used=sheets.filter(a=>a.placed.length);
    return {sheets:used,missing,cost:Math.max(0,full-s.owned)*s.price,full};
  }
  function layout(p,d) {
    const sheets=[],missing=[],buy=[];
    let cost=p.extras;
    for(const [key,title] of d.materials){
      const s=p.stock.find(v=>v.key===key);
      if(!s){missing.push(...d.cuts.filter(c=>c.key===key));continue;}
      const cuts=d.cuts.filter(c=>c.key===key);
      const options=[];
      for(const order of [a=>a.l*a.w,a=>Math.max(a.l,a.w),a=>a.w])
        for(const vertical of [true,false])options.push(pack(cuts,s,p,order,vertical));
      options.sort((a,b)=>a.missing.length-b.missing.length||a.full-b.full||a.sheets.length-b.sheets.length);
      const winner=options[0];
      sheets.push(...winner.sheets);missing.push(...winner.missing);
      buy.push({title,qty:Math.max(0,winner.full-s.owned),cost:winner.cost,price:s.price});
      cost+=winner.cost;
    }
    const area=sheets.reduce((sum,s)=>sum+s.l*s.w,0);
    const used=sheets.flatMap(s=>s.placed).reduce((sum,c)=>sum+c.l*c.w,0);
    return {sheets,missing,buy,cost,yield:area?100*used/area:0};
  }
  function fromSpec(s){
    const dims=s.size||{w:80,h:200,d:40};
    const limit=(v,min,max)=>Math.max(min,Math.min(max,Math.round(v*10)));
    const u=cabinet(limit(dims.w,150,6000),limit(dims.h,150,4000),limit(dims.d,80,1500));
    u.cols=Math.min(10,s.shelf?.cols||1,Math.floor((u.w-u.t)/70));
    u.rows=Math.min(20,s.shelf?.rows!=null?s.shelf.rows-1:s.shelf?.shelves??4,Math.floor((u.h-u.t)/70)-1);
    u.back=Boolean(s.shelf?.back??true);
    return project(("Projet "+s.name).slice(0,70),u);
  }
  root.WorkshopModel={fromSpec,cabinet,project,design,layout,finishes};
})(globalThis);

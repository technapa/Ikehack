(function(){
  "use strict";
  const M=WorkshopModel, $=id=>document.getElementById(id);
  const esc=v=>String(v).replaceAll("&","&amp;").replaceAll("<","&lt;").replaceAll(">","&gt;").replaceAll('"',"&quot;");
  const euro=n=>n.toLocaleString("fr-BE",{style:"currency",currency:"EUR"});
  const mm=n=>+n.toFixed(2);
  const host=window.chrome?.webview, cache="ikehack.atelier.v1";
  let project,design,result,index=0,tab=0,page=0,stage,source,hide=false;
  const past=[],future=[];
  const btn=(id,label,style="")=>`<button type="button" data-do="${id}" class="${style}">${label}</button>`;
  const num=(id,label,v,step=1)=>`<label>${label}<input type="number" step="${step}" data-prop="${id}" value="${v}"></label>`;
  const tick=(id,label,v)=>`<label class="wk-check"><input type="checkbox" data-prop="${id}" ${v?"checked":""}>${label}</label>`;
  const select=(id,label,n,a)=>`<label>${label}<select data-prop="${id}">${a.map((s,i)=>`<option value="${i}" ${n===i?"selected":""}>${esc(s)}</option>`).join("")}</select></label>`;
  const table=(headers,rows)=>`<table><thead><tr>${headers.map(x=>`<th>${x}</th>`).join("")}</tr></thead><tbody>${rows.map(row=>`<tr>${row.map(v=>`<td>${esc(v)}</td>`).join("")}</tr>`).join("")}</tbody></table>`;
  const cuts=()=>table(["Repère","Pièce","L (mm)","l (mm)","Ép.","Matériau"],design.cuts.map(c=>[c.label,c.name,c.l,c.w,c.t,M.finishes[c.m]]));
  const purchases=()=>table(["Fourniture","À acheter","PU","Total"],result.buy.map(b=>[b.title,b.qty,euro(b.price),euro(b.cost)]));
  const msg=(s,bad=false)=>{$("wk-status").textContent=s;$("wk-status").classList.toggle("bad",bad);};
  const calc=p=>{
    const d=M.design(p);
    for(const key of d.materials.keys())if(!p.stock.some(s=>s.key===key))
      p.stock.push({key,l:2800,w:2070,price:0,owned:0,scraps:[]});
    M.design(p);
    return [d,M.layout(p,d)];
  };
  function apply(p,record=true){
    const [d,r]=calc(p);
    if(project&&record){
      past.push(project);if(past.length>60)past.shift();future.length=0;
    }
    project=p;design=d;result=r;
    index=Math.min(index,p.units.length-1);page=0;
    msg("Brouillon enregistré sur ce PC.");
    try{localStorage.setItem(cache,JSON.stringify(p));}catch{msg("Brouillon indisponible. Enregistrez le fichier.",true);}
    render();
  }
  function seed(){ return M.fromSpec(source()); }
  function elevation(){
    const {width:w,height:h}=design,margin=Math.max(w,h)*.085;
    const font=margin*.38;
    return `<svg viewBox="${-margin} ${-margin} ${w+2*margin} ${h+2*margin}" role="img" aria-label="Élévation cotée hors façades">
    <g stroke="#365578" stroke-width="1" fill="#c6ddfa">${design.plan.items.map((it,i)=>{
      const part=design.plan.parts[i], [x,y]=it.final.pos,[l,b]=part.size;
      if(/Fond|Façade/.test(part.name))return "";
      return `<rect x="${w/2+x-l/2}" y="${h-y-b/2}" width="${l}" height="${b}" vector-effect="non-scaling-stroke"><title>${part.label} · ${part.name}</title></rect>`;
    }).join("")}</g><g fill="currentColor" text-anchor="middle" font-size="${font}"><text x="${w/2}" y="${-margin*.35}">${w} mm</text><text transform="translate(${-margin*.33},${h/2}) rotate(-90)">${h} mm</text></g></svg>`;
  }
  function board(s){
    const f=Math.max(s.l,s.w)/66;
    return `<svg viewBox="0 0 ${s.l} ${s.w}" role="img" aria-label="Plan de coupe"><rect width="100%" height="100%" fill="#e1e6ed"/>${s.placed.map((c,i)=>{
      const lines=[c.label,c.l+" × "+c.w],size=Math.min(f,Math.max(c.l,c.w)/9,Math.min(c.l,c.w)/3);
      return `<g><rect x="${c.x}" y="${c.y}" width="${c.l}" height="${c.w}" stroke="#244d78" fill="${["#c8dffc","#d5eddf","#f8deb4","#dcd7f6"][i%4]}" vector-effect="non-scaling-stroke"/><title>${c.label} · ${c.name} · ${c.l} × ${c.w}</title><g transform="translate(${c.x+c.l/2},${c.y+c.w/2}) rotate(${c.w>c.l?-90:0})" fill="#162e4b" text-anchor="middle" font-size="${size}"><text y="-.15em" font-weight="bold">${lines[0]}</text><text y="1.1em">${lines[1]}</text></g></g>`;
    }).join("")}</svg>`;
  }
  const sheetName=(s,i)=>`${i+1} / ${result.sheets.length} · ${design.materials.get(s.key)} · ${s.source} · ${s.l} × ${s.w} mm`;
  function stock(){
    return `<h3>Réglages de coupe · mm</h3><div class="wk-grid">${num("kerf","Trait de scie",project.kerf,.1)}${num("margin","Marge par bord",project.margin)}</div>
      ${tick("grain","Fil parallèle à la longueur des pièces",project.grain)}
      <p>Sans fil imposé, les pièces peuvent pivoter de 90°. Les chutes et le stock existant ne sont pas facturés.</p>
      ${project.stock.map((s,i)=>!design.materials.has(s.key)?"":`<h3>${design.materials.get(s.key)}</h3><div class="wk-grid">
      ${num("stock."+i+".l","Longueur",s.l)}${num("stock."+i+".w","Largeur",s.w)}
      ${num("stock."+i+".owned","Déjà en stock",s.owned)}${num("stock."+i+".price","Prix / panneau (€)",s.price,.01)}</div>
      ${s.scraps.map((a,j)=>`<div class="wk-line">${num("stock."+i+".scraps."+j+".l","Chute L",a.l)}${num("stock."+i+".scraps."+j+".w","Chute l",a.w)}${btn("dropScrap:"+i+":"+j,"Retirer")}</div>`).join("")}
      ${btn("scrap:"+i,"+ Chute") }`).join("")}
      <h3>Autres achats</h3>${num("extras","Quincaillerie, chants et autres frais (€)",project.extras,.01)}`;
  }
  function controls(){
    const u=project.units[index],prefix="units."+index+".",o=design.openings[index];
    const field=(id,label)=>num(prefix+id,label,u[id]);
    return `<h3>Caissons côte à côte</h3>
      ${select("unit","Caisson actif",index,project.units.map((a,i)=>"C"+(i+1)+"  ·  "+[a.w,a.h,a.d].join(" × ")))}
      <div class="wk-line">${btn("add","Ajouter")}${btn("copy","Dupliquer")}${project.units.length>1?btn("remove","Retirer"):""}</div>
      <h3>Dimensions hors tout · mm</h3><div class="wk-grid">${field("w","Largeur")}${field("h","Hauteur")}${field("d","Profondeur")}${field("t","Épaisseur")}</div>
      ${select(prefix+"finish","Panneaux",u.finish,M.finishes.slice(0,4))}
      <div class="wk-grid">${field("cols","Colonnes")}${field("rows","Tablettes / colonne")}</div>
      ${tick(prefix+"doors","Une façade par colonne · retrait de 2 mm",u.doors)}
      ${tick(prefix+"back","Fond HDF rapporté · 3 mm",u.back)}
      ${u.rows?`<label>Dessous des tablettes depuis le bas (mm)<input data-prop="${prefix}levels" value="${esc(u.levels)}" placeholder="${o.levels.join(", ")}"></label><p>Séparez les hauteurs par des virgules. Laissez vide pour une répartition régulière.</p>`:""}
      <h3>Ouvertures utiles · mm</h3><p>Largeurs par colonne : ${o.spans.join(" / ")}<br>Hauteurs du bas vers le haut : ${o.gaps.join(" / ")}<br>Profondeur : ${o.inner}</p>
      <p>Les dimensions du catalogue servent de point de départ. Le caisson a sa propre structure.</p>`;
  }
  function preview(){
    if(!stage)stage=new (window.__BYGGA_REQUIRE__(80090).Stage)($("wk-stage"),{interactive:true,callout:false,labels:true,loop:true});
    const plan=structuredClone(design.plan);
    if(hide)plan.items=plan.items.filter((it,i)=>!plan.parts[i].name.startsWith("Façade"));
    stage.setPlan(plan);
    stage.setMode({kind:"assembled",dims:true});
    stage.resetView();
  }
  // Keep the destination of a mouse click or Tab alive when the previous input commits.
  function refreshFields(parent,markup){
    const template=document.createElement("template");
    template.innerHTML=markup;
    function sync(node,next){
      if(node.nodeType!==next.nodeType||node.nodeName!==next.nodeName){
        node.replaceWith(next.cloneNode(true));return;
      }
      if(node.nodeType===Node.TEXT_NODE){
        if(node.data!==next.data)node.data=next.data;
        return;
      }
      if(node.nodeType===Node.ELEMENT_NODE){
        if(node.dataset.prop!==next.dataset.prop||node.dataset.do!==next.dataset.do){
          node.replaceWith(next.cloneNode(true));return;
        }
        for(const a of Array.from(node.attributes))if(!next.hasAttribute(a.name))node.removeAttribute(a.name);
        for(const a of next.attributes)if(node.getAttribute(a.name)!==a.value)node.setAttribute(a.name,a.value);
        if(node.matches("input,textarea")){
          if(node.value!==next.value)node.value=next.value;
          if(node.type==="checkbox")node.checked=next.checked;
          return;
        }
      }
      while(node.childNodes.length>next.childNodes.length)node.lastChild.remove();
      next.childNodes.forEach((v,i)=>{
        if(node.childNodes[i])sync(node.childNodes[i],v);
        else node.append(v.cloneNode(true));
      });
      if(node.nodeName==="SELECT")node.value=next.value;
    }
    const wrap=parent.cloneNode(false);
    wrap.append(template.content);sync(parent,wrap);
  }
  function render(){
    const p=project,r=result,area=$("wk-area"),setSide=value=>refreshFields($("wk-side"),value);
    $("wk-name").value=p.name;
    document.querySelectorAll("#wk-tabs button").forEach((el,i)=>el.classList.toggle("chosen",i===tab));
    $("wk-stage").hidden=tab!==0;
    area.hidden=tab===0;
    $("wk-tools").hidden=tab!==0;
    $("wk-hide").textContent=hide?"Afficher les façades":"Masquer les façades";
    $("wk-summary").textContent=`${design.width} × ${design.height} × ${design.depth} mm   ·   ${design.cuts.length} pièces   ·   ${r.sheets.length} panneau${r.sheets.length>1?"x":""} / chute${r.sheets.length>1?"s":""}   ·   ${r.missing.length?"Débit incomplet":euro(r.cost)+(r.buy.some(b=>b.qty&&!b.price)?" (prix manquants)":"")}`;
    $("wk-alert").textContent=r.missing.length?"Hors format : "+r.missing.slice(0,5).map(c=>c.label+" ("+c.l+" × "+c.w+")").join(", ")+" — adaptez le stock avant l’export.":"";
    $("wk-alert").hidden=!r.missing.length;
    $("wk-back").disabled=!past.length;$("wk-next").disabled=!future.length;
    if(tab===0){setSide(controls());preview();}
    if(tab===1){
      setSide(`<h3>Pièces supplémentaires</h3><p>Ajoutées au débit et aux plans de coupe, hors assemblage 3D.</p>${btn("loose","+ Pièce libre")}
        ${p.loose.map((v,i)=>`<h3>P${i+1}</h3><div class="wk-grid">${["l","w","t","qty"].map((k,j)=>num("loose."+i+"."+k,["Longueur","Largeur","Épaisseur","Quantité"][j],v[k])).join("")}</div>${select("loose."+i+".m","Matériau",v.m,M.finishes)}${btn("dropLoose:"+i,"Retirer")}`).join("")}
        <h3>Notes de fabrication</h3><textarea data-prop="notes" maxlength="3000" rows="5">${esc(p.notes)}</textarea>`);
      area.innerHTML=`<h2>Fiche de débit · dimensions finies en mm</h2>${cuts()}`;
    }
    if(tab===2){
      setSide(stock());
      const s=r.sheets[page];
      area.innerHTML=s?`${select("page","Plan de coupe",page,r.sheets.map(sheetName))}<div class="wk-diagram">${board(s)}</div>
        <p>Origine en haut à gauche · X vers la droite, Y vers le bas · mm. Gris : reste et trait de scie.</p>
        ${table(["Pièce","X","Y","L","l"],s.placed.map(c=>[c.label,mm(c.x),mm(c.y),c.l,c.w]))}
        <h3>Chutes rectangulaires ≥ 100 × 100 mm</h3><p>${s.free.filter(f=>Math.min(f.w,f.l)>=100).map(f=>mm(f.l)+" × "+mm(f.w)).join(" · ")||"Aucune"}</p>`:"<p>Aucune pièce ne tient dans les formats choisis.</p>";
    }
    if(tab===3){
      setSide(`<h3>Dossier de fabrication</h3>${btn("pdf","Enregistrer le PDF","primary")}${btn("dxf","Plans DXF + débit CSV (.zip)")}
      <p>Contours de coupe en mm à l’échelle 1:1, sans parcours machine ni perçages.</p>
      <h3>Assemblage des caissons</h3><div class="wk-line">${btn("step","STEP")}${btn("stl","STL")}${btn("obj","OBJ")}${btn("3mf","3MF")}</div>
      <p>Modèle complet en mm, façades incluses. Les pièces libres figurent uniquement dans le dossier de fabrication.</p>
      <h3>Avant fabrication</h3><p>Contrôlez les dimensions réelles, les charges, les fixations, les chants et le dégagement des charnières. Le calcul couvre les panneaux bruts. Il ne valide ni la stabilité ni les assemblages.</p>`);
      area.innerHTML=`<h2>${r.missing.length?"Budget incomplet":"Budget estimé"} · ${euro(r.cost)}</h2>${purchases()}
      <p>Frais annexes : ${euro(p.extras)} · Surface utilisée : ${r.yield.toFixed(1)} %</p>
      <p>${r.buy.some(b=>b.qty&&!b.price)?"Prix à compléter dans Découpe pour les panneaux à 0 €.":""}</p>
      <h3>Élévation de face · sans façades</h3><div class="wk-diagram">${elevation()}</div>`;
    }
  }
  function report(){
    const r=result,p=project;
    $("wk-print").innerHTML=`<h1>${esc(p.name)}</h1><p>Ikehack · dossier de fabrication · dimensions en mm · schémas sans échelle</p>
    <div class="wk-elevation">${elevation()}</div>
    ${table(["Caisson","L × H × P","Ép.","Dessous des tablettes depuis le bas","Façades"],p.units.map((a,i)=>["C"+(i+1),[a.w,a.h,a.d].join(" × "),a.t,design.openings[i].levels.join(", ")||"—",a.doors?a.cols:0]))}
    <p>Montants toute hauteur. Dessus et dessous entre montants. Fond rapporté de 3 mm si prévu. Façades en applique, retrait de 2 mm par bord.</p>
    <p>Valider cotes, chants, fixations, stabilité et quincaillerie avant fabrication. Aucun perçage inclus.</p>
    <h2>Achats · ${euro(r.cost)} ${r.buy.some(b=>b.qty&&!b.price)?"(prix incomplets)":""}</h2>${purchases()}
    <p>Frais annexes inclus : ${euro(p.extras)} · Rendement : ${r.yield.toFixed(1)} %</p>
    <p style="white-space:pre-wrap">${esc(p.notes)}</p><h2 class="wk-break">Débit · mm</h2>${cuts()}
    ${r.sheets.map((s,i)=>`<section class="wk-break"><h2>${sheetName(s,i)}</h2>
      <p>Trait ${p.kerf} mm · Marge ${p.margin} mm · ${p.grain?"Fil suivant la longueur":"Rotation autorisée"} · Origine en haut à gauche, Y vers le bas</p>
      <div class="wk-map">${board(s)}</div>
      ${table(["Repère","X","Y","L","l"],s.placed.map(c=>[c.label,mm(c.x),mm(c.y),c.l,c.w]))}</section>`).join("")}`;
  }
  // Used by --test-workshop in a fresh output directory. Never modify the saved draft.
  window.workshopExample=()=>{
    const unit={...M.cabinet(1875,2430,450),cols:3,doors:true,rows:3};
    project=M.project("Bibliothèque à trois colonnes",unit);
    project.notes="Exemple de conception. Les tarifs sont fictifs. Vérifier la portée des tablettes et le système de fixation.";
    project.extras=45;
    calc(project);
    project.stock[0].price=65;project.stock[1].price=25;
    [design,result]=calc(project);
    if(result.missing.length)throw new Error("Exemple incomplet.");
    report();
    return {project,plan:design.plan,sheets:sheetData()};
  };
  function sheetData(){return result.sheets.map(s=>({l:s.l,w:s.w,placed:s.placed}));}
  function send(action,properties={}){
    if(!host)throw new Error("Cette opération nécessite l’application Windows.");
    host.postMessage({action,...properties});
  }
  function action(cmd){
    const [key,i,j]=cmd.split(":"),p=structuredClone(project);
    switch(key){
      case "close":$("workshop").close();return;
      case "undo":if(past.length){future.push(project);apply(past.pop(),false);}return;
      case "redo":if(future.length){past.push(project);apply(future.pop(),false);}return;
      case "new":index=tab=0;apply(seed());return;
      case "open":send("work_open");return;
      case "save":send("work_save",{project});return;
      case "tab":tab=+i;render();$("wk-area").scrollTop=$("wk-side").scrollTop=0;return;
      case "hide":hide=!hide;render();return;
      case "reset":stage.resetView();return;
      case "copy":case "add":
        p.units.push(key==="copy"?structuredClone(p.units[index]):M.cabinet());
        M.design(p);index=p.units.length-1;break;
      case "remove":p.units.splice(index,1);break;
      case "loose":p.loose.push({l:600,w:400,t:18,qty:1,m:0});break;
      case "dropLoose":p.loose.splice(+i,1);break;
      case "scrap":p.stock[i].scraps.push({l:800,w:600});break;
      case "dropScrap":p.stock[i].scraps.splice(+j,1);break;
      case "pdf":case "dxf":
        if(result.missing.length)throw new Error("Corrigez les pièces hors format dans Découpe.");
        if(key==="pdf"){report();send("work_pdf");}
        else send("work_dxf",{sheets:sheetData()});
        return;
      case "stl":case "step":case "obj":case "3mf":
        send("export_"+key,{plan:design.plan,scaleFactor:1,zUp:true,includeHoles:false});return;
      default:return;
    }
    apply(p);
    if(key==="loose"||key==="scrap"){
      const target=key==="loose"?"loose."+(p.loose.length-1):"stock."+i+".scraps."+(p.stock[i].scraps.length-1);
      $("wk-side").querySelector('[data-prop="'+target+'.l"]')?.focus();
    }
  }
  function guard(fn){
    try{fn();}catch(e){if(project)render();msg(e.message,true);}
  }
  window.initWorkshop=getSpec=>{
    source=getSpec;
    const dialog=$("workshop");
    $("open-workshop").onclick=()=>{
      dialog.showModal();
      if(project){render();return;}
      try{
        const saved=localStorage.getItem(cache);
        if(saved){apply(JSON.parse(saved),false);return;}
      }catch{msg("Le brouillon précédent est illisible.",true);}
      apply(seed(),false);
    };
    dialog.onclose=()=>{stage?.dispose();stage=null;};
    dialog.onclick=e=>{
      const cmd=e.target.closest("[data-do]")?.dataset.do;
      if(cmd)guard(()=>action(cmd));
    };
    dialog.onkeydown=e=>{
      if(!e.ctrlKey)return;
      const key=e.key.toLowerCase();
      if(["s","o","z","y"].includes(key)&&(!["z","y"].includes(key)||!e.target.matches("input,textarea"))){
        e.preventDefault();e.target.blur();guard(()=>action(({s:"save",o:"open",z:"undo",y:"redo"})[key]));
      }
    };
    dialog.onchange=e=>guard(()=>{
      const el=e.target,id=el.dataset.prop;if(!id)return;
      if(id==="unit"){index=+el.value;render();return;}
      if(id==="page"){page=+el.value;render();return;}
      const p=structuredClone(project),path=id.split("."),key=path.pop();
      const obj=path.reduce((a,k)=>a[k],p);
      obj[key]=el.type==="checkbox"?el.checked:el.type==="number"?el.valueAsNumber:el.tagName==="SELECT"?+el.value:el.value;
      if(key==="rows")obj.levels="";
      apply(p);
    });
    host?.addEventListener("message",e=>{
      const v=e.data;
      if(v?.type==="work_open")guard(()=>{M.design(v.project);index=tab=0;apply(v.project);msg("Projet ouvert.");});
      if(v?.type==="export_result"&&dialog.open)msg(v.message,v.status==="error");
    });
  };
})();

// Coordonnées d'usinage locales en mm. Les axes restent ceux du meuble assemblé.
(function(root){
  "use strict";
  const defaults={join:true,dowel:8,offset:40,drawers:0,slide:13,runner:300,
    hingeCount:3,cup:35,cupDepth:12,cupInset:22,plate:37,pulls:true,pitch:96,
    payload:15,drawerLoad:5,elastic:3000,density:700,allowable:8,push:50,doorRating:0,slideRating:0};
  const options=u=>Object.fromEntries(Object.entries(defaults).map(([k,v])=>[k,u[k]===undefined?v:u[k]]));
  function validate(u,number,check){
    const c=options(u);
    for(const [k,min,max,label] of [
      ["dowel",4,12,"Diamètre du tourillon"],["offset",12,200,"Recul des tourillons"],
      ["drawers",0,6,"Tiroirs"],["slide",5,30,"Jeu latéral"],["runner",100,1200,"Longueur des coulisses"],
      ["hingeCount",2,8,"Charnières"],["cup",20,40,"Boîtier"],["cupDepth",5,20,"Profondeur du boîtier"],
      ["cupInset",12,50,"Axe du boîtier"],["plate",15,100,"Recul de platine"],["pitch",0,400,"Entraxe de poignée"],
      ["payload",0,500,"Charge de tablette"],["drawerLoad",0,100,"Charge du tiroir"],
      ["elastic",100,50000,"Module E"],["density",100,2000,"Masse volumique"],
      ["allowable",1,150,"Contrainte admissible"],["push",0,500,"Effort horizontal"],
      ["doorRating",0,500,"Capacité du jeu de charnières"],["slideRating",0,500,"Capacité des coulisses"]
    ])number(c[k],min,max,label,["slide","cupDepth","cupInset"].includes(k)?10:1);
    check(typeof c.join==="boolean"&&typeof c.pulls==="boolean","Réglages d’assemblage incorrects.");
    return c;
  }
  // Chaque tiroir est un volume indépendant. Façade encastrée, fond sous les quatre côtés.
  function drawerSet({add,c,u,span,x,front,bottom,top,column,check}){
    if(!c.drawers)return;
    const pitch=(top-bottom)/c.drawers, w=span-2*c.slide, l=c.runner;
    const t=u.t, wall=12, base=6, sideH=Math.floor(pitch)-34-base;
    check(sideH>=45 && w>=85 && l>wall+10,"Tiroirs trop petits. Réduisez leur nombre ou remontez la première tablette.");
    for(let i=0;i<c.drawers;i++){
      const n=(column+1)+"."+(i+1),y=bottom+Math.round(i*pitch),h=Math.round((i+1)*pitch)-Math.round(i*pitch);
      const boxFront=front-t, start=y+12;
      const make=(name,size,pos,axis,mat)=>{const a=add(name+" "+n,size,pos,axis,mat);a.drawer=n;return a;};
      make("Face tiroir",[span-4,h-4,t],[x,y+h/2,front-t/2],2);
      for(const sign of [-1,1])make(sign<0?"Tiroir gauche":"Tiroir droit",[wall,sideH,l],[x+sign*(w-wall)/2,start+base+sideH/2,boxFront-l/2],0,2);
      make("Dos tiroir",[w-2*wall,sideH,wall],[x,start+base+sideH/2,boxFront-l+wall/2],2,2);
      make("Fond tiroir",[w,base,l],[x,start+base/2,boxFront-l/2],1,2);
    }
  }
  const axes=["X","Y","Z"],faces=[["Gauche","Droite"],["Bas","Haut"],["Arrière","Avant"]];
  const uv=[[2,1],[0,2],[0,1]];
  function describe(part,hole){
    const a=hole.n.findIndex(Boolean),[i,j]=uv[a];
    return {face:faces[a][+(hole.n[a]>0)],axes:axes[i]+"/"+axes[j],
      x:hole.p[i]+part.size[i]/2,y:hole.p[j]+part.size[j]/2,w:part.size[i],h:part.size[j],
      dia:hole.r*2,depth:hole.depth,kind:hole.kind,link:hole.link,id:part.id};
  }
  function analyse(p,d){
    const hardware=new Map(),warnings=[],errors=[],bores=[],analysis=[],steps=[];
    const count=(name,qty=1)=>hardware.set(name,(hardware.get(name)||0)+qty);
    const all=d.plan.parts.map((part,i)=>{
      const item=d.plan.items[i],pos=item.final.pos,half=part.size.map(v=>v/2);
      return {part,item,pos,half,lo:pos.map((v,k)=>v-half[k]),hi:pos.map((v,k)=>v+half[k])};
    });
    let pair=0;
    for(const [i,u] of p.units.entries()){
      const c=options(u),tag="C"+(i+1),panels=all.filter(a=>a.part.id.startsWith(tag+"-"));
      const [left,right,base,cap]=panels;
      const where=re=>panels.filter(a=>re.test(a.part.name));
      const uprights=[left,...where(/^Cloison/),right];
      const fail=s=>errors.push(tag+" · "+s),warn=s=>warnings.push(tag+" · "+s);
      function drill(a,axis,sign,point,dia,depth,kind,link=""){
        const n=[0,0,0],v=point.map((x,k)=>x-a.pos[k]);
        n[axis]=sign;v[axis]=sign*a.half[axis];
        const radius=dia/2;
        if(!depth || depth>a.part.size[axis] || v.some((x,k)=>k!==axis&&Math.abs(x)+radius+1>a.half[k]+1e-6)){
          fail(a.part.id+" · "+kind+" hors matière ou trop proche du bord.");return;
        }
        const hole={p:v,n,r:radius,depth,kind,link};
        // Distance minimale entre les deux segments d'axes, y compris les axes perpendiculaires.
        for(const h of a.item.holes){
          let dist2=0;
          for(let k=0;k<3;k++){
            const b=v[k]-n[k]*depth,e=h.p[k]-h.n[k]*h.depth;
            const gap=Math.max(0,Math.min(v[k],b)-Math.max(h.p[k],e),Math.min(h.p[k],e)-Math.max(v[k],b));
            dist2+=gap*gap;
          }
          if(dist2<(h.r+radius+0.5)**2){
            const same=h.n[axis]===sign;
            const opposite=h.n[axis]===-sign;
            if(opposite && depth+h.depth+1<=a.part.size[axis])continue;
            if(!same&&!opposite){
              const j=h.n.findIndex(Boolean);
              const along=(x,start,end)=>Math.max(0,Math.min(start,end)-x,x-Math.max(start,end));
              if(along(h.p[axis],v[axis],v[axis]-sign*depth)>h.r+.5 ||
                 along(v[j],h.p[j],h.p[j]-h.n[j]*h.depth)>radius+.5)continue;
            }
            fail(a.part.id+" · conflit entre "+h.kind+" et "+kind+".");
          }
        }
        a.item.holes.push(hole);bores.push(describe(a.part,hole));
      }
      function joint(a,b,k,sign,point){
        const id="J"+(++pair),dia=c.dowel;
        const shallow=Math.min(12,Math.floor(a.part.size[k]-3)),deep=30-shallow+2;
        if(shallow<5||b.part.size[k]<deep+3){fail("Épaisseur insuffisante pour "+id);return;}
        drill(a,k,sign,point,dia,shallow,"Tourillon",id);
        drill(b,k,-sign,point,dia,deep,"Tourillon",id);
        count("Tourillon Ø"+dia+" × 30 mm");
      }
      if(c.join){
        const z0=base.lo[2]+c.offset,z1=base.hi[2]-c.offset;
        if(z1-z0<c.dowel+4)fail("Réduisez le recul des tourillons ou augmentez la profondeur.");
        else{
          for(const board of [base,cap])for(const side of [left,right])for(const z of [z0,z1])
            joint(side,board,0,side===left?1:-1,[0,board.pos[1],z]);
          for(const wall of uprights.slice(1,-1))for(const board of [base,cap])for(const z of [z0,z1])
            joint(board,wall,1,board===base?1:-1,[wall.pos[0],0,z]);
          for(const shelf of where(/^Tablette/)){
            const col=Number(shelf.part.name.split(" ")[1].split(".")[0])-1;
            for(const side of [0,1]){
              const wall=uprights[col+side];
              // Les perçages de deux tablettes opposées sont décalés sur une cloison commune.
              const off=side&&wall!==right?c.dowel+6:0;
              for(const z of [z0+off,z1-off])joint(wall,shelf,0,side?-1:1,[0,shelf.pos[1],z]);
            }
          }
        }
      }
      const doors=where(/^Façade/);
      const handle=(a,x,y,horizontal)=>{
        if(!c.pulls)return;
        for(const shift of c.pitch?[-c.pitch/2,c.pitch/2]:[0])
          drill(a,2,1,[x+(horizontal?shift:0),y+(horizontal?0:shift),0],5,u.t,"Poignée");
        count(c.pitch?"Poignée entraxe "+c.pitch+" mm":"Bouton simple");
      };
      doors.forEach((a,col)=>{
        const wall=uprights[col],h=a.part.size[1],inset=Math.min(100,Math.round(h/4));
        if(c.cupDepth+2>u.t)fail(a.part.id+" · fond de boîtier trop mince.");
        const obstacle=where(/^Tablette/).filter(b=>b.part.name.startsWith("Tablette "+(col+1)+"."));
        for(let j=0;j<c.hingeCount;j++){
          const goal=a.lo[1]+inset+Math.round(j*(h-2*inset)/(c.hingeCount-1));
          let y=goal;
          for(let step=0;step<=60;step++){
            const q=goal+(step%2?1:-1)*Math.ceil(step/2)*2;
            if(q>=a.lo[1]+30&&q<=a.hi[1]-30&&obstacle.every(b=>Math.abs(q-b.pos[1])>=u.t/2+27)){y=q;break;}
          }
          if(obstacle.some(b=>Math.abs(y-b.pos[1])<u.t/2+27))fail(a.part.id+" · charnière face à une tablette.");
          const link=a.part.id+"-H"+(j+1);
          drill(a,2,-1,[a.lo[0]+c.cupInset,y,0],c.cup,c.cupDepth,"Boîtier",link);
          for(const dy of [-16,16])drill(wall,0,1,[0,y+dy,wall.hi[2]-c.plate],3,Math.min(10,u.t-3),"Platine",link);
          count((col?"Charnière demi-recouvrement":"Charnière en applique")+" Ø"+c.cup+" + platine");
          count("Vis de platine",2);
        }
        handle(a,a.hi[0]-35,a.pos[1],false);
      });
      const fronts=where(/^Face tiroir/);
      for(const a of fronts){
        handle(a,a.pos[0],a.pos[1],true);
        const col=Number(a.part.drawer.split(".")[0])-1;
        const sides=where(/^Tiroir /).filter(v=>v.part.drawer===a.part.drawer);
        for(const [j,side] of sides.entries()){
          const wall=uprights[col+j],sign=j?-1:1;
          for(const off of [30,c.runner-30]){
            const pt=[0,side.pos[1],side.hi[2]-off],link=a.part.id+"-R"+j;
            drill(side,0,-sign,pt,3,7,"Coulisse mobile",link);
            drill(wall,0,sign,pt,3,Math.min(8,Math.floor((u.t-1)/2)),"Coulisse fixe",link);
          }
          if(c.join){
            const rear=where(/^Dos tiroir/).find(v=>v.part.drawer===a.part.drawer);
            for(const y of [side.lo[1]+12,side.hi[1]-12]){
              joint(a,side,2,-1,[side.pos[0],y,0]);
              joint(side,rear,0,sign,[0,y,rear.pos[2]]);
            }
          }
        }
        count("Paire de coulisses "+c.runner+" mm");count("Vis de coulisse",8);
      }
      if(u.back)count("Fond rapporté à fixer");
      if(fronts.length)count("Fond de tiroir à fixer",fronts.length);
      steps.push([tag,"Repérer les panneaux, vérifier les gabarits et faire un montage à blanc.",
        c.join?"Appairer les perçages J, poser les tourillons puis assembler cloisons, tablettes, traverses et côtés.":"Définir les fixations de structure avant assemblage.",
        "Contrôler les diagonales et l’équerrage."+(u.back?" Fixer le fond sur le cadre.":" Prévoir un contreventement."),
        ...(fronts.length?["Assembler les tiroirs, fixer les fonds puis aligner les deux parties de chaque coulisse."]:[]),
        ...(doors.length?["Monter les platines et boîtiers H. Ajuster les jeux et vérifier le débattement des portes."]:[]),
        "Contrôler les fixations et prévoir un ancrage adapté au support avant mise en charge."]);
      const volume=a=>a.part.size.reduce((v,s)=>v*s,1)*1e-9;
      const mass=a=>volume(a)*c.density;
      const shelves=where(/^Tablette/);
      const sag=shelves.map(a=>{
        const [L,t,b]=a.part.size,F=(c.payload+mass(a))*9.81,I=b*t**3/12;
        return {id:a.part.id,L,def:5*F*L**3/(384*c.elastic*I),stress:3*F*L/(4*b*t*t),limit:L/300};
      });
      const pivot=left.hi[2];
      let restoring=0;
      for(const a of panels){
        let z=a.pos[2];
        if(a.part.drawer)z+=c.runner;
        if(a.part.name.startsWith("Façade"))z+=a.part.size[0]/2;
        restoring+=mass(a)*9.81*(pivot-z)/1000;
      }
      for(const a of fronts)restoring-=c.drawerLoad*9.81*(c.runner/2-u.t)/1000;
      const maxDoor=Math.max(0,...doors.map(mass));
      const maxDrawer=Math.max(0,...fronts.map(a=>c.drawerLoad+panels.filter(b=>b.part.drawer===a.part.drawer).reduce((s,b)=>s+mass(b),0)));
      if(maxDoor && (!c.doorRating||maxDoor>c.doorRating))warn(c.doorRating?"Charge des charnières dépassée.":"Capacité des charnières à renseigner.");
      if(maxDrawer && (!c.slideRating||maxDrawer>c.slideRating))warn(c.slideRating?"Charge des coulisses dépassée.":"Capacité des coulisses à renseigner.");
      const tipping=c.push*u.h/1000;
      if(restoring<=tipping)warn("Basculement possible dans le scénario ouvert. Ancrage à dimensionner.");
      if(!u.back)warn("Sans fond, contrôler le contreventement.");
      if(sag.some(s=>s.def>s.limit))warn("Flèche de tablette supérieure à L/300.");
      if(sag.some(s=>s.stress>c.allowable))warn("Contrainte de flexion supérieure à la limite saisie.");
      if(doors.length)warn("Vérifier gabarit, recouvrement, masse de porte et nombre de charnières auprès du fabricant.");
      if(fronts.length)warn("Vérifier gabarit, course et capacité des coulisses choisies.");
      analysis.push({tag,sag,restoring,tipping,maxDoor,maxDrawer,mass:panels.reduce((s,a)=>s+mass(a),0),c});
    }
    return {bores,analysis,steps,hardware:[...hardware],errors:[...new Set(errors)],warnings:[...new Set(warnings)]};
  }
  root.Joinery={defaults,options,validate,drawerSet,analyse,uv,faces};
})(globalThis);

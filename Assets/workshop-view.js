// Rendu réservé à l'atelier. Les éléments de quincaillerie illustratifs ne sont pas débités.
(function(root){
  "use strict";
  function preview(d,p,hide,opened){
    const plan=structuredClone(d.plan), parts=plan.parts.slice();
    const moving=[];
    function fitting(size,pos,rot=[0,0,0],shape="box"){
      const id="f"+plan.parts.length;
      plan.parts.push({id,label:id,name:"Accessoire",size,shape,material:"metal",qty:1});
      moving.push({kind:"part",ref:id,key:id,final:{pos,rot},holes:[],states:[]});
    }
    plan.items=plan.items.filter((item,i)=>{
      const part=parts[i],door=part.name.startsWith("Façade"),face=part.name.startsWith("Face tiroir");
      if(hide&&door)return false;
      const u=p.units[Number(part.id.split("-")[0].slice(1))-1],opt=Joinery.options(u);
      const [w,h,t]=part.size, pose=item.final;
      if(opened&&part.drawer)pose.pos[2]+=opt.runner*.78;
      if(opened&&door){
        pose.rot[1]=-Math.PI/2;
        pose.pos[0]-=w/2;pose.pos[2]+=w/2;
      }
      const world=([x,y,z])=>opened&&door?[pose.pos[0]-z,pose.pos[1]+y,pose.pos[2]+x]:
        [pose.pos[0]+x,pose.pos[1]+y,pose.pos[2]+z];
      const grip=item.holes.filter(v=>v.kind==="Poignée");
      if(grip.length){
        for(const v of grip)fitting([9,9,24],world([v.p[0],v.p[1],t/2+12]),pose.rot);
        const x=door?w/2-35:0;
        fitting([face?opt.pitch+22:14,door?opt.pitch+22:14,12],world([x,0,t/2+25]),pose.rot);
      }
      for(const v of item.holes.filter(v=>v.kind==="Boîtier")){
        fitting([opt.cup,4,opt.cup],world([v.p[0],v.p[1],-t/2-2]),[Math.PI/2,0,opened?Math.PI/2:0],"cyl");
        fitting([opt.cup+8,16,5],world([v.p[0]-8,v.p[1],-t/2-5]),pose.rot);
      }
      const rails=item.holes.filter(v=>v.kind.startsWith("Coulisse"));
      for(let j=0;j<rails.length;j+=2){
        const {p:q,n}=rails[j],length=opt.runner;
        fitting([opt.slide*.42,18,length],world([q[0]+n[0]*opt.slide*.22,q[1],q[2]+30-length/2]));
      }
      return true;
    });
    plan.items.push(...moving);
    return plan;
  }
  // Procedural finish in local millimetres. Grain follows the longest side of each panel.
  const surface=`
  float hashWood(vec2 p) {return fract(sin(dot(p,vec2(37.37,78.51)))*43758.54);}
  float woodNoise(vec2 p) {
    vec2 i=floor(p),f=fract(p); f=f*f*(3.-2.*f);
    return mix(mix(hashWood(i),hashWood(i+vec2(1.,0.)),f.x),
      mix(hashWood(i+vec2(0.,1.)),hashWood(i+vec2(1.)),f.x),f.y);
  }
  vec3 finishColor() {
    float x=dot(vLocal,uLong),y=dot(vLocal,uAcross),z=dot(vLocal,uShort);
    float edge=1.-abs(dot(normalize(vN),uShort));
    float speck=woodNoise(vLocal.xy*1.35+vLocal.zz);
    float light=.84+.16*dot(normalize(vN),normalize(vec3(-.25,1.,.55)));
    if(uFinish<.5)return light*vec3(.99,.99,.982)*(.988+.012*speck);
    if(uFinish>4.5)return vec3(.56,.59,.63)*light;
    if(uFinish>2.5)return light*(uFinish>3.5?vec3(.65,.48,.31):vec3(.83,.68,.48))*(.9+.1*speck);
    float drift=woodNoise(vec2(x*.003,y*.018))*8.+sin(x*.012+y*.017)*1.6;
    float grain=woodNoise(vec2(x*.009,(y+drift)*.7));
    float band=woodNoise(vec2(.003*x,.05*y));
    float pore=smoothstep(.72,.93,grain);
    vec3 col=mix(vec3(.58,.36,.19),vec3(.96,.80,.56),.28+.4*band+.27*grain-.18*pore);
    if(uFinish>1.5){
      col=mix(col,vec3(.99,.89,.69),.55);
      col=mix(col,vec3(.80,.62,.40)*(.9+.1*cos(z*3.1)),smoothstep(.2,.8,edge));
    }
    return col*light;
  }
  `;
  function texture(stage,d){
    const ids=new Map(d.cuts.map(a=>[a.label,a.m]));
    for(const entry of stage.parts){
      const size=entry.type.size,order=[0,1,2].sort((a,b)=>size[b]-size[a]);
      for(const mat of entry.d.faces){
        const vec=k=>mat.uniforms.uColor.value.clone().setRGB(...[0,1,2].map(a=>+(a===order[k])));
        Object.assign(mat.uniforms,{uLong:{value:vec(0)},uAcross:{value:vec(1)},uShort:{value:vec(2)},uFinish:{value:ids.get(entry.type.id)??5}});
        mat.vertexShader="varying vec3 vLocal;\n"+mat.vertexShader.replace("void main() {","void main() { vLocal=position;");
        mat.fragmentShader="varying vec3 vLocal;uniform vec3 uLong,uAcross,uShort;uniform float uFinish;\n"+
          mat.fragmentShader.replace("void main() {",surface+"void main() {").replace("mix(uColor, uTint, uTintAmt) * shade","mix(finishColor(), uTint, uTintAmt)");
        mat.needsUpdate=true;
      }
    }
  }
  root.WorkshopView={preview,texture};
})(globalThis);

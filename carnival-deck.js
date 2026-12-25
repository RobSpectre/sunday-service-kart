import * as T from "three";

// Cross sections of the suspended road. The export adapter widens the same
// route for desktop karts. Read the actual span at the edge of a portal so
// the shoulder, ribbons and rails all meet on either version of the track.
export function carnivalDeck(world,route) {
  const f=route.frame(0), edge=route.frame(0,8.24);
  const span=Math.hypot(edge.pos.x-f.pos.x,edge.pos.z-f.pos.z);
  const native=span>10, branch=native?6.62:4.82;
  const apron=native?9.62:7.43;
  const tint=new T.Color();
  const bright=[0xff4385,0xff9249,0xffcb32,0x1acfae,0x19baff,0x9260fd];
  const deck=new T.MeshLambertMaterial({vertexColors:true,side:T.DoubleSide});
  const courses=[null,...route.cuts].map(cut=>{
    const start=cut?cut.start:0, meters=cut?cut.span:route.length;
    const n=Math.ceil(meters/(cut?.ratio||1)/3);
    const frames=Array.from({length:n+1},(_,i)=>route.frame(start+meters*i/n,0,cut));
    return {cut,frames,width:cut?branch:span};
  });
  function clear(x,z,path){
    for(const other of courses){
      if(other===path)continue;
      const limit=other.width+1;
      for(const {pos:p} of other.frames){
        let d=x-p.x;
        if(Math.abs(d)>limit)continue;
        if(d*d+(z-p.z)**2<limit*limit)return false;
      }
    }
    return true;
  }

  // Group adjacent spans into cullable tiles. Slopes and camber are sampled
  // at each end; the deck has no reliance on a hidden plane underneath.
  for(const path of courses){
    const {cut,frames,width:w}=path;
    for(let start=0;start<frames.length-1;start+=32){
      const origin=frames[start].pos;
      const vertices=[],colors=[],indices=[];
      function quad(a,b,c,d,color) {
        const i=vertices.length/3;
        tint.set(color);
        for(const p of [a,b,c,d]){
          vertices.push(p.x-origin.x,p.y-origin.y,p.z-origin.z);
          colors.push(tint.r,tint.g,tint.b);
        }
        indices.push(i,i+1,i+2,i,i+2,i+3);
      }
      for(let i=start;i<Math.min(start+32,frames.length-1);i++){
        const a=frames[i],b=frames[i+1];
        for(const sign of [-1,1]){
          const at=(frame,lane,y)=>{
            const x=frame.pos.x+lane*sign*frame.side.x;
            const z=frame.pos.z+lane*sign*frame.side.z;
            return {x,y:route.height(x,z)+y,z};
          };
          const strip=(x,y,X,Y,color)=>{
            quad(at(a,x,y),at(a,X,Y),at(b,X,Y),at(b,x,y),color);
          };
          const rail=at(a,w,0);
          const paint=cut?0x16d8b1:bright[Math.floor(i/24)%6];
          const base=cut?-.08:-.053;
          strip(cut?4.45:apron,base,w+.62,base,cut?0x40baaf:0x4157af);
          strip(w+.62,base,w+.62,-.8,paint);
          strip(w+.62,-.8,w+.46,-1.05,0xfff4d6);
          strip(w+.46,-1.05,w+.26,-1.94,0x4536ad);
          strip(w+.26,-1.94,w-1,-2.21,0x24c9f5);
          strip(w-1,-2.21,0,-2.21,0x2a387d);
          if(!clear(rail.x,rail.z,path))continue;
          // Bright caps and inset white reflectors run continuously around
          // bends, opening only where another deck joins this one.
          const c=i%5===0?0xfff6ed:paint;
          strip(w-.17,-.08,w-.17,.29,0x262d6b);
          strip(w-.17,.29,w-.22,.88,c);
          strip(w-.22,.88,w-.11,1.03,0xfff7d9);
          strip(w-.11,1.03,w+.36,1.03,c);
          strip(w+.36,1.03,w+.46,.88,0xfff7d9);
          strip(w+.46,.88,w+.46,-.08,paint);
        }
      }
      const g=new T.BufferGeometry();
      g.setAttribute("position",new T.Float32BufferAttribute(vertices,3));
      g.setAttribute("color",new T.Float32BufferAttribute(colors,3));
      g.setIndex(indices);
      g.computeVertexNormals();
      const mesh=new T.Mesh(g,deck);
      mesh.position.copy(origin);
      world.add(mesh);
    }
  }
}

// Render the lineup from bind-pose meshes with "node tools/unity-art.mjs buddy".
// No portraits or source photographs are read back into the scene.
import * as T from "three";
import { buddyModel, buddyNames } from "../buddy-art.js";

export function buddyLineup() {
  const width = 1680, height = 536, slot = width / buddyNames.length;
  const paper = document.createElement("canvas");
  paper.width = width;
  paper.height = height;
  const c = paper.getContext("2d");
  c.fillStyle = "#122046";
  c.fillRect(0,0,width,height);

  const scene = new T.Scene();
  const unit = 170;
  const camera = new T.OrthographicCamera(-width/(2*unit),width/(2*unit),229/unit,(229-height)/unit,.1,30);
  camera.position.set(0,.976,10);
  camera.lookAt(0,0,0);
  scene.add(new T.HemisphereLight(0xfffafd,0xbacedf,1.88));
  for (const [x,y,z,color,intensity] of [[5,10,8,0xffe6c3,2.25],[-3,2,2,0xb8e4ff,1.15],[2,4,-5,0xfff5dc,2.1]]) {
    const sun = new T.DirectionalLight(color,intensity);
    sun.position.set(x,y,z);
    scene.add(sun);
  }

  for (const [i,name] of buddyNames.entries()) {
    const buddy = buddyModel(i);
    const x = (i+.5)*slot;
    buddy.position.set((x-width*.5)/unit,[.016,-.034,-.023,.026][i],0);
    buddy.rotation.set(0,[.22,-.112,.119,-.21][i],[-.084,.148,-.105,.1][i]);
    buddy.scale.setScalar([1,1,1.116,1.25][i]);
    buddy.getObjectByName("glints").visible = false;
    buddy.getObjectByName("happy").visible = false;
    const flap = [.295,.481,-.156,.225][i];
    buddy.getObjectByName("wingL").rotation.z = -flap;
    buddy.getObjectByName("wingR").rotation.z = flap;
    scene.add(buddy);

    const color = ["#24dfff","#ffbe31","#96de34","#ff3d68"][i];
    c.save();
    c.translate(x,0);
    c.save();
    c.beginPath();
    c.moveTo(-slot*.5+39,0);
    c.lineTo(slot*.5+39,0);
    c.lineTo(slot*.5-39,height);
    c.lineTo(-slot*.5-39,height);
    c.closePath();
    c.clip();
    const sky = c.createLinearGradient(0,39,0,height);
    sky.addColorStop(0,color);
    sky.addColorStop(.55,color+"c2");
    sky.addColorStop(.93,color+"2d");
    c.fillStyle = sky;
    c.fillRect(-slot,0,2*slot,height);
    c.fillStyle = "#ffffff30";
    for (let row=0;row<14;row++) {
      for (let col=-11;col<=11;col++) {
        c.beginPath();
        c.arc(col*24+12*(row%2),row*21,8-row*.54,0,2*Math.PI);
        c.fill();
      }
    }
    c.restore();
    c.save();
    c.translate(0,404);
    c.scale(1,.107);
    const shadow=c.createRadialGradient(0,0,0,0,0,161);
    shadow.addColorStop(0,"#061032ba");
    shadow.addColorStop(.42,"#0610327f");
    shadow.addColorStop(1,"#06103200");
    c.fillStyle=shadow;
    c.fillRect(-162,-162,324,324);
    c.restore();

    c.translate(-8,464);
    c.transform(1,-.023,-.16,1,0,0);
    c.fillStyle="#111b3e";
    c.fillRect(-165,-39,330,76);
    c.fillStyle=color;
    c.fillRect(-165,37,330,6);
    c.fillStyle="#fffbe7";
    c.font="47px Bungee";
    c.textAlign="center";
    c.fillText(name,0,15);
    c.restore();
  }
  const renderer=new T.WebGLRenderer({alpha:true,antialias:true});
  renderer.setSize(width*2,height*2,false);
  renderer.render(scene,camera);
  c.imageSmoothingQuality="high";
  c.drawImage(renderer.domElement,0,0,width,height);
  scene.traverse(o=>{
    if (!o.isMesh) return;
    o.geometry.dispose();
    o.material.dispose();
  });
  renderer.dispose();
  return paper.toDataURL("image/png").split(",")[1];
}

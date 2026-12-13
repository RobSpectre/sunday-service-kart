// Snapshot this game's own generated title art, portraits and loot as Unity textures.
import { chromium } from 'playwright';
import { writeFileSync, mkdirSync } from 'node:fs';
import { pathToFileURL, fileURLToPath } from 'node:url';
import path from 'node:path';
process.chdir(fileURLToPath(new URL('../',import.meta.url)));
const dest='UnityClient/Assets/Resources/UI/';
mkdirSync(dest,{recursive:true});
const browser=await chromium.launch({executablePath:process.env.CHROME||'/usr/bin/google-chrome', args:['--no-sandbox','--enable-unsafe-swiftshader']});
try{
 const p=await browser.newPage({viewport:{width:1920,height:1080},reducedMotion:'reduce'});
 await p.goto(pathToFileURL(path.resolve('Sunday Service Kart.html')).href);
 await p.waitForSelector('#drivers img',{state:'attached',timeout:60000});
 await p.waitForFunction(()=>document.querySelector('#item').style.getPropertyValue('--loot0'));
 const blobs=await p.evaluate(async()=>{
   const out={};
   async function art(name,source,w,h,format='png'){
     const img=new Image(); img.src=source;await img.decode();
     const c=document.createElement('canvas');c.width=w;c.height=h;
     c.getContext('2d').drawImage(img,0,0,w,h);
     out[name+'.'+(format==='png'?'png':'jpg')]=c.toDataURL('image/'+format,.94).split(',')[1];
   }
   for(const [i,el] of [...document.querySelectorAll('#drivers img')].entries())
     await art('Driver'+i,el.src,330,355);
   const url=css=>css.slice(css.indexOf('data:'),css.lastIndexOf(')')).replace(/["']$/,'');
   const style=document.querySelector('#item').style;
   for(let i=0;i<=13;i++) await art('Loot'+i,url(style.getPropertyValue('--loot'+i)),170,170);
   await art('Atlas',url(document.documentElement.style.getPropertyValue('--sheet')),1536,1024,'jpeg');
   await art('Prairie',url(document.querySelector('#horizon').style.backgroundImage),1672,941,'jpeg');
   for(const [i,el] of [...document.querySelectorAll('#pack canvas')].entries())
     await art('Car'+[4,5,0,3,1,2][i],el.toDataURL(),540,540);
   return out;
 });
 for(const [file,data] of Object.entries(blobs)) writeFileSync(dest+file,Buffer.from(data,'base64'));
 await p.addStyleTag({content:'html,body,main,#title { background:transparent!important } #title>*:not(h1),nav {display:none!important} h1,h1 *{animation:none!important;opacity:1!important}'});
 await p.locator('h1').screenshot({omitBackground:true,path:dest+'Logo.png'});
 console.log(Object.keys(blobs));
}finally{await browser.close()}

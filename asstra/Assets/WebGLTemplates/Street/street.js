'use strict';
const el=id=>document.getElementById(id);
// Phones and tablets get touch buttons, computers get keyboard and mouse.
// A device with both switches to whatever the player uses. ?touch=1 keeps the buttons for tests.
const forced=location.search.includes('touch=1');
let mobile=forced||matchMedia('(pointer:coarse)').matches;
const body=document.body, canvas=el('game'), bar=document.querySelector('progress');
const input=window.streetInput=[0,0,0,0,0,0,0,0,+mobile,0,0];
body.classList.toggle('touch',mobile);
// Unity keeps its audio context private. Remember it to mute the game in a hidden tab.
const sounds=[];
for(const name of ['AudioContext','webkitAudioContext']){
 const Native=window[name];
 if(Native)window[name]=class extends Native{constructor(...options){super(...options);sounds.push(this)}};
}
let current=-1, shownSpeed,playing=false;
const pressed=new Map();
let x=0,y=0;
function axis(){
 const held=key=>Array.from(pressed.values()).includes(key);
 input[0]=x; input[1]=current===2?Number(held('gas'))-Number(held('reverse')):y;
 input[6]=+held('brake'); input[7]=+(held('run')||Math.hypot(x,y)>.92);
}
function reset(){
 pressed.clear();input.fill(0,0,8);x=y=0;
 el('stick').firstElementChild.style.transform='';
 document.querySelectorAll('.pressed').forEach(b=>b.classList.remove('pressed'));
}
window.streetHUD=(mode,speed)=>{
 if(mode!==current){
  if(mode>1&&mode<4||current===2||current===3)reset();
  current=mode;
  body.classList.toggle('busy',mode===3);
  body.classList.toggle('car',mode===2);
  body.classList.toggle('available',[1,2,4].includes(mode));
  el('action').textContent=mode===2?'Выйти':mode===4?'Угнать':'Сесть';
 }
 if(speed!==shownSpeed){shownSpeed=speed;el('speed').textContent=(speed<0?'R  ':'')+Math.abs(speed)+' км/ч'}
};
function pointer(node,start,move,end){
 let id=null;
 node.addEventListener('pointerdown',e=>{
  if(id!==null)return;
  e.preventDefault();id=e.pointerId;node.setPointerCapture(id);start(e);
 });
 node.addEventListener('pointermove',e=>{if(id===e.pointerId)move(e)});
 for(const type of ['pointerup','pointercancel','lostpointercapture'])node.addEventListener(type,e=>{
  if(id===e.pointerId){id=null;end(e)}
 });
}
const stick=el('stick');
function steer(e){
 const b=stick.getBoundingClientRect(),r=b.width*.34;
 let dx=(e.clientX-b.left-b.width/2)/r,dy=(e.clientY-b.top-b.height/2)/r;
 let norm=Math.max(1,Math.hypot(dx,dy));
 x=dx/norm;y=-dy/norm;
 if(Math.hypot(x,y)<.09)x=y=0;
 stick.firstElementChild.style.transform='translate('+x*r+'px,'+(-y*r)+'px)';axis();
}
pointer(stick,steer,steer,()=>{x=y=0;stick.firstElementChild.style.transform='';axis()});
let lx,ly;
pointer(el('look'),e=>{lx=e.clientX;ly=e.clientY},e=>{
 input[2]+=(e.clientX-lx)*1.55;input[3]+=(ly-e.clientY)*1.55;lx=e.clientX;ly=e.clientY;
},()=>{});
for(const key of ['jump','run','action','gas','brake','reverse','radio']){
 const b=el(key);
 pointer(b,e=>{
  pressed.set(e.pointerId,key);b.classList.add('pressed');
  if(key==='action')input[4]=1;
  if(key==='jump')input[5]=1;
  if(key==='radio')input[9]=1;
  axis();
 },()=>{},e=>{pressed.delete(e.pointerId);b.classList.remove('pressed');axis()});
}
function control(touch){
 if(forced||touch===mobile)return;
 mobile=touch;reset();input[8]=+touch;body.classList.toggle('touch',touch);current=-1;hint();
 if(touch)document.exitPointerLock?.();
}
function hint(){const help=el('help');if(help)help.textContent=mobile?'Поверните телефон горизонтально. Слева — движение, справа — обзор. Отведите стик до края, чтобы бежать.':'WASD — движение · Shift — бег · Пробел — прыжок или тормоз · F — сесть или выйти · Q — радио · Мышь — обзор · Esc — отпустить мышь'}
function lock(){if(!mobile)try{canvas.requestPointerLock?.()?.catch?.(()=>{})}catch{}}
document.addEventListener('pointerlockchange',()=>{
 const held=document.pointerLockElement===canvas;input[10]=+held;body.classList.toggle('held',held);
});
window.addEventListener('pointerdown',e=>{if(e.pointerType==='touch')control(true)},true);
window.addEventListener('keydown',e=>{if(playing&&['KeyW','KeyA','KeyS','KeyD'].includes(e.code))control(false)},true);
for(const node of [canvas,el('resume')])node.addEventListener('click',()=>{if(playing){canvas.focus();lock()}});
// Some browsers refuse to lock the pointer: then drag with the left button to look around.
canvas.addEventListener('pointermove',e=>{
 if(mobile||input[10]||!playing||!(e.buttons&1))return;
 input[2]+=e.movementX*1.55;input[3]-=e.movementY*1.55;
});
window.addEventListener('blur',reset);
document.addEventListener('visibilitychange',()=>{
 reset();
 for(const audio of sounds)(document.hidden?audio.suspend():audio.resume()).catch(()=>{});
});
canvas.addEventListener('webglcontextlost',()=>{if(playing)location.reload()});
window.addEventListener('contextmenu',e=>e.preventDefault());
async function fullscreen(){
 try{
  if(document.fullscreenElement){await document.exitFullscreen();return}
  await document.documentElement.requestFullscreen?.();
  if(document.fullscreenElement)await screen.orientation?.lock?.('landscape');
 }catch{}
}
el('full').onclick=fullscreen;
function failed(error){
 console.error(error);
 el('status').textContent='Не удалось запустить игру. Проверьте WebGL 2 и обновите страницу.';
 bar.hidden=true;el('start').hidden=false;el('start').textContent='Повторить';el('start').onclick=()=>location.reload();
}
function boot(config){
 hint();
 createUnityInstance(canvas,config,p=>{
  bar.value=p;el('status').textContent='Загрузка  '+Math.round(p*100)+' %';
 }).then(instance=>{
  bar.hidden=true;el('status').hidden=true;el('start').hidden=false;
  el('start').onclick=()=>{
   if(playing)return;
   playing=true;el('splash').remove();body.classList.add('ready');canvas.focus();reset();
   if(mobile)fullscreen();else lock();
  };
 }).catch(failed);
}

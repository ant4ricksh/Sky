"use strict";
const $=id=>document.getElementById(id),send=s=>chrome.webview.postMessage(s);
const orb=$('orb'),panel=$('panel'),cmd=$('cmd'),prefs=$('prefs'),setup=$('setup'),answer=$('answer'),trace=$('trace'),review=$('review'),source=$('source');
const reduced=matchMedia('(prefers-reduced-motion: reduce)').matches;
let opened=false,live=false,busy=false,state='ready',detail=false,morph=0,velocity=0,prev='',start=null,moved=false,x=.18,y=.04,targetX=x,targetY=y,level=0,lens=null;
let receivePixels=()=>{};
function startLens(){
 try{lens=makeLens($('lens'));orb.dataset.renderer=lens?'webgl':'css';if(lens)send('lens-ready')}
 catch(e){orb.dataset.renderer='css';console.error(e)}
}
$('lens').onwebglcontextlost=e=>{e.preventDefault();send('lens-lost');lens=null;receivePixels=()=>{};$('lens').style.opacity='0'};
$('lens').onwebglcontextrestored=startLens;
function resize(){
 let large=!setup.hidden||!prefs.hidden||!review.hidden||detail;
 orb.classList.toggle('detail',large&&!busy);
 const k=Math.max(0,Math.min(1,morph)),r=50-14*k,w=100+232*k,h=100+((large&&!busy)?176:74)*k;
 const shape=[w,h,r].map(n=>Math.round(n*devicePixelRatio)).join(',');
 if(shape!==prev){
  prev=shape;send('shape:'+shape);orb.style.width=w+'px';orb.style.height=h+'px';orb.style.borderRadius=r+'px';
 }
 panel.style.opacity=Math.max(0,(k-.65)/.35);
 $('bubble').style.opacity=1-k;
 return [w,h,r,k];
}
function openPanel(on,focus=false){
 opened=on;panel.inert=!on;orb.setAttribute('aria-expanded',on);
 if(on){orb.removeAttribute('role');orb.setAttribute('aria-label','Sky');if(focus)setTimeout(()=>{if(opened&&!busy&&prefs.hidden&&setup.hidden)cmd.focus({preventScroll:true})},300)}
 else{orb.setAttribute('role','button');orb.setAttribute('aria-label','Open Sky');orb.focus({preventScroll:true});prefs.hidden=true}
}
function modal(el){
 for(const item of panel.children)item.inert=!!el&&el!==item;
 if(el){openPanel(true);el.hidden=false}
 resize();
}
function back(){prefs.hidden=true;modal(null)}
$('more').onclick=()=>{modal(prefs);$('back').focus({preventScroll:true})};
$('back').onclick=back;
$('fold').onclick=()=>{back();openPanel(false)};
$('closeBtn').onclick=()=>openPanel(false);
document.onkeydown=e=>{
 if(e.key==='Escape'&&setup.hidden){if(!prefs.hidden)back();else openPanel(false)}
 if(e.target===orb&&['Enter',' '].includes(e.key)){e.preventDefault();openPanel(!opened)}
};
orb.onpointerdown=e=>{
 if(e.button!==0||e.target.closest('input,button,select,#answer,.sheet'))return;
 start=[e.screenX,e.screenY];moved=false;orb.setPointerCapture(e.pointerId);send('grab');
};
orb.onpointermove=e=>{
 const r=orb.getBoundingClientRect();targetX=(e.clientX-r.left)/r.width;targetY=(e.clientY-r.top)/r.height;
 if(start&&(moved||Math.hypot(e.screenX-start[0],e.screenY-start[1])>5)){moved=true;send('drag')}
};
orb.onpointerup=()=>{if(start&&!moved&&!opened)openPanel(true);start=null};
orb.onpointercancel=()=>start=null;
orb.onpointerleave=()=>{targetX=.18;targetY=.04};
orb.ondblclick=e=>{if(opened&&!e.target.closest('button,input,select,.sheet,#answer'))openPanel(false)};
$('frost').oninput=()=>{$('frostReadout').textContent=$('frost').value+'%'};
$('frost').onchange=()=>send('frost:'+$('frost').value);
$('refraction').onchange=()=>send($('refraction').checked?'glass-on':'glass-off');
source.onchange=()=>send('input:'+source.value);
for(const action of ['quit','help','ai'])$(action).onclick=()=>{back();send(action==='ai'?'setup':action)};
for(const action of ['mic','live','stop'])$(action+'Btn').onclick=()=>send(action);
for(const action of ['approve','decline','skip','install'])$(action).onclick=()=>{if(action==='install')$('install').disabled=true;send(action)};
panel.onsubmit=e=>{e.preventDefault();if(cmd.value.trim()&&!busy&&review.hidden&&setup.hidden){send('run:'+cmd.value.trim());cmd.value=''}};
const peaks=Array(60).fill(0),ink=trace.getContext('2d'),wave=$('wave'),ctx=wave.getContext('2d');
function spectrum(c,w){
 const g=c.createLinearGradient(0,0,w,0);
 ['#75e6ff','#d7a8ff','#48eeff','#5fa2ff','#ff91aa','#ffc27c','#71eaff'].forEach((color,i)=>g.addColorStop(i/6,color));return g;
}
function plot(v){
 level=v;peaks.shift();peaks.push(v);ink.clearRect(0,0,720,58);ink.fillStyle=spectrum(ink,720);
 peaks.forEach((p,i)=>{let h=1+p*27;ink.fillRect(12*i+2,29-h,6,2*h)});
}
function drawWave(t){
 const w=720,h=248;
 if(wave.width!==w){wave.width=w;wave.height=h}
 ctx.clearRect(0,0,w,h);ctx.globalCompositeOperation='lighter';
 const g=spectrum(ctx,w);
 const env=u=>.45+.55*Math.sin(u*Math.PI);
 function curve(u,j){return env(u)*(Math.sin(u*10+t+j*.095)*69+Math.cos(u*6-t*.85+j*.13)*29)}
 ctx.fillStyle=g;
 for(let i=0;i<100;i++){
   const u=i/99,a=Math.abs(curve(u,0))*(.62+.29*Math.sin(u*24+t*2.8)**2)+5;
   ctx.globalAlpha=.48;ctx.fillRect(i*7.25,124-a,3,2*a);
   ctx.globalAlpha=.72;ctx.fillRect(i*7.25,124-a*.42,3,a*.84);
 }
 for(let j=-8;j<=8;j++)for(const dir of [-1,1]){
   ctx.beginPath();
   for(let i=0;i<=w;i+=3){const u=i/w;ctx.lineTo(i,124+dir*curve(u,j)*(.86+.11*Math.cos(j*.44)))}
   ctx.strokeStyle=g;ctx.shadowBlur=j===0?12:0;ctx.shadowColor="#58eeff";ctx.globalAlpha=j===0?.96:.24;ctx.lineWidth=j===0?2.8:1.45;ctx.stroke();
 }
 ctx.shadowBlur=0;ctx.globalAlpha=.7;ctx.fillRect(0,123,w,2);ctx.globalCompositeOperation='source-over';
}
function message(text,expanded=false){
 answer.textContent=text;answer.scrollTop=0;detail=expanded||text.length>34||(state==="listening"&&text.length>0);resize();
}
function scope(){
 const show=state==='listening'&&review.hidden;
 if(show&&trace.hidden){peaks.fill(0);plot(0)}
 trace.hidden=$('scope').hidden=!show;
}
chrome.webview.addEventListener('message',e=>{
 const m=e.data;
 if(m.type==='frost'){$('frost').value=m.value;$('frost').oninput();return;}
 if(m.type==='glass'){$('refraction').checked=m.active;return;}
 if(m.type==='backdrop'||m.type==='noBackdrop'){receivePixels(m);return;}
 if(m.type==='inputs'){
  source.replaceChildren(...m.list.map((s,i)=>new Option(s,i-1)));source.value=m.selected;
  $('device').textContent=m.muted?'Muted in Windows · Select another mic':'Changing input stops listening.';return;
 }
 if(m.type==='setup'){
  modal(setup);$('desc').textContent=m.text;$('install').textContent=m.button;$('install').disabled=m.busy;
  $('skip').textContent=m.busy?'Continue in background':m.skip;return;
 }
 if(m.type==='hide'){setup.hidden=true;modal(null);return}
 if(m.type==='review'){
  review.hidden=!m.show;$('liveBtn').hidden=m.show;cmd.readOnly=m.show||busy;
  $('micBtn').disabled=$('more').disabled=m.show;scope();resize();return;
 }
 if(m.type==='promptReady'){$('sub').textContent='Say “Run it” or “Cancel”';return}
 if(m.type==='countdown'){$('remaining').textContent=m.seconds?m.seconds+'s':'';return}
 if(m.type==='meter'){
  if(trace.hidden)return;
  plot(m.level);

  if(m.silent&&!live)$('sub').textContent='No signal · Check input';
  else if($('sub').textContent.startsWith('No signal'))$('sub').textContent='';
  return;
 }
 if(m.type!=='status')return;
 state=m.state;live=m.live;busy=state==='working';orb.dataset.state=state;
 $('stopBtn').hidden=!busy;$('liveBtn').setAttribute('aria-pressed',live);
 $('liveBtn').title=live?'Turn off Live':'Turn on Live';$('micBtn').setAttribute('aria-pressed',state==='listening');
 cmd.readOnly=busy||!review.hidden;
 if(!live)$('remaining').textContent='';
 $('label').textContent=({ready:'Ready',listening:'Listening',working:'Working',done:'Done'})[state];
 $('sub').textContent=['Say a command · Tap to stop','Go ahead','Go ahead…','Local AI · Whisper Small','Lite · Mic off','Task complete'].includes(m.sub)?'':m.sub;
 $('sub').title=m.sub;
 if(m.sub.includes('Whisper')||m.sub.startsWith('Lite'))$('more').title=m.sub+' · Settings';
 message(busy?'':m.text,m.sub==='Using Sky');scope();
 if(m.expand)openPanel(true);
});
let last=0;
function frame(now){
 requestAnimationFrame(frame);
 const target=opened?1:0,animating=morph!==target||Math.abs(x-targetX)+Math.abs(y-targetY)>.01;
 if(now-last<(animating?14:busy?33:opened?90:75))return;
 const dt=Math.min(.035,(now-last)/1000);last=now;
 velocity+=((target-morph)*175-23*velocity)*dt;morph+=velocity*dt;
 if(reduced||Math.abs(target-morph)<.002){morph=target;velocity=0}
 x+=(targetX-x)*.34;y+=(targetY-y)*.34;
 const [w,h,r,k]=resize();
 const t=reduced?0:now/1000;
 if(lens)lens(w,h,r,k,x,y,t,busy);
 else{orb.style.setProperty('--x',x*100+'%');orb.style.setProperty('--y',y*100+'%')}
 if(busy&&opened)drawWave(t);
 if(!opened)Array.from($('mini').children).forEach((b,i)=>b.style.height=(2+(i===2?4:1)+level*11*Math.abs(Math.cos(i+t*5)))+'px');
}
resize();startLens();send('ready');requestAnimationFrame(frame);


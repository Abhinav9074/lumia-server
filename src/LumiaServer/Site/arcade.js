// Each visitor has a distinct silhouette, suit, visor and getaway line.
const cast=[
 ['Volt Hare','#7845cb','#f7ea63','I was never hare.'],
 ['Captain Koi','#ed7045','#acf9ff','Gone phishing!'],
 ['Mossback','#58ac62','#fff294','Time to leaf.'],
 ['Comet Kid','#367ccf','#ffb8de','My planet needs me!'],
 ['Baron Byte','#c34b8a','#70ffdc','Delete the evidence!']
]
const portrait=guest.querySelector('canvas'),ctx=portrait.getContext('2d')
const bubble=guest.querySelector('span'),caught=new Set()
let visitor=0,guestTimer,escapeTimer,escaping=false,racing=false
function drawGuest(i,step=0){
 const [,suit,trim]=cast[i]
 const ink='#192238'
 ctx.clearRect(0,0,24,26)
 function rect(x,y,w,h,color=ink){ctx.fillStyle=color;ctx.fillRect(x,y,w,h)}
 function block(x,y,w,h,color){rect(x,y,w,h);rect(x+1,y+1,w-2,h-2,color)}
 const swing=Math.round(Math.sin(step)*2)
 for(const d of [-1,1]){
 const x=d===1?13:7
 block(x+d*swing,20-Math.max(0,d*swing),5,5,suit)
 rect(x+d*swing-1,24-Math.max(0,d*swing),6,2)
 block(x+d*3-d*swing,15,5,6,trim)
 }
 block(6,13,13,9,suit);rect(7,19,11,2);rect(11,16,3,3,trim)
 if(i===0){block(6,0,4,10,trim);block(14,1,4,9,trim)}
 if(i===1){block(14,4,8,5,trim);block(17,2,6,4,suit);block(18,10,6,5,suit)}
 if(i===2){block(5,3,14,6,trim);block(10,0,5,5,suit);block(15,1,5,4,suit)}
 if(i===3){block(10,3,9,5,trim);block(15,1,8,4,trim);rect(21,0,3,2,suit)}
 if(i===4){block(4,2,17,7,trim);for(let x of [4,11,18])rect(x,0,3,4)}
 block(4,6,16,10,suit);rect(3,9,15,5);rect(5,10,4,2,trim);rect(11,10,4,2,trim)
 rect(6,10,2,1,'white');rect(12,10,2,1,'white')
 if(i===3)block(17,8,5,7,trim)
 if(i===4)rect(7,14,7,2,ink)
}
function hideGuest(){
 clearTimeout(guestTimer);clearInterval(escapeTimer)
 guest.hidden=true;escaping=false
}
function visit(i){
 hideGuest()
 if(racing||walking)return
 visitor=i;guest.hidden=false
 guest.className=reduce.matches?'':'sneak'
 drawGuest(i)
 guest.setAttribute('aria-label','Catch '+cast[i][0])
 bubble.textContent=caught.has(i)?cast[i][0]:'Catch me!'
 if(!reduce.matches)guestTimer=setTimeout(()=>flee(false),6100)
}
function flee(tagged){
 if(escaping||guest.hidden)return
 escaping=true;clearTimeout(guestTimer)
 if(tagged){
 caught.add(visitor);tone(8)
 bubble.textContent=cast[visitor][2]+' '+caught.size+'/5'
 if(caught.size===5)bubble.textContent='★ All 5 caught!'
 }
 guest.className=reduce.matches?'':'escape'
 let phase=0
 if(!reduce.matches)escapeTimer=setInterval(()=>drawGuest(visitor,++phase),75)
 guestTimer=setTimeout(()=>{
 hideGuest()
 guestTimer=setTimeout(()=>visit((visitor+1)%5),1500)
 },1800)
}
guest.onclick=()=>flee(true)
visit(0)

// An opt-in, eight-obstacle run. Normal navigation stays available.
let runFrame,previous,progress,cleared,round,health,best=0,jumpTime,waiting
function stopDash(){
 if(!racing)return
 cancelAnimationFrame(runFrame);racing=false;walking=false
 dash.hidden=true;player.style.translate='';hazard.hidden=false
 jumpBtn.hidden=false
}
function exitDash(){
 stopDash();travel(current)
}
function readout(){
 dashScore.textContent='♥ '+health+'   ·   '+cleared+'/8 cleared   ·   Best '+best
}
function startDash(){
 stopDash();hideGuest();cancelAnimationFrame(frame)
 if(leap){leap.cancel();leap=0}
 racing=true;held=null;position=target=current
 intro.hidden=panel.hidden=hud.hidden=true;dash.hidden=false
 progress=-.6;round=cleared=0;health=3;previous=performance.now();jumpTime=-1
 walking=!reduce.matches;face=1;waiting=false
 player.style.left='23%';tag.textContent='RUN!'
 tip.textContent=reduce.matches?'Choose Jump for bugs or Duck for drones.':'Jump the bugs! Tap, press Space or ↑.'
 bounce.textContent=reduce.matches?'Jump':'↑ Jump'
 duck.hidden=!reduce.matches
 readout();spawn();runFrame=requestAnimationFrame(run)
}
function spawn(){
 hazard.hidden=false
 hazard.textContent=reduce.matches&&Math.random()<.5?'🛸':'🐛'
 hazard.style.left='65%'
}
function resolveObstacle(ok){
 if(ok){cleared++;tone(5);tag.textContent='NICE!'}
 else{health--;tone(-5);tag.textContent='OUCH!'}
 best=Math.max(best,cleared);readout();round++
 if(!health||round===8){
 waiting=true;walking=false;hazard.hidden=true;player.style.translate=''
 tip.textContent=(cleared===8?'Perfect run! QA is speechless.':health?'Made it to release!':'The bugs won this sprint.')+' Score '+cleared+'/8.'
 bounce.textContent='Play again';duck.hidden=true
 }else{progress=-.23;spawn()}
}
function dashJump(){
 if(waiting)return startDash()
 if(reduce.matches)return resolveObstacle(hazard.textContent==='🐛')
 if(jumpTime<0){jumpTime=0;tone(7)}
}
function run(now){
 if(!racing||waiting||reduce.matches)return
 const dt=Math.min(42,now-previous)
 previous=now
 camera+=dt*.00036;stride+=dt*.019
 progress+=dt/(1430-round*79)
 if(jumpTime>=0){
 jumpTime+=dt
 if(jumpTime>690)jumpTime=-1
 }
 const height=jumpTime<0?0:Math.sin(Math.PI*jumpTime/690)*105
 player.style.translate='0 -'+height+'px'
 hazard.style.left=(100-77*progress)+'%'
 if(progress>=1)resolveObstacle(height>32)
 runFrame=requestAnimationFrame(run)
}
document.addEventListener('click',e=>{if(e.target.closest('[data-run]'))startDash()})
quit.onclick=exitDash
bounce.onclick=hazard.onclick=dashJump
duck.onclick=()=>resolveObstacle(hazard.textContent==='🛸')

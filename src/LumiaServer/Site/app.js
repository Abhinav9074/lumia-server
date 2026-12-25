const names=['Home','Journey','Projects','Skills','Interests','Contact']
const github='https://github.com/Abhinav9074'
const link=(url,title)=>`<a href="${url}" target="_blank" rel="noopener">${title} ↗</a>`
const repo=(path,title='View code')=>link(github+'/'+path,title)
const projects=[
 ['Moto Sound Flow','I built the Android and iOS companion app for Motorola speakers using Flutter, Kotlin and Swift. I worked directly with Motorola engineers in India and China to agree on how the app and firmware communicate.</p><p>I handled Bluetooth Low Energy onboarding, device activation and Wi-Fi setup. For ultra-wideband proximity features, I coordinated ranging sessions so two features couldn’t fight over the same hardware.',link('https://play.google.com/store/apps/details?id=com.motorola.motospeaker','Google Play')+link('https://apps.apple.com/in/app/moto-sound-flow/id6755713045','App Store')],
 ['Yohire','As the solo developer, I built the Flutter job search app and its NestJS backend. I used BLoC for state management, cached API responses to cut repeat requests and added job alerts, deep links, Firebase Remote Config and Google Play Billing.',link('https://play.google.com/store/apps/details?id=com.yohiresoftwares.yohirejobs','Google Play')],
 ['Inovact Social','I helped ship this community app on Android and iOS. I built real-time chat with Socket.IO and integrated Firebase Authentication and push notifications into the Flutter app.',link('https://play.google.com/store/apps/details?id=in.pranaydas.inovact','Google Play')+link('https://apps.apple.com/in/app/inovact-social/id6742887820','App Store')],
 ['Yohire Recruiter','I built a Flutter Web search tool for recruiters. A Gemini chatbot helps filter résumés, and a cache keeps repeat searches fast. I used BLoC to manage search state.'],
 ['Chattersphere','I built user and admin interfaces for a social app with interest-based discussions, chat and communities. I used Firestore and BLoC, integrated live location sharing with Google Maps and added Google Pay and Gemini automation.'],
 ['Finanzen','I built a money manager with category budgets and a way to restore deleted transactions. Hive stores income and expenses locally, and Syncfusion Charts turns them into spending reports.',repo('Finanzen---Money-Manager')+link('https://www.amazon.in/Default-User-Finanzen-Money-Manager/dp/B0CLD95S4Z/','Amazon Appstore')]]
const pages=['',`<h2>My journey</h2>
<small>JUN 2025 – PRESENT · BENGALURU</small><h3>Libre Wireless Technologies</h3><p>As Senior Mobile App Engineer, I build Flutter apps that discover, set up and control connected devices. I bridge Flutter to native Android and iOS code and work with firmware and QA engineers to track down dropped connections, memory issues and background tasks that stop unexpectedly.</p>
<small>MAR – MAY 2025 · BENGALURU</small><h3>Bytedocker</h3><p>As a contract Software Engineer, I built Flutter features, wrote Swift for iOS, developed APIs with NestJS and Node.js, and deployed and maintained services on AWS.</p>
<small>APR 2024 – MAR 2025 · KOZHIKODE</small><h3>Yohire</h3><p>As Full Stack Mobile Developer, I built and maintained job search and recruitment tools across Android, iOS and the web. I worked with designers on the Flutter interfaces and built the NestJS APIs behind them.</p>
<small>2020 – 2023</small><h3>University of Calicut</h3><p>Bachelor of Computer Applications (BCA)</p>`,
 '<h2>Selected projects</h2>'+projects.map(([title,body,url],i)=>`<details ${i?'':'open'}><summary>${title}</summary><p>${body}</p>${url||''}</details>`).join('')+link(github,'More on GitHub'),
 `<h2>Technical skills</h2><h3>Mobile & web</h3><p>Flutter and Dart for shared interfaces, Kotlin and Swift for native features. I use platform channels to connect the two, and BLoC to manage state.</p>${repo('News-App-Clean-Architecture','Clean Architecture example')}
<h3>Connected devices</h3><p>Bluetooth Low Energy (BLE), Wi-Fi provisioning, device discovery and activation, TCP/IP and UDP sockets, and ultra-wideband (UWB) ranging.</p>
<h3>Backend & cloud</h3><p>NestJS, Node.js, REST APIs, WebSockets and authentication. I work with Firebase, Firestore, PostgreSQL and MongoDB, and deploy services on AWS.</p>${repo('Ticker---To-Do-App---Full-stack','Full-stack task app')}
<h3>Testing & releases</h3><p>I use profiling and logs to debug memory and concurrency issues. My release tools include GitHub, Android Studio, Xcode, Postman, CI/CD, App Store Connect and Google Play Console.</p>`,
 `<h2>What I explore</h2><h3>One problem, different approaches</h3><p>I built versions of a student app using different state management tools. Compare how the same problem looks in each codebase.</p>${repo('student-app-flutter-provider','Provider')}${repo('Student-App-Using-GetX','GetX')}<h3>Playful interfaces</h3><p>Small games give me a way to experiment with interaction and feedback in Flutter.</p>${repo('Tickk-Tic-Tac-Toe-Flutter','Tic-tac-toe')}<h3>Media and devices</h3><p>My work ranges from exploring movie data with TMDB to contributing to Moto Sound Flow.</p>${repo('Amazon-Prime-Using-TMDB','TMDB project')}`,
 `<h2>Let’s work together</h2><p>Have a role or a project in mind? Tell me about the product and where I can help.</p><h3>Abhinav P</h3><p>Whitefield, Bengaluru, Karnataka, India</p><a href="mailto:abhinavp9074@gmail.com">abhinavp9074@gmail.com</a><br><a href="tel:+919074298275">+91 90742 98275</a><hr>${link(github,'GitHub')}${link('https://www.linkedin.com/in/abhinavp9074','LinkedIn')}`]
const panel=document.querySelector('article'),nav=document.querySelector('nav'),completed=new Set()
names.forEach((name,i)=>{
 let button=`<button data-go="${i}">${name}</button>`
 trail.innerHTML+=button
 if(i&&i<5)nav.innerHTML+=button
})
let audio,on=false,current=0
function tone(n){
 if(!on)return
 let o=audio.createOscillator(),g=audio.createGain(),t=audio.currentTime
 o.type='triangle';o.frequency.value=330*2**(n/6);g.gain.value=.11;g.gain.exponentialRampToValueAtTime(.001,t+.25);o.connect(g).connect(audio.destination);o.start();o.stop(t+.26)
}
function icon(){sound.innerHTML='<svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M3 9h4l5-4v14l-5-4H3z '+(on?'M15 8q4 4 0 8M18 5q7 7 0 14':'M16 9l6 6m0-6-6 6')+'"/></svg>';sound.setAttribute('aria-pressed',on)}
sound.onclick=()=>{audio??=new AudioContext();audio.resume();on=!on;icon();tone(3)};icon()
const hud=document.querySelector('#hud'),resumeBtn=document.querySelector('#resume'),jumpBtn=document.querySelector('#jump')
const tag=player.querySelector('b')
let position=0,target=0,frame,lastTime,speed,leap=0,held=null
const anchor=()=>mobile.matches?.35:.65
function status(){
 document.querySelectorAll('nav button,#trail button').forEach(el=>{
 const n=+el.dataset.go
 el.classList.toggle('visited',completed.has(n))
 el.classList.toggle('active',current===n)
 el.setAttribute('aria-current',current===n?'step':'false')
 })
 score.textContent='★ '+completed.size+'/5 missions'
 tag.textContent=completed.size===5?'★ MVP':completed.size?'★ '+completed.size+'/5':'PLAYER 1'
}
function pose(){
 const offset=Math.sin(position*Math.PI*2)*.105
 player.style.left=(anchor()+offset)*100+'%'
 camera=position-offset
 stage=Math.round(position)
 stride=position*world.clientWidth/13
 trail.style.setProperty('--progress',position/5*89+'%')
 if(reduce.matches&&!walking)draw(0)
}
function arrive(){
 walking=false;current=target;held=null;face=1
 pose();status();tone(current);visit(current%5)
 hud.hidden=true;intro.hidden=current!==0
 if(current)completed.has(current)?reveal():mission()
}
function tick(now){
 const delta=Math.min(48,now-lastTime)
 lastTime=now
 const diff=target-position
 position+=Math.sign(diff)*Math.min(Math.abs(diff),delta*speed)
 if(Math.abs(target-position)<.0001){position=target;arrive();return}
 pose();frame=requestAnimationFrame(tick)
}
function travel(n){
 stopDash();hideGuest()
 cancelAnimationFrame(frame)
 target=Math.min(5,Math.max(0,n))
 panel.hidden=true;intro.hidden=true;hud.hidden=false
 resumeBtn.hidden=true
 const distance=Math.abs(target-position)
 if(distance<.001||reduce.matches){position=target;arrive();return}
 walking=true;face=Math.sign(target-position)
 tag.textContent=(face<0?'← ':'')+names[target]+(face>0?' →':'')
 speed=Math.max(1/1850,distance/2600)
 lastTime=performance.now();frame=requestAnimationFrame(tick)
}
function move(dir){
 travel(dir>0?Math.floor(position+.001)+1:Math.ceil(position-.001)-1)
}
function pause(){
 cancelAnimationFrame(frame);walking=false;held=null
 hud.hidden=false;resumeBtn.hidden=false
 resumeBtn.textContent=position===current?'Open mission':'Continue '+(target>position?'→':'←')
 tag.textContent='COFFEE BREAK'
}
function hop(){
 if(leap)return
 tone(7)
 if(reduce.matches)return
 leap=player.animate([{translate:'0 0'},{translate:'0 -75px',offset:.43},{translate:'0 -78px',offset:.51},{translate:'0 0'}],{duration:510,easing:'ease-in-out'})
 leap.onfinish=()=>leap=0
}
player.onclick=jumpBtn.onclick=()=>racing?dashJump():hop
resumeBtn.onclick=()=>travel(target)
prev.onclick=()=>move(-1);next.onclick=()=>move(1)
document.querySelector('#close').onclick=()=>{panel.hidden=true;pause()}
document.addEventListener('click',e=>{
 const btn=e.target.closest('[data-go]')
 if(btn)travel(+btn.dataset.go)
})
document.onkeydown=e=>{
 if(racing){if(e.key==="Escape")exitDash();else if(["Space","ArrowUp"].includes(e.code)){e.preventDefault();if(!e.repeat)dashJump()}return}
 if(e.altKey||e.ctrlKey||e.metaKey)return
 if(['ArrowLeft','ArrowRight','a','d'].includes(e.key)){
 e.preventDefault()
 if(e.repeat)return
 move(['ArrowRight','d'].includes(e.key)?1:-1)
 if(walking)held={key:e.key,time:performance.now()}
 }else if(e.key==='Escape'){
 if(!panel.hidden)document.querySelector('#close').click()
 else if(walking)pause()
 else travel(0)
 }else if((e.code==='Space'&&(panel.hidden||!e.target.closest('button,summary,a')||walking))||e.key==='ArrowUp'){
 e.preventDefault();if(!e.repeat)hop()
 }else if(e.key==='Enter'&&!hud.hidden&&!resumeBtn.hidden)resumeBtn.click()
}
document.onkeyup=e=>{
 if(held?.key===e.key){
 if(performance.now()-held.time>230&&walking)pause()
 held=null
 }}
let start
world.onpointerdown=e=>{start=e.clientX;world.setPointerCapture(e.pointerId)}
world.onpointerup=e=>{
 if(racing)return dashJump()
 const d=e.clientX-start
 if(Math.abs(d)>40)move(d<0?1:-1)
 else if(e.offsetY>world.clientHeight*.78)move(e.clientX<player.offsetLeft?-1:1)
 else hop()
}
world.style.cursor='pointer'
window.addEventListener('resize',pose)
pose();status()

const titles=['','Time machine meltdown','The solo developer','Bug bounty','Beat the office bot','Inbox landing']
const button=(label,action)=>`<button class="choice" data-action="${action}">${label}</button>`
function shuffle(items){
 for(let i=items.length-1;i>0;i--){
 const j=Math.floor(Math.random()*(i+1))
 ;[items[i],items[j]]=[items[j],items[i]]
 }
 return items
}
let order,bugs,attempts
const milestones=['Study computer applications at Calicut','Build the Yohire job platform','Take a contract at Bytedocker','Join Libre Wireless Technologies']
const clues=['Start where I learned the fundamentals.','I helped people find jobs before taking a contract.','Next came a short contract in Bengaluru.','My latest stop involves connected speakers.']
function show(html){
 panel.hidden=false;hud.hidden=true
 content.innerHTML=html
 panel.scrollTop=0
 const title=content.querySelector('h2')
 title.tabIndex=-1;title.focus({preventScroll:true})
 if(!reduce.matches)panel.animate([{opacity:.3,translate:'0 10px'},{opacity:1,translate:'0'}],180)
}
function mission(){
 order=0;bugs=new Set();attempts=0
 const games=['',
 `<p>My CV fell into a time machine. Tap the milestones from earliest to latest.</p><div class="choices">${shuffle([0,1,2,3]).map(i=>button(milestones[i],i)).join('')}</div>`,
 `<p>Which of these did I build as the only app developer?</p><div class="choices">${['A menu app for a local café','An MP project for Motorola','A booking app for a neighbourhood gym'].map((v,i)=>button(v,i)).join('')}</div>`,
 `<p>Three bugs made it to production. Each catch makes the others scatter. Find all three before QA gets back.</p><div class="board bugs">${shuffle(Array.from('☕🐛💾🔧📱🐛🐛☕💻')).map((v,i)=>button(v,i)).join('')}</div>`,
 `<p>You’re X. Get three in a row against my office bot. A draw counts too.</p><div class="board grid">${Array.from({length:9},(_,i)=>button('·',i)).join('')}</div>`,
 `<p>Land the paper plane in the green zone to unlock my contact card. No actual email will be sent.</p><div id="runway"><div></div><em>➤</em></div>${button('Land it!','land')}`]
 show(`<small>MISSION 0${current} / 05 · ${names[current]}</small><h2>${titles[current]}</h2>${games[current]}<div id="feedback" role="status"></div>${button('Skip to '+names[current].toLowerCase()+' ↓','skip')}`)
 if(current===5&&reduce.matches){
 document.querySelector('#runway').outerHTML='<div class="choices">'+button('➤ Deliver locally','deliver')+'</div>'
 content.querySelector('[data-action=land]').remove()
 content.querySelector('p').textContent='Deliver the paper plane to reveal my contact card. No email will be sent.'
 }
}
function reveal(message=''){
 show(`<small>${completed.has(current)?'★ MISSION COMPLETE':'PORTFOLIO'} · ${completed.size}/5</small>`+
 (message?`<div class="reward" role="status">${message}</div>`:'')+
 (completed.size===5?'<h3>🏆 All five missions cleared. You’re hired as my recruiter!</h3>':'')+
 pages[current]+`<button class="arcade" data-run>⚡ Play Bug Dash</button>`+`<div><button class="yellow" data-go="${(current+1)%6}">${current===5?'Back home':names[current]+' →'}</button> ${button('Replay mission','replay')}</div>`)
}
function finish(msg){
 completed.add(current);status();tone(9);reveal(msg)
}
content.onclick=e=>{
 const btn=e.target.closest('[data-action]')
 if(!btn)return
 const action=btn.dataset.action,n=Number(action)
 const hint=text=>{content.querySelector('#feedback').textContent=text;tone(-3)}
 if(action==='skip')return reveal()
 if(action==='replay')return mission()
 switch(current){
 case 1:
 if(n!==order)return hint('Time loop! '+clues[order])
 btn.disabled=true;btn.textContent=(order+1)+' · '+btn.textContent;btn.parentElement.insertBefore(btn,btn.parentElement.children[order]);tone(++order)
 content.querySelector('#feedback').textContent=order+'/4 restored'
 if(order===4)finish('Timeline restored. My degree is safely back before my first job.')
 break
 case 2:
 finish((n===1?'You got it!':n===0?'The café only got my coffee order.':'My gym attendance is still in beta.')+' It was Motorola! I was the solo app developer for Moto Sound Flow.')
 break
 case 3:
 if(btn.textContent!=='🐛')return hint(btn.textContent==='☕'?'Careful. That’s the power supply.':'That one passed QA.')
 bugs.add(n);btn.textContent='✓';btn.disabled=true;tone(bugs.size)
 const loose=[...content.querySelectorAll('.bugs button:enabled')]
 const icons=shuffle(loose.map(el=>el.textContent))
 loose.forEach((el,i)=>el.textContent=icons[i])
 content.querySelector('#feedback').textContent=bugs.size+'/3 squashed'
 if(bugs.size===3)finish('Zero bugs left. Please take a screenshot. This rarely lasts.')
 break
 case 4:{
 const cells=[...content.querySelectorAll('.grid button')]
 const lines=['012','345','678','036','147','258','048','246']
 const wins=mark=>lines.some(l=>[...l].every(i=>cells[i].textContent===mark))
 btn.textContent='X';btn.disabled=true;tone(4)
 if(wins('X'))return finish('You beat the bot. It’s blaming the Wi-Fi.')
 const free=shuffle(cells.filter(c=>!c.disabled))
 if(!free.length)return finish('A draw! The bot has requested a performance review.')
 const bot=free.find(c=>{c.textContent='O';const win=wins('O');c.textContent='·';return win})||free[0]
 bot.textContent='O';bot.disabled=true
 if(wins('O')){
 cells.forEach(c=>c.disabled=true)
 content.querySelector('#feedback').innerHTML='The bot wins this round. '+button('Rematch','replay')
 }else hint('Your turn. The bot is typing…')
 break
 }
 case 5:
 if(action==='land'){
 const lane=content.querySelector('#runway').getBoundingClientRect(),plane=content.querySelector('em').getBoundingClientRect()
 const x=(plane.left+plane.width/2-lane.left)/lane.width
 if(x<.55||x>.85){
 if(++attempts===3)content.querySelector('em').style.animationDuration='3s'
 return hint(x<.55?'Too early. The plane landed in Drafts.':'Overshot! Check the spam folder.')
 }}
 finish('Delivered! My inbox is open. The next message is up to you.')
 }
}

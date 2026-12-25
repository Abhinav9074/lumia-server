const world=document.querySelector('#world'),c=world.getContext('2d'),s=sprite.getContext('2d'),mobile=matchMedia('(max-width:700px),(max-aspect-ratio:4/5)'),reduce=matchMedia('(prefers-reduced-motion:reduce)')
let camera=0, stride=0, seed,W,H,G,stage=0,walking=false,face=1
function rand(n){seed=seed*16807%2147483647;return Math.floor(n*seed/2147483647)}
function box(x,y,w,h,color){c.fillStyle=color;c.fillRect(Math.floor(x),Math.floor(y),Math.ceil(w),Math.ceil(h))}
function pine(x,y,h,dark,mid,light){
 box(x-2,y-h,5,h,'#433b36')
 for(let j=0;j<h*.9;j+=2){
 let w=Math.floor(j*.16+(j%(h/6))*.46)+rand(3)
 box(x-w,y-h+j,w*2+1,3,dark);box(x-w,y-h+j,w*1.18,2,mid)
 if(rand(4))box(x-w,y-h+j,w*.46,2,light)
 }}
function cabin(x,y,t){
 c.save();c.translate(x,y)
 const edge='#402e32',wood='#ac5632',gold='#ffcc68'
 for(let j=0;j<4;j++)box(19+Math.sin(j+t)*4,-90-((j*10+t*6)%40),7+j*2,6+j,'#fffbe49a')
 box(18,-88,12,39,edge);box(20,-86,8,32,'#a86346');box(16,-90,16,5,edge)
 box(-44,-44,88,45,edge)
 for(let j=-42;j<-3;j+=5){box(-41,j,81,4,wood);box(-39,j,77,2,'#e9974d')}
 for(let j=0;j<44;j+=2){
 let w=j*1.17
 box(-w-4,j-80,w*2+9,8,edge)
 box(-w,j-79,w*2+1,4,'#ffad52')
 if(w>9)box(-w+9,j-76,w*2-17,5,j%6?'#c3723c':wood)
 }
 for(let a of [-1,1])for(let j=0;j<46;j+=2){
 let X=a*j*1.16
 box(X-5,j-82,11,7,edge);box(X-4,j-81,9,4,j%8?'#dd4730':'#b4322c');box(X-3,j-81,7,2,'#ff8941')}
 function win(x,y,w){box(x-2,y-2,w+4,w+4,edge);box(x,y,w,w,gold);box(x,y,w,4,'#ff9635');box(x+w/2-1,y,2,w,edge);box(x,y+w/2-1,w,2,edge);box(x-4,y+w+2,w+8,2,'#64382c')}
 win(-6,-55,12);win(-34,-29,14);win(20,-29,14)
 box(-12,-31,24,31,edge)
 for(let i=-9;i<10;i+=4)box(i,-28,3,25,'#80452e')
 box(5,-15,3,3,gold);box(-15,-4,30,4,'#d48d52');box(-18,0,36,3,'#744737')
 c.restore()
}
function draw(t){
 seed=419
 const m=mobile.matches
 let sky=c.createLinearGradient(0,0,0,H*.74)
 sky.addColorStop(0,['#77d8ef','#ffbb8e','#a0acfa','#68dfce','#ffaab2','#ffd681'][stage]);sky.addColorStop(.62,'#c0f3ef');sky.addColorStop(1,'#fff2bd');box(0,0,W,H,sky)
 let sun=W*.72
 for(let j=-22;j<=22;j++){let r=Math.round(Math.sqrt(484-j*j));box(sun-r,H*(m?.49:.21)+j,2*r,1,'#fff9cb')}
 for(let i=0;i<12;i++){
 let x=(rand(W+120)+t*1.6)%(W+120)-60,y=rand(H*.39)+6
 if(x<W*.55&&y>H*.13||m&&y<H*.37)continue
 for(let j=0;j<6;j++){let h=rand(12)+3;box(x+j*8,y-h,21,h,'#fffbe6');box(x+j*8,y,21,3,'#e7fbef')}}
 for(let i=0;i<6;i++){let x=W*.57+rand(W*.36),y=H*(m?.51:.13)+rand(33);for(let k=-3;k<=3;k++)box(x+k,y-Math.abs(k)*.56+Math.sin(t*4+i)*Math.abs(k)*.4,1,1,'#295868')}
 for(let l=0;l<3;l++){
 let noise=0
 for(let x=0;x<W;x+=2){
 noise=noise*.91+rand(4)-1.5
 let y=H*((m?.67:.56)+l*.089+.054*Math.sin((x+camera*W*.24)/29+l*4)+.037*Math.sin((x+camera*W*.24)/11+l)+(!m&&x<W*.56?.14*(1-x/(W*.56)):0))+noise
 box(x,y,2,H,['#92d4ce','#62bbaf','#399686'][l])
 }}
 for(let i=0;i<W/4;i++){let x=rand(W);pine((x-camera*W*.55+W*6)%W,G,rand(34)+12,'#227567','#288773','#36987b')}
 for(let [x,h] of [[.97,145],[.91,111],[.72,92],[.68,62],[.995,91],[.01,70],[.054,43]])pine(W*((x-camera+6)%1),G,h*(m?.57:1),'#124638','#196449','#31884b')
 box(0,G-3,W,H,'#83bd45')
 for(let i=0;i<W;i++)box(rand(W),G-5-rand(6),rand(5)+1,9,rand(2)?'#70ac36':'#a7d842')
 for(let n=0;n<6;n++){
 let x=W*((m?.76:.825)+n-camera)
 if(x< -70||x>W+70)continue
 c.save();c.translate(Math.round(x),G);if(m)c.scale(.68,.68)
 if(!n)cabin(0,0,t)
 else{
 box(-3,-79,6,82,'#422e2b');box(-1,-79,2,81,'#e1914c')
 for(let j=0;j<34;j++){
 let y=-77+Math.sin(j/7+t*4)*2
 box(j,y,1,24,'#202336');box(j,y+2,1,20,'#ffbd39')
 }
 c.fillStyle='#152b35';c.font='bold 15px monospace';c.fillText('0'+n,7,-59)
 box(-27,-41,54,25,'#402e32');box(-25,-39,50,21,'#ffcd73')
 c.fillStyle='#152b35';c.font='bold 9px monospace';c.textAlign='center';c.fillText(['','Journey','Projects','Skills','Play','Contact'][n],0,-25)
 }
 c.restore()
}
 for(let i=0;i<W;i++)box(rand(W),G+rand(H-G),rand(7)+1,2,rand(2)?'#589539':'#b7da49')
 for(let x=0;x<W;x+=3){
 let y=G+H*.047+Math.sin((x+camera*W)/44)*2+rand(3)
 box(x,y,3,H*.087,'#ae7037');box(x,y+1,3,H*.073,'#ffd480');if(rand(2))box((x-camera*W+6*W)%W,y+rand(H*.067),3,1,'#e5a453')}
 for(let j=0;j<W/8;j++){
 let x=(rand(W)-camera*W+W*6)%W,y=rand(2)?G+rand(9):H-rand(H*.045)
 if(y<=G+9&&x>W*.71&&x<W*.91)continue
 box(x,y-4,1,5,'#247044');box(x-1,y-5,3,3,['#fffbd0','#ffab17','#ff6456'][rand(3)]);box(x,y-4,1,1,'#ffe052')}
 for(let j=0;j<22;j++)box((rand(W)+t*5)%W,G-rand(56)+4*Math.sin(t+j),2,2,'#fff9ac')
}
const palette={x:'#202336',h:'#453038',f:'#ffa763',w:'#fff4ce',r:'#ed5227',b:'#314876',y:'#ffb829'}
function avatar(t){
 s.clearRect(0,0,22,30);s.save();if(face<0){s.translate(22,0);s.scale(-1,1)}
 let step=walking?Math.sin(stride):0
 let rows=['     xxxxxxxxx','   xxhhhhhhhhhxx','  xhhhxxxxxxxxxxx',' xhhxxxxxxxxxxxxxx',' xxxxxxxxxxxxxxxxxx','xxxxxxxxxxxxxxx xxx','xxxxxxxxxxffxxfffx',' xxxxxxxfffffffffx',' xxxxxffffffxfffxfx',' xxxffxffffffxfffxfx'.replace('ffffff','fffff'),' xxxffxfwwfffffffwx','  xxxffwffffffffffx','    xxfffffffffffx','    xxyxxxxxxxxxx','  xxrryyyyyyyyyx',' xyxrrrrrrrrrrrx',' xyxrrrxrrrrxrrx',' xyxrrrxrrrrxrrx',' xyxfffxrrrrxffx','  xxfffxrrrrxffx','   xxxxxxxxxxxxx','    xbbbbbxbbbx','    xbbbbxxbbbx','    xbbbbxxbbbx','    xxxxx xxxxx','    xwwwwxxwwwwx','    xxxxxx xxxxxx']
 rows.forEach((row,y)=>[...row].forEach((v,x)=>{if(palette[v]){s.fillStyle=palette[v];let side=x<10?1:-1
 let leg=y>21,arm=y>15&&y<21&&(x<=7||x>=13)
 let dx=leg?side*step*(y-21)*.6:arm?-side*step*1.6:0
 let lift=leg?Math.max(0,side*Math.cos(stride)*2)*(walking?1:0):walking?Math.abs(step)*1.4:y<14&&Math.sin(t*3)>.45?1:0
 s.fillRect(Math.round(x+dx),y+2-Math.round(lift),1,1)}}));s.restore()
}
function resize(){
 H=world.height=mobile.matches?340:Math.max(235,Math.min(370,550*world.clientHeight/world.clientWidth))
 W=world.width=Math.round(H*world.clientWidth/world.clientHeight);G=Math.round(H*.81);draw(0);avatar(0)
}
new ResizeObserver(resize).observe(world);resize()
let last=0
function animate(now){if(now-last>(walking?30:75)){last=now;if(!reduce.matches)draw(now/1000);avatar(reduce.matches?0:now/1000)}requestAnimationFrame(animate)}requestAnimationFrame(animate)

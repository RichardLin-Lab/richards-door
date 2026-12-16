// Optional source for the embedded parts. Run with Node and @napi-rs/canvas.
// Each part is a still texture. Position, perspective and timing live in GameArt.cs.
const fs=require('fs'),path=require('path'),{createCanvas:make}=require('@napi-rs/canvas')
let c
const {PI:pi,sin,cos,abs,sqrt,floor,atan2,pow,min,max,hypot,exp}=Math, tau=2*pi
const clamp=x=>min(1,max(0,x)), mix=(a,b,t)=>a+(b-a)*t,frac=x=>x-floor(x),
s=(a,b,t)=>{let x=clamp((t-a)/(b-a));return x*x*(3-2*x)},ease=t=>1-(1-clamp(t))**3, rand=i=>frac(sin(27.373*i+43.43)*23883.432)
const alpha=(v,fn)=>{if(v<=0)return;c.save();c.globalAlpha*=clamp(v);fn();c.restore()}
function group(x,y,a,k,h,fn){c.save();c.translate(x,y);if(a)c.rotate(a);c.scale(k,h);fn();c.restore()}
function stops(g,cl){cl.forEach((v,i)=>typeof v==='string'?g.addColorStop(i/(cl.length-1),v):g.addColorStop(v[0],v[1]));return g}
const lin=(x,y,X,Y,...cl)=>stops(c.createLinearGradient(x,y,X,Y),cl),rad=(x,y,r,...cl)=>stops(c.createRadialGradient(x,y,0,x,y,max(.01,r)),cl)
function paint(f,b,w=1){if(f){c.fillStyle=f;c.fill()}if(b){c.strokeStyle=b;c.lineWidth=w;c.stroke()}}
function box(x,y,w,h,f,b,l=1,r=0){c.beginPath();if(r)c.roundRect(x,y,w,h,r);else c.rect(x,y,w,h);paint(f,b,l)}
function ellipse(x,y,r,h,f,b,w=1){c.beginPath();c.ellipse(x,y,max(r,.01),max(h,.01),0,0,tau);paint(f,b,w)}
function dot(x,y,r,f){ellipse(x,y,r,r,f)}
function shape(points,f,b,w=1,close=true){
 c.beginPath();c.moveTo(points[0][0],points[0][1])
 for(let i=1;i<points.length;i++)c.lineTo(points[i][0],points[i][1]);if(close)c.closePath();paint(f,b,w)
}
const line=(p,b,w=1)=>shape(p,null,b,w,false)
function arc(x,y,r,start,end,b,w=1){c.beginPath();c.arc(x,y,max(.01,r),start,end);paint(null,b,w)}
function glow(x,y,r,col,k=1){
 if(r<=0||k<=0)return
 group(x,y,0,1,k,()=>{box(-r,-r,2*r,2*r,rad(0,0,r,col,col.slice(0,7)+'00'))})
}
function txt(str,x,y,size,color,weight=500,align='center',family='Microsoft YaHei'){
 c.font=weight+' '+size+'px "'+family+'", "Microsoft YaHei", sans-serif'; c.fillStyle=color;c.textAlign=align;c.textBaseline='middle';c.fillText(str,x,y)
}
function sparkle(x,y,r,col){
 glow(x,y,r*2,col+'47')
 shape([[x,y-r],[x+r*.14,y-r*.1],[x+r*.78,y],[x+r*.1,y+r*.12],[x,y+r],[x-r*.14,y+r*.15],[x-r*.8,y],[x-r*.14,y-r*.1]],col)
}
function clip(fn){c.save();c.clip();fn();c.restore()}
function off(w,h,k,fn){let q=make(w*k,h*k),before=c;c=q.getContext('2d');c.scale(k,k);fn();c=before;return q}
function outside(fn){c.save();c.beginPath();c.rect(-260,-340,520,680);c.rect(-108,-222,216,444);c.clip('evenodd');fn();c.restore()}
function stars(x,y,w,h,count,seed=0,col='#fff9e9'){
 for(let i=0;i<count;i++){
  let v=rand(i*13+seed),a=x+rand(3*i+6+seed)*w,b=y+rand(i*3+seed+7)*h
  alpha(.17+v*.74,()=>dot(a,b,.09+v*v*.73,col))
 }
}

const zipMetal=off(15,8,3,()=>{
 shape([[0,1.1],[6,1.1],[7,.12],[11,.12],[12,1.5],[14,2],[14,5.8],[12,6.7],[7,6.5],[6,5.6],[0,5.6]],lin(0,0,0,7,'#ffffd2','#f1b543','#764020','#ffea8c','#996036'),'#2a180d',.55)
 line([[1,1.55],[6,1.55],[8,.65],[10,.65]],'#fff9c9',1.1)
 line([[10,1.6],[10,4.1]],'#5e3221',.8)
})

const panel=off(130,460,2,()=>{
 box(0,0,130,460,lin(0,0,130,16,'#231015','#5c2c24','#291015'))
 box(6,7,118,447,lin(0,0,70,459,'#ff9937','#ffd876','#f37420','#af3719'),'#d5944f',1)
 for(let j=0;j<1250;j++)dot(rand(j*3+6)*118+6,rand(j*5+72)*446+7,rand(j*27)*1.15,j%2?'#8b311006':'#fff5c725')
 for(let x=8;x<125;x+=19.2)box(x,5,2.4,448,'#43171b')
 for(let y=8;y<454;y+=32)box(6,y,118,2.7,'#421919')
 for(let y of [7,121,315,435]){box(4,y,122,8,'#260e13');box(6,y,119,1.25,'#fb9240')}
 for(let j=0;j<=6;j++)shape([[6+j*19,435],[15+j*19,413],[24+j*19,435]],'#741915','#351019',1.5)
 for(let i=0;i<2;i++){let x=4+i*118;box(x,1,5,458,'#2b1016');box(x,1,1.1,451,'#bc6124')}
 box(104,209,11,46,'#35141b','#f9bc67',1.1,5);box(107,215,4,33,'#bd7031')
})
function lantern(x,y,k,t){
 group(x,y,.086*sin(t*4+x),k,k,()=>{
  line([[0,-13],[0,12]],'#de8843',1.3)
  glow(0,23,39,'#ff6a138c')
  ellipse(0,22,12,16,lin(-12,22,12,22,'#a62211','#ff8b1a','#ffef99','#f20'),'#611108',1)
  for(let j=0;j<6;j++){let yy=12+j*4;let w=sqrt(max(0,1-((yy-22)/16)**2))*12;line([[-w,yy],[w,yy]],'#ab3b1469',.7)}
  for(let yy of [4,36])box(-6,yy,12,4,'#2d0e16','#cd7824',.85)
  for(let j=-2;j<=2;j++)line([[0,39],[j*1.7,55+3*cos(j)]],'#e04415',1.4)
 })
}

const mirror=off(240,464,2,()=>{
 box(0,0,240,464,lin(0,0,240,464,'#082447','#747cc8','#2e226a','#170e3c','#504e94','#8fd3f2'))
 for(let j=0;j<26;j++){
  let x=rand(j*3)*540-125,y=rand(3*j+1)*510-25
  shape([[x,y],[x+rand(j+84)*93,y],[x-257,y+410],[x-307,y+436]],j%2?'#e8f4ff15':'#4b216e38')
 }
 for(let x of [34,86,158,194])line([[x+98,0],[x-175,464]],'#c0d2ff1c',12)
 stars(0,0,240,464,99)
})

const wood=off(216,444,2,()=>{
 const skin=lin(6,60,203,417,'#f0ecd0','#73b4b6','#457f86','#366c80','#2a4b65')
 box(0,0,216,444,skin)
 for(let i=0;i<250;i++){
  let x=rand(i+11)*216,y=rand(i+840)*444
  line([[x,y],[x+rand(i+44)*1.25,y+rand(i+9)*168]],i%2?'#183d581d':'#fff4c537',rand(i+23)*1.3)
 }
 for(let x of [16,117])for(let y of [21,253]){
  let h=y<100?202:166
  box(x,y,83,h,skin,'#396072',2,2)
  box(x+4,y+4,75,h-8,null,'#f7d596',1.6,1)
  box(x+8,y+8,67,h-16,'#10274065','#16344e',2.4,1)
  box(x+13,y+15,57,h-29,skin,'#82afb0',2)
  line([[x+5,y+h-5],[x+78,y+h-5],[x+78,y+10]],'#c7d0b8',1.5)
 }
 for(let j=0;j<130;j++){
  let x=rand(j+21)*216,y=rand(j+16)*444
  if(x<18||x>188||y>420||abs(y-230)<12)for(let i=0;i<16;i++)dot(x+rand(i*j)*4,y+rand(j+i)*13,rand(j+5)*1.35,'#d5ac71a0')
 }
 for(let i=0;i<8;i++){
  let a=pi*i/4
  line([[108+cos(a)*6,233+sin(a)*6],[108+cos(a)*16,233+sin(a)*16]],'#c4a975',1.5)
 }
 dot(108,233,6,'#fff2a5')
 box(175,205,23,65,lin(175,210,196,211,'#a8753c','#fff0b1','#b78c55','#773717'),'#4f381b',1.7,8)
 dot(187,249,5,'#472a21');box(184,250,6,9,'#462323')
 dot(191,233,16,'#33232b76')
 dot(187,224,15,rad(181,217,23,'#fffcdc','#ffd18d','#b37735','#403429','#ffc558'))
})

const data=[], t=0, p=1
function save(key,pic){
 let bytes=pic.toBuffer('image/png'),hdr=Buffer.alloc(5+key.length)
 hdr.writeUInt8(key.length);hdr.write(key,1);hdr.writeInt32LE(bytes.length,key.length+1)
 data.push(hdr,bytes)
}
function art(key,x,y,w,h,draw){save(key,off(w,h,3,()=>{c.translate(-x,-y);draw()}))}
save('zip',zipMetal);save('wood',wood);save('panel',panel);save('mirror',mirror)
art('grip',-19,-19,38,62,()=>{
  const g=lin(-14,-8,15,12,'#8a3a09','#fad362','#fff9b2','#b3682c','#ffda5e','#8a4e16')
  shape([[-17,-12],[-11,7],[-8,14],[8,14],[11,7],[17,-12],[11,-17],[-11,-17]],g,'#241220',1.6)
  box(-8,-11,16,17,'#503626','#ffde75',2,5)
  box(-9,-2,18,43,g,'#492411',1,5);box(-5,8,10,21,'#231a38','#fff2a9',1.25,3)
  line([[-6,2],[-6,34],[5,34]],'#fff3ac',1.3)
  dot(0,2,4,'#ffe69b');dot(0,2,2,'#95551f')
})
art('lamp',-28,-16,56,80,()=>lantern(0,0,1,0))
art('gallery',-220,-282,440,564,()=>{
 let door=0,j=0
    for(let side of [-1,1]){
     group(0,0,side<0?pi:0,1,1,()=>{
      let slide=42*sin(j*8+p*4)*(1-.87*door)
      for(let h=-1;h<=1;h++)c.drawImage(panel,125+slide*.24,h*173-89,92,178)
      box(117,-250,10,500,'#260e12','#b54d23',1.1)
      box(111,-250,4,500,'#891a13')
      for(let n=0;n<18;n++)box(106,n*32-265,22,4,'#180e16')
      for(let h=-2;h<3;h++){
       group(h*69,-231,pi/2,1,1,()=>c.drawImage(panel,-49,-26,84,65))
      }
      box(-201,-197,402,19,'#220d0e','#c84c21',2)
      line([[-205,-175],[205,-175]],'#ed9230',2)
      for(let n=0;n<15;n++)box(-151+n*21,-166,4,28,'#39100c','#8f3210',1)
      line([[-160,-139],[157,-139]],'#650e0a',7);line([[-160,-142],[160,-142]],'#ff9940',1)
      if(j<6)lantern(91,-141,.72,t+j)
     })
    }
})
for(let color of ['#4cbcff','#ffa933'])art(color==='#4cbcff'?'blue':'orange',-52,-52,104,104,()=>{
     for(let i=0;i<3;i++)group(0,0,tau*i/3,1,1,()=>{
      shape([[0,0],[0,-50],[43,-25],[43,25]],lin(0,0,44,-30,...[['#727f97','#26384a'],['#263657','#142034'],['#f9fcff','#75859f']][i]),'#b8d2dc',1.25)
      shape([[7,-4],[7,-36],[36,-20],[36,12]],'#111e2c','#dfecff',1.4)
      line([[12,-8],[12,-27],[31,-17],[31,4],[12,-8]],color,2.8)
      line([[19,-12],[19,-15],[24,-12]],'#fff8af',2.3)
     })
     dot(0,0,4,'#ebebff')
})
art('dial',-226,-226,452,452,()=>{
 const gold='#ffc36b',red='#ff4834'
   glow(0,0,231,'#ff381b5e')
   for(let n=0;n<34;n++){
    let ang=rand(n+1)*tau+t*.09,u=rand(n+5),r=70+117*u
    group(0,0,ang,1,1,()=>{
     c.beginPath();c.moveTo(28,-60);c.quadraticCurveTo(r*.76,-38,r,21);c.quadraticCurveTo(r*.61,-9,65,79);paint('#08050d')
     dot(r+u*12,28,u*4.1,'#1b070b')
    })
   }
   for(let k of [126,131,151,154])arc(0,0,k,0,tau,gold,.65)
   for(let i=0;i<60;i++)group(0,0,i*tau/60+t*.23,1,1,()=>{
    line([[135,0],[i%5===0?160:142,0]],gold,i%5===0?1.7:.8)
    if(i%10===0)shape([[159,0],[169,-5],[178,0],[169,5]],red,gold,1)
   })
   for(let k of [1,-1])group(0,0,t*.3+pi/2*k,1,1,()=>shape([[125,0],[-62,-108],[-62,108]],null,'#ea5645',1.25))

})
art('eye',-145,-72,290,144,()=>{
    c.beginPath();c.moveTo(-130,0);c.bezierCurveTo(-74,-52,6,-99,130,0);c.bezierCurveTo(25,85,-52,70,-130,0)
    paint(lin(0,-54,0,53,'#b16756','#ffedba','#fffad9','#de8a5e'),'#14080c',8)
    clip(()=>{
     group(-25*(1-s(.19,.33,p)),0,t*.15,1,1,()=>{
      dot(0,0,58,'#20050b');dot(0,0,52,rad(0,0,53,'#fffadd','#ffad2d','#d01813','#570512'))
      for(let i=0;i<134;i++){
       let v=i*tau/134,r=26+rand(17+i)*23
       line([[cos(v)*14,sin(v)*14],[cos(v)*r,sin(v)*r]],i%3?'#ffcf6788':'#840916d6',rand(i+3)*2)
      }
      arc(0,0,47,0,tau,'#ff9755',1)
      dot(-20,-23,8,'#fff0cc');dot(-35,-12,3,'#fffbdb')
     })
    })
    shape([[-142,-16],[-75,-40],[-124,3]],'#0c0609')
})
art('key',-14,-2,28,94,()=>{
    let g=lin(-10,0,10,0,'#895225','#ffdc89','#ffefbc','#b77537')
    for(let j=0;j<3;j++)line([[0,0],[2-j*2,13+j*2],[0,37]],j==0?'#ffc274':'#ed492b',2.15)
    dot(0,32,5,'#bc341b');dot(0,33,3,'#ff8334')
    arc(0,43,9,0,tau,'#572d13',5.5);arc(0,43,9,0,tau,g,3.9)
    box(-2,52,4,36,g,'#794422',.8)
    for(let j of [76,83])box(1,j,9,4,'#ffd28c','#704324',.85)
    line([[-5,54],[4,54]],'#fff8d4',2.1)
})
art('crystal',-18,-38,36,70,()=>{
     shape([[0,-36],[15,1],[-4,29],[-11,12]],lin(0,-36,-4,28,'#e1fcff','#959eff','#4827a7','#ce72e1'),'#a1daff',1)
     shape([[0,-36],[-2,6],[15,1]],'#caf5ff90')
     shape([[-2,6],[15,1],[-4,29]],'#1b277597')
     line([[0,-36],[-2,6],[-4,29]],'#fff8ff',1)
})
art('stars',0,0,216,444,()=>{
 box(0,0,216,444,lin(0,0,135,452,'#080919','#3c2066','#140e2a','#050817'))
 stars(0,0,216,444,260)
})
fs.writeFileSync(path.join(__dirname,'assets/doors.bin'),Buffer.concat(data))

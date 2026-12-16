// Build the Firefly Cove example from vector paths. Run node Forest.cjs <output folder>.
const {createCanvas}=require('@napi-rs/canvas'),fs=require('fs'),path=require('path')
const out=process.argv[2],W=352,H=636,n=24
fs.mkdirSync(out,{recursive:true})
let canvas=createCanvas(W*n,H),d=canvas.getContext('2d'),seed=547
function rand(){seed=(seed*16807)%2147483647;return seed/2147483647}
let sprites=Array.from({length:61},()=>[rand(),rand(),rand(),rand()])
for(let frame=0;frame<n;frame++){
 d.save();d.translate(W*frame,0);d.beginPath();d.rect(0,0,W,H);d.clip()
 let t=frame/n*Math.PI*2
 for(let side of [0,1]){
  d.save();if(side){d.translate(W,0);d.scale(-1,1)}
  for(let near of [0,1]){
   d.save()
   if(near){d.translate(0,H);d.scale(1,-1)}
   for(let j=0;j<2;j++){
    let x=30-6*j-2*Math.sin(t+side+near)
    d.lineWidth=1.5;d.strokeStyle='#62b795';d.beginPath();d.moveTo(104,27);d.quadraticCurveTo(x,11,x,54);d.quadraticCurveTo(x-15,113,34,200-j*66);d.stroke()
    for(let i=1;i<12;i++){
     d.save();d.translate(x-6*Math.sin(.32*i),33+11*i)
     d.rotate((i%2?1:-1)*.75+Math.sin(t+i*.7)*.09)
     let r=15-i*.45
     d.fillStyle=['#228e80','#42c9a0','#84dac4','#235565'][(i+j+side)%4]
     d.beginPath();d.moveTo(0,0);d.quadraticCurveTo(-r*.64,r*.3,0,r);d.quadraticCurveTo(r*.62,r*.57,0,0);d.fill();d.restore()
    }
   }
   d.restore()
  }
  d.restore()
 }
 for(let [a,b,c,e] of sprites){
  let x=(a<.5?20:W-20)+12*Math.cos(t+c*6),y=b*(H-50)+25+Math.sin(t+a*7)*14
  if(e<.23){x=b*(W-42)+21+Math.sin(t+c*4)*11;y=(a<.5?20:H-20)+10*Math.sin(t+a*5)}
  let r=(.62+.38*Math.cos(t*2+6.28*e))*(6+c*9)
  let g=d.createRadialGradient(x,y,0,x,y,r)
  g.addColorStop(0,'#fffeb1');g.addColorStop(.18,'#eeff629e');g.addColorStop(1,'#d2ff5900')
  d.fillStyle=g;d.fillRect(x-r,y-r,r*2,r*2)
  d.fillStyle='#fffcdc';d.beginPath();d.arc(x,y,Math.max(.5,r*.115),0,2*Math.PI);d.fill()
 }
 d.clearRect(40,40,272,556);d.restore()
}
fs.writeFileSync(path.join(out,'door.ini'),'name=萤火海\nbase=8\nframes=24\nfps=12\n')
fs.writeFileSync(path.join(out,'frame.png'),canvas.toBuffer('image/png'))
const wav=fs.readFileSync(path.join(__dirname,'sounds/sea.wav')),start=wav.indexOf('data'),samples=wav.subarray(start+8,start+8+wav.readUInt32LE(start+4))
const hdr=Buffer.alloc(44)
hdr.write('RIFF');hdr.writeUInt32LE(samples.length+36,4);hdr.write('WAVEfmt ',8);hdr.writeUInt32LE(16,16)
hdr.writeUInt16LE(1,20);hdr.writeUInt16LE(2,22);hdr.writeUInt32LE(44100,24);hdr.writeUInt32LE(176400,28);hdr.writeUInt16LE(4,32);hdr.writeUInt16LE(16,34)
hdr.write('data',36);hdr.writeUInt32LE(samples.length,40)
fs.writeFileSync(path.join(out,'open.wav'),Buffer.concat([hdr,samples]))

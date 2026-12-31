// Run with node bat-animations.cjs in the application folder. The original 20 files stay intact.
const fs=require('node:fs'),zlib=require('node:zlib')
const colors=['000000','18181c','242832','8b385f','4f4e66','f782ac','c9c2e8','fcfdfe','ffb8cc','ff416e','ffffff','391a39','ffd7df','d04b83','a71f52','ffce68'].map(x=>Buffer.from(x,'hex'))
let ticks
const circle=2*Math.PI, round=Math.round
function draw(n,i,count,pink) {
 const b=Buffer.alloc(4096),phase=i/count,t=phase*circle,s=Math.sin(t),c=Math.cos(t),pulse=(1-c)/2
 const ink=pink?3:4,face=pink?8:1,wing=pink?5:1,shade=pink?13:2,eye=pink?11:7
 function dot(x,y,k){x=round(x);y=round(y);if(x>=0&&x<64&&y>=0&&y<64)b[x+y*64]=k}
 function stamp(x,y,rows){rows.forEach((r,j)=>[...r].forEach((p,k)=>{if(p!=' ')dot(x+k,y+j,parseInt(p,16))}))}
 function heart(x,y,big=false){
  if(big)stamp(x-4,y-3,[' ee   ee ','e99e e99e','e7999999e','e7999999e',' e99999e ','  e999e  ','   e9e   ','    e    '])
  else stamp(x-2,y-2,[' e e ','e999e','e999e',' e9e ','  e  '])
 }
 function star(x,y){stamp(x-1,y-1,[' 6 ','676',' 6 '])}
 let x=32,y=33+2*s,l=8+7*c,r=l,angle=0,wide=1,high=1,blink=Math.floor(i)===count-2,joy=false,mouth=false,feet=0
 const side=pink?-1:1
 switch(n){
 case 1:y=31+3*s;break
 case 2:y=34+Math.abs(2*s);feet=2*s;l=6+4*s;r=6-4*s;break
 case 3:y=32+3*c;feet=3*s;l=r=11+9*c;angle=-.2;break
 case 4:y=37+pulse;high=.86;l=r=-6;wide=1.12;break
 case 5:angle=.09*s;l=r=5+3*s;for(let k=0;k<3;k++)dot(28+k*4,10+(Math.floor(i)%3===k?-2:0),3);break
 case 6:y=41+pulse;high=.59;wide=1.28;l=r=-7;blink=true;break
 case 7:y=41-11*pulse;high=.6+.46*pulse;l=r=-6+23*pulse;blink=pulse<.45;break
 case 8:l=2+17*pulse;r=-3;break
 case 9:r=2+17*pulse;l=-3;break
 case 10:l=r=1+17*pulse;joy=pulse>.5;break
 case 11:y=28+2*c;l=r=-10;high=1.2;angle=.13*s;break
 case 12:angle=t;y=19+25*pulse;l=r=3;wide=.9;high=.92;break
 case 13:angle=.21*s;joy=true;l=r=4+4*c;break
 case 14:l=r=18*pulse;high=.85+.28*pulse;wide=1+.13*pulse;joy=pulse>.5;break
 case 15:mouth=i%4<2;l=r=3+3*s;break
 case 16:angle=-t;l=r=-6;high=.87;y=34+3*c;break
 case 17:x+=6*s;y=31+5*c;l=6-7*s;r=6+7*s;angle=.14*s;break
 case 18:y=31+pulse;angle=Math.PI;blink=true;l=r=-5;break
 case 19:l=3+13*Math.max(0,c);r=3+13*Math.max(0,-c);break
 case 20:y=37-13*pulse;l=r=-3+15*pulse;joy=pulse>.5;break
 case 21:l=3;r=6+11*Math.abs(s);angle=.12*s;break
 case 22:x+=3*pulse;l=r=2+6*pulse;joy=pulse>.4;break
 case 23:x+=2*pulse;r=3+8*pulse;l=5;joy=pulse>.65;y=35-6*pulse;break
 case 24:x+=side*3*s;l=7+8*s;r=7-8*s;y=36-9*Math.abs(c);angle=.23*s;joy=true;break
 case 25:y=33+3*s;l=r=7+8*c;joy=true;break
 }
 x=round(x);y=round(y)
 const shadow=round(Math.min(12,Math.max(4,(y-14)*.5)))
 if(n!==18&&n!==11)for(let j=-shadow;j<=shadow;j++){dot(32+j,53,4);if(Math.abs(j)<shadow-2){dot(32+j,52,4);dot(32+j,54,4)}}
 const local=Buffer.alloc(64*64)
 function pt(u,v,k){local[32+round(u)+64*(32+round(v))]=k}
 function ellipse(u,v,a,d,k){
  for(let j=-d;j<=d;j++)for(let q=-a;q<=a;q++)if(q*q/a/a+j*j/d/d<=1)pt(u+q,v+j,k)
 }
 function poly(points,k){
  for(let v=-28;v<=28;v++){
   const hits=[]
   for(let j=0;j<points.length;j++){
    let [x0,y0]=points[j],[x1,y1]=points[(j+1)%points.length]
    if((y0>v)!=(y1>v))hits.push(x0+(x1-x0)*(v-y0)/(y1-y0))
   }
   hits.sort((a,b)=>a-b)
   for(let j=0;j<hits.length;j+=2)for(let u=round(hits[j]);u<=round(hits[j+1]);u++)pt(u,v,k)
  }
 }
 for(const d of [-1,1]){
  let lift=round(d<0?l:r),a=lift<0?12:19+Math.min(5,round(lift/3))
  if(n===23&&d>0)a=round(16+8*pulse)
  const path=lift<0?[[5,-2],[11,3],[13,13],[10,10],[7,14],[3,6]]:
   [[5,0],[a-6,-lift+1],[a-3,-lift-2],[a,-lift+7],[a+2,-lift+5],[a-3,9-lift*.55],[a-6,5-lift*.45],[a-10,11-lift*.25],[a-12,7-lift*.2],[5,10]]
  poly(path.map(([u,v])=>[d*u,v]),wing)
  if(lift>=0)poly([[d*7,2],[d*(a-4),-lift+1],[d*(a-9),6-lift*.28]],shade)
  ellipse(4*d,round(13+feet*d),2,2,shade)
 }
 ellipse(0,5,9,9,wing)
 ellipse(0,4,7,8,face)
 if(pink)ellipse(0,6,4,5,12)
 for(const d of [-1,1]){
  poly([[d*3,-8],[d*6,-15],[d*7,-5]],face)
  pt(5*d,-9,wing);pt(6*d,-10,wing)
 }
 ellipse(0,-3,8,7,face)
 for(const d of [-1,1]){
  const u=d*3
  if(joy){pt(u-1,-2,eye);pt(u,-3,eye);pt(u+1,-2,eye)}
  else if(blink){pt(u,-2,pink?3:6);pt(u+d,-2,pink?3:6)}
  else {for(let j=-4;j<=-2;j++){pt(u,j,eye);pt(u+d,j,eye)}pt(u,-4,7)}
  if(pink||n>=21){pt(d*6,-1,5);pt(d*5,-1,5)}
 }
 if(mouth)ellipse(0,0,1,1,3)
 if(pink){
  const bow=['ee   ee','e9e e9e','e79f99e','e9e e9e','ee   ee']
  bow.forEach((row,j)=>[...row].forEach((p,k)=>{if(p!=' ')pt(-9+k,-12+j,parseInt(p,16))}))
 }
 const cos=Math.cos(angle),sin=Math.sin(angle)
 for(let j=0;j<64;j++)for(let k=0;k<64;k++){
  const u=round(((k-x)*cos+(j-y)*sin)/wide)+32,v=round(((j-y)*cos-(k-x)*sin)/high)+32
  if(u<1||u>62||v<1||v>62)continue
  const pos=64*v+u
  if(local[pos])dot(k,j,local[pos])
  else if(local[pos-1]||local[pos+1]||local[pos-64]||local[pos+64])dot(k,j,ink)
 }
 if(n===6||n===18){
  stamp(46,29-round(phase*11),['666',' 6 ','666'])
  stamp(49,20-round(phase*10),['3333','  3 ',' 3  ','3333'])
 }
 if(n===13)heart(x+14,y-15-pulse*5)
 if(n===17||n===19)stamp((n===17?32+21*s:32-20*c)-2,(n===17?20+9*c:19-11*Math.abs(s))-2,[' 666 ','67766','67666','66696',' 666 '])
 if(n===21)star(x+21,y-12-6*Math.abs(s))
 if(n===22)heart(39+19*phase,25-13*Math.sin(phase*Math.PI),i>=2&&i<count-2)
 if(n===23&&pulse>.7)star(59,17+2*s)
 if(n===24)star(x-17,y-13-2*c)
 if(n===25)for(let j=0;j<3;j++){const p=(phase+j/3)%1;heart(14+j*18+2*Math.sin(p*6),27-21*p,p>.28&&p<.7)}
 return b
}
function sticker(b){
 const out=Buffer.from(b)
 for(let n=0;n<b.length;n++)if(b[n])for(let v=-2;v<=2;v++)for(let u=-2;u<=2;u++){
  let j=n+64*v+u
  if(u*u+v*v<=5&&(n%64)+u>=0&&(n%64)+u<64&&!out[j])out[j]=10
 }
 return out
}
const buf=arr=>Buffer.from(arr)
const le=n=>[n&255,n>>8]
function rawGif(frames,cols=64){
 const out=[buf('GIF89a'),buf([...le(cols*4),...le(256),0xf3,0,0]),...colors,buf([33,255,11]),buf('NETSCAPE2.0'),buf([3,1,0,0,0])]
 for(let frame of frames){
  out.push(buf([33,249,4,9,...le(ticks),0,0,44,0,0,0,0,...le(cols*4),...le(256),0,4]))
  const dict=new Map(), bytes=[]
  let next=18,width=5,acc=0,bits=0,last=-1
  function send(code){
   acc|=code<<bits;bits+=width
   while(bits>=8){bytes.push(acc&255);acc>>>=8;bits-=8}
  }
  send(16)
  for(let y=0;y<256;y++)for(let x=0;x<cols*4;x++){
   const val=frame[(y>>2)*cols+(x>>2)], key=(last<<4)+val
   if(last<0){last=val;continue}
   if(dict.has(key)){last=dict.get(key);continue}
   send(last)
   if(next===4095){send(16);dict.clear();width=5;next=18;last=val;continue}
   if(next===1<<width)width++
   dict.set(key,next++);last=val
  }
  if(next>=4096)throw Error('overflow')
  send(last);if(next===1<<width)width++;send(17); if(bits)bytes.push(acc)
  for(let p=0;p<bytes.length;p+=255){const chunk=bytes.slice(p,p+255);out.push(buf([chunk.length,...chunk]))}
  out.push(buf([0]))
 }
 out.push(buf([59]))
 return Buffer.concat(out)
}
function png(frames,scale=1,cols=frames.length){
 const be=n=>{const b=Buffer.alloc(4);b.writeUInt32BE(n);return b}
 const block=(tag,b)=>{const data=Buffer.concat([buf(tag),b]);return Buffer.concat([be(b.length),data,be(zlib.crc32(data))])}
 const w=cols*64*scale,h=frames.length*64*scale/cols
 const scan=Buffer.alloc(h*(w+1))
 for(let j=0;j<h;j++)for(let k=0;k<w;k++){
  const x=Math.floor(k/scale),y=Math.floor(j/scale)
  scan[j*(w+1)+k+1]=frames[(y>>6)*cols+(x>>6)][y%64*64+x%64]
 }
 return Buffer.concat([buf([137,80,78,71,13,10,26,10]),block('IHDR',buf([...be(w),...be(h),8,3,0,0,0])),block('PLTE',Buffer.concat(colors)),block('tRNS',buf([0])),block('IDAT',zlib.deflateSync(scan)),block('IEND',buf([]))])
}
module.exports={draw,colors}
if(require.main!==module)return
const master=JSON.parse(fs.readFileSync('manifest.json','utf8')).slice(0,20)
for(const [id,name,tr] of [
 ['21_greet','Greeting','Selam'],['22_heart','Send a heart','Kalp Gönder'],['23_high_five','High five','Çak Beşlik'],['24_dance','Duo dance','Dans'],['25_hearts','Heart shower','Kalp Yağmuru']
])master.push({id,name,tr,frames:16,avgDelayMs:90})
const catalog=master.slice(0,20),samples=[]
for(const pink of [false,true])for(const a of master){
 const n=parseInt(a.id)
 if(!pink&&n<=20)continue
 const id=(pink?'pink_':'')+a.id
 ticks=Math.round(a.avgDelayMs/10)
 const frames=Array.from({length:a.frames},(_,i)=>draw(n,i,a.frames,pink))
 const gif=rawGif(frames), bordered=rawGif(frames.map(sticker))
 fs.writeFileSync('animasyonlar/'+id+'.gif',gif)
 fs.writeFileSync('animasyonlar_sticker/'+id+'.gif',bordered)
 fs.writeFileSync('spritesheet/'+id+'_sheet.png',png(frames))
 catalog.push({...a,id,name:(pink?'Pink · ':'')+a.name,tr:(pink?'Pembe · ':'')+a.tr,avgDelayMs:10*ticks,transBytes:gif.length,stickerBytes:bordered.length})
 samples.push(frames[Math.floor(frames.length*.36)])
}
fs.writeFileSync('manifest.json',JSON.stringify(catalog,null,2)+'\n')
if(process.argv.includes('--preview'))fs.writeFileSync('samples.png',png(samples.map(f=>sticker(f).map(p=>p||2)),3,5))
const together=[]
for(let action=21;action<=25;action++)for(let i=0;i<16;i++){
 const out=Buffer.alloc(128*64)
 for(const pink of [false,true]){
  const sprite=sticker(draw(action,i,16,pink))
  const approach=round(58*(action===23 ? .08 : .15)*Math.sin(i*Math.PI/16)**2)
  for(let j=0;j<4096;j++)if(sprite[j]){
   const x=pink?124-approach-j%64:4+j%64
   out[(j>>6)*128+x]=sprite[j]
  }
 }
 together.push(out)
}
fs.writeFileSync('bulusma.gif',rawGif(together,128))



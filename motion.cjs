const fs=require('fs'),zlib=require('zlib')
const catalog=JSON.parse(fs.readFileSync('manifest.json'))
function load(id,outline=false){
 const data=fs.readFileSync('motion-input/animasyonlar'+(outline?'_sticker':'')+'/'+id+'.gif.raw')
 const frames=[], delays=[]
 for(let p=0;p<data.length;p+=16388){
  delays.push(data.readInt32LE(p))
  frames.push(new Uint32Array(data.buffer,data.byteOffset+p+4,4096))
 }
 return {frames,delays}
}
const {draw,colors,bubble}=require('./bat-animations.cjs')
const rgb=colors.map((c,i)=>i?0xff000000+c.readUIntBE(0,3):0)
// Sample both palettes at 120 Hz with the original clip durations.
const round=Math.round, ink=0xff18181c
// Estimate the body's position separately from the wings and the moving ball.
function pose(f,n){
 const mark=[17,19].includes(n)?f.indexOf(0xfff08ca4):-1
 const ball=mark<0?null:[mark%64-1,(mark>>6)-1]
 const body=f.slice(), prop=[]
 let sx=0,sy=0,m=0
 const col=Array.from({length:64},()=>[])
 f.forEach((v,i)=>{
  if(!v)return
  const x=i%64,y=i>>6
  if(ball&&Math.hypot(x-ball[0],y-ball[1])<=3.2&&v!==ink){
   prop.push([x-ball[0],y-ball[1],v]);body[i]=0;return
  }
  if(v===ink){sx+=x;sy+=y;m++;col[x].push(y)}
 })
 const cx=sx/m,cy=sy/m
 const centers=col.map((_,x)=>{
  const ys=col.slice(Math.max(x-3,0),x+4).flat()
  return ys.length?ys.reduce((a,b)=>a+b,0)/ys.length:cy
 })
 return {body,prop,cx,cy,centers,ball}
}
function tween(a,b,t,n){
 if(t>.5)return warp(b,a,1-t,n,-1)
 return warp(a,b,t,n,1)
}
function warp(a,b,t,n,dir){
 const out=new Uint32Array(4096)
 const spin=n===12||n===16
 const angle=spin?t*dir*Math.PI/(n===12?3:6):0
 const dx=(b.cx-a.cx)*t,dy=(b.cy-a.cy)*t
 const cos=Math.cos(angle),sin=Math.sin(angle)
 const floor=({4:49,6:49,8:48,9:48,10:48,13:47,14:48,16:47,17:52,19:49,20:55})[n]||64
 for(let x=0;x<64;x++){
  const influence=spin?0:Math.min(.85,Math.max(0,(Math.abs(x-a.cx)-6)/11))
  const flutter=[1,2,3].includes(n)?Math.sin(Math.PI*t)*influence*.55:0
  const offset=dy*(1-influence)+t*influence*(b.centers[x]-a.centers[x])+flutter
  for(let y=0;y<64;y++){
   const i=x+y*64
   if(y>=floor){out[i]=a.body[i];continue}
   const u=x-a.cx-dx,v=y-a.cy-offset
   const px=round(a.cx+u*cos+v*sin),py=round(a.cy+v*cos-u*sin)
   if(px>=0&&px<64&&py>=0&&py<floor)out[i]=a.body[px+64*py]
  }
 }
 // Sleeping bats breathe slowly. Move only the rising letters between poses.
 if((n===6||n===18)&&dir>0){
  const start=n===6?36:46, end=n===6?35:31
  for(let y=0;y<end;y++)for(let x=start;x<64;x++){
   const i=x+64*y
   if(a.body[i]===ink||a.body[i+64]===ink)continue
   out[i]=a.body[i+64]
  }
 }
 if(a.ball&&b.ball){
  const [x,y]=a.ball.map((p,i)=>round(p+(b.ball[i]-p)*t))
  for(const [u,v,k] of a.prop)out[x+u+64*(y+v)]=k
 }
 return out
}
function border(f,r){
 const g=f.slice()
 f.forEach((v,i)=>{
  if(!v)return
  for(let x=-2;x<=2;x++)for(let y=-2;y<=2;y++){
   const j=i+x+y*64
   if(x*x+y*y<=r&&i%64+x>=0&&i%64+x<64&&!g[j])g[j]=0xffffffff
  }
 })
 return g
}
function save(id,outline,frames,times){
 const dir=outline?'animasyonlar_sticker':'animasyonlar'
 const palette=new Map([[0,0]])
 const pixels=frames.map(f=>Buffer.from(f.map(color=>{
  if(!palette.has(color))palette.set(color,palette.size)
  return palette.get(color)
 })))
 if(palette.size>256)throw Error(id)
 const header=Buffer.alloc(8+1024+times.length*2)
 header.writeUInt32LE(fs.statSync(dir+'/'+id+'.gif').size)
 header.writeUInt32LE(times.length,4)
 for(const [c,i] of palette)header.writeUInt32LE(c,8+i*4)
 times.forEach((ms,i)=>header.writeUInt16LE(ms,1032+i*2))
 fs.mkdirSync('motion/'+dir,{recursive:true})
 fs.writeFileSync('motion/'+dir+'/'+id+'.gz',zlib.gzipSync(Buffer.concat([header,...pixels])))
}
for(const {id} of catalog){
 const pink=id.startsWith('pink_'),n=parseInt(id.replace('pink_',''))
 const {frames,delays}=load(id),stick=load(id,true).frames
 const procedural=pink||n>20
 const poses=procedural?null:frames.map(f=>pose(f,n))
 const normal=[],outline=[],times=[]
 let elapsed=0,assigned=0
 const total=delays.reduce((a,b)=>a+b),count=round(total*([1,2,3,17,19,20].includes(n)?180:120)/1000)
 for(let i=0;i<frames.length;i++){
  elapsed+=delays[i]
  const steps=round(elapsed*count/total)-assigned
  assigned+=steps
  const radius=procedural?5:[1,2,4,5].reduce((best,r)=>{
   const diff=border(frames[i],r).reduce((s,v,k)=>s+(v!==stick[i][k]),0)
   return diff<best.diff?{diff,r}:best
  },{diff:Infinity}).r
  for(let k=0;k<steps;k++){
   const t=k/steps
   let f=frames[i]
   if(procedural&&(k||[1,2,3,17,19,20].includes(n)))f=Uint32Array.from(draw(n,i+t,frames.length,pink),v=>rgb[v])
   else if(k)f=tween(poses[i],poses[(i+1)%frames.length],t,n)
   if(n===15){
    f=f.slice()
    const layer=Buffer.alloc(4096)
    bubble(layer,(assigned-steps+k)/count,'talk')
    layer.forEach((v,j)=>{if(v)f[j]=rgb[v]})
   }
   normal.push(f);outline.push(k||n===15?border(f,radius):stick[i])
   const at=assigned-steps+k;times.push(round((at+1)*total/count)-round(at*total/count))
  }
 }
 save(id,false,normal,times);save(id,true,outline,times)
 console.log(id,frames.length,normal.length,new Set(normal.map(f=>f.toString())).size,total)
}

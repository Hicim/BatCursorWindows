 // Run after motion-export, using the same timelines as motion.cjs.
const fs=require('fs'), {draw,bubble,sticker}=require('./bat-animations.cjs')
const parts=[],poses=[]
const catalog=JSON.parse(fs.readFileSync('manifest.json'))
for(let n=63;n<=73;n++){
 catalog.push({id:'pink_'+n+'_moment'})
 for(const pink of [false,true])for(const outline of [false,true]){
  const frames=Array.from({length:24},(_,i)=>draw(n,i,24,pink))
  const block=require('zlib').gzipSync(Buffer.concat(outline?frames.map(sticker):frames))
  poses.push(word(block.length),block)
 }
}
fs.writeFileSync('moments.bin',Buffer.concat(poses))
function word(n){const b=Buffer.alloc(2);b.writeUInt16LE(n);return b}
for(let slot=1;slot<=5;slot++)for(const {id} of catalog){
 if(!id.startsWith('pink_'))continue
 const n=parseInt(id.slice(5)),raw=n>=63?Buffer.alloc(0):fs.readFileSync('motion-input/animasyonlar/'+id+'.gif.raw')
 const delays=n>=63?Array(24).fill(50):[]
 for(let p=0;p<raw.length;p+=16388)delays.push(raw.readInt32LE(p))
 const total=delays.reduce((a,b)=>a+b), count=n>=63?24:Math.round(total*([1,2,3,17,19,20].includes(n)?180:120)/1000)
 const masks=[],indices=[],seen=new Map()
 function mask(i,phase){
  const pixels=draw(n,i,delays.length,true,slot)
  if(n===15)bubble(pixels,phase,'talk')
  const list=[]
  pixels.forEach((v,p)=>{if(v>=16)list.push(p|((v-16)<<12))})
  const key=list.join(',')
  if(!seen.has(key)){seen.set(key,masks.length);masks.push(Buffer.concat([word(list.length),...list.map(word)]))}
  indices.push(word(seen.get(key)))
 }
 let time=0
 delays.forEach((d,i)=>{
  time+=d
  const start=indices.length,steps=Math.round(time*count/total)-start
  for(let k=0;k<steps;k++)mask(i+k/steps,(start+k)/count)
 })
 delays.forEach((_,i)=>mask(i,i/delays.length))
 const block=Buffer.concat([word(count),word(delays.length),word(masks.length),...indices,...masks])
 parts.push(word(n+100*(slot-1)),word(block.length),block)
}
fs.writeFileSync('scarf.bin',Buffer.concat(parts))
 // Run after motion-export, using the same timelines as motion.cjs.
const fs=require('fs'), {draw,bubble}=require('./bat-animations.cjs')
const parts=[]
function word(n){const b=Buffer.alloc(2);b.writeUInt16LE(n);return b}
for(const {id} of JSON.parse(fs.readFileSync('manifest.json'))){
 if(!id.startsWith('pink_'))continue
 const n=parseInt(id.slice(5)),raw=fs.readFileSync('motion-input/animasyonlar/'+id+'.gif.raw')
 const delays=[]
 for(let p=0;p<raw.length;p+=16388)delays.push(raw.readInt32LE(p))
 const total=delays.reduce((a,b)=>a+b), count=Math.round(total*([1,2,3,17,19,20].includes(n)?180:120)/1000)
 const masks=[],indices=[],seen=new Map()
 function mask(i,phase){
  const pixels=draw(n,i,delays.length,true,true)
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
 parts.push(word(n),word(block.length),block)
}
fs.writeFileSync('scarf.bin',Buffer.concat(parts))
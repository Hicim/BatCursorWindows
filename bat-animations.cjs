// Run with node bat-animations.cjs in the application folder. The original 20 files stay intact.
const fs=require('node:fs'),zlib=require('node:zlib')
const colors=['000000','18181c','242832','8b385f','4f4e66','f782ac','c9c2e8','fcfdfe','ffb8cc','ff416e','ffffff','391a39','ffd7df','d04b83','a71f52','ffce68'].map(x=>Buffer.from(x,'hex'))
let ticks
const circle=2*Math.PI, round=Math.round
function draw(n,i,count,pink,scarf=false) {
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
 case 63: y=34+1.5*s;angle=.11*s;joy=true;l=r=-3+2*c;break
 case 64:case 65:case 66:y=32+2*Math.abs(s);mouth=c>0;joy=c<0;l=r=-3;break
 case 67:y=33;l=r=2;break
 case 68:y=31+2*s;angle=.26*c;l=r=9;break
 case 69:y=35;l=r=-3;blink=true;break
 case 70:y=35;l=r=-3;break
 case 71:y=33;angle=.2*s;l=r=-3;break
 case 72:y=33;l=r=4;break
 case 73:y=33;angle=.2;joy=true;break
 case 1:y=31+3*s;angle=.045*s;high=1+.024*c;break
 case 2:y=34+Math.abs(2*s);feet=2*s;l=6+4*s;r=6-4*s;angle=.085*s;wide=1+.028*c;high=1-.045*Math.cos(t*2);break
 case 3:y=32+3*c;feet=3*s;l=r=11+9*c;angle=-.2+.09*s;break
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
 case 20:wide=1+.08*c;high=1-.09*c;angle=.065*s;y=37-13*pulse;l=r=-3+15*pulse;joy=pulse>.5;break
 case 21:l=3;r=6+11*Math.abs(s);angle=.12*s;break
 case 22:x+=3*pulse;l=r=2+6*pulse;joy=pulse>.4;break
 case 23:x+=2*pulse;r=3+8*pulse;l=5;joy=pulse>.65;y=35-6*pulse;break
 case 24:x+=side*3*s;l=7+8*s;r=7-8*s;y=36-9*Math.abs(c);angle=.23*s;joy=true;break
 case 26:x+=6*s;y=32+4*Math.sin(2*t);l=9+8*c;r=9-8*c;angle=.28*c;break
 case 27:y=36+2*c;l=r=-5;blink=pulse>.3;angle=.19*s;high=.91+.08*c;break
 case 28:y=34;l=3+4*c;r=5+6*s;angle=.18*s;mouth=c<0;break
 case 29:y=34+2*c;l=r=6+6*Math.sin(2*t);joy=pulse>.28;break
 case 30:y=37-12*pulse;l=r=4+7*s;angle=circle*(phase-Math.sin(t)/circle);break
 case 31:y=36+3*s;angle=-.26*s;l=6+6*s;r=6-6*s;joy=true;mouth=c>0;break
 case 33:y=32+pulse;joy=true;wide=1+.09*pulse;l=r=-7;break
 case 34:y=36+2*c;l=3;r=6+4*s;angle=.21*s;mouth=true;break
 case 35:y=35+2*s;l=r=1+4*c;angle=.18*s;break
 case 36:y=37+2*Math.sin(2*t);joy=true;mouth=s>0;l=r=5+5*c;break
 case 37:y=35+2*s;l=r=3+s;angle=.18*s;blink=c<-.65;break
 case 38:y=35+Math.abs(2*s);feet=3*s;l=4+3*s;r=4-3*s;angle=.06*c;break
 case 39:y=30+pulse;angle=Math.PI+.13*s;l=r=-4;break
 case 41:angle=-.36*s;y=35-6*pulse**6;blink=pulse>.68;mouth=pulse>.8;l=r=2+11*pulse**4;break
 case 42:l=-6;r=8+7*Math.sin(4*t);angle=.22;blink=true;break
 case 43:y=36-8*pulse**8;high=1+.18*pulse**8;mouth=pulse>.65;break
 case 44:y=36+3*pulse;l=r=-3;blink=true;angle=.15*s;break
 case 45:y=36+Math.cos(3*t);l=r=-4;blink=true;break
 case 46:joy=true;mouth=true;angle=.22*s;y=33+4*Math.cos(3*t);break
 case 47:angle=.42*s;l=6+9*s;r=6-9*s;blink=true;break
 case 48:angle=.33*s;x+=4*s;l=r=3;blink=true;break
 case 49:mouth=true;high=1+.14*pulse;y=36-7*pulse;l=r=12*pulse;break
 case 50:joy=true;x+=4*pulse;l=-3;r=4+4*pulse;break
 case 51:joy=true;l=r=-3;y=36+pulse;wide=1.1;break
 case 52:blink=true;angle=-.22; x=29-2*pulse;l=r=-5;break
 case 53:l=r=-5;y=35+Math.sin(t*2);angle=.1*s;break
 case 54:joy=true;angle=.15*s;y=32+3*Math.sin(3*t);l=r=4+3*s;break
 case 55:l=2;r=3;blink=pulse>.88;break
 case 56:y=39+s;l=r=0;high=.87;break
 case 57:y=38-12*pulse;r=1+13*pulse;l=3;joy=pulse>.7;break
 case 58:x=31+7*s;y=47-15*pulse;l=r=-6;break
 case 59:blink=true;y=41+pulse;high=.56;wide=1.35;l=r=-8;break
 case 60:x+=5*s;joy=true;angle=.28*s;l=r=14*Math.abs(s);y=38-12*Math.abs(s);break
 case 61:y=35+c;l=2+4*Math.sin(4*t);r=4-l;break
 case 62:angle=Math.PI+.38*s;x=32+15*Math.sin(angle);y=15-15*Math.cos(angle);l=r=-3;break
 case 40:y=35+2*c;angle=.12*s;l=r=6+3*c;joy=true;break
 case 32:y=37-7*Math.abs(s);l=r=4+10*Math.abs(s);angle=.16*c;joy=true;break
 case 25:y=33+3*s;l=r=7+8*c;joy=true;break
 }
 x=round(x);y=round(y)
 const shadow=round(Math.min(12,Math.max(4,(y-14)*.5)))
 if(n!==18&&n!==11&&n!==62)for(let j=-shadow;j<=shadow;j++){dot(32+j,53,4);if(Math.abs(j)<shadow-2){dot(32+j,52,4);dot(32+j,54,4)}}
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
 // Mask-only indices. Use the body's transform and let foreground props occlude the scarf.
  if(scarf>1 && pink){
  function patch(x,y,rows){rows.forEach((r,j)=>[...r].forEach((c,k)=>{if(c!=' ')pt(x+k,y+j,15+Number(c))}))}
  if(scarf===2)patch(2,-14,['    44 ','  44444',' 4 4   ',' 4  4  ','222 222','232 232','121 121'])
  if(scarf===3)for(let x=-6;x<=6;x+=4)patch(x-2,-12+round(Math.abs(x)/3),['  5  ',' 565 ','56565',' 545 ',' 4 4 '])
  if(scarf===4)patch(2,-13,['   6   ','  666  ','6663666',' 66666 ','  666  ',' 6   6 '])
  if(scarf===5)patch(-8,-5,[' 22 22     22 22 ','2337222   2337222','27777772222777772',' 27772     27772 ','  272       272  ','   2         2   '])
 }else if(scarf && pink){
  const rows=['12           21','122211111112221',' 1222222222331 ','  111111112321 ','          12221','           1321','           1221','           11  ']
  rows.forEach((row,j)=>[...row].forEach((v,k)=>{if(v!=' ')pt(k-7,j+2,15+Number(v))}))
 }
 const cos=Math.cos(angle),sin=Math.sin(angle)
 for(let j=0;j<64;j++)for(let k=0;k<64;k++){
  const u=round(((k-x)*cos+(j-y)*sin)/wide)+32,v=round(((j-y)*cos-(k-x)*sin)/high)+32
  if(u<1||u>62||v<1||v>62)continue
  const pos=64*v+u
  if(local[pos])dot(k,j,local[pos])
  else if(local[pos-1]||local[pos+1]||local[pos-64]||local[pos+64])dot(k,j,ink)
 }
 if(n===62){
  // The toes stay on the same title-bar pixel while the wings swing below.
  b.fill(0,0,64*15)
  for(const d of [-1,1])stamp(30+4*d,15,['4444','4  4','4  4'])
 }
 if(n===6||n===18){
  stamp(46,29-round(phase*11),['666',' 6 ','666'])
  stamp(49,20-round(phase*10),['3333','  3 ',' 3  ','3333'])
 }
 if(n===63)heart(x+13,y-10-6*pulse)
 if(n>=64&&n<=66){
  const fruit=[['  4 4 ',' 4444 ',' 99999','9e9999',' 9999 ','  99  '],['   44  ','  4 4  ',' 4   4 ','999 999','9e9 9e9',' 9   9 '],['       4','      ff','f    fff',' ffffff ','  ffff  ']]
  stamp(x-4,y+2+round(5*pulse),fruit[n-64])
 }
 if(n===67){const q=round(4*pulse);stamp(x+6+q,y-3,['4444','46664','46664','4444']);if(q===4)star(x+17,y-3)}
 if(n===68)for(let d of [-1,1])for(let j=0;j<4;j++)dot(x+d*(2+j),y-3-j,9)
 if(n===69)for(let j=0;j<12;j++)for(let k=-14;k<=14;k++)dot(x+k,y+4+j,j===0?7:((k+j+16)%6<3?5:13))
 if(n===70)for(let k=-14;k<=14;k++)for(let j=0;j<6;j++)dot(x+k,14+j+round((k+14)**2/100),j===0?7:Math.floor((k+14)/7)%2?9:15)
 if(n===71)bubble(b,phase,'question')
 if(n===72)stamp(x+6,y+5-round(3*pulse),[' 99999999999 ','9eeeeeeeeee9',' 99999999999 ','       9e9','       999','       9e9'])
 if(n===73){heart(x+14,y-13-8*pulse,true);star(x-13,y-10+5*c)}
 if(n===13)heart(x+14,y-15-pulse*5)
 if(n===17||n===19)stamp((n===17?32+21*s:32-20*c)-2,(n===17?20+9*c:19-11*Math.abs(s))-2,[' 666 ','67766','67666','66696',' 666 '])
 if(n===21)star(x+21,y-12-6*Math.abs(s))
 if(n===22)heart(39+19*phase,25-13*Math.sin(phase*Math.PI),i>=2&&i<count-2)
 if(n===23&&pulse>.7)star(59,17+2*s)
 if(n===24)star(x-17,y-13-2*c)
 if(n===41&&pulse>.7)for(let j=0;j<6;j++)star(x+11+round(16*pulse**5),y-11+j*3)
 if(n===42)stamp(x+6,y-7+3*Math.sin(4*t),['444','666','444'])
 if(n===43&&pulse>.65)bubble(b,phase,'wow')
 if(n===44)for(let d of [-1,1])stamp(x+5*d-2,y,['55555','99999'])
 if(n===45)for(let d of [-1,1])stamp(x+4*d,y+13*((phase*2)%1),['6','67','6'])
 if(n===46)for(let d of [-1,1])star(x+14*d,y-8+4*c)
 if(n===47)for(let d of [-1,1])star(x+15*d,y-5+8*d*s)
 if(n===48)for(let k=0;k<4;k++)star(x+14*Math.cos(t+k*1.57),11+4*Math.sin(t+k*1.57))
 if(n===49)bubble(b,phase,'wow')
 if(n===50)stamp(x+9,y-9-4*pulse,['  99  ',' 9999 ','99ff99','99ff99',' 9999 ','  99  ','  4   ','  4 44','  444 ','  4   ','  4   '])
 if(n===51)for(let d of [-1,1])for(let u=0;u<16;u++)for(let v=0;v<5;v++)dot(x+d*(14-u),y+3+4*Math.sin(u*.21)+v-2*pulse,v===0?ink:wing)
 if(n===52)stamp(x+14,y-11+3*s,[' 999 ','9 9 9',' 999 ','9 9 9',' 999 '])
 if(n===53){for(let d of [-1,1])for(let u=0;u<13;u++)for(let v=0;v<10;v++)dot(x+u*d,y+v+6-round(u/5),!u||v===9||u===12?3:v%3===2?6:7);star(x+8*s,y+3)}
 if(n===54){for(let d of [-1,1])stamp(x+10*d-2,y-6,['44444','46664','45554','45554','44444']);for(let u=-10;u<=10;u++)dot(x+u,y-7-round(5*Math.cos(u*.15)),4);stamp(x+15,y-14+4*s,[' 555',' 5 5','55 5','55  '])}
 if(n===55){stamp(x-6,y+1,['  44  444   ','444444444444','422266662ff4','422677776224','422676676224','422677776224','422266662224','444444444444']);if(pulse>.85)star(x+7,y)}
 if(n===56){for(let j=0;j<13;j++)stamp(j*5,56*((phase+j*.17)%1),[' 6','6 ']);for(let u=-22;u<=22;u++)for(let v=0;v<11-10*(u/23)**2;v++)dot(32+u,8+10*(u/23)**2+v,Math.floor((u+22)/8)%2?9:5);for(let v=19;v<45;v++)dot(42,v,4)}
 if(n===57)stamp(46,14+10*c,['  f  ','fffff',' fff ','f   f'])
 if(n===58)for(let u=10;u<54;u++)for(let v=42;v<63;v++)dot(u,v,0)
 if(n===59){bubble(b,phase,'love');stamp(46,6,['4     4','44   44','4444444','4174714',' 44444 '])}
 if(n===60)for(let j=0;j<8;j++)star(7+j*7,4+40*((phase+j*.37)%1))
 if(n===61){for(let j=0;j<3;j++)for(let k=0;k<9;k++)stamp(19+k*3,43+j*3,['44','66']);for(let d of [-1,1])stamp(30+d*6,41+2*d*Math.sin(t*4),['5555','5555'])}
 if(n===33){
  for(const d of [-1,1])for(let u=0;u<10;u++){
   const h=y+4+round(3*Math.sin(u*.35)+pulse)
   for(let v=0;v<5;v++)dot(x+d*(10-u),h+v,v===4?ink:v===0?shade:wing)
  }
  for(let j=0;j<3;j++){const p=(phase+j/3)%1;heart(16+j*16+2*Math.sin(6*p),19-15*p,p>.28&&p<.64)}
 }
 if(n===34)bubble(b,phase,'wow')
 if(n===35)bubble(b,phase,'look')
 if(n===36)bubble(b,phase,'laugh')
 if(n===37)bubble(b,phase,'idea')
 if(n===39)for(let u of [-1,1])stamp(30+4*u,13,['4444','4  4','4  4'])
 if(n===40)bubble(b,phase,'spark')
 if(n===26)for(let q=0;q<3;q++)star(32+21*Math.sin(t+q*2),31+14*Math.cos(t+q*2))
 if(n===27)bubble(b,phase,'sleep')
 if(n===28)bubble(b,phase,'question')
 if(n===29)bubble(b,phase,'love')
 if(n===30){star(9,28+10*s);star(54,26-10*s)}
 if(n===31)for(let q=0;q<2;q++){const p=(phase+.5*q)%1;stamp(11+39*q+3*Math.sin(p*6),26-20*p,[' 444',' 4 4',' 4 4','44 4','44  '])}
 if(n===32)for(let q=0;q<9;q++){const p=(phase+q/9)%1;dot(8+q*6+3*Math.sin(7*p),6+41*p,[9,15,6][q%3]);dot(8+q*6+3*Math.sin(7*p),7+41*p,7)}
 if(n===25)for(let j=0;j<3;j++){const p=(phase+j/3)%1;heart(14+j*18+2*Math.sin(p*6),27-21*p,p>.28&&p<.7)}
 return b
}
function bubble(b,p,kind){
 const x=39,y=2+round(1.3*(1+Math.cos(p*circle)))
 function put(u,v,col){b[x+u+64*(y+v)]=col}
 for(let v=0;v<13;v++){
  const edge=v===0||v===12?3:v===1||v===11?1:0
  for(let u=edge;u<21-edge;u++)put(u,v,v===0||v===12||u===edge||u===20-edge?2:v===11?6:7)
 }
 for(let j=0;j<4;j++)for(let i=0;i<=5-j;i++)put(4+i,12+j,i===0||i===5-j||j===3?2:7)
 const stamp=(u,v,rows,col)=>rows.forEach((r,j)=>[...r].forEach((z,i)=>{if(z==='x')put(u+i,v+j,col)}))
 if(kind==='love')stamp(7,3,[' xx xx ','xxxxxxx','xxxxxxx',' xxxxx ','  xxx  ','   x   '],9)
 else if(kind==='wow')stamp(9,3,['xxx','xxx',' x ',' x ','   ',' x '],9)
 else if(kind==='look')stamp(4+round(Math.sin(p*circle)),4,[' xxx    xxx ','x  xx  x  xx','x  xx  x  xx',' xxx    xxx '],2)
 else if(kind==='laugh')stamp(6,3,[' x   x ','x x x x','       ','xxxxxxx',' xxxxx ','  xxx  '],11)
 else if(kind==='idea')stamp(7,2,['  xxx  ',' xxxxx ','xxxxxxx','xxxxxxx',' xxxxx ','  xxx  '],15),stamp(9,8,['xxx',' x '],2)
 else if(kind==='spark')stamp(7,2,['   x   ','   x   ','  xxx  ','xxxxxxx','  xxx  ','   x   ','   x   '],13)
 else if(kind==='sleep')stamp(8,4,['xxxxx','   x ','  x  ',' x   ','xxxxx'],4)
 else if(kind==='question')stamp(8,3,[' xxx ','x   x','   x ','  x  ','     ','  x  '],11)
 else for(let i=0;i<3;i++)stamp(5+4*i,6-round(2*Math.max(0,Math.sin(p*circle-i*1.3))),['xx','xx'],4)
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
module.exports={draw,colors,bubble,sticker}
if(require.main!==module)return
const master=JSON.parse(fs.readFileSync('manifest.json','utf8')).slice(0,20)
for(const [id,name,tr] of [
 ['21_greet','Greeting','Selam'],['22_heart','Send a heart','Kalp Gönder'],['23_high_five','High five','Çak Beşlik'],['24_dance','Duo dance','Dans'],['25_hearts','Heart shower','Kalp Yağmuru']
 ,['26_figure','Figure eight','Sekiz Çiz'],['27_doze','Doze','Şekerleme'],['28_curious','Curious','Merak'],['29_love','Love note','Kalp Mesajı'],['30_flip','Sky flip','Hava Taklası'],['31_song','Humming','Melodi'],['32_party','Confetti','Konfeti']
 ,['33_hug','Cursor hug','İmlece Sarıl'],['34_wow','Surprise','Şaşırma'],['35_watch','Watch','İzleme'],['36_laugh','Giggle','Kıkırdama'],['37_idea','Idea','Fikir'],['38_ledge','Ledge walk','Kenarda Yürü'],['39_cling','Hang on','Pencereye Asıl'],['40_spark','Admire','Hayranlık']
 ,["41_sneeze","Sneeze","Hapşırma"],
 ["42_scratch","Scratch","Kaşınma"],
 ["43_hiccup","Hiccup","Hıçkırma"],
 ["44_blush","Blush","Utanma"],
 ["45_cry","Cry","Ağlama"],
 ["46_laugh","Laugh","Kahkaha"],
 ["47_groom","Groom","Kanat temizle"],
 ["48_dizzy","Dizzy","Baş dönmesi"],
 ["49_gasp","Gasp","Şaşkınlık"],
 ["50_flower","Flower","Çiçek ver"],
 ["51_embrace","Embrace","Sarılma"],
 ["52_sulk","Sulk","Küsme"],
 ["53_read","Read","Kitap oku"],
 ["54_music","Headphones","Kulaklık"],
 ["55_photo","Camera","Fotoğraf"],
 ["56_rain","Umbrella","Şemsiye"],
 ["57_star","Catch star","Yıldız yakala"],
 ["58_peek","Peek","Saklanma"],
 ["59_dream","Dream","Rüya"],
 ["60_win","Victory","Zafer dansı"],
 ["61_type","Type","Yazı yaz"],
 ["62_swing","Swing","Sallanma"]
])master.push({id,name,tr,frames:16,avgDelayMs:90})
const catalog=master.slice(0,20),samples=[]
for(const pink of [false,true])for(const a of master){
 const n=parseInt(a.id)
 if(!pink&&n<=20)continue
 const id=(pink?'pink_':'')+a.id
 ticks=Math.round(a.avgDelayMs/10)
 const frames=Array.from({length:a.frames},(_,i)=>draw(n,i,a.frames,pink))
 if(n<=40&&process.argv.includes("--extras")){catalog.push(JSON.parse(fs.readFileSync("manifest.json")).find(d=>d.id===id));continue} const gif=rawGif(frames), bordered=rawGif(frames.map(sticker))
 fs.writeFileSync('animasyonlar/'+id+'.gif',gif)
 fs.writeFileSync('animasyonlar_sticker/'+id+'.gif',bordered)
 fs.writeFileSync('spritesheet/'+id+'_sheet.png',png(frames))
 catalog.push({...a,id,name:(pink?'Pink · ':'')+a.name,tr:(pink?'Pembe · ':'')+a.tr,avgDelayMs:10*ticks,transBytes:gif.length,stickerBytes:bordered.length})
 samples.push(frames[Math.floor(frames.length*.36)])
}
fs.writeFileSync('manifest.json',JSON.stringify(catalog,null,2)+'\n')
if(process.argv.includes('--preview'))fs.writeFileSync('samples.png',png(samples.map(f=>sticker(f).map(p=>p||2)),3,5))
if(process.argv.includes("--extras"))return; const together=[]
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



using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
class Export {
 static void Main(){
 foreach(string dir in new[]{"animasyonlar","animasyonlar_sticker"}){
 Directory.CreateDirectory("motion-input/"+dir);
 foreach(string file in Directory.GetFiles(dir,"*.gif")){
 using(var gif=(Bitmap)Image.FromFile(file))
 using(var w=new BinaryWriter(File.Create("motion-input/"+file+".raw"))){
 var delays=gif.GetPropertyItem(0x5100).Value;
 for(int i=0;i<gif.GetFrameCount(FrameDimension.Time);i++){
 gif.SelectActiveFrame(FrameDimension.Time,i);
 w.Write(BitConverter.ToInt32(delays,i*4)*10);
 var bits=gif.LockBits(new Rectangle(0,0,256,256),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
 for(int y=0;y<256;y+=4)for(int x=0;x<256;x+=4)w.Write(Marshal.ReadInt32(bits.Scan0,y*bits.Stride+x*4));
 gif.UnlockBits(bits);
 }
 }
 }
 }
 }
}

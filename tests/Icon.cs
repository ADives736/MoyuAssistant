using System;
using System.Drawing;
using System.IO;
class MakeIcon {
    public static void Main(){
        using(var w=new BinaryWriter(File.Create("build/fish.ico"))){
            int[] sizes={16,24,32,48,64,128,256};
            w.Write((short)0);w.Write((short)1);w.Write((short)sizes.Length);
            int pos=6+16*sizes.Length;
            foreach(int n in sizes){
                using(var image=new Bitmap(n,n))
                using(var stream=new MemoryStream()){
                    using(var g=Graphics.FromImage(image))Ui.Logo(g,0,0,n);
                    image.Save(stream,System.Drawing.Imaging.ImageFormat.Png);
                    w.Write((byte)n);w.Write((byte)n);w.Write((short)0);w.Write((short)1);w.Write((short)32);
                    w.Write((int)stream.Length);w.Write(pos);
                    long next=w.BaseStream.Position;w.BaseStream.Position=pos;w.Write(stream.ToArray());
                    pos+=(int)stream.Length;w.BaseStream.Position=next;
                }
            }
        }
    }
}

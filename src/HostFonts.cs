using System;
using System.Collections.Generic;
using System.Drawing;

// Fonts owned by the desktop host. Public SDK callers keep using Ui.Face.
static class HostFonts {
    struct Key : IEquatable<Key> {
        public readonly float Size;
        public readonly bool Bold;
        public readonly GraphicsUnit Unit;
        public Key(float size,bool bold,GraphicsUnit unit){Size=size;Bold=bold;Unit=unit;}
        public bool Equals(Key other){return Size.Equals(other.Size)&&Bold==other.Bold&&Unit==other.Unit;}
        public override bool Equals(object value){return value is Key&&Equals((Key)value);}
        public override int GetHashCode(){return Size.GetHashCode()*397^Bold.GetHashCode()*31^(int)Unit;}
    }

    static readonly Dictionary<Key,Font> cache=new Dictionary<Key,Font>();

    public static Font Face(float size,bool bold=false,GraphicsUnit unit=GraphicsUnit.Point){
        var key=new Key(size,bold,unit);
        Font font;
        if(!cache.TryGetValue(key,out font)){
            font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,unit);
            cache.Add(key,font);
        }
        return font;
    }

    public static void DisposeAll(){
        foreach(var font in cache.Values)font.Dispose();
        cache.Clear();
    }
}

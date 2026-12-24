using System;
using System.Collections.Generic;
using System.IO;

sealed class MineField {
    public static readonly int[] Widths={9,16,30},Heights={9,16,16},Totals={10,40,99};
    public readonly int Level,Cols,Rows,Total;
    public readonly bool[] Mine,Open,Flag;
    public readonly int[] Number;
    readonly Random random;
    public int Hit=-1,Opened,Flags;
    public bool Started;
    public bool Won {get{return Hit<0&&Opened==Open.Length-Total;}}
    public bool Finished {get{return Won||Hit>=0;}}
    public MineField(int level,Random rng){
        Level=level;Cols=Widths[level];Rows=Heights[level];Total=Totals[level];random=rng;
        int n=Cols*Rows;
        Mine=new bool[n];Open=new bool[n];Flag=new bool[n];Number=new int[n];
    }
    public IEnumerable<int> Around(int i){
        int x=i%Cols,y=i/Cols;
        for(int r=Math.Max(0,y-1);r<=Math.Min(Rows-1,y+1);r++)
        for(int c=Math.Max(0,x-1);c<=Math.Min(Cols-1,x+1);c++){
            int j=r*Cols+c;
            if(j!=i)yield return j;
        }
    }
    void Count(){
        for(int i=0;i<Mine.Length;i++)if(Mine[i])
            foreach(int j in Around(i))Number[j]++;
    }
    void Plant(int first){
        // All cells in the first click's 3 x 3 neighborhood are safe.
        var cells=new List<int>();
        for(int i=0;i<Mine.Length;i++)
            if(Math.Abs(first%Cols-i%Cols)>1||Math.Abs(first/Cols-i/Cols)>1)cells.Add(i);
        for(int n=0;n<Total;n++){
            int j=random.Next(n,cells.Count);
            Mine[cells[j]]=true;cells[j]=cells[n];
        }
        Count();Started=true;
    }
    public bool Mark(int i){
        if(Finished||i<0||i>=Flag.Length||Open[i])return false;
        Flag[i]=!Flag[i];Flags+=Flag[i]?1:-1;
        return true;
    }
    public int AdjacentFlags(int i){
        int n=0;foreach(int j in Around(i))if(Flag[j])n++;
        return n;
    }
    public bool Reveal(int i){
        if(Finished||i<0||i>=Open.Length||Flag[i])return false;
        if(!Started)Plant(i);
        var queue=new Queue<int>();
        if(Open[i]){
            if(Number[i]==0||AdjacentFlags(i)!=Number[i])return false;
            foreach(int j in Around(i))if(!Flag[j]&&!Open[j])queue.Enqueue(j);
        }else queue.Enqueue(i);
        int before=Opened;
        while(queue.Count>0){
            int j=queue.Dequeue();
            if(Open[j]||Flag[j])continue;
            if(Mine[j]){Hit=j;return true;}
            Open[j]=true;Opened++;
            if(Number[j]==0)foreach(int k in Around(j))if(!Open[k]&&!Flag[k])queue.Enqueue(k);
        }
        if(Won){
            Array.Copy(Mine,Flag,Mine.Length);Flags=Total;
        }
        return Opened!=before;
    }

    // Persist just cell state. Rebuild all derived counts when reading.
    public void Save(string file,long ms,long[] best){
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        string tmp=file+".new";
        using(var w=new BinaryWriter(File.Create(tmp))){
            w.Write(0x4d494e31);w.Write(Level);w.Write(ms);
            foreach(long time in best)w.Write(time);
            w.Write(Hit);
            for(int i=0;i<Mine.Length;i++)w.Write((byte)((Mine[i]?1:0)|(Flag[i]?2:0)|(Open[i]?4:0)));
        }
        if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
    }
    public static MineField Load(string file,Random rng,out long ms,out long[] best){
        using(var r=new BinaryReader(File.OpenRead(file))){
            if(r.ReadInt32()!=0x4d494e31)throw new InvalidDataException();
            int level=r.ReadInt32();if(level<0||level>=Totals.Length)throw new InvalidDataException();
            var b=new MineField(level,rng);
            ms=r.ReadInt64();best=new long[3];
            for(int i=0;i<3;i++)best[i]=r.ReadInt64();
            if(ms<0||ms>315360000000L||Array.Exists(best,n=>n<0||n>315360000000L))throw new InvalidDataException();
            b.Hit=r.ReadInt32();int mines=0;
            for(int i=0;i<b.Mine.Length;i++){
                int cell=r.ReadByte();
                if(cell>4)throw new InvalidDataException();
                if((cell&1)!=0){b.Mine[i]=true;mines++;}
                if((cell&2)!=0){b.Flag[i]=true;b.Flags++;}
                if(cell==4){b.Open[i]=true;b.Opened++;}
            }
            if(r.BaseStream.Position!=r.BaseStream.Length||b.Hit< -1||b.Hit>=b.Mine.Length||
                (b.Hit>=0&&(!b.Mine[b.Hit]||b.Flag[b.Hit]))||
                (mines!=0&&mines!=b.Total)||(mines==0&&(b.Opened!=0||b.Hit>=0)))throw new InvalidDataException();
            b.Started=mines!=0;b.Count();return b;
        }
    }
}

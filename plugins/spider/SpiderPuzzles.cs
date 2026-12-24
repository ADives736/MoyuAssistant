using System;
using System.Collections.Generic;
using System.IO;

sealed partial class Spider {
    Board opening;
    List<Option> solution;
    List<Board> checkpoints;
    public bool Verified {get{return solution!=null;}}
    public bool CanRestart {get{return opening!=null;}}
    public bool Restart(){
        if(!CanRestart)return false;
        State=opening.Copy();history.Clear();Seconds=0;
        return true;
    }
    static bool IsOpening(Board b){
        if(b.Moves!=0||b.Stock.Count!=50||b.Done.Count!=0)return false;
        for(int i=0;i<10;i++)
            if(b.Down[i]!=(i<4?5:4)||b.Piles[i].Count!=b.Down[i]+1)return false;
        return true;
    }
    void SetOpening(Board start,List<Option> path){
        if(!IsOpening(start))throw new InvalidDataException();
        opening=start;
        if(path.Count==0)return; // Restartable legacy deal, no proof.
        // Replay with the same move, reveal, collection and stock rules as the UI.
        var replay=new Spider(Suits,Original){State=start.Copy()};
        foreach(var m in path){
            if(replay.Won||!(m.From<0?replay.Deal():replay.Move(m.From,m.Row,m.To)))
                throw new InvalidDataException("蜘蛛纸牌解法包含无效操作。");
        }
        if(!replay.Won)throw new InvalidDataException("蜘蛛纸牌解法未通关。");
        solution=path;checkpoints=replay.history;
    }
    static bool EqualCards(List<int> a,List<int> b){
        if(a.Count!=b.Count)return false;
        for(int i=0;i<a.Count;i++)if(a[i]!=b[i])return false;
        return true;
    }
    static bool SamePosition(Board a,Board b){
        if(a.Stock.Count!=b.Stock.Count||a.Done.Count!=b.Done.Count)return false;
        for(int i=0;i<10;i++)
            if(a.Down[i]!=b.Down[i]||!EqualCards(a.Piles[i],b.Piles[i]))return false;
        return EqualCards(a.Stock,b.Stock);
    }
    int Checkpoint(Board board){
        // A player may undo, take a detour or transpose two independent moves.
        for(int i=checkpoints.Count-1;i>=0;i--)
            if(SamePosition(board,checkpoints[i]))return i;
        return -1;
    }
    public int UndosToRoute(){
        if(!Verified||Checkpoint(State)>=0)return 0;
        for(int i=history.Count-1;i>=0;i--)
            if(Checkpoint(history[i])>=0)return history.Count-i;
        return -1;
    }
    public Option SolutionHint(){
        int index=Verified?Checkpoint(State):-1;
        if(index<0)return null;
        var m=solution[index];
        return new Option{From=m.From,Row=m.Row,To=m.To};
    }

    // Both the puzzle bank and saves use two bytes per step. 255 means deal.
    static void WriteRoute(BinaryWriter w,List<Option> path){
        w.Write((byte)(path==null?0:path.Count));
        if(path==null)return;
        foreach(var m in path){
            w.Write((byte)(m.From<0?255:m.From*10+m.To));w.Write((byte)m.Row);
        }
    }
    static List<Option> ReadRoute(BinaryReader r){
        int n=r.ReadByte();
        var path=new List<Option>(n);
        for(int i=0;i<n;i++){
            int pair=r.ReadByte(),row=r.ReadByte();
            path.Add(pair==255?new Option{From=-1}:new Option{From=pair/10,To=pair%10,Row=row});
        }
        return path;
    }
    // Each record contains 54 column cards, 50 stock cards, then its route.
    static class Bank {
        public static readonly int Count;
        public static readonly int[] Offsets;
        public static BinaryReader Open(){
            return new BinaryReader(typeof(Spider).Assembly.GetManifestResourceStream("spider.dat"));
        }
        static Bank(){
            using(var r=Open()){
                Count=r.ReadInt32();
                Offsets=new int[Count*3];
                for(int i=0;i<Offsets.Length;i++){
                    Offsets[i]=(int)r.BaseStream.Position;
                    r.BaseStream.Position+=104;
                    int steps=r.ReadByte();
                    r.BaseStream.Position+=2*steps;
                }
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException();
            }
        }
    }
    static void Shuffle(int[] values,int first,int end,Random random){
        for(int i=end-1;i>first;i--){
            int j=random.Next(first,i+1),v=values[i];values[i]=values[j];values[j]=v;
        }
    }
    public Spider(int suits,Random random,bool original=false):this(suits,random,random.Next(Bank.Count),original){}
    Spider(int suits,Random random,int index,bool original=false):this(suits,original){
        // Permute columns of equal height, including their future stock cards.
        int[] cols={0,1,2,3,4,5,6,7,8,9},colors={0,1,2,3};
        Shuffle(cols,0,4,random);Shuffle(cols,4,10,random);Shuffle(colors,0,suits,random);
        int group=suits==4?0:suits==2?1:2;
        using(var r=Bank.Open()){
            r.BaseStream.Position=Bank.Offsets[group*Bank.Count+index];
            Func<int> readCard=delegate{
                int c=r.ReadByte();
                return colors[Suit(c)]*13+c%13;
            };
            for(int i=0;i<10;i++){
                int col=cols[i];
                State.Down[col]=i<4?5:4;
                for(int j=0;j<=State.Down[col];j++)State.Piles[col].Add(readCard());
            }
            // Draw pops the last card, so column zero is at the end of each row.
            State.Stock.AddRange(new int[50]);
            for(int row=0;row<50;row+=10)
                for(int i=9;i>=0;i--)State.Stock[row+9-cols[i]]=readCard();
            var route=ReadRoute(r);
            if(route.Count==0)throw new InvalidDataException();
            foreach(var m in route)if(m.From>=0){m.From=cols[m.From];m.To=cols[m.To];}
            SetOpening(State.Copy(),route);
        }
    }
}

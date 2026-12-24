using System;
using System.Collections.Generic;
using System.IO;

// Cards are numbered 0..51. Hidden cards form a prefix of each column.
sealed partial class Spider {
    public sealed class Board {
        public List<int>[] Piles=new List<int>[10];
        public int[] Down=new int[10];
        public List<int> Stock=new List<int>(),Done=new List<int>();
        public int Moves;
        public Board(){for(int i=0;i<10;i++)Piles[i]=new List<int>();}
        public Board Copy(){
            var b=new Board{Moves=Moves};
            b.Stock.AddRange(Stock);b.Done.AddRange(Done);
            for(int i=0;i<10;i++){b.Piles[i].AddRange(Piles[i]);b.Down[i]=Down[i];}
            return b;
        }
    }
    public class Option {
        public int From,Row,To,Weight;
    }
    public Board State=new Board();
    readonly List<Board> history=new List<Board>();
    public int Suits {get;private set;}
    public bool Original {get;private set;}
    public long Seconds;
    public bool Won {get{return State.Done.Count==8;}}
    public int Score {get{return 500-State.Moves+100*State.Done.Count;}}
    public bool CanUndo {get{return history.Count>0;}}
    public bool Empty {get{return Array.Exists(State.Piles,c=>c.Count==0);}}
    public static int Suit(int c){return c/13;}
    public static int Rank(int c){return c%13+1;}
    // Both modes allow off-suit placement. Only a suited run can be collected.
    static bool Descending(int top,int below){return Rank(top)==Rank(below)+1;}
    public static bool Joined(int top,int below){return Suit(top)==Suit(below)&&Descending(top,below);}
    Spider(int suits,bool original=false){
        if(suits!=1&&suits!=2&&suits!=4)throw new ArgumentOutOfRangeException("suits");
        Suits=suits;Original=original;
    }
    void Draw(int col){
        var deck=State.Stock;int end=deck.Count-1;
        State.Piles[col].Add(deck[end]);deck.RemoveAt(end);
    }
    public bool CanPick(int col,int row){
        if(col<0||col>=10||row<State.Down[col])return false;
        var p=State.Piles[col];
        if(row>=p.Count)return false;
        for(int j=row+1;j<p.Count;j++){
            if(!Descending(p[j-1],p[j]))return false;
            if(Original&&Suit(p[j-1])!=Suit(p[j]))return false;
        }
        return true;
    }
    public bool CanPlace(int from,int row,int to){
        if(to==from||to<0||to>=10||!CanPick(from,row))return false;
        var dest=State.Piles[to];
        return dest.Count==0||Descending(dest[dest.Count-1],State.Piles[from][row]);
    }
    void Remember(){
        if(history.Count>=300)history.RemoveAt(0);
        history.Add(State.Copy());State.Moves++;
    }
    void Resolve(int col){
        var p=State.Piles[col];
        while(true){
            if(p.Count>0&&State.Down[col]==p.Count)State.Down[col]--;
            int start=p.Count-13;
            if(start<State.Down[col]||Rank(p[start])!=13)return;
            for(int i=start+1;i<p.Count;i++)if(!Joined(p[i-1],p[i]))return;
            State.Done.Add(Suit(p[start]));p.RemoveRange(start,13);
        }
    }
    public bool Move(int from,int row,int to){
        if(!CanPlace(from,row,to))return false;
        Remember();
        var p=State.Piles[from];int count=p.Count-row;
        State.Piles[to].AddRange(p.GetRange(row,count));p.RemoveRange(row,count);
        Resolve(from);Resolve(to);return true;
    }
    public bool Deal(){
        if(State.Stock.Count<10||Empty)return false;
        Remember();
        for(int i=0;i<10;i++){Draw(i);Resolve(i);}
        return true;
    }
    public bool Undo(){
        if(!CanUndo)return false;
        int i=history.Count-1;State=history[i];history.RemoveAt(i);return true;
    }
    public List<Option> Options(int source=-1,int index=-1){
        var choices=new List<Option>();
        for(int i=0;i<10;i++){
            if(source>=0&&i!=source)continue;
            var p=State.Piles[i];
            for(int j=p.Count-1;j>=State.Down[i]&&CanPick(i,j);j--){
                if(index>=0&&j!=index)continue;
                for(int k=0;k<10;k++){
                    if(!CanPlace(i,j,k))continue;
                    var q=State.Piles[k];
                    if(q.Count==0&&j==0&&source<0)continue;
                    int weight=q.Count==0?5:Joined(q[q.Count-1],p[j])?40:0;
                    if(j==State.Down[i])weight+=j>0?80:12;
                    if(j>State.Down[i]&&Joined(p[j-1],p[j]))weight-=50;
                    choices.Add(new Option{From=i,Row=j,To=k,Weight=weight+p.Count-j});
                }
            }
        }
        choices.Sort((a,b)=>b.Weight.CompareTo(a.Weight));return choices;
    }

    // The save file contains only compact, bounded card data. Validate each snapshot on load.
    static void WriteCards(BinaryWriter w,List<int> cards){
        w.Write((byte)cards.Count);foreach(int c in cards)w.Write((byte)c);
    }
    static void WriteBoard(BinaryWriter w,Board b){
        w.Write(b.Moves);WriteCards(w,b.Stock);WriteCards(w,b.Done);
        for(int i=0;i<10;i++){w.Write((byte)b.Down[i]);WriteCards(w,b.Piles[i]);}
    }
    static List<int> ReadCards(BinaryReader r){
        int n=r.ReadByte();var cards=new List<int>();
        for(int i=0;i<n;i++)cards.Add(r.ReadByte());
        return cards;
    }
    Board ReadBoard(BinaryReader r){
        var b=new Board{Moves=r.ReadInt32(),Stock=ReadCards(r),Done=ReadCards(r)};
        if(b.Moves<0||b.Stock.Count>50||b.Stock.Count%10!=0||b.Done.Count>8)throw new InvalidDataException();
        var counts=new int[Suits*13];
        Action<int> count=c=>{if(c>=counts.Length)throw new InvalidDataException();counts[c]++;};
        foreach(int c in b.Stock)count(c);
        foreach(int s in b.Done)for(int j=0;j<13;j++)count(s*13+j);
        for(int i=0;i<10;i++){
            b.Down[i]=r.ReadByte();b.Piles[i]=ReadCards(r);
            if(b.Down[i]>5||b.Down[i]>Math.Max(0,b.Piles[i].Count-1))throw new InvalidDataException();
            foreach(int c in b.Piles[i])count(c);
        }
        if(Array.Exists(counts,n=>n!=8/Suits))throw new InvalidDataException();
        return b;
    }
    public void Save(string path){
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string tmp=path+".new";
        using(var w=new BinaryWriter(File.Create(tmp))){
            w.Write(0x53504433);w.Write((byte)Suits);w.Write(Original);w.Write(Seconds);w.Write(history.Count);
            foreach(var b in history)WriteBoard(w,b);WriteBoard(w,State);
            w.Write(CanRestart);
            if(CanRestart){WriteBoard(w,opening);WriteRoute(w,solution);}
        }
        if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
    }
    public static Spider Load(string path){
        using(var r=new BinaryReader(File.OpenRead(path))){
            int format=r.ReadInt32();
            if(format!=0x53504431&&format!=0x53504432&&format!=0x53504433)throw new InvalidDataException();
            int suits=r.ReadByte();
            if(suits!=1&&suits!=2&&suits!=4)throw new InvalidDataException();
            // Earlier versions allowed mixed-suit moves and had no mode field.
            int mode=format==0x53504433?r.ReadByte():0;
            if(mode>1)throw new InvalidDataException();
            var result=new Spider(suits,mode==1);result.Seconds=r.ReadInt64();
            int n=r.ReadInt32();
            if(n<0||n>300||result.Seconds<0||result.Seconds>315360000)throw new InvalidDataException();
            for(int i=0;i<n;i++)result.history.Add(result.ReadBoard(r));
            result.State=result.ReadBoard(r);
            if(format!=0x53504431){
                if(r.ReadBoolean())result.SetOpening(result.ReadBoard(r),ReadRoute(r));
            }else{
                // A legacy save may have discarded the opening after 300 moves.
                var first=n==0?result.State:result.history[0];
                if(IsOpening(first))result.opening=first.Copy();
            }
            if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException();
            return result;
        }
    }
}

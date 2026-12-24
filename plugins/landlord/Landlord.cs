using System;
using System.Linq;
using System.Collections.Generic;

// Cards 0..51 are grouped by rank (3 through 2), then small and big jokers.
sealed partial class Landlord {
    public enum Difficulty {Easy,Normal,Hard}
    public Difficulty Level;
    public int WildRank {get;private set;}
    public bool WildMode {get{return WildRank>=0;}}
    readonly bool[] played=new bool[54];
    public static int Rank(int card){return card<52?card/4:card-39;}
    public static readonly string[] Faces={"3","4","5","6","7","8","9","10","J","Q","K","A","2","小","大"};
    public enum Kind {Single,Pair,Triple,ThreeOne,ThreePair,Straight,Pairs,Plane,PlaneOnes,PlanePairs,FourOnes,FourPairs,Bomb,Rocket}
    static readonly string[] kinds={"单张","对子","三张","三带一","三带一对","顺子","连对","飞机","飞机带单","飞机带对","四带二","四带两对","炸弹","火箭"};
    public sealed class Move {
        public Kind Type;
        public int High;
        public int[] Cards;
        public int[] AsRanks;
        public int BombPower;
        public string Name {get{
            if(Type==Kind.Bomb&&BombPower>0)return BombPower==3?"纯癞子炸弹":BombPower==2?"硬炸弹":"软炸弹";
            return kinds[(int)Type];
        }}
        public bool Explosive {get{return Type==Kind.Bomb||Type==Kind.Rocket;}}
        public bool Beats(Move last){
            if(last==null)return true;
            if(Type==Kind.Bomb&&last.Type==Kind.Bomb){
                int mine=BombPower==0?2:BombPower,other=last.BombPower==0?2:last.BombPower;
                if(mine!=other)return mine>other;
            }
            if(Type==last.Type)return Cards.Length==last.Cards.Length&&High>last.High;
            return Type==Kind.Rocket||Type==Kind.Bomb&&last.Type!=Kind.Rocket;
        }
    }

    // Generate one representative per rank combination. Using the same generator on
    // a selection validates any choice of suits, including alternative plane wings.
    sealed class Generator {
        readonly List<int>[] groups=new List<int>[15];
        readonly List<int> picked=new List<int>();
        readonly Move last;
        readonly int available;
        public readonly List<Move> Moves=new List<Move>();
        public Generator(IList<int> hand,Move target){
            available=hand.Count;last=target;
            for(int r=0;r<15;r++)groups[r]=new List<int>();
            foreach(int c in hand)groups[Rank(c)].Add(c);
            for(int n=1;n<=4;n++){
                int min=n==1?5:n==2?3:2;
                for(int lo=0;lo<15;lo++){
                    picked.Clear();
                    for(int hi=lo;hi<15;hi++){
                        if(hi>lo&&(hi>=12||n==4)||groups[hi].Count<n)break;
                        for(int j=0;j<n;j++)picked.Add(groups[hi][j]);
                        int len=hi-lo+1;
                        if(len!=1&&len<min)continue;
                        if(n==1)Emit(len==1?Kind.Single:Kind.Straight,hi);
                        if(n==2)Emit(len==1?Kind.Pair:Kind.Pairs,hi);
                        if(n==3){
                            Emit(len==1?Kind.Triple:Kind.Plane,hi);
                            Wings(len==1?Kind.ThreeOne:Kind.PlaneOnes,lo,hi,len,1);
                            Wings(len==1?Kind.ThreePair:Kind.PlanePairs,lo,hi,len,2);
                        }
                        if(n==4){
                            Emit(Kind.Bomb,hi);
                            Wings(Kind.FourOnes,lo,hi,2,1);
                            Wings(Kind.FourPairs,lo,hi,2,2);
                        }
                    }
                }
            }
            if(groups[13].Count+groups[14].Count==2){
                picked.Clear();picked.Add(52);picked.Add(53);Emit(Kind.Rocket,14);
            }
        }
        void Emit(Kind type,int high){
            var m=new Move{Type=type,High=high,Cards=picked.OrderByDescending(x=>x).ToArray()};
            if(m.Beats(last))Moves.Add(m);
        }
        void Wings(Kind type,int lo,int hi,int left,int size){
            int total=picked.Count+left*size;
            if(total>available||last!=null&&(last.Type!=type||last.Cards.Length!=total||last.High>=hi))return;
            Attach(type,lo,hi,left,size,0);
        }
        void Attach(Kind type,int lo,int hi,int left,int size,int start){
            if(left==0){Emit(type,hi);return;}
            for(int r=start;r<15;r++){
                if(r>=lo&&r<=hi)continue;
                // Single wings may include a pair. Pair wings must have distinct ranks.
                int before=picked.Count;
                int max=size==1?Math.Min(2,left):1;
                for(int k=1;k<=max&&k*size<=groups[r].Count;k++){
                    for(int j=(k-1)*size;j<k*size;j++)picked.Add(groups[r][j]);
                    Attach(type,lo,hi,left-k,size,r+1);
                }
                picked.RemoveRange(before,picked.Count-before);
            }
        }
    }
    public static Move Parse(IList<int> cards,Move last=null){
        if(cards.Count==0||cards.Any(c=>c<0||c>53)||cards.Distinct().Count()!=cards.Count)return null;
        return new Generator(cards,last).Moves.Find(m=>m.Cards.Length==cards.Count);
    }

    public readonly List<int>[] Hands={new List<int>(),new List<int>(),new List<int>()};
    public readonly int[] Kitty=new int[3];
    public readonly int[] DealOrder=new int[17];
    public readonly string[] Status=new string[3];
    // Keep each seat's most recent action visible until it acts again.
    public readonly Move[] TableMoves=new Move[3];
    readonly int[] plays=new int[3];
    readonly Random random;
    public int Turn,Owner=-1,Leader=-1,Winner=-1,Price,Multiplier=1;
    int bids,best=-1;
    public Move Last;
    public string Spring="";
    public bool Bidding {get{return Owner<0;}}
    public bool Over {get{return Winner>=0;}}
    public bool Won(int p){return Over&&(p==Owner)==(Winner==Owner);}
    // The two other seats combined. Before bidding ends this includes the kitty.
    public int[] RemainingRanks(){
        var remaining=new int[Faces.Length];
        for(int c=0;c<played.Length;c++)if(!played[c])remaining[Rank(c)]++;
        foreach(int c in Hands[0])remaining[Rank(c)]--;
        return remaining;
    }
    public int Points(int p){return Over?(Won(p)?1:-1)*(p==Owner?2:1)*Price*Multiplier:0;}
    public Landlord(Random rng,Difficulty level=Difficulty.Hard,bool wildMode=false){
        random=rng;Level=level;WildRank=wildMode?0:-1;Deal();
    }
    void Deal(){
        int[] deck=Enumerable.Range(0,54).ToArray();
        for(int i=53;i>0;i--){
            int j=random.Next(i+1),swap=deck[i];deck[i]=deck[j];deck[j]=swap;
        }
        Array.Copy(deck,DealOrder,DealOrder.Length);
        for(int i=0;i<3;i++){
            Hands[i].Clear();Hands[i].AddRange(deck.Skip(i*17).Take(17).OrderByDescending(c=>c));
            Kitty[i]=deck[51+i];Status[i]="";
        }
        Turn=random.Next(3);bids=0;
        if(WildMode)WildRank=random.Next(13);
    }
    public bool Bid(int value){
        if(!Bidding||value<0||value>3||value>0&&value<=Price)return false;
        Status[Turn]=value==0?"不叫":value+" 分";
        if(value>0){Price=value;best=Turn;}
        bids++;Turn=(Turn+1)%3;
        if(value==3||bids==3){
            if(best<0){Deal();return true;}
            Owner=Turn=best;
            Hands[Owner].AddRange(Kitty);Hands[Owner].Sort((a,b)=>b.CompareTo(a));
            Array.Clear(Status,0,3);
        }
        return true;
    }
    public bool Pass(){
        if(Bidding||Over||Last==null)return false;
        TableMoves[Turn]=null;Status[Turn]="不出";Turn=(Turn+1)%3;
        if(Turn==Leader)Last=null;
        return true;
    }
    public bool Play(IList<int> cards){
        if(Bidding||Over||cards==null||cards.Any(c=>!Hands[Turn].Contains(c)))return false;
        var move=WildMode?Interpretations(cards).FirstOrDefault():Parse(cards,Last);
        if(move==null)return false;
        return Apply(move);
    }
    public List<Move> Interpretations(IList<int> cards){
        // Wings of equal strength are tactically equivalent. Prefer natural faces.
        return WildMoves(cards,Last,WildRank,true)
            .OrderBy(m=>m.Explosive).ThenBy(m=>m.AsRanks.Where((r,i)=>r!=Rank(m.Cards[i])).Count())
            .ThenBy(m=>m.High).GroupBy(m=>new {m.Type,m.High,m.BombPower}).Select(g=>g.First()).ToList();
    }
    public bool PlayMove(Move choice){
        if(choice==null||choice.Cards==null||Bidding||Over||choice.Cards.Any(c=>!Hands[Turn].Contains(c)))return false;
        if(!WildMode)return Play(choice.Cards);
        if(choice.AsRanks==null)return false;
        // Revalidate the requested interpretation against the current trick and physical cards.
        var move=WildMoves(choice.Cards,Last,WildRank,true).Find(m=>m.Type==choice.Type&&m.High==choice.High&&
            m.BombPower==choice.BombPower&&m.Cards.SequenceEqual(choice.Cards)&&m.AsRanks.SequenceEqual(choice.AsRanks));
        return move!=null&&Apply(move);
    }
    bool Apply(Move move){
        foreach(int c in move.Cards){Hands[Turn].Remove(c);played[c]=true;}
        if(Last==null){
            Array.Clear(TableMoves,0,3);
            Array.Clear(Status,0,3);
        }
        plays[Turn]++;Leader=Turn;Last=TableMoves[Turn]=move;Status[Turn]=move.Name;
        if(move.Explosive)Multiplier*=2;
        if(Hands[Turn].Count==0){
            Winner=Turn;
            if(Winner==Owner&&plays.Sum()==plays[Owner])Spring="春天";
            if(Winner!=Owner&&plays[Owner]==1)Spring="反春";
            if(Spring!="")Multiplier*=2;
        }else{
            Turn=(Turn+1)%3;
        }
        return true;
    }

    // Decisions use only the acting hand, public actions, identities and hand sizes.
    int[] Counts(){
        var counts=new int[15];
        foreach(int c in Hands[Turn])counts[Rank(c)]++;
        return counts;
    }
    public int BidChoice(){
        var n=Counts();
        int strength=n[14]*4+n[13]*3+n[12]*2+n[11]+n.Count(x=>x==4)*5;
        if(WildMode)strength+=n[WildRank]*(WildRank==12?1:WildRank==11?2:3);
        if(Level!=Difficulty.Easy){
            int turns=new Planner(Hands[Turn],WildRank).TotalTurns();
            strength+=Math.Min(3,6-turns)+(n[13]+n[14]==2?2:0);
        }
        int bid=strength>=13?3:strength>=10?2:strength>=7?1:0;
        return bid>Price?bid:0;
    }
    bool Enemy(int p){return (p==Owner)!=(Turn==Owner);}
    public List<Move> Options(){
        var list=WildMode?WildMoves(Hands[Turn],Last,WildRank,false):new Generator(Hands[Turn],Last).Moves;
        int[] n=Counts();
        int next=(Turn+1)%3,remaining=Hands[Turn].Count;
        bool block=Enemy(next)&&Hands[next].Count==1;
        bool feed=!Enemy(next)&&Hands[next].Count==1&&Last==null;
        return list.OrderBy(m=>{
            if(m.Cards.Length==remaining)return -10000;
            int cost=m.High*3+(m.Explosive?155:0);
            if(WildMode)cost+=m.Cards.Count(c=>Rank(c)==WildRank)*13+(m.Type==Kind.Bomb?m.BombPower*42:0);
            if(Last==null)cost-=m.Cards.Length*8;
            if(m.Type==Kind.Single){
                if(block)cost+=Last==null?110-m.High*6:-m.High*6;
                if(feed)cost-=130;
            }
            var used=new int[15];
            foreach(int c in m.Cards)used[Rank(c)]++;
            for(int r=0;r<15;r++){
                if(used[r]==0)continue;
                if(used[r]<n[r])cost+=n[r]==4?96:13;
                if(r>=13&&n[13]+n[14]==2&&!m.Explosive)cost+=60;
                if(r>=11)cost+=(r-10)*used[r]*2;
                if(r!=m.High)cost+=r/3;
            }
            return cost;
        }).ToList();
    }
    public Move Choice(){
        if(Level!=Difficulty.Easy)return PlannedChoice();
        var moves=Options();
        if(moves.Count==0)return null;
        var m=moves[0];
        if(Last==null||m.Cards.Length==Hands[Turn].Count)return m;
        if(!Enemy(Leader)&&(Hands[Leader].Count<=3||Last.High>=9||m.High>=11||m.Explosive||Turn==(Owner+2)%3))return null;
        if(m.Explosive&&Hands[Leader].Count>4&&Hands[Turn].Count>7)return null;
        return m;
    }
    public bool Step(){
        if(Over)return false;
        if(Bidding)return Bid(BidChoice());
        Move m=Choice();
        return m==null?Pass():PlayMove(m);
    }
}

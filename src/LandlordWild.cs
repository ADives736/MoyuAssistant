using System;
using System.Collections.Generic;

sealed partial class Landlord {
    public static List<Move> WildMoves(IList<int> cards,Move last,int wild,bool exact){
        ulong seen=0;
        if(cards==null||cards.Count==0||wild<0||wild>12)return new List<Move>();
        foreach(int card in cards){
            if(card<0||card>53||(seen&(1UL<<card))!=0)return new List<Move>();
            seen|=1UL<<card;
        }
        return new WildGenerator(cards,last,wild,exact).Moves;
    }

    // A template records the number of cards each represented rank requires.
    // Each rank uses its natural cards first, then takes any shortfall from the wild cards.
    sealed class WildGenerator {
        readonly List<int>[] groups=new List<int>[15];
        readonly int[] natural=new int[15];
        readonly int[] required=new int[15];
        readonly HashSet<ulong> representatives=new HashSet<ulong>();
        readonly Move last;
        readonly int wild,available,wildCount;
        readonly bool exact;
        public readonly List<Move> Moves=new List<Move>();

        public WildGenerator(IList<int> cards,Move last,int wild,bool exact){
            this.last=last;this.wild=wild;this.exact=exact;
            available=cards.Count;
            for(int rank=0;rank<15;rank++)groups[rank]=new List<int>();
            foreach(int card in cards)groups[Rank(card)].Add(card);
            for(int rank=0;rank<15;rank++){
                groups[rank].Sort((a,b)=>b.CompareTo(a));
                if(rank!=wild)natural[rank]=groups[rank].Count;
            }
            wildCount=groups[wild].Count;

            for(int rank=0;rank<15;rank++){
                Core(Kind.Single,rank,rank,1);
                if(rank>=13)continue;
                Core(Kind.Pair,rank,rank,2);
                Core(Kind.Triple,rank,rank,3);
                Core(Kind.ThreeOne,rank,rank,3,1,1);
                Core(Kind.ThreePair,rank,rank,3,1,2);
                Core(Kind.Bomb,rank,rank,4);
                Core(Kind.FourOnes,rank,rank,4,2,1);
                Core(Kind.FourPairs,rank,rank,4,2,2);
            }
            for(int low=0;low<12;low++){
                for(int high=low+1;high<12;high++){
                    int length=high-low+1;
                    if(length>=5)Core(Kind.Straight,low,high,1);
                    if(length>=3)Core(Kind.Pairs,low,high,2);
                    Core(Kind.Plane,low,high,3);
                    Core(Kind.PlaneOnes,low,high,3,length,1);
                    Core(Kind.PlanePairs,low,high,3,length,2);
                }
            }
            if(natural[13]==1&&natural[14]==1&&CanPlay(Kind.Rocket,14,2)){
                required[13]=required[14]=1;
                Emit(Kind.Rocket,14,2,0);
            }
        }

        bool CanPlay(Kind type,int high,int total){
            if(total>available||exact&&total!=available)return false;
            if(last==null)return true;
            if(last.Type==Kind.Rocket)return false;
            if(type==Kind.Bomb||type==Kind.Rocket)return true;
            return type==last.Type&&total==last.Cards.Length&&high>last.High;
        }

        void Core(Kind type,int low,int high,int multiplicity,int wings=0,int wingSize=0){
            int total=(high-low+1)*multiplicity+wings*wingSize;
            if(!CanPlay(type,high,total))return;
            if(low==high&&wings==0&&high!=wild&&natural[high]==0)return;
            int wildNeeded=0;
            for(int rank=low;rank<=high;rank++){
                if(exact&&natural[rank]>multiplicity)return;
                wildNeeded+=Math.Max(0,multiplicity-natural[rank]);
            }
            if(wildNeeded>wildCount)return;

            for(int rank=low;rank<=high;rank++)required[rank]=multiplicity;
            Attach(type,low,high,wings,wingSize,0,total,wildNeeded);
            for(int rank=low;rank<=high;rank++)required[rank]=0;
        }

        void Attach(Kind type,int low,int high,int left,int size,int start,int total,int wildNeeded){
            if(left==0){
                Emit(type,high,total,wildNeeded);
                return;
            }
            for(int rank=start;rank<15;rank++){
                if(rank>=low&&rank<=high)continue;
                // Single wings can share a rank twice. Pair wings use distinct ranks.
                int maxCopies=size==1?Math.Min(2,left):1;
                for(int copies=1;copies<=maxCopies;copies++){
                    int count=copies*size;
                    if(exact&&natural[rank]>count)continue;
                    int needed=Math.Max(0,count-natural[rank]);
                    if(needed>wildCount-wildNeeded||rank>=13&&needed>0)break;
                    required[rank]=count;
                    Attach(type,low,high,left-copies,size,rank+1,total,wildNeeded+needed);
                    required[rank]=0;
                }
                // An exact selection cannot skip one of its natural ranks.
                if(exact&&natural[rank]>0)break;
            }
        }

        void Emit(Kind type,int high,int total,int wildNeeded){
            bool standalone=type==Kind.Single||type==Kind.Pair||type==Kind.Triple||type==Kind.Bomb;
            if(wildNeeded==total&&(!standalone||high!=wild))return;
            int power=0;
            if(type==Kind.Bomb){
                power=1;
                if(wildNeeded==0)power=2;
                if(wildNeeded==4)power=3;
            }
            if(!exact){
                // Virtual wings need no separate AI choice if they spend the same cards
                // and compare the same way. Three bits hold each physical rank count.
                ulong key=((ulong)type<<6)|((ulong)high<<2)|(uint)power;
                for(int rank=0;rank<15;rank++){
                    int count=rank==wild?wildNeeded:Math.Min(required[rank],natural[rank]);
                    key=(key<<3)|(uint)count;
                }
                if(!representatives.Add(key))return;
            }
            var move=new Move{Type=type,High=high,BombPower=power,Cards=new int[total],AsRanks=new int[total]};
            int index=0;
            for(int rank=14;rank>=0;rank--){
                if(rank==wild){
                    int wildIndex=0;
                    for(int represented=14;represented>=0;represented--){
                        for(int n=natural[represented];n<required[represented];n++){
                            move.Cards[index]=groups[wild][wildIndex++];
                            move.AsRanks[index++]=represented;
                        }
                    }
                }else{
                    int count=Math.Min(required[rank],natural[rank]);
                    for(int n=0;n<count;n++){
                        move.Cards[index]=groups[rank][n];
                        move.AsRanks[index++]=rank;
                    }
                }
            }
            if(move.Beats(last))Moves.Add(move);
        }
    }
}

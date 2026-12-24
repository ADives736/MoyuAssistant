using System;
using System.Collections.Generic;
using System.Linq;

sealed partial class Landlord {
    // One nibble per rank. Its high bit is free, so all 15 counts can be
    // compared in parallel and subtraction never borrows across a valid play.
    const long Guards=0x888888888888888L;
    static long Pack(IEnumerable<int> cards){
        long code=0;
        foreach(int c in cards)code+=1L<<(4*Rank(c));
        return code;
    }
    static bool Fits(long hand,long move){return ((hand+Guards-move)&Guards)==Guards;}
    sealed class Planner {
        readonly List<long>[] byLowest=new List<long>[15];
        readonly Dictionary<long,int> cache=new Dictionary<long,int>();
        readonly long hand;
        readonly HashSet<long> finishes=new HashSet<long>();
        int budget=90000;
        public readonly List<Move> Moves;
        public Planner(List<int> cards,int wild=-1){
            hand=Pack(cards);
            Moves=wild<0?new Generator(cards,null).Moves:WildMoves(cards,null,wild,false);
            for(int r=0;r<15;r++)byLowest[r]=new List<long>();
            foreach(var m in Moves.OrderByDescending(m=>m.Cards.Length)){
                long code=Pack(m.Cards);
                if(finishes.Add(code))byLowest[Rank(m.Cards[m.Cards.Length-1])].Add(code);
            }
        }
        // Try each possible group containing the lowest remaining rank once.
        int Turns(long rest){
            if(rest==0)return 0;
            if(finishes.Contains(rest))return 1;
            int best;
            if(cache.TryGetValue(rest,out best))return best;
            int rank=0;while(((rest>>(4*rank))&15)==0)rank++;
            best=21;
            foreach(long play in byLowest[rank]){
                if(!Fits(rest,play))continue;
                budget--;
                best=Math.Min(best,1+Turns(rest-play));
                if(best==2||budget<=0)break;
            }
            cache[rest]=best;
            return best;
        }
        public int TurnsLeft(Move m){return Turns(hand-Pack(m.Cards));}
        public int TotalTurns(){return Turns(hand);}
    }

    List<int> Unseen(){
        var mine=new HashSet<int>(Hands[Turn]);
        return Enumerable.Range(0,54).Where(c=>!played[c]&&!mine.Contains(c)).ToList();
    }
    Move PlannedChoice(){
        var hand=Hands[Turn];
        var plan=new Planner(hand,WildRank);
        var legal=plan.Moves.Where(m=>m.Beats(Last)).ToList();
        if(legal.Count==0)return null;
        var finish=legal.Find(m=>m.Cards.Length==hand.Count);
        if(finish!=null)return finish;
        bool hard=Level==Difficulty.Hard;
        int next=(Turn+1)%3,other=(Turn+2)%3;
        int danger=Enemy(next)?Hands[next].Count:Hands[other].Count;
        if(Turn==Owner)danger=Math.Min(danger,Hands[other].Count);
        bool partner=Last!=null&&!Enemy(Leader);
        bool feed=!Enemy(next)&&Hands[next].Count==1&&Last==null;
        int[] own=Counts(),outside=new int[15];
        var unseen=hard?Unseen():null;
        if(hard)foreach(int c in unseen)outside[Rank(c)]++;
        bool bombRisk=hard&&(outside.Any(n=>n==4)||outside[13]+outside[14]==2||
            WildMode&&Enumerable.Range(0,13).Any(r=>r!=WildRank&&outside[r]+outside[WildRank]>=4));
        int turns=plan.TotalTurns();
        var scores=new Dictionary<Move,int>();
        Move best=null;int bestScore=int.MaxValue;
        foreach(var m in legal){
            int left=plan.TurnsLeft(m);
            bool single=m.Type==Kind.Single,pair=m.Type==Kind.Pair;
            int cost=100*left+3*m.High-4*m.Cards.Length;
            if(WildMode)cost+=m.Cards.Count(c=>Rank(c)==WildRank)*15+(m.Type==Kind.Bomb?m.BombPower*42:0);
            var used=new int[15];
            foreach(int c in m.Cards)used[Rank(c)]++;
            for(int r=0;r<15;r++){
                if(used[r]==0)continue;
                if(used[r]<own[r])cost+=own[r]==4?110:11;
                if(r>=13&&own[13]+own[14]==2&&!m.Explosive)cost+=48;
                if(r>=11)cost+=(r-10)*used[r]*4;
                if(r!=m.High)cost+=r;
            }
            if(m.Explosive)cost+=left==1?12:danger<=3?38:136;
            if(Last==null&&feed&&single)cost-=230;
            if(single&&danger==1&&!feed){
                cost+=Last==null?420:0;
                cost-=m.High*12;
            }
            if(hard){
                bool higher=false;
                if(single||pair||m.Type==Kind.Bomb){
                    for(int r=m.High+1;r<15;r++){
                        int extra=WildMode&&pair&&r<13&&r!=WildRank&&outside[r]>0?outside[WildRank]:0;
                        if(outside[r]+extra>=m.Cards.Length)higher=true;
                    }
                    if(WildMode&&m.Type==Kind.Bomb){
                        if(m.BombPower<3&&outside[WildRank]==4)higher=true;
                        if(m.BombPower==1&&outside.Any(n=>n==4))higher=true;
                        if(m.BombPower==1)for(int r=m.High+1;r<13;r++)
                            if(r!=WildRank&&outside[r]+outside[WildRank]>=4)higher=true;
                    }
                }else higher=true;
                bool safe=m.Type==Kind.Rocket||m.Type==Kind.Bomb&&!higher&&outside[13]+outside[14]<2||
                    !bombRisk&&(!higher||m.Cards.Length>Math.Max(Hands[next].Count,Hands[other].Count));
                // Win in two plays when the first play cannot be overcalled.
                if(safe&&left==1)return m;
                else if(safe&&left>2&&danger>3)cost+=38;
                if(Last==null&&danger<=5&&m.Cards.Length==danger&&!feed)cost+=safe?0:85;
                if(Last==null&&!Enemy(next)&&Hands[next].Count==2&&pair&&danger>1)cost-=54;
                if(Last!=null&&danger<=3&&!partner&&left<=2&&safe)cost-=65;
                if(danger==1&&single&&!feed&&safe)cost-=180;
                if(danger<=2&&Last!=null&&m.Explosive&&Last.Cards.Length==danger)cost-=160;
            }
            scores[m]=cost;
            if(cost<bestScore){best=m;bestScore=cost;}
        }
        bool block=Last!=null&&Enemy(next)&&Hands[next].Count==Last.Cards.Length&&Last.Cards.Length<=2;
        if(partner&&!block&&(Hands[Leader].Count<=3||bestScore>0))best=null;
        else if(Last!=null&&danger>3&&turns>2&&bestScore>=turns*100+18)best=null;
        if(hard&&unseen.Count+hand.Count<=10)
            return new Endgame(this,hand,unseen,plan.Moves).Choose(legal,best);
        if(hard&&(!WildMode||unseen.Count+hand.Count<=22)&&(hand.Count<=10||danger<=6||unseen.Count+hand.Count<=30))
            return SimulateChoices(plan.Moves,unseen,scores,best,bestScore);
        return best;
    }

    // For small endings, enumerate possible allocations of the publicly unseen
    // cards. Play each allocation to a team win/loss, then vote across them.
    sealed class Endgame {
        readonly int self,owner,next,other,leader;
        readonly Move last;
        readonly long[] hands=new long[3];
        readonly List<Move>[] choices=new List<Move>[3];
        readonly Dictionary<Move,long> codes=new Dictionary<Move,long>();
        readonly List<long> layouts=new List<long>();
        readonly long pool;
        int budget=45000;
        public Endgame(Landlord g,List<int> mine,List<int> unknown,List<Move> moves){
            self=g.Turn;owner=g.Owner;next=(self+1)%3;other=(self+2)%3;leader=g.Leader;last=g.Last;
            hands[self]=Pack(mine);pool=Pack(unknown);
            choices[self]=moves;
            choices[next]=choices[other]=g.WildMode?WildMoves(unknown,null,g.WildRank,false):new Generator(unknown,null).Moves;
            foreach(var m in moves.Concat(choices[next]))codes[m]=Pack(m.Cards);
            int need=g.Hands[next].Count;
            for(int mask=0;mask<(1<<unknown.Count);mask++){
                long code=0;int count=0;bool valid=true;
                for(int i=0;i<unknown.Count;i++){
                    bool first=(mask&(1<<i))!=0;
                    int c=unknown[i];
                    if(owner!=self&&g.Kitty.Contains(c)&&first!=(owner==next)){valid=false;break;}
                    if(first){count++;code+=1L<<(Rank(c)*4);}
                }
                if(valid&&count==need)layouts.Add(code);
            }
        }
        bool Wins(int p,int high,Move target){
            if(--budget<0)return false;
            if(p==high)target=null;
            int after=(p+1)%3;
            bool team=(p==owner)==(self==owner);
            foreach(var m in choices[p]){
                if(!m.Beats(target))continue;
                long code=codes[m];if(!Fits(hands[p],code))continue;
                if(hands[p]==code)return team;
                hands[p]-=code;
                bool win=Wins(after,p,m);
                hands[p]+=code;
                if(budget<0||team==win)return win;
            }
            if(target!=null)return Wins(after,high,target);
            return !team;
        }
        public Move Choose(List<Move> legal,Move preferred){
            var options=new List<Move>{preferred};
            options.AddRange(legal.Where(m=>m!=preferred));
            if(last!=null&&preferred!=null)options.Add(null);
            var wins=new int[options.Count];var results=new bool[options.Count];
            int samples=Math.Min(layouts.Count,36);
            for(int s=0;s<samples;s++){
                hands[next]=layouts[(2*s+1)*layouts.Count/(2*samples)];hands[other]=pool-hands[next];
                for(int i=0;i<options.Count;i++){
                    Move m=options[i];
                    if(m==null)results[i]=Wins(next,leader,last);
                    else{
                        hands[self]-=codes[m];
                        results[i]=Wins(next,self,m);
                        hands[self]+=codes[m];
                    }
                    if(budget<0)break;
                }
                if(budget<0)break;
                for(int i=0;i<wins.Length;i++)if(results[i])wins[i]++;
            }
            return options[Array.IndexOf(wins,wins.Max())];
        }
    }
}

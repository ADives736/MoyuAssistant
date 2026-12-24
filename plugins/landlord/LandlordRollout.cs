using System;
using System.Collections.Generic;
using System.Linq;

sealed partial class Landlord {
    // All alternatives face the same sampled deals. The simulator never receives
    // the opponents' actual hands, and has its own RNG, separate from dealing.
    Move SimulateChoices(List<Move> moves,List<int> unseen,Dictionary<Move,int> scores,Move best,int baseline){
        var options=scores.OrderBy(x=>x.Value).Take(5).Select(x=>x.Key).ToList();
        if(Last!=null)options.Add(null);
        if(options.Count<2)return best;
        int next=(Turn+1)%3,other=(Turn+2)%3;
        var fixedCards=Owner==Turn?new List<int>():unseen.Where(c=>Kitty.Contains(c)).ToList();
        var pool=unseen.Except(fixedCards).ToArray();
        int take=Hands[next].Count-(next==Owner?fixedCards.Count:0);
        if(take<0||pool.Length-take!=Hands[other].Count-(other==Owner?fixedCards.Count:0))return best;
        var rng=new Random(41+unseen.Count*71+Turn);
        var seats=new SimHand[3];
        seats[Turn]=new SimHand(Hands[Turn],moves);
        int[] votes=new int[options.Count];
        const int samples=10;
        for(int trial=0;trial<samples;trial++){
            for(int i=0;i<take;i++){
                int j=rng.Next(i,pool.Length),tmp=pool[i];pool[i]=pool[j];pool[j]=tmp;
            }
            var a=pool.Take(take).ToList();var b=pool.Skip(take).ToList();
            if(Owner!=Turn)(next==Owner?a:b).AddRange(fixedCards);
            seats[next]=new SimHand(a,null,WildRank);seats[other]=new SimHand(b,null,WildRank);
            for(int i=0;i<options.Count;i++){
                foreach(var h in seats)h.Reset();
                var move=options[i];int lead=Leader;Move target=Last;
                if(move!=null){seats[Turn].Remove(Pack(move.Cards),move.Cards.Length);lead=Turn;target=move;}
                for(int p=next;;p=(p+1)%3){
                    if(lead==p)target=null;
                    int following=(p+1)%3;
                    bool mate=target!=null&&p!=Owner&&lead!=Owner;
                    bool ally=p!=Owner&&following!=Owner;
                    var play=seats[p].Pick(target,mate,ally,seats[following].Count);
                    if(play==null)continue;
                    lead=p;target=play.Move;
                    seats[p].Remove(play.Code,target.Cards.Length);
                    if(seats[p].Count!=0)continue;
                    if(!Enemy(p))votes[i]++;
                    break;
                }
            }
        }
        Move choice=best;int highest=int.MinValue;
        for(int i=0;i<options.Count;i++){
            var m=options[i];
            int penalty=m==best?0:m==null?55:Math.Min(180,scores[m]-baseline)+28;
            int score=votes[i]*34-penalty;
            if(score>highest){highest=score;choice=m;}
        }
        return choice;
    }

    sealed class SimPlay {
        public Move Move;
        public long Code;
        public int Weight;
    }
    sealed class SimHand {
        readonly List<SimPlay> plays=new List<SimPlay>();
        readonly long initial;
        readonly int size;
        long current;
        public int Count;
        public SimHand(List<int> cards,List<Move> moves,int wild=-1){
            initial=Pack(cards);size=cards.Count;
            foreach(var m in moves??(wild<0?new Generator(cards,null).Moves:WildMoves(cards,null,wild,false))){
                int cost=m.High*4+(m.Explosive?105:0);
                foreach(int c in m.Cards)if(Rank(c)>10)cost+=5;
                plays.Add(new SimPlay{Move=m,Code=Pack(m.Cards),Weight=cost});
            }
        }
        public void Reset(){current=initial;Count=size;}
        public void Remove(long code,int count){current-=code;Count-=count;}
        public SimPlay Pick(Move last,bool mate,bool ally,int nextCount){
            SimPlay best=null;int min=int.MaxValue;
            foreach(var item in plays){
                Move m=item.Move;
                if(!m.Beats(last)||!Fits(current,item.Code))continue;
                if(current==item.Code)return item;
                bool block=!ally&&nextCount==1&&m.Type==Kind.Single;
                if(mate&&!block)continue;
                int cost=item.Weight-(last==null?m.Cards.Length*10:0);
                if(m.Type==Kind.Single){
                    if(block)cost+=(last==null?160:0)-m.High*12;
                    if(ally&&nextCount==1&&last==null)cost-=180;
                }
                if(m.Type==Kind.Single||m.Type==Kind.Pair){
                    int n=(int)((current>>(4*m.High))&15);
                    if(n>m.Cards.Length)cost+=n==4?90:20;
                }
                if(cost<min){min=cost;best=item;}
            }
            return best;
        }
    }
}

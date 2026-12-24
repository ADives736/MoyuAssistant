using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

// Offline puzzle builder. Search is bounded and deliberately incomplete.
// A missed solution only discards a candidate. Every accepted path is replayed.
sealed partial class Spider {
    class Node {
        public Board board;
        public int score;
        public long hash;
        public Node parent;
        public Option step;
        public Node(Board b,Node prior,Option move){
            board=b;parent=prior;step=move;
            score=b.Done.Count*850;
            // Prefer exposed cards, free columns and long suited sequences.
            // Merge symmetric columns within a round to contain the frontier.
            for(int i=0;i<10;i++){
                var p=b.Piles[i];
                int down=b.Down[i],h=down+1,len=1;
                score-=down*92;
                if(p.Count==0)score+=108;
                for(int j=0;j<p.Count;j++){
                    h=unchecked(h*53+p[j]+1);
                    if(j<=down)continue;
                    if(Joined(p[j-1],p[j]))score+=38+len++;
                    else{len=1;if(Descending(p[j-1],p[j]))score+=7;}
                }
                hash=unchecked(hash+(long)h*h);
            }
        }
    }
    static void Trim(List<Node> nodes,int width){
        nodes.Sort((a,b)=>b.score.CompareTo(a.score));
        if(nodes.Count>width)nodes.RemoveRange(width,nodes.Count-width);
    }
    List<Option> Solve(int width){
        var current=new List<Node>{new Node(State,null,null)};
        for(int deal=0;deal<=5;deal++){
            var ready=new List<Node>();
            var seen=new HashSet<long>();
            int last=int.MinValue,stalled=0;
            for(int iter=0;iter<180&&current.Count>0;iter++){
                var next=new List<Node>();
                if(current[0].score>last){last=current[0].score;stalled=0;}
                else if(++stalled>8)break;
                foreach(var node in current){
                    var b=node.board;
                    State=b;
                    if(Won){
                        var route=new List<Option>();
                        for(var n=node;n.parent!=null;n=n.parent)route.Add(n.step);
                        route.Reverse();return route;
                    }
                    if(!Empty&&deal<5)ready.Add(node);
                    for(int i=0;i<10;i++){
                        var p=b.Piles[i];
                        for(int j=p.Count-1;j>=b.Down[i];j--){
                            int c=p[j];
                            if(j+1<p.Count&&!Joined(c,p[j+1]))break;
                            bool split=j>b.Down[i]&&Joined(p[j-1],c);
                            bool used=false;
                            for(int k=0;k<10;k++){
                                if(i==k)continue;
                                var q=b.Piles[k];
                                bool blank=q.Count==0;
                                if(blank ? j==0||used : !Descending(q[q.Count-1],c))continue;
                                if(split&&(!blank||deal==5))continue;
                                if(blank)used=true;
                                State=b.Copy();
                                if(!Move(i,j,k))throw new InvalidOperationException();
                                var cand=new Node(State,node,new Option{From=i,To=k,Row=j});
                                if(seen.Add(cand.hash))next.Add(cand);
                            }
                        }
                    }
                }
                Trim(next,width);current=next;
            }
            if(deal==5||ready.Count==0)return null;
            Trim(ready,width);
            current.Clear();
            foreach(var n in ready){
                State=n.board.Copy();
                if(!Deal())throw new InvalidOperationException();
                current.Add(new Node(State,n,new Option{From=-1}));
            }
            Trim(current,width);
        }
        return null;
    }
    static byte[] Candidate(int suits,int seed){
        // Prove each route under the stricter rules so both modes can use it.
        var g=new Spider(suits,true);
        var random=new Random(seed);
        var deck=g.State.Stock;
        for(int i=0;i<104;i++)deck.Add(i%(suits*13));
        for(int i=103;i>0;i--){int j=random.Next(i+1),card=deck[i];deck[i]=deck[j];deck[j]=card;}
        for(int i=0;i<54;i++)g.Draw(i%10);
        for(int i=0;i<10;i++)g.State.Down[i]=g.State.Piles[i].Count-1;
        var sources=new HashSet<int>();
        bool suited=false;
        var start=g.State;
        foreach(var m in g.Options()){
            sources.Add(m.From);
            if(Joined(start.Piles[m.To][start.Down[m.To]],start.Piles[m.From][m.Row]))suited=true;
        }
        if(sources.Count<3||!suited)return null;
        var path=g.Solve(suits==4?10:suits==2?5:2);
        if(path==null||path.Count>240)return null;
        g.State=start.Copy();
        int moves=0;
        foreach(var m in path){
            if(m.From<0){
                if(moves<2)return null;
                if(g.State.Stock.Count==50){
                    int hidden=0;
                    foreach(int n in g.State.Down)hidden+=n;
                    if(hidden>38)return null;
                }
                if(!g.Deal())throw new InvalidOperationException();
                moves=0;
            }else{
                if(!g.Move(m.From,m.Row,m.To))throw new InvalidOperationException();
                moves++;
            }
        }
        if(!g.Won)throw new InvalidOperationException();
        using(var data=new MemoryStream())
        using(var w=new BinaryWriter(data)){
            foreach(var p in start.Piles)foreach(int c in p)w.Write((byte)c);
            foreach(int c in start.Stock)w.Write((byte)c);
            WriteRoute(w,path);
            return data.ToArray();
        }
    }
    static void Main(string[] args){
        int count=int.Parse(args[0]);
        var watch=System.Diagnostics.Stopwatch.StartNew();
        using(var w=new BinaryWriter(File.Create(args[1]))){
            w.Write(count);
            foreach(int suits in new[]{4,2,1}){
                int found=0;
                for(int seed=0;found<count;seed+=256){
                    var batch=new byte[256][];
                    Parallel.For(0,batch.Length,new ParallelOptions{MaxDegreeOfParallelism=6},
                        i=>batch[i]=Candidate(suits,seed+i));
                    foreach(var puzzle in batch){
                        if(puzzle==null)continue;
                        w.Write(puzzle);
                        if(++found==count)break;
                    }
                    Console.WriteLine("{0:F1}s  {1} suits  {2} / {3}  tried {4}",watch.Elapsed.TotalSeconds,suits,found,count,seed+256);
                    w.Flush();
                }
            }
        }
    }
}

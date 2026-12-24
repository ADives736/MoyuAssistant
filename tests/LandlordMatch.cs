using System;
using System.Diagnostics;
using D=Landlord.Difficulty;

// Standalone comparison. Force identical deals and landlord seats in both legs.
class LandlordMatch {
    static void Main(string[] args){
        int count=int.Parse(args[0]),seed=int.Parse(args[1]);
        foreach(var levels in new[]{new[]{D.Normal,D.Easy},new[]{D.Hard,D.Easy},new[]{D.Hard,D.Normal}}){
            int farmer=0,owner=0;long max=0;
            var clock=Stopwatch.StartNew();
            for(int i=0;i<count;i++)for(int side=0;side<2;side++){
                var g=new Landlord(new Random(seed+i));
                g.Bid(3);
                for(int j=0;j<180&&!g.Over;j++){
                    g.Level=levels[g.Turn==g.Owner?side:1-side];
                    long start=clock.ElapsedMilliseconds;
                    if(!g.Step())throw new Exception("illegal play");
                    max=Math.Max(max,clock.ElapsedMilliseconds-start);
                }
                if(!g.Over)throw new Exception("unfinished");
                if(g.Winner==g.Owner&&side==0)owner++;
                if(g.Winner!=g.Owner&&side==1)farmer++;
            }
            Console.WriteLine("{0} v {1} | landlord {2}/{4}, farmers {3}/{4}, total {5:P1}, elapsed {6} ms, max step {7} ms",
                levels[0],levels[1],owner,farmer,count,(owner+farmer)/(2.0*count),clock.ElapsedMilliseconds,max);
        }
    }
}

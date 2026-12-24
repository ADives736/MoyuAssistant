using System;
using System.IO;
using System.Collections.Generic;

// Run independently of WinForms. Exercise every puzzle after column/suit remapping.
sealed partial class Spider {
    static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
    static int Card(int suit,int rank){return suit*13+rank-1;}
    static Spider RuleGame(){
        var g=new Spider(2,new Random(371));
        g.State=new Board();
        return g;
    }
    static bool HasOption(List<Option> options,int from,int row,int to){
        foreach(var m in options)if(m.From==from&&m.Row==row&&m.To==to)return true;
        return false;
    }
    static void RuleChecks(){
        var g=RuleGame();
        g.State.Piles[0].AddRange(new[]{Card(0,9),Card(1,8),Card(0,7)});
        g.State.Piles[1].Add(Card(1,10));
        var before=g.State.Copy();
        Check(g.CanPick(0,0)&&g.CanPick(0,1)&&g.CanPick(0,2),"mixed descending run pick");
        Check(g.CanPlace(0,0,1),"mixed run onto matching rank");
        Check(HasOption(g.Options(0,0),0,0,1)&&HasOption(g.Options(),0,0,1),"mixed run option hint");
        Check(g.Move(0,0,1)&&g.State.Piles[0].Count==0&&
            EqualCards(g.State.Piles[1],new List<int>{Card(1,10),Card(0,9),Card(1,8),Card(0,7)}),"mixed run move");
        Check(g.Undo()&&g.State.Moves==0&&SamePosition(before,g.State),"mixed run undo");

        var empty=RuleGame();
        empty.State.Piles[0].AddRange(new[]{Card(0,9),Card(1,8),Card(0,7)});
        Check(empty.CanPlace(0,0,1)&&empty.Move(0,0,1)&&
            EqualCards(empty.State.Piles[1],new List<int>{Card(0,9),Card(1,8),Card(0,7)}),"mixed run to empty column");

        var wrong=RuleGame();
        wrong.State.Piles[0].AddRange(new[]{Card(0,9),Card(1,8)});
        wrong.State.Piles[1].Add(Card(1,9));
        Check(!wrong.CanPlace(0,0,1)&&!wrong.Move(0,0,1)&&
            !HasOption(wrong.Options(0,0),0,0,1),"wrong rank rejected");

        var hidden=RuleGame();
        hidden.State.Piles[0].AddRange(new[]{Card(0,9),Card(1,8),Card(0,7)});
        hidden.State.Down[0]=1;hidden.State.Piles[1].Add(Card(1,10));
        Check(!hidden.CanPick(0,0)&&hidden.CanPick(0,1)&&
            !hidden.CanPlace(0,0,1)&&!hidden.Move(0,0,1),"face down card rejected");

        var broken=RuleGame();
        broken.State.Piles[0].AddRange(new[]{Card(0,9),Card(1,7),Card(0,6)});
        broken.State.Piles[1].Add(Card(1,10));
        Check(!broken.CanPick(0,0)&&broken.CanPick(0,1)&&
            !broken.CanPlace(0,0,1)&&!broken.Move(0,0,1),"broken rank run rejected");

        var mixedComplete=RuleGame();
        for(int i=0;i<13;i++)mixedComplete.State.Piles[0].Add((i%2)*13+12-i);
        Check(mixedComplete.CanPick(0,0)&&mixedComplete.CanPlace(0,0,1)&&
            mixedComplete.Move(0,0,1)&&mixedComplete.State.Done.Count==0&&
            mixedComplete.State.Piles[0].Count==0&&mixedComplete.State.Piles[1].Count==13,
            "mixed complete run moves without collection");

        var suited=RuleGame();
        for(int rank=13;rank>=2;rank--)suited.State.Piles[0].Add(Card(0,rank));
        suited.State.Piles[1].Add(Card(0,1));
        Check(suited.Move(1,0,0)&&suited.State.Done.Count==1&&suited.State.Done[0]==0&&
            suited.State.Piles[0].Count==0&&suited.State.Piles[1].Count==0,"suited K to A collection");
    }
    static int Hidden(Board b){
        int n=0;foreach(int count in b.Down)n+=count;return n;
    }
    static void OpeningChecks(Spider g){
        Check(g.Verified&&g.CanRestart&&IsOpening(g.State)&&!g.CanUndo,"initial state");
        var sources=new HashSet<int>();
        bool same=false;
        var b=g.State;
        foreach(var m in g.Options()){
            sources.Add(m.From);
            if(Joined(b.Piles[m.To][b.Down[m.To]],b.Piles[m.From][m.Row]))same=true;
        }
        Check(sources.Count>=3&&same,"opening options");
        var counts=new int[13*g.Suits];
        foreach(var p in b.Piles)foreach(int c in p)counts[c]++;
        foreach(int c in b.Stock)counts[c]++;
        Check(Array.TrueForAll(counts,n=>n==8/g.Suits),"deck");
    }
    static void Main(string[] args){
        RuleChecks();
        Console.WriteLine("PASS mixed-suit movement, suited collection, options and undo");
        var rng=new Random(371);
        var file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"puzzle-test.dat");
        foreach(int suits in new[]{1,2,4}){
            int sum=0,min=999,max=0,flips=44;
            for(int i=0;i<Bank.Count;i++){
                var g=new Spider(suits,rng,i);
                var start=g.State.Copy();
                OpeningChecks(g);
                int deals=0,sinceDeal=0;
                while(!g.Won){
                    var m=g.SolutionHint();
                    Check(m!=null&&g.State.Moves<241,"missing route");
                    if(m.From<0){
                        Check(sinceDeal>=2,"forced deal");
                        if(deals==0)flips=Math.Min(flips,44-Hidden(g.State));
                        Check(g.Deal(),"illegal deal");
                        sinceDeal=0;deals++;
                    }else{
                        Check(g.Move(m.From,m.Row,m.To),"illegal move");
                        sinceDeal++;
                    }
                    if(i%32==0&&g.State.Moves==25){
                        var before=g.State;
                        g.Seconds=321;g.Save(file);g=Spider.Load(file);
                        Check(SamePosition(before,g.State)&&g.Seconds==321&&g.Verified&&g.CanUndo,"save");
                        Check(g.Undo()&&g.SolutionHint()!=null,"undo to checkpoint");
                        Check(m.From<0?g.Deal():g.Move(m.From,m.Row,m.To),"replay undo");
                    }
                }
                Check(g.State.Stock.Count==0&&deals==5&&g.SolutionHint()==null,"win");
                min=Math.Min(min,g.State.Moves);max=Math.Max(max,g.State.Moves);sum+=g.State.Moves;
                Check(g.Restart()&&g.Seconds==0&&SamePosition(start,g.State),"restart");
                OpeningChecks(g);
                Check(g.Deal()&&g.SolutionHint()==null&&g.UndosToRoute()==1&&
                    g.Undo()&&g.SolutionHint()!=null&&g.UndosToRoute()==0,"detour");
            }
            Check(flips>=6,"early reveals");
            Console.WriteLine("{0} suit(s)   {1}/{1} cleared   min early flips {2}   moves {3}-{4}   mean {5:F1}",suits,Bank.Count,flips,min,max,sum/(double)Bank.Count);
        }
        var old=new Spider(2,rng);
        var initial=old.State.Copy();
        old.Deal();
        using(var w=new BinaryWriter(File.Create(file))){
            w.Write(0x53504431);w.Write((byte)2);w.Write((long)91);w.Write(1);
            WriteBoard(w,initial);WriteBoard(w,old.State);
        }
        var saved=Load(file);
        Check(!saved.Verified&&saved.Seconds==91&&SamePosition(old.State,saved.State),"legacy save");
        saved.Save(file);saved=Load(file);
        Check(saved.Undo()&&saved.Restart()&&SamePosition(initial,saved.State)&&!saved.Verified,"legacy replay");
        var longGame=new Spider(4,rng);
        var first=longGame.State.Copy();
        for(int i=0;i<301;i++)longGame.Remember();
        longGame.Save(file);var loaded=Load(file);
        Check(loaded.history.Count==300&&loaded.Restart()&&SamePosition(first,loaded.State),"long game");
        var bytes=File.ReadAllBytes(file);
        bytes[bytes.Length-2]=0;File.WriteAllBytes(file,bytes);
        try{Load(file);throw new Exception("accepted invalid solution");}catch(InvalidDataException){}
        Console.WriteLine("PASS persistence, undo, detours, restart, legacy migration and invalid solution rejection");
    }
}

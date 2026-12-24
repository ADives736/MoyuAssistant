using System;
using System.Collections.Generic;
using System.Linq;

// Console-friendly wild-card rule checks. Run() throws on the first failure.
internal static class LandlordWildTests {
    static void Check(bool condition,string message){
        if(!condition)throw new Exception("Landlord wild: "+message);
    }
    static int Card(int rank,int suit){
        if(rank<13)return rank*4+suit;
        return rank+39;
    }
    static int[] Cards(params int[] ranks){
        var suits=new int[15];var cards=new List<int>();
        foreach(int rank in ranks){
            Check(rank>=0&&rank<15,"test card rank");
            if(rank<13){
                Check(suits[rank]<4,"test rank has at most four cards");
                cards.Add(Card(rank,suits[rank]++));
            }else cards.Add(Card(rank,0));
        }
        return cards.ToArray();
    }
    static Landlord.Move Find(List<Landlord.Move> moves,Landlord.Kind kind,int high){
        var move=moves.FirstOrDefault(m=>m.Type==kind&&m.High==high);
        Check(move!=null,"missing "+kind+" at rank "+high);
        return move;
    }
    static void CheckRanks(Landlord.Move move,params int[] expected){
        Check(move.AsRanks!=null&&move.AsRanks.Length==move.Cards.Length,"rank mapping length");
        Check(move.AsRanks.OrderBy(x=>x).SequenceEqual(expected.OrderBy(x=>x)),"rank mapping for "+move.Name);
    }
    static void CheckWildMapping(Landlord.Move move,int wild,int target){
        Check(move.AsRanks!=null&&move.AsRanks.Length==move.Cards.Length,"wild rank mapping length");
        for(int i=0;i<move.Cards.Length;i++){
            int actual=Landlord.Rank(move.Cards[i]);
            Check(move.AsRanks[i]==(actual==wild?target:actual),"wild interpretation follows physical card index");
        }
    }
    static bool HasJokerInterpretation(List<Landlord.Move> moves){
        return moves.Any(m=>m.AsRanks!=null&&m.AsRanks.Any(r=>r<0||r>12));
    }

    static void TestSequencesAndWings(){
        const int wild=8;
        // The wild  J completes 3-7 by representing the missing 5.
        var straight=Landlord.WildMoves(Cards(0,1,3,4,wild),null,wild,true);
        var run=Find(straight,Landlord.Kind.Straight,4);
        Check(run.Cards.Length==5,"straight uses every selected card");
        CheckRanks(run,0,1,2,3,4);
        CheckWildMapping(run,wild,2);

        // Two natural single wings are completed into distinct pairs by two wilds.
        var planeCards=Cards(0,0,0,1,1,1,4,6,wild,wild);
        var planeMoves=Landlord.WildMoves(planeCards,null,wild,true);
        var plane=Find(planeMoves,Landlord.Kind.PlanePairs,1);
        Check(plane.Cards.Length==planeCards.Length,"plane pairs use all selected cards");
        CheckRanks(plane,0,0,0,1,1,1,4,4,6,6);
        for(int i=0;i<plane.Cards.Length;i++){
            int actual=Landlord.Rank(plane.Cards[i]);
            if(actual==wild)Check(plane.AsRanks[i]==4||plane.AsRanks[i]==6,"plane wild is a pair wing");
            else Check(plane.AsRanks[i]==actual,"plane natural card keeps its rank");
        }
    }

    static void TestInterpretationsAndBombs(){
        const int wild=8;
        var wildSingle=Find(Landlord.WildMoves(new[]{Card(wild,0)},null,wild,true),Landlord.Kind.Single,wild);
        var wildPair=Find(Landlord.WildMoves(Cards(wild,wild),null,wild,true),Landlord.Kind.Pair,wild);
        var wildTriple=Find(Landlord.WildMoves(Cards(wild,wild,wild),null,wild,true),Landlord.Kind.Triple,wild);
        CheckRanks(wildSingle,wild);
        CheckRanks(wildPair,wild,wild);
        CheckRanks(wildTriple,wild,wild,wild);

        // The same four physical cards can be a soft bomb or a three-with-single.
        var four=Cards(0,0,0,wild);
        var interpretations=Landlord.WildMoves(four,null,wild,true);
        var soft=Find(interpretations,Landlord.Kind.Bomb,0);
        var threeOne=Find(interpretations,Landlord.Kind.ThreeOne,0);
        Check(soft.Cards.OrderBy(x=>x).SequenceEqual(threeOne.Cards.OrderBy(x=>x)),"same entities retain both interpretations");
        Check(soft.BombPower==1&&threeOne.BombPower==0,"soft and non-bomb power");
        CheckWildMapping(soft,wild,0);

        var hardCards=Cards(0,0,0,0);
        var hard=Find(Landlord.WildMoves(hardCards,null,wild,true),Landlord.Kind.Bomb,0);
        Check(hard.BombPower==2,"hard bomb power");
        var highHard=Find(Landlord.WildMoves(Cards(12,12,12,12),null,wild,true),Landlord.Kind.Bomb,12);
        Check(highHard.BombPower==2&&highHard.Beats(hard),"hard bombs compare by rank");

        var highSoftCards=Cards(12,12,12,wild);
        var highSoft=Find(Landlord.WildMoves(highSoftCards,null,wild,true),Landlord.Kind.Bomb,12);
        Check(highSoft.BombPower==1,"high soft bomb power");
        Check(hard.Beats(highSoft),"hard bomb outranks a higher soft bomb");
        Check(soft.Beats(Find(Landlord.WildMoves(Cards(0,0),null,wild,true),Landlord.Kind.Pair,0)),"bomb beats a pair");

        var pureCards=Cards(wild,wild,wild,wild);
        var pure=Find(Landlord.WildMoves(pureCards,null,wild,true),Landlord.Kind.Bomb,wild);
        Check(pure.BombPower==3,"pure wild bomb power");
        Check(pure.Beats(hard),"pure wild bomb outranks a hard bomb");

        var smallJoker=Find(Landlord.WildMoves(new[]{Card(13,0)},null,wild,true),Landlord.Kind.Single,13);
        var bigJoker=Find(Landlord.WildMoves(new[]{Card(14,0)},null,wild,true),Landlord.Kind.Single,14);
        Check(smallJoker.High==13&&bigJoker.High==14,"both jokers keep their ranks");
        var rocket=Find(Landlord.WildMoves(Cards(13,14),null,wild,true),Landlord.Kind.Rocket,14);
        Check(rocket.Beats(pure)&&rocket.Beats(hard),"rocket is the highest play");
        Check(Landlord.WildMoves(new[]{Card(13,0),Card(wild,0)},null,wild,true).Count==0,
            "wild cannot replace a joker");

        // A wild can represent rank 2, while every generated substitution stays 3..2.
        var twos=Landlord.WildMoves(Cards(12,wild),null,wild,true);
        var pairOfTwos=Find(twos,Landlord.Kind.Pair,12);
        CheckWildMapping(pairOfTwos,wild,12);
        Check(!HasJokerInterpretation(twos),"wild substitutions never create a joker rank");
    }

    static void TestExactSelectionAndSubmission(){
        var game=new Landlord(new Random(671),Landlord.Difficulty.Normal,true);
        Check(game.WildRank>=0&&game.WildRank<=12,"public wild rank is a 3..2 rank");
        game.Turn=0;
        Check(game.Bid(3),"start wild game");
        int wild=game.WildRank;
        var hand=game.Hands[game.Turn];
        int wildCard=hand.First(c=>Landlord.Rank(c)==wild);
        var naturalRanks=hand.Where(c=>c<52&&Landlord.Rank(c)!=wild).Select(Landlord.Rank).Distinct().Take(2).ToArray();
        Check(naturalRanks.Length==2,"owner has two natural ranks for interpretation check");
        int firstRank=naturalRanks[0],secondRank=naturalRanks[1];
        int first=hand.First(c=>Landlord.Rank(c)==firstRank);
        int second=hand.First(c=>Landlord.Rank(c)==secondRank);
        var selection=new[]{first,second,wildCard};
        Check(Landlord.WildMoves(new[]{wildCard,wildCard},null,wild,false).Count==0,"duplicate physical selection is invalid");
        Check(Landlord.WildMoves(new[]{54},null,wild,false).Count==0,"out-of-deck selection is invalid");

        var flexible=Landlord.WildMoves(selection,null,wild,false).Where(m=>m.Type==Landlord.Kind.Pair).ToList();
        var firstPair=Find(flexible,Landlord.Kind.Pair,firstRank);
        var secondPair=Find(flexible,Landlord.Kind.Pair,secondRank);
        Check(firstPair.Cards.Contains(wildCard)&&secondPair.Cards.Contains(wildCard),"one wild offers multiple pair interpretations");
        Check(Landlord.WildMoves(selection,null,wild,true).Count==0,"exact mode requires all selected cards to form one play");
        CheckRanks(secondPair,secondRank,secondRank);

        int absent=Enumerable.Range(0,52).First(c=>!hand.Contains(c)&&Landlord.Rank(c)!=wild);
        var invalid=Landlord.WildMoves(new[]{absent,wildCard},null,wild,true).FirstOrDefault();
        int turn=game.Turn,handCount=hand.Count;
        Check(invalid!=null&&!game.PlayMove(invalid),"cannot submit a card outside the acting hand");
        Check(game.Turn==turn&&hand.Count==handCount&&game.Last==null,"rejected play leaves game state intact");

        int remainingBefore=game.RemainingRanks().Sum();
        Check(game.PlayMove(secondPair),"submit chosen wild interpretation");
        Check(game.Last!=null&&game.Last.High==secondRank&&game.Last.Type==Landlord.Kind.Pair,"submitted interpretation is preserved");
        CheckRanks(game.Last,secondRank,secondRank);
        Check(hand.Count==handCount-2&&!hand.Contains(second)&&!hand.Contains(wildCard),"played entities are removed from hand");
        Check(game.RemainingRanks().Sum()==remainingBefore,"remaining-rank count tracks played entities");
    }

    static void TestScoreAndAi(){
        var scored=new Landlord(new Random(913),Landlord.Difficulty.Hard,true);
        Check(scored.Bid(3),"start scoring round");
        int owner=scored.Owner,wild=scored.WildRank;
        scored.Hands[owner].Clear();
        scored.Hands[owner].AddRange(Cards(wild,wild,wild,wild));
        scored.Turn=owner;scored.Price=2;scored.Multiplier=1;
        var pure=Find(Landlord.WildMoves(scored.Hands[owner],null,wild,true),Landlord.Kind.Bomb,wild);
        Check(scored.PlayMove(pure)&&scored.Over&&scored.Winner==owner,"pure wild bomb can finish the round");
        Check(scored.Multiplier==4&&scored.Points(owner)==16,"bomb and spring multipliers reach settlement");
        Check(scored.Points(0)+scored.Points(1)+scored.Points(2)==0,"settlement remains zero-sum");

        for(int level=0;level<3;level++)for(int gameNo=0;gameNo<3;gameNo++){
            var game=new Landlord(new Random(1200+level*20+gameNo),(Landlord.Difficulty)level,true);
            int steps=0;
            while(!game.Over&&steps<200){
                Check(game.Step(),"wild AI step succeeds at difficulty "+level);
                steps++;
            }
            Check(game.Over&&steps<200&&game.Hands[game.Winner].Count==0,
                "wild AI round completes at difficulty "+level);
            Check(game.Points(0)+game.Points(1)+game.Points(2)==0,"AI settlement is zero-sum");
        }
    }

    public static void Run(){
        TestSequencesAndWings();
        TestInterpretationsAndBombs();
        TestExactSelectionAndSubmission();
        TestScoreAndAi();
    }
}

using System;
using System.Collections.Generic;
using System.Threading;

partial class XiangqiWindow {
    int originalFace;
    void CheckKnowledge(){
        int[] expected={2,2,3,3,4,4,5,5,6,6,7,7,7,7,7};
        var rng=new Random(890);
        for(int n=0;n<12;n++){
            var match=new XiangqiMatch(rng);
            Verify(match.Jieqi&&match.Legal.Count==44&&Array.FindAll(match.Board,XiangqiRules.Covered).Length==30,"covered start");
            Verify(match.Play(new XiangqiMove(70,7))&&match.Play(new XiangqiMove(19,82)),"two cannon captures");
            foreach(var step in match.Steps){
                bool red=step.Revealed>0;
                Verify(XiangqiRules.Covered(step.Taken)&&match.Board[step.Move.To]==step.Revealed,"reveal on arrival");
                int captured=match.CaptureFor(step,red);
                Verify(!XiangqiRules.Covered(captured)&&captured*step.Revealed<0,"captor sees face");
                Verify(match.CaptureFor(step,!red)==step.Taken,"other side sees only back");
                Verify(match.Pool(!red,red).Length==13&&match.Pool(!red,!red).Length==14,"private pools");
            }
            var opening=match.Steps[0];
            int taken=match.CaptureFor(opening,true);
            match.UndoTurn(true);
            Verify(match.Board[70]==16&&match.Board[7]==-14&&match.Pool(false,true).Length==15,"restore covered pieces");
            Verify(match.Play(opening.Move)&&match.Board[7]==opening.Revealed&&match.CaptureFor(match.Steps[0],true)==taken,"stable hidden deal");
            for(int ply=0;ply<100&&!match.Over;ply++){
                foreach(bool red in new[]{false,true}){
                    int remaining=Array.FindAll(match.Board,p=>XiangqiRules.Covered(p)&&(p>0)==red).Length;
                    var pieces=new List<int>(match.Pool(red,!red));
                    Verify(pieces.Count==remaining,"unrevealed count");
                    foreach(var s in match.Steps){
                        if(s.Revealed!=0&&(s.Revealed>0)==red)pieces.Add(Math.Abs(s.Revealed));
                        if(XiangqiRules.Covered(s.Taken)&&(s.Taken>0)==red)pieces.Add(Math.Abs(match.CaptureFor(s,!red)));
                    }
                    pieces.Sort();
                    Verify(string.Join(",",pieces)==string.Join(",",expected),"preserve full stock");
                }
                XiangqiMove m=match.Legal[rng.Next(match.Legal.Count)];
                if(n==0&&ply%25==0){
                    bool red=match.Red;
                    m=JieqiAI.Choose(match.Board,red,match.Pool(true,red),match.Pool(false,red),0,CancellationToken.None);
                }
                Verify(match.Play(m)&&!XiangqiRules.InCheck(match.Board,!match.Red,true),"legal simulated turn");
            }
        }
    }
    public void TestDeal(){
        CheckKnowledge();
        Tap(New);Tap(CoveredMode);Tap(PlayRed);Tap(Easy);SaveShot("jieqi-options");Tap(Start);
        Verify(game.Jieqi&&MyTurn&&game.Board[4]==-1&&game.Board[85]==1,"jieqi mode");
        SaveShot("jieqi-start");
        Tap(Hint);WaitTurn();
        Verify(advice.HasValue&&game.Allows(advice.Value.From,advice.Value.To),"jieqi hint");
        if(selected==70)Tap(70);
        Tap(70);Verify(selected==70&&game.Allows(70,7),"covered cannon");SaveShot("jieqi-selected");
        Tap(7);originalFace=game.Board[7];
        Verify(Revealing&&game.Steps[0].Name=="炮二进七"&&originalFace>=2&&originalFace<=7,"jieqi motion and notation");
    }
    public void TestReveal(){
        WaitTurn();Verify(game.Jieqi&&MyTurn&&game.Steps.Count==2,"jieqi reply");
        SaveShot("jieqi-reply");
        var step=game.Steps[0];
        Verify(!MoveDetail(step).Contains("吃暗"),"private capture in notation");
        playerRed=false;Verify(MoveDetail(step).Contains("吃暗"),"hide captured face from opponent");playerRed=true;
        Tap(Undo);Verify(game.Steps.Count==0&&game.Board[70]==16&&game.Board[7]==-14,"jieqi undo");
        Tap(70);Tap(7);Verify(game.Board[7]==originalFace,"jieqi replay");
        Tap(Undo);Tap(New);Tap(PlayBlack);Tap(Start);WaitTurn();
        Verify(!playerRed&&game.Jieqi&&MyTurn&&game.Steps.Count==1,"jieqi black");
        Tap(New);Tap(Classic);Tap(PlayRed);Tap(Start);
        Verify(!game.Jieqi&&game.Board[70]==6&&game.Legal.Count==44,"back to classic");
    }
}

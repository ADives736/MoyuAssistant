using System;
using System.Collections.Generic;

sealed class XiangqiMatch {
    public sealed class Step {
        public XiangqiMove Move;
        public int Taken,Revealed;
        public string Name;
        public int[] Before;
    }
    public readonly List<Step> Steps=new List<Step>();
    public readonly int[] Board;
    // Board holds only what both players see. A covered piece never moves
    // without turning over, so its original square always identifies its face.
    readonly int[] faces;
    public bool Jieqi {get{return faces!=null;}}
    public List<XiangqiMove> Legal {get;private set;}
    public bool Red {get;private set;}
    public bool Check {get;private set;}
    public string Result {get;private set;}
    public bool Over {get{return Result!=null;}}
    public XiangqiMatch():this(XiangqiRules.Initial(),true){}
    public XiangqiMatch(Random rng){
        Board=XiangqiRules.Initial();Red=true;
        faces=new int[90];
        foreach(int side in new[]{1,-1}){
            var bag=Stock();
            for(int i=0;i<90;i++){
                if(Board[i]*side<=1)continue;
                int pick=rng.Next(bag.Count);
                faces[i]=side*bag[pick];bag.RemoveAt(pick);
                Board[i]+=side*10;
            }
        }
        Inspect();
    }
    static List<int> Stock(){return new List<int>{2,2,3,3,4,4,5,5,6,6,7,7,7,7,7};}
    public int CaptureFor(Step step,bool viewerRed){
        if(!XiangqiRules.Covered(step.Taken))return step.Taken;
        return (step.Taken<0)==viewerRed?faces[step.Move.To]:step.Taken;
    }
    public int[] Pool(bool forRed,bool viewerRed){
        var bag=Stock();
        foreach(var step in Steps){
            if(step.Revealed!=0&&(step.Revealed>0)==forRed)
                bag.Remove(Math.Abs(step.Revealed));
            // A captured face-down piece is known only to the captor.
            if(XiangqiRules.Covered(step.Taken)&&(step.Taken>0)==forRed&&viewerRed!=forRed)
                bag.Remove(Math.Abs(CaptureFor(step,viewerRed)));
        }
        return bag.ToArray();
    }
    public XiangqiMatch(int[] position,bool red){
        Board=(int[])position.Clone();Red=red;Inspect();
    }
    void Inspect(){
        Legal=XiangqiRules.Legal(Board,Red,Jieqi);
        Check=XiangqiRules.InCheck(Board,Red,Jieqi);
        Result=null;
        if(Legal.Count==0){
            Result=(Red?"黑方胜":"红方胜")+(Check?" · 将死":" · 困毙");
            return;
        }
        // Only positions with the same side to move can repeat, and never across a capture.
        int seen=1;
        for(int i=Steps.Count-1;i>=0&&Steps[i].Taken==0;i--){
            if(Steps.Count-i>=120){Result="和棋 · 60 回合未吃子";return;}
            if((Steps.Count-i)%2!=0)continue;
            int[] before=Steps[i].Before;
            int j=0;while(j<90&&before[j]==Board[j])j++;
            if(j==90&&++seen==3){Result="和棋 · 三次重复";return;}
        }
    }
    public bool Allows(int from,int to){
        return !Over&&Legal.Exists(m=>m.From==from&&m.To==to);
    }
    public bool Play(XiangqiMove move){
        if(!Allows(move.From,move.To))return false;
        var step=new Step{Move=move,Name=Notation(move),Before=(int[])Board.Clone()};
        step.Taken=XiangqiRules.Apply(Board,move);
        if(XiangqiRules.Covered(Board[move.To])){
            step.Revealed=faces[move.From];Board[move.To]=step.Revealed;
        }
        Steps.Add(step);Red=!Red;Inspect();return true;
    }
    public void UndoTurn(bool playerRed){
        // Roll back to the position before the player's most recent move.
        if(Steps.Count<=(playerRed?0:1))return;
        do{
            var step=Steps[Steps.Count-1];Steps.RemoveAt(Steps.Count-1);
            Array.Copy(step.Before,Board,Board.Length);Red=!Red;
        }while(Red!=playerRed);
        Inspect();
    }
    public static string Glyph(int piece){
        return (piece>0?" 帅仕相马车炮兵":" 将士象马车炮卒")[XiangqiRules.Role(piece)].ToString();
    }
    static string Number(int n,bool red){return red?"一二三四五六七八九"[n-1].ToString():n.ToString();}
    public static string FileName(int x,bool red){return Number(red?9-x:x+1,red);}
    public string Notation(XiangqiMove move){
        int from=move.From,to=move.To,piece=Board[from],kind=XiangqiRules.Role(piece);
        int x=from%9,dx=to%9,dy=to/9-from/9;
        string name=Glyph(piece)+FileName(x,Red);
        if(kind>=4){
            int n=0,ahead=0;
            for(int i=x;i<90;i+=9)if(Board[i]==piece){
                n++;if(Red?i<from:i>from)ahead++;
            }
            if(n>1)name=(ahead==0?"前":ahead==n-1?"后":n==3?"中":Number(ahead+1,Red))+Glyph(piece);
        }
        string action=dy==0?"平":(dy<0)==Red?"进":"退";
        return name+action+(x==dx?Number(Math.Abs(dy),Red):FileName(dx,Red));
    }
}

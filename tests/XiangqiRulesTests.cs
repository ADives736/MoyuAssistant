using System;
using System.Collections.Generic;
using System.Threading;

public static class XiangqiRulesTests {
    static int At(int x,int y){return y*9+x;}
    static void Need(bool ok,string name){if(!ok)throw new Exception("Xiangqi "+name);}
    static int[] Board(){
        var b=new int[90];
        b[At(4,9)]=1;
        b[At(3,0)]=-1;
        return b;
    }
    static bool Has(List<XiangqiMove> moves,int fx,int fy,int tx,int ty){
        int from=At(fx,fy),to=At(tx,ty);
        for(int i=0;i<moves.Count;i++)if(moves[i].From==from&&moves[i].To==to)return true;
        return false;
    }
    static void NeedMove(List<XiangqiMove> moves,int fx,int fy,int tx,int ty,string name){
        Need(Has(moves,fx,fy,tx,ty),name);
    }
    static void NeedNoMove(List<XiangqiMove> moves,int fx,int fy,int tx,int ty,string name){
        Need(!Has(moves,fx,fy,tx,ty),name);
    }
    static void Put(int[] b,int x,int y,int piece){b[At(x,y)]=piece;}
    static void InitialAndDepth(){
        int[] b=XiangqiRules.Initial();
        Need(b!=null&&b.Length==90,"initial board length");
        int[] back={5,4,3,2,1,2,3,4,5};
        for(int x=0;x<9;x++){
            Need(b[At(x,0)]==-back[x]&&b[At(x,9)]==back[x],"initial back rank "+x);
            Need(b[At(x,3)]==(x%2==0?-7:0),"initial black soldiers "+x);
            Need(b[At(x,6)]==(x%2==0?7:0),"initial red soldiers "+x);
            Need(b[At(x,2)]==((x==1||x==7)?-6:0),"initial black cannons "+x);
            Need(b[At(x,7)]==((x==1||x==7)?6:0),"initial red cannons "+x);
        }
        List<XiangqiMove> moves=XiangqiRules.Legal(b,true);
        Need(moves.Count==44,"opening move count");
        int depth2=0;
        for(int i=0;i<moves.Count;i++){
            int captured=XiangqiRules.Apply(b,moves[i]);
            depth2+=XiangqiRules.Legal(b,false).Count;
            XiangqiRules.Undo(b,moves[i],captured);
        }
        Need(depth2==1920,"opening depth two count");
    }
    static void Soldiers(){
        int[] b=Board();
        Put(b,4,5,7);
        List<XiangqiMove> red=XiangqiRules.Legal(b,true);
        NeedMove(red,4,5,4,4,"red soldier forward");
        NeedNoMove(red,4,5,3,5,"red soldier sideways before river");
        int c=XiangqiRules.Apply(b,new XiangqiMove(At(4,5),At(4,4)));
        Need(c==0,"red soldier move capture");
        red=XiangqiRules.Legal(b,true);
        NeedMove(red,4,4,3,4,"red soldier sideways after river");
        NeedNoMove(red,4,4,4,5,"red soldier backward");

        b=Board();
        Put(b,4,4,-7);
        List<XiangqiMove> black=XiangqiRules.Legal(b,false);
        NeedMove(black,4,4,4,5,"black soldier forward");
        NeedNoMove(black,4,4,3,4,"black soldier sideways before river");
        c=XiangqiRules.Apply(b,new XiangqiMove(At(4,4),At(4,5)));
        Need(c==0,"black soldier move capture");
        black=XiangqiRules.Legal(b,false);
        NeedMove(black,4,5,3,5,"black soldier sideways after river");
        NeedNoMove(black,4,5,4,4,"black soldier backward");
    }
    static void HorseAndElephant(){
        int[] b=Board();
        Put(b,4,5,4);
        List<XiangqiMove> moves=XiangqiRules.Legal(b,true);
        NeedMove(moves,4,5,3,3,"horse open leg");
        Put(b,4,4,7);
        moves=XiangqiRules.Legal(b,true);
        NeedNoMove(moves,4,5,3,3,"horse blocked leg");

        b=Board();
        Put(b,2,7,3);
        Put(b,3,6,7);
        moves=XiangqiRules.Legal(b,true);
        NeedMove(moves,2,7,0,5,"elephant open eye");
        NeedNoMove(moves,2,7,4,5,"elephant blocked eye");
        Put(b,3,6,0);
        moves=XiangqiRules.Legal(b,true);
        NeedMove(moves,2,7,4,5,"elephant eye cleared");
        Put(b,4,5,3);
        moves=XiangqiRules.Legal(b,true);
        NeedNoMove(moves,4,5,2,3,"red elephant cannot cross river");
    }
    static void Cannon(){
        int[] b=Board();
        Put(b,0,5,6);
        Put(b,0,4,7);
        Put(b,0,2,-7);
        Put(b,0,1,-5);
        List<XiangqiMove> moves=XiangqiRules.Legal(b,true);
        NeedMove(moves,0,5,0,2,"cannon capture across one screen");
        NeedNoMove(moves,0,5,0,3,"cannon quiet move beyond screen");
        NeedNoMove(moves,0,5,0,1,"cannon cannot capture through two screens");
        Put(b,0,4,0);
        moves=XiangqiRules.Legal(b,true);
        NeedMove(moves,0,5,0,3,"cannon quiet move without screen");
    }
    static void PalaceAndFacingGenerals(){
        int[] b=Board();
        Put(b,4,8,2);
        List<XiangqiMove> moves=XiangqiRules.Legal(b,true);
        NeedMove(moves,4,8,5,7,"red advisor in palace");
        NeedNoMove(moves,4,8,2,6,"red advisor outside palace");
        NeedMove(moves,4,9,5,9,"red general in palace");
        NeedNoMove(moves,4,9,3,9,"red general cannot face black general");
        NeedNoMove(moves,4,9,3,8,"general moves orthogonally");
        b=Board();
        Put(b,4,9,0);Put(b,4,7,1);
        moves=XiangqiRules.Legal(b,true);
        NeedNoMove(moves,4,7,4,6,"red general outside palace");

        b=Board();
        Put(b,5,2,-2);
        moves=XiangqiRules.Legal(b,false);
        NeedMove(moves,5,2,4,1,"black advisor in palace");
        NeedNoMove(moves,5,2,6,3,"black advisor outside palace");

        b=new int[90];
        Put(b,4,9,1);Put(b,4,0,-1);
        Need(XiangqiRules.InCheck(b,true),"facing generals check red");
        Need(XiangqiRules.InCheck(b,false),"facing generals check black");
        moves=XiangqiRules.Legal(b,true);
        Need(moves.Count>0,"facing generals can evade");
        for(int i=0;i<moves.Count;i++){
            int captured=XiangqiRules.Apply(b,moves[i]);
            Need(!XiangqiRules.InCheck(b,true),"facing generals legal evasion");
            XiangqiRules.Undo(b,moves[i],captured);
        }
    }
    static void SelfCheckMateAndStalemate(){
        int[] b=Board();
        Put(b,4,0,-5);
        Put(b,4,6,5);
        Need(!XiangqiRules.InCheck(b,true),"self-check setup safe");
        List<XiangqiMove> moves=XiangqiRules.Legal(b,true);
        NeedNoMove(moves,4,6,3,6,"cannot expose own general");

        b=new int[90];
        Put(b,4,9,1);Put(b,3,0,-1);
        Put(b,4,0,-5);Put(b,3,1,-5);Put(b,5,1,-5);
        Need(XiangqiRules.InCheck(b,true),"checkmate setup in check");
        Need(XiangqiRules.Legal(b,true).Count==0,"checkmate has no legal moves");

        b=new int[90];
        Put(b,4,9,1);Put(b,4,0,-1);Put(b,4,5,-7);
        Put(b,3,1,-5);Put(b,5,8,-5);Put(b,5,6,-4);
        Need(!XiangqiRules.InCheck(b,true),"stalemate setup not in check");
        Need(XiangqiRules.Legal(b,true).Count==0,"stalemate has no legal moves");
    }
    static void UndoAndAi(){
        int[] b=Board();
        Put(b,0,5,5);Put(b,0,4,-7);
        int[] before=(int[])b.Clone();
        XiangqiMove capture=new XiangqiMove(At(0,5),At(0,4));
        int taken=XiangqiRules.Apply(b,capture);
        Need(taken==-7,"apply reports captured piece");
        XiangqiRules.Undo(b,capture,taken);
        for(int i=0;i<90;i++)Need(b[i]==before[i],"undo restores board "+i);

        b=XiangqiRules.Initial();
        before=(int[])b.Clone();
        List<XiangqiMove> legal=XiangqiRules.Legal(b,true);
        XiangqiMove chosen=XiangqiAI.Choose(b,true,0,CancellationToken.None);
        Need(Has(legal,chosen.From%9,chosen.From/9,chosen.To%9,chosen.To/9),"AI chooses legal move");
        for(int i=0;i<90;i++)Need(b[i]==before[i],"AI preserves input "+i);
    }
    public static void Run(){
        InitialAndDepth();
        Soldiers();
        HorseAndElephant();
        Cannon();
        PalaceAndFacingGenerals();
        SelfCheckMateAndStalemate();
        UndoAndAi();
    }
}

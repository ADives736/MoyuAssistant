using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
partial class Launcher {
    void TestSpider(){
        OpenFolder();
        Run(Hit(new Point(195*Width/W,234*Height/H)));
        Require(inGame&&activeGame==spider&&spider.Visible&&(pinball==null||!pinball.Visible),"spider launch");
        spider.TestRules();
        ToggleDesktop();Require(!spider.Visible,"hide spider");
        ToggleDesktop();Require(spider.Visible,"restore spider");
        spider.Close();Require(folderOpen&&Visible&&!inGame,"return to games");
        RunFolder(GameKey);Require(pinball.Visible&&!spider.Visible,"switch to pinball");ReturnToFolder();
        RunFolder(GameKey+1);Require(spider.HasMoves&&spider.Visible,"preserve spider");
        ReturnToFolder();RunFolder(FolderBack);
        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"spider.log"),"PASS mixed-suit drag, click, double-click, undo and reload, same-suit collection, opening and stock animation, skip, hide, duplicate input, mid-deal save and undo, 104 cards, three difficulties, five deals, empty column, verified hints, deal hint, same-deal restart, auto-turn, win, persistence, rule selection and cancellation, original rules and restart, and window switching");
    }
}
partial class SpiderWindow {
    public bool HasMoves {get{return game.State.Moves>0;}}
    void Snapshot(string name){
        using(var image=new Bitmap(ClientSize.Width,ClientSize.Height)){
            using(var g=Graphics.FromImage(image))Render(g);
            image.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,name+".png"));
        }
    }
    MouseEventArgs MouseAt(int x,int y){
        return new MouseEventArgs(MouseButtons.Left,1,(int)Math.Round(x*ScaleFit+Offset.X),(int)Math.Round(y*ScaleFit+Offset.Y),0);
    }
    void Tap(int x,int y){var p=MouseAt(x,y);OnMouseDown(p);OnMouseUp(p);}
    static void Test(bool ok,string reason){if(!ok)throw new Exception("Spider "+reason);}
    void CaptureDeal(string name){
        if(Environment.GetEnvironmentVariable("MOYU_DEAL_PREVIEW")!="1")return;
        int end=Duration;
        for(int ms=0;ms<end;ms+=40){
            AdvanceDeal(ms);
            Snapshot(name+(ms/40).ToString("D3"));
        }
    }
    int renderedFrames;
    void TestPlayback(){
        renderedFrames=0;
        string action=opening?"opening":"row";
        if(opening)File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"spider-timing.log"),"");
        var time=System.Diagnostics.Stopwatch.StartNew();
        while(Dealing&&time.ElapsedMilliseconds<5000){
            Update();
            Application.DoEvents();
            System.Threading.Thread.Sleep(2);
        }
        File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"spider-timing.log"),
            action+": "+time.ElapsedMilliseconds+" ms, "+renderedFrames+" frames"+Environment.NewLine);
        Test(!Dealing&&renderedFrames>=6&&!dealTimer.Enabled,
            "WinForms realtime animation: "+action+", "+time.ElapsedMilliseconds+" ms, "+renderedFrames+" frames");
    }
    public void TestRules(){
        Test(Dealing&&opening&&DealCount==54,"opening state");
        AdvanceDeal(845);Snapshot("spider-opening");
        Test(landed==25,"opening stagger");
        AdvanceDeal(Duration);Test(!Dealing&&dealLayer==null,"opening finished");
        Snapshot("spider");
        for(int i=0;i<3;i++){
            Tap(755,666);Test(dialog==Dialog.Start,"difficulty popup");
            if(i==0)Snapshot("spider-levels");
            Tap(401+i*148,350);
            Test(game.Suits==levels[i],"suit choice");
            Test(Dealing&&opening,"animated restart");
            if(i==2)CaptureDeal("opening");
            if(i==0)Tap(520,490);
            else if(i==1){var msg=new Message();ProcessCmdKey(ref msg,Keys.Escape);}
            else AdvanceDeal(Duration);
            Test(!Dealing&&!game.CanUndo&&game.State.Stock.Count==50,"finish or skip opening");
            var s=game.State;
            int[] counts=new int[game.Suits*13];
            for(int c=0;c<10;c++){
                Test(s.Piles[c].Count==(c<4?6:5)&&s.Down[c]==s.Piles[c].Count-1,"opening layout");
                foreach(int card in s.Piles[c])counts[card]++;
            }
            foreach(int card in s.Stock)counts[card]++;
            Test(!Array.Exists(counts,n=>n!=8/game.Suits),"deck counts");
            for(int j=0;j<5;j++)Test(game.Deal(),"stock row");
            Test(!game.Deal()&&game.State.Moves==5,"stock empty");
            for(int j=0;j<5;j++)Test(game.Undo(),"undo row");
            Test(game.State.Stock.Count==50&&!game.CanUndo,"stock restored");
        }
        Tap(944,656);Test(game.State.Moves==1,"stock click");
        Test(Dealing&&!opening&&DealCount==10,"stock animation");
        Tap(944,656);Act(Deal);
        Test(Dealing&&game.State.Stock.Count==40&&game.State.Moves==1,"no duplicate deal");
        CaptureDeal("row");AdvanceDeal(Duration);
        Snapshot("spider-four");
        Tap(453,666);Test(game.State.Moves==0,"undo button");
        Act(Deal);AdvanceDeal(490);Snapshot("spider-flight");
        Test(landed==2&&Spider.Load(path).State.Stock.Count==40,"mid-flight save");
        ResetDealLayer();Snapshot("spider-repaint");
        Test(landed==2,"rebuild animation after resize");
        Act(Undo);Test(!Dealing&&game.State.Stock.Count==50,"undo during deal");
        Act(Deal);Conceal();Reveal();
        Test(!Dealing&&game.State.Stock.Count==40,"hidden deal settled once");
        TestVerifiedRoute();
        Start(2);TestPlayback();Act(Deal);TestPlayback();Test(game.State.Stock.Count==40,"real-time deal");
        Start(1);AdvanceDeal(Duration);if(game.Options().Count==0)game.Deal();
        Tap(548,666);Test(selected>=0&&hintTo>=0,"hint");
        int from=selected,dest=hintTo,at=row,prior=game.State.Moves;
        Tap(X(dest)+25,Y(dest,game.State.Piles[dest].Count-1)+35);
        Test(game.State.Moves==prior+1,"click destination");Act(Undo);
        var a=MouseAt(X(from)+30,Y(from,at)+10);
        var b=MouseAt(X(dest)+30,Y(dest,game.State.Piles[dest].Count-1)+30);
        OnMouseDown(a);OnMouseMove(b);Test(dragging,"drag begins");OnMouseUp(b);
        Test(game.State.Moves==prior+1,"drag move");
        var restored=Spider.Load(path);
        Test(restored.State.Moves==game.State.Moves&&restored.Undo()&&restored.State.Moves==prior,"saved history");
        TestMixedRun();
        var live=game;game=new Spider(1,random);game.State=new Spider.Board();
        for(int i=0;i<7;i++)game.State.Done.Add(0);
        for(int i=12;i>=1;i--)game.State.Piles[1].Add(i);
        game.State.Piles[0].Add(0);selected=row=0;TryMove(1);
        Test(game.Won&&dialog==Dialog.Win&&game.Score==1299,"win");
        Snapshot("spider-win");SetDialog(Dialog.None);
        game=live;Save();
        var check=new Spider(2,random);check.State=new Spider.Board();
        check.State.Piles[0].AddRange(new[]{2,5,4,3});check.State.Down[0]=1;
        Test(check.Move(0,1,3)&&check.State.Down[0]==0,"auto reveal");
        Test(check.Undo()&&check.State.Down[0]==1,"undo reveal");
        Test(check.Move(0,1,3)&&check.Move(3,0,5),"same suit run");
        TestRuleModes();
    }
    static Spider.Board MixedRunBoard(){
        var board=new Spider.Board();
        // Keep all 104 cards so the regular save validator also tests this move.
        var rest=new System.Collections.Generic.List<int>();
        for(int i=0;i<104;i++)rest.Add(i%52);
        foreach(int c in new[]{8,20,32}){board.Piles[0].Add(c);rest.Remove(c);}
        board.Piles[1].Add(48);rest.Remove(48);
        rest.Remove(46);
        board.Stock.AddRange(rest.GetRange(0,50));
        for(int i=50;i<rest.Count;i++)board.Piles[2+i%8].Add(rest[i]);
        board.Piles[2].Add(46);
        return board;
    }
    void TestMixedRun(){
        var live=game;
        var board=MixedRunBoard();
        game=new Spider(4,random){State=board};
        ResetSelection();
        var source=MouseAt(X(0)+22,TopY+10);
        var dest=MouseAt(X(1)+28,TopY+37);
        OnMouseDown(source);OnMouseMove(dest);
        Test(dragging&&selected==0&&row==0&&game.CanPlace(0,0,1),"pick all three mixed cards");
        OnMouseUp(dest);
        Test(board.Piles[0].Count==0&&board.Piles[1].Count==4&&game.CanPick(1,0)&&!game.Deal(),"mixed drop and empty-column rule");
        Snapshot("spider-mixed");
        var saved=Spider.Load(path);
        Test(saved.CanPick(1,0)&&saved.Undo()&&saved.CanPick(0,0),"mixed run reload and undo");
        Act(Undo);
        Tap(X(0)+22,TopY+10);Tap(X(1)+28,TopY+37);
        Test(game.State.Piles[1].Count==4,"click mixed run");
        Act(Undo);
        var twice=new MouseEventArgs(MouseButtons.Left,2,source.X,source.Y,0);
        OnMouseDown(twice);OnMouseUp(twice);
        Test(game.State.Moves==1&&game.State.Piles[0].Count==0,"double-click mixed run");
        game=live;ResetSelection();Save();
    }
    void TapChoice(int id){
        var button=Choice(id);
        Tap(button.X+button.Width/2,button.Y+button.Height/2);
    }
    void TestRuleModes(){
        var live=game;
        var position=game.State;
        Tap(755,666);
        Test(dialog==Dialog.Start&&!nextOriginal,"simple mode initially selected");
        TapChoice(OriginalChoice);
        Test(nextOriginal&&game==live&&game.State==position,"original mode preview leaves current game intact");
        Snapshot("spider-levels-original");
        TapChoice(10);
        Test(dialog==Dialog.None&&!game.Original&&game.State==position,"cancel preserves simple game");
        Tap(755,666);
        Test(!nextOriginal,"cancel clears rule preview");
        TapChoice(OriginalChoice);TapChoice(13);AdvanceDeal(Duration);
        Test(game.Original&&game.Suits==4&&game.Verified&&Spider.Load(path).Original,"original four-suit game saved");
        var first=game.SolutionHint();
        Act(Hint);
        Test(first!=null&&tip.StartsWith("已验证路线"),"original verified hint");
        Snapshot("spider-original");
        Act(Rules);Snapshot("spider-original-rules");TapChoice(10);
        Act(Deal);AdvanceDeal(Duration);
        Test(game.State.Moves==1,"original game has progress to preserve");
        Tap(755,666);
        Test(nextOriginal,"original mode initially selected on original game");
        TapChoice(SimpleChoice);TapChoice(RestartChoice);AdvanceDeal(Duration);
        var saved=Spider.Load(path);
        var again=saved.SolutionHint();
        Test(game.Original&&!game.CanUndo&&saved.Original&&saved.State.Moves==0&&again!=null&&
            again.From==first.From&&again.Row==first.Row&&again.To==first.To,"restart keeps original rules and solution");

        var original=game;
        game.State=MixedRunBoard();
        Tap(X(0)+22,TopY+10);
        Test(selected<0&&tip.Contains("同花色"),"original mixed run is rejected with rule explanation");
        Snapshot("spider-original-invalid-run");
        int targetCount=game.State.Piles[2].Count;
        Tap(X(0)+22,Y(0,2)+10);Tap(X(2)+22,Y(2,targetCount-1)+10);
        Test(game.State.Piles[0].Count==2&&game.State.Piles[2].Count==targetCount+1&&game.State.Piles[2][targetCount]==32,
            "original can place a single card across suits");
        Tap(755,666);TapChoice(SimpleChoice);TapChoice(12);AdvanceDeal(Duration);
        Test(game!=original&&!game.Original&&game.Suits==2&&game.Verified&&!Spider.Load(path).Original,"switch back to simple rules");
        game=live;ResetSelection();tip=DefaultTip;Save();
    }
    void TestVerifiedRoute(){
        Act(Undo);
        var first=game.SolutionHint();
        Test(game.Verified&&first!=null&&first.From>=0,"verified opening");
        Snapshot("spider-verified");
        Tap(548,666);Test(selected==first.From&&row==first.Row&&hintTo==first.To,"first hint");
        Tap(548,666);Test(selected!=first.From||row!=first.Row||hintTo!=first.To,"alternate hint");
        for(int i=0;i<240;i++){
            var step=game.SolutionHint();
            Test(step!=null,"known solution");
            if(step.From<0)break;
            Test(game.Move(step.From,step.Row,step.To),"route move");
            Changed(0);
        }
        Tap(548,666);Test(hintDeal&&selected<0&&hintTo<0,"stock hint");
        Snapshot("spider-hint-deal");
        Tap(944,656);AdvanceDeal(Duration);
        Test(game.State.Stock.Count==40&&game.SolutionHint()!=null,"follow stock hint");
        game.Seconds=99;
        Tap(755,666);Tap(720,487);
        Test(Dealing&&opening&&!game.CanUndo&&game.State.Moves==0&&Elapsed==0,"restart reset");
        AdvanceDeal(Duration);
        var saved=Spider.Load(path);
        var again=saved.SolutionHint();
        Test(saved.Verified&&saved.Suits==4&&again.From==first.From&&again.Row==first.Row&&again.To==first.To,"restart persisted");
        Act(Deal);AdvanceDeal(Duration);Act(Hint);
        Test(tip.Contains("撤销 1 步")&&!tip.StartsWith("已验证路线"),"off-route guidance");
        Act(Undo);
        for(int i=0;i<240&&!game.Won;i++){
            Tap(548,666);
            Test(tip.StartsWith("已验证路线"),"UI route continuity");
            if(hintDeal){
                Tap(944,656);AdvanceDeal(Duration);
            }else{
                int col=hintTo;
                Test(col>=0&&selected>=0,"UI hint target");
                Tap(X(col)+25,Y(col,Math.Max(0,game.State.Piles[col].Count-1))+25);
            }
            Test(game.State.Moves==i+1,"UI hint action");
        }
        Test(game.Won&&dialog==Dialog.Win&&Spider.Load(path).Won,"four suit UI completion");
        SetDialog(Dialog.None);
    }
}

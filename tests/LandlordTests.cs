using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using K=Landlord.Kind;

partial class Launcher {
    void TestLandlord(){
        OpenFolder();
        using(var bmp=new Bitmap(Width,Height)){
            DrawToBitmap(bmp,ClientRectangle);
            bmp.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"games.png"));
        }
        Run(Hit(new Point(297*Width/W,234*Height/H)));
        Require(inGame&&activeGame==landlord&&landlord.Visible,"launch landlord");
        landlord.TestGame();
        ToggleDesktop();Require(!landlord.Visible,"hide landlord");
        ToggleDesktop();Require(landlord.Visible,"show landlord");
        landlord.Close();Require(Visible&&folderOpen&&!inGame,"landlord close");
        RunFolder(GameKey+2);Require(landlord.Resumed,"landlord resume");
        landlord.TestWildMode();
        ReturnToFolder();RunFolder(FolderBack);
        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"landlord.log"),
            "PASS folder, animated deal, pause, skip, redeal, three difficulties, level persistence, public information, rank counter on every action, counter switch and persistence, bidding, deck, 14 hand types, comparison, three seat plays, taunts, rapid brick/tomato throws, passes, lead reset, hint, mouse, settlement, 500 simulations, hide and resume");
    }
}

partial class LandlordWindow {
    public bool Resumed {get{return game.Price==3&&game.Hands[0].Count==20&&Visible;}}
    static void Verify(bool b,string name){if(!b)throw new Exception("Landlord "+name);}
    static int[] Hand(string faces){
        var count=new int[15];
        return faces.Select(f=>{
            int rank="3456789TJQKA2wb".IndexOf(f);
            return rank<13?rank*4+count[rank]++:rank+39;
        }).ToArray();
    }
    static Landlord.Move Parse(string cards){return Landlord.Parse(Hand(cards));}
    void Snapshot(string name){
        using(var bmp=new Bitmap(ClientSize.Width,ClientSize.Height)){
            using(var g=Graphics.FromImage(bmp))Render(g);
            bmp.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"landlord-"+name+".png"));
        }
    }
    MouseEventArgs At(int x,int y){
        return new MouseEventArgs(MouseButtons.Left,1,(int)(Offset.X+x*Fit),(int)(Offset.Y+y*Fit),0);
    }
    void ClickAt(int x,int y){OnMouseDown(At(x,y));OnMouseUp(At(x,y));}
    public void TestWildMode(){
        LandlordWildTests.Run();
        var before=game;
        int points=score;
        var msg=new Message();
        ClickAt(210,35);ClickAt(686,260);
        Verify(popup==Popup.Mode&&pendingWild&&!timer.Enabled&&!dealTimer.Enabled,"mode selection pauses table");
        Snapshot("wild-switch");
        ProcessCmdKey(ref msg,Keys.Escape);
        Verify(game==before&&!game.WildMode&&popup==Popup.None,"cancel mode switch preserves round");
        ProcessCmdKey(ref msg,Keys.F3);ProcessCmdKey(ref msg,Keys.D2);ProcessCmdKey(ref msg,Keys.Enter);
        Verify(game.WildMode&&ReadWildMode()&&dealing&&score==points&&game.Level==before.Level,"wild mode persists");
        AdvanceDeal(1470);Snapshot("wild-deal");
        Act(SkipDeal);
        Act(Help);Snapshot("wild-rules");Act(Confirm);
        for(int i=0;i<3;i++){game.Bid(0);AfterAction(true);}
        Verify(dealing&&redealing&&game.WildMode,"wild mode on redeal");
        Act(SkipDeal);
        // Find a real deal with a soft bomb, then select it with physical mouse clicks.
        Landlord.Move bomb=null;
        for(int seed=0;seed<200&&bomb==null;seed++){
            game=new Landlord(new Random(seed),Landlord.Difficulty.Hard,true);
            game.Turn=0;game.Bid(3);
            bomb=game.Options().Find(m=>m.BombPower==1&&m.Cards.Count(c=>Landlord.Rank(c)==game.WildRank)==1);
        }
        Verify(bomb!=null,"soft bomb deal");
        Changed();Snapshot("wild-opening");
        foreach(int c in bomb.Cards)ClickAt(CardBox(game.Hands[0].IndexOf(c)).X+10,580);
        Verify(interpretations.Count==2&&EnabledButton(Cycle)&&interpretations[0].Type==K.ThreeOne,"ambiguous hand");
        ClickAt(815,448);
        Verify(interpretations[interpretation].BombPower==1&&SelectionText().Contains("→"),"choose soft bomb");
        Snapshot("wild-choice");
        ProcessCmdKey(ref msg,Keys.Tab);Verify(interpretation==0,"cycle by keyboard");
        ProcessCmdKey(ref msg,Keys.Tab);ProcessCmdKey(ref msg,Keys.Enter);
        Verify(game.Last.BombPower==1&&game.Multiplier==2&&game.Last.High==bomb.High,"submitted chosen play");
        VerifyCounter(game);Snapshot("wild-bomb");
        int turns=0;
        while(!game.Over&&++turns<200){
            if(game.Turn!=0)Computer();
            else{
                Act(Hint);
                if(selected.Count==0)Act(Skip);
                else{
                    Verify(interpretations.Count>0,"hint has valid interpretation");
                    var chosen=interpretations[interpretation];
                    Act(Submit);
                    Verify(game.Last.Type==chosen.Type&&game.Last.High==chosen.High,"hint matches submitted play");
                }
            }
            VerifyCounter(game);
        }
        Verify(game.Over&&popup==Popup.Result&&score==points+game.Points(0),"wild settlement");
        Snapshot("wild-result");Act(Confirm);
        Verify(game.WildMode&&dealing,"next round keeps mode");
        ClickAt(215,36);ClickAt(406,251);ClickAt(624,511);
        Verify(!game.WildMode&&!ReadWildMode()&&dealing,"restore classic");
        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"landlord-wild.log"),
            "PASS wild rules, all AI levels, mode switching, settings, redeal, ambiguous play, hints, counter and settlement");
    }
    static void VerifyCounter(Landlord d){
        int[] actual=new int[15];
        for(int p=1;p<=2;p++)foreach(int c in d.Hands[p])actual[Landlord.Rank(c)]++;
        if(d.Bidding)foreach(int c in d.Kitty)actual[Landlord.Rank(c)]++;
        Verify(d.RemainingRanks().SequenceEqual(actual),"counter against dealt hands");
    }
    static void Simulate(){
        var rng=new Random(137);int farmerWins=0;
        for(int i=0;i<500;i++){
            var d=new Landlord(rng,(Landlord.Difficulty)(i%3));
            VerifyCounter(d);
            Verify(d.Hands.All(h=>h.Count==17)&&d.Hands.SelectMany(h=>h).Concat(d.Kitty).Distinct().Count()==54,"deal");
            int t=0;
            while(!d.Over&&t++<200){
                int who=d.Turn;
                var target=d.Last;
                Verify(d.Step(),"AI move");
                VerifyCounter(d);
                if(d.Last!=null&&d.Last!=target)Verify(d.Last.Beats(target)&&d.Leader==who,"trick");
            }
            Verify(d.Over&&d.Hands[d.Winner].Count==0&&d.Price>=1&&d.Price<=3,"finish");
            Verify(d.Points(0)+d.Points(1)+d.Points(2)==0,"score");
            if(d.Winner!=d.Owner)farmerWins++;
        }
        Verify(farmerWins>0&&farmerWins<500,"both sides can win");
    }
    static void TestStrategy(){
        var d=new Landlord(new Random(481));d.Bid(3);
        var hand=d.Hands[d.Turn];hand.Clear();hand.AddRange(Hand("34567wb"));
        Verify(d.Choice().Type==K.Rocket,"secure lead before straight");
        d.Level=Landlord.Difficulty.Easy;
        Verify(d.Choice().Type==K.Straight,"original easy play");
        d.Level=Landlord.Difficulty.Normal;
        hand.Clear();hand.AddRange(Hand("33344455"));
        Verify(d.Choice().Cards.Length==8,"go out on plane");
        // Swap hidden cards between the other seats, leaving public information unchanged.
        int checkedMoves=0;
        for(int i=0;i<15;i++){
            d=new Landlord(new Random(137+i));d.Bid(3);
            while(!d.Over){
                int a=(d.Turn+1)%3,b=(d.Turn+2)%3;
                int ia=d.Hands[a].FindIndex(c=>!d.Kitty.Contains(c));
                int ib=d.Hands[b].FindIndex(c=>!d.Kitty.Contains(c));
                var expected=d.Choice();
                if(ia>=0&&ib>=0){
                    int ca=d.Hands[a][ia],cb=d.Hands[b][ib];
                    d.Hands[a][ia]=cb;d.Hands[b][ib]=ca;
                    var actual=d.Choice();
                    Verify(expected==null?actual==null:actual!=null&&actual.Cards.SequenceEqual(expected.Cards),"no private hand access");
                    d.Hands[a][ia]=ca;d.Hands[b][ib]=cb;checkedMoves++;
                }
                Verify(expected==null?d.Pass():d.Play(expected.Cards),"hard choice");
            }
        }
        Verify(checkedMoves>100,"public information test count");
    }
    void TestDifficulty(){
        var original=game;int points=score;var marks=selected.ToArray();
        Verify(game.Level==Landlord.Difficulty.Hard,"hard default");
        for(int i=0;i<3;i++){
            ClickAt(340,35);
            Verify(popup==Popup.Levels&&!timer.Enabled,"level popup pauses AI");
            if(i==0)Snapshot("levels");
            ClickAt(447,240+i*80);
            Verify(popup==Popup.None&&game.Level==(Landlord.Difficulty)i&&ReadLevel()==game.Level,"level selection and save");
            Verify(game==original&&score==points&&selected.SetEquals(marks),"change preserves game");
        }
        ClickAt(340,35);ClickAt(540,515);
        Verify(game==original&&popup==Popup.None&&game.Level==Landlord.Difficulty.Hard,"dismiss levels");
    }
    void TestRapidThrows(){
        ClearEffects();
        var left=effects[2];
        ClickAt(179,440);
        var first=left.Single();
        var p=At(179,440);
        var second=new MouseEventArgs(MouseButtons.Left,2,p.X,p.Y,0);
        OnMouseDown(second);OnMouseUp(second);
        Verify(left.Count==2&&left[0]==first&&left[1]!=first&&left.All(f=>f.Kind==Gesture.Tomato),"double click launches two tomatoes");
        for(int i=0;i<4;i++)ClickAt(115,440);
        for(int i=0;i<6;i++)ClickAt(i%2==0?985:1049,440);
        Verify(left.Count==6&&left.Count(f=>f.Kind==Gesture.Brick)==4&&effects[1].Count==6,"twelve rapid throws");
        // Replay the clicks 78 ms apart to verify independent flights and impacts.
        long start=effectClock.ElapsedMilliseconds;
        for(int i=0;i<6;i++){
            left[i].Started=start+78*i;
            effects[1][i].Started=start+78*i+25;
        }
        AdvanceEffects(start+460);
        Verify(left.Concat(effects[1]).All(f=>f.Age>=0&&f.Age<FlightMs),"all in flight");
        Snapshot("volley");
        for(int i=0;i<6;i++){
            AdvanceEffects(start+FlightMs+78*i);
            Verify(left.Count(f=>f.Age>=FlightMs)==i+1&&effects[1].Count(f=>f.Age>=FlightMs)==i,"independent hits");
        }
        AdvanceEffects(start+FlightMs+425);
        Verify(left.Concat(effects[1]).Count(f=>f.Age>=FlightMs)==12,"twelve impacts");
        ClickAt(51,440);Verify(left.Count==7&&left[0]==first,"taunt preserves throws");
        AdvanceEffects(start+2350);
        Verify(!left.Contains(first)&&left.Count==6&&effects[1].Count==6&&effectTimer.Enabled,"independent expiry");
        AdvanceEffects(start+5000);
        Verify(!effectTimer.Enabled&&left.Count==0&&effects[1].Count==0,"volley ended");
    }
    void TestInteractions(){
        var before=game.Hands[0].ToArray();var marks=selected.ToArray();
        int turn=game.Turn,points=score;var target=game.Last;
        ClickAt(51,440);ClickAt(921,440);
        Verify(effects[1].Single().Kind==Gesture.Taunt&&effects[2].Single().Kind==Gesture.Taunt&&effectTimer.Enabled,"both taunts");
        effects[2][0].Age=500;effects[1][0].Age=1800;Snapshot("taunts");
        ClickAt(115,440);ClickAt(1049,440);
        Verify(effects[2].Single().Kind==Gesture.Brick&&effects[1].Single().Kind==Gesture.Tomato,"left brick and right tomato");
        effects[1][0].Age=310;effects[2][0].Age=260;Snapshot("throw");
        effects[1][0].Age=effects[2][0].Age=FlightMs+205;Snapshot("impact");
        ClickAt(179,440);ClickAt(985,440);
        Verify(effects[2].Last().Kind==Gesture.Tomato&&effects[1].Last().Kind==Gesture.Brick,"reverse targets");
        TestRapidThrows();
        Verify(game.Hands[0].SequenceEqual(before)&&selected.SetEquals(marks)&&game.Turn==turn&&score==points&&game.Last==target,"interaction preserves play");
        ClickAt(115,440);Act(Help);ClickAt(51,440);
        Verify(!effectTimer.Enabled&&effects[1].Count==0&&effects[2].Count==0,"help blocks effects");Act(Confirm);
    }
    void TestSeatPlays(){
        var original=game;
        var random=new Random(72);
        for(int i=0;i<500;i++){
            game=new Landlord(random);game.Turn=0;game.Bid(3);
            for(int seat=0;seat<3;seat++){
                var pair=game.Options().Where(m=>m.Type==K.Pair).OrderBy(m=>m.High).FirstOrDefault();
                if(pair==null)break;
                Verify(game.Play(pair.Cards),"play a pair");
            }
            if(game.TableMoves.All(m=>m!=null))break;
        }
        Verify(game.Turn==0&&game.Leader==2&&game.TableMoves.All(m=>m!=null)&&
            game.TableMoves[2].Beats(game.TableMoves[1])&&game.TableMoves[1].Beats(game.TableMoves[0]),"three separate plays");
        Snapshot("seats");
        selected.Add(game.Hands[0][0]);
        TestInteractions();
        selected.Clear();
        var right=game.TableMoves[1];var left=game.TableMoves[2];
        Verify(!game.Play(new int[0])&&game.TableMoves[0]!=null,"invalid attempt preserves previous play");
        Verify(game.Pass()&&game.TableMoves[0]==null&&game.TableMoves[1]==right&&game.TableMoves[2]==left,"pass replaces only own play");
        Verify(game.Pass()&&game.Last==null&&game.TableMoves[2]==left&&game.Status[0]=="不出"&&game.Status[1]=="不出","completed trick");
        Snapshot("passes");
        Verify(game.Play(new[]{game.Hands[2][0]})&&game.TableMoves[2]==game.Last&&game.TableMoves.Count(m=>m!=null)==1&&
            String.IsNullOrEmpty(game.Status[0])&&String.IsNullOrEmpty(game.Status[1]),"fresh lead clears trick");
        game.TableMoves[0]=Parse("3334445556667778899T");
        game.TableMoves[1]=Parse("3456789TJQKA");
        game.TableMoves[2]=Parse("33344455566677789TJQ");
        Snapshot("long-plays");
        game=original;
    }
    void TestDeal(){
        Verify(dealing&&Received(0)==0&&Received(1)==0&&Received(2)==0,"empty seats on entry");
        Verify(game.DealOrder.OrderByDescending(c=>c).SequenceEqual(game.Hands[0]),"original shuffled hand");
        game.Turn=1;OnActivated(EventArgs.Empty);
        Verify(dealTimer.Enabled&&!timer.Enabled,"animation before AI bidding");
        OnDeactivate(EventArgs.Empty);
        Verify(!dealTimer.Enabled&&!dealClock.IsRunning,"deal paused");
        OnActivated(EventArgs.Empty);
        Verify(dealTimer.Enabled&&dealClock.IsRunning,"resumed");
        for(int i=0;i<51;i++){
            AdvanceDeal(Travel+i*Pitch);
            Verify(Received(i%3)==1+i/3&&Received(0)+Received(1)+Received(2)==i+1,"card arrival "+i);
            if(i==27)Snapshot("dealing");
        }
        Verify(!timer.Enabled&&Received(0)==17&&Received(1)==17&&Received(2)==17,"all 51 dealt");
        AdvanceDeal(DealDuration);
        Verify(!dealing&&!dealTimer.Enabled&&timer.Enabled,"automatic AI handoff");
        var original=game;
        game=new Landlord(new Random(234));game.Turn=0;
        for(int i=0;i<3;i++){game.Bid(0);AfterAction(true);}
        Verify(dealing&&redealing&&Received(0)==0&&!timer.Enabled,"three passes trigger fresh animation");
        game.Turn=0;
        ClickAt(734,443);Verify(game.Bidding&&game.Price==0,"no bidding during deal");
        AdvanceDeal(782);Snapshot("redeal");
        ClickAt(925,105);Verify(!dealing&&EnabledButton(Bid3),"skip button");
        game=original;game.Turn=0;Schedule();
    }
    public void TestGame(){
        TestDeal();
        TestStrategy();
        string[] legal={"3","99","TTT","QQQA","AAAKK","TJQKA","778899","444555","33344466","5556667788","2222wb","33334455","2222","wb"};
        for(int i=0;i<legal.Length;i++)Verify(Parse(legal[i])!=null&&Parse(legal[i]).Type==(K)i,legal[i]);
        foreach(var s in new[]{"","34","3456","JJQQ","JQKA2","333555","33344445","33334444","3334445552wbA","2222b"})
            Verify(Parse(s)==null,"reject "+s);
        Verify(Parse("wb").Beats(Parse("2222"))&&!Parse("2222").Beats(Parse("wb"))&&Parse("3333").Beats(Parse("b")),"bomb priority");
        Verify(Parse("44433").Beats(Parse("333AA"))&&!Parse("345678").Beats(Parse("34567")),"body and length");
        Verify(Landlord.Parse(new[]{1,1})==null&&Landlord.Parse(new[]{1,2})!=null,"suits");
        var d=new Landlord(rng);
        Verify(d.Bid(0)&&d.Bid(0)&&d.Bid(0)&&d.Bidding&&d.Price==0&&d.Status.All(String.IsNullOrEmpty),"all pass");
        VerifyCounter(d);
        int first=d.Turn;
        Verify(d.Bid(1)&&!d.Bid(1)&&d.Bid(2)&&d.Bid(0)&&d.Owner==(first+1)%3,"bid winner");
        Verify(!d.Pass()&&d.Hands[d.Owner].Count==20&&d.Kitty.All(d.Hands[d.Owner].Contains),"leader and kitty");
        Verify(!d.Play(new[]{d.Hands[(d.Turn+1)%3][0]})&&d.Play(new[]{d.Hands[d.Turn][0]})&&d.Pass()&&d.Pass()&&
            d.Turn==d.Owner&&d.Last==null&&!d.Pass(),"lead reset");
        d.Hands[d.Owner].Clear();d.Hands[d.Owner].AddRange(Hand("wb"));
        Verify(d.Play(Hand("wb"))&&d.Spring=="春天"&&d.Multiplier==4&&d.Points(d.Owner)==16,"spring");
        d=new Landlord(rng);d.Bid(3);int farmer=(d.Owner+1)%3;
        d.Hands[d.Owner].Clear();d.Hands[d.Owner].AddRange(Hand("34"));
        d.Hands[farmer].Clear();d.Hands[farmer].AddRange(Hand("5555"));
        Verify(d.Play(Hand("3"))&&d.Play(Hand("5555"))&&d.Spring=="反春"&&d.Points(d.Owner)==-24,"counter spring");
        game.Turn=0;Snapshot("bid");ClickAt(923,35);Verify(popup==Popup.Help,"help");Snapshot("help");
        Verify(showCounter&&game.RemainingRanks().Sum()==37,"counter includes kitty before bid");
        ClickAt(728,35);Verify(showCounter,"modal blocks counter");
        ClickAt(505,510);Verify(popup==Popup.None,"dismiss help");
        ClickAt(734,443);Verify(game.Owner==0&&game.Turn==0,"bid 3");Snapshot("opening");
        Verify(game.RemainingRanks().Sum()==34,"kitty in own hand");
        int x=CardBox(0).X+10;
        OnMouseDown(At(x,584));OnMouseMove(At(x+Spacing*3,584));OnMouseUp(At(x+Spacing*3,584));
        Verify(selected.Count==4,"drag");ClickAt(x,584);Verify(selected.Count==3,"toggle");
        Deselect();ClickAt(536,445);Verify(selected.Count>0,"hint");Snapshot("hint");
        TestDifficulty();
        var selectedCards=selected.ToArray();
        ClickAt(728,35);Verify(!showCounter&&!ReadCounter()&&selected.SetEquals(selectedCards),"disable counter");
        Snapshot("counter-off");
        ClickAt(675,445);Verify(game.Turn==1&&game.Last!=null,"play");
        OnActivated(EventArgs.Empty);Verify(timer.Enabled,"AI timer");
        ClickAt(342,35);Verify(popup==Popup.Levels&&!timer.Enabled,"difficulty during AI turn");
        ClickAt(500,320);Verify(timer.Enabled&&game.Level==Landlord.Difficulty.Normal,"resume on normal");
        ClickAt(985,440);Verify(effectTimer.Enabled&&timer.Enabled,"throw during AI turn");
        Act(Help);Verify(!timer.Enabled,"pause during help");
        Act(Confirm);Verify(timer.Enabled,"resume from help");
        OnDeactivate(EventArgs.Empty);Verify(!timer.Enabled,"pause on focus loss");
        OnActivated(EventArgs.Empty);Verify(timer.Enabled,"resume AI");
        ClickAt(179,440);
        timer.Interval=20;
        var wait=System.Diagnostics.Stopwatch.StartNew();
        while(game.Turn!=0&&wait.ElapsedMilliseconds<2500){
            if(!active)OnActivated(EventArgs.Empty);
            Application.DoEvents();System.Threading.Thread.Sleep(5);
        }
        Verify(game.Turn==0&&!timer.Enabled,"AI returns control, seat="+game.Turn+", active="+active+", ai="+timer.Enabled+", effect="+effectTimer.Enabled+", elapsed="+wait.ElapsedMilliseconds);
        Verify(effects[2].Single().Age>0,"animation continues across turns");
        ClearEffects();
        Message msg=new Message();
        Verify(ProcessCmdKey(ref msg,Keys.C)&&showCounter&&ReadCounter(),"restore counter via C");
        VerifyCounter(game);Snapshot("counter");
        timer.Interval=920;
        int turns=0;bool saved=false;
        while(!game.Over&&turns++<200){
            if(game.Turn==0){
                if(game.Last!=null&&!saved&&game.RemainingRanks().Sum()<=18){Snapshot("response");saved=true;}
                if(game.Options().Count==0)Act(Skip);else{Act(Hint);Act(Submit);}
            }else Computer();
        }
        Verify(game.Over&&popup==Popup.Result&&score==game.Points(0),"end screen");Snapshot("end");
        ClickAt(625,511);Verify(game.Bidding&&popup==Popup.None&&dealing,"next round");
        Verify(ProcessCmdKey(ref msg,Keys.Enter)&&!dealing&&game.Price==0,"skip via enter");
        Verify(game.Level==Landlord.Difficulty.Normal,"new round keeps level");
        ClickAt(342,35);ClickAt(500,400);
        ClickAt(115,440);Verify(effectTimer.Enabled,"throw while bidding");
        ClickAt(1020,35);ClickAt(650,511);Verify(round==3&&!effectTimer.Enabled,"new game");
        Verify(dealing&&!timer.Enabled,"animated restart");
        game.Turn=0;
        int frames=0,resumes=0;
        EventHandler countFrames=delegate{if(dealing)frames++;};
        dealTimer.Tick+=countFrames;
        var clock=System.Diagnostics.Stopwatch.StartNew();
        while(dealing&&clock.ElapsedMilliseconds<5000){
            // The hidden test window can lose focus to a desktop application.
            if(!active){resumes++;OnActivated(EventArgs.Empty);}
            Application.DoEvents();System.Threading.Thread.Sleep(5);
        }
        dealTimer.Tick-=countFrames;
        Verify(!dealing&&EnabledButton(Bid3)&&frames>10,"real timer completed deal, ms="+dealMs+", ticks="+frames+", active="+active+", resumes="+resumes);
        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"landlord-deal.log"),
            "PASS restart deal in "+clock.ElapsedMilliseconds+" ms, "+frames+" animation ticks, "+resumes+" resumes");
        game.Turn=0;Act(Bid3);
        TestSeatPlays();
        ClientSize=new Size(800,510);Snapshot("compact");
        ClickAt(179,440);Verify(effects[2].Single().Kind==Gesture.Tomato,"scaled interaction");
        Simulate();
    }
}

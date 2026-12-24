using System;
using System.Collections.Generic;
using System.Threading;

static class ReversiRulesTests
{
    static void Need(bool ok, string why) { if (!ok) throw new Exception("Reversi " + why); }
    static ulong Bit(int sq) { return 1UL << sq; }

    static int Perfect(ulong me, ulong opp)
    {
        ulong moves = ReversiRules.LegalMoves(me, opp);
        if (moves == 0)
        {
            if (ReversiRules.LegalMoves(opp, me) == 0) return ReversiRules.PopCount(me) - ReversiRules.PopCount(opp);
            return -Perfect(opp, me);
        }
        int best = -100;
        for (ulong m = moves; m != 0; m &= m - 1)
        {
            int sq = ReversiRules.BitIndex(m & (~m + 1));
            ulong f = ReversiRules.Flips(me, opp, sq);
            best = Math.Max(best, -Perfect(opp & ~f, me | Bit(sq) | f));
        }
        return best;
    }

    static int ValueOf(ulong me, ulong opp, int sq)
    {
        ulong f = ReversiRules.Flips(me, opp, sq);
        return -Perfect(opp & ~f, me | Bit(sq) | f);
    }

    public static void Run()
    {
        for (int i = 0; i < 64; i++) Need(ReversiRules.BitIndex(Bit(i)) == i, "bit index " + i);
        Need(ReversiRules.PopCount(0) == 0 && ReversiRules.PopCount(ulong.MaxValue) == 64 &&
            ReversiRules.PopCount(0x8000000000000001UL) == 2, "popcount");
        Need(ReversiRules.Coord(0) == "A1" && ReversiRules.Coord(27) == "D4" && ReversiRules.Coord(63) == "H8", "coordinates");

        var start = new ReversiMatch();
        Need(start.Legal == (Bit(19) | Bit(26) | Bit(37) | Bit(44)), "initial legal moves");
        Need(start.BlackCount == 2 && start.WhiteCount == 2 && start.BlackTurn && !start.Over, "initial position");

        Need(ReversiRules.LegalMoves(Bit(7), Bit(8)) == 0, "no east wrap");
        Need(ReversiRules.LegalMoves(Bit(8), Bit(7)) == 0, "no west wrap");
        Need(ReversiRules.LegalMoves(Bit(15), Bit(24)) == 0, "no south-east wrap");
        Need(ReversiRules.LegalMoves(Bit(0), Bit(7)) == 0, "no south-west wrap");

        ulong me = Bit(29) | Bit(11) | Bit(9), opp = Bit(28) | Bit(19) | Bit(18);
        Need(ReversiRules.Flips(me, opp, 27) == opp, "three directions flip together");
        Need(ReversiRules.Flips(me, opp, 28) == 0, "occupied square flips nothing");

        // Forced pass: white cannot answer C1 but black still has C8.
        var pass = new ReversiMatch(Bit(0) | Bit(56), Bit(1) | Bit(57), true);
        Need(pass.Allows(2) && pass.Allows(58) && !pass.Allows(9), "pass setup moves");
        Need(pass.Play(2), "play before pass");
        Need(pass.BlackTurn && pass.PassedLast && pass.Steps[0].OpponentPassed && !pass.Over, "forced pass keeps turn");
        Need(pass.Play(58) && pass.Over && pass.Result == "黑方胜" && pass.WhiteCount == 0, "win after pass");
        Need(pass.UndoTurn(true) && pass.Steps.Count == 1 && !pass.Over, "undo from game over");
        Need(pass.UndoTurn(true) && pass.Steps.Count == 0 && pass.Black == (Bit(0) | Bit(56)) && pass.BlackTurn, "undo across pass");
        Need(!pass.CanUndo(true) && !pass.UndoTurn(true), "nothing left to undo");

        Need(new ReversiMatch(0x00000000FFFFFFFFUL, 0xFFFFFFFF00000000UL, true).Result == "平局", "32:32 draw");
        Need(new ReversiMatch(ulong.MaxValue, 0, false).Result == "黑方胜", "full board win");
        var blocked = new ReversiMatch(Bit(0) | Bit(8), Bit(63), true);
        Need(blocked.Over && blocked.EmptyCount == 61 && blocked.Result == "黑方胜", "double pass ends early");

        var m = new ReversiMatch();
        Need(m.Play(19) && !m.Allows(19) && !m.Play(0), "illegal moves rejected");
        Need(m.Allows(18) && m.Play(18), "white reply");
        Need(m.UndoTurn(false) && m.Steps.Count == 1 && !m.BlackTurn, "undo white turn");
        Need(m.UndoTurn(true) && m.Steps.Count == 0 && m.Black == ReversiRules.InitialBlack, "undo black turn");

        var never = CancellationToken.None;
        for (int level = 0; level < 3; level++)
        {
            int sq = ReversiAI.Choose(start.Black, start.White, true, level, never);
            Need(start.Allows(sq), "level " + level + " plays legally");
        }
        bool cancelled = false;
        using (var source = new CancellationTokenSource())
        {
            source.Cancel();
            try { ReversiAI.Choose(start.Black, start.White, true, 2, source.Token); }
            catch (OperationCanceledException) { cancelled = true; }
        }
        Need(cancelled, "search honors cancellation");

        // Black may take the A1 corner or step onto the X-square B2.
        ulong cb = Bit(6) | Bit(27), cw = Bit(1) | Bit(2) | Bit(3) | Bit(4) | Bit(5) | Bit(18);
        Need(ReversiRules.LegalMoves(cb, cw) == (Bit(0) | Bit(9)), "corner setup");
        Need(ReversiAI.Choose(cb, cw, true, 1, never) == 0 && ReversiAI.Choose(cb, cw, true, 2, never) == 0, "corner beats X-square");

        // Endgame play must match a brute-force search.
        int checkedPositions = 0;
        for (int seed = 1; seed < 200 && checkedPositions < 5; seed++)
        {
            var rng = new Random(seed);
            var g = new ReversiMatch();
            while (!g.Over && g.EmptyCount > 7)
            {
                var legal = new List<int>();
                for (ulong mv = g.Legal; mv != 0; mv &= mv - 1) legal.Add(ReversiRules.BitIndex(mv & (~mv + 1)));
                g.Play(legal[rng.Next(legal.Count)]);
            }
            if (g.Over) continue;
            ulong a = g.BlackTurn ? g.Black : g.White, b = g.BlackTurn ? g.White : g.Black;
            int best = -100;
            for (ulong mv = g.Legal; mv != 0; mv &= mv - 1)
                best = Math.Max(best, ValueOf(a, b, ReversiRules.BitIndex(mv & (~mv + 1))));
            for (int level = 1; level <= 2; level++)
            {
                int sq = ReversiAI.Choose(g.Black, g.White, g.BlackTurn, level, never);
                Need(g.Allows(sq) && ValueOf(a, b, sq) == best, "exact endgame level " + level + " seed " + seed);
            }
            checkedPositions++;
        }
        Need(checkedPositions == 5, "endgame positions found");
    }
}

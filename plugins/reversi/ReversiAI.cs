using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

public static class ReversiAI
{
    const int Inf = 1000000;
    static readonly int[] Table = BuildTable();
    static readonly int[] CornerSquare = { 0, 7, 56, 63 };
    static readonly int[] XSquare = { 9, 14, 49, 54 };
    static readonly int[][] CSquares = { new[] { 1, 8 }, new[] { 6, 15 }, new[] { 48, 57 }, new[] { 55, 62 } };
    static readonly int[][] EdgeSteps = { new[] { 1, 8 }, new[] { -1, 8 }, new[] { 1, -8 }, new[] { -1, -8 } };

    static int[] BuildTable()
    {
        int[,] q = { { 0, 0, 10, 5 }, { 0, 0, -2, -2 }, { 10, -2, 3, 1 }, { 5, -2, 1, 0 } };
        var t = new int[64];
        for (int r = 0; r < 8; r++)
            for (int c = 0; c < 8; c++)
                t[r * 8 + c] = q[Math.Min(r, 7 - r), Math.Min(c, 7 - c)];
        return t;
    }

    static int Pop(ulong x) { return ReversiRules.PopCount(x); }
    static int Low(ulong x) { return ReversiRules.BitIndex(x & (~x + 1)); }

    static int Evaluate(ulong me, ulong opp)
    {
        int empty = 64 - Pop(me) - Pop(opp);
        int score = 0;
        for (ulong m = me; m != 0; m &= m - 1)
            score += Table[Low(m)];
        for (ulong m = opp; m != 0; m &= m - 1)
            score -= Table[Low(m)];
        score += (Pop(me & ReversiRules.Corners) - Pop(opp & ReversiRules.Corners)) * 120;
        for (int c = 0; c < 4; c++)
        {
            ulong cornerBit = 1UL << CornerSquare[c];
            if (((me | opp) & cornerBit) == 0)
            {
                // Squares next to an empty corner hand it over.
                ulong xb = 1UL << XSquare[c];
                if ((me & xb) != 0) score -= 55; else if ((opp & xb) != 0) score += 55;
                foreach (int s in CSquares[c])
                {
                    ulong cb = 1UL << s;
                    if ((me & cb) != 0) score -= 28; else if ((opp & cb) != 0) score += 28;
                }
            }
            else
            {
                bool mine = (me & cornerBit) != 0;
                ulong own = mine ? me : opp;
                foreach (int step in EdgeSteps[c])
                {
                    int sq = CornerSquare[c] + step;
                    for (int i = 0; i < 7 && (own & (1UL << sq)) != 0; i++, sq += step)
                        score += mine ? 24 : -24;
                }
            }
        }
        int mobility = Pop(ReversiRules.LegalMoves(me, opp)) - Pop(ReversiRules.LegalMoves(opp, me));
        score += mobility * (empty > 20 ? 14 : 18);
        ulong adjacent = ReversiRules.Neighbors(~(me | opp));
        score += (Pop(opp & adjacent) - Pop(me & adjacent)) * 7;
        score += (Pop(me) - Pop(opp)) * (empty > 36 ? -1 : empty > 16 ? 0 : 2);
        return score;
    }

    static int Gather(ulong moves, int[] squares, int[] keys, int prefer)
    {
        int n = 0;
        while (moves != 0)
        {
            int sq = Low(moves);
            moves &= moves - 1;
            squares[n] = sq;
            keys[n] = Table[sq] + (int)((ReversiRules.Corners >> sq) & 1UL) * 1000 + (sq == prefer ? 100000 : 0);
            n++;
        }
        Sort(squares, keys, n);
        return n;
    }

    static void Sort(int[] squares, int[] keys, int n)
    {
        for (int i = 1; i < n; i++)
        {
            int s = squares[i], k = keys[i], j = i - 1;
            while (j >= 0 && keys[j] < k)
            {
                squares[j + 1] = squares[j];
                keys[j + 1] = keys[j];
                j--;
            }
            squares[j + 1] = s;
            keys[j + 1] = k;
        }
    }

    sealed class Searcher
    {
        struct Entry
        {
            public ulong Me, Opp;
            public int Depth, Score, Flag, Best;
        }

        readonly CancellationToken token;
        readonly Stopwatch clock = new Stopwatch();
        readonly Entry[] table = new Entry[65536];
        int limit;
        long nodes;
        public bool Aborted, Cancelled;

        public Searcher(CancellationToken token) { this.token = token; }

        public void Start(int milliseconds)
        {
            clock.Restart();
            limit = milliseconds;
            Aborted = false;
        }

        bool Tick()
        {
            if ((++nodes & 1023) == 0)
            {
                if (token.IsCancellationRequested) { Cancelled = true; Aborted = true; }
                else if (limit > 0 && clock.ElapsedMilliseconds > limit) Aborted = true;
            }
            return Aborted;
        }

        static int Slot(ulong me, ulong opp)
        {
            ulong h = me * 0x9E3779B97F4A7C15UL ^ opp * 0xC2B2AE3D27D4EB4FUL;
            return (int)(h >> 48);
        }

        int Search(ulong me, ulong opp, int depth, int alpha, int beta)
        {
            if (Tick()) return 0;
            ulong moves = ReversiRules.LegalMoves(me, opp);
            if (moves == 0)
            {
                if (ReversiRules.LegalMoves(opp, me) == 0)
                    return (Pop(me) - Pop(opp)) * 1000;
                return -Search(opp, me, depth, -beta, -alpha);
            }
            if (depth <= 0) return Evaluate(me, opp);

            int slot = Slot(me, opp), prefer = -1;
            Entry e = table[slot];
            if (e.Depth > 0 && e.Me == me && e.Opp == opp)
            {
                prefer = e.Best;
                if (e.Depth - 1 >= depth)
                {
                    if (e.Flag == 0) return e.Score;
                    if (e.Flag == 1 && e.Score > alpha) alpha = e.Score;
                    else if (e.Flag == 2 && e.Score < beta) beta = e.Score;
                    if (alpha >= beta) return e.Score;
                }
            }

            var squares = new int[34];
            var keys = new int[34];
            int n = Gather(moves, squares, keys, prefer);
            int originalAlpha = alpha, bestSquare = -1, best = -Inf;
            for (int i = 0; i < n; i++)
            {
                int sq = squares[i];
                ulong flips = ReversiRules.Flips(me, opp, sq);
                int score = -Search(opp & ~flips, me | (1UL << sq) | flips, depth - 1, -beta, -alpha);
                if (Aborted) return 0;
                if (score > best) { best = score; bestSquare = sq; }
                if (score > alpha) alpha = score;
                if (alpha >= beta) break;
            }
            table[slot] = new Entry
            {
                Me = me, Opp = opp, Depth = depth + 1, Score = best, Best = bestSquare,
                Flag = best <= originalAlpha ? 2 : best >= beta ? 1 : 0
            };
            return best;
        }

        // Exact final disc difference, empty squares going to the winner.
        int Solve(ulong me, ulong opp, int alpha, int beta)
        {
            if (Tick()) return 0;
            ulong moves = ReversiRules.LegalMoves(me, opp);
            if (moves == 0)
            {
                if (ReversiRules.LegalMoves(opp, me) == 0)
                {
                    int d = Pop(me) - Pop(opp);
                    int empty = 64 - Pop(me) - Pop(opp);
                    return d > 0 ? d + empty : d < 0 ? d - empty : 0;
                }
                return -Solve(opp, me, -beta, -alpha);
            }
            var squares = new int[34];
            int n = SolveOrder(me, opp, moves, squares);
            int best = -Inf;
            for (int i = 0; i < n; i++)
            {
                int sq = squares[i];
                ulong flips = ReversiRules.Flips(me, opp, sq);
                int score = -Solve(opp & ~flips, me | (1UL << sq) | flips, -beta, -alpha);
                if (Aborted) return 0;
                if (score > best) best = score;
                if (score > alpha) alpha = score;
                if (alpha >= beta) break;
            }
            return best;
        }

        public static int SolveOrder(ulong me, ulong opp, ulong moves, int[] squares)
        {
            var keys = new int[34];
            int n = 0;
            bool byMobility = 64 - Pop(me) - Pop(opp) > 6;
            while (moves != 0)
            {
                int sq = Low(moves);
                moves &= moves - 1;
                squares[n] = sq;
                int key = (int)((ReversiRules.Corners >> sq) & 1UL) * 100;
                if (byMobility)
                {
                    ulong flips = ReversiRules.Flips(me, opp, sq);
                    key -= Pop(ReversiRules.LegalMoves(opp & ~flips, me | (1UL << sq) | flips)) * 16;
                }
                keys[n++] = key;
            }
            if (byMobility) Sort(squares, keys, n);
            return n;
        }

        public int RootSolve(ulong me, ulong opp, ulong moves)
        {
            var squares = new int[34];
            int n = SolveOrder(me, opp, moves, squares);
            int best = -1, alpha = -100;
            for (int i = 0; i < n; i++)
            {
                int sq = squares[i];
                ulong flips = ReversiRules.Flips(me, opp, sq);
                int score = -Solve(opp & ~flips, me | (1UL << sq) | flips, -100, -alpha);
                if (Aborted) return -1;
                if (best < 0 || score > alpha) { best = sq; if (score > alpha) alpha = score; }
            }
            return best;
        }

        public int Root(ulong me, ulong opp, ulong moves, int depth, int jitter, Random rng, int prefer)
        {
            var squares = new int[34];
            var keys = new int[34];
            int n = Gather(moves, squares, keys, prefer);
            int best = -1, bestScore = -Inf, alpha = -Inf;
            for (int i = 0; i < n; i++)
            {
                int sq = squares[i];
                ulong flips = ReversiRules.Flips(me, opp, sq);
                ulong nm = me | (1UL << sq) | flips, no = opp & ~flips;
                int score;
                if (jitter > 0) score = -Search(no, nm, depth - 1, -Inf, Inf) + rng.Next(-jitter, jitter + 1);
                else score = -Search(no, nm, depth - 1, -Inf, -alpha);
                if (Aborted) return -1;
                if (best < 0 || score > bestScore) { bestScore = score; best = sq; }
                if (score > alpha) alpha = score;
            }
            return best;
        }
    }

    public static int Choose(ulong black, ulong white, bool blackTurn, int level, CancellationToken token)
    {
        return Choose(black, white, blackTurn, level, token, null);
    }

    public static int Choose(ulong black, ulong white, bool blackTurn, int level, CancellationToken token, Random rng)
    {
        token.ThrowIfCancellationRequested();
        ulong me = blackTurn ? black : white, opp = blackTurn ? white : black;
        ulong moves = ReversiRules.LegalMoves(me, opp);
        if (moves == 0) return -1;
        if ((moves & (moves - 1)) == 0) return Low(moves);
        if (rng == null) rng = new Random();
        int empty = 64 - Pop(me) - Pop(opp);
        var s = new Searcher(token);
        int result = -1;

        if (level <= 0)
        {
            s.Start(0);
            result = s.Root(me, opp, moves, 2, 18, rng, -1);
        }
        else if (level == 1)
        {
            s.Start(0);
            result = empty <= 8 ? s.RootSolve(me, opp, moves) : s.Root(me, opp, moves, 4, 0, rng, -1);
        }
        else
        {
            if (empty <= 12)
            {
                s.Start(900);
                result = s.RootSolve(me, opp, moves);
            }
            if (result < 0 && !s.Cancelled)
            {
                s.Start(700);
                int prefer = -1;
                for (int depth = 2; depth <= 6; depth++)
                {
                    int r = s.Root(me, opp, moves, depth, 0, rng, prefer);
                    if (s.Aborted) break;
                    result = prefer = r;
                }
            }
        }
        if (s.Cancelled) throw new OperationCanceledException(token);
        if (result < 0) result = Low(moves);
        return result;
    }
}

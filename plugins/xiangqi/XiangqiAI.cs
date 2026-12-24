using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

internal static class XiangqiAI
{
    private const int Mate = 30000;
    private const int Infinity = 32000;
    private static readonly int[] PieceValues = { 0, Mate, 120, 120, 420, 900, 450, 100 };

    public static XiangqiMove Choose(int[] board, bool red, int level, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return new Search((int[])board.Clone(), Math.Max(0, Math.Min(2, level)), token).Choose(red);
    }

    private sealed class SearchTimedOut : Exception { }

    private sealed class Search
    {
        private readonly int[] board;
        private readonly CancellationToken token;
        private readonly Stopwatch timer = Stopwatch.StartNew();
        private readonly int timeLimit;
        private readonly int maxDepth;
        private readonly int captureDepth;
        private readonly bool beginner;
        private readonly int[,] history = new int[90, 90];

        public Search(int[] board, int level, CancellationToken token)
        {
            this.board = board;
            this.token = token;
            beginner = level == 0;
            timeLimit = level == 0 ? 150 : level == 1 ? 480 : 1250;
            maxDepth = level == 0 ? 2 : level == 1 ? 4 : 6;
            captureDepth = level == 0 ? 1 : level == 1 ? 3 : 4;
        }

        public XiangqiMove Choose(bool red)
        {
            List<XiangqiMove> moves = XiangqiRules.Legal(board, red);
            token.ThrowIfCancellationRequested();
            if (moves.Count == 0) return new XiangqiMove(-1, -1);
            if (moves.Count == 1) return moves[0];

            var noMove = new XiangqiMove(-1, -1);
            Order(moves, noMove);
            XiangqiMove best = moves[0];
            try
            {
                for (int depth = 1; depth <= maxDepth; depth++)
                {
                    Order(moves, best);
                    XiangqiMove bestAtDepth = moves[0];
                    int bestScore = -Infinity;
                    foreach (XiangqiMove move in moves)
                    {
                        CheckTime();
                        int preference = beginner ? (move.From * 53 + move.To * 23) % 21 : 0;
                        int score = preference - SearchMove(move, !red, depth - 1, 1,
                            -Infinity, preference - bestScore);
                        if (score <= bestScore) continue;
                        bestScore = score;
                        bestAtDepth = move;
                    }
                    best = bestAtDepth;
                    if (bestScore >= Mate - 20) break;
                }
            }
            catch (SearchTimedOut)
            {
                // Retain the last result evaluated against every root move.
            }
            token.ThrowIfCancellationRequested();
            return best;
        }

        private int SearchMove(XiangqiMove move, bool nextRed, int depth, int ply, int alpha, int beta)
        {
            int captured = XiangqiRules.Apply(board, move);
            try
            {
                return Negamax(nextRed, depth, ply, alpha, beta);
            }
            finally
            {
                XiangqiRules.Undo(board, move, captured);
            }
        }

        private int Negamax(bool red, int depth, int ply, int alpha, int beta)
        {
            CheckTime();
            List<XiangqiMove> moves = XiangqiRules.Legal(board, red);
            if (moves.Count == 0) return -Mate + ply;

            int best = -Infinity;
            bool capturesOnly = false;
            if (depth <= 0)
            {
                if (depth <= -captureDepth) return Evaluate(board, red);

                // A checked side must move even when it has no capture available.
                capturesOnly = !XiangqiRules.InCheck(board, red);
                if (capturesOnly)
                {
                    best = Evaluate(board, red);
                    if (best >= beta) return best;
                    alpha = Math.Max(alpha, best);
                    moves.RemoveAll(IsQuiet);
                }
            }

            Order(moves, new XiangqiMove(-1, -1));
            foreach (XiangqiMove move in moves)
            {
                int score = -SearchMove(move, !red, depth - 1, ply + 1, -beta, -alpha);
                best = Math.Max(best, score);
                if (score >= beta)
                {
                    if (depth > 0 && IsQuiet(move)) history[move.From, move.To] += depth * depth;
                    return score;
                }
                alpha = Math.Max(alpha, score);
            }
            return best;
        }

        private bool IsQuiet(XiangqiMove move)
        {
            return board[move.To] == 0;
        }

        private void Order(List<XiangqiMove> moves, XiangqiMove preferred)
        {
            // Compute priorities once per move, then keep equally rated moves in generator order.
            if (moves.Count < 2) return;
            var priorities = new int[moves.Count];
            for (int i = 0; i < moves.Count; i++)
            {
                XiangqiMove move = moves[i];
                int priority = Priority(move, preferred);
                int j = i;
                while (j > 0 && priorities[j - 1] < priority)
                {
                    moves[j] = moves[j - 1];
                    priorities[j] = priorities[j - 1];
                    j--;
                }
                moves[j] = move;
                priorities[j] = priority;
            }
        }

        private int Priority(XiangqiMove move, XiangqiMove preferred)
        {
            if (move.From == preferred.From && move.To == preferred.To) return 1000000;
            int attacker = Math.Abs(board[move.From]);
            int victim = Math.Abs(board[move.To]);
            if (victim != 0) return 100000 + 32 * PieceValues[victim] - PieceValues[attacker];

            bool red = board[move.From] > 0;
            return Math.Min(50000, history[move.From, move.To]) +
                Placement(attacker, move.To, red) - Placement(attacker, move.From, red);
        }

        private void CheckTime()
        {
            token.ThrowIfCancellationRequested();
            if (timer.ElapsedMilliseconds >= timeLimit) throw new SearchTimedOut();
        }
    }

    private static int Evaluate(int[] board, bool red)
    {
        int value = 0;
        for (int index = 0; index < board.Length; index++)
        {
            int piece = board[index];
            if (piece == 0) continue;
            bool pieceIsRed = piece > 0;
            int type = Math.Abs(piece);
            int score = PieceValues[type] + Placement(type, index, pieceIsRed);
            value += pieceIsRed == red ? score : -score;
        }
        return value;
    }

    private static int Placement(int type, int index, bool red)
    {
        int fileDistance = Math.Abs(index % 9 - 4);
        int rank = index / 9;
        int advance = red ? 9 - rank : rank;
        int center = 4 - fileDistance;
        switch (type)
        {
            case 1: return -8 * advance;
            case 2: return 2 * center;
            case 3: return 3 * center;
            case 4: return 8 * center + 7 * Math.Min(advance, 9 - advance);
            case 5: return 3 * center + 3 * advance;
            case 6: return 4 * center + 4 * Math.Min(advance, 9 - advance);
            case 7:
                if (advance < 5) return 3 * advance;
                return 50 + 5 * center + 8 * Math.Min(advance - 5, 3);
            default: return 0;
        }
    }
}

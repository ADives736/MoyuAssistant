using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

internal static class JieqiAI
{
    private const int Mate = 30000;
    private const int Infinity = 32000;
    private static readonly int[] Values = { 0, 0, 180, 220, 430, 900, 450, 115 };

    public static XiangqiMove Choose(int[] board, bool red, int[] redPool, int[] blackPool,
        int level, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return new Search(board, redPool, blackPool, Math.Max(0, Math.Min(2, level)), token).Choose(red);
    }

    private sealed class SearchTimedOut : Exception { }

    private sealed class Side
    {
        public readonly int[] Pool = new int[8];
        public int PoolCount;
        public int PoolValue;
        public int CoveredCount;

        public Side(int[] pool)
        {
            foreach (int role in pool)
            {
                Pool[role]++;
                PoolCount++;
                PoolValue += Values[role];
            }
        }

        public int CoveredValue
        {
            get { return PoolCount == 0 ? 0 : PoolValue * CoveredCount / PoolCount; }
        }

        public void ChangePool(int role, int count)
        {
            Pool[role] += count;
            PoolCount += count;
            PoolValue += count * Values[role];
        }
    }

    private sealed class Search
    {
        private readonly int[] board;
        private readonly Side[] sides;
        private readonly int level;
        private readonly int timeLimit;
        private readonly CancellationToken token;
        private readonly Stopwatch timer = Stopwatch.StartNew();
        private int knownScore;

        public Search(int[] board, int[] redPool, int[] blackPool, int level, CancellationToken token)
        {
            this.board = (int[])board.Clone();
            sides = new[] { new Side(redPool), new Side(blackPool) };
            this.level = level;
            this.token = token;
            timeLimit = level == 0 ? 170 : level == 1 ? 490 : 1100;

            for (int square = 0; square < this.board.Length; square++)
            {
                int piece = this.board[square];
                if (piece == 0) continue;
                if (XiangqiRules.Covered(piece)) sides[piece > 0 ? 0 : 1].CoveredCount++;
                knownScore += PieceScore(piece, square);
            }
        }

        public XiangqiMove Choose(bool red)
        {
            XiangqiMove[] moves = XiangqiRules.Legal(board, red, true).ToArray();
            token.ThrowIfCancellationRequested();
            if (moves.Length == 0) return new XiangqiMove(-1, -1);
            if (moves.Length == 1) return moves[0];

            int side = red ? 0 : 1;
            int[] scores = new int[moves.Length];
            for (int i = 0; i < moves.Length; i++)
                scores[i] = -EstimateMove(moves[i], side) - Preference(moves[i]);
            Array.Sort(scores, moves);

            int maxDepth = level == 0 ? 2 : level == 1 ? 3 : 5;
            try
            {
                for (int depth = 2; depth <= maxDepth; depth++)
                {
                    int width = depth == 2 ? moves.Length : depth == 3 ? 12 : depth == 4 ? 6 : 4;
                    width = Math.Min(moves.Length, width);
                    for (int i = 0; i < width; i++)
                    {
                        int score = ScoreMove(moves[i], side, depth - 1, 1, -Infinity, Infinity);
                        scores[i] = -score - Preference(moves[i]);
                    }
                    // Only publish an ordering once the selected moves have all reached the same depth.
                    Array.Sort(scores, moves, 0, width);
                    if (scores[0] < -Mate + 20) break;
                }
            }
            catch (SearchTimedOut)
            {
                // Keep the most recent completed ordering.
            }

            token.ThrowIfCancellationRequested();
            return moves[0];
        }

        private int SearchPosition(int side, int depth, int ply, int alpha, int beta)
        {
            CheckTime();
            List<XiangqiMove> moves = XiangqiRules.Legal(board, side == 0, true);
            if (moves.Count == 0) return -Mate + ply;

            int best = -Infinity;
            if (depth == 1)
            {
                foreach (XiangqiMove move in moves)
                {
                    best = Math.Max(best, EstimateMove(move, side));
                    if (best >= beta) break;
                }
                return best;
            }

            var ordered = moves.ToArray();
            var estimates = new int[ordered.Length];
            for (int i = 0; i < ordered.Length; i++) estimates[i] = -EstimateMove(ordered[i], side);
            Array.Sort(estimates, ordered);

            foreach (XiangqiMove move in ordered)
            {
                int score = ScoreMove(move, side, depth - 1, ply + 1, alpha, beta);
                best = Math.Max(best, score);
                if (best >= beta) break;
                alpha = Math.Max(alpha, best);
            }
            return best;
        }

        private int ScoreMove(XiangqiMove move, int side, int depth, int ply, int alpha, int beta)
        {
            CheckTime();
            Side mover = sides[side];
            Side opponent = sides[1 - side];
            int piece = board[move.From];
            int captured = XiangqiRules.Apply(board, move);
            int previousScore = knownScore;
            knownScore -= PieceScore(piece, move.From) + PieceScore(captured, move.To);
            bool covered = XiangqiRules.Covered(piece);
            bool capturesCovered = XiangqiRules.Covered(captured);
            // Capturing an unopened piece gives no information about its role to this observer.
            if (capturesCovered) opponent.CoveredCount--;
            if (covered) mover.CoveredCount--;
            try
            {
                if (!covered)
                {
                    knownScore += PieceScore(piece, move.To);
                    return -SearchPosition(1 - side, depth, ply, -beta, -alpha);
                }

                int weight = mover.PoolCount;
                int score = 0;
                int scoreBeforeReveal = knownScore;
                for (int role = 2; role <= 7; role++)
                {
                    int copies = mover.Pool[role];
                    if (copies == 0) continue;
                    board[move.To] = side == 0 ? role : -role;
                    knownScore = scoreBeforeReveal + PieceScore(board[move.To], move.To);
                    mover.ChangePool(role, -1);
                    try
                    {
                        // Chance branches must be exact before their probability-weighted sum.
                        score -= copies * SearchPosition(1 - side, depth, ply, -Infinity, Infinity);
                    }
                    finally
                    {
                        mover.ChangePool(role, 1);
                    }
                }
                return score / weight;
            }
            finally
            {
                board[move.To] = piece;
                XiangqiRules.Undo(board, move, captured);
                knownScore = previousScore;
                if (covered) mover.CoveredCount++;
                if (capturesCovered) opponent.CoveredCount++;
            }
        }

        private int EstimateMove(XiangqiMove move, int side)
        {
            int sign = side == 0 ? 1 : -1;
            int piece = board[move.From];
            int captured = board[move.To];
            Side mover = sides[side];
            Side opponent = sides[1 - side];
            int score = sign * (knownScore - PieceScore(piece, move.From) - PieceScore(captured, move.To));
            score += mover.CoveredValue - opponent.CoveredValue;
            if (XiangqiRules.Covered(captured))
                score += opponent.CoveredValue - opponent.PoolValue * (opponent.CoveredCount - 1) / opponent.PoolCount;

            if (!XiangqiRules.Covered(piece)) return score + sign * PieceScore(piece, move.To);

            // Expected material stays constant on a reveal. The location-based value changes.
            int placement = 0;
            for (int role = 2; role <= 7; role++)
                placement += mover.Pool[role] * Placement(role, move.To, side == 0);
            return score + placement / mover.PoolCount;
        }

        private int Preference(XiangqiMove move)
        {
            return level == 0 ? (move.From * 53 + move.To * 23) % 31 : 0;
        }

        private void CheckTime()
        {
            token.ThrowIfCancellationRequested();
            if (timer.ElapsedMilliseconds >= timeLimit) throw new SearchTimedOut();
        }
    }

    private static int PieceScore(int piece, int square)
    {
        if (piece == 0) return 0;
        int role = XiangqiRules.Role(piece);
        int sign = piece > 0 ? 1 : -1;
        if (XiangqiRules.Covered(piece)) return sign * (role == 5 || role == 6 ? 10 : 0);
        return sign * (Values[role] + Placement(role, square, piece > 0));
    }

    private static int Placement(int role, int square, bool red)
    {
        int center = 4 - Math.Abs(square % 9 - 4);
        int rank = red ? 9 - square / 9 : square / 9;
        switch (role)
        {
            case 1: return -8 * rank;
            case 2: return 24 + 4 * center + 3 * Math.Min(rank, 9 - rank);
            case 3: return 25 + 4 * center + 4 * Math.Min(rank, 9 - rank);
            case 4: return 30 + 8 * center + 8 * Math.Min(rank, 9 - rank);
            case 5: return 32 + 4 * center + 4 * rank;
            case 6: return 24 + 5 * center + 5 * Math.Min(rank, 9 - rank);
            case 7: return rank < 5 ? 14 + 4 * rank : 65 + 5 * center + 6 * Math.Min(rank - 5, 3);
            default: return 0;
        }
    }
}

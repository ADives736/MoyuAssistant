using System;
using System.Collections.Generic;

public struct XiangqiMove
{
    public readonly int From;
    public readonly int To;

    public XiangqiMove(int from, int to)
    {
        From = from;
        To = to;
    }
}

public static class XiangqiRules
{
    private const int Width = 9;
    private const int Height = 10;
    private const int General = 1;
    private const int Advisor = 2;
    private const int Elephant = 3;
    private const int Horse = 4;
    private const int Chariot = 5;
    private const int Cannon = 6;
    private const int Soldier = 7;
    private const int CoveredOffset = 10;

    private static readonly int[] StraightX = { 1, -1, 0, 0 };
    private static readonly int[] StraightY = { 0, 0, 1, -1 };
    private static readonly int[] DiagonalX = { 1, 1, -1, -1 };
    private static readonly int[] DiagonalY = { 1, -1, 1, -1 };
    private static readonly int[] HorseX = { 2, 2, -2, -2, 1, -1, 1, -1 };
    private static readonly int[] HorseY = { 1, -1, 1, -1, 2, 2, -2, -2 };

    public static int[] Initial()
    {
        var board = new int[Width * Height];
        int[] back = { Chariot, Horse, Elephant, Advisor, General, Advisor, Elephant, Horse, Chariot };
        for (int x = 0; x < Width; x++)
        {
            board[Square(x, 0)] = -back[x];
            board[Square(x, 9)] = back[x];
        }
        board[Square(1, 2)] = board[Square(7, 2)] = -Cannon;
        board[Square(1, 7)] = board[Square(7, 7)] = Cannon;
        for (int x = 0; x < Width; x += 2)
        {
            board[Square(x, 3)] = -Soldier;
            board[Square(x, 6)] = Soldier;
        }
        return board;
    }

    public static bool Covered(int piece)
    {
        int value = Math.Abs(piece);
        return value >= CoveredOffset + Advisor && value <= CoveredOffset + Soldier;
    }

    public static int Role(int piece)
    {
        return Math.Abs(piece) - (Covered(piece) ? CoveredOffset : 0);
    }

    public static List<XiangqiMove> Legal(int[] board, bool red, bool jieqi = false)
    {
        var moves = new List<XiangqiMove>(48);
        int side = red ? 1 : -1;
        int general = Array.IndexOf(board, side * General);
        if (general < 0) return moves;

        for (int from = 0; from < board.Length; from++)
        {
            int piece = board[from] * side;
            if (piece <= 0) continue;
            if (jieqi) piece = Role(piece);
            int x = from % Width, y = from / Width;
            switch (piece)
            {
                case General:
                case Advisor:
                    int[] offsetX = piece == General ? StraightX : DiagonalX;
                    int[] offsetY = piece == General ? StraightY : DiagonalY;
                    bool freeAdvisor = jieqi && piece == Advisor && !Covered(board[from]);
                    for (int i = 0; i < offsetX.Length; i++)
                    {
                        int toX = x + offsetX[i], toY = y + offsetY[i];
                        if (freeAdvisor ? OnBoard(toX, toY) : InPalace(toX, toY, red))
                            AddLegal(board, moves, side, general, from, Square(toX, toY), jieqi);
                    }
                    break;
                case Elephant:
                    bool freeElephant = jieqi && !Covered(board[from]);
                    for (int i = 0; i < DiagonalX.Length; i++)
                    {
                        int dx = DiagonalX[i], dy = DiagonalY[i];
                        int toX = x + 2 * dx, toY = y + 2 * dy;
                        if (OnBoard(toX, toY) && (freeElephant || !CrossedRiver(toY, red)) &&
                            board[Square(x + dx, y + dy)] == 0)
                            AddLegal(board, moves, side, general, from, Square(toX, toY), jieqi);
                    }
                    break;
                case Horse:
                    for (int i = 0; i < HorseX.Length; i++)
                    {
                        int dx = HorseX[i], dy = HorseY[i];
                        int toX = x + dx, toY = y + dy;
                        if (OnBoard(toX, toY) && board[Square(x + dx / 2, y + dy / 2)] == 0)
                            AddLegal(board, moves, side, general, from, Square(toX, toY), jieqi);
                    }
                    break;
                case Chariot:
                case Cannon:
                    AddStraightMoves(board, moves, side, general, from, x, y, piece == Cannon, jieqi);
                    break;
                case Soldier:
                    if (OnBoard(x, y - side))
                        AddLegal(board, moves, side, general, from, Square(x, y - side), jieqi);
                    if (CrossedRiver(y, red))
                    {
                        if (x > 0) AddLegal(board, moves, side, general, from, from - 1, jieqi);
                        if (x < Width - 1) AddLegal(board, moves, side, general, from, from + 1, jieqi);
                    }
                    break;
            }
        }
        return moves;
    }

    public static bool InCheck(int[] board, bool red, bool jieqi = false)
    {
        int side = red ? 1 : -1;
        int general = Array.IndexOf(board, side * General);
        return general < 0 || InCheck(board, side, general, jieqi);
    }

    public static int Apply(int[] board, XiangqiMove move)
    {
        int captured = board[move.To];
        board[move.To] = board[move.From];
        board[move.From] = 0;
        return captured;
    }

    public static void Undo(int[] board, XiangqiMove move, int captured)
    {
        board[move.From] = board[move.To];
        board[move.To] = captured;
    }

    private static void AddStraightMoves(int[] board, List<XiangqiMove> moves, int side,
        int general, int from, int x, int y, bool cannon, bool jieqi)
    {
        for (int i = 0; i < StraightX.Length; i++)
        {
            int dx = StraightX[i], dy = StraightY[i];
            bool screen = false;
            for (int toX = x + dx, toY = y + dy; OnBoard(toX, toY); toX += dx, toY += dy)
            {
                int to = Square(toX, toY);
                bool occupied = board[to] != 0;
                if (cannon && !screen && occupied)
                {
                    screen = true;
                    continue;
                }
                if (!screen || occupied) AddLegal(board, moves, side, general, from, to, jieqi);
                if (occupied) break;
            }
        }
    }

    private static void AddLegal(int[] board, List<XiangqiMove> moves, int side,
        int general, int from, int to, bool jieqi)
    {
        int target = board[to] * side;
        if (target > 0 || target == -General) return;

        var move = new XiangqiMove(from, to);
        int captured = Apply(board, move);
        bool leavesGeneralInCheck = InCheck(board, side, from == general ? to : general, jieqi);
        Undo(board, move, captured);
        if (!leavesGeneralInCheck) moves.Add(move);
    }

    private static bool InCheck(int[] board, int side, int general, bool jieqi)
    {
        int x = general % Width, y = general / Width;
        bool enemyRed = side < 0;
        bool enemyPalace = InPalace(x, y, enemyRed);

        for (int i = 0; i < StraightX.Length; i++)
        {
            int dx = StraightX[i], dy = StraightY[i];
            bool screen = false;
            for (int fromX = x + dx, fromY = y + dy; OnBoard(fromX, fromY); fromX += dx, fromY += dy)
            {
                int piece = board[Square(fromX, fromY)] * -side;
                if (piece == 0) continue;
                if (jieqi && piece > 0) piece = Role(piece);
                if (screen)
                {
                    if (piece == Cannon) return true;
                    break;
                }
                if (piece == Chariot) return true;
                if (piece == General && (dx == 0 ||
                    (enemyPalace && fromX == x + dx && fromY == y + dy))) return true;
                screen = true;
            }
        }

        if (OnBoard(x, y - side) && AttacksAs(board[Square(x, y - side)], -side, Soldier, jieqi)) return true;
        if (CrossedRiver(y, enemyRed) &&
            ((x > 0 && AttacksAs(board[general - 1], -side, Soldier, jieqi)) ||
             (x < Width - 1 && AttacksAs(board[general + 1], -side, Soldier, jieqi)))) return true;

        for (int i = 0; i < HorseX.Length; i++)
        {
            int dx = HorseX[i], dy = HorseY[i];
            int fromX = x + dx, fromY = y + dy;
            if (OnBoard(fromX, fromY) && AttacksAs(board[Square(fromX, fromY)], -side, Horse, jieqi) &&
                board[Square(fromX - dx / 2, fromY - dy / 2)] == 0) return true;
        }

        bool enemyHalf = !CrossedRiver(y, enemyRed);
        if (enemyHalf || jieqi)
        {
            for (int i = 0; i < DiagonalX.Length; i++)
            {
                int dx = DiagonalX[i], dy = DiagonalY[i];
                int eyeX = x + dx, eyeY = y + dy;
                if (OnBoard(eyeX, eyeY) &&
                    (enemyPalace ? AttacksAs(board[Square(eyeX, eyeY)], -side, Advisor, jieqi)
                                 : jieqi && board[Square(eyeX, eyeY)] == -side * Advisor))
                    return true;
                int fromX = eyeX + dx, fromY = eyeY + dy;
                if (OnBoard(fromX, fromY) && board[Square(eyeX, eyeY)] == 0 &&
                    (enemyHalf ? AttacksAs(board[Square(fromX, fromY)], -side, Elephant, jieqi)
                               : board[Square(fromX, fromY)] == -side * Elephant)) return true;
            }
        }
        return false;
    }

    private static bool AttacksAs(int piece, int side, int role, bool jieqi)
    {
        return piece == side * role || (jieqi && piece == side * (CoveredOffset + role));
    }

    private static bool OnBoard(int x, int y)
    {
        return x >= 0 && x < Width && y >= 0 && y < Height;
    }

    private static bool InPalace(int x, int y, bool red)
    {
        return x >= 3 && x <= 5 && (red ? y >= 7 && y <= 9 : y >= 0 && y <= 2);
    }

    private static bool CrossedRiver(int y, bool red)
    {
        return red ? y < 5 : y >= 5;
    }

    private static int Square(int x, int y)
    {
        return y * Width + x;
    }
}

using System;
using System.Collections.Generic;

public static class JieqiRulesTests
{
    private static int At(int x, int y) { return y * 9 + x; }

    private static void Need(bool ok, string name)
    {
        if (!ok) throw new Exception("Jieqi " + name);
    }

    private static int[] Board()
    {
        var board = new int[90];
        board[At(4, 9)] = 1;
        board[At(3, 0)] = -1;
        return board;
    }

    private static void Put(int[] board, int x, int y, int piece)
    {
        board[At(x, y)] = piece;
    }

    private static bool Has(List<XiangqiMove> moves, int fx, int fy, int tx, int ty)
    {
        int from = At(fx, fy), to = At(tx, ty);
        for (int i = 0; i < moves.Count; i++)
            if (moves[i].From == from && moves[i].To == to) return true;
        return false;
    }

    private static void Move(List<XiangqiMove> moves, int fx, int fy, int tx, int ty, string name)
    {
        Need(Has(moves, fx, fy, tx, ty), name);
    }

    private static void NoMove(List<XiangqiMove> moves, int fx, int fy, int tx, int ty, string name)
    {
        Need(!Has(moves, fx, fy, tx, ty), name);
    }

    private static void PieceEncoding()
    {
        Need(!XiangqiRules.Covered(0), "empty square is not covered");
        Need(!XiangqiRules.Covered(1) && !XiangqiRules.Covered(-7), "ordinary piece is not covered");
        Need(!XiangqiRules.Covered(11) && !XiangqiRules.Covered(18), "outside covered range");
        for (int role = 2; role <= 7; role++)
        {
            Need(XiangqiRules.Covered(10 + role), "positive covered role " + role);
            Need(XiangqiRules.Covered(-(10 + role)), "negative covered role " + role);
            Need(XiangqiRules.Role(10 + role) == role, "positive covered decode " + role);
            Need(XiangqiRules.Role(-(10 + role)) == role, "negative covered decode " + role);
            Need(XiangqiRules.Role(role) == role, "ordinary decode " + role);
            Need(XiangqiRules.Role(-role) == role, "negative ordinary decode " + role);
        }
        Need(XiangqiRules.Role(0) == 0, "empty square role");
    }

    private static void CoveredOpening()
    {
        int[] board = XiangqiRules.Initial();
        for (int i = 0; i < board.Length; i++)
        {
            int piece = board[i];
            int role = Math.Abs(piece);
            if (role >= 2 && role <= 7)
                board[i] = (piece < 0 ? -1 : 1) * (10 + role);
        }

        List<XiangqiMove> red = XiangqiRules.Legal(board, true, true);
        Move(red, 1, 9, 0, 7, "covered red horse opening move");
        Move(red, 0, 9, 0, 8, "covered red rook opening move");
        Move(red, 1, 7, 1, 6, "covered red cannon opening move");
        Move(red, 0, 6, 0, 5, "covered red soldier opening move");
        Move(red, 3, 9, 4, 8, "covered red advisor opening move");
        Move(red, 2, 9, 0, 7, "covered red elephant opening move");

        List<XiangqiMove> black = XiangqiRules.Legal(board, false, true);
        Move(black, 1, 0, 0, 2, "covered black horse opening move");
        Move(black, 0, 0, 0, 1, "covered black rook opening move");
        Move(black, 1, 2, 1, 3, "covered black cannon opening move");
        Move(black, 0, 3, 0, 4, "covered black soldier opening move");
        Move(black, 3, 0, 4, 1, "covered black advisor opening move");
        NoMove(black, 3, 0, 2, 1, "covered black advisor cannot leave palace");
        Move(black, 2, 0, 0, 2, "covered black elephant opening move");
    }

    private static void CoveredSoldierHorseAndCannon()
    {
        int[] board = Board();
        Put(board, 0, 6, 17);
        List<XiangqiMove> moves = XiangqiRules.Legal(board, true, true);
        Move(moves, 0, 6, 0, 5, "covered red soldier forward");
        NoMove(moves, 0, 6, 1, 6, "covered soldier sideways before river");
        NoMove(XiangqiRules.Legal(board, true), 0, 6, 0, 5, "covered piece requires jieqi mode");

        board = Board();
        Put(board, 0, 4, 17);
        moves = XiangqiRules.Legal(board, true, true);
        Move(moves, 0, 4, 0, 3, "covered red soldier forward after river");
        Move(moves, 0, 4, 1, 4, "covered red soldier sideways after river");
        NoMove(moves, 0, 4, 0, 5, "covered red soldier cannot retreat");

        board = Board();
        Put(board, 4, 5, 14);
        moves = XiangqiRules.Legal(board, true, true);
        Move(moves, 4, 5, 3, 3, "covered horse with open leg");
        Put(board, 4, 4, 7);
        moves = XiangqiRules.Legal(board, true, true);
        NoMove(moves, 4, 5, 3, 3, "covered horse blocked leg");

        board = Board();
        Put(board, 0, 5, 16);
        Put(board, 0, 4, 7);
        Put(board, 0, 2, -7);
        moves = XiangqiRules.Legal(board, true, true);
        Move(moves, 0, 5, 0, 2, "covered cannon captures across one screen");
        NoMove(moves, 0, 5, 0, 3, "covered cannon cannot move beyond screen");
        Put(board, 0, 4, 0);
        moves = XiangqiRules.Legal(board, true, true);
        Move(moves, 0, 5, 0, 3, "covered cannon quiet move without screen");
    }

    private static void AdvisorsAndElephants()
    {
        int[] board = Board();
        Put(board, 1, 5, 12);
        List<XiangqiMove> moves = XiangqiRules.Legal(board, true, true);
        NoMove(moves, 1, 5, 2, 4, "covered advisor stays in palace");
        Put(board, 1, 5, 2);
        moves = XiangqiRules.Legal(board, true, true);
        Move(moves, 1, 5, 2, 4, "visible advisor moves diagonally outside palace");

        board = Board();
        Put(board, 3, 7, 12);
        moves = XiangqiRules.Legal(board, true, true);
        Move(moves, 3, 7, 4, 8, "covered advisor moves inside palace");

        board = Board();
        Put(board, 2, 7, 13);
        Put(board, 3, 6, 7);
        moves = XiangqiRules.Legal(board, true, true);
        Move(moves, 2, 7, 0, 5, "covered elephant stays on own half");
        NoMove(moves, 2, 7, 4, 5, "covered elephant eye blocked");

        board = Board();
        Put(board, 2, 5, 13);
        moves = XiangqiRules.Legal(board, true, true);
        NoMove(moves, 2, 5, 4, 3, "covered elephant cannot cross river");
        Put(board, 2, 5, 3);
        moves = XiangqiRules.Legal(board, true, true);
        Move(moves, 2, 5, 4, 3, "visible elephant can fly across river");
        Put(board, 3, 4, 7);
        moves = XiangqiRules.Legal(board, true, true);
        NoMove(moves, 2, 5, 4, 3, "visible elephant requires clear eye");
    }

    private static void CoveredPiecesGiveCheck()
    {
        int[] board = Board();
        Put(board, 3, 1, 17);
        Need(XiangqiRules.InCheck(board, false, true), "covered soldier gives check");
        Need(!XiangqiRules.InCheck(board, false), "covered soldier ignored outside jieqi mode");

        board = Board();
        Put(board, 2, 2, 14);
        Need(XiangqiRules.InCheck(board, false, true), "covered horse gives check");
        Put(board, 2, 1, 7);
        Need(!XiangqiRules.InCheck(board, false, true), "covered horse check stopped by leg");

        board = Board();
        Put(board, 1, 2, 3);
        Need(XiangqiRules.InCheck(board, false, true), "visible elephant gives long-range check");
        Put(board, 2, 1, 7);
        Need(!XiangqiRules.InCheck(board, false, true), "visible elephant check stopped by eye");

        board = new int[90];
        Put(board, 3, 9, 1);
        Put(board, 4, 0, -1);
        Put(board, 4, 7, 16);
        Put(board, 4, 4, 7);
        Need(XiangqiRules.InCheck(board, false, true), "covered cannon gives check over one screen");
        Put(board, 4, 5, 7);
        Need(!XiangqiRules.InCheck(board, false, true), "second screen stops covered cannon check");
    }

    private static void FacingGeneralsAndBlocking()
    {
        int[] board = new int[90];
        Put(board, 4, 9, 1);
        Put(board, 4, 0, -1);
        Need(XiangqiRules.InCheck(board, true, true), "facing generals check red");
        Need(XiangqiRules.InCheck(board, false, true), "facing generals check black");

        Put(board, 4, 5, 17);
        Need(!XiangqiRules.InCheck(board, true, true), "covered piece blocks facing generals for red");
        Need(!XiangqiRules.InCheck(board, false, true), "covered piece blocks facing generals for black");

        Put(board, 4, 5, 0);
        List<XiangqiMove> moves = XiangqiRules.Legal(board, true, true);
        Need(moves.Count > 0, "facing general can evade");
        for (int i = 0; i < moves.Count; i++)
        {
            int captured = XiangqiRules.Apply(board, moves[i]);
            Need(!XiangqiRules.InCheck(board, true, true), "legal move evades facing generals");
            XiangqiRules.Undo(board, moves[i], captured);
        }
    }

    public static void Run()
    {
        PieceEncoding();
        CoveredOpening();
        CoveredSoldierHorseAndCannon();
        AdvisorsAndElephants();
        CoveredPiecesGiveCheck();
        FacingGeneralsAndBlocking();
    }
}

using System;
using System.Collections.Generic;

sealed class ReversiMatch
{
    public sealed class Step
    {
        public bool Black;
        public int Square;
        public ulong Flips;
        public int FlippedCount;
        public ulong BeforeBlack, BeforeWhite;
        public bool BeforeTurn;
        public bool OpponentPassed;
        public string Name;
    }

    public readonly List<Step> Steps = new List<Step>();
    public ulong Black { get; private set; }
    public ulong White { get; private set; }
    public bool BlackTurn { get; private set; }
    public ulong Legal { get; private set; }
    public bool PassedLast { get; private set; }
    public string Result { get; private set; }
    public bool Over { get { return Result != null; } }
    public int BlackCount { get { return ReversiRules.PopCount(Black); } }
    public int WhiteCount { get { return ReversiRules.PopCount(White); } }
    public int EmptyCount { get { return 64 - BlackCount - WhiteCount; } }

    public ReversiMatch() : this(ReversiRules.InitialBlack, ReversiRules.InitialWhite, true) { }

    public ReversiMatch(ulong black, ulong white, bool blackTurn)
    {
        Black = black;
        White = white;
        BlackTurn = blackTurn;
        Inspect();
    }

    void Inspect()
    {
        PassedLast = false;
        ulong me = BlackTurn ? Black : White, opp = BlackTurn ? White : Black;
        ulong mine = ReversiRules.LegalMoves(me, opp);
        if (mine != 0)
        {
            Legal = mine;
            Result = null;
            return;
        }
        ulong theirs = ReversiRules.LegalMoves(opp, me);
        if (theirs != 0)
        {
            BlackTurn = !BlackTurn;
            Legal = theirs;
            PassedLast = true;
            Result = null;
            if (Steps.Count > 0)
                Steps[Steps.Count - 1].OpponentPassed = true;
            return;
        }
        Legal = 0;
        int b = BlackCount, w = WhiteCount;
        Result = b > w ? "黑方胜" : w > b ? "白方胜" : "平局";
    }

    public bool Allows(int sq)
    {
        return !Over && sq >= 0 && sq < 64 && (Legal & (1UL << sq)) != 0;
    }

    public int FlipCount(int sq)
    {
        return ReversiRules.PopCount(FlipsAt(sq));
    }

    public ulong FlipsAt(int sq)
    {
        if (!Allows(sq))
            return 0;
        return BlackTurn ? ReversiRules.Flips(Black, White, sq) : ReversiRules.Flips(White, Black, sq);
    }

    public bool Play(int sq)
    {
        if (!Allows(sq))
            return false;
        ulong flips = FlipsAt(sq);
        var step = new Step
        {
            Black = BlackTurn,
            Square = sq,
            Flips = flips,
            FlippedCount = ReversiRules.PopCount(flips),
            BeforeBlack = Black,
            BeforeWhite = White,
            BeforeTurn = BlackTurn,
            Name = ReversiRules.Coord(sq)
        };
        ulong b = Black, w = White;
        if (BlackTurn)
            ReversiRules.Apply(ref b, ref w, sq, flips);
        else
            ReversiRules.Apply(ref w, ref b, sq, flips);
        Black = b;
        White = w;
        BlackTurn = !BlackTurn;
        Steps.Add(step);
        Inspect();
        return true;
    }

    public bool CanUndo(bool playerBlack)
    {
        return Steps.Exists(s => s.Black == playerBlack);
    }

    // Roll back to the position before the player's most recent move.
    public bool UndoTurn(bool playerBlack)
    {
        if (!CanUndo(playerBlack))
            return false;
        while (Steps.Count > 0)
        {
            var step = Steps[Steps.Count - 1];
            Steps.RemoveAt(Steps.Count - 1);
            Black = step.BeforeBlack;
            White = step.BeforeWhite;
            BlackTurn = step.BeforeTurn;
            if (step.Black == playerBlack)
                break;
        }
        Inspect();
        return true;
    }
}

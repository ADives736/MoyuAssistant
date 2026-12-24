using System;

// 64-bit bitboards. Square = row * 8 + col, row 0 is rank 1 (top), col 0 is file A.
public static class ReversiRules
{
    public const ulong InitialBlack = (1UL << 28) | (1UL << 35);
    public const ulong InitialWhite = (1UL << 27) | (1UL << 36);
    public const ulong Corners = 0x8100000000000081UL;
    const ulong NotA = 0xFEFEFEFEFEFEFEFEUL;
    const ulong NotH = 0x7F7F7F7F7F7F7F7FUL;

    // E, W, S, N, SE, SW, NE, NW
    public static ulong Shift(ulong b, int dir)
    {
        switch (dir)
        {
            case 0: return (b & NotH) << 1;
            case 1: return (b & NotA) >> 1;
            case 2: return b << 8;
            case 3: return b >> 8;
            case 4: return (b & NotH) << 9;
            case 5: return (b & NotA) << 7;
            case 6: return (b & NotH) >> 7;
            default: return (b & NotA) >> 9;
        }
    }

    public static ulong LegalMoves(ulong me, ulong opp)
    {
        ulong empty = ~(me | opp);
        ulong moves = 0;
        for (int dir = 0; dir < 8; dir++)
        {
            ulong t = Shift(me, dir) & opp;
            for (int i = 0; i < 5; i++)
                t |= Shift(t, dir) & opp;
            moves |= Shift(t, dir) & empty;
        }
        return moves;
    }

    public static ulong Flips(ulong me, ulong opp, int sq)
    {
        if (sq < 0 || sq > 63)
            return 0;
        ulong bit = 1UL << sq;
        if (((me | opp) & bit) != 0)
            return 0;
        ulong total = 0;
        for (int dir = 0; dir < 8; dir++)
        {
            ulong line = 0;
            ulong c = Shift(bit, dir);
            while (c != 0 && (c & opp) != 0)
            {
                line |= c;
                c = Shift(c, dir);
            }
            if (c != 0 && (c & me) != 0)
                total |= line;
        }
        return total;
    }

    public static void Apply(ref ulong me, ref ulong opp, int sq, ulong flips)
    {
        ulong bit = 1UL << sq;
        me |= bit | flips;
        opp &= ~flips;
    }

    public static int PopCount(ulong x)
    {
        x = x - ((x >> 1) & 0x5555555555555555UL);
        x = (x & 0x3333333333333333UL) + ((x >> 2) & 0x3333333333333333UL);
        x = (x + (x >> 4)) & 0x0F0F0F0F0F0F0F0FUL;
        return (int)((x * 0x0101010101010101UL) >> 56);
    }

    // Index of the only set bit.
    public static int BitIndex(ulong singleBit)
    {
        return PopCount(singleBit - 1);
    }

    public static ulong Neighbors(ulong b)
    {
        ulong n = 0;
        for (int dir = 0; dir < 8; dir++)
            n |= Shift(b, dir);
        return n;
    }

    public static string Coord(int sq)
    {
        return ((char)('A' + sq % 8)).ToString() + (sq / 8 + 1).ToString();
    }
}

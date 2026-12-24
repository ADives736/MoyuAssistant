using System;
using System.Collections.Generic;
using System.Drawing;

sealed class LinkBoard
{
    static readonly Size[] LevelSizes = { new Size(8, 6), new Size(10, 8), new Size(12, 9) };
    static readonly int[] LevelPatterns = { 8, 10, 12 };
    readonly Random random;

    public int Cols { get; private set; }
    public int Rows { get; private set; }
    public int[] Tiles { get; private set; }
    public int Remaining
    {
        get
        {
            int count = 0;
            foreach (int tile in Tiles)
                if (tile >= 0) count++;
            return count;
        }
    }

    public LinkBoard(int level, Random random)
    {
        if (level < 0 || level >= LevelSizes.Length) throw new ArgumentOutOfRangeException("level");
        if (random == null) throw new ArgumentNullException("random");

        this.random = random;
        Cols = LevelSizes[level].Width;
        Rows = LevelSizes[level].Height;
        Tiles = new int[Cols * Rows];

        int patterns = LevelPatterns[level];
        int start = random.Next(patterns);
        for (int i = 0; i < Tiles.Length; i += 2)
            Tiles[i] = Tiles[i + 1] = (start + i / 2) % patterns;
        Shuffle();
    }

    public LinkBoard(int cols, int rows, int[] tiles, Random random)
    {
        if (cols <= 0) throw new ArgumentOutOfRangeException("cols");
        if (rows <= 0) throw new ArgumentOutOfRangeException("rows");
        if (tiles == null) throw new ArgumentNullException("tiles");
        if (random == null) throw new ArgumentNullException("random");
        if ((long)cols * rows != tiles.Length) throw new ArgumentException("Tile count must match board size.", "tiles");
        foreach (int tile in tiles)
            if (tile < -1 || tile >= 12) throw new ArgumentOutOfRangeException("tiles");

        this.random = random;
        Cols = cols;
        Rows = rows;
        Tiles = (int[])tiles.Clone();
    }

    public Point[] Path(int a, int b)
    {
        if (a < 0 || b < 0 || a >= Tiles.Length || b >= Tiles.Length || a == b ||
            Tiles[a] < 0 || Tiles[a] != Tiles[b]) return null;
        return FindPath(a, b);
    }

    Point[] FindPath(int a, int b)
    {
        var from = new Point(a % Cols, a / Cols);
        var to = new Point(b % Cols, b / Cols);
        if ((from.X == to.X || from.Y == to.Y) && ClearSegment(from, to, to))
            return new[] { from, to };

        if (from.X != to.X && from.Y != to.Y)
        {
            var corner = new Point(to.X, from.Y);
            if (ClearSegment(from, corner, to) && ClearSegment(corner, to, to))
                return new[] { from, corner, to };

            corner = new Point(from.X, to.Y);
            if (ClearSegment(from, corner, to) && ClearSegment(corner, to, to))
                return new[] { from, corner, to };
        }

        int bestLength = int.MaxValue;
        Point firstCorner = Point.Empty, secondCorner = Point.Empty;
        // Check each possible middle segment, including the empty ring outside the board.
        if (from.X != to.X)
        {
            for (int y = -1; y <= Rows; y++)
            {
                if (y == from.Y || y == to.Y) continue;
                ConsiderPath(from, new Point(from.X, y), new Point(to.X, y), to,
                    ref bestLength, ref firstCorner, ref secondCorner);
            }
        }
        if (from.Y != to.Y)
        {
            for (int x = -1; x <= Cols; x++)
            {
                if (x == from.X || x == to.X) continue;
                ConsiderPath(from, new Point(x, from.Y), new Point(x, to.Y), to,
                    ref bestLength, ref firstCorner, ref secondCorner);
            }
        }

        return bestLength == int.MaxValue ? null : new[] { from, firstCorner, secondCorner, to };
    }

    void ConsiderPath(Point from, Point first, Point second, Point to,
        ref int bestLength, ref Point firstCorner, ref Point secondCorner)
    {
        int length = Math.Abs(first.X - from.X) + Math.Abs(first.Y - from.Y) +
            Math.Abs(second.X - first.X) + Math.Abs(second.Y - first.Y) +
            Math.Abs(to.X - second.X) + Math.Abs(to.Y - second.Y);
        if (length >= bestLength || !ClearSegment(from, first, to) ||
            !ClearSegment(first, second, to) || !ClearSegment(second, to, to)) return;

        bestLength = length;
        firstCorner = first;
        secondCorner = second;
    }

    bool ClearSegment(Point from, Point to, Point target)
    {
        int dx = Math.Sign(to.X - from.X), dy = Math.Sign(to.Y - from.Y);
        while (from != to)
        {
            from.Offset(dx, dy);
            if (from != target && from.X >= 0 && from.X < Cols && from.Y >= 0 && from.Y < Rows &&
                Tiles[from.Y * Cols + from.X] >= 0) return false;
        }
        return true;
    }

    public bool FindPair(out int a, out int b)
    {
        return FindPair(true, out a, out b);
    }

    bool FindPair(bool matching, out int a, out int b)
    {
        for (int i = 0; i < Tiles.Length; i++)
        {
            if (Tiles[i] < 0) continue;
            for (int j = i + 1; j < Tiles.Length; j++)
            {
                if (Tiles[j] < 0 || (matching && Tiles[i] != Tiles[j]) || FindPath(i, j) == null) continue;
                a = i;
                b = j;
                return true;
            }
        }
        a = b = -1;
        return false;
    }

    public bool Match(int a, int b)
    {
        if (Path(a, b) == null) return false;
        Tiles[a] = Tiles[b] = -1;
        return true;
    }

    public void Shuffle()
    {
        var occupied = new List<int>();
        for (int i = 0; i < Tiles.Length; i++)
            if (Tiles[i] >= 0) occupied.Add(i);

        for (int i = occupied.Count - 1; i > 0; i--)
            Swap(occupied[i], occupied[random.Next(i + 1)]);

        int a, b;
        if (FindPair(out a, out b)) return;

        // A playable board always has a duplicate and two geometrically linkable tiles.
        foreach (int index in occupied)
        {
            int pattern = Tiles[index];
            if (Array.IndexOf(Tiles, pattern, index + 1) < 0) continue;
            if (!FindPair(false, out a, out b)) return;

            Swap(index, a);
            foreach (int mate in occupied)
            {
                if (mate == a || Tiles[mate] != pattern) continue;
                Swap(mate, b);
                return;
            }
        }
    }

    void Swap(int a, int b)
    {
        int first = Tiles[a];
        Tiles[a] = Tiles[b];
        Tiles[b] = first;
    }
}

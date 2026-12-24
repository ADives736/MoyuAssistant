using System;
using System.Drawing;

public static class LinkBoardTests {
    public static void Run() {
        TestLevels();
        TestPaths();
        TestMatching();
        TestDeadlockAndShuffle();
        TestRandomClears();
    }

    static void Check(bool ok, string name) {
        if (!ok) throw new Exception("LinkBoard " + name);
    }

    static LinkBoard Board(int cols, int rows, int[] tiles) {
        return new LinkBoard(cols, rows, tiles, new Random(7341));
    }

    static LinkBoard SealedBoard() {
        return Board(4, 4, new int[] {
            1, 3, 4, 2,
            5, 7, 8, 6,
            6, 8, 7, 5,
            2, 4, 3, 1
        });
    }

    static void TestLevels() {
        int[] cols = new int[] { 8, 10, 12 };
        int[] rows = new int[] { 6, 8, 9 };
        int[] patterns = new int[] { 8, 10, 12 };
        for (int level = 0; level < 3; level++) {
            LinkBoard board = new LinkBoard(level, new Random(100 + level));
            Check(board.Cols == cols[level] && board.Rows == rows[level], "level dimensions " + level);
            Check(board.Tiles != null && board.Tiles.Length == cols[level] * rows[level], "level tile count " + level);
            Check(board.Remaining == board.Tiles.Length, "level starts full " + level);
            int[] counts = new int[12];
            for (int i = 0; i < board.Tiles.Length; i++) {
                int tile = board.Tiles[i];
                Check(tile >= 0 && tile < patterns[level], "level tile range " + level);
                counts[tile]++;
            }
            for (int tile = 0; tile < patterns[level]; tile++)
                Check(counts[tile] > 0 && counts[tile] % 2 == 0, "level pairs " + level);

            int a, b;
            int[] before = (int[])board.Tiles.Clone();
            Check(board.FindPair(out a, out b), "level opening pair " + level);
            Check(Equal(before, board.Tiles), "find pair does not mutate " + level);
            Check(IsPair(board, a, b), "level opening pair valid " + level);
            ValidatePath(board, a, b, board.Path(a, b), 2, "level opening route " + level);
        }
    }

    static void TestPaths() {
        LinkBoard adjacent = Board(3, 3, new int[] {
            0, 0, -1,
            -1, -1, -1,
            -1, -1, -1
        });
        ValidatePath(adjacent, 0, 1, adjacent.Path(0, 1), 0, "straight path");

        // The direct horizontal route is blocked; one corner through (0,1) is open.
        LinkBoard oneTurn = Board(3, 3, new int[] {
            0, 1, -1,
            -1, 0, -1,
            -1, -1, -1
        });
        ValidatePath(oneTurn, 0, 4, oneTurn.Path(0, 4), 1, "one turn around blocker");

        // Both inward exits from (0,0) are blocked, so the legal route uses the outer ring.
        LinkBoard twoTurns = Board(3, 3, new int[] {
            0, 1, -1,
            1, 1, -1,
            -1, -1, 0
        });
        ValidatePath(twoTurns, 0, 8, twoTurns.Path(0, 8), 2, "two turns on outer ring");
        Check(twoTurns.Path(0, 8).Length == 4, "outer ring uses two turns");

        // A corridor connects the pair only with three turns (right, down, right, down).
        LinkBoard threeTurns = Board(5, 5, new int[] {
            1, 1, 1, 1, 1,
            1, 0,-1, 1, 1,
            1, 1,-1,-1, 1,
            1, 1, 1, 0, 1,
            1, 1, 1, 1, 1
        });
        Check(threeTurns.Path(6, 18) == null, "third turn not allowed");

        // A filled neighborhood isolates the center tile, including from the outer ring.
        LinkBoard blocked = SealedBoard();
        Check(blocked.Path(5, 10) == null, "obstacles block route");
        Check(blocked.Path(5, 5) == null, "same endpoint rejected");
        Check(blocked.Path(-1, 10) == null && blocked.Path(5, 16) == null, "invalid endpoint rejected");

        LinkBoard mismatch = Board(2, 2, new int[] { 0, 1, 1, 0 });
        Check(mismatch.Path(0, 1) == null, "different tiles rejected");
        LinkBoard empty = Board(3, 2, new int[] { 0, 0, 1, 1, -1, -1 });
        Check(empty.Path(0, 4) == null, "empty endpoint rejected");
    }

    static void TestMatching() {
        LinkBoard board = Board(2, 2, new int[] { 0, 0, 1, 1 });
        int[] before = (int[])board.Tiles.Clone();
        Check(!board.Match(0, 3), "mismatched match rejected");
        Check(board.Remaining == 4 && Equal(before, board.Tiles), "rejected match unchanged");
        Check(!board.Match(0, 0), "same index match rejected");
        Check(!board.Match(-1, 1) && !board.Match(0, 4), "invalid match indices rejected");

        Check(board.Match(0, 1), "adjacent match accepted");
        Check(board.Remaining == 2 && board.Tiles[0] == -1 && board.Tiles[1] == -1, "matched tiles removed");
        Check(board.Tiles[2] == 1 && board.Tiles[3] == 1, "match does not rearrange remaining tiles");
        Check(board.Match(2, 3) && board.Remaining == 0, "last pair clears board");

        LinkBoard blocked = SealedBoard();
        int[] blockedBefore = (int[])blocked.Tiles.Clone();
        Check(!blocked.Match(5, 10), "obstructed match rejected");
        Check(blocked.Remaining == 16 && Equal(blockedBefore, blocked.Tiles), "obstructed match unchanged");
    }

    static void TestDeadlockAndShuffle() {
        LinkBoard deadlock = SealedBoard();
        int a, b;
        Check(deadlock.Remaining == 16, "deadlock starts full");
        Check(deadlock.Path(5, 10) == null, "deadlock pair obstructed");
        Check(!deadlock.FindPair(out a, out b), "deadlock detected");

        int[] before = (int[])deadlock.Tiles.Clone();
        int[] counts = Histogram(before);
        deadlock.Shuffle();
        Check(deadlock.Remaining == before.Length, "shuffle keeps remaining count");
        Check(Equal(counts, Histogram(deadlock.Tiles)), "shuffle keeps tile counts");
        Check(deadlock.FindPair(out a, out b), "shuffle restores a legal pair");
        ValidatePath(deadlock, a, b, deadlock.Path(a, b), 2, "shuffled pair route");

        LinkBoard withHoles = Board(4, 3, new int[] {
            0, 1, 0, 2,
            3, 3, 4, -1,
            4, 1, 2, -1
        });
        int[] holesBefore = (int[])withHoles.Tiles.Clone();
        int holeCount = Count(holesBefore, -1);
        withHoles.Shuffle();
        Check(Count(withHoles.Tiles, -1) == holeCount, "shuffle keeps empty count");
        for (int i = 0; i < withHoles.Tiles.Length; i++)
            if (holesBefore[i] == -1) Check(withHoles.Tiles[i] == -1, "shuffle keeps empty position");
        Check(Equal(Histogram(holesBefore), Histogram(withHoles.Tiles)), "shuffle with holes keeps tile counts");
        Check(withHoles.FindPair(out a, out b), "shuffle with holes has a pair");
    }

    static void TestRandomClears() {
        for (int level = 0; level < 3; level++) {
            for (int seed = 0; seed < 6; seed++) {
                LinkBoard board = new LinkBoard(level, new Random(7000 + level * 31 + seed));
                int steps = 0;
                while (board.Remaining > 0) {
                    int a, b;
                    if (!board.FindPair(out a, out b)) {
                        board.Shuffle();
                        Check(board.FindPair(out a, out b), "shuffle resolves play deadlock");
                    }
                    Check(IsPair(board, a, b), "play finds equal tiles");
                    ValidatePath(board, a, b, board.Path(a, b), 2, "play route");

                    int[] before = (int[])board.Tiles.Clone();
                    int oldRemaining = board.Remaining;
                    Check(board.Match(a, b), "play match accepted");
                    Check(board.Remaining == oldRemaining - 2, "play removes exactly two");
                    Check(board.Tiles[a] == -1 && board.Tiles[b] == -1, "play removes selected pair");
                    for (int i = 0; i < before.Length; i++)
                        if (i != a && i != b) Check(board.Tiles[i] == before[i], "play keeps other tile positions");

                    steps++;
                    Check(steps <= board.Tiles.Length / 2, "play terminates within pair count");
                }
                Check(steps == board.Tiles.Length / 2, "random board fully cleared");
            }
        }
    }

    static bool IsPair(LinkBoard board, int a, int b) {
        return a >= 0 && b >= 0 && a < board.Tiles.Length && b < board.Tiles.Length &&
            a != b && board.Tiles[a] >= 0 && board.Tiles[a] == board.Tiles[b];
    }

    static void ValidatePath(LinkBoard board, int a, int b, Point[] path, int maxTurns, string name) {
        Check(path != null && path.Length >= 2, name + " exists");
        Point start = new Point(a % board.Cols, a / board.Cols);
        Point end = new Point(b % board.Cols, b / board.Cols);
        Check(path[0].Equals(start) && path[path.Length - 1].Equals(end), name + " endpoints");
        int turns = 0;
        int lastDirection = -1;
        for (int i = 0; i < path.Length; i++) {
            Point p = path[i];
            Check(p.X >= -1 && p.X <= board.Cols && p.Y >= -1 && p.Y <= board.Rows, name + " within outer ring");
            if (i == 0) continue;
            Point previous = path[i - 1];
            Check(previous.X == p.X || previous.Y == p.Y, name + " orthogonal segments");
            Check(!previous.Equals(p), name + " nonempty segments");
            int direction = previous.X == p.X ? 1 : 0;
            if (lastDirection >= 0 && direction != lastDirection) turns++;
            lastDirection = direction;

            int dx = Math.Sign(p.X - previous.X);
            int dy = Math.Sign(p.Y - previous.Y);
            int x = previous.X;
            int y = previous.Y;
            while (x != p.X || y != p.Y) {
                x += dx;
                y += dy;
                if ((x == start.X && y == start.Y) || (x == end.X && y == end.Y)) continue;
                if (x >= 0 && x < board.Cols && y >= 0 && y < board.Rows)
                    Check(board.Tiles[y * board.Cols + x] == -1, name + " clear of obstacles");
            }
        }
        Check(turns <= maxTurns, name + " turn limit");
    }

    static int[] Histogram(int[] tiles) {
        int[] counts = new int[13];
        for (int i = 0; i < tiles.Length; i++) counts[tiles[i] + 1]++;
        return counts;
    }

    static int Count(int[] values, int target) {
        int result = 0;
        for (int i = 0; i < values.Length; i++) if (values[i] == target) result++;
        return result;
    }

    static bool Equal(int[] a, int[] b) {
        if (a == null || b == null || a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }
}

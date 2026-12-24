using System;

public static class SudokuPuzzleTests {
    const int FullMask = 0x3FE;

    public static void Run() {
        int[] minimum = {40, 32, 25};
        int[] maximum = {45, 36, 30};
        int[][] samples = new int[3][];

        for (int level = 0; level < 3; level++) {
            for (int sample = 0; sample < 3; sample++) {
                int seed = 7141 + level * 101 + sample * 37;
                SudokuPuzzle puzzle = new SudokuPuzzle(level, new Random(seed));
                Check(puzzle != null, "constructor returned null");
                Check(puzzle.Level == level, "level was not retained");
                Check(puzzle.Given != null && puzzle.Given.Length == 81, "given length");
                Check(puzzle.Solution != null && puzzle.Solution.Length == 81, "solution length");

                int clues = 0;
                for (int i = 0; i < 81; i++) {
                    int given = puzzle.Given[i];
                    int solution = puzzle.Solution[i];
                    Check(solution >= 1 && solution <= 9, "solution digit range");
                    Check(given >= 0 && given <= 9, "given digit range");
                    if (given != 0) {
                        clues++;
                        Check(given == solution, "given differs from solution");
                    }
                }
                Check(clues >= minimum[level] && clues <= maximum[level], "clue count range");
                Check(IsCompleteSolution(puzzle.Solution), "invalid completed solution");

                int[] original = (int[])puzzle.Given.Clone();
                int[] independentSolution;
                int count = CountSolutions(original, out independentSolution);
                Check(count == 1, "generated puzzle is not independently unique");
                Check(independentSolution != null && Same(independentSolution, puzzle.Solution),
                    "independent solution differs from generated solution");

                int[] solverInput = (int[])puzzle.Given.Clone();
                int[] solverResult = SudokuPuzzle.SolveUnique(solverInput);
                Check(Same(solverInput, puzzle.Given), "SolveUnique changed its input");
                Check(solverResult != null && Same(solverResult, puzzle.Solution),
                    "SolveUnique did not return the generated solution");

                if (sample == 0) samples[level] = (int[])puzzle.Given.Clone();
                else Check(!Same(samples[level], puzzle.Given), "same-level puzzle did not vary by seed");
            }
        }

        CheckInvalidInput(null, "null input");
        CheckInvalidInput(new int[80], "short input");

        int[] outOfRange = new int[81];
        outOfRange[17] = 10;
        CheckInvalidInput(outOfRange, "out-of-range digit");

        int[] duplicate = new int[81];
        duplicate[0] = 4;
        duplicate[1] = 4;
        CheckInvalidInput(duplicate, "duplicate givens");

        int[] impossible = new int[81];
        for (int col = 1; col < 9; col++) impossible[col] = col;
        impossible[3 * 9] = 9;
        int[] impossibleBefore = (int[])impossible.Clone();
        int[] none;
        Check(CountSolutions(impossible, out none) == 0, "no-solution fixture is solvable");
        Check(SudokuPuzzle.SolveUnique(impossible) == null, "accepted no-solution puzzle");
        Check(Same(impossible, impossibleBefore), "SolveUnique changed no-solution input");

        int[] multiple = new int[81];
        int[] multipleBefore = (int[])multiple.Clone();
        int[] first;
        Check(CountSolutions(multiple, out first) == 2, "multiple-solution fixture did not have at least two solutions");
        Check(SudokuPuzzle.SolveUnique(multiple) == null, "accepted multiple-solution puzzle");
        Check(Same(multiple, multipleBefore), "SolveUnique changed multiple-solution input");
    }

    static void CheckInvalidInput(int[] input, string name) {
        int[] before = input == null ? null : (int[])input.Clone();
        Check(SudokuPuzzle.SolveUnique(input) == null, "accepted " + name);
        Check(Same(input, before), "SolveUnique changed " + name);
    }

    static bool IsCompleteSolution(int[] values) {
        if (values == null || values.Length != 81) return false;
        int[] rows = new int[9];
        int[] columns = new int[9];
        int[] boxes = new int[9];
        for (int i = 0; i < 81; i++) {
            int value = values[i];
            if (value < 1 || value > 9) return false;
            int bit = 1 << value;
            int row = i / 9;
            int column = i % 9;
            int box = row / 3 * 3 + column / 3;
            if ((rows[row] & bit) != 0 || (columns[column] & bit) != 0 || (boxes[box] & bit) != 0)
                return false;
            rows[row] |= bit;
            columns[column] |= bit;
            boxes[box] |= bit;
        }
        return true;
    }

    static int CountSolutions(int[] input, out int[] firstSolution) {
        firstSolution = null;
        if (input == null || input.Length != 81) return -1;

        int[] work = (int[])input.Clone();
        int[] rows = new int[9];
        int[] columns = new int[9];
        int[] boxes = new int[9];
        for (int i = 0; i < 81; i++) {
            int value = work[i];
            if (value < 0 || value > 9) return -1;
            if (value == 0) continue;
            int bit = 1 << value;
            int row = i / 9;
            int column = i % 9;
            int box = row / 3 * 3 + column / 3;
            if ((rows[row] & bit) != 0 || (columns[column] & bit) != 0 || (boxes[box] & bit) != 0)
                return -1;
            rows[row] |= bit;
            columns[column] |= bit;
            boxes[box] |= bit;
        }

        int solutions = 0;
        Search(work, rows, columns, boxes, ref solutions, ref firstSolution);
        return solutions;
    }

    static void Search(int[] work, int[] rows, int[] columns, int[] boxes,
        ref int solutions, ref int[] firstSolution) {
        if (solutions >= 2) return;

        int bestCell = -1;
        int bestMask = 0;
        int bestCount = 10;
        for (int i = 0; i < 81; i++) {
            if (work[i] != 0) continue;
            int row = i / 9;
            int column = i % 9;
            int box = row / 3 * 3 + column / 3;
            int mask = FullMask & ~(rows[row] | columns[column] | boxes[box]);
            int count = BitCount(mask);
            if (count == 0) return;
            if (count < bestCount) {
                bestCell = i;
                bestMask = mask;
                bestCount = count;
                if (count == 1) break;
            }
        }

        if (bestCell < 0) {
            solutions++;
            if (firstSolution == null) firstSolution = (int[])work.Clone();
            return;
        }

        int bestRow = bestCell / 9;
        int bestColumn = bestCell % 9;
        int bestBox = bestRow / 3 * 3 + bestColumn / 3;
        for (int digit = 1; digit <= 9 && solutions < 2; digit++) {
            int bit = 1 << digit;
            if ((bestMask & bit) == 0) continue;
            work[bestCell] = digit;
            rows[bestRow] |= bit;
            columns[bestColumn] |= bit;
            boxes[bestBox] |= bit;
            Search(work, rows, columns, boxes, ref solutions, ref firstSolution);
            rows[bestRow] &= ~bit;
            columns[bestColumn] &= ~bit;
            boxes[bestBox] &= ~bit;
            work[bestCell] = 0;
        }
    }

    static int BitCount(int value) {
        int count = 0;
        while (value != 0) {
            value &= value - 1;
            count++;
        }
        return count;
    }

    static bool Same(int[] left, int[] right) {
        if (left == null || right == null) return left == null && right == null;
        if (left.Length != right.Length) return false;
        for (int i = 0; i < left.Length; i++) if (left[i] != right[i]) return false;
        return true;
    }

    static void Check(bool condition, string message) {
        if (!condition) throw new Exception("sudoku " + message);
    }
}

using System.Numerics;

namespace TidalCamp;

public sealed record Level(int Size, int[] Trees, int[] Water, int[] Rows, int[] Cols, int[] Answer);

public static class Camp
{
    private static IEnumerable<int> Near(int p, int n, bool diagonals = false)
    {
        int x = p % n, y = p / n;
        for (int j = Math.Max(y - 1, 0); j <= Math.Min(y + 1, n - 1); j++)
        for (int i = Math.Max(x - 1, 0); i <= Math.Min(x + 1, n - 1); i++)
            if ((x != i || y != j) && (diagonals || x == i || y == j)) yield return j * n + i;
    }

    private sealed class Board
    {
        internal readonly bool[] Blocked;
        internal readonly int[][] Neighbors;
        private readonly int[] owner, seen;

        internal int Partner(int tree) => owner[tree];

        internal Board(Level level)
        {
            int n = level.Size, length = n * n;
            Blocked = new bool[length];
            foreach (int tree in level.Trees) Blocked[tree] = true;
            Neighbors = new int[length][];
            for (int i = 0; i < length; i++)
                Neighbors[i] = Near(i, n).Where(t => Blocked[t]).ToArray();
            foreach (int pool in level.Water) Blocked[pool] = true;
            owner = new int[length];
            seen = new int[length];
        }

        // An unsuccessful augmenting search finds a set of tents that cannot
        // all have different trees. Mark its members, not just the last tent.
        private bool Assign(int tent, int stamp)
        {
            foreach (int tree in Neighbors[tent])
            {
                if (seen[tree] == stamp) continue;
                seen[tree] = stamp;
                if (owner[tree] >= 0 && !Assign(owner[tree], stamp)) continue;
                owner[tree] = tent;
                return true;
            }
            return false;
        }

        internal bool Match(IEnumerable<int> tents, bool[]? conflicts = null)
        {
            Array.Fill(owner, -1);
            Array.Clear(seen);
            bool ok = true;
            int stamp = 0;
            foreach (int p in tents)
            {
                if (Blocked[p]) continue;
                if (Assign(p, ++stamp)) continue;
                if (conflicts == null) return false;
                ok = false;
                conflicts[p] = true;
                for (int t = 0; t < seen.Length; t++)
                    if (seen[t] == stamp && owner[t] >= 0) conflicts[owner[t]] = true;
            }
            return ok;
        }
    }

    private static bool Valid(Level l)
    {
        int n = l.Size;
        return n is >= 1 and <= 8 && l.Rows.Length == n && l.Cols.Length == n &&
            l.Rows.Concat(l.Cols).All(v => v >= 0 && v <= (n + 1) / 2) &&
            l.Rows.Sum() == l.Trees.Length && l.Cols.Sum() == l.Trees.Length &&
            l.Trees.Concat(l.Water).All(p => p >= 0 && p < n * n) &&
            l.Trees.Concat(l.Water).Distinct().Count() == l.Trees.Length + l.Water.Length;
    }

    public static int[] Conflicts(Level level, byte[] cells) =>
        Conflicts(level, cells, new Board(level), out _, out _);

    private static int[] Conflicts(Level level, byte[] cells, Board board, out int[] rows, out int[] cols)
    {
        int n = level.Size;
        var bad = new bool[n * n];
        var tents = Enumerable.Range(0, cells.Length).Where(p => cells[p] == 1).ToArray();
        rows = new int[n];
        cols = new int[n];
        foreach (int p in tents) { rows[p / n]++; cols[p % n]++; }
        foreach (int p in tents)
            bad[p] = board.Blocked[p] || rows[p / n] > level.Rows[p / n] ||
                cols[p % n] > level.Cols[p % n] || Near(p, n, true).Any(q => cells[q] == 1);
        board.Match(tents, bad);
        return tents.Where(p => bad[p]).ToArray();
    }

    private static bool ValidPosition(Level level, byte[] cells) =>
        level is { Trees: not null, Water: not null, Rows: not null, Cols: not null } &&
        cells != null && Valid(level) && cells.Length == level.Size * level.Size &&
        cells.All(v => v <= 2) && level.Trees.Concat(level.Water).All(p => cells[p] == 0);

    private static Board? Completed(Level level, byte[] cells)
    {
        if (!ValidPosition(level, cells) || cells.Count(v => v == 1) != level.Trees.Length) return null;
        // With the right total and no overfull line, every line has its quota.
        var board = new Board(level);
        return Conflicts(level, cells, board, out _, out _).Length == 0 ? board : null;
    }

    public static bool Solved(Level level, byte[] cells) => Completed(level, cells) != null;

    public static (int Tree, int Tent)[] Pairs(Level level, byte[] cells)
    {
        // The matching already computed by the win check belongs to this layout.
        var board = Completed(level, cells);
        return board == null ? [] : level.Trees.Select(t => (t, board.Partner(t))).ToArray();
    }

    public static int[] Exclusions(Level level, byte[] cells)
    {
        if (!ValidPosition(level, cells) || cells.Count(v => v == 1) >= level.Trees.Length) return [];
        var board = new Board(level);
        if (Conflicts(level, cells, board, out var rows, out var cols).Length != 0) return [];
        int n = level.Size;
        var result = new List<int>();
        for (int p = 0; p < cells.Length; p++)
        {
            if (cells[p] != 0 || board.Blocked[p]) continue;
            if (board.Neighbors[p].Length == 0 || rows[p / n] == level.Rows[p / n] ||
                cols[p % n] == level.Cols[p % n] || Near(p, n, true).Any(q => cells[q] == 1))
                result.Add(p);
        }
        return result.ToArray();
    }

    public enum Verdict { Conflict, DeadEnd, Possible }

    // A check reveals only feasibility. The original puzzle's stored answer is never read.
    public static Verdict CheckPosition(Level level, byte[] cells)
    {
        if (!ValidPosition(level, cells))
            throw new ArgumentException("棋盘与当前关卡不符。", nameof(cells));
        if (Conflicts(level, cells).Length > 0) return Verdict.Conflict;
        return CountLayouts(level, cells, 1) > 0 ? Verdict.Possible : Verdict.DeadEnd;
    }

    public static int CountSolutions(Level level, int limit = 2) => CountLayouts(level, null, limit);

    private static int CountLayouts(Level level, byte[]? cells, int limit)
    {
        if (limit <= 0 || !Valid(level)) return 0;
        int n = level.Size;
        var board = new Board(level);
        var choices = new List<int>[n];
        var capacity = new int[n + 2, n];
        for (int y = n - 1; y >= 0; y--)
        {
            int allowed = 0, required = 0;
            for (int x = 0; x < n; x++)
            {
                int p = y * n + x;
                if (cells?[p] == 1) required |= 1 << x;
                if (cells?[p] != 2 && !board.Blocked[p] && board.Neighbors[p].Length > 0 && level.Cols[x] > 0)
                    allowed |= 1 << x;
            }
            choices[y] = [];
            int possible = 0;
            for (int row = 0; row < 1 << n; row++)
            {
                if ((row & required) != required || (row & ~allowed) != 0 || (row & (row << 1)) != 0 ||
                    BitOperations.PopCount((uint)row) != level.Rows[y]) continue;
                choices[y].Add(row);
                possible |= row;
            }
            for (int x = 0; x < n; x++)
                capacity[y, x] = Math.Max(capacity[y + 1, x],
                    capacity[y + 2, x] + ((possible >> x) & 1));
        }

        var remaining = (int[])level.Cols.Clone();
        var tents = new int[level.Trees.Length];
        int found = 0;
        void Visit(int y, int above, int filled)
        {
            if (y == n)
            {
                // Each sequence of row masks is one layout, even if several
                // different tree pairings would realize that same layout.
                if (board.Match(tents)) found++;
                return;
            }
            int blocked = above | (above << 1) | (above >> 1);
            foreach (int row in choices[y])
            {
                if ((row & blocked) != 0) continue;
                int next = filled;
                bool ok = true;
                for (int x = 0; x < n; x++)
                {
                    int bit = (row >> x) & 1;
                    if (bit != 0) tents[next++] = y * n + x;
                    remaining[x] -= bit;
                    if (remaining[x] < 0 || remaining[x] > capacity[y + 1 + bit, x]) ok = false;
                }
                if (ok) Visit(y + 1, row, next);
                for (int x = 0; x < n; x++) remaining[x] += (row >> x) & 1;
                if (found >= limit) return;
            }
        }
        Visit(0, 0, 0);
        return found;
    }

    public static (int Cell, byte Value, string Reason) Hint(Level level, byte[] cells)
    {
        if (Solved(level, cells)) return (-1, 0, "所有帐篷都已安顿好。");
        int n = level.Size;
        var board = new Board(level);
        var answer = level.Answer.ToHashSet();
        var conflicts = Conflicts(level, cells).ToHashSet();
        for (int p = 0; p < cells.Length; p++)
        {
            if (board.Blocked[p] && cells[p] != 0) return (p, 0, "树和潮池不能占用，先清空这里。");
            if (conflicts.Contains(p) && !answer.Contains(p))
            {
                if (board.Neighbors[p].Length == 0)
                    return (p, 0, "上下左右都没有树，撤下这顶帐篷。");
                if (Near(p, n, true).Any(q => cells[q] == 1))
                    return (p, 0, "帐篷连对角也不能相邻，先撤下这顶。");
                if (Enumerable.Range(0, n).Count(x => cells[p / n * n + x] == 1) > level.Rows[p / n])
                    return (p, 0, $"第 {p / n + 1} 行的帐篷超过行首数字，撤下这顶。");
                if (Enumerable.Range(0, n).Count(y => cells[y * n + p % n] == 1) > level.Cols[p % n])
                    return (p, 0, $"第 {p % n + 1} 列的帐篷超过列顶数字，撤下这顶。");
                return (p, 0, "这几顶帐篷无法各自配到不同的树，先撤下这顶。");
            }
            if (cells[p] == 2 && answer.Contains(p))
                return (p, 0, "这一格是完成全盘配对的必需位置，先取消排除标记。");
        }
        for (int p = 0; p < cells.Length; p++)
            if (cells[p] == 1 && !answer.Contains(p))
                return (p, 0, "保留这顶帐篷会使全盘无法满足配对和行列数量，先撤下它。");

        var rows = (int[])level.Rows.Clone();
        var cols = (int[])level.Cols.Clone();
        for (int p = 0; p < cells.Length; p++)
            if (cells[p] == 1) { rows[p / n]--; cols[p % n]--; }
        var candidates = Enumerable.Range(0, cells.Length).Where(p => !board.Blocked[p] &&
            cells[p] == 0 && board.Neighbors[p].Length != 0 && rows[p / n] > 0 && cols[p % n] > 0 &&
            !Near(p, n, true).Any(q => cells[q] == 1)).ToArray();
        foreach (int tree in level.Trees)
        {
            var around = Near(tree, n).ToArray();
            if (around.Any(p => cells[p] == 1)) continue;
            var open = around.Intersect(candidates).ToArray();
            if (open.Length == 1)
                return (open[0], 1, $"第 {tree / n + 1} 行第 {tree % n + 1} 列的树只剩这一个相邻营位。");
        }
        foreach (int p in candidates)
        {
            int y = p / n, x = p % n;
            if (candidates.Count(q => q / n == y) == rows[y])
                return (p, 1, $"第 {y + 1} 行还差 {rows[y]} 顶帐篷，可用位置刚好够。");
            if (candidates.Count(q => q % n == x) == cols[x])
                return (p, 1, $"第 {x + 1} 列还差 {cols[x]} 顶帐篷，可用位置刚好够。");
        }
        // Test the opposite assumption on the original puzzle. The result
        // holds regardless of the player's other pencil marks.
        foreach (int p in candidates)
            if (CountSolutions(level with { Water = [.. level.Water, p] }, 1) == 0)
                return (p, 1, "试着排除这格后，没有布局能同时满足行列数量和树木配对，所以这里必须搭帐篷。");
        return (-1, 0, "请检查关卡与当前标记。");
    }
}

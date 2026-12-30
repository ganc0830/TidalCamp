namespace TidalCamp;

public static class MapTests
{
    public static List<string> Run()
    {
        var passed = new List<string>();
        void Check(string name, bool ok)
        {
            if (!ok) throw new InvalidOperationException($"营地地图测试失败：{name}");
            passed.Add(name);
        }
        static byte[] Play(params int[] tents)
        {
            var cells = new byte[25];
            foreach (int p in tents) cells[p] = 1;
            return cells;
        }
        static bool Neither(Level level, byte[] cells) =>
            Camp.Pairs(level, cells).Length == 0 && Camp.Exclusions(level, cells).Length == 0;

        var two = new Level(5, [7, 17], [], [0, 1, 0, 1, 0], [0, 1, 0, 1, 0], []);
        Check("无预置答案也能配对", Complete(two, Play(6, 18)));
        Check("实际局面与预置答案不同时按实际配对", Complete(two with { Answer = [6, 18] }, Play(8, 16)));
        var cycle = new Level(5, [1, 5, 7, 11], [], [2, 0, 2, 0, 0], [2, 0, 2, 0, 0], []);
        var solved = Play(0, 2, 10, 12);
        solved[3] = 2;
        Check("多种配对取一组且已完成不再排除", Complete(cycle, solved) && Camp.Exclusions(cycle, solved).Length == 0);
        var partial = Play(6);
        Check("未完成时隐藏配对", Camp.Pairs(two, partial).Length == 0);
        int[] available = [6, 8, 16, 18];
        Check("空盘仅排除非候选格", Camp.Exclusions(two, Play()).SequenceEqual(
            Enumerable.Range(0, 25).Except(two.Trees).Except(available)));
        partial[0] = 2;
        Check("排除已满行列，跳过已有标记与保留营位", Camp.Exclusions(two, partial).SequenceEqual(
            Enumerable.Range(0, 25).Except(new[] { 0, 6, 7, 17, 18 })));
        var pool = two with { Water = [8] };
        Check("不标潮池，也不利用唯一解排除其余局部候选", Camp.Exclusions(pool, Play()).SequenceEqual(
            Enumerable.Range(0, 25).Except(new[] { 6, 7, 8, 16, 17, 18 })));
        var diagonal = new Level(5, [5, 13], [], [0, 1, 1, 0, 0], [0, 1, 1, 0, 0], []);
        Check("对角邻接排除", Camp.Exclusions(diagonal, Play(6)).Contains(12));
        var impossible = new Level(5, [7, 22, 24], [], [0, 2, 0, 0, 1], [0, 1, 0, 2, 0], []);
        Check("仅有配对冲突时也暂停排除", Neither(impossible, Play(6, 8)));
        Check("有冲突不显示配对也不排除", Neither(two, Play(0)) &&
            Neither(two, Play(6, 8)) && Neither(diagonal, Play(6, 12)));
        var invalid = Play();
        invalid[0] = 3;
        Check("拒绝树上帐篷、水上帐篷及非法标记", Neither(two, Play(7)) && Neither(pool, Play(8)) &&
            Neither(two, invalid));
        Check("拒绝不匹配的棋盘与关卡", Neither(two, new byte[26]) &&
            Neither(two with { Water = [17] }, Play()) && Neither(two with { Rows = [] }, Play()));

        Check("正式关卡完整", Islands.All.Length == 60);
        int subsets = 0, totalPairs = 0;
        foreach (var original in Islands.All)
        {
            var level = original with { Answer = [] };
            int n = level.Size;
            var cells = new byte[n * n];
            foreach (int p in original.Answer) cells[p] = 1;
            var before = (byte[])cells.Clone();
            if (!Complete(level, cells) || !cells.SequenceEqual(before) || Camp.Exclusions(level, cells).Length != 0)
                throw new InvalidOperationException("正式关卡配对无效或已完成时仍可排除");
            totalPairs += level.Trees.Length;
            subsets += VerifySubsets(level, original.Answer);
        }
        passed.Add($"60 关清空预置答案后逐一检查 {totalPairs} 组正交配对");
        passed.Add($"逐格核对 {subsets} 个未完成合法子集的排除范围，均未排除正确营位");
        return passed;
    }

    private static bool Complete(Level level, byte[] cells)
    {
        var pairs = Camp.Pairs(level, cells);
        int n = level.Size;
        return pairs.Length == level.Trees.Length &&
            pairs.Select(p => p.Tree).Order().SequenceEqual(level.Trees.Order()) &&
            pairs.Select(p => p.Tent).Order().SequenceEqual(Enumerable.Range(0, cells.Length).Where(p => cells[p] == 1)) &&
            pairs.All(p => Math.Abs(p.Tree / n - p.Tent / n) + Math.Abs(p.Tree % n - p.Tent % n) == 1);
    }

    // Build the expected set with independent cell bitmasks. A tent affects
    // a 3 × 3 neighborhood; a tree only reaches its four orthogonal neighbors.
    private static int VerifySubsets(Level level, int[] solution)
    {
        int n = level.Size;
        byte[] cells = new byte[n * n];
        int[] rows = new int[n], cols = new int[n];
        ulong[] rowMasks = new ulong[n], colMasks = new ulong[n], neighbors = new ulong[n * n];
        ulong land = 0, noTree = 0, answers = 0;
        foreach (int a in solution) answers |= 1UL << a;
        for (int p = 0; p < cells.Length; p++)
        {
            int x = p % n, y = p / n;
            if (!level.Trees.Contains(p) && !level.Water.Contains(p)) land |= 1UL << p;
            if (!level.Trees.Any(t => Math.Abs(t % n - x) + Math.Abs(t / n - y) == 1)) noTree |= 1UL << p;
            rowMasks[y] |= 1UL << p;
            colMasks[x] |= 1UL << p;
            foreach (int a in solution)
                if (Math.Max(Math.Abs(a % n - x), Math.Abs(a / n - y)) <= 1)
                    neighbors[a] |= 1UL << p;
        }

        int count = (1 << solution.Length) - 1;
        for (int mask = 0; mask < count; mask++)
        {
            Array.Clear(cells);
            Array.Clear(rows);
            Array.Clear(cols);
            ulong occupied = 0, expected = noTree;
            for (int i = 0; i < solution.Length; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                int p = solution[i];
                cells[p] = 1;
                occupied |= 1UL << p;
                expected |= neighbors[p];
                rows[p / n]++;
                cols[p % n]++;
            }
            for (int j = 0; j < n; j++)
            {
                if (rows[j] >= level.Rows[j]) expected |= rowMasks[j];
                if (cols[j] >= level.Cols[j]) expected |= colMasks[j];
            }
            expected &= land & ~occupied;
            ulong actual = 0;
            foreach (int p in Camp.Exclusions(level, cells))
            {
                if (p < 0 || p >= cells.Length || (actual & (1UL << p)) != 0)
                    throw new InvalidOperationException("排除列表重复或越界");
                actual |= 1UL << p;
            }
            if (actual != expected || (actual & answers) != 0)
                throw new InvalidOperationException($"合法布局子集 {mask} 的排除范围不正确");
        }
        return count;
    }
}

namespace TidalCamp;

public static class CampTests
{
    public static List<string> Run(Level[] levels)
    {
        var passed = new List<string>();
        void Check(string name, bool condition)
        {
            if (!condition) throw new InvalidOperationException($"营地测试失败：{name}");
            passed.Add(name);
        }
        static byte[] Play(Level level, params int[] tents)
        {
            var cells = new byte[level.Size * level.Size];
            foreach (int p in tents) cells[p] = 1;
            return cells;
        }
        var two = new Level(5, [7, 17], [], [0, 1, 0, 1, 0], [0, 1, 0, 1, 0], [6, 18]);
        Check("两种布局及提前截断", Camp.CountSolutions(two, 10) == 2 &&
            Camp.CountSolutions(two, 1) == 1 && Camp.CountSolutions(two, 0) == 0);
        Check("不依赖预存答案判定另一合法布局", Camp.Solved(two, Play(two, 8, 16)));
        Check("未完成没有局部冲突", !Camp.Solved(two, Play(two, 6)) && Camp.Conflicts(two, Play(two, 6)).Length == 0);
        var unique = two with { Water = [8] };
        Check("潮池阻断多解", Camp.CountSolutions(unique) == 1);
        Check("树与水不可占用", Camp.Conflicts(unique, Play(unique, 7, 8)).SequenceEqual(new[] { 7, 8 }));
        Check("两条路线均阻断时无解", Camp.CountSolutions(two with { Water = [6, 8] }) == 0);
        Check("没有相邻树", Camp.Conflicts(two, Play(two, 0)).SequenceEqual(new[] { 0 }));
        Check("同行超额", Camp.Conflicts(two, Play(two, 6, 8)).Length == 2);
        Check("同列超额", Camp.Conflicts(two, Play(two, 6, 16)).Length == 2);
        var diagonal = new Level(5, [5, 13], [], [0, 1, 1, 0, 0], [0, 1, 1, 0, 0], [6, 12]);
        Check("斜角接触禁止", Camp.Conflicts(diagonal, Play(diagonal, 6, 12)).Length == 2 &&
            !Camp.Solved(diagonal, Play(diagonal, 6, 12)) && Camp.CountSolutions(diagonal) == 0);
        var hall = new Level(5, [7, 22], [], [0, 2, 0, 0, 0], [0, 1, 0, 1, 0], [6, 8]);
        Check("不能共用一棵树", Camp.Conflicts(hall, Play(hall, 6, 8)).Length == 2 &&
            !Camp.Solved(hall, Play(hall, 6, 8)) && Camp.CountSolutions(hall) == 0);
        var cycle = new Level(5, [1, 5, 7, 11], [], [2, 0, 2, 0, 0], [2, 0, 2, 0, 0], [0, 2, 10, 12]);
        Check("多个配对只计一个布局", Camp.CountSolutions(cycle, 20) == 1 &&
            Camp.Solved(cycle, Play(cycle, cycle.Answer)));
        var marked = Play(unique, 6, 18);
        marked[16] = 2;
        Check("合理排除标记不影响通关", Camp.Solved(unique, marked) && Camp.Hint(unique, marked).Cell == -1);
        marked[7] = 2;
        Check("禁止在树上标记", !Camp.Solved(unique, marked));
        marked[7] = 0;
        marked[16] = 3;
        Check("非法值及长度拒绝", !Camp.Solved(unique, marked) && !Camp.Solved(unique, new byte[24]));
        Check("非法关卡拒绝", Camp.CountSolutions(unique with { Trees = [7, 7] }) == 0 &&
            Camp.CountSolutions(unique with { Cols = [0, 0, 0, 0, 0] }) == 0);
        Check("错误帐篷优先撤下", Camp.Hint(unique, Play(unique, 16)) is { Cell: 16, Value: 0 });
        var mistake = Play(unique);
        mistake[6] = 2;
        Check("错误排除优先取消", Camp.Hint(unique, mistake) is { Cell: 6, Value: 0 });
        Check("关卡非空", levels.Length != 0);
        for (int i = 0; i < levels.Length; i++)
        {
            var level = levels[i];
            int n = level.Size;
            if (n is < 5 or > 8 || level.Answer.Length != level.Trees.Length ||
                level.Answer.Any(p => p < 0 || p >= n * n) || !Camp.Solved(level, Play(level, level.Answer)) ||
                Camp.CountSolutions(level with { Answer = [] }) != 1)
                throw new InvalidOperationException($"第 {i + 1} 关答案或唯一性错误");
            TestHints(level, Play(level), i + 1);
            var wrong = Play(level);
            foreach (int p in level.Answer) wrong[p] = 2;
            int extra = Enumerable.Range(0, n * n).First(p =>
                !level.Answer.Contains(p) && !level.Trees.Contains(p) && !level.Water.Contains(p));
            wrong[extra] = 1;
            TestHints(level, wrong, i + 1);
            passed.Add($"第 {i + 1} 关 · 答案合法、布局唯一、空盘与误标盘连续提示通关");
        }
        return passed;
    }

    private static void TestHints(Level level, byte[] cells, int index)
    {
        for (int move = 0; move < 3 * cells.Length; move++)
        {
            byte[] before = (byte[])cells.Clone();
            var (cell, value, reason) = Camp.Hint(level, cells);
            if (cell == -1 && Camp.Solved(level, cells) && cells.SequenceEqual(before)) return;
            if (cell < 0 || cell >= cells.Length || cells[cell] == value || value > 2 ||
                string.IsNullOrWhiteSpace(reason) || !cells.SequenceEqual(before) ||
                level.Trees.Contains(cell) || level.Water.Contains(cell) ||
                (value != 0 && (value == 1) != level.Answer.Contains(cell)))
                throw new InvalidOperationException($"第 {index} 关提示无效或改动原盘");
            cells[cell] = value;
        }
        throw new InvalidOperationException($"第 {index} 关提示无法收敛");
    }
}

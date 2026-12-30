namespace TidalCamp;

internal static class TrialTests
{
    internal static List<string> Run()
    {
        var checks=new List<string>();
        void Test(bool ok,string label){Need(ok,label);checks.Add(label);}
        bool Reject(Level map,byte[] cells)
        {
            try{_=new CampTrial(map,cells);}
            catch(ArgumentException){return true;}
            return false;
        }
        var first=Islands.All[0];
        var blank=new byte[25];
        Test(Reject(first,new byte[24]),"试摆拒绝错误的棋盘尺寸");
        var invalid=(byte[])blank.Clone();
        invalid[0]=3;
        Test(Reject(first,invalid),"试摆拒绝未知棋子");
        invalid[0]=0;invalid[first.Trees[0]]=1;
        Test(Reject(first,invalid),"试摆拒绝在树上搭帐篷的棋盘");
        var move=new CampTrial(first,blank);
        Test(!move.Changed&&!move.CanAdopt&&!move.Reset()&&!move.ToggleComparison(),"无改动时不能采用或对照");
        Test(!move.Edit(-1,1)&&!move.Edit(25,1)&&!move.Edit(0,3)&&!move.CanUndo,"试摆拒绝越界和非法工具");
        Test(move.Edit(1,1)&&!move.CanAdopt&&!move.TryAdopt(first,blank,out _),"有冲突的试摆不可采用");
        Test(move.Edit(1,2)&&move.Changed&&move.Delta().SequenceEqual([1])&&move.CanAdopt,"同一格换工具只计一格");
        Test(move.Edit(1,2)&&!move.Changed&&move.CanUndo&&!move.CanAdopt,"重复操作恢复原格");
        Test(move.Undo()&&move.CanRedo&&move.ToggleComparison(),"有重做历史时进入对照");
        Test(move.Comparing&&!move.CanUndo&&!move.CanRedo&&!move.CanAdopt&&!move.Edit(3,1)&&
            !move.Reset()&&!move.Undo()&&!move.Redo()&&!move.TryAdopt(first,blank,out _),"原盘对照期间只读");
        Test(move.ToggleComparison()&&move.CanRedo&&move.CanUndo&&move.Redo()&&!move.Changed,"对照不改变试摆历史");
        Test(move.Undo()&&move.Edit(3,1)&&!move.CanRedo,"试摆另走一步会清空旧分支");
        var copy=move.View();copy[0]=2;
        Test(move.View()[0]==0&&blank.All(x=>x==0),"读回改动不影响试摆和原盘");
        Test(move.Reset()&&!move.Changed&&move.Undo()&&move.Changed&&move.Redo()&&!move.Changed,"还原试摆可撤销和重做");
        move.Undo();
        Test(!move.TryAdopt(Islands.All[1],blank,out _),"不能跨岛采用");
        blank[3]=2;
        Test(!move.TryAdopt(first,blank,out _)&&move.View()[3]==1,"拒绝覆盖已变化的原盘");
        blank[3]=0;
        Test(move.TryAdopt(first,blank,out var next)&&next[3]==1&&next[1]==2,"输出整组改动");
        next[3]=0;
        Test(move.View()[3]==1&&blank[3]==0,"采用结果为独立快照");
        var cap=new CampTrial(first,blank);
        for(int i=0;i<205;i++)Need(cap.Edit(3,1),"重复搭帐篷");
        int back=0,forward=0;
        while(cap.Undo())back++;
        while(cap.Redo())forward++;
        Test(back==180&&forward==180,"试摆最多保留 180 步");
        Test(cap.Reset()&&!cap.Changed&&cap.View().SequenceEqual(blank)&&cap.Undo()&&cap.Changed,"超长试摆仍可一键还原原盘");

        foreach(var group in Islands.All.GroupBy(l=>l.Size))
        {
            int levels=0,tents=0,edits=0;
            foreach(var map in group)
            {
                var original=new byte[map.Size*map.Size];
                var session=new CampTrial(map,original);
                foreach(int cell in map.Trees.Concat(map.Water))
                    Need(!session.Edit(cell,1)&&!session.Edit(cell,2),"树和潮池不变");
                foreach(int cell in map.Answer)
                {
                    Need(session.Edit(cell,1)&&session.CanAdopt,"正确试摆前缀可以采用");
                    Need(session.TryAdopt(map,original,out var draft)&&draft[cell]==1,"前缀快照");
                    tents++;
                }
                Need(session.TryAdopt(map,original,out var full)&&Camp.Solved(map,full),"正确试摆可完成");
                Need(session.ToggleComparison()&&session.View().SequenceEqual(original)&&session.ToggleComparison(),"回原局核对");
                Need(session.View().SequenceEqual(full)&&session.Delta().Order().SequenceEqual(map.Answer.Order()),"所有差异可见");
                for(int i=0;i<full.Length;i++)
                {
                    if(map.Trees.Contains(i)||map.Water.Contains(i))continue;
                    Need(session.Edit(i,2)&&session.Undo()&&session.View().SequenceEqual(full),"标记或替换后撤销");
                    Need(session.Redo()&&session.View()[i]==2&&session.Undo(),"重做标记");
                    edits++;
                }
                Need(original.All(x=>x==0)&&session.Reset()&&!session.Changed,"原盘保持原样");
                levels++;
            }
            checks.Add($"{group.Key} × {group.Key} · {levels} 关固定地形不可修改");
            checks.Add($"{group.Key} × {group.Key} · {tents} 个正确落点逐个试摆和采用");
            checks.Add($"{group.Key} × {group.Key} · {edits} 个空地逐格标记、撤销、重做");
            checks.Add($"{group.Key} × {group.Key} · 原盘、完整试摆和一键还原互不共享");
        }
        // Verify the decision using fixed marks as constraints even with the answer removed.
        foreach(var level in Islands.All)
        {
            var free=Enumerable.Range(0,level.Size*level.Size).Except(level.Trees).Except(level.Water).ToArray();
            var map=level with { Answer=[] };
            byte[] marks=new byte[level.Size*level.Size];
            Need(Camp.CheckPosition(map,marks)==Camp.Verdict.Possible,"空棋盘可完成");
            foreach(int cell in free)
            {
                marks[cell]=2;
                Need(Camp.CheckPosition(map,marks)==(level.Answer.Contains(cell)?Camp.Verdict.DeadEnd:Camp.Verdict.Possible),"单格排除误判");
                marks[cell]=1;
                var expected=level.Answer.Contains(cell)?Camp.Verdict.Possible:
                    Camp.Conflicts(map,marks).Length>0?Camp.Verdict.Conflict:Camp.Verdict.DeadEnd;
                Need(Camp.CheckPosition(map,marks)==expected,"单顶帐篷检查");
                marks[cell]=0;
            }
            foreach(int cell in free)marks[cell]=level.Answer.Contains(cell)?(byte)1:(byte)2;
            Need(Camp.CheckPosition(map,marks)==Camp.Verdict.Possible,"完整解保留");
            foreach(int cell in level.Answer)
            {
                marks[cell]=2;
                Need(Camp.CheckPosition(map,marks)==Camp.Verdict.DeadEnd,"排除所有剩余位置");
                marks[cell]=1;
            }
            checks.Add($"第 {Array.IndexOf(Islands.All,level)+1:00} 关全格试摆检查，移除答案后核对 {free.Length} 格");
        }
        var branch=new CampTrial(first,blank);
        Test(branch.Check()&&branch.Result==Camp.Verdict.Possible&&!branch.Check(),"只检查一次且无落子");
        Test(branch.Edit(3,2)&&branch.Result==null&&branch.CanAdopt,"未检查时不提前透露无解");
        Test(branch.Check()&&branch.Result==Camp.Verdict.DeadEnd&&!branch.CanAdopt,"排除必需格无解");
        Test(!branch.TryAdopt(first,blank,out _),"已查无解不得采用");
        Test(branch.ToggleComparison()&&!branch.Check()&&branch.ToggleComparison()&&branch.Result==Camp.Verdict.DeadEnd,"只读对照不会检查或丢失结论");
        Test(branch.Undo()&&branch.Result==null&&branch.Redo()&&branch.Result==null,"撤销和重做移除过时结论");
        Test(branch.Edit(1,1)&&branch.Check()&&branch.Result==Camp.Verdict.Conflict,"直接冲突优先");
        Test(branch.Reset()&&branch.Result==null&&branch.View().SequenceEqual(blank),"清空试摆不留结论");
        foreach(int i in first.Answer)branch.Edit(i,1);
        Test(!branch.Check()&&branch.Result==null,"完整试摆无需检查");
        // A custom puzzle with two layouts must accept either path without a canonical answer.
        var multi=new Level(3,[1,7],[],[1,0,1],[1,0,1],[]);
        Test(Camp.CountSolutions(multi)==2,"独立双解样本");
        byte[] choices=new byte[9];choices[0]=1;choices[2]=2;
        Test(Camp.CheckPosition(multi,choices)==Camp.Verdict.Possible,"双解左侧分支可行");
        choices[0]=2;choices[2]=1;
        Test(Camp.CheckPosition(multi,choices)==Camp.Verdict.Possible,"双解右侧分支可行");
        choices[8]=1;
        Test(Camp.CheckPosition(multi,choices)==Camp.Verdict.Conflict,"双解跨分支冲突");
        choices[8]=0;choices[6]=2;
        Test(Camp.CheckPosition(multi,choices)==Camp.Verdict.DeadEnd,"双解剩余分支受阻");
        foreach(var broken in new[]{new byte[1],new byte[25]})
        {
            broken[0]=3;
            bool rejected=false;
            try{Camp.CheckPosition(first,broken);}catch(ArgumentException){rejected=true;}
            Test(rejected,"拒绝无效局面 "+broken.Length);
        }
        return checks;
    }
    private static void Need(bool ok,string label)
    {
        if(!ok)throw new InvalidOperationException(label);
    }
}

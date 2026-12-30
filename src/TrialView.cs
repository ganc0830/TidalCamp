using System.Windows;
using System.Windows.Media;

namespace TidalCamp;

public partial class MainWindow
{
    private CampTrial? trial;
    private string priorNotice="";
    private int priorCursor;

    private void ToggleTrial(object sender,RoutedEventArgs e)
    {
        if(Overlay.IsVisible)return;
        if(trial==null)
        {
            if(completed)return;
            priorNotice=Saving.Text;priorCursor=Board.Pointer;
            trial=new CampTrial(Current,Cells);
        }
        else
        {
            trial=null;Saving.Text=priorNotice;
            Board.RestoreCursor(priorCursor);
        }
        Refresh(false);
        Board.Focus();
    }

    private void CheckTrial(object sender,RoutedEventArgs e)
    {
        if(trial==null||Overlay.IsVisible||trial.Comparing||trial.Result!=null||Camp.Solved(Current,trial.View()))return;
        // Persist only the official board and the assistance flag before disclosing a result.
        // Failed writes leave the original progress and unassisted status unchanged.
        bool previous=travel.Guided[Index];
        travel.Guided[Index]=true;
        if(blocked||!travel.Store(directory))
        {
            travel.Guided[Index]=previous;
            Status.Foreground=Alert;
            Status.Text="暂时无法检查";
            Detail.Text="无法记录辅助状态。没有显示检查结果，原棋盘和试摆都已保留。";
            return;
        }
        // Keep undo/redo usable without giving a path back to unassisted credit.
        foreach(var history in new[]{undo,redo})
            for(int i=0;i<history.Count;i++)history[i]=history[i] with{Guided=true};
        priorNotice="本次已使用辅助   ·   重玩可独立挑战";
        trial.Check();
        Refresh(false);
        Board.Focus();
    }

    private void Adopt()
    {
        if(trial==null||!trial.TryAdopt(Current,Cells,out var next))return;
        trial=null;
        Remember();
        travel.Boards[Index]=next;
        Refresh();
        if(completed)ActionButton.Focus();else Board.Focus();
    }

    private void ShowTrial(CampTrial t)
    {
        var picture=t.View();
        int[] delta=t.Delta(),errors=Camp.Conflicts(Current,picture);
        bool compare=t.Comparing;
        bool solved=Camp.Solved(Current,picture);
        Progress(picture,solved);
        Island.Text=$"{ChaptersText[Index/15]}   ·   第 {Index+1:00} 关   ·   "+(compare?"原盘":"试摆");
        Saving.Text=compare?"只读对照   ·   Esc 返回试摆":"试摆不存盘   ·   Esc 放弃试摆";
        if(!compare&&travel.Guided[Index])Saving.Text="副本不存盘   ·   本次已使用辅助";
        CheckButton.Visibility=Visibility.Visible;
        CheckButton.IsEnabled=!compare&&!solved&&t.Result==null;
        CheckButton.Content=compare?"对照时不能检查":solved?"试摆已完成":
            t.Result!=null?"已检查当前试摆":travel.Guided[Index]?"检查能否完成":"检查能否完成  ·  使用辅助";
        TrialButton.Content="放弃试摆";
        TrialButton.ToolTip="恢复原棋盘和原来的撤销记录";
        TrialButton.IsEnabled=true;
        LevelsButton.IsEnabled=false;
        UndoButton.IsEnabled=t.CanUndo;RedoButton.IsEnabled=t.CanRedo;
        RestartButton.Content="还原";
        RestartButton.ToolTip="清空这次试摆的改动，仍可撤销";
        RestartButton.IsEnabled=!compare&&t.Changed;
        MapButton.Content=compare?"回到试摆":"对照原盘";
        MapButton.ToolTip="在原棋盘和试摆棋盘之间切换，蓝角是两者不同的地方";
        MapButton.IsEnabled=t.Changed;
        ActionButton.IsEnabled=t.CanAdopt;
        ActionButton.Content=delta.Length==0?"采用试摆":$"采用试摆  ·  {delta.Length} 格";
        Status.Foreground=(Brush)FindResource("Blue");
        if(compare)
        {
            Status.Text=$"对照原盘   ·   {delta.Length} 格不同";
            Detail.Text="这是进入试摆前的棋盘，只能查看。蓝角标出与试摆不同的格子。";
        }
        else if(t.Result==Camp.Verdict.Conflict)
        {
            Status.Foreground=Alert;Status.Text="有直接冲突";
            Detail.Text="红框里的帐篷已违反规则。先改动或撤销，再检查这次试摆。";
        }
        else if(t.Result==Camp.Verdict.DeadEnd)
        {
            Status.Foreground=Alert;Status.Text="没有直接冲突，但无法完成";
            Detail.Text="保留当前所有帐篷和排除标记就无法通关。试着撤销或改动几格，再检查。";
        }
        else if(t.Result==Camp.Verdict.Possible)
        {
            Status.Foreground=Green;Status.Text="可以继续完成";
            Detail.Text="保留这些帐篷和排除标记，至少有一种完整布局。检查没有替你落子。";
        }
        else if(errors.Length>0)
        {
            Status.Foreground=Alert;Status.Text="先修正红框里的冲突";
            Detail.Text="检查相邻的帐篷、行列数量和松树配对。可以撤销试摆，也可以直接改。";
        }
        else if(solved)
        {
            Status.Foreground=Green;Status.Text="试摆成立";
            Detail.Text="每棵树都有了对应的帐篷。采用后才会记录通关，仍可整组撤销。";
        }
        else if(!t.Changed)
        {
            Status.Text="在副本上试一试";
            Detail.Text="可以搭帐篷和做标记。蓝角表示改动，试摆中的撤销、重做只影响副本。";
        }
        else
        {
            Status.Text=$"试摆中   ·   已改 {delta.Length} 格";
            Detail.Text="蓝角标出改动。暂时没有冲突，仍需确认后续能否配对。采用后可整组撤销。";
        }
        Board.Show(Current,picture,errors,-1,[],[],delta,compare);
    }
}

using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Automation;

namespace TidalCamp;

public partial class MainWindow : Window
{
    private static readonly string[] ChaptersText=["浅湾","松岸","礁湖","远岬"];
    private readonly Travel travel;
    private readonly string directory;
    private readonly bool blocked;
    private sealed record Step(byte[] Board,bool Guided,bool Reset);
    private readonly List<Step> undo=new(),redo=new();
    private bool showPairs=true;
    private int[] preview=[];
    private int lastMarked;
    private (int Cell,byte Value,string Reason)? hint;
    private bool completed,justReset;
    private int Index=>travel.Current;
    private Level Current=>Islands.All[Index];
    private byte[] Cells=>travel.Boards[Index];
    private static readonly Brush Green=new SolidColorBrush(Color.FromRgb(21,115,76));
    private static readonly Brush Alert=new SolidColorBrush(Color.FromRgb(182,52,42));

    public MainWindow():this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TidalCamp")){}
    internal MainWindow(string folder)
    {
        InitializeComponent();directory=folder;
        travel=Travel.Read(folder,out blocked);
        Board.Edit+=Edit;
        Track.SizeChanged+=(_,_)=>{
            var board=trial?.View()??Cells;
            Progress(board,trial==null?completed:Camp.Solved(Current,board));
        };
        Refresh(false);
    }

    private Step Snapshot(bool reset)=>new((byte[])Cells.Clone(),travel.Guided[Index],reset);
    private void StopPreview()
    {
        preview=[];lastMarked=0;showPairs=true;hint=null;justReset=false;
    }
    private void Remember(bool reset=false)
    {
        redo.Clear();StopPreview();
        if(undo.Count>=180)undo.RemoveAt(0);
        undo.Add(Snapshot(reset));
    }
    private void Edit(int i,byte tool)
    {
        if(trial!=null)
        {
            if(!Overlay.IsVisible&&trial.Edit(i,tool))Refresh(false);
            return;
        }
        if(completed || Overlay.IsVisible || i<0 || i>=Cells.Length ||
            Current.Trees.Contains(i) || Current.Water.Contains(i) || tool is not (1 or 2))return;
        Remember();hint=null;justReset=false;
        Cells[i]=Cells[i]==tool?(byte)0:tool;
        Refresh();
    }

    private void Progress(byte[] board,bool solved)
    {
        int have=board.Count(v=>v==1),target=Current.Trees.Length;
        Count.Text=$"{have} / {target} 顶";
        Fill.Width=Track.ActualWidth*Math.Min(1.0,(double)have/target);
        Fill.Background=solved?Green:(Brush)FindResource("Blue");
    }

    private void Refresh(bool save=true)
    {
        if(trial!=null){ShowTrial(trial);return;}
        int[] errors=Camp.Conflicts(Current,Cells);
        completed=Camp.Solved(Current,Cells);
        if(completed)
        {
            travel.Cleared[Index]=true;
            if(!travel.Guided[Index])travel.Solo[Index]=true;
        }
        CheckButton.Visibility=Visibility.Collapsed;
        TrialButton.Content="进入试摆";
        TrialButton.ToolTip=completed?"重玩或撤销后可试摆":"在副本上尝试，合适时一次采用";
        TrialButton.IsEnabled=!completed;
        LevelsButton.IsEnabled=ActionButton.IsEnabled=true;
        RestartButton.Content="重玩";RestartButton.ToolTip=null;
        Progress(Cells,completed);
        Total.Text=$"已通关 {travel.Cleared.Count(v=>v)} / {Islands.All.Length}   ·   独立完成 {travel.Solo.Count(v=>v)}";
        Island.Text=$"{ChaptersText[Index/15]}   ·   第 {Index+1:00} 关";
        SizeLabel.Text=$"{Current.Size} × {Current.Size}   ·   {Current.Trees.Length} 棵松树";
        UndoButton.IsEnabled=undo.Count>0;
        RedoButton.IsEnabled=redo.Count>0;
        int[] available=Camp.Exclusions(Current,Cells);
        MapButton.Content=completed?(showPairs?"隐藏配对":"查看配对"):preview.Length>0?"取消预览":
            errors.Length>0?"先修正冲突":available.Length==0?"没有可批量排除的格子":"预览排除  ·  使用辅助";
        MapButton.IsEnabled=completed||available.Length>0;
        MapButton.ToolTip=completed?"显示或隐藏一组合法配对":"只按已放帐篷和当前棋盘推断。预览即计为使用辅助。";
        RestartButton.IsEnabled=Cells.Any(v=>v!=0)||travel.Guided[Index];
        Status.Foreground=(Brush)FindResource("Ink");
        if(completed)
        {
            Status.Foreground=Green;
            Status.Text=travel.Cleared.All(v=>v)?"全部营地已点亮":"营地建成";
            Detail.Text=(travel.Guided[Index]?"本次使用了辅助。":"你独立完成了这一关。")+
                $"所有 {Current.Trees.Length} 棵松树都有了对应的帐篷。";
            ActionButton.Content=Index+1<Islands.All.Length?"前往下一关":"查看全部关卡";
        }
        else if(preview.Length>0)
        {
            Status.Text=$"可排除 {preview.Length} 格";
            Detail.Text="蓝点表示无相邻松树、行列已满或紧挨帐篷。若移动帐篷，请重新核对标记。";
            ActionButton.Content=$"一起标记 {preview.Length} 格";
        }
        else if(hint is { } h)
        {
            Status.Foreground=(Brush)FindResource("Blue");
            Status.Text=$"提示   ·   第 {h.Cell/Current.Size+1} 行第 {h.Cell%Current.Size+1} 列";
            Detail.Text=h.Reason;
            ActionButton.Content=h.Value==1?"在这里搭帐篷":"清除这一格";
        }
        else
        {
            ActionButton.Content="给我一个提示";
            if(errors.Length>0)
            {
                Status.Foreground=Alert;
                Status.Text="检查红框里的帐篷";
                Detail.Text="看看帐篷是否相邻、超出行列数，或无法各自配到一棵树。";
            }
            else if(lastMarked>0)
            {
                Status.Text=$"已排除 {lastMarked} 格";
                Detail.Text="可用一次撤销移除整批标记。若之后挪动帐篷，请重新核对周围的标记。";
            }
            else if(justReset)
            {
                Status.Text="重新扎营";
                Detail.Text="保留了以往通关成绩。点「撤销」可以恢复刚才的棋盘。";
            }
            else if(!Cells.Contains((byte)1))
            {
                Status.Text=Index==0?"从右上角的松树开始":"寻找唯一的营位";
                Detail.Text=Index==0?"最右列需要 0 顶帐篷。右上角那棵树只剩左边一格可以扎营。":"先排除数字为 0 的行和列，再找只有一处能扎营的松树。";
            }
            else
            {
                Status.Text="继续找下一处营位";
                Detail.Text="已满足数量的行列不用再放帐篷。你可以用右键排除剩余空地。";
            }
        }
        Board.Show(Current,Cells,errors,hint?.Cell??-1,preview,completed&&showPairs?Camp.Pairs(Current,Cells):[]);
        if(!save&&Saving.Text.Length>0)return;
        if(blocked) Saving.Text="旧存档异常，已保留原件。本次不保存";
        else if(save)Saving.Text=travel.Store(directory)?"进度已保存到本机":"保存失败，请先不要关闭";
        else Saving.Text="进度自动保存在本机";
        if(travel.Guided[Index]&&!completed&&!blocked&&(!save||Saving.Text=="进度已保存到本机"))
            Saving.Text="本次已使用辅助   ·   重玩可独立挑战";
    }

    private void MapClicked(object sender,RoutedEventArgs e)
    {
        if(trial!=null){if(trial.ToggleComparison())Refresh(false);return;}
        if(completed){showPairs=!showPairs;Refresh(false);return;}
        if(preview.Length>0){StopPreview();Refresh(false);return;}
        int[] marks=Camp.Exclusions(Current,Cells);
        if(marks.Length==0)return;
        StopPreview();preview=marks;
        travel.Guided[Index]=true;redo.Clear();Refresh();
    }
    private void ActionClicked(object sender,RoutedEventArgs e)
    {
        if(trial!=null){Adopt();return;}
        if(preview.Length>0)
        {
            int[] marks=preview;Remember();
            foreach(int p in marks)Cells[p]=2;
            lastMarked=marks.Length;Refresh();return;
        }
        if(completed)
        {
            if(Index+1<Islands.All.Length)Jump(Index+1);else Choose(sender,e);
            return;
        }
        if(hint is { } h)
        {
            Remember();Cells[h.Cell]=h.Value;hint=null;
        }
        else
        {
            var step=Camp.Hint(Current,Cells);
            if(step.Cell<0)return;
            lastMarked=0;hint=step;travel.Guided[Index]=true;redo.Clear();
        }
        justReset=false;Refresh();
    }
    private void Undo(object s,RoutedEventArgs e)
    {
        if(trial!=null){if(trial.Undo())Refresh(false);return;}
        if(undo.Count==0)return;
        var last=undo[^1];undo.RemoveAt(undo.Count-1);
        redo.Add(Snapshot(last.Reset));StopPreview();
        travel.Boards[Index]=last.Board;
        travel.Guided[Index]=last.Guided||(!last.Reset&&travel.Guided[Index]);
        Refresh();
    }
    private void Redo(object s,RoutedEventArgs e)
    {
        if(trial!=null){if(trial.Redo())Refresh(false);return;}
        if(redo.Count==0)return;
        var next=redo[^1];redo.RemoveAt(redo.Count-1);
        undo.Add(Snapshot(next.Reset));StopPreview();
        travel.Boards[Index]=next.Board;
        travel.Guided[Index]=next.Guided||(!next.Reset&&travel.Guided[Index]);
        justReset=next.Reset;Refresh();
    }
    private void Restart(object s,RoutedEventArgs e)
    {
        if(trial!=null){if(trial.Reset())Refresh(false);return;}
        Remember(true);Array.Clear(Cells);
        travel.Guided[Index]=false;
        justReset=true;hint=null;Refresh();
    }

    private void Choose(object s,RoutedEventArgs e)
    {
        if(trial!=null)return;
        Main.IsEnabled=false;Overlay.Visibility=Visibility.Visible;Page(Index/15);CloseButton.Focus();
    }
    private void Page(int page)
    {
        Chapters.Children.Clear();Choices.Children.Clear();
        Button Make(string label,bool selected,string code)
        {
            var button=new Button{Margin=new Thickness(4),Style=(Style)FindResource(selected?"Primary":"Soft"),
                Content=label,Padding=new Thickness(3),FontSize=14};
            AutomationProperties.SetAutomationId(button,code);
            return button;
        }
        for(int i=0;i<4;i++)
        {
            int index=i;int side=5+i;
            var tab=Make($"{ChaptersText[i]}  {side}×{side}",i==page,"Chapter"+i);
            tab.Click+=(_,_)=>Page(index); Chapters.Children.Add(tab);
        }
        for(int i=page*15;i<(page+1)*15;i++)
        {
            int index=i;
            var level=Make($"{i+1:00}",i==Index,"Level"+(i+1));
            level.Height=56;level.FontSize=17;
            if(travel.Cleared[i])
            {
                var row=new StackPanel{Orientation=Orientation.Horizontal};
                row.Children.Add(new TextBlock{ Text=$"{i+1:00}" });
                row.Children.Add(new System.Windows.Shapes.Ellipse {Width=8,Height=8,
                    Fill=new SolidColorBrush(Color.FromRgb(52,199,89)),Margin=new Thickness(8,0,0,0)});
                level.Content=row;
            }
            AutomationProperties.SetName(level,$"第 {i+1} 关"+(travel.Solo[i]?"，独立完成":travel.Cleared[i]?"，已通关":""));
            level.Click+=(_,_)=>Jump(index); Choices.Children.Add(level);
        }
    }
    private void Jump(int i)
    {
        if(trial!=null)return;
        if(i!=Index)
        {
            undo.Clear();redo.Clear();StopPreview();travel.Current=i;
        }
        Dismiss(this,new RoutedEventArgs());Refresh();
    }
    private void Dismiss(object s,RoutedEventArgs e)
    {
        Overlay.Visibility=Visibility.Collapsed;Main.IsEnabled=true;Board.Focus();
    }
    private void Keys(object s,KeyEventArgs e)
    {
        if(Overlay.IsVisible)
        {
            if(e.Key==Key.Escape){Dismiss(s,e);e.Handled=true;}
            return;
        }
        if(!Board.IsKeyboardFocused && Keyboard.Modifiers==ModifierKeys.None &&
           e.Key is Key.Left or Key.Right or Key.Up or Key.Down or Key.X)
        {
            Board.Focus();
            Board.RaiseEvent(new KeyEventArgs(e.KeyboardDevice,e.InputSource,e.Timestamp,e.Key)
                {RoutedEvent=Keyboard.KeyDownEvent});
            e.Handled=true;
            return;
        }
        if(e.Key==Key.Escape&&e.IsRepeat){e.Handled=true;return;}
        if(e.Key==Key.Escape&&trial!=null)
        {
            if(trial.Comparing)MapClicked(s,e);
            else ToggleTrial(s,e);
            e.Handled=true;return;
        }
        if(e.Key==Key.Escape&&preview.Length>0)
        {StopPreview();Refresh(false);e.Handled=true;return;}
        if(e.Key==Key.Y&&Keyboard.Modifiers==ModifierKeys.Control)
        {Redo(s,e);e.Handled=true;return;}
        if(e.Key==Key.Z && Keyboard.Modifiers==ModifierKeys.Control)
        {Undo(s,e);e.Handled=true;}
    }
}
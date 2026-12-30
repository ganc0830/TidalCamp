namespace TidalCamp;

// Trial boards have no reference to Travel. Only the caller can adopt a verified snapshot.
public sealed class CampTrial
{
    private const int HistoryLimit = 180;
    private readonly Level level;
    private readonly byte[] start;
    private readonly List<byte[]> states=[];
    private int current;
    private byte[] Live=>states[current];
    public bool Comparing {get;private set;}
    public bool CanUndo=>!Comparing&&current>0;
    public bool CanRedo=>!Comparing&&current+1<states.Count;
    public bool Changed=>!start.AsSpan().SequenceEqual(Live);
    public Camp.Verdict? Result {get;private set;}
    public bool CanAdopt=>!Comparing&&Changed&&Result!=Camp.Verdict.DeadEnd&&Camp.Conflicts(level,Live).Length==0;
    public bool Check()
    {
        if(Comparing||Result!=null||Camp.Solved(level,Live))return false;
        Result=Camp.CheckPosition(level,Live);
        return true;
    }
    public CampTrial(Level course, byte[] cells)
    {
        ArgumentNullException.ThrowIfNull(course);
        ArgumentNullException.ThrowIfNull(cells);
        if(cells.Length!=course.Size*course.Size||cells.Any(x=>x>2)||
           course.Trees.Concat(course.Water).Any(i=>cells[i]!=0))
            throw new ArgumentException("试摆需要与当前关卡相符的棋盘。",nameof(cells));
        level=course;
        start=(byte[])cells.Clone();
        states.Add(start);
    }
    public byte[] View()=>(byte[])(Comparing?start:Live).Clone();
    public int[] Delta()=>Enumerable.Range(0,start.Length).Where(i=>Live[i]!=start[i]).ToArray();
    public bool Edit(int index,byte tool)
    {
        if(Comparing||index<0||index>=start.Length||tool is not (1 or 2)||
           level.Trees.Contains(index)||level.Water.Contains(index))return false;
        var next=View();
        next[index]=next[index]==tool?(byte)0:tool;
        Append(next);return true;
    }
    private void Append(byte[] next)
    {
        Result=null;
        if(CanRedo)states.RemoveRange(current+1,states.Count-current-1);
        states.Add(next);
        if(states.Count>HistoryLimit+1)states.RemoveAt(0);
        current=states.Count-1;
    }
    public bool Reset()
    {
        if(Comparing||!Changed)return false;
        Append(start);return true;
    }
    public bool ToggleComparison()
    {
        if(!Changed)return false;
        Comparing=!Comparing;return true;
    }
    public bool Undo(){if(!CanUndo)return false;current--;Result=null;return true;}
    public bool Redo(){if(!CanRedo)return false;current++;Result=null;return true;}
    public bool TryAdopt(Level course,byte[] original,out byte[] candidate)
    {
        candidate=[];
        if(!ReferenceEquals(level,course)||!start.AsSpan().SequenceEqual(original)||!CanAdopt)return false;
        candidate=View();return true;
    }
}

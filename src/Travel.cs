using System.IO;
using System.Text.Json;

namespace TidalCamp;

// A snapshot per island. A cleared island stays in the log while replaying.
public sealed class Travel
{
    public int Current { get; set; }
    public byte[][] Boards { get; set; } = Islands.All.Select(l=>new byte[l.Size*l.Size]).ToArray();
    public bool[] Cleared { get; set; } = new bool[Islands.All.Length];
    public bool[] Guided { get; set; } = new bool[Islands.All.Length];
    public bool[] Solo { get; set; } = new bool[Islands.All.Length];

    public static bool Valid(Travel? t)
    {
        int n=Islands.All.Length;
        if (t==null || t.Current<0 || t.Current>=n || t.Boards?.Length!=n ||
            t.Cleared?.Length!=n || t.Guided?.Length!=n || t.Solo?.Length!=n) return false;
        for(int k=0;k<n;k++)
        {
            var l=Islands.All[k]; var b=t.Boards[k];
            if (b==null || b.Length!=l.Size*l.Size || b.Any(v=>v>2) ||
                l.Trees.Concat(l.Water).Any(i=>b[i]!=0) || (t.Solo[k]&&!t.Cleared[k])) return false;
        }
        return true;
    }

    public static Travel Read(string folder, out bool failed)
    {
        failed=false;
        string file=Path.Combine(folder,"islands-v1.json");
        if(!File.Exists(file))return new();
        try
        {
            var fi=new FileInfo(file);
            if(fi.Length<=32768 && fi.LinkTarget is null)
            {
                var t=JsonSerializer.Deserialize<Travel>(File.ReadAllBytes(file));
                if(Valid(t))return t!;
            }
        }
        catch(Exception e) when(e is JsonException or IOException or UnauthorizedAccessException) { }
        failed=true;
        return new();
    }

    public bool Store(string folder)
    {
        string path=Path.Combine(folder,"islands-v1.json"), tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            Directory.CreateDirectory(folder);
            using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            { JsonSerializer.Serialize(f,this); f.Flush(true); }
            File.Move(tmp,path,true);
            return true;
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException)
        {
            try { File.Delete(tmp); } catch(IOException){} catch(UnauthorizedAccessException){}
            return false;
        }
    }

    public static List<string> Check()
    {
        var log=new List<string>();
        void Assert(bool ok,string s){if(!ok)throw new Exception(s);log.Add(s);}
        var t=new Travel();
        Assert(Valid(t),"初始存档");
        t.Current=Islands.All.Length-1;
        t.Cleared[0]=t.Solo[0]=true;
        t.Boards[0][Islands.All[0].Answer[0]]=1;
        var bytes=JsonSerializer.SerializeToUtf8Bytes(t);
        var other=JsonSerializer.Deserialize<Travel>(bytes)!;
        Assert(Valid(other)&&other.Solo[0]&&other.Current==t.Current&&other.Boards[0].SequenceEqual(t.Boards[0])&&bytes.Length<32768,"多岛屿保存与回读");
        t.Current=-1; Assert(!Valid(t),"拒绝越界关卡");t.Current=0;
        t.Boards[0][Islands.All[0].Trees.First()]=1;
        Assert(!Valid(t),"拒绝在树上搭帐的存档");
        t.Boards[0]=[1,2];Assert(!Valid(t),"拒绝残缺棋盘");
        return log;
    }
}
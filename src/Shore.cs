using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Automation;

namespace TidalCamp;

public sealed class Shore : FrameworkElement
{
    private Level level=Islands.All[0];
    private byte[] map=Array.Empty<byte>();
    private HashSet<int> bad=new(),proposal=new();
    private (int Tree,int Tent)[] pairs=[];
    private HashSet<int> changed=new();
    private bool compare;
    internal int Pointer=>cursor;
    internal void RestoreCursor(int value)=>cursor=value;
    private int hover=-1, cursor, hint=-1;
    private double step, left, top;
    private static readonly Dictionary<string,Brush> colors=new();
    private static readonly Dictionary<string,Geometry> art=new();
    public event Action<int,byte>? Edit;
    public Shore()
    {
        Focusable=true;
        SnapsToDevicePixels=true;
        FocusVisualStyle=null;
        MouseLeave+=(_,_)=>{hover=-1;InvalidateVisual();};
        IsKeyboardFocusedChanged+=(_,_)=>InvalidateVisual();
    }

    public void Show(Level l,byte[] b,int[] errors,int next,int[] marks,(int Tree,int Tent)[] matching,int[]? differences=null,bool readOnly=false)
    {
        if(!ReferenceEquals(level,l)) { cursor=0; hover=-1; }
        level=l;map=b;bad=errors.ToHashSet();hint=next;proposal=marks.ToHashSet();pairs=matching;
        changed=differences?.ToHashSet()??new HashSet<int>();
        compare=readOnly;
        Cursor=Editable(hover)?Cursors.Hand:Cursors.Arrow;
        if(next>=0)cursor=next;
        Announce(); InvalidateVisual();
    }
    private void Announce()
    {
        string cell=level.Trees.Contains(cursor)?"松树":level.Water.Contains(cursor)?"潮池":
            map[cursor]==1?"帐篷":map[cursor]==2?"排除标记":proposal.Contains(cursor)?"建议排除":"空地";
        int pair=Array.FindIndex(pairs,p=>p.Tent==cursor||p.Tree==cursor);
        if(pair>=0)cell+=$"，配对 {pair+1}";
        if(changed.Contains(cursor))cell+="，试摆有改动";
        if(compare)cell+="，原盘只读";
        int n=level.Size;
        AutomationProperties.SetName(this,$"第 {cursor/n+1} 行 第 {cursor%n+1} 列，{cell}，行目标 {level.Rows[cursor/n]}，列目标 {level.Cols[cursor%n]}");
    }
    private int At(Point p)
    {
        if(step<=0)return -1;
        int x=(int)Math.Floor((p.X-left)/step),y=(int)Math.Floor((p.Y-top)/step);
        return x>=0 && y>=0 && x<level.Size && y<level.Size ? y*level.Size+x : -1;
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        int c=At(e.GetPosition(this));
        if(c==hover)return;
        hover=c;
        Cursor=Editable(c)?Cursors.Hand:Cursors.Arrow;
        InvalidateVisual();
    }
    private bool Editable(int c)=>!compare&&c>=0 && !level.Trees.Contains(c)&&!level.Water.Contains(c);
    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        int c=At(e.GetPosition(this));
        if(c<0||e.ChangedButton is not (MouseButton.Left or MouseButton.Right))return;
        Focus();cursor=c;Announce();InvalidateVisual();e.Handled=true;
        if(Editable(c))Edit?.Invoke(c,(byte)(e.ChangedButton==MouseButton.Left?1:2));
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        int n=level.Size;
        switch(e.Key)
        {
            case Key.Left: if(cursor%n>0)cursor--;break;
            case Key.Right: if(cursor%n+1<n)cursor++;break;
            case Key.Up: if(cursor>=n)cursor-=n;break;
            case Key.Down: if(cursor+n<n*n)cursor+=n;break;
            case Key.Space: case Key.Enter: case Key.X:
                if(!e.IsRepeat && Editable(cursor))Edit?.Invoke(cursor,(byte)(e.Key==Key.X?2:1));break;
            default:return;
        }
        Announce();InvalidateVisual();e.Handled=true;
    }

    private static Brush B(string hex)
    {
        if(colors.TryGetValue(hex,out var brush))return brush;
        brush=(Brush)new BrushConverter().ConvertFromString("#"+hex)!;
        brush.Freeze(); colors.Add(hex,brush);
        return brush;
    }
    private static void Shape(DrawingContext d,string color,string path)
    {
        if(!art.TryGetValue(path,out var g))
        { g=Geometry.Parse(path);g.Freeze();art.Add(path,g); }
        d.DrawGeometry(B(color),null,g);
    }
    private static void DrawCell(DrawingContext d,int k)
    {
        if(k==3)
        {
            d.DrawEllipse(B("C9DED2"),null,new Point(50,83),28,6);
            Shape(d,"966341","M45,62 H55 V84 H45Z");
            Shape(d,"135D55","M50,11 L24,49 H33 L16,75 Q50,82 84,75 L67,49 H76Z");
            Shape(d,"23816C","M50,11 L24,49 H33 L16,75 50,70Z");
            Shape(d,"299374","M50,11 L22,55 Q50,62 78,55Z");
            Shape(d,"43AE88","M50,11 L22,55 50,52Z");
            Shape(d,"50BA96","M50,10 L31,38 50,34Z");
            Shape(d,"2A987B","M50,10 V34 L69,38Z");
        }
        else if(k==4)
        {
            Shape(d,"92CBDA","M4,66 Q20,52 42,64 T84,66 L96,60 V84 Q96,96 84,96 H16 Q4,96 4,84Z");
            Shape(d,"FAFFFF","M15,45 Q25,35 35,45 Q45,55 55,45 Q65,35 75,45 L75,50 Q65,40 55,50 Q45,60 35,50 Q25,40 15,50Z");
            Shape(d,"ECFEFF","M39,69 Q50,59 61,69 Q72,79 83,69 V74 Q72,84 61,74 Q50,64 39,74Z");
            d.DrawEllipse(B("FAFFFF"),null,new Point(78,27),4,4);
        }
        else if(k==1)
        {
            d.DrawEllipse(B("E9D7B9"),null,new Point(51,80),39,6);
            Shape(d,"674739","M38,14 H41 V38 H38Z");
            Shape(d,"ED6748","M41,14 L64,20 L41,25Z");
            Shape(d,"D77729","M39,29 L67,33 L92,76 L66,80Z");
            Shape(d,"F29537","M39,29 L67,33 L81,59 L57,56Z");
            Shape(d,"FFBC56","M10,80 L39,29 L68,80Z");
            Shape(d,"774635","M23,80 L39,49 L55,80Z");
            Shape(d,"FFF0BB","M12,78 L38,29 H41 L68,78 H63 L39,37 16,78Z");
            Shape(d,"FFDF91","M39,49 L23,80 L34,74Z");
        }
        else if(k==2)
        {
            Shape(d,"899BA1","M33,37 L37,33 50,46 63,33 67,37 54,50 67,63 63,67 50,54 37,67 33,63 46,50Z");
        }
    }

    protected override void OnRender(DrawingContext d)
    {
        base.OnRender(d);
        if(map.Length==0)return;
        d.DrawRectangle(Brushes.Transparent,null,new Rect(RenderSize));
        int n=level.Size;
        step=Math.Min(ActualWidth,ActualHeight)/(n+.68);
        if(step<1)return;
        left=(ActualWidth-step*(n+.68))/2+step*.60;
        top=(ActualHeight-step*(n+.68))/2+step*.60;
        double gap=Math.Max(2,step*.033),r=step*.13;
        int[] rows=new int[n],cols=new int[n];
        int active=hover>=0?hover:IsKeyboardFocused?cursor:-1;
        for(int i=0;i<n*n;i++)
        {
            int row=i/n,col=i%n;
            if(map[i]==1){rows[row]++;cols[col]++;}
            int kind=level.Trees.Contains(i)?3:level.Water.Contains(i)?4:map[i];
            double x=left+col*step,y=top+row*step;
            var box=new Rect(x+gap,y+gap,step-2*gap,step-2*gap);
            bool lined=active>=0&&(active/n==row||active%n==col);
            string fill=bad.Contains(i)?"FFEAE7":kind switch
            {
                1=>"FFF4DC",3=>"E1F1E8",4=>"BCE5F0",_=>lined?"E6F1FC":"F1F4F6"
            };
            string? edge=bad.Contains(i)?"DA392F":hint==i?"0071E3":i==cursor&&IsKeyboardFocused?"62A9F2":i==hover?"9CCBFA":null;
            d.DrawRoundedRectangle(B(fill),edge==null?null:new Pen(B(edge),hint==i?3:2),box,r,r);
            if(proposal.Contains(i))
            {
                var center=new Point(x+step*.5,y+step*.5);
                d.DrawEllipse(B("D4E9FF"),null,center,step*.17,step*.17);
                d.DrawEllipse(B("0071E3"),null,center,step*.074,step*.074);
            }
            if(changed.Contains(i))
            {
                d.PushTransform(new TranslateTransform(x,y));
                d.PushTransform(new ScaleTransform(step/100,step/100));
                Shape(d,"FFFFFF","M8,29V16Q8,8 16,8H29Z");
                Shape(d,"0066CC","M9,26V16Q9,9 16,9H26Z");
                d.Pop();d.Pop();
            }
            if(kind>0)
            {
                d.PushTransform(new TranslateTransform(x,y));
                d.PushTransform(new ScaleTransform(step/100,step/100));
                DrawCell(d,kind);
                d.Pop();d.Pop();
            }
        }
        for(int i=0;i<pairs.Length;i++)
        {
            var (a,b)=pairs[i];
            double x0=left+(a%n+.5)*step,y0=top+(a/n+.5)*step;
            double x1=left+(b%n+.5)*step,y1=top+(b/n+.5)*step;
            var mid=new Point((x0+x1)/2,(y0+y1)/2);
            var box=new Rect(Math.Min(x0,x1)-step*.46,Math.Min(y0,y1)-step*.46,
                Math.Abs(x1-x0)+step*.92,Math.Abs(y1-y0)+step*.92);
            d.DrawRoundedRectangle(null,new Pen(B("24805F"),Math.Clamp(step*.033,1.4,2.6)),box,r,r);
            double rad=Math.Clamp(.137*step,8.6,13.6);
            d.DrawEllipse(B("146A52"),new Pen(Brushes.White,1.5),mid,rad,rad);
            var text=new FormattedText((i+1).ToString(CultureInfo.InvariantCulture),CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,new Typeface("Segoe UI Semibold"),rad*1.12,Brushes.White,VisualTreeHelper.GetDpi(this).PixelsPerDip);
            d.DrawText(text,new Point(mid.X-text.Width/2,mid.Y-text.Height/2));
        }
        void Label(int v,int target,double x,double y)
        {
            bool full=v==target;
            string ink=v>target?"CC352A":full?"146A52":"40484E";
            if(full||v>target)d.DrawEllipse(B(full?"E1F4E9":"FFEAE7"),null,new Point(x,y),step*.217,step*.217);
            var text=new FormattedText(target.ToString(CultureInfo.InvariantCulture),CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,new Typeface("Segoe UI Semibold"),Math.Clamp(.274*step,14,24),B(ink),VisualTreeHelper.GetDpi(this).PixelsPerDip);
            d.DrawText(text,new Point(x-text.Width/2,y-text.Height/2));
        }
        for(int i=0;i<n;i++)
        {
            Label(rows[i],level.Rows[i],left-.31*step,top+(i+.5)*step);
            Label(cols[i],level.Cols[i],left+(i+.5)*step,top-.31*step);
        }
    }
}
using System.Windows;
using System.Windows.Media;
using AudioCompanion.Core;

namespace AudioCompanion.Windows;

public sealed class EqCurve : FrameworkElement
{
    public double[] Gains {get;set;}=new double[7];
    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);var w=ActualWidth;var h=ActualHeight;if(w<=0||h<=0)return;
        var line=new Pen(new SolidColorBrush(Color.FromRgb(52,38,71)),1);
        for(int i=0;i<5;i++){var y=8+(h-16)*i/4;dc.DrawLine(line,new(8,y),new(w-8,y));}
        var points=Gains.Select((g,i)=>new Point(12+(w-24)*i/6,8+(10-g)*(h-16)/20)).ToArray();
        var area=new StreamGeometry();using(var c=area.Open()){c.BeginFigure(new(12,h-8),true,true);foreach(var p in points)c.LineTo(p,true,false);c.LineTo(new(w-12,h-8),true,false);}
        dc.DrawGeometry(new SolidColorBrush(Color.FromArgb(40,124,58,237)),null,area);
        var pen=new Pen(new SolidColorBrush(Color.FromRgb(167,139,250)),2.5);
        for(int i=1;i<points.Length;i++)dc.DrawLine(pen,points[i-1],points[i]);
        foreach(var p in points)dc.DrawEllipse(pen.Brush,null,p,4,4);
    }
}

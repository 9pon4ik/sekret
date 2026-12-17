using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Reflection;

sealed class Art : IDisposable {
    readonly Bitmap[,] cells=new Bitmap[11,8];
    readonly Font talk=new Font("Segoe UI",24,FontStyle.Bold,GraphicsUnit.Pixel);
    readonly StringFormat center=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap};
    static readonly Color Ink=Color.FromArgb(70,34,41);
    static readonly int[] Counts={6,8,8,4,5,8,6,6,6,8,8};
    public Art(){
        using(Stream s=Assembly.GetExecutingAssembly().GetManifestResourceStream("sekret.png"))
        using(Bitmap sheet=new Bitmap(s)) {
            if(sheet.Width!=1536 || sheet.Height!=2288)throw new InvalidDataException("Неверный размер анимации.");
            for(int i=0;i<11;i++)for(int j=0;j<Counts[i];j++){
                var cell=new Bitmap(192,208,PixelFormat.Format32bppPArgb);
                using(Graphics g=Graphics.FromImage(cell)){
                    g.CompositingMode=CompositingMode.SourceCopy;
                    g.DrawImage(sheet,new Rectangle(0,0,192,208),j*192,i*208,192,208,GraphicsUnit.Pixel);
                }
                cells[i,j]=cell;
            }
        }
    }
    public void Dispose(){foreach(Bitmap cell in cells)if(cell!=null)cell.Dispose();talk.Dispose();center.Dispose();}
    static int Frame(double t,int n){return Math.Max(0,Math.Min(n-1,(int)(t*n)));}
    public Bitmap Pose(Game a,out bool flip) {
        double f=a.Age/a.Duration;
        int r,c;flip=a.Face<0;
        switch(a.Mode){
            case ActionKind.Chase: case ActionKind.Fetch: case ActionKind.Run:
                r=a.Face>0?1:2;c=(int)(a.Stride*8)%8;flip=false;break;
            case ActionKind.Flip:
                r=7;c=f<.1?2:f<.86?3:4;break;
            case ActionKind.Hop: case ActionKind.Pounce:
                r=4;c=f<.07?0:f<.29?1:f<.76?2:f<.94?3:4;break;
            case ActionKind.Miss:r=5;c=Frame(f,8);break;
            case ActionKind.Wave:r=3;c=new int[]{0,1,2,3,2,3,2,1,0}[Frame(f,9)];break;
            case ActionKind.Sniff:r=8;c=Frame(f,6);break;
            case ActionKind.Love:r=0;c=f>.15&&f<.8?3:1;break;
            case ActionKind.Prize:r=0;c=0;break;
            default:
                if(a.HasMouse && (a.Age<1.6 || a.ScaleTime%4.5>1.3)){
                    r=a.Gaze/8+9;c=a.Gaze%8;flip=false;
                }else{r=6;c=(int)(a.Age*5)%6;}
                break;
        }
        return cells[r,c];
    }
    static void Oval(Graphics g,Color color,float x,float y,float w,float h){
        using(var b=new SolidBrush(color))g.FillEllipse(b,x-w/2,y-h/2,w,h);
    }
    static void Mote(Graphics g,Particle p,Game a){
        float x=(float)(p.X-a.X),y=(float)(p.Y-a.Y);
        float t=(float)(p.Age/p.Life),r=(float)p.Radius*(1-.45f*t);
        int alpha=(int)(255*Math.Min(1,2*(1-t)));
        if(p.Kind==Spark.Dust){
            Oval(g,Color.FromArgb((int)(alpha*.58),255,224,175),x,y,r*(1+2*t),r*1.25f);return;
        }
        if(p.Kind==Spark.Dash){
            using(Pen pen=new Pen(Color.FromArgb((int)(alpha*.85),255,209,111),4)){
                pen.StartCap=pen.EndCap=LineCap.Round;
                g.DrawLine(pen,x,y,x-a.Face*r,y);
            }
            return;
        }
        var state=g.Save();
        g.TranslateTransform(x,y);g.ScaleTransform(r,r);
        using(GraphicsPath path=new GraphicsPath()){
            bool heart=p.Kind==Spark.Heart;
            if(heart){
                g.RotateTransform((float)(14*Math.Sin(x*.07+t*4)));
                path.AddBezier(0f,.88f,-2f,-.21f,-.65f,-1.56f,0f,-.64f);
                path.AddBezier(0f,-.64f,.65f,-1.56f,2f,-.21f,0f,.88f);
            }else{
                g.RotateTransform(116*t);PointF[] rays=new PointF[8];
                for(int i=0;i<8;i++){
                    float rr=i%2==0?1.27f:.39f;
                    rays[i]=new PointF((float)Math.Sin(i*Math.PI/4)*rr,(float)Math.Cos(i*Math.PI/4)*rr);
                }
                path.AddPolygon(rays);
            }
            using(var b=new SolidBrush(Color.FromArgb(alpha,heart?Color.FromArgb(255,87,117):Color.FromArgb(255,196,57))))
            using(var pen=new Pen(Color.FromArgb(alpha,255,252,226),.16f)){
                pen.LineJoin=LineJoin.Round;g.FillPath(b,path);g.DrawPath(pen,path);
            }
            if(heart)Oval(g,Color.FromArgb(alpha,255,219,218),-.55f,-.49f,.31f,.26f);
        }
        g.Restore(state);
    }
    static void Ball(Graphics g,float x,float y,float angle){
        var state=g.Save();
        g.TranslateTransform(x,y);g.RotateTransform(angle);
        using(var b=new LinearGradientBrush(new RectangleF(-24,-24,48,48),Color.FromArgb(211,255,99),Color.FromArgb(36,186,118),53f)){
            g.FillEllipse(b,-22,-22,44,44);
        }
        using(var p=new Pen(Color.Ivory,3.8f)){
            g.DrawBezier(p,-19,-10,-6,-9,-6,9,-19,10);
            g.DrawBezier(p,19,-10,6,-9,6,9,19,10);
        }
        Oval(g,Color.FromArgb(169,255,255,248),-4,-13,11,5);
        using(var p=new Pen(Color.FromArgb(36,61,49),3.6f))g.DrawEllipse(p,-22,-22,44,44);
        g.Restore(state);
    }
    void Bubble(Graphics g,Game a) {
        double appear=Math.Min((a.CaptionDuration-a.CaptionLeft)/.10,a.CaptionLeft/.14);
        double available=Game.Clamp((a.Y-213)/78,0,1);
        int alpha=(int)(255*Game.Clamp(appear,0,1)*available);
        if(alpha<5)return;
        float width=(float)Math.Ceiling(g.MeasureString(a.Caption,talk).Width)+32;
        float dx=(float)Game.Clamp(a.Face*24,-a.X+width/2+6,a.W-a.X-width/2-6);
        float y=(float)(-274+4*Math.Sin(a.Age*5)+9*(1-alpha/255.0)), left=dx-width/2;
        float tail=(float)Game.Clamp(a.Face*28,left+18,left+width-18);
        using(GraphicsPath b=new GraphicsPath()){
            b.AddArc(left,y,36,36,180,90);b.AddArc(left+width-36,y,36,36,270,90);
            b.AddArc(left+width-36,y+14,36,36,0,90);
            b.AddLine(tail+11,y+50,tail-a.Face*4,y+62);b.AddLine(tail-a.Face*4,y+62,tail-10,y+50);
            b.AddArc(left,y+14,36,36,90,90);b.CloseFigure();
            using(var fill=new SolidBrush(Color.FromArgb(alpha,255,247,224)))
            using(var outline=new Pen(Color.FromArgb(alpha,Ink),3.5f))
            using(var ink=new SolidBrush(Color.FromArgb(alpha,Ink))){
                outline.LineJoin=LineJoin.Round;g.FillPath(fill,b);g.DrawPath(outline,b);
                g.DrawString(a.Caption,talk,ink,new RectangleF(left,y-1,width,50),center);
            }
        }
    }
    public void Paint(Graphics g,Game a){
        GraphicsState old=g.Save();
        g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        g.TranslateTransform(240,340);
        if(a.Height<85){
            float s=(float)(1-a.Height/85);
            Oval(g,Color.FromArgb((int)(44*s),32,18,37),0,(float)a.Height-2,130+40*s,14);
            Oval(g,Color.FromArgb((int)(60*s),32,18,37),0,(float)a.Height-1,104+29*s,8);
        }
        foreach(Particle p in a.Fx)if(p.Kind==Spark.Dust||p.Kind==Spark.Dash)Mote(g,p,a);
        bool flip; Bitmap frame=Pose(a,out flip);
        GraphicsState body=g.Save();
        if(a.Turn!=0){
            g.TranslateTransform(0,-108);g.RotateTransform((float)a.Turn);g.TranslateTransform(0,108);
        }
        if(flip)g.ScaleTransform(-1,1);
        float lift=0;
        if(!a.Running&&!a.Flying)lift=(float)(1.15*Math.Sin(a.ScaleTime*4.4));
        g.DrawImage(frame,new RectangleF(-96,-202+lift,192,208),new RectangleF(0,0,192,208),GraphicsUnit.Pixel);
        g.Restore(body);
        if(a.Mode==ActionKind.Fetch)Ball(g,(float)(a.BallX-a.X),(float)(a.BallY-a.Y),(float)(a.BallX*2.35));
        if(a.Carry){
            float f=(float)Game.Clamp(a.Age/.23,0,1);
            f=f*f*(3-2*f);
            float x=(1-f)*(float)(a.BallX-a.X)+f*a.Face*61;
            float y=(1-f)*(float)(a.BallY-a.Y)+f*(-108+lift)-29*(float)Math.Sin(f*Math.PI);
            Ball(g,x,y,13+137*(1-f));
        }
        foreach(Particle p in a.Fx)if(p.Kind==Spark.Heart||p.Kind==Spark.Star)Mote(g,p,a);
        if(a.CaptionLeft>0)Bubble(g,a);
        g.Restore(old);
    }
}

using System;
using System.IO;
using System.Xml;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;

static class Checks {
    static void Check(bool success,string name){if(!success)throw new Exception(name);}
    static Game New(){return new Game(2560/.62,1392/.62,8664);}
    static void Advance(Game g,double t,double x,double y){
        for(int i=0;i<Math.Round(t*100);i++)g.Step(.01,x,y);
    }
    static void Bounds(Game g) {
        Check(g.X>=g.Left-.01 && g.X<=g.Right+.01 && g.Y>=g.MinFeet-.01 && g.Y<=g.Floor+.01,"bounds "+g.Mode);
        Check(g.Fx.Count<=42,"unbounded particles");
    }
    static void Samples(Art art,string dir){
        using(Bitmap frame=new Bitmap(920,316,PixelFormat.Format32bppPArgb))
        using(Graphics g=Graphics.FromImage(frame)){
            g.Clear(Color.FromArgb(42,43,69));
            float[] scales={.44f,.62f,.86f};
            for(int i=0;i<3;i++){
                Game a=New();a.Step(.01,a.X,50);
                if(i==0){a.ThrowBall();Advance(a,.34,700,400);}
                if(i==1){a.Call();Advance(a,.46,a.X+55,a.Y-210);}
                if(i==2){Advance(a,3.8,1500,790);for(int k=0;k<52;k++)a.Step(.01,a.X+30,a.Y-151);}
                var state=g.Save();
                g.TranslateTransform(125+291*i-240*scales[i],287-340*scales[i]);
                g.ScaleTransform(scales[i],scales[i]);art.Paint(g,a);g.Restore(state);
            }
            frame.Save(Path.Combine(dir,"sizes.png"),ImageFormat.Png);
        }
    }
    public static void Run(string file) {
        string dir=Path.GetDirectoryName(Path.GetFullPath(file));Directory.CreateDirectory(dir);
        var tests=new Dictionary<string,Action>();
        tests["run-jump-return"]=delegate{
            Game a=New();double start=a.X,air=0;
            for(int i=0;i<400;i++){a.Step(.01,880,550);Bounds(a);air=Math.Max(air,a.Height);}
            Check(a.X-start>600 && air>=130 && a.Y==a.Floor && a.Jumps>0,"land after run");
        };
        tests["catch-cursor-at-three-heights"]=delegate{
            foreach(double rel in new[]{.14,.6,1.02}){
                Game a=New();a.Call();Advance(a,3.6,a.X+900,a.H*rel);
                Check(a.Hits==1 && a.Y==a.Floor,"missed cursor "+rel);
            }
        };
        tests["escape-and-comic-miss"]=delegate{
            Game a=New();a.Call();Advance(a,.18,a.X+110,400);Advance(a,1.93,3400,200);
            Check(a.Hits==0 && a.Mode==ActionKind.Miss && a.Caption.Length>0,"no reaction to escape");
        };
        tests["hover-and-heart"]=delegate{
            Game a=New();Advance(a,3.7,30,30);Advance(a,.5,a.X+45,a.Y-150);
            Check(a.Pets==1 && a.Mode==ActionKind.Love && a.Fx.Exists(p=>p.Kind==Spark.Heart),"pat");
        };
        tests["shake-and-somersault"]=delegate{
            Game a=New();
            for(int i=0;i<170;i++)a.Step(.01,2050+190*Math.Cos(i*.18),780);
            Check(a.Flips==1,"shake "+a.Flips);
        };
        tests["calm-and-reset"]=delegate{
            Game a=New();a.Calm=true;
            for(int i=0;i<420;i++)a.Step(.01,2050+190*Math.Cos(i*.18),780);
            a.ResetPointer();a.Step(.01,400,320);
            Check(a.Flips==0 && a.Jumps==0 && a.Mode!=ActionKind.Chase,"calm");
        };
        tests["fetch-bounce-and-return"]=delegate{
            Game a=New();a.ThrowBall();bool prize=false;
            for(int i=0;i<435;i++){a.Step(.01,437,543);prize|=a.Carry;Bounds(a);}
            Check(prize&&a.Bounces>0,"fetch");
        };
        tests["moving-pointer-without-call"]=delegate{
            Game a=New();for(int i=0;i<60;i++)a.Step(.01,1340+i*8,a.Floor-338);
            Check(a.Mode==ActionKind.Chase || a.Mode==ActionKind.Pounce,"natural chase");
        };
        tests["bounds-and-render"]=delegate{
            using(Art art=new Art())using(var bmp=new Bitmap(480,440))using(var canvas=Graphics.FromImage(bmp)){
                Samples(art,dir);
                foreach(int width in new[]{840,1366,2560,3840}){
                    Game a=new Game(width/.62,width*.52/.62,width);
                    for(int i=0;i<11000;i++){
                        if(i%919==10)a.Call(); if(i%1357==1)a.Trick(); if(i%789==34)a.ThrowBall();
                        if(i%2071==0)a.Resize(width/.86,width*.55/.86);
                        a.Step(i%3==1?.04:.016, a.W*(.5+.55*Math.Sin(i*.021)),a.H*(.5+.6*Math.Cos(i*.033)));
                        Bounds(a);
                        if(i%100==0){canvas.Clear(Color.Transparent);art.Paint(canvas,a);}
                    }
                }
            }
        };
        int failed=0;
        using(XmlWriter xml=XmlWriter.Create(file,new XmlWriterSettings{Indent=true})){
            xml.WriteStartElement("testsuites");xml.WriteStartElement("testsuite");xml.WriteAttributeString("name","Sekret");
            xml.WriteAttributeString("tests",tests.Count.ToString());
            foreach(var pair in tests){
                xml.WriteStartElement("testcase");xml.WriteAttributeString("name",pair.Key);xml.WriteAttributeString("classname","Sekret");
                try{pair.Value();}catch(Exception e){failed++;xml.WriteStartElement("failure");xml.WriteAttributeString("message",e.Message);xml.WriteString(e.ToString());xml.WriteEndElement();}
                xml.WriteEndElement();
            }
            xml.WriteEndElement();xml.WriteEndElement();
        }
        Check(failed==0,"Failed: "+failed);
    }
}

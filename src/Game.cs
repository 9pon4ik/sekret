using System;
using System.Collections.Generic;

enum ActionKind { Rest, Run, Chase, Hop, Pounce, Flip, Wave, Love, Miss, Sniff, Fetch, Prize }
enum Spark { Star, Heart, Dust, Dash }
sealed class Particle {
    public double X,Y,VX,VY,Age,Life,Radius;
    public Spark Kind;
}

sealed class Game {
    public double W,H,X,Y,Floor,ScaleTime,Age,Stride,Speed,LandTime=10,Duration,Turn;
    public double MouseX,MouseY,BallX,BallY;
    public int Face=1, Gaze, Hits, Jumps, Flips, Pets, Bounces;
    public bool Calm, HasMouse, Carry;
    public ActionKind Mode;
    public string Caption="";
    public double CaptionLeft, CaptionDuration;
    public readonly List<Particle> Fx=new List<Particle>();
    public bool Resting { get { return (Mode==ActionKind.Rest || Mode==ActionKind.Sniff) && Fx.Count==0 && CaptionLeft<=0 && LandTime>.25; } }
    public bool Flying { get {return Mode==ActionKind.Hop||Mode==ActionKind.Pounce||Mode==ActionKind.Flip;} }
    public bool Running { get {return Mode==ActionKind.Run||Mode==ActionKind.Chase||Mode==ActionKind.Fetch;} }
    public double Left { get {return Math.Min(96,W*.5);} }
    public double Right { get {return W-Left;} }
    public double MinFeet { get {return Math.Min(Floor,209);} }
    public double Height { get {return Floor-Y;} }
    private double goal, maxHeight, airSpeed, idleMouse, lastGesture=-10, lastPat=-10, chaseReady, patTime;
    private double sweepStart,sweepEnd,turnTime,burst,airLeft,airRight,trackTime,lookTime,approach;
    private int sweepDir,reversals,playCount;
    private double ballV,ballFall;
    private bool wantCall,wantTrick,wantBall,jumped,touched,patted;
    private readonly Random dice;
    public Game(double w,double h,int seed) {
        dice=new Random(seed);
        Resize(w,h);
        X=Clamp(w*.25,Left,Right); Y=Floor;
        RunTo(w*.72);
    }
    public static double Clamp(double x,double a,double b) { return x<a?a:x>b?b:x; }
    double Rand(double a,double b){return a+dice.NextDouble()*(b-a);}
    string Pick(params string[] values){return values[dice.Next(values.Length)];}
    public void Resize(double w,double h) {
        W=Math.Max(1,w);H=Math.Max(1,h);Floor=Math.Max(0,H-10);
        X=Clamp(X,Left,Right);Y=Floor;
        ResetPointer(); Fx.Clear(); CaptionLeft=0; LandTime=1;
        Speed=0;Carry=false;Set(ActionKind.Rest,.35);
    }
    public void ResetPointer(){
        HasMouse=false;sweepDir=reversals=0;trackTime=patTime=approach=0;
        idleMouse=10;patted=false;lookTime=0;
    }
    public void Call(){wantCall=true;wantBall=wantTrick=false;}
    public void Trick(){wantTrick=true;wantCall=wantBall=false;}
    public void ThrowBall(){wantBall=true;wantTrick=wantCall=false;}
    void Set(ActionKind a,double time) {Mode=a; Age=0; Duration=time;Turn=0;}
    void Say(string s,double seconds) { Caption=s; CaptionDuration=CaptionLeft=seconds; }
    void Burst(Spark kind,double x,double y,int count) {
        if(Calm && kind==Spark.Dash)return;
        for(int i=0;i<count && Fx.Count<42;i++) {
            Particle p=new Particle(); p.Kind=kind;
            p.X=x;p.Y=y;
            double angle=Rand(-Math.PI,0), power=Rand(65,235);
            p.VX=power*Math.Cos(angle);p.VY=power*Math.Sin(angle)-24;
            p.Life=Rand(.35,.68);p.Radius=Rand(5,12);
            if(kind==Spark.Heart){double u=(double)i/(count-1)*2-1;
                p.X+=u*84;p.Y-=37-42*Math.Abs(u)+Rand(-10,14);p.VX=u*49+Rand(-10,10);
                p.VY=Rand(-117,-65);p.Life=Rand(.8,1.08);p.Radius=Rand(8,14);}
            if(kind==Spark.Dust){p.VX=Rand(-165,165);p.VY=Rand(-90,-32);p.Life=Rand(.2,.41);p.Radius=Rand(6,14);}
            if(kind==Spark.Dash){p.VX=-Face*Rand(55,135);p.VY=Rand(-10,10);p.Life=.18;p.Radius=Rand(18,43);}
            Fx.Add(p);
        }
    }
    void RunTo(double x){
        goal=Clamp(x,Left,Right);jumped=false;
        Set(ActionKind.Run,7);
    }
    void Chase(){
        Set(ActionKind.Chase,3.8);chaseReady=ScaleTime+(Calm?15:7);
        if(Math.Abs(MouseX-X)>480)Say(Pick("Догоню!","Стой, мышь!","За мной!"),.84);
    }
    void Rest(double seconds){ Set(ActionKind.Rest,seconds);Speed=0; }
    void React(ActionKind reaction,double duration) {Set(reaction,duration);Speed=0;}
    void StartFetch(){
        Face=(X<W*.5)?1:-1;Speed=0;
        goal=Clamp(X+Face*Rand(660,1550),Left,Right);
        BallX=Clamp(X+Face*92,22,Math.Max(22,W-22));BallY=Floor-105;ballV=Face*560;ballFall=-800;
        Set(ActionKind.Fetch,4.0); Say(Pick("Апорт!","Моё!"),.7);
    }
    void Fetch(double dt){
        ballFall+=3320*dt;
        BallY+=ballFall*dt;
        if(BallY>Floor-22){BallY=Floor-22;if(ballFall>190){Bounces++;ballFall*=-.76;}else ballFall=0;}
        double left=(goal-BallX)*Face;
        ballV=Face*Math.Min(705,Math.Max(0,left)*5);
        BallX=Clamp(BallX+ballV*dt,22,Math.Max(22,W-22));
        double lead=(BallX-X)*Face;
        double target=Face*Clamp(Math.Abs(ballV)+(lead-148)*10,0,950);
        double dv=Clamp(target-Speed,-3800*dt,4100*dt);
        if(lead>185) Speed=Face*Math.Max(700,Math.Abs(Speed)); else Speed+=dv;
        X=Clamp(X+Speed*dt,Left,Right);
        if(left<100 && lead<=157) {

            Carry=true;React(ActionKind.Prize,1.65);
            Burst(Spark.Star,BallX,BallY,6);Say(Pick("Чей мяч?","Ещё раз!","Нашёл!"),1.15);
        }
    }
    void Jump(ActionKind type){
        double height=type==ActionKind.Flip?355:type==ActionKind.Pounce?Floor-MouseY-124:Rand(137,231);
        if(type==ActionKind.Pounce && Math.Abs(MouseX-X)>45)Face=Math.Sign(MouseX-X);
        maxHeight=Clamp(height,0,Math.Max(0,Floor-MinFeet));
        maxHeight=Math.Max(Math.Min(88,Floor-MinFeet),maxHeight);
        double duration=Clamp(2*Math.Sqrt(2*maxHeight/4050),.43,1.80);
        if(type==ActionKind.Flip){duration=.93;Flips++;}
        airSpeed=Speed;
        if(type==ActionKind.Pounce) airSpeed=Clamp((MouseX-X-50*Face)/(.50*duration),-1240,1240);
        if(type==ActionKind.Flip) airSpeed=Face*Math.Min(445,(Face>0?Right-X:X-Left)/duration);
        airLeft=Left;airRight=Right;
        touched=false;Jumps++;Set(type,duration);
        Burst(Spark.Dust,X,Y-8,6);
        if(type==ActionKind.Flip)Say(Pick("Паркур!","Смотри!","Вжух!"),.84);
    }
    void Air(double dt){
        double t=Math.Min(1,Age/Duration);
        X=Clamp(X+airSpeed*dt,airLeft,airRight);
        Y=Floor-4*t*(1-t)*maxHeight;
        if(Mode==ActionKind.Flip){
            Turn=Face*360*Clamp((t-.1)/.8,0,1);
            if(burst<=0){Burst(Spark.Star,X-Face*67,Y-84,2);burst=.055;}
        }
        if(Mode==ActionKind.Pounce && !touched && t>.14 && t<.82) {
            double distX=MouseX-X-Face*52,distY=MouseY-Y+126;
            if(distX*distX+distY*distY<92*92){
                touched=true; Hits++;
                Burst(Spark.Star,X+Face*60,Y-153,9);
                Say(Pick("Кусь!","Поймал!","Гав!","Ты водишь!"),1.08);
            }
        }
        if(t<1)return;
        Y=Floor;LandTime=0;
        Burst(Spark.Dust,X,Y-9,8);
        if(Mode==ActionKind.Hop){Set(ActionKind.Run,6);jumped=true;}
        else if(Mode==ActionKind.Flip){React(ActionKind.Wave,1.35);Burst(Spark.Star,X,Y-128,8);}
        else if(touched)React(ActionKind.Wave,1.26);
        else {React(ActionKind.Miss,1.37);Say(Pick("Так и задумал","Лаги!","Реванш?","Почти..."),1.14);}
    }
    void NewActivity(){
        playCount++;
        if(Calm && playCount%2==1){React(ActionKind.Sniff,1.45);return;}
        if(!Calm && playCount%5==2){StartFetch();return;}
        if(!Calm && playCount%5==4){Face=X<W*.5?1:-1;Jump(ActionKind.Flip);return;}
        if(HasMouse && idleMouse<1.6 && !Calm && ScaleTime>=chaseReady){Chase();return;}
        double dest=Rand(Left,Right);
        if(Math.Abs(dest-X)<W*.25)dest=X<W*.5?Right-Rand(0,W*.17):Left+Rand(0,W*.17);
        RunTo(dest);
    }
    void GroundRun(double dt){
        bool hunting=Mode==ActionKind.Chase;
        if(hunting)goal=Clamp(MouseX,Left,Right);
        double d=goal-X,dist=Math.Abs(d);
        if(hunting && MouseY>=Floor-95 && dist<107){
            if(dist>15)Face=Math.Sign(d);
            Hits++;React(ActionKind.Wave,1.30);
            Say(Pick("Лапой!","Поймал!","Ты водишь!"),1.1);
            Burst(Spark.Star,X+Face*55,Y-56,8);
            return;
        }
        if(hunting&&((dist<190 && MouseY<Floor-95) || Age>Duration)){ Jump(ActionKind.Pounce);return; }
        if(!hunting && (dist<7 || Age>Duration)){
            if(!jumped && !Calm && W>420){Speed=0;Jump(ActionKind.Hop);return;}
            Rest(Calm?Rand(10,19):Rand(2,4.7));return;
        }
        double top=Calm?407:hunting?1430:765;
        double desired=Math.Sign(d)*Math.Min(top,Math.Sqrt(2*4100*dist));
        Speed+=Clamp(desired-Speed,-dt*4200,dt*4200);
        if(Math.Abs(Speed)>20)Face=Math.Sign(Speed);
        double move=Speed*dt;
        if(!hunting && Math.Abs(move)>dist && move*d>0)move=d;
        X=Clamp(X+move,Left,Right);
        if(!hunting && !jumped && !Calm && Age>.42 && dist>355)Jump(ActionKind.Hop);
        if(burst<=0 && Math.Abs(Speed)>360){
            Burst(Spark.Dust,X-50*Face,Y-13,1);
            if(hunting)Burst(Spark.Dash,X-90*Face,Y-Rand(38,118),1);
            burst=.056;
        }
    }
    void Input(double dt,double mx,double my){
        double dx=HasMouse?mx-MouseX:0,dy=HasMouse?my-MouseY:0;
        MouseX=Clamp(mx,0,W);MouseY=Clamp(my,0,H);HasMouse=true;
        double travel=Math.Sqrt(dx*dx+dy*dy);
        if(travel>1.3){idleMouse=0;trackTime+=dt;}else {idleMouse+=dt;if(idleMouse>.28)trackTime=0;}
        lookTime-=dt;
        if(lookTime<=0){
            Gaze=(((int)Math.Round(Math.Atan2(mx-X,Y-136-my)*8/Math.PI))+16)%16;
            lookTime=.066;
        }
        // Count full sweeps, not noisy changes in the sign of a single pixel.
        if(ScaleTime-turnTime>.49||sweepDir==0){
            sweepStart=sweepEnd=mx;sweepDir=dx>=0?1:-1;turnTime=ScaleTime;reversals=0;
        }
        if((mx-sweepEnd)*sweepDir>0)sweepEnd=mx;
        if((sweepEnd-mx)*sweepDir>44){
            if(Math.Abs(sweepEnd-sweepStart)>115){reversals++;turnTime=ScaleTime;}
            sweepStart=sweepEnd;sweepEnd=mx;sweepDir=-sweepDir;
            if(reversals>=3 && !Calm && ScaleTime-lastGesture>3.1){
                wantTrick=true;lastGesture=ScaleTime;reversals=0;
            }
        }
        bool near=Math.Abs(mx-X)<103 && my>Y-202 && my<Y+6;
        if(!near){patTime=0;patted=false;}
        else if(!Flying && !Running && ScaleTime-lastPat>2.6 && !patted) {
            patTime+=dt;
            if(patTime>.37){
                lastPat=ScaleTime;Pets++;patted=true;Carry=false;
                React(ActionKind.Love,1.63);Burst(Spark.Heart,X,Y-163,6);
                Say(Pick("Ещё!","За ушком!","Люблю!","Мур… Гав!"),1.27);
            }
        }
        if(!Calm && ScaleTime>chaseReady && !wantTrick && !wantBall && !near &&
           (Mode==ActionKind.Rest || Mode==ActionKind.Run || Mode==ActionKind.Sniff)){
            if((travel>4 && my>Floor-450 && Math.Abs(mx-X)<620) ||
               (trackTime>.32 && ScaleTime>3 && travel>6))approach+=dt;
            else approach=Math.Max(0,approach-dt*.5);
            if(approach>.26){wantCall=true;approach=0;}
        }else approach=0;
    }
    public void Step(double dt,double mx,double my){
        if(dt<=0)return;
        dt=Math.Min(.12,dt);
        ScaleTime+=dt;Age+=dt;LandTime+=dt;burst-=dt;CaptionLeft-=dt;
        for(int i=Fx.Count-1;i>=0;i--){
            Particle p=Fx[i];p.Age+=dt;
            if(p.Age>p.Life||Math.Abs(p.X-X)>203||p.Y-Y>80||p.Y-Y< -321){Fx.RemoveAt(i);continue;}
            p.X+=p.VX*dt;p.Y+=p.VY*dt;
            if(p.Kind==Spark.Star||p.Kind==Spark.Dust)p.VY+=318*dt;
        }
        Input(dt,mx,my);
        if(Flying){Air(dt);return;}
        if(wantTrick||wantCall||wantBall){
            CaptionLeft=0;Carry=false;chaseReady=ScaleTime+6;
            if(wantTrick){Face=(X<W*.5)?1:-1;Jump(ActionKind.Flip);}
            else if(wantBall)StartFetch();else Chase();
            wantTrick=wantCall=wantBall=false;
            return;
        }
        if(Mode==ActionKind.Fetch)Fetch(dt);
        else if(Running)GroundRun(dt);
        else if(Age>=Duration){
            if(Mode==ActionKind.Rest)NewActivity();
            else { Carry=false;Rest(Calm?Rand(8,16):Rand(2,4)); }
        }
        if(Running) Stride+=dt*Clamp(Math.Abs(Speed)/275,1.20,3.8);
    }
}

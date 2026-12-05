using System;

namespace MagicGirlLove
{
    enum FaceMood { Cheer, Surprise, Focus, Wistful }

    // All coordinates are in the original body painting. Applying the patch
    // before skinning keeps the lashes, lips and highlights attached to the head.
    sealed partial class QueenFace
    {
        readonly QueenRig rig;
        readonly QueenRig.Skin body;
        readonly QueenRig.Texture neutral,paint,closed,smile;
        QueenRig.Texture expressionCels;
        int drawnCel=-1;
        // Upper lash contours in the approved painting, from outer to inner
        // edge in texture X. The fringe overlaps the right eye in several places.
        static readonly int[] leftX={242,260,278,294,314,334,350,366,382,394,405};
        static readonly int[] leftY={344,342,333,321,312,308,308,312,320,332,349};
        static readonly int[] rightX={466,474,482,490,502,514,526,538,550,563,578};
        static readonly int[] rightY={348,330,317,309,301,296,295,296,301,309,308};
        // Centres of the lashes on the closed-eye cel, in the same texture space.
        static readonly int[] leftClosedY={357,360,358,363,355,350,349,351,355,360,361};
        static readonly int[] rightClosedY={358,356,351,348,344,343,345,349,351,348,346};
        FaceMood mood;
        double started,blinkAt;
        bool wasRunning,dancing;
        int eyeKey,mouthKey,blinkKey,farBlinkKey,gazeKey;
        internal bool Active { get; private set; }
        internal bool Posing { get { return dancing; } }

        internal QueenFace(QueenRig rig)
        {
            this.rig=rig;
            body=rig.Skins.Find(s=>s.Name=="body");
            neutral=body.Art; paint=new QueenRig.Texture(neutral);
            closed=rig.Skins.Find(s=>s.Name=="blink").Art;
            smile=rig.Skins.Find(s=>s.Name=="smile").Art;
        }
        internal void Play(FaceMood next,double now)
        {
            if(drawnCel>=0) SetCel(-1);
            dancing=false;
            if(!Active || now<blinkAt || now>=blinkAt+.23)
                blinkAt=now+(next==FaceMood.Surprise?.60:.85);
            mood=next; started=now; Active=true;
            eyeKey=mouthKey=blinkKey=-1;
        }
        static double Ease(double a,double b,double t)
        {
            double u=Math.Max(0,Math.Min(1,(t-a)/(b-a)));
            return u*u*(3-2*u);
        }
        static double Gesture(double t,double rise,double hold,double end)
        {
            return Ease(0,rise,t)*(1-Ease(hold,end,t));
        }
        internal void Update(double now,bool running)
        {
            if(dancing) { dancing=false; Active=false; body.Art=neutral; }
            if(running && (!wasRunning || mood!=FaceMood.Surprise)) Play(FaceMood.Surprise,now);
            if(wasRunning && !running && mood==FaceMood.Surprise)
                started=Math.Max(started,now-.75);
            wasRunning=running;
            if(!Active) return;
            double t=now-started,eyes,mouth;
            if(mood==FaceMood.Focus || mood==FaceMood.Wistful)
            {
                bool focus=mood==FaceMood.Focus;
                double end=focus?1.64:1.88;
                double strength=Gesture(t,focus?.24:.42,focus?1.32:1.46,end);
                double lidClosure=focus?Gesture(t-.73,.075,.11,.21):Gesture(t-.81,.13,.23,.42);
                DrawExpression(strength,lidClosure);
                if(t>=end) Active=false;
                return;
            }
            if(running) t=Math.Min(t,.5);
            if(mood==FaceMood.Cheer)
            {
                eyes=Gesture(t-.12,.18,.59,.91);
                mouth=Gesture(t,.25,1.03,1.44);
            }
            else
            {
                eyes=Gesture(t,.13,.68,1.16);
                mouth=Gesture(t-.07,.16,.78,1.32);
            }
            // Eyelids run on real time even while the chase holds the surprised face.
            if(now>=blinkAt+.23) blinkAt=now+2.65+.52*Math.Sin(now*1.7);
            double blink=mood==FaceMood.Cheer?Gesture(t-.14,.105,.49,.72):
                Gesture(now-blinkAt,.072,.108,.23);
            if(t>.01 && eyes<=0 && mouth<=0 && blink<=0)
            {
                body.Art=neutral; Active=false; return;
            }
            body.Art=paint;
            int e=(int)Math.Round(24*eyes),m=(int)Math.Round(24*mouth),b=(int)Math.Round(24*blink);
            if(e!=eyeKey || b!=blinkKey) { PaintEyes(e/24.0,b/24.0,b/24.0); eyeKey=e; blinkKey=b; }
            if(m!=mouthKey) { PaintMouth(m/24.0); mouthKey=m; }
        }
        static uint Blend(uint a,uint b,double amount)
        {
            return QueenArt.Mix(a,b,(uint)Math.Round(256*Math.Max(0,Math.Min(1,amount))));
        }
        static double Lash(int x,int[] xs,int[] ys)
        {
            if(x<xs[0] || x>xs[xs.Length-1]) return 0;
            int i=1;
            while(x>xs[i]) i++;
            return ys[i-1]+(ys[i]-ys[i-1])*(double)(x-xs[i-1])/(xs[i]-xs[i-1]);
        }
        static double QuickBlink(double elapsed)
        {
            return Gesture(elapsed,.065,.095,.21);
        }
        void DrawExpression(double strength,double shut)
        {
            if(strength<.10) { SetCel(-1); return; }
            // Each row is a separately painted set: onset, held pose, half-lid and blink.
            int frame=shut>=.84?3:shut>=.28?2:strength>=.60?1:0;
            int firstCel=mood==FaceMood.Focus?0:4;
            if(mood==FaceMood.Wistful && rig.Mood==MoodGrade.Poor) firstCel=8;
            SetCel(firstCel+frame);
        }
        void SetCel(int cel)
        {
            body.Art=cel<0?neutral:paint;
            if(cel==drawnCel) return;
            const int x=224,y=232,w=374,h=223;
            QueenRig.Texture source=neutral;
            int from=y*neutral.Width+x;
            if(cel>=0)
            {
                if(expressionCels==null) expressionCels=new QueenRig.Texture("expression-cels.png");
                source=expressionCels;
                from=(cel/4)*h*source.Width+(cel%4)*w;
            }
            for(int row=0;row<h;row++)
                Array.Copy(source.Pixels,from+row*source.Width,paint.Pixels,(y+row)*paint.Width+x,w);
            drawnCel=cel;
        }
        internal void Spontaneous(string category,string clip,double t,double duration)
        {
            double u=t/duration;
            // Long performances use seconds: a blink stays brief even during a held pose.
            switch(clip)
            {
                case "RibbonRehearsal":
                    double audience=Gesture(t-.12,.35,.57,1.05)-.58*Gesture(t-.84,.36,.73,1.54);
                    double greeting=Gesture(t-.60,.65,3.10,4.0),thanks=Gesture(t-6.39,.77,1.61,2.39);
                    double bowEyes=.69*Gesture(t-3.37,.26,.48,.86)+Gesture(t-5.14,.47,1.16,1.64);
                    double bowBlink=QuickBlink(t-2.58)+QuickBlink(t-7.94);
                    PoseFace(bowEyes+bowBlink,bowEyes+bowBlink,.55*greeting+.86*thanks,FaceMood.Cheer,
                        .16*greeting+.25*thanks,.72*audience);
                    return;
                case "BeatPractice":
                    double count=Gesture(t-1.13,.47,2.7,3.33),backOnBeat=Gesture(t-6.22,.64,3.11,3.96);
                    double missed=Gesture(t-4.48,.20,1.13,1.72);
                    double beatBlink=QuickBlink(t-.92)+QuickBlink(t-6.02)+QuickBlink(t-9.48);
                    if(t>=4.48 && t<=6.20)
                        PoseFace(beatBlink,beatBlink,.67*missed,FaceMood.Surprise,.77*missed,-.61*missed);
                    else
                        PoseFace(beatBlink,beatBlink,.38*count+.71*backOnBeat,FaceMood.Cheer,.23*backOnBeat,
                            -.66*Gesture(t-.12,.38,1.16,1.66)+.32*count*Math.Sin((t-1.5)*4.45));
                    return;
                case "StarMap":
                    double studying=Gesture(t-.32,.78,8.56,10.10);
                    // Look ahead of the wand on the rise, the outward stroke and the return.
                    double ahead=u+.025;
                    double track=studying*(.22+.73*(.44*Ease(.18,.32,ahead)+.56*Ease(.35,.49,ahead)-Ease(.52,.67,ahead)));
                    double mapBlink=QuickBlink(t-.92)+QuickBlink(t-5.34)+QuickBlink(t-9.25);
                    PoseFace(mapBlink,mapBlink,.31*Gesture(t-1.23,.88,6.86,8.34),FaceMood.Surprise,
                        .48*studying,track);
                    return;
            }
            double hold=Gesture(u-.05,.24,.63,.93);
            double blink=Gesture(u-.39,.035,.061,.12),far=blink,mouth=0,eyes=0,gaze=0;
            FaceMood expression=FaceMood.Cheer;
            switch(category)
            {
                case "高兴":
                    double spring=Gesture(u-.15,.13,.18,.32)+Gesture(u-.47,.14,.19,.35);
                    mouth=.92*hold; eyes=.3*spring;
                    blink=far=Gesture(u-.36,.045,.07,.13);
                    break;
                case "张望":
                    expression=FaceMood.Surprise;
                    bool peek=clip=="StarPeek";
                    double first=Gesture(u-.02,.15,.31,.49),second=Gesture(u-.39,.15,.34,.59);
                    gaze=peek?.96*Gesture(u-.15,.22,.56,.78):.91*(second-first);
                    eyes=.62*(peek?hold:Math.Max(first,second));
                    mouth=.28*Gesture(u-(peek?.22:.46),.12,.27,.42);
                    blink=far=Gesture(u-(peek?.13:.36),.035,.055,.115);
                    break;
                case "失落":
                    expression=FaceMood.Wistful;
                    bool sigh=clip=="AirSigh";
                    double breath=Gesture(u-(sigh?.32:.34),sigh?.09:.05,sigh?.22:.10,sigh?.38:.18);
                    blink=far=breath;
                    mouth=1; // Keep the painted wistful face through the entry and release.
                    break;
                case "好奇":
                    expression=FaceMood.Surprise;
                    gaze=.94*hold; eyes=.45*hold;
                    mouth=.70*Gesture(u-.31,.14,.23,.43);
                    blink=far=Gesture(u-.17,.035,.055,.12);
                    break;
                case "礼仪":
                    blink=far=Gesture(u-.13,.23,.42,.69);
                    mouth=.43*hold;
                    break;
                case "玩耍":
                    double beat=Gesture(u-.14,.13,.17,.28)+Gesture(u-.43,.13,.17,.30);
                    mouth=.72*hold; eyes=.18*beat;
                    if(clip=="StarCircle") gaze=.86*hold*Math.Sin(2*Math.PI*Ease(.18,.82,u));
                    if(clip=="Twirl") { blink=Gesture(u-.49,.045,.14,.23); far=0; }
                    else blink=far=Gesture(u-(clip=="HeelFlick"?.53:.30),.04,.064,.125);
                    break;
            }
            PoseFace(blink,far,mouth,expression,eyes,gaze);
        }
        internal void RestLow(double now)
        {
            PoseFace(QuickBlink(now%3.9-2.7),0,1,FaceMood.Wistful);
        }
        int verticalGazeKey;
        void PoseFace(double nearShut,double farShut,double mouth,FaceMood expression,double eyes=0,double gaze=0,double vertical=0)
        {
            if(!dancing || mood!=expression)
            {
                if(drawnCel>=0) SetCel(-1);
                dancing=Active=true; wasRunning=false; mood=expression;
                eyeKey=blinkKey=farBlinkKey=mouthKey=-1;
            }
            if(expression==FaceMood.Wistful) { DrawExpression(mouth,nearShut); return; }
            body.Art=paint;
            int near=(int)Math.Round(24*nearShut),far=(int)Math.Round(24*farShut);
            // Hold a closed, small or full mouth drawing on each expression beat.
            int mouthPose=mouth<.20?0:mouth<.60?10:24;
            int eye=(int)Math.Round(24*eyes),look=(int)Math.Round(10*gaze);
            int up=(int)Math.Round(8*vertical);
            if(near!=blinkKey || far!=farBlinkKey || eye!=eyeKey || look!=gazeKey || up!=verticalGazeKey)
            {
                PaintEyes(eye/24.0,near/24.0,far/24.0,look,up);
                blinkKey=near; farBlinkKey=far; eyeKey=eye; gazeKey=look; verticalGazeKey=up;
            }
            if(mouthPose!=mouthKey) { PaintMouth(mouthPose/24.0); mouthKey=mouthPose; }
        }
        void PaintEyes(double k,double nearBlink,double farBlink,int gaze=0,int vertical=0)
        {
            for(int x=224;x<598;x++)
            {
                bool near=x<434;
                double blink=near?nearBlink:farBlink;
                double top=near?Lash(x,leftX,leftY):Lash(x,rightX,rightY),bottom=near?395:383;
                double outer=near?244:460,inner=near?411:578;
                double weight=Ease(outer-18,outer+12,x)*(1-Ease(inner-6,inner+16,x))*k;
                double lid=mood==FaceMood.Cheer?41:-13;
                double a=top+weight*lid;
                double b=bottom+weight*(mood==FaceMood.Surprise?9:-17);
                double shut=near?Lash(x,leftX,leftClosedY):Lash(x,rightX,rightClosedY);
                double edge=a+6+(shut-a-6)*blink,lower=b+(shut-b)*blink*blink;
                uint baseSkin=(uint)neutral.Pixels[365*neutral.Width+441];
                for(int y=248;y<417;y++)
                {
                    int i=y*neutral.Width+x; uint color=(uint)neutral.Pixels[i];
                    if(top>0 && (weight>0 || gaze!=0) && y>=Math.Min(top,a) && y<bottom+24 && !Hair(color))
                    {
                        if(y<a)
                            color=Blend(baseSkin,0xffe9b9c5,.22*(1-Ease(top,a,y)));
                        else
                        {
                            double sy=y<b?top+(y-a)*(bottom-top)/(b-a):
                                bottom+(y-b)*24/(bottom+24-b);
                            double sx=x;
                            if(gaze!=0 || vertical!=0)
                            {
                                // Shift the iris and its painted highlight together. Pin the
                                // lid and the corners so the eye keeps its original outline.
                                double iris=Ease(top+7,top+22,sy)*(1-Ease(bottom-16,bottom,sy))*
                                    Ease(outer+15,outer+35,x)*(1-Ease(inner-22,inner-5,x));
                                sx-=gaze*iris; sy-=vertical*iris;
                            }
                            color=(uint)QueenArt.Sample(neutral,sx,sy);
                        }
                    }
                    if(blink>0 && y>=276 && y<412)
                    {
                        double border=Ease(0,9,Math.Min(Math.Min(x-224,597-x),Math.Min(y-276,411-y)));
                        uint shutColor=(uint)closed.Pixels[(y-276)*closed.Width+x-224];
                        if(blink==1 || top==0 || Hair((uint)neutral.Pixels[i])) color=Blend(color,shutColor,blink*border);
                        else
                        {
                            // The lid passes in front of the iris; the highlight stays in place.
                            double offset=(shut-edge)*(1-Ease(8,46,Math.Abs(y-edge)));
                            uint upper=(uint)QueenArt.Sample(closed,x-224,y-276+offset);
                            double cover=1-Ease(edge+3,edge+6,y);
                            color=Blend(color,upper,border*Ease(0,.22,blink)*cover);
                            color=Blend(color,shutColor,border*Ease(0,.4,blink)*Ease(lower,lower+3,y));
                        }
                    }
                    paint.Pixels[i]=(int)color;
                }
            }
        }
        static bool Hair(uint c)
        {
            int blue=(int)(c&255);
            return blue>(int)((c>>16)&255)+8 && blue>(int)((c>>8)&255);
        }
        void PaintMouth(double k)
        {
            double opacity=dancing && k>0?1:k;
            for(int y=412;y<=454;y++)
            {
                int row=y*neutral.Width;
                for(int x=412;x<=485;x++)
                {
                    uint original=(uint)neutral.Pixels[row+x];
                    double border=Ease(0,6,Math.Min(Math.Min(x-412,485-x),Math.Min(y-412,454-y)));
                    uint skin=Blend((uint)neutral.Pixels[row+411],(uint)neutral.Pixels[row+486],(x-411)/75.0);
                    uint lip=skin;
                    if(mood==FaceMood.Cheer)
                    {
                        double v=432+(y-432)/(.48+.52*k)-402;
                        if(v>=0 && v<smile.Height-1) lip=(uint)QueenArt.Sample(smile,x-402,v);
                    }
                    else
                    {
                        double dx=(x-451)/10.5,dy=(y-433)/(5+9*k);
                        double radius=Math.Sqrt(dx*dx+dy*dy);
                        lip=Blend(lip,0xff502635,Ease(1.04,.93,radius));
                        uint inside=Blend(0xff7a3746,0xffe28490,Ease(.1,.65,dy));
                        lip=Blend(lip,inside,Ease(.82,.72,radius));
                    }
                    paint.Pixels[row+x]=(int)Blend(original,lip,opacity*border);
                }
            }
        }
    }
}

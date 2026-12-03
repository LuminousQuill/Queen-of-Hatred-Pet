using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MagicGirlLove
{
    sealed partial class QueenArt
    {
        const double ReleaseLight=2.10,RevealGirl=2.52,DescentAt=2.93,GroundAt=5.92;
        internal const double RecoverySealEnd=GroundAt+.72;
        internal const double RecoverySeconds=GroundAt+10.0;
        double recoverySnakeClock;
        SideSleepPose sleeper;
        BitmapSource floorSeal,flowerSeal,starSeal;
        static readonly Brush returnGlow=new RadialGradientBrush(new GradientStopCollection{
            new GradientStop(Colors.White,0),new GradientStop(Color.FromArgb(243,255,239,251),.28),
            new GradientStop(Color.FromArgb(158,252,172,227),.56),new GradientStop(Color.FromArgb(0,215,140,249),1)});
        static readonly Pen orbitPink=ReadyPen(Color.FromArgb(195,247,159,218),2.5);

        static double Descent(double t){return Ramp((t-DescentAt)/(GroundAt-DescentAt));}

        void PaintSerpentRecovery(double t,double hit,Point at,int facing)
        {
            if(t<RevealGirl){
                if(serpentRig==null) serpentRig=new CorrosionRig();
                double fold=Ramp((t-.09)/1.32);
                double carry=1-Ramp(t/.48);
                serpentRig.PosePet(recoverySnakeClock+t,hit,at,facing+(Rig.Facing-facing)*carry,scale,SerpentMotion,carry,fold);
                foreach(var layer in serpentRig.Layers) DrawProjectedMesh(layer,layer.Posed);
                double dissolve=Ramp((t-ReleaseLight)/(RevealGirl-ReleaseLight));
                if(dissolve>0) FadePoseInk(dissolve,1-dissolve);
                return;
            }
            if(sleeper==null) sleeper=new SideSleepPose();
            sleeper.Pose(t-GroundAt,1-Descent(t),facing,scale);
            foreach(var layer in sleeper.Layers) DrawProjectedMesh(layer,layer.Posed);
            double arrive=Ramp((t-RevealGirl)/.43);
            if(arrive<1) FadePoseInk(1-arrive,arrive);
        }

        void FadePoseInk(double light,double opacity)
        {
            uint blend=(uint)(256*light),strength=(uint)(256*opacity);
            for(int i=0;i<pixels.Length;i++){
                uint ink=(uint)pixels[i];
                if(ink==0)continue;
                uint alpha=ink>>24;
                pixels[i]=(int)Mix(0,Mix(ink,alpha*0x01010101u,blend),strength);
            }
        }

        static BitmapSource SealTile(BitmapSource atlas,int index)
        {
            int side=atlas.PixelWidth/6;
            var image=new CroppedBitmap(atlas,new Int32Rect(index%6*side,index/6*side,side,side));
            image.Freeze();return image;
        }
        static void DrawReturnSeal(DrawingContext dc,BitmapSource ink,double y,double r,double angle,double depth)
        {
            dc.PushTransform(new TranslateTransform(206,y));
            dc.PushTransform(new ScaleTransform(1,depth));
            dc.PushTransform(new RotateTransform(angle));
            dc.DrawImage(ink,new Rect(-r,-r,2*r,2*r));
            dc.Pop();dc.Pop();dc.Pop();
        }
        void DrawReturnOrbits(DrawingContext dc,double t,bool front)
        {
            // Split each strand at the depth plane so its far arc passes behind the serpent.
            for(int band=0;band<2;band++){
                double turn=3.3*t+band*Math.PI;
                var line=new StreamGeometry();
                Point tip=new Point();
                using(var ctx=line.Open()){
                    bool connected=false;
                    for(int i=0;i<=38;i++){
                        double u=i/38.0,angle=turn+2.9*u;
                        double depth=Math.Sin(angle);
                        tip=new Point(206+(111-13*u)*Math.Cos(angle),285-100*u+depth*19);
                        if((depth>0)!=front){connected=false;continue;}
                        if(connected)ctx.LineTo(tip,true,false);
                        else ctx.BeginFigure(tip,false,false);
                        connected=true;
                    }
                }
                dc.DrawGeometry(null,orbitPink,line);dc.DrawGeometry(null,readyWhite,line);
                if((Math.Sin(turn+2.9)>0)==front)DrawReadyMote(dc,tip,2.4,true);
            }
        }

        void LoadSerpentSeals()
        {
            if(floorSeal==null){
                var atlas=QueenRig.LoadImage("love-hate-seals.png");
                floorSeal=SealTile(atlas,8);flowerSeal=SealTile(atlas,1);starSeal=SealTile(atlas,9);
            }
        }
        void DrawSerpentRecovery(DrawingContext dc,double t)
        {
            LoadSerpentSeals();
            double fx=Math.Min(1,EffectRange);
            double rings=fx*Ramp(t/.60)*(1-Ramp((t-GroundAt)/(RecoverySealEnd-GroundAt)));
            double radius=112+65*Ramp(t/.71);
            if(rings>0){
                dc.PushOpacity(rings);
                dc.DrawEllipse(readyGlow,null,new Point(206,322),radius,radius*.17);
                DrawReturnSeal(dc,floorSeal,322,radius,36*t,.175);
                DrawReturnSeal(dc,starSeal,322,radius*.71,-52*t,.175);
                double suspended=Ramp((t-2.30)/.58);
                if(suspended>0){
                    double lift=(1-Descent(t))*suspended;
                    dc.PushOpacity(suspended*(1-Ramp((t-GroundAt+.20)/.60)));
                    DrawReturnSeal(dc,flowerSeal,322-76*lift,103,-57*t,.18);
                    DrawReturnSeal(dc,floorSeal,322-148*lift,61,74*t,.20);
                    dc.Pop();
                }
                dc.Pop();
            }
            double orbit=fx*Ramp(t/.8)*(1-Ramp((t-2.27)/.45));
            if(orbit>0){dc.PushOpacity(orbit);DrawReturnOrbits(dc,t,false);dc.Pop();}
            dc.DrawImage(bitmap,new Rect(0,0,CanvasWidth,CanvasHeight));
            if(t<CorrosionHits.Duration)contacts.Draw(dc);
            if(orbit>0){dc.PushOpacity(orbit);DrawReturnOrbits(dc,t,true);dc.Pop();}
            double flash=Ramp((t-ReleaseLight)/.32)*(1-Ramp((t-2.55)/.50));
            if(flash<=0 || fx<=0)return;
            dc.PushOpacity(fx*flash);
            double rise=Ramp((t-2.34)/.59);
            var core=new Point(206,250-120*rise);
            dc.DrawEllipse(returnGlow,null,core,143,100);
            dc.DrawEllipse(returnGlow,null,core,39,102);
            dc.DrawEllipse(returnGlow,null,core,157,9);
            dc.Pop();
        }
    }
}

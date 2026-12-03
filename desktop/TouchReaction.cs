using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        internal const string KissTap="BlowKiss", WithdrawTap="QuietTouch";
        const double OpenPalm=.71;
        internal const double KissLeavesHand=1.01;
        internal bool IsTouchReaction { get { return Clip==KissTap || Clip==WithdrawTap; } }
        readonly List<Skin>[] touchLayers=new List<Skin>[3];

        List<Skin> TouchLayers()
        {
            int i=Clip==WithdrawTap?2:DrawingTime<OpenPalm?0:1;
            if(touchLayers[i]!=null)return touchLayers[i];
            string part=i==0?"gather":i==1?"release":"withdraw";
            var pivot=i==0?new Point(86,139):i==1?new Point(19,103):new Point(91,90);
            var arm=Skin.Grid("touch-"+part+".png",1,1);
            arm.Name="touch-"+part;arm.Vertices=new Point[4];arm.Weights=new Weight[4][];
            for(int j=0;j<4;j++){
                var offset=(arm.UV[j]-pivot)*1.42;
                arm.Vertices[j]=Joint(Arm).Origin+offset;
                arm.Weights[j]=new[]{new Weight{Bone=boneIndex[Arm],Value=1,Offset=offset}};
            }
            var layers=new List<Skin>(Skins);
            layers.RemoveAll(s=>s.Name=="arm_near");
            layers.Add(arm);touchLayers[i]=layers;return layers;
        }
        void PoseTouch(double t)
        {
            if(Clip==WithdrawTap){
                double fold=Gesture(t,.10,.72,1.21,2.30),lag=Gesture(t,.22,.90,1.39,2.34);
                if(MoodActionInAir) HoverLegs(Tau*(t+hoverOffset)/LowHoverCycle,.82);
                else{Shift(0,15+7*fold);Plant(true,0,0);Plant(false,0,0);}
                Turn(Spine,7+3*fold);Turn(Chest,3.5+fold);Turn(Head,9+7*lag);
                Turn(Arm,9-15*fold);Turn(FarArm,-8-7*lag);Turn(FarArm+"/ForearmFar",-7*fold);
                Turn(Head+"/HairFar",-5-3*lag);Turn(Hip+"/Skirt",2*lag);
                Staff(9,MoodActionInAir?-47:14,-5);return;
            }
            double gather=Gesture(t,0,.46,.67,.98),offer=Gesture(t,.61,1.01,1.60,2.72);
            if(MoodActionInAir) HoverLegs(Tau*(t+hoverOffset)/durations["Hover"],1);
            else {Shift(0,7*gather);Plant(true,0,0);Plant(false,0,0);}
            Turn(Spine,-2*gather+4*offer);Turn(Head,4*gather-7*offer);
            Turn(Arm,t<OpenPalm?-17*(1-gather):-23*(1-offer)-3*offer);
            Turn(FarArm,5*gather+13*offer);Turn(FarArm+"/ForearmFar",-8*offer);
            Turn(Head+"/HairFar",3*gather-5*offer);Turn(Hip+"/Skirt",-3*offer);
            Staff(8*offer,(MoodActionInAir?-55:0)-9*offer,-3*offer);
        }
    }

    sealed partial class QueenFace
    {
        internal void TouchReaction(string clip,double t)
        {
            if(clip==QueenRig.WithdrawTap){
                double shut=Gesture(t-.12,.37,1.20,1.91);
                PoseFace(shut,shut,1,FaceMood.Wistful);return;
            }
            double closed=Gesture(t,.26,.70,.96),wink=Gesture(t-.64,.17,.80,1.14);
            PoseFace(closed,Math.Max(closed,wink),Gesture(t-.73,.16,.95,1.47),FaceMood.Cheer,.22*wink);
        }
    }

    sealed partial class QueenArt
    {
        static readonly Geometry kissHeart=Geometry.Parse("M 0,8 C -2,5 -11,0 -9,-5 C -8,-10 -2,-10 0,-6 C 4,-11 10,-9 10,-4 C 10,0 5,5 0,8 Z");
        static readonly Geometry starGlint=Geometry.Parse("M 0,-1 Q .10,-.12 .72,0 Q .12,.12 0,1 Q -.12,.12 -.72,0 Q -.12,-.12 0,-1 Z");
        static readonly Brush kissPink=new LinearGradientBrush(Color.FromRgb(255,193,224),Color.FromRgb(218,47,124),68);
        static readonly Brush kissGlow=new RadialGradientBrush(Color.FromArgb(152,255,142,206),Color.FromArgb(0,255,142,206));
        Point kissOrigin;

        void DrawKissLight(DrawingContext dc,double t)
        {
            double age=t-QueenRig.KissLeavesHand;
            if(age<=0 || age>=1.66 || effectRange<=0)return;
            double size=Math.Min(1.22,effectRange),dir=Rig.FacingTarget;
            double grow=Ramp(age/.88),burst=Math.Max(0,(age-.88)/.78);
            var p=kissOrigin+new Vector(dir*(2+24*grow)*size,-(4+24*grow)*size-lift);
            dc.PushTransform(new TranslateTransform(p.X,p.Y));dc.PushTransform(new ScaleTransform(size,size));
            if(burst==0){
                double r=.12+1.93*grow;
                dc.PushOpacity(Math.Min(1,age/.10));dc.PushTransform(new ScaleTransform(r,r));
                dc.DrawEllipse(kissGlow,null,new Point(),15,14);
                dc.DrawGeometry(kissPink,new Pen(Brushes.LavenderBlush,.55),kissHeart);
                dc.DrawEllipse(Brushes.LavenderBlush,null,new Point(-4,-5),1.9,.9);
                dc.Pop();dc.Pop();
            }else{
                double outwards=1-(1-burst)*(1-burst);
                dc.PushOpacity(1-Ramp(burst));
                dc.DrawEllipse(kissGlow,null,new Point(),29+13*outwards,25+14*outwards);
                dc.DrawEllipse(null,new Pen(Brushes.LightPink,1.6*(1-burst)),new Point(),16+21*outwards,15+18*outwards);
                for(int i=0;i<13;i++){
                    double a=i*2.39996,d=11+(i%3==0?38:27)*outwards;
                    dc.PushTransform(new TranslateTransform(d*Math.Cos(a),.91*d*Math.Sin(a)+5*burst*burst));
                    dc.PushTransform(new RotateTransform(i*29+burst*65));
                    double k=(1-.74*burst)*(i%3==0?.42:3.5+i%3);
                    dc.PushTransform(new ScaleTransform(k,k));
                    dc.DrawGeometry(i%3==0?kissPink:i%2==0?Brushes.Cornsilk:Brushes.LavenderBlush,null,i%3==0?kissHeart:starGlint);
                    dc.Pop();dc.Pop();dc.Pop();
                }
                dc.Pop();
            }
            dc.Pop();dc.Pop();
        }
    }
}

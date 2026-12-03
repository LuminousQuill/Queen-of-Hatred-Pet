using System;
using System.Windows;
using System.Windows.Media;

namespace MagicGirlLove
{
    sealed partial class QueenArt
    {
        const double HeartSwap=1.40;
        internal const double HeartSplit=1.58;
        const double HeartX=215,HeartY=198,HeartSize=1.24;
        QueenRig.Texture heartInk;
        // Both halves sample the same painting along the same broken line, from notch to tip.
        static readonly Point[] heartSeam={
            new Point(130,0),new Point(130,53),new Point(123,85),new Point(136,99),
            new Point(126,130),new Point(134,144),new Point(130,211),new Point(130,216)
        };

        static double ChangePoseOpacity(double t)
        {
            return t<HeartSwap ? 1-Ramp((t-.46)/.76) : Ramp(t-HeartSplit);
        }

        internal double SerpentEntranceX { get { return HeartX-CorrosionRig.RestSoleX(Rig.FacingTarget); } }
        internal double ChangeWindowX
        {
            get {
                if(corrosionPose!=CorrosionPhase.Transforming) return 0;
                // Make room for the trailing wing while keeping the splitting heart inside the window.
                double shift=SerpentEntranceX;
                return shift*(shift<0?Ramp((corrosionAge-1.22)/(HeartSplit-1.22)):Ramp((corrosionAge-2.30)/.33));
            }
        }

        void PaintChange(double t,double hit,Point contact,int facing)
        {
            double windowX=ChangeWindowX;
            if(t<HeartSwap){
                if(kneelingRig==null) kneelingRig=new KneelingPose();
                kneelingRig.Pose(PetWindow.RescueSeconds+t,hit,facing,scale);
                foreach(var layer in kneelingRig.Layers) DrawProjectedMesh(layer,layer.Posed);
                if(hit>=0 && hit<.21) LightAtContact(contact,hit,false);
            }else{
                if(serpentRig==null) serpentRig=new CorrosionRig();
                serpentRig.Pose(t,double.PositiveInfinity,contact,facing,scale);
                serpentRig.OffsetX(SerpentEntranceX-windowX,scale);
                foreach(var layer in serpentRig.Layers) DrawProjectedMesh(layer,layer.Posed);
            }
            double opacity=ChangePoseOpacity(t);
            if(opacity<1) FadePoseInk(.80*(1-opacity)*Math.Min(1,EffectRange),opacity);
            if(t<=0 || t>=2.63)return;
            if(heartInk==null) heartInk=new QueenRig.Texture("corrosion-black-heart.png");
            double closed=Ramp(t/1.22),open=Ramp((t-HeartSplit)/.94);
            double size=HeartSize*(1-Ramp((t-1.94)/.69));
            uint heartOpacity=(uint)(256*Ramp(t/.20));
            double heartX=HeartX-windowX;
            if(t>HeartSplit && t<HeartSplit+.30) PaintSeamLight(t-HeartSplit,heartX);
            for(int side=-1;side<=1;side+=2){
                var pose=Matrix.Identity;
                pose.Translate(-130,-103);
                pose.Scale(size,size);
                pose.Rotate(side*14*open);
                pose.Translate(heartX+side*(52*(1-closed)+104*open),HeartY-29*open);
                pose.Scale(scale,scale);
                DrawHeartHalf(side,pose,heartOpacity);
            }
        }

        void DrawChangeLight(DrawingContext dc,double t)
        {
            double opacity=ChangePoseOpacity(t);
            double pulse=4*opacity*(1-opacity)*Math.Min(1,EffectRange);
            if(pulse<=0)return;
            double heartX=HeartX-ChangeWindowX;
            dc.PushOpacity(.72*pulse);
            dc.DrawEllipse(returnGlow,null,new Point(heartX,HeartY),156*HeartSize,93*HeartSize);
            for(int i=0;i<8;i++){
                double angle=i*Math.PI/4+.32*t;
                var p=new Point(heartX+HeartSize*(84+64*opacity)*Math.Cos(angle),HeartY+HeartSize*(59+28*opacity)*Math.Sin(angle));
                DrawReadyMote(dc,p,2.3+i%3,i%2==0);
            }
            dc.Pop();
        }

        void DrawHeartHalf(int side,Matrix pose,uint opacity)
        {
            double outer=side<0?0:260;
            double texel=heartInk.Width/260.0;
            for(int row=1;row<heartSeam.Length;row++){
                Point a=heartSeam[row-1],b=heartSeam[row];
                var c=new Point(outer,a.Y);var d=new Point(outer,b.Y);
                var pa=pose.Transform(a);var pb=pose.Transform(b);
                var pc=pose.Transform(c);var pd=pose.Transform(d);
                var ua=new Point(a.X*texel,a.Y*texel);var ub=new Point(b.X*texel,b.Y*texel);
                var uc=new Point(outer*texel,c.Y*texel);var ud=new Point(outer*texel,d.Y*texel);
                Triangle(pa,pb,pc,ua,ub,uc,heartInk,opacity);
                Triangle(pc,pb,pd,uc,ub,ud,heartInk,opacity);
            }
        }

        // Paint behind the black halves, so light is visible only through the opening.
        void PaintSeamLight(double age,double heartX)
        {
            double pulse=Ramp(age/.055)*(1-Ramp((age-.055)/.245));
            double unit=HeartSize*scale;
            double left=heartX*scale-130*unit,top=HeartY*scale-103*unit;
            for(int row=2;row<heartSeam.Length-1;row++){
                Point a=heartSeam[row-1],b=heartSeam[row];
                int first=(int)Math.Ceiling(top+a.Y*unit-.5),bottom=(int)Math.Ceiling(top+b.Y*unit-.5);
                for(int y=first;y<bottom;y++){
                    double v=(y+.5-top)/unit;
                    double cx=left+(a.X+(b.X-a.X)*(v-a.Y)/(b.Y-a.Y))*unit;
                    double widthPx=11*unit*Math.Sin(Math.PI*(v-53)/158);
                    for(int x=(int)Math.Ceiling(cx-widthPx-.5);x+.5<cx+widthPx;x++){
                        double glow=1-Math.Abs(x+.5-cx)/widthPx;
                        BlendPixel(y*width+x,Mix(0,0xffffe9ff,(uint)(256*pulse*glow)));
                    }
                }
            }
        }
    }
}

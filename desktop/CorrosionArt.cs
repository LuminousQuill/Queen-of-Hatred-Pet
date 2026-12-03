using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MagicGirlLove
{
    sealed partial class QueenArt
    {
        KneelingPose kneelingRig;
        CorrosionRig serpentRig;
        internal SerpentPetMotion SerpentMotion=new SerpentPetMotion();
        readonly CorrosionHits contacts=new CorrosionHits();
        CorrosionPhase corrosionPose;
        double corrosionAge;
        BitmapSource rescueAfterimage;
        long rescuedAt;
        static readonly Geometry heartWhole=Geometry.Parse("M 0,-.45 C -.37,-1.10 -1.12,-.98 -1,-.18 C -.91,.29 -.46,.72 0,1 C .46,.72 .91,.29 1,-.18 C 1.12,-.98 .37,-1.10 0,-.45 Z");
        static readonly Brush blackHeart=new LinearGradientBrush(Color.FromRgb(50,30,63),Color.FromRgb(8,6,16),75);
        static readonly Pen particleEdge=new Pen(new SolidColorBrush(Color.FromRgb(165,116,177)),.12);
        static double Ramp(double v) {v=Math.Max(0,Math.Min(1,v));return v*v*(3-2*v);}
        internal void RegisterCorrosionHit(Point at,bool snake,int tap)
        { contacts.Add(at,snake,Rig.Facing<0?-1:1,tap); }
        internal void EndCorrosion()
        {
            SerpentMotion=new SerpentPetMotion();
            rescuedAt=Stopwatch.GetTimestamp();
            rescueAfterimage=new WriteableBitmap(bitmap);rescueAfterimage.Freeze();
            corrosionPose=CorrosionPhase.None;previousClip=null;previousPose=null;dissolveStart=double.NegativeInfinity;
            ShotOpacity=0;InvalidateVisual();
        }
        internal void CorrosionFrame(CorrosionPhase phase,double time,double hit,Point at)
        {
            PrepareBitmap();
            if(phase==CorrosionPhase.Recovering && corrosionPose!=phase)
                recoverySnakeClock=PetWindow.ChangeSeconds+(corrosionPose==CorrosionPhase.Serpent?corrosionAge:0);
            if(corrosionPose!=phase && phase!=CorrosionPhase.Transforming && phase!=CorrosionPhase.Recovering) contacts.Clear();
            rescueAfterimage=null;corrosionPose=phase;corrosionAge=Math.Max(0,time);
            bool snake=phase==CorrosionPhase.Serpent;
            int facing=Rig.Facing<0?-1:1;
            Array.Clear(pixels,0,pixels.Length);
            if(phase==CorrosionPhase.Recovering){
                PaintSerpentRecovery(time,hit,at,facing);
            }else if(phase==CorrosionPhase.Transforming){
                PaintChange(time,hit,at,Rig.FacingTarget);
            }else if(snake){
                if(serpentRig==null) serpentRig=new CorrosionRig();
                serpentRig.PosePet(time+PetWindow.ChangeSeconds,hit,at,Rig.Facing,scale,SerpentMotion,1,0);
                foreach(var layer in serpentRig.Layers) DrawProjectedMesh(layer,layer.Posed);
            }else{
                if(kneelingRig==null) kneelingRig=new KneelingPose();
                kneelingRig.Pose(time,hit,Rig.FacingTarget,scale);
                foreach(var layer in kneelingRig.Layers) DrawProjectedMesh(layer,layer.Posed);
            }
            if(hit>=0 && hit<.21 && phase!=CorrosionPhase.Transforming) LightAtContact(at,hit,snake || phase==CorrosionPhase.Recovering);
            bitmap.WritePixels(new Int32Rect(0,0,width,height),pixels,width*4,0);
            InvalidateVisual();
        }
        // Catch the light on the painted surface only. Preserve premultiplied edge alpha.
        void LightAtContact(Point at,double age,bool serpent)
        {
            double strength=(1-Ramp(age/.21))*(serpent?.78:.41);
            double r=(serpent?37:25)*scale,cx=at.X*scale,cy=at.Y*scale;
            int left=Math.Max(0,(int)(cx-r)),right=Math.Min(width,(int)(cx+r+1));
            int top=Math.Max(0,(int)(cy-r)),bottom=Math.Min(height,(int)(cy+r+1));
            for(int y=top;y<bottom;y++)
            for(int x=left;x<right;x++){
                int i=y*width+x;uint ink=(uint)pixels[i],alpha=ink>>24;
                if(alpha==0)continue;
                double dx=x+.5-cx,dy=y+.5-cy;
                double fall=Math.Max(0,1-(dx*dx+dy*dy)/(r*r));
                uint mix=(uint)(256*strength*fall*fall);
                uint tint=(alpha<<24)|((alpha*(serpent?224u:255u)/255)<<16)|
                    ((alpha*(serpent?208u:195u)/255)<<8)|(alpha*(serpent?255u:218u)/255);
                pixels[i]=(int)Mix(ink,tint,mix);
            }
        }
        internal bool HitsCorrosion(Point local)
        {
            if(corrosionPose==CorrosionPhase.None || pixels==null) return false;
            int x=(int)Math.Floor(local.X*scale),y=(int)Math.Floor(local.Y*scale);
            return x>=0 && x<width && y>=0 && y<height && ((uint)pixels[y*width+x]>>24)>50;
        }
        void DrawIdleAfterRescue(DrawingContext dc,Rect bounds)
        {
            double t=(Stopwatch.GetTimestamp()-rescuedAt)/(double)Stopwatch.Frequency;
            double u=Ramp(t/.36);
            dc.PushOpacity(u);dc.DrawImage(bitmap,bounds);dc.Pop();
            dc.PushOpacity(1-u);dc.DrawImage(rescueAfterimage,bounds);dc.Pop();
            if(t<CorrosionHits.Duration) contacts.Draw(dc);
            else rescueAfterimage=null;
        }
        void DrawCorrosion(DrawingContext dc)
        {
            double t=corrosionAge;
            if(corrosionPose==CorrosionPhase.Recovering){DrawSerpentRecovery(dc,t);return;}
            if(corrosionPose==CorrosionPhase.Kneeling) DrawDriftingHearts(dc,t);
            if(corrosionPose==CorrosionPhase.Serpent && SerpentMotion.RayAge>=0)
                DrawSerpentCastFloor(dc,SerpentMotion.RayAge);
            bool changing=corrosionPose==CorrosionPhase.Transforming;
            if(changing && t<.52){
                dc.PushOpacity(1-Ramp(t/.52));DrawDriftingHearts(dc,PetWindow.RescueSeconds+t);dc.Pop();
            }
            if(changing) DrawChangeLight(dc,t);
            dc.DrawImage(bitmap,new Rect(0,0,CanvasWidth,CanvasHeight));
            contacts.Draw(dc);
        }
        static void Shape(DrawingContext dc,Geometry shape,Brush fill,Pen pen,double x,double y,double w,double h,double angle)
        {
            dc.PushTransform(new TranslateTransform(x,y));dc.PushTransform(new RotateTransform(angle));
            dc.PushTransform(new ScaleTransform(w,h));dc.DrawGeometry(fill,pen,shape);dc.Pop();dc.Pop();dc.Pop();
        }
        void DrawDriftingHearts(DrawingContext dc,double t)
        {
            for(int i=0;i<9;i++)
            {
                double p=(t*(.23+.025*(i%3))+i*.391)%1;
                double x=185+(i%2==0?-1:1)*(69+13*(i%4)+p*25)+Math.Sin(p*5+i)*9;
                double y=276-114*p-9*(i%3),r=5.5+5*(1-p)+i%3;
                dc.PushOpacity(Ramp(p/.18)*(1-Ramp((p-.66)/.34))*.95);
                Shape(dc,heartWhole,blackHeart,particleEdge,x,y,r,r,Math.Sin(p*5+i)*21);dc.Pop();
            }
        }
    }
}

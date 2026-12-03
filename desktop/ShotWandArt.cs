using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MagicGirlLove
{
    sealed partial class PetWindow
    {
        CastLightWindow swingWindow;
        SwingOverhang swingArt;

        // Keep the character's layered window at idle bounds through the entire swing.
        void PlaceSwingOverhang()
        {
            if(art.ShotOpacity<=0)
            {
                if(swingWindow!=null && swingWindow.IsVisible) swingWindow.Hide();
                return;
            }
            if(swingWindow==null)
            {
                swingArt=new SwingOverhang(art);
                swingWindow=new CastLightWindow(this,new System.Windows.Controls.Viewbox { Child=swingArt })
                    { Title="憎恶女王 · 挥杖" };
            }
            swingWindow.Place(new Rect(Left-SwingOverhang.LeftPad*PetScale,Top-SwingOverhang.TopPad*PetScale,
                swingArt.Width*PetScale,swingArt.Height*PetScale));
            swingArt.InvalidateVisual();
        }
    }

    sealed class SwingOverhang : FrameworkElement
    {
        internal const double LeftPad=184,TopPad=112;
        readonly QueenArt actor;
        readonly Geometry outside;
        readonly TranslateTransform origin=new TranslateTransform(LeftPad,TopPad);

        internal SwingOverhang(QueenArt actor)
        {
            this.actor=actor;
            Width=LeftPad+QueenArt.CanvasWidth+72; Height=TopPad+QueenArt.CanvasHeight;
            outside=new CombinedGeometry(GeometryCombineMode.Exclude,
                new RectangleGeometry(new Rect(-LeftPad,-TopPad,Width,Height)),
                new RectangleGeometry(new Rect(0,0,QueenArt.CanvasWidth,QueenArt.CanvasHeight)));
            outside.Freeze(); origin.Freeze();
        }
        protected override void OnRender(DrawingContext dc)
        {
            if(actor.ShotOpacity<=0) return;
            dc.PushTransform(origin); dc.PushClip(outside);
            actor.DrawShotSweep(dc); actor.DrawHeldWand(dc);
            dc.Pop(); dc.Pop();
        }
    }

    sealed partial class QueenArt
    {
        readonly LoveShotSweep shotSweep=new LoveShotSweep();
        BitmapSource heldWand;
        WriteableBitmap gripMask;
        ImageBrush gripBrush;
        byte[] gripAlpha;
        Point heldCenter;
        double heldAngle,heldWidth,heldHeight,shotEntryOpacity;
        internal double ShotOpacity { get; private set; }
        internal Point ShotTip { get { return Rig.ShotWandTip-new Vector(0,lift); } }

        void UpdateHeldWand(bool shot,double t)
        {
            if(!shot && shotEntryOpacity==0) return;
            double u=Math.Min(1,Math.Max(0,t/.25));
            ShotOpacity=shotEntryOpacity+((shot?1:0)-shotEntryOpacity)*u*u*(3-2*u);
            if(!shot)
            {
                shotSweep.Clear();
                if(u>=1) shotEntryOpacity=0;
                return;
            }
            if(heldWand==null) heldWand=QueenRig.LoadImage("wand.png");
            heldCenter=Rig.ShotWandCenter-new Vector(0,lift);
            heldAngle=Rig.ShotWandAngle;
            shotSweep.Sample(ShotTip,t,effectRange);
            heldWidth=heldWand.PixelWidth*Rig.WandScale*Rig.RootScale.X;
            heldHeight=heldWand.PixelHeight*Rig.WandScale*Rig.RootScale.X;
            int w=(int)Math.Ceiling(heldWidth*scale),h=(int)Math.Ceiling(heldHeight*scale);
            if(gripMask==null || gripMask.PixelWidth!=w || gripMask.PixelHeight!=h)
            {
                gripMask=new WriteableBitmap(w,h,96,96,PixelFormats.Bgra32,null);
                gripBrush=new ImageBrush(gripMask){Stretch=Stretch.Fill};
                gripAlpha=new byte[w*h*4];
            }
            // Sample the grip's foreground cels in character space, including her fingers.
            double cs=Math.Cos(heldAngle),sn=Math.Sin(heldAngle),dx=heldWidth/w,dy=heldHeight/h;
            for(int y=0;y<h;y++)
            {
                double ry=(y+.5-h*.5)*dy,rx=(.5-w*.5)*dx;
                double px=heldCenter.X+cs*rx-sn*ry,py=heldCenter.Y+sn*rx+cs*ry;
                for(int x=0,i=y*w*4+3;x<w;x++,i+=4,px+=cs*dx,py+=sn*dx)
                    gripAlpha[i]=(byte)(255-OpacityAt(px,py));
            }
            gripMask.WritePixels(new Int32Rect(0,0,w,h),gripAlpha,w*4,0);
        }

        internal void DrawShotSweep(DrawingContext dc)
        {
            dc.PushTransform(gutterOffset); shotSweep.Draw(dc); dc.Pop();
        }

        internal void DrawHeldWand(DrawingContext dc)
        {
            dc.PushOpacity(ShotOpacity);
            dc.PushTransform(new TranslateTransform(LeftGutter+heldCenter.X,heldCenter.Y));
            dc.PushTransform(new RotateTransform(heldAngle*180/Math.PI));
            dc.PushOpacityMask(gripBrush);
            dc.DrawImage(heldWand,new Rect(-heldWidth/2,-heldHeight/2,heldWidth,heldHeight));
            dc.Pop(); dc.Pop(); dc.Pop(); dc.Pop();
        }
    }
}

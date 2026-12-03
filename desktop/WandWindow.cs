using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Forms=System.Windows.Forms;

namespace MagicGirlLove
{
    sealed class WandWindow : Window
    {
        readonly double baseSpriteScale;
        readonly PetWindow pet;
        readonly WandMotion motion=new WandMotion();
        readonly Stopwatch clock=Stopwatch.StartNew();
        readonly Image sprite;
        readonly RotateTransform rotation=new RotateTransform();
        readonly int[] pixels;
        readonly int pixelWidth,pixelHeight;
        readonly double leftExtent,rightExtent;
        bool shotHidden;
        double spriteScale;
        bool expanded;
        Rect wandWork=Rect.Empty;
        IntPtr handle;
        bool ignoringEffects;

        internal Point Center { get { return motion.Center; } }
        internal double Angle { get { return motion.Angle; } }
        internal bool Held { get { return motion.Held; } }
        internal bool Pressed { get { return motion.Pressed; } }
        // Origin is the window's top-left. World points map to (X-Left,Y-Top).
        internal Canvas Effects { get; private set; }

        internal WandWindow(PetWindow pet,double baseSpriteScale)
        {
            this.baseSpriteScale=baseSpriteScale;
            this.pet=pet; Owner=pet; Topmost=pet.Topmost;
            WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.NoResize;
            AllowsTransparency=true; Background=Brushes.Transparent; ShowInTaskbar=false;
            ShowActivated=false; Focusable=false; WindowStartupLocation=WindowStartupLocation.Manual;
            Title="憎恶女王 · 星杖";
            var bitmap=QueenRig.LoadImage("wand.png");
            pixelWidth=bitmap.PixelWidth; pixelHeight=bitmap.PixelHeight;
            pixels=new int[pixelWidth*pixelHeight];
            new FormatConvertedBitmap(bitmap,PixelFormats.Bgra32,null,0).CopyPixels(pixels,pixelWidth*4,0);
            for(int i=0;i<pixels.Length;i++)
            {
                if(((uint)pixels[i]>>24)<12) continue;
                double x=i%pixelWidth+.5-pixelWidth*.5;
                leftExtent=Math.Max(leftExtent,-x); rightExtent=Math.Max(rightExtent,x);
            }
            sprite=new Image { Source=bitmap,Stretch=Stretch.Fill,RenderTransform=rotation,
                RenderTransformOrigin=new Point(.5,.5),HorizontalAlignment=HorizontalAlignment.Center,
                VerticalAlignment=VerticalAlignment.Center };
            RenderOptions.SetBitmapScalingMode(sprite,BitmapScalingMode.HighQuality);
            Effects=new Canvas { IsHitTestVisible=false };
            var layers=new Grid { ClipToBounds=true };
            layers.Children.Add(sprite); layers.Children.Add(Effects); Content=layers;
            SourceInitialized+=delegate {
                var source=(HwndSource)PresentationSource.FromVisual(this);
                handle=source.Handle; source.AddHook(Observe);
            };
            Closed+=delegate { FinishPress(false); };
        }
        void SizeSprite(double petScale,bool needsEffects)
        {
            if(spriteScale!=baseSpriteScale*petScale || expanded!=needsEffects)
            {
                expanded=needsEffects;
                spriteScale=baseSpriteScale*petScale;
                sprite.Width=pixelWidth*spriteScale; sprite.Height=pixelHeight*spriteScale;
                double diameter=Math.Sqrt(sprite.Width*sprite.Width+sprite.Height*sprite.Height);
                // Reserve the wide transparent surface only for clips that draw beyond the wand.
                Width=Height=2*Math.Ceiling(diameter/2+(expanded?286*Math.Max(1,petScale):2));
            }
            if(Topmost!=pet.Topmost) Topmost=pet.Topmost;
        }
        internal double SideRadius(double direction,double petScale)
        {
            return (direction>0?rightExtent:leftExtent)*baseSpriteScale*petScale;
        }
        internal void PlaceFallen(Point at,double angle,double petScale)
        {
            SizeSprite(petScale,false);
            motion.SetFallenPose(at,angle);
            Place(WorkAt(at));
        }
        internal void UpdatePose(Point home,double angle,double petScale,Point bodyWorld,bool bodyHeld,double dt,string clip)
        {
            bool dance=clip=="HeartDance";
            SizeSprite(petScale,dance || clip=="Cast" || clip=="StarMap");
            Panel.SetZIndex(sprite,dance?1:0);
            var work=WorkAt(home);
            motion.Advance(WandMotion.Reachable(home,work),angle,petScale,bodyWorld,bodyHeld,dt);
            Place(work);
        }
        internal void BlendShot(double amount,bool playing)
        {
            sprite.Opacity=1-amount;
            bool hidden=playing || amount>=.99;
            if(hidden==shotHidden) return;
            shotHidden=hidden;
            if(hidden && motion.Pressed) FinishPress(false);
            if(handle!=IntPtr.Zero) IgnoreEffects(hidden);
        }
        internal void EndLead() { motion.EndLead(); }
        Rect WorkAt(Point world)
        {
            var target=PresentationSource.FromVisual(pet).CompositionTarget;
            var point=target.TransformToDevice.Transform(world);
            var work=Forms.Screen.FromPoint(new System.Drawing.Point((int)Math.Round(point.X),(int)Math.Round(point.Y))).WorkingArea;
            var from=target.TransformFromDevice;
            return new Rect(from.Transform(new Point(work.Left,work.Top)),from.Transform(new Point(work.Right,work.Bottom)));
        }
        void Place(Rect work)
        {
            wandWork=work.Contains(Center)?work:WorkAt(Center);
            motion.KeepReachable(wandWork);
            double x=Center.X-Width/2,y=Center.Y-Height/2;
            WindowPlacement.Move(this,handle,x,y);
            rotation.Angle=Angle*180/Math.PI;
            if(handle!=IntPtr.Zero && !shotHidden && !motion.Pressed)
            {
                PixelPoint cursor;
                if(GetCursorPos(out cursor))
                {
                    var local=PointFromScreen(new Point(cursor.X,cursor.Y));
                    IgnoreEffects(new Rect(RenderSize).Contains(local) && !HitsSprite(local)
                        && VisualTreeHelper.HitTest(Effects,local)!=null);
                }
            }
        }

        [StructLayout(LayoutKind.Sequential)] struct PixelPoint { public int X,Y; }
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hwnd,ref PixelPoint p);
        [DllImport("user32.dll")] static extern IntPtr SetCapture(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr GetCapture();
        [DllImport("user32.dll")] static extern bool GetCursorPos(out PixelPoint p);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd,int index);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr hwnd,int index,int value);
        void IgnoreEffects(bool ignore)
        {
            if(ignoringEffects==ignore) return;
            // HTTRANSPARENT alone only forwards to windows on this UI thread.
            // Layered-window pass-through lets another app receive clicks on a spell.
            const int exStyle=-20,transparent=0x20;
            int style=GetWindowLong(handle,exStyle);
            SetWindowLong(handle,exStyle,ignore?style|transparent:style&~transparent);
            ignoringEffects=ignore;
        }
        static PixelPoint Unpack(IntPtr xy)
        {
            int bits=unchecked((int)xy.ToInt64());
            return new PixelPoint { X=(short)bits,Y=(short)(bits>>16) };
        }
        Point WorldPointer(IntPtr client)
        {
            var p=Unpack(client); ClientToScreen(handle,ref p);
            return PresentationSource.FromVisual(pet).CompositionTarget.TransformFromDevice.Transform(new Point(p.X,p.Y));
        }
        bool HitsSprite(Point local)
        {
            // Invert the same centered rotation used by the WPF Image.
            double x=local.X-ActualWidth/2,y=local.Y-ActualHeight/2;
            double c=Math.Cos(Angle),s=Math.Sin(Angle);
            int u=(int)Math.Floor((x*c+y*s)/spriteScale+pixelWidth*.5);
            int v=(int)Math.Floor((y*c-x*s)/spriteScale+pixelHeight*.5);
            if(u<0 || u>=pixelWidth || v<0 || v>=pixelHeight || (pixels[v*pixelWidth+u]>>24)==0) return false;
            return !shotHidden;
        }
        void MovePointer(IntPtr client)
        {
            bool held=Held;
            Point gripCenter=Center;
            motion.Move(WorldPointer(client),clock.Elapsed.TotalSeconds);
            if(Held)
            {
                // Sample every input for release inertia, but move the HWND only
                // on presentation. Keep the target reachable between frames.
                if(!wandWork.Contains(Center))
                {
                    wandWork=WorkAt(Center);
                    motion.KeepReachable(wandWork);
                }
                if(!held) pet.OnWandGrab(gripCenter);
            }
        }
        void FinishPress(bool allowClick)
        {
            if(!motion.Pressed) return;
            bool held=Held;
            motion.Release(clock.Elapsed.TotalSeconds);
            if(GetCapture()==handle) ReleaseCapture();
            if(held) pet.OnWandRelease();
            else if(allowClick) pet.OnWandClick();
        }
        IntPtr Observe(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled)
        {
            switch(msg)
            {
                case 0x84: // WM_NCHITTEST (screen pixels)
                    var p=Unpack(lp);
                    if(!HitsSprite(PointFromScreen(new Point(p.X,p.Y))))
                    {
                        PixelPoint cursor;
                        if(!motion.Pressed && GetCursorPos(out cursor) && cursor.X==p.X && cursor.Y==p.Y)
                            IgnoreEffects(true);
                        handled=true; return new IntPtr(-1); // HTTRANSPARENT, including the effects
                    }
                    handled=true; return new IntPtr(1); // HTCLIENT
                case 0x21: // WM_MOUSEACTIVATE
                    handled=true; return new IntPtr(3); // keep keyboard input with the owner
                case 0x201:
                    if(shotHidden || pet.LongPerformance) { handled=true; break; }
                    pet.Activate();
                    motion.Press(WorldPointer(lp),clock.Elapsed.TotalSeconds);
                    SetCapture(hwnd);
                    if(GetCapture()!=hwnd) FinishPress(false);
                    handled=true; break;
                case 0x200:
                    if(motion.Pressed) { MovePointer(lp); handled=true; }
                    break;
                case 0x202:
                    if(motion.Pressed) { MovePointer(lp); FinishPress(true); handled=true; }
                    break;
                case 0x1F: // WM_CANCELMODE
                case 0x215: // WM_CAPTURECHANGED
                    FinishPress(false); break;
                case 0x205:
                    FinishPress(false); pet.OnWandMenu(); handled=true; break;
            }
            return IntPtr.Zero;
        }
    }
}

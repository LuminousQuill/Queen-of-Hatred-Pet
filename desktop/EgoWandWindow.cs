using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Interop;
using System.Windows.Media;
using Forms=System.Windows.Forms;

namespace MagicGirlLove
{
    sealed class EgoWandWindow : Window
    {
        readonly PetWindow pet;
        readonly Image sprite;
        readonly Border tailGrip;
        readonly RotateTransform rotation=new RotateTransform(90);
        readonly EgoArrivalLight arrival;
        readonly DragMotion motion=new DragMotion();
        readonly MoodCueAudio audio=new MoodCueAudio();
        readonly ContextMenu menu;
        readonly MenuItem castCommand;
        readonly Vector tipOffset;
        readonly LoveHateCast cast=new LoveHateCast();
        readonly Stopwatch clock=new Stopwatch();
        readonly Stopwatch life=new Stopwatch();
        CastLightWindow effect;
        // Native screen pixels keep the cast pivot fixed as the window crosses displays.
        // DragMotion integrates in DIPs, with the scale of the display at the start of the drag.
        Point tip,center,origin,press;
        Matrix dragDevice;
        Vector hoverOffset;
        Rect workArea;
        double previousFrame,previousMotion,sway=1,aim,lastBearing;
        bool dragging,arrivalDone;
        double returnAt=-1;
        int audioVolume;
        IntPtr handle;

        internal EgoWandWindow(PetWindow owner)
        {
            pet=owner;Owner=owner;
            SetBinding(TopmostProperty,new Binding("Topmost") { Source=owner });
            WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;
            Background=Brushes.Transparent;WindowStartupLocation=WindowStartupLocation.Manual;
            ShowActivated=false;ShowInTaskbar=false;Title="以爱与憎之名";
            var bitmap=QueenRig.LoadImage("ego-wand.png");
            double width=278*pet.PetScale,height=width*bitmap.PixelHeight/bitmap.PixelWidth;
            // The star's left point in the cropped wand artwork.
            tipOffset=new Vector(width*(95.0/1774-.5),height*(441.0/887-.5));
            sprite=new Image { Source=bitmap,Width=width,Height=height,Stretch=Stretch.Fill,
                HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center };
            RenderOptions.SetBitmapScalingMode(sprite,BitmapScalingMode.HighQuality);
            Width=Height=Math.Ceiling(Math.Sqrt(width*width+height*height))+24*pet.PetScale;
            var layout=new Grid {RenderTransform=rotation,RenderTransformOrigin=new Point(.5,.5)};
            var spriteLayer=new Grid();spriteLayer.Children.Add(sprite);
            arrival=new EgoArrivalLight(sprite,spriteLayer);
            // A one-alpha hit surface gives the thin painted shaft a finger-width grip.
            tailGrip=new Border {Width=width*.29,Height=height*.18,Visibility=Visibility.Collapsed,
                Background=new SolidColorBrush(Color.FromArgb(1,0,0,0)),
                RenderTransform=new TranslateTransform(width*.335,0)};
            layout.Children.Add(spriteLayer);layout.Children.Add(tailGrip);layout.Children.Add(arrival);Content=layout;
            menu=new ContextMenu { PlacementTarget=sprite,Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint,
                Style=(Style)FindResource("EgoMenu") };
            castCommand=AddCommand("以爱与憎之名","EgoCastIcon",BeginCast);
            AddCommand("放回","EgoReturnIcon",BeginReturn);
            SourceInitialized+=delegate {
                var source=(HwndSource)PresentationSource.FromVisual(this);
                handle=source.Handle;source.AddHook(ObserveMouse);
                PlaceNearOwner();
                life.Start();CompositionTarget.Rendering+=RenderFrame;
            };
            Closed+=delegate {
                CompositionTarget.Rendering-=RenderFrame;
                EndDrag();menu.IsOpen=false;EndCast();audio.Dispose();
            };
        }

        MenuItem AddCommand(string label,string icon,Action action)
        {
            var item=new MenuItem { Header=label,Icon=FindResource(icon),Style=(Style)FindResource("EgoCommand") };
            item.Click+=delegate { action(); };
            menu.Items.Add(item);
            return item;
        }

        void PlaceNearOwner()
        {
            var near=pet.PointToScreen(new Point(pet.ActualWidth*.49,pet.ActualHeight*.54));
            var area=Forms.Screen.FromPoint(new System.Drawing.Point((int)near.X,(int)near.Y)).WorkingArea;
            dragDevice=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice;
            double halfWidth=sprite.Height*dragDevice.M11/2+6,halfHeight=sprite.Width*dragDevice.M22/2+8;
            double side=area.Right-near.X>near.X-area.Left?1:-1;
            double x=near.X+side*1.34*halfHeight;
            center=origin=new Point(Math.Max(area.Left+halfWidth,Math.Min(x,area.Right-halfWidth)),
                Math.Max(area.Top+halfHeight,Math.Min(near.Y,area.Bottom-halfHeight)));
            arrival.Sample(0,1);
            PlaceWand();
        }

        void PlaceWand()
        {
            var target=PresentationSource.FromVisual(this).CompositionTarget;
            Vector offset=target.TransformToDevice.Transform((Vector)rotation.Transform((Point)tipOffset));
            if(clock.IsRunning) center=tip-offset;
            else tip=center+offset;
            var dip=target.TransformFromDevice.Transform(center);
            WindowPlacement.Move(this,handle,dip.X-Width/2,dip.Y-Height/2);
        }

        [StructLayout(LayoutKind.Sequential)]
        struct PixelPoint { public int X,Y; }
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hwnd,ref PixelPoint point);
        [DllImport("user32.dll")] static extern IntPtr SetCapture(IntPtr hwnd);
        [DllImport("user32.dll")] static extern IntPtr GetCapture();
        [DllImport("user32.dll")] static extern bool ReleaseCapture();

        Point Pointer(IntPtr position)
        {
            int packed=unchecked((int)position.ToInt64());
            var point=new PixelPoint { X=(short)packed,Y=(short)(packed>>16) };
            ClientToScreen(handle,ref point);
            return new Point(point.X,point.Y);
        }

        static double Bearing(Vector v)
        { return Math.Atan2(v.Y,v.X)*180/Math.PI; }

        void BeginDrag(Point cursor)
        {
            var p=sprite.PointFromScreen(cursor);
            if(clock.IsRunning && (p.X<sprite.Width*.69 || p.X>sprite.Width*.98 || Math.Abs(p.Y-sprite.Height*.5)>sprite.Height*.09)) return;
            pet.Activate();SetCapture(handle);
            dragging=GetCapture()==handle;
            if(!dragging) return;
            press=cursor;
            if(clock.IsRunning)
            {
                lastBearing=Bearing(cursor-tip);aim=rotation.Angle;
            }
            else
            {
                dragDevice=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice;
                origin=center-hoverOffset;motion.Position=new Point();
                previousMotion=life.Elapsed.TotalSeconds;
                motion.Press(new Point());
            }
        }

        void MoveDrag(Point cursor)
        {
            if(clock.IsRunning)
            {
                if((cursor-tip).LengthSquared<=16) return;
                double bearing=Bearing(cursor-tip);
                double gain=1-.10*(int)cast.Stage;
                aim+=gain*Math.IEEERemainder(bearing-lastBearing,360);
                lastBearing=bearing;
            }
            else
            {
                AdvanceDrag(life.Elapsed.TotalSeconds);
                motion.Move(new Point((cursor.X-press.X)/dragDevice.M11,(cursor.Y-press.Y)/dragDevice.M22));
            }
        }

        void AdvanceDrag(double now)
        {
            motion.Advance(now-previousMotion);previousMotion=now;
        }

        void EndDrag()
        {
            if(!dragging) return;
            dragging=false;
            if(!clock.IsRunning) { AdvanceDrag(life.Elapsed.TotalSeconds);motion.Release(); }
            aim=rotation.Angle;
            if(GetCapture()==handle) ReleaseCapture();
        }

        IntPtr ObserveMouse(IntPtr hwnd,int message,IntPtr wParam,IntPtr lParam,ref bool handled)
        {
            if(returnAt>=0 && (message==0x201 || message==0x202 || message==0x205))
            { handled=true;return IntPtr.Zero; }
            switch(message)
            {
                case 0x201: // WM_LBUTTONDOWN
                    BeginDrag(Pointer(lParam));handled=true;break;
                case 0x200: // WM_MOUSEMOVE
                    if(dragging) { MoveDrag(Pointer(lParam));handled=true; }
                    break;
                case 0x202: // WM_LBUTTONUP
                    if(dragging) { MoveDrag(Pointer(lParam));EndDrag();handled=true; }
                    break;
                case 0x1F: // WM_CANCELMODE
                    EndDrag();break;
                case 0x215: // WM_CAPTURECHANGED
                    EndDrag();break;
                case 0x205: // WM_RBUTTONUP
                    EndDrag();castCommand.IsEnabled=!clock.IsRunning;
                    menu.IsOpen=true;handled=true;break;
            }
            return IntPtr.Zero;
        }

        void BeginReturn()
        {
            if(returnAt>=0) return;
            EndDrag();EndCast();menu.IsOpen=false;
            returnAt=life.Elapsed.TotalSeconds;
            arrival.Visibility=Visibility.Visible;
            arrival.SampleReturn(0,1);
        }

        void BeginCast()
        {
            if(clock.IsRunning || returnAt>=0) return;
            EndDrag();
            if(!arrivalDone) FinishArrival();
            motion.State=DragMotion.Phase.Rest;motion.Velocity=new Vector();
            var bounds=Forms.SystemInformation.VirtualScreen;
            var from=PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice;
            effect=new CastLightWindow(this);
            effect.SetBinding(TopmostProperty,new Binding("Topmost") { Source=this });
            effect.Closed+=delegate { effect=null; };
            effect.Place(new Rect(from.Transform(new Point(bounds.Left,bounds.Top)),
                from.Transform(new Point(bounds.Right,bounds.Bottom))));
            cast.Begin(true);
            tailGrip.Visibility=Visibility.Visible;
            aim=rotation.Angle;clock.Restart();SyncAudio();
        }

        void RenderFrame(object sender,EventArgs e)
        {
            double now=life.Elapsed.TotalSeconds,dt=Math.Min(.12,now-previousFrame);
            previousFrame=now;
            if(returnAt>=0)
            {
                double age=now-returnAt;
                if(age>=EgoArrivalLight.ReturnDuration) Close();
                else arrival.SampleReturn(age,1);
                return;
            }
            if(clock.IsRunning)
            {
                double t=clock.Elapsed.TotalSeconds;
                if(effect==null || cast.Update(t)) { EndCast();return; }
                if(dragging)
                {
                    int stage=(int)cast.Stage;
                    double limit=240*Math.Pow(.72,stage)*dt;
                    double step=(aim-rotation.Angle)*(1-Math.Exp(-(14-1.85*stage)*dt));
                    rotation.Angle+=Math.Max(-limit,Math.Min(limit,step));
                }
                PlaceWand();
                effect.Light.SampleAimed(cast,t,effect.PointFromScreen(tip),rotation.Angle+180,pet.PetScale);
                SyncAudio();
                return;
            }
            AdvanceDrag(now);
            double targetSway=dragging?0:1;
            sway+=(targetSway-sway)*(1-Math.Exp(-5*dt));
            var device=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice;
            double phase=now*1.82,scale=sprite.Width/278;
            hoverOffset=device.Transform(new Vector(1.9*sway*Math.Sin(phase*.5),
                5.6*sway*Math.Sin(phase)-motion.Lift*.48)*scale);
            center=origin+dragDevice.Transform((Vector)motion.Position)+hoverOffset;
            if(!workArea.Contains(center))
            {
                var area=Forms.Screen.FromPoint(new System.Drawing.Point((int)center.X,(int)center.Y)).WorkingArea;
                workArea=new Rect(area.X,area.Y,area.Width,area.Height);
                var safe=WandMotion.Reachable(center,workArea);origin+=safe-center;center=safe;
            }
            double upright=90+3.6*sway*Math.Sin(phase-.46)+9*motion.Follow;
            rotation.Angle+=Math.IEEERemainder(upright-rotation.Angle,360)*(1-Math.Exp(-5.6*dt));
            PlaceWand();
            if(!arrivalDone)
            {
                if(now>=EgoArrivalLight.Duration) FinishArrival();
                else arrival.Sample(now,1);
            }
        }

        void FinishArrival()
        {
            arrivalDone=true;sprite.OpacityMask=null;arrival.Visibility=Visibility.Collapsed;
        }

        void SyncAudio()
        {
            int volume=pet.SoundEnabled?pet.SoundVolume:0;
            if(volume==audioVolume) return;
            if(audioVolume==0) audio.PlayTrack("EgoLoveHate",clock.Elapsed.TotalSeconds,volume,true);
            else audio.SetVolume(volume);
            audioVolume=volume;
        }

        void EndCast()
        {
            if(clock.IsRunning)
            {
                EndDrag();clock.Reset();audio.EndAnimation();audioVolume=0;
                tailGrip.Visibility=Visibility.Collapsed;previousMotion=life.Elapsed.TotalSeconds;
                origin=center;motion.Position=new Point();motion.Lift=motion.Follow=0;
                hoverOffset=new Vector();sway=0;
            }
            if(effect!=null) effect.Close();
        }
    }
}

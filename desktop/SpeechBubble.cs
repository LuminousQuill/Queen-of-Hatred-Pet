using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace MagicGirlLove
{
    enum BubbleOrigin { Local }
    sealed partial class QueenChatWindow : Window
    {
        readonly TextBlock spokenLine=new TextBlock();
        readonly Grid whisperView=new Grid();
        readonly Button whisper;
        readonly ScaleTransform tailDirection=new ScaleTransform();
        readonly PetWindow pet;
        internal bool ShowingWhisper { get { return true; } }
        static readonly Brush WhisperPinkRim=Paint("#E0E2ADC4"),WhisperInk=Paint("#FFF5FA");
        static Brush Paint(string value)
        {
            var brush=(SolidColorBrush)new BrushConverter().ConvertFromString(value);brush.Freeze();return brush;
        }
        internal QueenChatWindow(PetWindow pet)
        {
            this.pet=pet;
            Owner=pet; Topmost=pet.Topmost; ShowInTaskbar=false; ShowActivated=false;
            Title="憎恶女王 · 沟通"; SizeToContent=SizeToContent.Height;
            WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.NoResize; AllowsTransparency=true;
            Background=Brushes.Transparent; WindowStartupLocation=WindowStartupLocation.Manual;
            FontFamily=new FontFamily("Microsoft YaHei UI, Segoe UI");
            spokenLine.TextWrapping=TextWrapping.Wrap;spokenLine.TextAlignment=TextAlignment.Center;
            spokenLine.FontSize=17;spokenLine.LineHeight=25;spokenLine.Foreground=WhisperInk;
            whisper=new Button {Template=(ControlTemplate)FindResource("WhisperBalloon"),Tag=tailDirection,Content=spokenLine};
            whisper.Focusable=false;
            whisper.Click+=delegate { Hide(); };
            whisperView.Children.Add(whisper);
            var dismiss=new Button {Content="×",FontSize=13,Width=20,Height=20,Padding=new Thickness(0),
                Foreground=WhisperInk,Background=Brushes.Transparent,BorderThickness=new Thickness(0),
                HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center,
                Margin=new Thickness(0,0,4,0),Visibility=Visibility.Hidden,ToolTip="收起气泡"};
            System.Windows.Automation.AutomationProperties.SetName(dismiss,"收起气泡");
            dismiss.Click+=delegate { Hide(); };
            whisperView.Children.Add(dismiss);
            Action revealDismiss=delegate {
                dismiss.Visibility=whisperView.IsMouseOver || whisperView.IsKeyboardFocusWithin?Visibility.Visible:Visibility.Hidden;
            };
            whisperView.MouseEnter+=delegate { revealDismiss(); };whisperView.MouseLeave+=delegate { revealDismiss(); };
            whisperView.IsKeyboardFocusWithinChanged+=delegate { revealDismiss(); };
            Title="憎恶女王 · 本地台词";
            Content=whisperView;
            SizeChanged+=delegate { if(IsVisible) pet.PlaceChat(this); };
            PreviewKeyDown+=delegate(object s,KeyEventArgs e) {
                if(e.Key==Key.Escape) { e.Handled=true; Hide(); }
            };
            WindowPlacement.PrepareHidden(this);
        }
        internal void Whisper(string line,BubbleOrigin origin)
        {
            whisper.Background=(Brush)FindResource("LocalSpeechGlass");
            whisper.BorderBrush=WhisperPinkRim;
            System.Windows.Automation.AutomationProperties.SetName(whisper,"本地台词："+line);
            spokenLine.Text=line;spokenLine.Width=double.NaN;
            spokenLine.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
            const double lineWidth=272;
            double natural=spokenLine.DesiredSize.Width, rows=Math.Max(1,Math.Ceiling(natural/lineWidth));
            // Balance short chants across two lines instead of stranding a few characters at the end.
            double wrap=Math.Min(lineWidth,Math.Ceiling(natural/rows)+spokenLine.FontSize);
            int pause=line.IndexOfAny(new[]{'，','、','！','？','。','；'});
            if(rows==2 && pause>=line.Length/3 && pause<line.Length*2/3)
            {
                spokenLine.Text=line.Substring(0,pause+1);
                spokenLine.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
                double clause=spokenLine.DesiredSize.Width;
                if(Math.Max(clause,natural-clause)<=lineWidth)
                {
                    spokenLine.Text=line.Insert(pause+1,"\n");
                    wrap=lineWidth;
                }
                else spokenLine.Text=line;
            }
            spokenLine.Measure(new Size(wrap,double.PositiveInfinity));
            var text=spokenLine.DesiredSize;
            spokenLine.Width=Math.Ceiling(text.Width);
            SizeToContent=SizeToContent.Manual;
            Width=Math.Max(112,spokenLine.Width+60);
            Height=text.Height+36;
            whisper.Resources["WhisperContour"]=WhisperContour(Width-2,Height-7);
            SetPassive(true);Present();
        }
        // Keep the corners and short tail the same size when a longer reply adds rows.
        static Geometry WhisperContour(double width,double height)
        {
            double right=width-1, baseY=height-9, r=Math.Min(28,(baseY-3)*.5);
            var shape=new StreamGeometry();
            using(var c=shape.Open())
            {
                c.BeginFigure(new Point(r+3,3),true,true);
                c.BezierTo(new Point(width*.35,0),new Point(width*.67,0),new Point(right-r,3),true,true);
                c.QuadraticBezierTo(new Point(right,4),new Point(right,3+r),true,true);
                c.LineTo(new Point(right,baseY-r),true,true);
                c.QuadraticBezierTo(new Point(right,baseY-1),new Point(right-r,baseY),true,true);
                c.BezierTo(new Point(width*.7,baseY+2),new Point(width*.36,baseY+2),new Point(r,baseY),true,true);
                c.QuadraticBezierTo(new Point(r*.83,baseY),new Point(r*.71,baseY-2),true,true);
                c.QuadraticBezierTo(new Point(r*.45,baseY+4),new Point(3,height-1),true,false);
                c.QuadraticBezierTo(new Point(r*.39,baseY),new Point(r*.36,baseY-6),true,true);
                c.QuadraticBezierTo(new Point(1,baseY-9),new Point(1,baseY-r),true,true);
                c.LineTo(new Point(1,3+r),true,true);
                c.QuadraticBezierTo(new Point(1,6),new Point(r+3,3),true,true);
            }
            shape.Freeze();return shape;
        }
        internal Point WhisperTip(int side,bool above)
        {
            // Include the outline's 1,5,1,2 template margin and its (3,height-1) tip.
            return new Point(side>0?4:Width-4,above?Height-3:6);
        }
        internal void PlaceWhisper(Point at,int side,bool above)
        {
            tailDirection.ScaleX=side;tailDirection.ScaleY=above?1:-1;
            WindowPlacement.Move(this,new WindowInteropHelper(this).Handle,at.X,at.Y);
        }
        [DllImport("user32")] static extern int GetWindowLong(IntPtr hwnd,int index);
        [DllImport("user32")] static extern int SetWindowLong(IntPtr hwnd,int index,int value);
        void SetPassive(bool passive)
        {
            var hwnd=new WindowInteropHelper(this).EnsureHandle();
            const int exStyle=-20,noActivate=0x08000000;
            int flags=GetWindowLong(hwnd,exStyle);
            SetWindowLong(hwnd,exStyle,passive?flags|noActivate:flags&~noActivate);
        }
        void Present()
        {
            Topmost=pet.Topmost;
            if(!IsVisible) { pet.PlaceChat(this); Show(); }
            pet.PlaceChat(this);
        }
    }
}

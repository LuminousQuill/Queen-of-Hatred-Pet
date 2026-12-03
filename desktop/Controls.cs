using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace MagicGirlLove
{
    sealed class ControlWindow : Window
    {
        readonly StackPanel body = new StackPanel();
        readonly PetWindow pet;
        TextBlock countdown,settingsNotice,repressionTime;
        Action refreshMood;
        bool activated;
        static readonly Brush Ink = BrushOf("#141315"), Line = BrushOf("#49403C"),
            Paper = BrushOf("#F2EDE3"), Copper=BrushOf("#D98E55"),
            Red=BrushOf("#F06A72"), Ivory=BrushOf("#ECE1AD"), Violet=BrushOf("#CA94D9"), Jade=BrushOf("#67CEC1");

        static Brush BrushOf(string hex) { var b=(SolidColorBrush)new BrushConverter().ConvertFromString(hex); b.Freeze(); return b; }
        static TextBlock Label(string text, double size, Brush color)
        {
            return new TextBlock { Text=text, FontSize=size, Foreground=color, VerticalAlignment=VerticalAlignment.Center };
        }
        static Button Button(string name, Action click)
        {
            var button=new Button {Content=name, MinHeight=32};
            button.Click += delegate { click(); };
            return button;
        }

        public ControlWindow(PetWindow pet)
        {
            this.pet=pet;
            Owner=pet; Topmost=pet.Topmost; ShowInTaskbar=false; ResizeMode=ResizeMode.NoResize;
            WindowStyle=WindowStyle.None; AllowsTransparency=true; Background=Brushes.Transparent;
            Title="憎恶女王 · 工作指令";
            Width=322; SizeToContent=SizeToContent.Height;
            FontFamily=new FontFamily("Microsoft YaHei UI, Segoe UI");
            Content=new Border {Background=Ink, BorderBrush=Copper, BorderThickness=new Thickness(1,3,1,1),
                Padding=new Thickness(13,12,13,13), Child=body};
            ShowOrders();
            KeyDown+=delegate(object s,KeyEventArgs e) { if(e.Key==Key.Escape) { Close(); e.Handled=true; } };
            Activated+=delegate { activated=true; };
            Deactivated+=delegate { if(activated && IsVisible) Close(); };
            Loaded+=delegate { pet.PlacePanel(this); };
            SizeChanged+=delegate { if(IsLoaded) pet.PlacePanel(this); };
        }

        void Header(string title,Brush accent,bool back)
        {
            body.Children.Clear(); countdown=null; repressionTime=null; refreshMood=null;
            var header=new DockPanel { LastChildFill=true };
            var close=Button("×",Close); close.Width=32; close.Padding=new Thickness(0);
            close.ToolTip="关闭面板"; close.VerticalAlignment=VerticalAlignment.Top;
            System.Windows.Automation.AutomationProperties.SetName(close,"关闭面板");
            DockPanel.SetDock(close,Dock.Right); header.Children.Add(close);
            if(back)
            {
                var home=Button("‹",ShowOrders); home.ToolTip="返回工作指令"; home.Width=30;
                home.FontSize=21; home.Padding=new Thickness(0); home.Margin=new Thickness(0,0,10,0);
                System.Windows.Automation.AutomationProperties.SetName(home,(string)home.ToolTip);
                DockPanel.SetDock(home,Dock.Left); header.Children.Add(home);
            }
            else
            {
                var portrait=new Image { Source=pet.Portrait,Width=43,Height=43,Margin=new Thickness(0,0,9,0) };
                DockPanel.SetDock(portrait,Dock.Left); header.Children.Add(portrait);
            }
            var names=new StackPanel();
            names.Children.Add(Label("憎恶女王    /    O-01-04    /    WAW",10,accent));
            var heading=Label(title,21,Paper); heading.FontWeight=FontWeights.DemiBold; names.Children.Add(heading);
            header.Children.Add(names); body.Children.Add(header);
            Divider();
        }

        public void ShowOrders()
        {
            Header("工作指令",Copper,false);
            var grid=new UniformGrid { Columns=2,Rows=2,Margin=new Thickness(-3) }; body.Children.Add(grid);
            Tile(grid,"本能","Instinct",Red,"#291A1D",ShowInstinct);
            Tile(grid,"洞察","Insight",Ivory,"#25231D",ShowInsight);
            Tile(grid,"沟通","Attachment",Violet,"#251D29",ShowCommunication);
            Tile(grid,"压迫","Repression",Jade,"#162724",ShowRepression);
        }
        void Tile(Panel grid,string title,string icon,Brush color,string tint,Action action)
        {
            var b=Button("",action); b.Style=(Style)FindResource("OrderTile");
            b.Foreground=color; b.Background=BrushOf(tint); b.Margin=new Thickness(3);
            var content=new StackPanel();
            content.Children.Add(new Image { Source=(ImageSource)FindResource(icon),Width=64,Height=62,Margin=new Thickness(0,0,0,3) });
            var name=Label(title,17,color); name.TextAlignment=TextAlignment.Center; name.FontWeight=FontWeights.Bold;
            content.Children.Add(name);
            b.IsEnabled=icon=="Instinct" || !pet.OrdersLocked || (icon=="Repression" && pet.SerpentActive);
            if(!b.IsEnabled) b.Opacity=.42;
            b.Content=content; System.Windows.Automation.AutomationProperties.SetName(b,title);
            grid.Children.Add(b);
        }

        internal void RefreshMood()
        {
            if(refreshMood!=null) refreshMood();
        }
        void ShowRepression()
        {
            Header("压迫",Jade,true);
            var summary=new DockPanel();
            repressionTime=Label("",15,Jade);
            repressionTime.FontFamily=new FontFamily("Consolas");
            repressionTime.ToolTip="本次压迫持续时间";
            DockPanel.SetDock(repressionTime,Dock.Right); summary.Children.Add(repressionTime);
            var icon=new Decorator {Margin=new Thickness(0,0,8,0)};
            var status=Label("",15,Paper);
            summary.Children.Add(icon); summary.Children.Add(status); body.Children.Add(summary);
            var description=Label("压迫会抑制异想体的行为。",12,Paper);
            description.Margin=new Thickness(0,9,0,12); body.Children.Add(description);
            var toggle=Button("",delegate {
                bool enable=!pet.Repressed;
                Close();
                pet.SetRepression(enable);
            });
            body.Children.Add(toggle);
            refreshMood=delegate {
                icon.Child=MoodIcon(pet.Mood);
                status.Text=pet.Repressed?"压迫进行中":"未开启压迫";
                RefreshRepressionTime();
                toggle.Content=pet.Repressed?"取消压迫":"开启压迫";
            };
            RefreshMood();
        }

        internal void RefreshRepressionTime()
        {
            if(repressionTime==null) return;
            long s=pet.RepressionSeconds;
            repressionTime.Text=string.Format(CultureInfo.InvariantCulture,"{0:00}:{1:00}:{2:00}",s/3600,s/60%60,s%60);
        }

        internal void ShowCommunication()
        {
            Header("沟通",Violet,true);
            var notice=Label("",12,Ivory);
            notice.Visibility=Visibility.Collapsed;
            for(int i=0;i<PetWindow.MagicRequestLabels.Length;i++)
            {
                int request=i;
                body.Children.Add(Button(PetWindow.MagicRequestLabels[i],delegate {
                    string reason=pet.RequestMoodMagic(request);
                    if(string.IsNullOrEmpty(reason)) { Close(); return; }
                    notice.Text=reason; notice.Visibility=Visibility.Visible;
                }));
            }
            body.Children.Add(notice);
        }
        void Row(string title,FrameworkElement control)
        {
            var row=new DockPanel { Margin=new Thickness(0,3,0,3) };
            DockPanel.SetDock(control,Dock.Right); row.Children.Add(control);
            row.Children.Add(Label(title,13,Paper)); body.Children.Add(row);
        }
        void ShowNotice(string message)
        {
            settingsNotice.Text=message;
            settingsNotice.Visibility=string.IsNullOrEmpty(message)?Visibility.Collapsed:Visibility.Visible;
        }
        void ToggleRow(string title,Func<bool> getValue,Action<bool> setValue,string hint)
        {
            var button=new Button { MinWidth=58,MinHeight=32,ToolTip=hint };
            System.Windows.Automation.AutomationProperties.SetName(button,title);
            bool? shown=null;
            Action<bool> update=delegate(bool clicked) {
                try
                {
                    if(clicked && shown.HasValue) setValue(!getValue());
                    shown=getValue(); button.Content=shown.Value?"开启":"关闭";
                    if(clicked) ShowNotice(pet.SettingsNotice);
                }
                catch(Exception ex)
                {
                    if(!PetWindow.IsSettingsAccessError(ex)) throw;
                    shown=null; button.Content="重试";
                    ShowNotice(ex is System.IO.PathTooLongException?ex.Message:"无法访问 Windows 启动项，请检查当前账户权限。");
                }
            };
            button.Click+=delegate { update(true); };
            Row(title,button); update(false);
        }
        void PercentageRow(string title,int maximum,int value,Action<int> setValue)
        {
            var level=Label(value+"%",12,Ivory);
            level.Width=40; level.TextAlignment=TextAlignment.Right;
            var slider=new Slider {Minimum=0,Maximum=maximum,Value=value,Width=126,
                IsSnapToTickEnabled=true,TickFrequency=1,IsMoveToPointEnabled=true,
                SmallChange=1,LargeChange=10,VerticalAlignment=VerticalAlignment.Center};
            System.Windows.Automation.AutomationProperties.SetName(slider,title);
            slider.ValueChanged+=delegate {
                int percent=(int)Math.Round(slider.Value);
                setValue(percent); level.Text=percent+"%"; ShowNotice(pet.SettingsNotice);
            };
            var control=new StackPanel {Orientation=Orientation.Horizontal,MinHeight=28};
            control.Children.Add(slider); control.Children.Add(level); Row(title,control);
        }
        void ShowInstinct()
        {
            Header("本能 · 收容设置",Red,true);
            settingsNotice=Label("",12,Red); settingsNotice.TextWrapping=TextWrapping.Wrap;
            ShowNotice(pet.SettingsNotice);
            ToggleRow("互动音效",()=>pet.SoundEnabled,pet.SetSound,"招手和施法时播放星杖铃音");
            PercentageRow("音效音量",100,pet.SoundVolume,pet.SetVolume);
            ToggleRow("始终置顶",()=>pet.Topmost,b=>{pet.SetPinned(b); Topmost=b;},"让异想体显示在其他窗口上方");
            ToggleRow("自行移动",()=>pet.AutoMoveEnabled,pet.SetAutoMove,"空闲时，异想体会在桌面自行移动");
            ToggleRow("开机启动",pet.StartupEnabled,pet.SetStartup,"登录 Windows 后自动启动异想体桌宠");
            var sizes=new StackPanel { Orientation=Orientation.Horizontal };
            foreach(string size in new[]{"小","中","大"})
            {
                int i=sizes.Children.Count;
                var button=Button(size,delegate {
                    pet.SetPetSize(i); MarkSize(sizes); ShowNotice(pet.SettingsNotice);
                });
                button.Margin=new Thickness(3,0,0,0);
                System.Windows.Automation.AutomationProperties.SetName(button,"桌宠大小 · "+size);
                sizes.Children.Add(button);
            }
            MarkSize(sizes); Row("桌宠大小",sizes); body.Children.Add(settingsNotice);
            Divider();
            body.Children.Add(Button("退出桌宠",delegate { Close(); pet.Close(); }));
        }
        void MarkSize(StackPanel sizes)
        {
            for(int i=0;i<sizes.Children.Count;i++)
            {
                var b=(Button)sizes.Children[i];
                if(i==pet.PetSize) { b.Background=Ivory; b.Foreground=Ink; }
                else { b.ClearValue(BackgroundProperty); b.ClearValue(ForegroundProperty); }
            }
        }

        static TextBox TimeField(int value,string name,int digits)
        {
            var field=new TextBox {Text=value.ToString("00"),Width=62,MaxLength=digits,
                FontSize=22,FontFamily=new FontFamily("Consolas"),Foreground=Paper,Background=Ink,
                BorderBrush=Line,CaretBrush=Ivory,Padding=new Thickness(2,4,2,4),TextAlignment=TextAlignment.Center};
            System.Windows.Automation.AutomationProperties.SetName(field,name);
            return field;
        }
        internal void RefreshFocus(int seconds)
        {
            if(countdown==null) return;
            if(!pet.FocusRunning) { ShowInsight(); return; }
            countdown.Text=string.Format("{0:00}:{1:00}",seconds/60,seconds%60);
        }
        internal static Border MoodIcon(MoodGrade grade)
        {
            string face=grade==MoodGrade.Good?"Feeling_Good":grade==MoodGrade.Fair?"Feeling_Norm":"Feeling_Bad";
            Brush color=BrushOf(grade==MoodGrade.Good?"#53CC65":grade==MoodGrade.Fair?"#FFB52F":"#ED5960");
            var icon=new Border {Width=32,Height=32,CornerRadius=new CornerRadius(16),BorderBrush=color,
                BorderThickness=new Thickness(1),Background=Ink,Padding=new Thickness(3),
                Child=new Border {Background=color,OpacityMask=new ImageBrush(QueenRig.LoadImage(face+".png"))}};
            System.Windows.Automation.AutomationProperties.SetName(icon,grade==MoodGrade.Good?"心情优":grade==MoodGrade.Fair?"心情良":"心情差");
            return icon;
        }
        Border MoodMeter()
        {
            var icon=MoodIcon(pet.Mood);
            icon.Margin=new Thickness(0,0,0,6);
            var column=new StackPanel();
            column.Children.Add(icon);
            var cells=new UniformGrid {Rows=QueenRig.MoodCapacity,Columns=1,HorizontalAlignment=HorizontalAlignment.Center};
            var positive=QueenRig.LoadImage("pe-box.png");
            var negative=QueenRig.LoadImage("ne-box.png");
            for(int level=QueenRig.MoodCapacity;level>=1;level--)
                cells.Children.Add(new Image {Source=level<=pet.MoodBoxes?positive:negative,Width=18,Height=14,
                    Margin=new Thickness(0,.25,0,.25)});
            column.Children.Add(cells);
            var meter=new Border {Style=(Style)FindResource("MoodReadout"),Child=column};
            System.Windows.Automation.AutomationProperties.SetName(meter,"心情 PE-BOX "+pet.MoodBoxes+" / "+QueenRig.MoodCapacity+
                "，绿灯 "+pet.MoodBoxes+"，红灯 "+(QueenRig.MoodCapacity-pet.MoodBoxes));
            return meter;
        }
        void ShowInsight()
        {
            Header("洞察 · 观测计时",Ivory,true);
            var layout=new DockPanel();
            var meter=new Decorator();
            DockPanel.SetDock(meter,Dock.Left); layout.Children.Add(meter);
            var column=new StackPanel {VerticalAlignment=VerticalAlignment.Center};
            var timer=new StackPanel();
            column.Children.Add(timer); layout.Children.Add(column); body.Children.Add(layout);
            column.Children.Add(new Border {Height=1,Background=Line,Margin=new Thickness(0,14,0,10)});
            column.Children.Add(Label("以爱与憎之名",15,Ivory));
            var balance=Label("",12,Paper); balance.Margin=new Thickness(0,4,0,8);
            column.Children.Add(balance);
            var message=Label("",12,Red); message.Visibility=Visibility.Collapsed; message.TextWrapping=TextWrapping.Wrap;
            var extract=Button("提取E.G.O",delegate {
                string failure=pet.ExtractEgo();
                message.Text=failure??"";
                message.Visibility=failure==null?Visibility.Collapsed:Visibility.Visible;
            });
            column.Children.Add(extract); column.Children.Add(message);
            refreshMood=delegate {
                meter.Child=MoodMeter();
                balance.Text=pet.EgoUnlocked?"PE-BOX　可用 "+pet.AvailablePeBoxes+" · 累计 "+pet.EarnedPeBoxes:
                    "PE-BOX　"+pet.AvailablePeBoxes+" / "+PetWindow.EgoCost;
                extract.IsEnabled=pet.CanExtractEgo;
                extract.Opacity=extract.IsEnabled?1:.55;
                extract.Content=pet.EgoOnDesktop?"已取出":"提取E.G.O";
            };
            RefreshMood();
            var hint=Label("计时结束后，憎恶女王会创造一颗星星",12,Paper);
            hint.TextWrapping=TextWrapping.Wrap; timer.Children.Add(hint);
            if(pet.FocusRunning)
            {
                countdown=Label("",40,Ivory); countdown.FontFamily=new FontFamily("Consolas");
                countdown.Margin=new Thickness(0,12,0,14); timer.Children.Add(countdown);
                timer.Children.Add(Button("取消本次洞察",delegate { pet.CancelFocus(); ShowInsight(); }));
                RefreshFocus(pet.FocusSecondsLeft); return;
            }
            var inputs=new StackPanel { Orientation=Orientation.Horizontal,Margin=new Thickness(0,14,0,8) };
            var minutes=TimeField(pet.FocusDurationSeconds/60,"分钟",3);
            var seconds=TimeField(pet.FocusDurationSeconds%60,"秒",2);
            inputs.Children.Add(minutes); inputs.Children.Add(Label("  分     ",13,Ivory));
            inputs.Children.Add(seconds); inputs.Children.Add(Label("  秒",13,Ivory)); timer.Children.Add(inputs);
            var presets=new UniformGrid { Columns=3, Margin=new Thickness(-2,0,-2,10) };
            foreach(int n in new[]{5,15,25})
            {
                int m=n; var button=Button(m+" 分钟",delegate { minutes.Text=m.ToString("00"); seconds.Text="00"; });
                button.Margin=new Thickness(2); presets.Children.Add(button);
            }
            timer.Children.Add(presets);
            var error=Label("请输入 0–999 分、0–59 秒，总时长至少 1 秒。",12,Red);
            error.TextWrapping=TextWrapping.Wrap;
            error.Visibility=Visibility.Collapsed; error.Margin=new Thickness(0,0,0,8); timer.Children.Add(error);
            var start=Button("开始洞察",delegate {
                int m,s;
                if(!int.TryParse(minutes.Text,NumberStyles.None,CultureInfo.InvariantCulture,out m) || m>999 ||
                   !int.TryParse(seconds.Text,NumberStyles.None,CultureInfo.InvariantCulture,out s) || s>59 || m+s==0)
                {
                    error.Visibility=Visibility.Visible; return;
                }
                pet.StartFocus(60*m+s); ShowInsight();
            });
            minutes.TextChanged+=delegate { error.Visibility=Visibility.Collapsed; };
            seconds.TextChanged+=delegate { error.Visibility=Visibility.Collapsed; };
            start.IsDefault=true; start.Background=Ivory; start.Foreground=Ink; timer.Children.Add(start);
        }
        void Divider()
        {
            body.Children.Add(new Border { Height=1, Background=Line, Margin=new Thickness(0,12,0,12) });
        }
    }
}

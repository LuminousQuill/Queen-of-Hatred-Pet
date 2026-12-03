using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace MagicGirlLove
{
    sealed partial class PetWindow
    {
        readonly Queue<int> moodNotices=new Queue<int>();
        CastLightWindow moodNoticeWindow;
        Border moodNoticeCard;
        double moodNoticeStart;

        void UpdateMoodNotice(double now)
        {
            const double duration=1.55;
            bool active=moodNoticeWindow!=null && moodNoticeWindow.IsVisible;
            if(!active || now-moodNoticeStart>=duration)
            {
                if(moodNotices.Count==0)
                {
                    if(active) moodNoticeWindow.Hide();
                    return;
                }
                if(moodNoticeWindow==null)
                {
                    moodNoticeCard=new Border {CornerRadius=new CornerRadius(17),BorderThickness=new Thickness(1),
                        Background=new SolidColorBrush(Color.FromArgb(238,38,32,48)),Padding=new Thickness(4,1,7,1)};
                    moodNoticeWindow=new CastLightWindow(this,new Viewbox {Child=moodNoticeCard}) {Title="心情变化"};
                }
                int delta=moodNotices.Dequeue();
                Brush tint=delta>0?Brushes.PaleGreen:Brushes.LightCoral;
                var row=new StackPanel {Orientation=Orientation.Horizontal};
                var face=ControlWindow.MoodIcon(delta>0?MoodGrade.Good:MoodGrade.Poor);
                face.Width=face.Height=24; face.Padding=new Thickness(2);
                row.Children.Add(face);
                row.Children.Add(new TextBlock {Text=delta.ToString("+0;-0",CultureInfo.InvariantCulture),
                    FontSize=18,FontWeight=FontWeights.Bold,Foreground=tint,VerticalAlignment=VerticalAlignment.Center,
                    Margin=new Thickness(4,0,0,1)});
                moodNoticeCard.BorderBrush=tint; moodNoticeCard.Child=row;
                moodNoticeStart=now;
            }
            double age=now-moodNoticeStart;
            var crown=motion.Position+(Vector)art.SpeechEdge(new Vector(0,-1))*PetScale;
            var work=ScreenRect(ScreenAt(crown).WorkingArea);
            double w=70*PetScale,h=31*PetScale;
            double x=Limit(crown.X-w/2,work.Left,work.Right-w);
            double y=Limit(crown.Y-h-(5+7*EaseMood(age/.46))*PetScale,work.Top,work.Bottom-h);
            moodNoticeCard.Opacity=Math.Min(1,Math.Max(0,(duration-age)/.32));
            moodNoticeWindow.Place(new Rect(x,y,w,h));
        }
    }
}

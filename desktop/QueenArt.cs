using System;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MagicGirlLove
{
    sealed partial class QueenArt : FrameworkElement
    {
        // The mirrored strike extends past the idle rig's local X origin.
        // Leave transparent space below the standing sole for the seal's front arc.
        internal const double LeftGutter=40, RigWidth=425, CanvasWidth=RigWidth+LeftGutter, CanvasHeight=358;
        static readonly TranslateTransform gutterOffset=new TranslateTransform(LeftGutter,0);
        static readonly RectangleGeometry wingInterior=new RectangleGeometry(new Rect(0,0,RigWidth,CanvasHeight));
        internal readonly QueenRig Rig=new QueenRig();
        WriteableBitmap bitmap;
        bool trackPaintBounds;
        Rect paintBounds, previousPaintBounds;
        int[] pixels;
        int[] dissolveSource;
        int[] shotForeground;
        string previousClip;
        QueenRig.Texture previousPose;
        QueenRig.Skin idleLids;
        double previousTime;
        const double CastPoseDissolve=.24, RestPoseDissolve=.48;
        double dissolveDuration;
        double dissolveStart=double.NegativeInfinity;
        int width,height;
        double scale,lift;
        internal double TravelDirection=1;
        QueenFace face;
        internal int FaceVersion { get; private set; }
        internal bool FaceActive { get { return face!=null && face.Active && !face.Posing; } }
        internal void PlayFace(FaceMood mood,double now)
        {
            if(face==null) face=new QueenFace(Rig);
            FaceVersion++;
            face.Play(mood,now);
        }
        internal void UpdateFace(double now)
        {
            if(Rig.IsTouchReaction || Rig.IsMoodPerformance || Rig.Clip==LoveShot.Clip || Rig.Clip==ArcanaRhythm.Clip || Rig.Clip=="HeartDance" || Rig.Clip==LoveHateCast.Clip ||
                (face!=null && face.Posing && SpontaneousActions.CategoryOf(Rig.Clip)!=null)) return;
            bool lowDrag=Rig.Mood==MoodGrade.Poor && (Rig.Clip=="Drag" || Rig.Clip=="Land");
            if(lowDrag || Rig.LowRestPose)
            {
                if(face==null) face=new QueenFace(Rig);
                if(!lowDrag && face.Active && !face.Posing)
                {
                    face.Update(now,false);
                    if(face.Active) return;
                }
                face.RestLow(now);
                return;
            }
            bool running=Rig.IsRunStudy || (Rig.Clip=="FollowWandGround" && (!Rig.PursuitStridePhase.HasValue || Rig.PursuitPace>.06));
            if(running && face==null) face=new QueenFace(Rig);
            if(face!=null) face.Update(now,running);
        }
        double effectRange=1;
        internal double EffectRange
        {
            get { return effectRange; }
            set { effectRange=Math.Max(0,Math.Min(2,value)); InvalidateVisual(); }
        }

        internal void Frame(double t,double heldLift,double follow)
        {
            lift=heldLift;
            PrepareBitmap();
            DrawNormalFrame(t,follow);
        }
        void PrepareBitmap()
        {
            var dpi=VisualTreeHelper.GetDpi(this);
            scale=Math.Min(2.5,dpi.DpiScaleX);
            int w=(int)Math.Ceiling(CanvasWidth*scale),h=(int)Math.Ceiling(CanvasHeight*scale);
            if(bitmap==null || width!=w || height!=h)
            {
                width=w; height=h; pixels=new int[w*h];
                bitmap=new WriteableBitmap(w,h,96*scale,96*scale,PixelFormats.Pbgra32,null);
                dissolveSource=null; previousClip=null; previousPose=null;
                dissolveStart=double.NegativeInfinity;
            }
        }
        void DrawNormalFrame(double t,double follow)
        {
            // Close the outgoing idle drawing too: it remains visible under the incoming bow.
            if(Rig.Clip=="SkirtSalute" && previousClip=="Idle" && idleLids!=null && t<RestPoseDissolve)
                DrawProjectedMesh(idleLids,idleLids.Posed);
            Rig.Pose(t,follow,TravelDirection);
            t=Rig.DrawingTime;
            var layers=Rig.CurrentSkins;
            bool steadyPose=previousClip==Rig.Clip && (Rig.Clip=="Idle" || Rig.Clip=="Hover" || Rig.Clip==QueenRig.InsightCharge);
            bool entrance=Rig.Clip=="HeartDance";
            bool rhythm=Rig.Clip==ArcanaRhythm.Clip;
            bool shot=LoveShot.UsesSwing(Rig.Clip);
            var pose=Rig.IsTouchReaction?layers[layers.Count-1].Art:shot || rhythm || entrance || Rig.IsInsightPose || Rig.IsPaintedGesture || Rig.IsMoodPainting || Rig.Clip==LoveHateCast.Clip?layers[0].Art:null;
            bool restart=(rhythm || entrance) && previousClip==Rig.Clip && t<previousTime;
            if(previousClip!=Rig.Clip) shotEntryOpacity=ShotOpacity;
            bool releaseKiss=Rig.Clip==QueenRig.KissTap && t>=QueenRig.KissLeavesHand &&
                (previousClip!=Rig.Clip || previousTime<QueenRig.KissLeavesHand || t<previousTime);
            previousTime=t;
            if(pose!=previousPose || previousClip!=Rig.Clip || restart)
            {
                dissolveStart=double.NegativeInfinity;
                bool returning=previousPose!=null && (Rig.Clip=="Idle" || Rig.Clip=="Hover");
                bool leavingShot=LoveShot.UsesSwing(previousClip) && !shot;
                bool gradeChange=Rig.IsMoodTransition || previousClip=="MoodFalter" || previousClip=="MoodRecover";
                if(previousClip!=null && (pose!=null || returning || leavingShot || gradeChange))
                {
                    double start=shot?(t<LoveShot.PoseChange?0:LoveShot.PoseChange):
                        Rig.IsTouchReaction || Rig.IsMoodPainting || Rig.IsInsightPose || gradeChange?t:returning || leavingShot || Rig.IsPaintedGesture?0:rhythm?Rig.Rhythm.PoseStart(t):entrance?Rig.EntranceStart:Rig.LoveHate.PoseStart;
                    bool fromRest=previousClip=="Idle" || previousClip=="Hover";
                    dissolveDuration=fromRest || returning?RestPoseDissolve:CastPoseDissolve;
                    if(Rig.IsTouchReaction) dissolveDuration=previousClip==Rig.Clip?.13:.22;
                    if(Rig.IsMagicRefusal || previousClip==QueenRig.SadRefusalClip || previousClip==QueenRig.ShrugRefusalClip)
                        dissolveDuration=.26;
                    if(shot) dissolveDuration=LoveShot.UsesSwing(previousClip)?.105:.25;
                    if(leavingShot && !returning) dissolveDuration=.14;
                    if(Rig.Clip==LoveHateCast.Clip && !fromRest) dissolveDuration=.36;
                    // Interrupting a different illustration cannot contribute its open eyes to the bow.
                    bool closedEntry=Rig.Clip!="SkirtSalute" || previousClip=="Idle";
                    if(closedEntry && t>=start && t<start+dissolveDuration)
                    {
                        // On a rapid advance the last displayed composite is the outgoing pose.
                        var spare=dissolveSource;
                        dissolveSource=pixels;
                        pixels=spare??new int[pixels.Length];
                        dissolveStart=start;
                    }
                }
                previousClip=Rig.Clip; previousPose=pose;
            }
            Array.Clear(pixels,0,pixels.Length);
            trackPaintBounds=steadyPose && double.IsNegativeInfinity(dissolveStart);
            paintBounds=Rect.Empty;
            if(Rig.IsTouchReaction)
            {
                if(face==null) face=new QueenFace(Rig);
                face.TouchReaction(Rig.Clip,t);
            }
            else if(Rig.IsMoodMagicReady)
            {
                if(face==null) face=new QueenFace(Rig);
                face.MoodMagicReady(Rig.Mood==MoodGrade.Poor);
            }
            else if(Rig.IsMoodTransition)
            {
                if(face==null) face=new QueenFace(Rig);
                face.MoodTransition(Rig.Clip,t);
            }
            string feeling=Rig.IsPaintedGesture?null:SpontaneousActions.CategoryOf(Rig.Clip);
            if(feeling!=null && (feeling=="失落" || face==null || !face.Active || face.Posing))
            {
                if(face==null) face=new QueenFace(Rig);
                face.Spontaneous(feeling,Rig.Clip,t,Rig.Duration);
            }
            int[] shotBack=null;
            foreach(var skin in layers)
            {
                if(releaseKiss && skin.Name=="touch-release")
                {
                    // Read the painted fingertip on the posed quad before DrawMesh converts it to pixels.
                    var tip=skin.Posed[0]+(skin.Posed[1]-skin.Posed[0])*(155.0/skin.Art.Width)
                        +(skin.Posed[2]-skin.Posed[0])*(41.0/skin.Art.Height);
                    kissOrigin=new Point(LeftGutter+Rig.Root.X+tip.X*Rig.RootScale.X,Rig.Root.Y+tip.Y*Rig.RootScale.Y);
                }
                if(skin.Name=="blink" && Rig.Clip=="Idle")
                {
                    idleLids=skin;
                    for(int i=0;i<skin.Posed.Length;i++) skin.Posed[i]=Pixel(skin.Posed[i]);
                    if(Rig.Blink && (face==null || !face.Active)) DrawProjectedMesh(skin,skin.Posed);
                    continue;
                }
                if(face!=null && face.Active && (skin.Name=="blink" || skin.Name=="smile")) continue;
                if((skin.Name=="blink" && !Rig.Blink) || (skin.Name=="smile" && !Rig.Smile)) continue;
                if(shot && skin.Name.EndsWith("-support",StringComparison.Ordinal))
                {
                    // Hair and palm are behind the staff. Fingers, thumb,
                    // cheek and temple curls cover the animated staff.
                    shotBack=pixels;
                    if(shotForeground==null || shotForeground.Length!=pixels.Length) shotForeground=new int[pixels.Length];
                    pixels=shotForeground;Array.Clear(pixels,0,pixels.Length);
                }
                DrawMesh(skin,skin.Posed);
                if(Rig.Clip==QueenRig.InsightCharge && Rig.Mood==MoodGrade.Poor)
                    DrawDowncastExpression(skin);
            }
            if(shot)
            {
                pixels=shotBack;
                for(int i=0;i<pixels.Length;i++) BlendPixel(i,(uint)shotForeground[i]);
            }
            if(t<dissolveStart+dissolveDuration && t>=dissolveStart)
            {
                double u=(t-dissolveStart)/dissolveDuration;
                uint weight=(uint)Math.Round(256*u*u*(3-2*u));
                for(int i=0;i<pixels.Length;i++) pixels[i]=(int)Mix((uint)dissolveSource[i],(uint)pixels[i],weight);
            }
            else dissolveStart=double.NegativeInfinity;
            UpdateHeldWand(shot,t);
            if(trackPaintBounds)
            {
                // Include the previous silhouette so that moving hair and limbs leave no trail.
                var dirty=Rect.Union(previousPaintBounds,paintBounds);
                dirty.Intersect(new Rect(0,0,width,height));
                if(!dirty.IsEmpty && dirty.Width>0 && dirty.Height>0)
                {
                    int x=(int)Math.Floor(dirty.Left),y=(int)Math.Floor(dirty.Top);
                    var area=new Int32Rect(x,y,(int)Math.Ceiling(dirty.Right)-x,(int)Math.Ceiling(dirty.Bottom)-y);
                    bitmap.WritePixels(area,pixels,width*4,x,y);
                }
                previousPaintBounds=paintBounds;
                trackPaintBounds=false;
            }
            else
            {
                previousPaintBounds=new Rect(0,0,width,height);
                bitmap.WritePixels(new Int32Rect(0,0,width,height),pixels,width*4,0);
            }
            InvalidateVisual();
        }

        void DrawMesh(QueenRig.Skin skin,Point[] points)
        {
            for(int i=0;i<points.Length;i++) points[i]=Pixel(points[i]);
            DrawProjectedMesh(skin,points);
        }
        void DrawProjectedMesh(QueenRig.Skin skin,Point[] points)
        {
            if(trackPaintBounds) foreach(var p in points) paintBounds.Union(p);
            for(int i=0;i<skin.Triangles.Length;i+=3)
            {
                int a=skin.Triangles[i],b=skin.Triangles[i+1],c=skin.Triangles[i+2];
                Triangle(points[a],points[b],points[c],skin.UV[a],skin.UV[b],skin.UV[c],skin.Art);
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void BlendPixel(int index,uint source)
        {
            uint alpha=source>>24;
            if(alpha==255) pixels[index]=(int)source;
            else if(alpha>0)
            {
                uint dst=(uint)pixels[index],inv=256-alpha;
                uint rb=(((dst&0xff00ff)*inv)>>8)&0xff00ff;
                uint ag=((((dst>>8)&0xff00ff)*inv)&0xff00ff00);
                pixels[index]=unchecked((int)(source+rb+ag));
            }
        }

        Point Pixel(Point p)
        {
            return new Point((LeftGutter+Rig.Root.X+p.X*Rig.RootScale.X)*scale,(Rig.Root.Y+p.Y*Rig.RootScale.Y-lift)*scale);
        }
        internal Point SpeechEdge(Vector ray)
        {
            var seed=Rig.SpeechHead-new Vector(0,lift);
            if(pixels==null) return seed;
            ray.Normalize();
            double x=(seed.X+LeftGutter)*scale,y=seed.Y*scale;
            int last=-1;
            // Read the composited character, so hair, turns and pose dissolves use the visible silhouette.
            // Above the crown, leave room for the curl that arches over a transparent gap.
            double gap=(ray.Y<-.7?42:2)*scale;
            for(int i=0;i<width+height;i++,x+=ray.X,y+=ray.Y)
            {
                int px=(int)Math.Floor(x),py=(int)Math.Floor(y);
                if(px<0 || px>=width || py<0 || py>=height) break;
                if(((uint)pixels[py*width+px]>>24)>=72) last=i;
                else if(last>=0 && i-last>gap) break;
            }
            return last<0?seed:seed+ray*(last/scale);
        }
        internal bool TrySpeechContact(Rect bounds,Point near,out Point contact)
        {
            contact=near;
            if(pixels==null) return false;
            int left=Math.Max(0,(int)Math.Ceiling((bounds.Left+LeftGutter)*scale-.5));
            int right=Math.Min(width-1,(int)Math.Floor((bounds.Right+LeftGutter)*scale-.5));
            int top=Math.Max(0,(int)Math.Ceiling(bounds.Top*scale-.5));
            int bottom=Math.Min(height-1,(int)Math.Floor(bounds.Bottom*scale-.5));
            double cx=(near.X+LeftGutter)*scale-.5,cy=near.Y*scale-.5,best=double.PositiveInfinity;
            for(int y=top;y<=bottom;y++)
            {
                double dy=y-cy;
                if(dy*dy>=best) continue;
                for(int x=left;x<=right;x++)
                {
                    if(((uint)pixels[y*width+x]>>24)<72) continue;
                    double dx=x-cx,dist=dx*dx+dy*dy;
                    if(dist<best)
                    {
                        best=dist;
                        contact=new Point((x+.5)/scale-LeftGutter,(y+.5)/scale);
                    }
                    if(dx>=0) break;
                }
            }
            return !double.IsPositiveInfinity(best);
        }
        internal int OpacityAt(double x,double y)
        {
            int px=(int)Math.Floor((x+LeftGutter)*scale),py=(int)Math.Floor(y*scale);
            if(px<0 || px>=width || py<0 || py>=height) return 0;
            int i=py*width+px;
            int front=(int)((uint)shotForeground[i]>>24);
            if(previousTime>=.25) return front;
            int composite=(int)((uint)pixels[i]>>24);
            return (int)(composite+(front-composite)*Math.Min(1,previousTime/.25));
        }
        static double EdgeX(Point a,Point b,double y)
        {
            return a.X+(b.X-a.X)*(y-a.Y)/(b.Y-a.Y);
        }
        // Horizontal spans use half-open edges, so adjoining triangles share coverage
        // without multiplying the alpha of translucent outline pixels along a seam.
        void Triangle(Point a,Point b,Point c,Point ta,Point tb,Point tc,QueenRig.Texture tex,uint opacity=256)
        {
            double bx=b.X-a.X,by=b.Y-a.Y,cx=c.X-a.X,cy=c.Y-a.Y,det=bx*cy-by*cx;
            if(Math.Abs(det)<.00001) return;
            double ux=((tb.X-ta.X)*cy-(tc.X-ta.X)*by)/det,uy=(bx*(tc.X-ta.X)-cx*(tb.X-ta.X))/det;
            double vx=((tb.Y-ta.Y)*cy-(tc.Y-ta.Y)*by)/det,vy=(bx*(tc.Y-ta.Y)-cx*(tb.Y-ta.Y))/det;
            Point top=a,mid=b,bot=c,tmp;
            if(top.Y>mid.Y) {tmp=top;top=mid;mid=tmp;}
            if(mid.Y>bot.Y) {tmp=mid;mid=bot;bot=tmp;}
            if(top.Y>mid.Y) {tmp=top;top=mid;mid=tmp;}
            int first=Math.Max(0,(int)Math.Ceiling(top.Y-.5)),end=Math.Min(height,(int)Math.Ceiling(bot.Y-.5));
            for(int y=first;y<end;y++)
            {
                double scan=y+.5;
                double x1=EdgeX(top,bot,scan),x2=scan<mid.Y?EdgeX(top,mid,scan):EdgeX(mid,bot,scan);
                int x=Math.Max(0,(int)Math.Ceiling(Math.Min(x1,x2)-.5)),max=Math.Min(width,(int)Math.Ceiling(Math.Max(x1,x2)-.5));
                double dx=x+.5-a.X,dy=scan-a.Y;
                double u=ta.X+ux*dx+uy*dy-.5,v=ta.Y+vx*dx+vy*dy-.5;
                int i=y*width+x;
                for(;x<max;x++,i++,u+=ux,v+=vx)
                {
                    uint ink=(uint)Sample(tex,u,v);
                    BlendPixel(i,opacity==256?ink:Mix(0,ink,opacity));
                }
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static uint Mix(uint a,uint b,uint n)
        {
            uint m=256-n;
            uint rb=(((a&0xff00ff)*m+(b&0xff00ff)*n)>>8)&0xff00ff;
            uint ag=((((a>>8)&0xff00ff)*m+((b>>8)&0xff00ff)*n)&0xff00ff00);
            return rb|ag;
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static int Sample(QueenRig.Texture tex,double u,double v)
        {
            int stride=tex.Width, right=1, below=stride;
            if(u<0) u=0;
            if(u>=stride-1) { u=stride-1; right=0; }
            if(v<0) v=0;
            if(v>=tex.Height-1) { v=tex.Height-1; below=0; }
            int x=(int)u,y=(int)v,j=y*stride+x;
            var data=tex.Pixels;
            uint a=(uint)data[j],b=(uint)data[j+right],c=(uint)data[j+below],d=(uint)data[j+below+right];
            if(a==b && a==c && a==d) return (int)a;
            uint fx=(uint)((u-x)*256),fy=(uint)((v-y)*256);
            return (int)Mix(Mix(a,b,fx),Mix(c,d,fx),fy);
        }
        protected override void OnRender(DrawingContext dc)
        {
            if(bitmap==null) return;
            if(corrosionPose!=CorrosionPhase.None) {DrawCorrosion(dc);return;}
            if(Rig.Clip==ArcanaRhythm.Clip)
            {
                // The effects window supplies the complementary part of the wings.
                dc.PushTransform(gutterOffset); dc.PushClip(wingInterior);
                RhythmWings.Draw(dc,Rig,previousTime,lift,effectRange);
                dc.Pop(); dc.Pop();
            }
            if(ShotOpacity>0) DrawShotSweep(dc);
            if(Rig.IsMoodMagicReady) DrawMoodMagicCircle(dc);
            var bounds=new Rect(0,0,CanvasWidth,CanvasHeight);
            if(rescueAfterimage!=null) DrawIdleAfterRescue(dc,bounds);else dc.DrawImage(bitmap,bounds);
            if(Rig.Clip==QueenRig.KissTap) DrawKissLight(dc,previousTime);
            if(ShotOpacity>0) DrawHeldWand(dc);
        }
    }
}

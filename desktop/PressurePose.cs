using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        CastSkeleton holdPressure, cryPressure;
        CastSkeleton PressureBody { get {
            if(Clip=="RepressCry") return cryPressure??(cryPressure=new CastSkeleton(true));
            return holdPressure??(holdPressure=new CastSkeleton(false,Wand));
        } }
        internal List<Skin> PressureLayers { get { return PressureBody.Layers; } }
        // For the independent window: projected pet-local DIP, clockwise radians
        // from vertical-up, and the opacity contributed by the held staff.
        internal Point PressureWandCenter { get; private set; }
        internal double PressureWandAngle { get; private set; }
        internal double PressureStaffOpacity { get; private set; }
        static readonly Point pressureGoldGrip=new Point(296,334), pressurePinkGrip=new Point(342,278);
        static readonly Point pressureStaffBind=pressureGoldGrip+(pressurePinkGrip-pressureGoldGrip)*.25;
        static readonly Vector pressureStaffUp=(pressurePinkGrip-pressureGoldGrip)/(pressurePinkGrip-pressureGoldGrip).Length;
        static readonly double[] pressureBlinkStarts={1.18,4.04,7.63,11.88,14.69};
        Vector pressureOffset;
        double pressureScale, pressureAge;

        sealed partial class CastSkeleton
        {
            internal readonly Skin PressureStaff;
            readonly Skin pressureHead,pressureHair;
            readonly Texture pressureEyesOpen,pressureEyesHalf,pressureEyesClosed;
            Texture fadingPressureStaff;
            int pressureAlpha=-1;

            internal CastSkeleton(bool crying,Texture wand=null)
            {
                SetPivots(crying?
                    Points(307,523,313,440,324,335,310,463,264,243,185,485,273,358,354,352,
                        253,386,252,451,286,502,376,373,377,438,350,505,
                        351,526,362,599,502,588,269,529,278,600,105,588):
                    Points(280,359,281,317,282,247,273,371,261,184,229,369,253,265,311,264,
                        218,299,227,355,275,343,344,300,338,352,343,315,
                        294,449,291,547,281,634,245,450,239,548,244,635));
                Sole=crying?new Point(317,630):new Point(267,668);
                string prefix=crying?"pressure-cry-":"pressure-hold-";
                Layers=new List<Skin>();
                using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(prefix+"layout.txt"))
                using(var reader=new StreamReader(stream))
                {
                    string line;
                    while((line=reader.ReadLine())!=null)
                    {
                        string[] entry=line.Split(' ');
                        string name=entry[0];
                        CastJoint owner=name=="drop"?CastJoint.Head:entranceOwners[name];
                        if(!crying && name=="pink-hand")
                        {
                            // Arms stay behind the shaft. Each wristband and
                            // the fingers that curl around it are in front.
                            PressureStaff=new Skin{Name="pressure-hold-staff",Art=wand,Posed=new Point[4],
                                UV=Points(0,0,wand.Width,0,0,wand.Height,wand.Width,wand.Height),
                                Triangles=new[]{0,1,2,1,3,2}};
                            Layers.Add(PressureStaff);
                        }
                        var skin=MeshLayer(prefix+name,int.Parse(entry[1],CultureInfo.InvariantCulture),
                            int.Parse(entry[2],CultureInfo.InvariantCulture),owner,12,EntranceWeights);
                        Layers.Add(skin);
                        if(!crying && name=="hair") pressureHair=skin;
                        if(!crying && name=="head")
                        {
                            pressureHead=skin;
                            pressureEyesOpen=skin.Art;
                            pressureEyesHalf=new Texture(prefix+"head-half.png");
                            pressureEyesClosed=new Texture(prefix+"head-closed.png");
                        }
                    }
                }
            }

            internal Point DeformPressureLayer(Skin skin,int index)
            {
                Weight[] weights=skin.Weights[index];
                Point p=Deform(weights);
                if(skin!=pressureHead && skin!=pressureHair) return p;
                Bone neck=joints[(int)CastJoint.Head];
                const double headScale=.92;
                double scale=headScale;
                if(skin==pressureHair)
                {
                    // Keep the hair seam registered to the crown. Taper the
                    // scale below the neck so the long ends still reach the hem.
                    Weight bind=weights[0];
                    double paperY=joints[bind.Bone].Origin.Y+bind.Offset.Y;
                    scale+=(1-headScale)*Smooth((paperY-neck.Origin.Y)/95);
                }
                return neck.At+(p-neck.At)*scale;
            }

            internal void BlinkPressureHold(double t)
            {
                // The 17-second eye phrase drifts through the 5.6-second body
                // cycle. Restart on an open-eye cel when entering the clip.
                double phase=t%17;
                pressureHead.Art=pressureEyesOpen;
                foreach(double start in pressureBlinkStarts)
                {
                    double age=phase-start;
                    if(age<0 || age>=.186) continue;
                    pressureHead.Art=age>=.048 && age<.112?pressureEyesClosed:pressureEyesHalf;
                    break;
                }
            }

            internal void PressureAlpha(Texture original,double opacity)
            {
                int a=(int)Math.Round(255*opacity);
                if(a==pressureAlpha) return;
                pressureAlpha=a;
                if(a==255) { PressureStaff.Art=original;return; }
                if(fadingPressureStaff==null) fadingPressureStaff=new Texture(original);
                PressureStaff.Art=fadingPressureStaff;
                if(a==0) { Array.Clear(fadingPressureStaff.Pixels,0,original.Pixels.Length);return; }
                for(int i=0;i<original.Pixels.Length;i++)
                {
                    fadingPressureStaff.Pixels[i]=unchecked((int)QueenArt.Mix(0,(uint)original.Pixels[i],(uint)a+1));
                }
            }

            internal void GripPressureStaff(Vector shift,double tilt,double loosen,out Point center,out Vector axis)
            {
                Solve(false);
                Bone spine=joints[(int)CastJoint.Spine];
                center=spine.At+TurnPressureVector(pressureStaffBind-spine.Origin+shift,spine.Angle);
                double angle=spine.Angle+tilt*Rad;
                axis=TurnPressureVector(pressureStaffUp,angle);
                // Rotate the wrist around its contact point, leaving a little
                // give in the palm while the shaft turns through the grip.
                GripPressureHand(CastJoint.PinkArm,pressurePinkGrip,center,angle,spine.Angle+.65*tilt*Rad);
                // The gold hand eases down the shaft and rolls at the grip
                // while the pink hand carries its full weight.
                GripPressureHand(CastJoint.GoldArm,pressureGoldGrip-pressureStaffUp*(10*loosen),
                    center,angle,angle-6*loosen*Rad);
                Solve(false);
            }

            void GripPressureHand(CastJoint arm,Point grip,Point center,double angle,double palmAngle)
            {
                Point restGrip=arm==CastJoint.PinkArm?pressurePinkGrip:pressureGoldGrip;
                Point contact=center+TurnPressureVector(grip-pressureStaffBind,angle);
                Vector wristOffset=joints[(int)arm+2].Origin-restGrip;
                ReachWrist(arm,contact+TurnPressureVector(wristOffset,palmAngle),palmAngle);
            }

            static Vector TurnPressureVector(Vector offset,double angle)
            {
                double cos=Math.Cos(angle),sin=Math.Sin(angle);
                return new Vector(cos*offset.X-sin*offset.Y,sin*offset.X+cos*offset.Y);
            }

            internal void ClosePressureArms()
            {
                Solve(false);
                HoldContact(CastJoint.GoldArm,CastJoint.Skirt);
                HoldContact(CastJoint.PinkArm,CastJoint.Skirt);
                Solve(false);
            }

            internal void PlantFoldedLeg(CastJoint hip,Vector travel)
            {
                // Keep the tucked legs planted by sliding the hidden hip seams
                // under the skirt as the seat takes weight.
                var b=joints[(int)hip];
                b.Rest=(Point)(b.Origin-joints[b.Parent].Origin-travel);
            }
        }

        internal void PosePressure(double t)
        {
            var body=PressureBody;
            bool cry=Clip=="RepressCry";
            pressureAge=t;
            pressureScale=cry?.328:.445;
            Vector movement=new Vector();
            if(cry)
            {
                double seat=1-Smooth(t/.90), impact=Gesture(t,.43,.79,.85,1.36);
                double loop=Math.Max(0,t-1.36)%6.8;
                double inhale=Gesture(loop,.35,.82,.91,1.32)+.72*Gesture(loop,1.36,1.71,1.79,2.35);
                double sigh=Gesture(loop,2.34,3.55,3.84,5.94);
                // Translate the pelvis down into the seat. Both shoes solve back
                // to their original floor contacts even on the impact frames.
                movement=new Vector(1.1*seat,-9*seat+2.8*impact);
                body.PlantFoldedLeg(CastJoint.BackHip,movement);
                body.PlantFoldedLeg(CastJoint.FrontHip,movement);
                body.Tilt(CastJoint.Spine,-2.4*seat+1.3*impact-1.4*inhale+1.2*sigh);
                body.Tilt(CastJoint.Head,-3.2*seat+1.8*impact+1.7*inhale+2.2*sigh);
                body.Tilt(CastJoint.GoldClavicle,-2.3*inhale+1.1*sigh);
                body.Tilt(CastJoint.PinkClavicle,2.7*inhale-1.2*sigh);
                body.Tilt(CastJoint.Hair,-2.2*impact-1.2*inhale+.7*sigh);
                body.Tilt(CastJoint.HairTip,2.8*seat+2.2*impact+1.1*sigh);
                body.Tilt(CastJoint.Skirt,.7*seat-.35*impact);
                PressureStaffOpacity=0;
                body.ClosePressureArms();
                pressureOffset=new Vector(141,333)+(movement-(Vector)body.Sole)*pressureScale;
            }
            else PosePressureHold(body,t);
        }

        void PosePressureHold(CastSkeleton body,double t)
        {
            double gather=1-Smooth(t/.86),cycle=Math.Max(0,t-.86)%5.6;
            double tight=Gesture(cycle,0,.66,1.05,1.68);
            double hesitate=Gesture(cycle,1.47,2.30,2.70,3.48);
            double reclaim=Gesture(cycle,2.72,3.60,4.15,5.15);
            double phase=Tau*(t%5.6)/5.6;
            double breath=Math.Sin(phase),lag=Math.Sin(phase-.55);
            double chest=-2.7*tight+4.8*hesitate-3.3*reclaim+1.1*breath;
            body.Tilt(CastJoint.Spine,chest+2.1*gather);
            body.Tilt(CastJoint.Head,1.8*tight-2.5*hesitate+3*reclaim-.58*chest);
            body.Tilt(CastJoint.PinkClavicle,.65*tight+1.2*hesitate-.30*reclaim+.38*lag);
            body.Tilt(CastJoint.GoldClavicle,-2.7*tight+4.2*hesitate-2.8*reclaim-.7*lag);
            double follow=Gesture(cycle,1.66,2.49,2.88,3.67)-.75*Gesture(cycle,2.91,3.80,4.33,5.34);
            body.Tilt(CastJoint.Skirt,1.45*follow+.8*lag);
            body.Tilt(CastJoint.Hair,-1.30*follow+.65*lag);
            body.Tilt(CastJoint.HairTip,2.5*follow-1.7*Math.Sin(phase-1.2));
            double lift=0;
            if(MoodActionInAir)
            {
                lift=12+3.5*breath+1.5*tight-2.7*hesitate+2.4*reclaim;
                body.Chain(CastJoint.BackHip,-9+1.8*lag-3*tight,21-3*breath+4*reclaim,-10+2*hesitate);
                body.Chain(CastJoint.FrontHip,-3-1.6*lag+2*hesitate,10+2.8*breath+3*reclaim,-4);
            }
            else
            {
                body.Chain(CastJoint.BackHip,0,0,0);
                body.Chain(CastJoint.FrontHip,0,0,0);
            }
            // Leave room between the folded elbow and the chest on the
            // return beat while both wrists follow the same held wand.
            var shift=new Vector(4+4*gather+tight+7*hesitate+3*reclaim,
                2+1.2*gather+1.3*tight+3.6*hesitate+1.5*reclaim);
            double tilt=-1.6*gather-1.75*tight+4*hesitate-2.05*reclaim+.5*breath;
            Point center;
            Vector axis;
            body.GripPressureStaff(shift,tilt,hesitate,out center,out axis);
            pressureOffset=new Vector(141,333-lift)-(Vector)body.Sole*pressureScale;
            Point projected=PressurePaper(center);
            Vector projectedAxis=PressurePaper(center+axis)-projected;
            PressureWandCenter=new Point(Root.X+projected.X*RootScale.X,Root.Y+projected.Y*RootScale.Y);
            PressureWandAngle=Math.Atan2(projectedAxis.X*RootScale.X,-projectedAxis.Y*RootScale.Y);
            // Let the independent window finish fading before the held art takes over.
            PressureStaffOpacity=Smooth((t-.28)/.22);
            body.PressureAlpha(Wand,PressureStaffOpacity);
            body.BlinkPressureHold(t);
        }

        Point PressurePaper(Point p)
        {
            Vector v=pressureOffset+(Vector)p*pressureScale;
            var paper=new Point((v.X-Root.X)/RootScale.X,(v.Y-Root.Y)/RootScale.Y);
            return facing==1?paper:ProjectPaper(paper);
        }

        internal void SkinPressure()
        {
            var body=PressureBody;
            var feet=pressureOffset+(Vector)body.Sole*pressureScale;
            SetPaintedSpeechHead(body,feet.X,feet.Y,pressureScale,pressureScale);
            int dropIndex=0;
            foreach(var skin in body.Layers)
            {
                if(skin==body.PressureStaff)
                {
                    SkinPressureStaff(skin);
                    continue;
                }
                bool tear=skin.Name=="pressure-cry-drop";
                Point origin=new Point();
                double size=1,fall=0;
                if(tear)
                {
                    double start=dropIndex++==0?1.96:3.24;
                    double age=pressureAge-start,phase=age<0?0:(age%6.8)/1.22;
                    size=Gesture(phase,0,.20,.72,1);
                    fall=phase<=1?30*phase*phase:0;
                    origin=body.Deform(skin.Weights[0]);
                }
                for(int i=0;i<skin.Posed.Length;i++)
                {
                    Point p=body.DeformPressureLayer(skin,i);
                    if(tear) p=origin+(p-origin)*size+new Vector(0,fall);
                    skin.Posed[i]=PressurePaper(p);
                }
            }
        }

        void SkinPressureStaff(Skin skin)
        {
            // Match the independent WPF window's rotation, native proportions
            // and scale. The projected shaft follows the hands in either facing.
            double scale=WandScale*RootScale.X;
            var up=new Vector(Math.Sin(PressureWandAngle),-Math.Cos(PressureWandAngle));
            var right=new Vector(-up.Y,up.X);
            for(int i=0;i<skin.UV.Length;i++)
            {
                Point uv=skin.UV[i];
                Point p=PressureWandCenter+scale*((uv.X-Wand.Width*.5)*right+(Wand.Height*.5-uv.Y)*up);
                skin.Posed[i]=new Point((p.X-Root.X)/RootScale.X,(p.Y-Root.Y)/RootScale.Y);
            }
        }
    }
}

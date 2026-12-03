using System;
using System.Windows;
using System.Windows.Media;

namespace MagicGirlLove
{
    sealed partial class QueenArt
    {
        internal Point SerpentMuzzle { get { return serpentRig.Muzzle; } }

        void DrawSerpentCastFloor(DrawingContext dc,double age)
        {
            double opacity=Math.Min(1,EffectRange)*Ramp(age/.32)*Ramp((SerpentPetMotion.RayDuration-age)/.68);
            if(opacity<=0) return;
            LoadSerpentSeals();
            Point sole=serpentRig.Sole;
            double radius=159*(.85+.15*Ramp(age/.45)),y=sole.Y-10;
            dc.PushTransform(new TranslateTransform((sole.X-206)*.8,0));
            dc.PushOpacity(opacity);
            dc.PushOpacity(.48);
            dc.DrawEllipse(readyGlow,null,new Point(206,y),radius,radius*.20);
            dc.Pop();
            DrawReturnSeal(dc,starSeal,y,radius,28*age,.20);
            DrawReturnSeal(dc,floorSeal,y,radius*.83,-42*age,.20);
            DrawReturnSeal(dc,flowerSeal,y,radius*.62,55*age,.20);
            dc.Pop();dc.Pop();
        }
    }

    sealed partial class PetWindow
    {
        Point? serpentSealCenter;
        void PlaceSerpentLight()
        {
            double age=art.SerpentMotion.RayAge;
            int facing=art.Rig.FacingTarget;
            // The spell keeps its firing axis as the head recoils behind it.
            if(age<SerpentPetMotion.SealAt) serpentSealCenter=null;
            else if(!serpentSealCenter.HasValue)
                serpentSealCenter=art.SerpentMuzzle+new Vector(54*facing-QueenArt.LeftGutter,12);
            if(!serpentSealCenter.HasValue || art.EffectRange<=0){
                if(castLight.IsVisible) castLight.Hide();
                return;
            }
            var screen=ScreenRect(ScreenAt(motion.Position+Sole*PetScale).Bounds);
            var center=motion.Position+(Vector)serpentSealCenter.Value*PetScale;
            castLight.Light.Sample(null,age,center-new Vector(screen.X,screen.Y),facing,PetScale,art.EffectRange);
            castLight.Place(screen);
        }
    }

    sealed partial class LoveHateLight
    {
        // Shared screen overlay, sampled without a human cast or a rhythm rig.
        void DrawSerpentRay(DrawingContext dc)
        {
            double gate=Ease((time-SerpentPetMotion.SealAt)/.64)
                *Ease((SerpentPetMotion.RayDuration-time)/.64);
            if(gate<=0) return;
            dc.PushTransform(new TranslateTransform(anchor.X,anchor.Y));
            dc.PushTransform(new ScaleTransform(direction*size,size));
            double shot=time-SerpentPetMotion.FireAt;
            // Negative local X is back toward the serpent in either facing.
            double gateX=-10*Ease(shot/.10)*(1-Ease((shot-.12)/.35));
            double swell=Ease((shot+.75)/.75)*(1-Ease(shot/.22));
            Seal(dc,1,gateX,67+5*swell,gate,0);
            double edge=EdgeAlong(direction,0);
            if(time>=SerpentPetMotion.FireAt && time<SerpentPetMotion.RayEnd && edge>gateX){
                dc.PushTransform(new ScaleTransform(1,.51));
                const double fade=.30;
                Beam(dc,gateX,edge,shot,SerpentPetMotion.BeamSeconds-fade,fade,flareWidth:.80);
                dc.Pop();
            }
            dc.Pop();dc.Pop();
        }
    }
}

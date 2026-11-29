using UnityEngine;

namespace FroooFast
{
    /// <summary>Eight small, pooled emitters. No per-frame particle allocation.</summary>
    public sealed class TireSmoke
    {
        readonly ParticleSystem[,] wheels=new ParticleSystem[4,2];
        public float Emitted { get;private set; }
        public TireSmoke(Transform[] cars,Material material){
            for(int i=0;i<4;i++)for(int side=0;side<2;side++){
                var go=new GameObject("Rear tyre smoke");go.transform.SetParent(cars[i],false);go.transform.localPosition=new Vector3(side==0?-.86f:.86f,.18f,1.14f);
                var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=ps.main;main.playOnAwake=false;main.loop=true;main.duration=2;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=144;
                main.startLifetime=new ParticleSystem.MinMaxCurve(.9f,1.45f);main.startSize=new ParticleSystem.MinMaxCurve(.4f,.7f);main.startSpeed=new ParticleSystem.MinMaxCurve(.3f,.9f);main.gravityModifier=-.12f;
                main.startColor=new Color(.81f,.79f,.74f,.9f);var emission=ps.emission;emission.rateOverTime=0;
                var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.12f;
                var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.6f),new Keyframe(1,2.8f)));
                var colour=ps.colorOverLifetime;colour.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(.86f,.84f,.79f),1)},new[]{new GradientAlphaKey(.9f,0),new GradientAlphaKey(.7f,.45f),new GradientAlphaKey(0,1)});colour.color=gradient;
                var renderer=go.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                wheels[i,side]=ps;
            }
        }
        public void Reset(){Emitted=0;foreach(var ps in wheels)ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
        public void Update(Race race,DriveInput player,float dt){
            for(int i=0;i<4;i++){
                Racer r=race.Cars[i];DriveInput input=i==0?player:race.BotInput(r);
                bool strong=input.Throttle>0&&Mathf.Abs(r.Speed)>1&&Mathf.Abs(r.Speed)<18;
                bool boost=input.Boost&&input.Throttle>0&&r.BoostEnergy>1;
                float rate=race.State==RaceState.Racing&&(strong||boost||r.Drifting)?boost?65:r.Drifting?44:32:0;
                for(int side=0;side<2;side++){
                    var ps=wheels[i,side];var emission=ps.emission;emission.rateOverTime=rate;
                    if(race.State==RaceState.Paused){if(ps.isPlaying)ps.Pause();}
                    else if(ps.isPaused||(rate>0&&!ps.isPlaying))ps.Play();
                    else if(rate==0&&ps.isPlaying)ps.Stop(true,ParticleSystemStopBehavior.StopEmitting);
                }
                if(i==0)Emitted+=rate*2*dt;
            }
        }
    }
}

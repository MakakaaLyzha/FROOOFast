using System;
using System.Collections.Generic;

namespace FroooFast
{
    public enum RaceState { Menu, Countdown, Racing, Paused, Finished }
    public struct DriveInput { public float Throttle, Steer; public bool Brake, Drift, Boost; }
    public sealed class Racer
    {
        public string Name;
        public V2 Position;
        public float Yaw, Speed, Steering, Slip, Station, Progress, Side, RoadDistance, Bounce, BoostEnergy=100;
        public float FinishTime=-1, RecoveryCooldown, LastStation;
        public int Gate, Crashes;
        public int Vehicle,ObstacleHits;
        public float DistanceDriven,TopSpeed,DriftSeconds,LapStartTime,HazardCooldown,SurfaceGrip=1;
        public float[] LapTimes=new float[3];
        public bool Player, Drifting, Finished;
        public readonly float[] Color;
        public Racer(string name, bool player,float[] color){Name=name;Player=player;Color=color;}
        public V2 Forward { get { return new V2((float)Math.Sin(Yaw),-(float)Math.Cos(Yaw)); } }
    }
    public sealed class Race
    {
        public const float PlayerSteeringStrength=.70f;
        public const float PlayerSteeringResponse=4.5f;
        public readonly Circuit Track;
        public readonly List<Racer> Cars=new List<Racer>();
        public RaceState State=RaceState.Menu;
        public float Countdown=3.5f,Time, ResultTime, LastBump;
        public string Message="";
        public float MessageTime;
        public Racer Player { get { return Cars[0]; } }
        public Race(int level=0,int vehicle=0){
            Track=new Circuit(level);
            Cars.Add(new Racer("ВЫ",true,new float[]{.96f,.97f,.9f}));
            Cars.Add(new Racer("КОМЕТА",false,new float[]{.96f,.43f,.57f}));
            Cars.Add(new Racer("КАМЫШ",false,new float[]{.33f,.74f,.65f}));
            Cars.Add(new Racer("ШМЕЛЬ",false,new float[]{.98f,.73f,.19f}));
            Cars[0].Vehicle=Math.Max(0,Math.Min(2,vehicle));for(int i=1;i<4;i++)Cars[i].Vehicle=i%3;
            Reset(false);
        }
        public void Reset(bool start){
            Time=0;Countdown=3.5f;ResultTime=0;MessageTime=0;
            for(int i=0;i<Cars.Count;i++){
                Racer r=Cars[i];float s=i==0?-12:i==3?-27:-20;
                float lane=i==1?-2.4f:i==2?2.4f:0;
                r.Position=Track.At(s)+Track.Right(s)*lane;
                r.Yaw=Maths.Heading(Track.Tangent(0));r.Speed=0;r.Steering=0;r.Slip=0;r.BoostEnergy=100;r.Progress=s;
                r.Station=Track.Wrap(s);r.LastStation=r.Station;r.Gate=0;r.Crashes=0;r.Finished=false;r.FinishTime=-1;r.RecoveryCooldown=0;
                r.ObstacleHits=0;r.DistanceDriven=0;r.TopSpeed=0;r.DriftSeconds=0;r.LapStartTime=0;r.LapTimes=new float[3];r.HazardCooldown=0;r.SurfaceGrip=1;
            }
            State=start?RaceState.Countdown:RaceState.Menu;
        }
        public void TogglePause(){if(State==RaceState.Racing)State=RaceState.Paused;else if(State==RaceState.Paused)State=RaceState.Racing;}
        public int Place(Racer who){int rank=1;foreach(Racer r in Cars){if(r==who)continue;if(r.Finished&&(!who.Finished||r.FinishTime<who.FinishTime))rank++;else if(!r.Finished&&!who.Finished&&Score(r)>Score(who))rank++;}return rank;}
        public float Score(Racer r){return Math.Min(r.Progress,r.Gate*Track.Length/8+Track.Length/8);}
        public int Lap(Racer r){return Math.Min(Circuit.Laps,Math.Max(1,(r.Gate-1)/8+1));}
        public DriveInput BotInput(Racer r){
            float look=8+Math.Abs(r.Speed)*.42f;
            float lane=r.Player?0:(r.Name=="КОМЕТА"?-1.7f:r.Name=="КАМЫШ"?1.5f:.2f);
            V2 target=Track.At(r.Station+look)+Track.Right(r.Station+look)*lane;
            float error=Maths.Angle(Maths.Heading(target-r.Position)-r.Yaw);
            float bend=Math.Abs(Maths.Angle(Maths.Heading(Track.Tangent(r.Station+24))-Maths.Heading(Track.Tangent(r.Station))));
            float top=r.Player?32:30+(r.Name=="КОМЕТА"?2:0);
            float desired=top-Maths.Clamp(bend*(r.Player?19:11),0,r.Player?17:9);
            DriveInput input=new DriveInput();input.Steer=Maths.Clamp(-error*(r.Player?3.0f:2.15f),-1,1);input.Throttle=r.Speed<desired?1:0;input.Brake=r.Speed>desired+2;return input;
        }
        public void Recover(Racer r){
            if(r.RecoveryCooldown>0)return;
            float s=Math.Max(0,r.Gate-1)*Track.Length/8+2;
            if(r.Gate==0)s=-12;
            r.Position=Track.At(s)+Track.Right(s)*(r.Player?-1.2f:1.2f);
            r.Yaw=Maths.Heading(Track.Tangent(s));r.Speed=0;r.Slip=0;r.Station=Track.Wrap(s);r.LastStation=r.Station;r.Progress=s;
            r.RecoveryCooldown=2;r.Crashes++;
            if(r.Player){Time+=2;Message="ВОЗВРАТ НА ТРАССУ · +2 СЕК";MessageTime=2;}
        }
        public void Tick(float dt,DriveInput player){
            if(State==RaceState.Countdown){Countdown-=dt;if(Countdown<=0){State=RaceState.Racing;Message="КВА-КВА! ПОЕХАЛИ!";MessageTime=1.5f;}return;}
            if(State!=RaceState.Racing)return;
            Time+=dt;MessageTime=Math.Max(0,MessageTime-dt);LastBump=Math.Max(0,LastBump-dt);
            foreach(Racer r in Cars){if(r.Finished)continue;StepCar(r,r.Player?player:BotInput(r),dt);}
            for(int i=0;i<Cars.Count;i++)for(int j=i+1;j<Cars.Count;j++){
                Racer a=Cars[i],b=Cars[j];if(a.Finished||b.Finished)continue;
                V2 d=a.Position-b.Position;float dist=d.Length;
                if(dist<1.85f&&dist>.001f){V2 n=d/dist;float push=(1.85f-dist)*.5f;a.Position+=n*push;b.Position-=n*push;a.Speed*=.992f;b.Speed*=.992f;if(a.Player||b.Player)LastBump=.2f;}
            }
            if(Player.Finished){ResultTime=Player.FinishTime;State=RaceState.Finished;}
        }
        private void StepCar(Racer r,DriveInput input,float dt){
            r.RecoveryCooldown=Math.Max(0,r.RecoveryCooldown-dt);
            r.HazardCooldown=Math.Max(0,r.HazardCooldown-dt);
            r.Steering=Maths.Smooth(r.Steering,input.Steer,r.Player?PlayerSteeringResponse:8,dt);
            bool off=r.RoadDistance>Circuit.HalfWidth+.5f;
            float max=off?13:r.Vehicle==1?38:r.Vehicle==2?32:34;
            bool boost=input.Boost&&r.BoostEnergy>1&&input.Throttle>0;
            if(boost){max+=10;r.BoostEnergy=Math.Max(0,r.BoostEnergy-28*dt);}else r.BoostEnergy=Math.Min(100,r.BoostEnergy+12*dt);
            float engine=r.Vehicle==1?16:r.Vehicle==2?13:14;
            float accel=input.Throttle*engine*(boost?1.5f:1);
            if(input.Brake)accel=r.Speed>1?-25:-9;
            float drag=(off?1.4f:.25f)*r.Speed+.009f*r.Speed*Math.Abs(r.Speed);
            r.Speed=Maths.Clamp(r.Speed+(accel-drag)*dt,-7,max);
            r.Drifting=input.Drift&&r.Speed>9&&Math.Abs(r.Steering)>.15f;
            float turn=r.Steering*r.Speed/(3.3f+Math.Abs(r.Speed)*(r.Player?.50f:.45f));
            // In this heading convention negative yaw is a right turn in Unity.
            r.Yaw-=turn*dt*(r.Player?PlayerSteeringStrength:1)*(r.Drifting?1.32f:1)*r.SurfaceGrip*(r.Vehicle==2?1.08f:1);
            r.Slip=Maths.Smooth(r.Slip,r.Drifting?r.Steering*.22f:0,r.Drifting?2.8f:5.5f,dt);
            V2 direction=new V2((float)Math.Sin(r.Yaw+r.Slip),-(float)Math.Cos(r.Yaw+r.Slip));
            r.Position+=direction*r.Speed*dt;
            r.DistanceDriven+=Math.Abs(r.Speed)*dt;r.TopSpeed=Math.Max(r.TopSpeed,Math.Abs(r.Speed));if(r.Drifting)r.DriftSeconds+=dt;
            float side,dist;float s=Track.Nearest(r.Position,out side,out dist);r.Side=side;r.RoadDistance=dist;
            float delta=s-r.LastStation;if(delta>Track.Length/2)delta-=Track.Length;if(delta<-Track.Length/2)delta+=Track.Length;
            if(Math.Abs(delta)<12)r.Progress+=delta;
            r.Station=s;r.LastStation=s;
            // Soft physical guardrails. R always restores a last-validated checkpoint.
            if(dist>Circuit.HalfWidth+2){
                r.Position=Track.At(s)+Track.Right(s)*(side>0?Circuit.HalfWidth+1.95f:-Circuit.HalfWidth-1.95f);
                r.Speed*=.96f;r.Slip*=.8f;if(r.Player)LastBump=.12f;
            }
            float expected=r.Gate*Track.Length/8;
            if(r.Progress>=expected&&(r.Position-Track.At(expected)).Length<11&&V2.Dot(r.Forward,Track.Tangent(expected))>.15f){
                r.Gate++;
                if(r.Gate==1)r.LapStartTime=Time;
                if(r.Gate>1&&(r.Gate-1)%8==0){int lap=(r.Gate-1)/8-1;if(lap<3)r.LapTimes[lap]=Time-r.LapStartTime;r.LapStartTime=Time;}
                if(r.Gate>24){r.Finished=true;r.FinishTime=Time;}
                else if(r.Player&&r.Gate>1&&(r.Gate-1)%8==0){Message="КРУГ "+Lap(r)+" / 3";MessageTime=2;}
            }
            if(!r.Player&&Math.Abs(r.Speed)<1&&Time>4)Recover(r);
            r.Bounce=(float)Math.Sin(Time*15+r.Station)*Math.Min(.025f,Math.Abs(r.Speed)*.001f);
        }
        public void Hit(Racer r){
            if(r.Finished||r.HazardCooldown>0||State!=RaceState.Racing)return;
            r.HazardCooldown=2;r.ObstacleHits++;r.Speed*=r.Vehicle==2?.65f:.38f;
            if(r.Player){LastBump=.35f;Message="ОСТОРОЖНО! ПРЕПЯТСТВИЕ";MessageTime=1.6f;}
        }
    }
}

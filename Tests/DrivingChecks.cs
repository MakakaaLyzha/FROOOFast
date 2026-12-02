using System;
using FroooFast;
class DrivingChecks
{
    static int failures;
    static void Check(bool pass,string name){Console.WriteLine((pass?"PASS ":"FAIL ")+name);if(!pass)failures++;}
    static int Main(){
        bool contained=true;
        for(int level=0;level<3;level++){
            var race=new Race(level);var p=race.Player;
            for(int step=0;step<40;step++)for(int heading=0;heading<12;heading++)foreach(int side in new[]{-1,1}){
                float s=race.Track.Length*step/40;p.Position=race.Track.At(s)+race.Track.Right(s)*(side*10);p.Yaw=heading*(float)Math.PI/6;
                race.ConstrainToTrack(p,0);
                contained&=p.RoadDistance+race.CarLateralExtent(p,p.Station)<=Race.GuardrailInnerEdge+.15f;
            }
        }
        Check(contained,"Full vehicle footprint remains inside barriers at all headings on three tracks");
        var wall=new Race();wall.State=RaceState.Racing;var car=wall.Player;car.Position=wall.Track.At(20)+wall.Track.Right(20)*6;car.Station=car.LastStation=20;car.Yaw=Maths.Heading(wall.Track.Right(20));car.Speed=20;float before=car.Progress;
        for(int i=0;i<120*3;i++)wall.Tick(1f/120,new DriveInput{Throttle=1});
        Check(car.Speed>6&&car.Progress>before+10,"Car escapes a broadside wall contact under throttle without reset");
        var hit=new Race(2);hit.State=RaceState.Racing;car=hit.Player;car.Speed=25;V2 obstacle=car.Position-hit.Track.Right(car.Station);
        hit.Hit(car,obstacle,9);Check(car.Speed<15&&car.Knockback.Length>8&&car.ObstacleHits==1&&car.ImpactTime>0,"Mandarin impact slows, pushes and lifts the car");
        hit.Hit(car,obstacle,9);Check(car.ObstacleHits==1,"Contact cooldown prevents repeated impact in one collision");
        car.Speed=25;hit.EnterPothole(car);float after=car.Speed;hit.EnterPothole(car);
        Check(after<18&&car.Speed==after&&car.PotholeHits==1,"Pothole slows once on entry, without repeated multiplicative braking");
        for(int i=0;i<120;i++){car.InPothole=true;hit.Tick(1f/120,new DriveInput{Throttle=1});}
        Check(car.Speed<=14.01f&&car.Speed>1,"Throttle still moves the car through a pothole");
        Console.WriteLine("FAILURES="+failures);return failures==0?0:1;
    }
}

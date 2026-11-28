using System;
using FroooFast;
class VerifyCampaign
{
    static int failures;
    static void Check(bool pass,string name){Console.WriteLine((pass?"PASS ":"FAIL ")+name);if(!pass)failures++;}
    static int Main(){
        var p=new CampaignProgress();Check(!p.BuyCar(1)&&p.coins==0,"No purchase without funds");
        int reward=p.Complete("one",0,1,150);Check(reward==230&&p.unlockedLevel==1&&p.totalRaces==1,"Finish unlocks garden and pays");
        Check(p.Complete("one",0,1,150)==0&&p.coins==230,"No duplicate reward");
        p.Complete("two",1,2,160);Check(p.BuyCar(1)&&p.selectedCar==1&&p.Owns(1),"Earned currency buys sportscar");
        int balance=p.coins;Check(p.BuyCar(1)&&p.coins==balance,"Owned car does not charge again");
        p.coins=-50;p.ownedCars=0;p.selectedCar=2;p.unlockedLevel=50;p.lastLevel=50;p.Normalize();Check(p.coins==0&&p.selectedCar==0&&p.Owns(0)&&p.unlockedLevel==2&&p.lastLevel==2,"Invalid save normalizes safely");
        for(int level=0;level<3;level++)for(int car=0;car<3;car++){
            var r=new Race(level,car);r.Reset(true);
            for(int i=0;i<120*420&&r.State!=RaceState.Finished;i++)r.Tick(1f/120,r.BotInput(r.Player));
            Check(r.State==RaceState.Finished&&r.Player.Gate==25,"Level "+level+" car "+car+" finishes: "+r.ResultTime);
            Check(r.Player.LapTimes[0]>0&&r.Player.LapTimes[1]>0&&r.Player.LapTimes[2]>0&&r.Player.DistanceDriven>r.Track.Length*2.8f,"Lap/distance statistics");
        }
        Console.WriteLine("FAILURES="+failures);return failures==0?0:1;
    }
}

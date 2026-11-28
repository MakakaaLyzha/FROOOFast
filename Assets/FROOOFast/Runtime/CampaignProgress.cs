using System;

namespace FroooFast
{
    [Serializable]
    public sealed class CampaignProgress
    {
        public int version=1;
        public int coins,selectedCar,outfit,unlockedLevel,lastLevel,totalRaces;
        public int ownedCars=1;
        public float[] bestTimes=new float[3];
        public string lastRewardedRun="";
        public static readonly string[] LevelNames={"Болото","Сад","Кухня"};
        public static readonly string[] CarNames={"Городской хэтчбек","Спорткар","Внедорожник"};
        public static readonly string[] OutfitNames={"Гонщик","Механик","Путешественник"};
        public static int Price(int car){return car==1?250:car==2?450:0;}
        public bool Owns(int car){return car>=0&&car<3&&(ownedCars&(1<<car))!=0;}
        public void Normalize(){
            coins=Math.Max(0,Math.Min(1000000000,coins));ownedCars=(ownedCars&7)|1;
            if(!Owns(selectedCar))selectedCar=0;
            outfit=Math.Max(0,Math.Min(2,outfit));unlockedLevel=Math.Max(0,Math.Min(2,unlockedLevel));
            lastLevel=Math.Max(0,Math.Min(unlockedLevel,lastLevel));totalRaces=Math.Max(0,totalRaces);
            if(bestTimes==null||bestTimes.Length!=3)bestTimes=new float[3];
            for(int i=0;i<3;i++)if(float.IsNaN(bestTimes[i])||float.IsInfinity(bestTimes[i])||bestTimes[i]<0)bestTimes[i]=0;
        }
        public bool BuyCar(int car){
            if(car<0||car>2)return false;
            if(Owns(car)){selectedCar=car;return true;}
            int price=Price(car);if(coins<price)return false;
            coins-=price;ownedCars|=1<<car;selectedCar=car;return true;
        }
        public int Complete(string runId,int level,int place,float seconds){
            if(string.IsNullOrEmpty(runId)||lastRewardedRun==runId||level<0||level>2||place<1||place>4||seconds<=0||float.IsNaN(seconds)||float.IsInfinity(seconds))return 0;
            int[] podium={120,80,40,20};int reward=100+podium[place-1]+Math.Max(0,Math.Min(60,(int)((180-seconds)/3)));
            coins=(int)Math.Min(1000000000L,(long)coins+reward);lastRewardedRun=runId;totalRaces++;
            if(bestTimes[level]<=0||seconds<bestTimes[level])bestTimes[level]=seconds;
            unlockedLevel=Math.Max(unlockedLevel,Math.Min(2,level+1));lastLevel=Math.Min(2,level+1);
            return reward;
        }
    }
}

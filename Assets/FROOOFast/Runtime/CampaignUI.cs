using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace FroooFast
{
    public sealed partial class SwampRaceGame
    {
        public GameObject[] levelRoots;
        public RaceHazards[] hazards;
        public Transform lobbyRoot;
        public Transform[] lobbyCars,outfitViews,racingFrogs;
        CampaignProgress progress;
        int selectedLevel,previewCar,reward;
        bool outfitTab,campaignTest,lobbyTest;
        string runId,notice="";
        float campaignElapsed;
        int campaignStage;
        string campaignResults="";
        static string ProgressPath {get{return Path.Combine(Path.GetDirectoryName(Application.dataPath),"progress.json");}}
        void LoadProgress(){
            progress=CampaignStorage.Read(ProgressPath);selectedLevel=progress.lastLevel;previewCar=progress.selectedCar;
        }
        void SaveProgress(){
            if(testing)return;
            try{
                CampaignStorage.Write(ProgressPath,progress);
                notice="Изменения сохранены";
            }catch(Exception){notice="Не удалось сохранить. Перенесите папку игры в Документы.";Debug.LogWarning(notice);}
        }
        void SetLocation(bool lobby){
            lobbyRoot.gameObject.SetActive(lobby);
            for(int i=0;i<levelRoots.Length;i++)levelRoots[i].SetActive(!lobby&&i==selectedLevel);
            foreach(Transform car in cars)car.gameObject.SetActive(!lobby);
            RenderSettings.fogStartDistance=lobby?35:100;RenderSettings.fogEndDistance=lobby?100:290;
            RenderSettings.fogColor=selectedLevel==2&&!lobby?new Color(.85f,.78f,.64f):new Color(.70f,.82f,.72f);
        }
        void ShowLobby(){
            race.State=RaceState.Menu;customizing=false;outfitTab=false;choosingTrack=false;previewCar=progress.selectedCar;SetLocation(true);UpdatePreview();MoveLobbyCamera(true);
        }
        void UpdatePreview(){
            for(int i=0;i<lobbyCars.Length;i++)lobbyCars[i].gameObject.SetActive(i==previewCar);
            for(int i=0;i<outfitViews.Length;i++)outfitViews[i].gameObject.SetActive(i==progress.outfit);
        }
        void SelectVisualModels(){
            foreach(var renderer in cars[0].GetChild(0).GetComponentsInChildren<MeshRenderer>(true)){var materials=renderer.sharedMaterials;for(int j=0;j<materials.Length;j++)if(materials[j].name.StartsWith("White hatchback paint")){var paint=new MaterialPropertyBlock();paint.SetColor("_BaseColor",selectedLevel==2?new Color(.97f,.55f,.66f):new Color(.96f,.97f,.94f));renderer.SetPropertyBlock(paint,j);}}
            for(int i=0;i<cars.Length;i++){
                for(int j=0;j<3;j++)cars[i].GetChild(j).gameObject.SetActive(j==race.Cars[i].Vehicle);
                if(racingFrogs!=null&&i<racingFrogs.Length){racingFrogs[i].localPosition=new Vector3(0,race.Cars[i].Vehicle==1?-.65f:0,0);for(int j=0;j<3;j++)racingFrogs[i].GetChild(j).gameObject.SetActive(j==(i==0?progress.outfit:i%3));}
            }
        }
        void MoveLobbyCamera(bool instant){
            Vector3 origin=lobbyRoot.position;
            Vector3 position=origin+(outfitTab?new Vector3(-5.2f,2.3f,3.5f):new Vector3(-5f,3f,8.3f));
            Vector3 target=origin+(outfitTab?new Vector3(-2.7f,1.45f,.1f):new Vector3(-1.3f,1.9f,-2f));
            float t=instant?1:1-Mathf.Exp(-5*Time.unscaledDeltaTime);
            chaseCamera.transform.position=Vector3.Lerp(chaseCamera.transform.position,position,t);chaseCamera.transform.rotation=Quaternion.Slerp(chaseCamera.transform.rotation,Quaternion.LookRotation(target-chaseCamera.transform.position),t);chaseCamera.fieldOfView=Mathf.Lerp(chaseCamera.fieldOfView,outfitTab?38:48,t);
        }
        void LobbyGUI(){ReferenceLobbyGUI();}
        void ResultsGUI(){
            Panel(304,68,672,592,.98f);Center(race.Place(race.Player)==1?"ПОБЕДА!":"ФИНИШ!",87,title,gold);
            Center(CampaignProgress.LevelNames[selectedLevel]+"  ·  МЕСТО "+race.Place(race.Player)+" / 4",146,body,ink);
            Center(Clock(race.ResultTime),181,big,mint);
            Text("НАГРАДА  +"+reward+" МОНЕТ     КОШЕЛЁК  "+progress.coins,337,273,body,gold);
            for(int i=0;i<3;i++)Text("КРУГ "+(i+1)+"   "+Clock(race.Player.LapTimes[i]),337+i*202,322,small,ink);
            Text("Макс. скорость: "+(int)(race.Player.TopSpeed*3.6f)+" км/ч     Дистанция: "+(int)race.Player.DistanceDriven+" м",337,365,body,ink);
            Text("Дрифт: "+race.Player.DriftSeconds.ToString("0.0")+" с     Удары: "+race.Player.ObstacleHits+"     Возвраты: "+race.Player.Crashes,337,405,body,ink);
            Text("Рекорд трассы: "+Clock(progress.bestTimes[selectedLevel]),337,445,body,mint);
            if(Button("ЕЩЁ РАЗ / ENTER",new Rect(337,500,292,52)))StartRace();
            if(Button(selectedLevel<2?"СЛЕДУЮЩАЯ ТРАССА":"В ГАРАЖ",new Rect(650,500,292,52))){if(selectedLevel<2){selectedLevel++;StartRace();}else ShowLobby();}
            if(Button("В ГАРАЖ / ESC",new Rect(337,574,292,48)))ShowLobby();
            if(Button("ВЫЙТИ ИЗ ИГРЫ",new Rect(650,574,292,48)))Application.Quit();
        }
        void CampaignTestStep(){
            campaignElapsed+=Time.unscaledDeltaTime;
            if(reported)return;
            if(race.State==RaceState.Finished){
                bool pass=race.Player.Gate==25&&reward>0&&progress.bestTimes[selectedLevel]>0;
                campaignResults+=CampaignProgress.LevelNames[selectedLevel]+": "+pass+", time="+race.ResultTime+", hits="+race.Player.ObstacleHits+"\n";
                if(!pass)hadError=true;
                if(campaignStage<2){campaignStage++;selectedLevel=campaignStage;StartRace();return;}
                bool bought=progress.BuyCar(1);int balance=progress.coins;bool duplicate=progress.BuyCar(1)&&progress.coins==balance;
                string save=Path.Combine(reportDirectory,"test-profile.json");Directory.CreateDirectory(reportDirectory);CampaignStorage.Write(save,progress);
                var restored=CampaignStorage.Read(save);
                bool saved=restored.selectedCar==1&&restored.Owns(1)&&restored.unlockedLevel==2&&restored.totalRaces==3;
                CampaignStorage.Write(save,restored);File.WriteAllText(save,"broken test save");var backup=CampaignStorage.Read(save);saved&=backup.selectedCar==1&&backup.totalRaces==3;
                campaignResults+="Buy/save/reload="+(bought&&duplicate&&saved)+"\n";hadError|=!bought||!duplicate||!saved;
                progress=restored;progress.outfit=1;ShowLobby();outfitTab=true;customizing=true;reported=true;StartCoroutine(FinishCampaignTest());
            }
            if(campaignElapsed>100){hadError=true;reported=true;StartCoroutine(FinishCampaignTest());}
        }
        IEnumerator FinishCampaignTest(){
            Directory.CreateDirectory(reportDirectory);yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(reportDirectory,"campaign-lobby.png"));yield return null;
            File.WriteAllText(Path.Combine(reportDirectory,"campaign-test.txt"),campaignResults+"Errors="+hadError+"\nPASS="+(!hadError));yield return new WaitForSecondsRealtime(1);Application.Quit(hadError?1:0);
        }
    }
}

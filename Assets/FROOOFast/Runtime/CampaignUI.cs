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
            race.State=RaceState.Menu;previewCar=progress.selectedCar;SetLocation(true);UpdatePreview();MoveLobbyCamera(true);
        }
        void UpdatePreview(){
            for(int i=0;i<lobbyCars.Length;i++)lobbyCars[i].gameObject.SetActive(i==previewCar);
            for(int i=0;i<outfitViews.Length;i++)outfitViews[i].gameObject.SetActive(i==progress.outfit);
        }
        void SelectVisualModels(){
            for(int i=0;i<cars.Length;i++){
                for(int j=0;j<3;j++)cars[i].GetChild(j).gameObject.SetActive(j==race.Cars[i].Vehicle);
                if(racingFrogs!=null&&i<racingFrogs.Length){racingFrogs[i].localPosition=new Vector3(0,race.Cars[i].Vehicle==1?-.65f:0,0);for(int j=0;j<3;j++)racingFrogs[i].GetChild(j).gameObject.SetActive(j==(i==0?progress.outfit:i%3));}
            }
        }
        void MoveLobbyCamera(bool instant){
            Vector3 origin=lobbyRoot.position;
            Vector3 position=origin+(outfitTab?new Vector3(-5.3f,2.6f,-4.1f):new Vector3(-7.8f,4.3f,-10));
            Vector3 target=origin+(outfitTab?new Vector3(-1.65f,1.8f,0):new Vector3(1.2f,1.6f,1));
            float t=instant?1:1-Mathf.Exp(-5*Time.unscaledDeltaTime);
            chaseCamera.transform.position=Vector3.Lerp(chaseCamera.transform.position,position,t);chaseCamera.transform.rotation=Quaternion.Slerp(chaseCamera.transform.rotation,Quaternion.LookRotation(target-chaseCamera.transform.position),t);chaseCamera.fieldOfView=Mathf.Lerp(chaseCamera.fieldOfView,outfitTab?40:56,t);
        }
        void LobbyGUI(){
            Panel(25,24,1230,80,.86f);Text("FROOOFAST",47,32,title,ink);Text("БОЛОТНАЯ МАСТЕРСКАЯ",390,53,body,mint);Text(progress.coins+"  МОНЕТ",1030,49,body,gold);
            Panel(859,125,396,570,.95f);
            if(Button("МАШИНЫ",new Rect(878,143,168,42))){outfitTab=false;}
            if(Button("ОБРАЗ",new Rect(1060,143,176,42))){outfitTab=true;}
            if(!outfitTab){
                Text("ВЫБЕРИ МАШИНУ",880,201,body,gold);
                for(int i=0;i<3;i++){
                    string label=(previewCar==i?"► ":"")+CampaignProgress.CarNames[i]+(progress.Owns(i)?"  ✓":"  · "+CampaignProgress.Price(i));
                    if(Button(label,new Rect(878,244+i*53,358,43))){previewCar=i;UpdatePreview();if(progress.Owns(i)){progress.selectedCar=i;SaveProgress();}}
                }
                string[] specs={"Сбалансированная скорость и разгон","Быстрый разгон и скорость на прямой","Лучше выдерживает удары препятствий"};Text(specs[previewCar],880,406,small,ink);
                if(!progress.Owns(previewCar)){
                    if(Button("КУПИТЬ · "+CampaignProgress.Price(previewCar)+" МОНЕТ",new Rect(878,447,358,43))){if(progress.BuyCar(previewCar)){SaveProgress();UpdatePreview();}else notice="Не хватает монет. Заверши ещё один заезд.";}
                }else Text("ВЫБРАНО ДЛЯ ГОНКИ",880,450,small,mint);
            }else{
                Text("ОБРАЗ ЛЯГУШОНКА",880,201,body,gold);
                for(int i=0;i<3;i++)if(Button((progress.outfit==i?"► ":"")+CampaignProgress.OutfitNames[i],new Rect(878,244+i*58,358,46))){progress.outfit=i;UpdatePreview();SaveProgress();}
                Text("Три стартовых образа доступны бесплатно.\nВыбранный образ виден и в заезде.",880,438,small,ink);
            }
            Text("ТРАССА",880,510,small,gold);
            for(int i=0;i<3;i++){
                bool unlocked=i<=progress.unlockedLevel;GUI.enabled=unlocked;
                if(Button((selectedLevel==i?"► ":"")+CampaignProgress.LevelNames[i]+(unlocked?"":" ×"),new Rect(878+i*121,539,112,42))){selectedLevel=i;progress.lastLevel=i;SaveProgress();}
            }GUI.enabled=true;
            if(Button("СОХРАНИТЬ И ИГРАТЬ / ENTER",new Rect(878,608,358,58)))StartRace();
            Panel(25,542,810,153,.88f);Text("W/S — газ и тормоз   A/D — влево / вправо",44,557,body,ink);Text("SPACE — дрифт · SHIFT — ускорение · R — возврат · ESC — пауза",44,594,small,mint);
            if(Button(SoundLabel,new Rect(44,634,215,39)))SetSound(!soundEnabled,true);
            if(Button("ПРОДОЛЖИТЬ",new Rect(275,634,195,39))){selectedLevel=progress.lastLevel;StartRace();}
            if(Button("С УРОВНЯ 1",new Rect(486,634,175,39))){selectedLevel=0;StartRace();}
            if(Button("ВЫХОД",new Rect(677,634,138,39)))Application.Quit();
            if(notice.Length>0)Text(notice,35,507,small,gold);
        }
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
                progress=restored;outfitTab=true;progress.outfit=1;ShowLobby();reported=true;StartCoroutine(FinishCampaignTest());
            }
            if(campaignElapsed>100){hadError=true;reported=true;StartCoroutine(FinishCampaignTest());}
        }
        IEnumerator FinishCampaignTest(){
            Directory.CreateDirectory(reportDirectory);yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(reportDirectory,"campaign-lobby.png"));yield return null;
            File.WriteAllText(Path.Combine(reportDirectory,"campaign-test.txt"),campaignResults+"Errors="+hadError+"\nPASS="+(!hadError));yield return new WaitForSecondsRealtime(1);Application.Quit(hadError?1:0);
        }
    }
}

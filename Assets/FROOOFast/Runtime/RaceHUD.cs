using UnityEngine;
using System.Collections.Generic;

namespace FroooFast
{
    public sealed partial class SwampRaceGame
    {
        Vector2 mapCentre;
        float mapScale;
        bool customizing,choosingTrack;
        readonly Color charcoal=new Color(.07f,.075f,.07f,.82f);
        readonly Dictionary<int,GUIStyle> numberStyles=new Dictionary<int,GUIStyle>();
        GUIStyle RaceNumber(int size){GUIStyle style;if(!numberStyles.TryGetValue(size,out style)){style=new GUIStyle(title){fontSize=size,fontStyle=FontStyle.BoldAndItalic};numberStyles.Add(size,style);}return style;}
        void PortraitHeader(string label){
            HudGraphics.Pill(new Rect(32,30,250,70),charcoal);HudGraphics.Draw(HudGraphics.Portrait,new Rect(22,19,91,91),Color.white);Text(label,126,43,RaceNumber(32),Color.white);
        }
        void RaceGUI(){
            PortraitHeader("");Text(race.Place(race.Player).ToString(),125,35,RaceNumber(46),gold);Text("/ 4",183,45,RaceNumber(31),Color.white);
            HudGraphics.Pill(new Rect(1080,25,174,51),charcoal);HudGraphics.Draw(HudGraphics.Stopwatch,new Rect(1089,30,38,38),Color.white);Text(Clock(race.Time).Substring(0,5),1140,29,RaceNumber(31),Color.white);
            HudGraphics.Pill(new Rect(1080,86,174,49),charcoal);HudGraphics.Draw(HudGraphics.Flag,new Rect(1091,93,34,34),Color.white);Text(race.Lap(race.Player)+" / 3",1140,87,RaceNumber(31),Color.white);
            DrawMiniMap();
            float speed=Mathf.Abs(race.Player.Speed)*3.6f;GUI.DrawTexture(new Rect(1140,574,112,112),HudGraphics.Gauge(speed));Text(((int)speed).ToString(),1166,601,RaceNumber(34),Color.white);Text("КМ/Ч",1173,646,small,Color.white);
            HudGraphics.Pill(new Rect(398,668,485,13),charcoal);HudGraphics.Pill(new Rect(408,673,463,3),new Color(.8f,.8f,.75f));
            foreach(Racer r in race.Cars){float u=Mathf.Clamp01(r.Progress/(race.Track.Length*3));if(r.Player){Matrix4x4 old=GUI.matrix;GUI.matrix=old*PivotRotation(new Vector2(408+u*463,665),180);HudGraphics.Draw(HudGraphics.Arrow,new Rect(400+u*463,653,16,22),HudGraphics.Lime);GUI.matrix=old;}else HudGraphics.Draw(HudGraphics.Circle,new Rect(405+u*463,669,7,7),new Color(.96f,.38f,.34f));}
            HudGraphics.Draw(HudGraphics.Flag,new Rect(867,662,22,22),Color.white);
            int remaining=Mathf.CeilToInt(Mathf.Max(0,race.Track.Length*3-race.Player.Progress));HudGraphics.Pill(new Rect(589,686,105,25),charcoal);Text(remaining+" м",602,686,emphasizedSmall,Color.white);
            if(race.Time<9)Text("SPACE  дрифт     SHIFT  ускорение     R  возврат     ESC  пауза",379,625,small,Color.white);
            if(race.Player.Drifting){HudGraphics.Pill(new Rect(538,566,205,43),charcoal);Center("ДРИФТ!",572,body,gold);}
        }
        Vector2 MapPoint(V2 p){
            Vector2 offset=new Vector2(p.X-mapCentre.x,p.Z-mapCentre.y)*mapScale;
            return new Vector2(133,578)+Vector2.ClampMagnitude(offset,91);
        }
        static Matrix4x4 PivotRotation(Vector2 pivot,float degrees){return Matrix4x4.Translate(pivot)*Matrix4x4.Rotate(Quaternion.Euler(0,0,degrees))*Matrix4x4.Translate(-pivot);}
        void DrawMiniMap(){
            HudGraphics.Draw(HudGraphics.Circle,new Rect(21,466,224,224),new Color(.86f,.85f,.76f,.9f));HudGraphics.Draw(HudGraphics.Circle,new Rect(25,470,216,216),new Color(.22f,.18f,.14f,.88f));
            GUI.DrawTexture(new Rect(25,470,216,216),mapTexture);
            Vector2 start=MapPoint(race.Track.At(0));HudGraphics.Draw(HudGraphics.Flag,new Rect(start.x-6,start.y-9,13,16),Color.white);
            foreach(Racer r in race.Cars){Vector2 p=MapPoint(r.Position);if(r.Player)continue;HudGraphics.Draw(HudGraphics.Circle,new Rect(p.x-5,p.y-5,10,10),new Color(.18f,.19f,.17f));HudGraphics.Draw(HudGraphics.Circle,new Rect(p.x-3.6f,p.y-3.6f,7.2f,7.2f),r.Name=="КОМЕТА"?new Color(.94f,.2f,.18f):Color.white);}
            Vector2 player=MapPoint(race.Player.Position);Matrix4x4 before=GUI.matrix;GUI.matrix=before*PivotRotation(player,race.Player.Yaw*Mathf.Rad2Deg);HudGraphics.Draw(HudGraphics.Arrow,new Rect(player.x-10,player.y-14,20,27),HudGraphics.Lime);GUI.matrix=before;
        }
        void ReferenceLobbyGUI(){
            PortraitHeader("ГАРАЖ");HudGraphics.Pill(new Rect(1080,27,174,61),charcoal);HudGraphics.Draw(HudGraphics.Circle,new Rect(1090,34,46,46),new Color(1,.72f,.12f));Text("¤",1101,37,RaceNumber(29),new Color(.64f,.35f,.02f));Text(progress.coins.ToString(),1146,37,RaceNumber(32),Color.white);
            if(Button(customizing?"E  ЗАКРЫТЬ":"E  НАСТРОИТЬ",new Rect(488,634,294,60))){customizing=!customizing;if(!customizing)outfitTab=false;}
            if(Button("ТРАССА: "+CampaignProgress.LevelNames[selectedLevel].ToUpper()+"  ›",new Rect(965,568,289,49)))choosingTrack=!choosingTrack;
            if(Button("▶  В ЗАЕЗД / ENTER",new Rect(965,638,289,56)))StartRace();
            if(Button(soundEnabled?"ЗВУК: ВКЛ [M]":"ЗВУК: ВЫКЛ [M]",new Rect(25,643,219,43)))SetSound(!soundEnabled,true);
            if(Button("ВЫХОД",new Rect(265,643,131,43)))Application.Quit();
            if(choosingTrack){Panel(963,343,291,207,.94f);for(int i=0;i<3;i++){GUI.enabled=i<=progress.unlockedLevel;if(Button(CampaignProgress.LevelNames[i]+(i>progress.unlockedLevel?" · закрыто":""),new Rect(980,358+i*58,256,46))){selectedLevel=i;progress.lastLevel=i;SaveProgress();choosingTrack=false;}}GUI.enabled=true;}
            if(customizing){
                Panel(861,119,393,425,.95f);
                if(Button("МАШИНЫ",new Rect(878,138,170,43)))outfitTab=false;
                if(Button("ОБРАЗ",new Rect(1063,138,172,43)))outfitTab=true;
                if(!outfitTab){
                    Text("ВЫБЕРИ МАШИНУ",881,203,body,gold);
                    for(int i=0;i<3;i++)if(Button((previewCar==i?"► ":"")+CampaignProgress.CarNames[i]+(progress.Owns(i)?"  ✓":" · "+CampaignProgress.Price(i)),new Rect(878,242+i*55,357,44))){previewCar=i;UpdatePreview();if(progress.Owns(i)){progress.selectedCar=i;SaveProgress();}}
                    if(!progress.Owns(previewCar)){if(Button("КУПИТЬ · "+CampaignProgress.Price(previewCar)+" МОНЕТ",new Rect(878,422,357,46))){if(progress.BuyCar(previewCar)){SaveProgress();UpdatePreview();}else notice="Не хватает монет — заверши заезд.";}}else Text("ВЫБРАНО ДЛЯ ГОНКИ",884,434,small,HudGraphics.Lime);
                }else{
                    Text("ОБРАЗ ЛЯГУШОНКА",881,203,body,gold);
                    for(int i=0;i<3;i++)if(Button((progress.outfit==i?"► ":"")+CampaignProgress.OutfitNames[i],new Rect(878,242+i*58,357,46))){progress.outfit=i;UpdatePreview();SaveProgress();}
                    Text("Образ сохраняется и виден в заезде",883,445,small,Color.white);
                }
                if(notice.Length>0)Text(notice,882,493,small,gold);
            }
        }
    }
}

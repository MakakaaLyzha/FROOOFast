using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace FroooFast
{
    /// <summary>Presentation/input layer; race rules live in Race, track geometry in Circuit.</summary>
    public sealed class SwampRaceGame : MonoBehaviour
    {
        public Transform[] cars;
        public Camera chaseCamera;
        private Race race;
        private float accumulator,hudScale,best,engineVolume;
        private GUIStyle title,body,big,small;
        private bool stylesReady,recordSaved,testing,completeTest,reported;
        private string reportDirectory;
        private float testElapsed;
        private bool hadError;
        private AudioSource engine,effects;
        private AudioClip beep,finish;
        private int lastCountdown=4;
        private Texture2D mapTexture;
        private readonly Color ink=new Color(.95f,.96f,.87f),gold=new Color(.97f,.8f,.39f),mint=new Color(.78f,.89f,.57f);
        public Race Simulation { get { return race; } }
        void Awake(){
            race=new Race();Application.targetFrameRate=60;QualitySettings.vSyncCount=0;
            PrepareScenePresentation();
            try { float.TryParse(File.ReadAllText(BestPath),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out best); } catch { best=0; }
            string[] args=Environment.GetCommandLineArgs();testing=Array.IndexOf(args,"--race-smoke-test")>=0;completeTest=Array.IndexOf(args,"--race-complete-test")>=0;testing|=completeTest;
            for(int i=0;i+1<args.Length;i++)if(args[i]=="--race-report-dir")reportDirectory=args[i+1];
            if(testing&&string.IsNullOrEmpty(reportDirectory))reportDirectory=Application.persistentDataPath;
            Application.logMessageReceived+=WatchErrors;
            PrepareMap();PrepareAudio();MoveVisuals(true);
            if(testing)StartRace();
            Debug.Log("FROOO_RACE_READY | "+SystemInfo.graphicsDeviceName);
        }
        void PrepareScenePresentation(){
            if(RenderSettings.sun!=null)RenderSettings.sun.intensity=1.15f;
            RenderSettings.ambientLight=new Color(.43f,.50f,.43f);
            // Older baked scene versions gain the same camera protection without regenerating art.
            var world=GameObject.Find("Swamp circuit");
            if(world!=null)foreach(var filter in world.GetComponentsInChildren<MeshFilter>())
                if(filter.GetComponent<MeshCollider>()==null)filter.gameObject.AddComponent<MeshCollider>().sharedMesh=filter.sharedMesh;
            var gate=GameObject.Find("Start and finish gate");
            if(gate!=null){var labels=gate.GetComponentsInChildren<TextMesh>();for(int i=0;i<labels.Length;i++){
                if(i>0){labels[i].gameObject.SetActive(false);continue;}
                labels[i].transform.localPosition=new Vector3(0,5.24f,.09f);labels[i].transform.localRotation=Quaternion.Euler(0,180,0);labels[i].transform.localScale=Vector3.one;labels[i].characterSize=.28f;
            }}
        }
        void StartRace(){race.Reset(true);accumulator=0;recordSaved=false;lastCountdown=4;MoveVisuals(true);}
        void Update(){
            if(Input.GetKeyDown(KeyCode.Return)&&(race.State==RaceState.Menu||race.State==RaceState.Finished||race.State==RaceState.Paused))StartRace();
            if(Input.GetKeyDown(KeyCode.Escape)){
                if(race.State==RaceState.Finished){race.Reset(false);MoveVisuals(true);}else if(race.State==RaceState.Menu)Application.Quit();else if(race.State!=RaceState.Countdown)race.TogglePause();
            }
            if(Input.GetKeyDown(KeyCode.R)&&race.State==RaceState.Racing)race.Recover(race.Player);
            if(Input.GetKeyDown(KeyCode.Q)&&(race.State==RaceState.Paused||race.State==RaceState.Finished))Application.Quit();
            if(Input.GetKeyDown(KeyCode.F11))Screen.fullScreen=!Screen.fullScreen;
            DriveInput input=new DriveInput{
                Throttle=Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0,
                Brake=Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow),
                Steer=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0),
                Drift=Input.GetKey(KeyCode.Space),Boost=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift)};
            accumulator+=Mathf.Min(Time.unscaledDeltaTime,.1f)*(completeTest?25:1);
            while(accumulator>=1f/120){if(testing)input=race.BotInput(race.Player);race.Tick(1f/120,input);accumulator-=1f/120;}
            if(race.State==RaceState.Countdown){int number=Mathf.CeilToInt(race.Countdown);if(number<lastCountdown){lastCountdown=number;effects.PlayOneShot(beep,.4f);}}
            if(race.State==RaceState.Finished&&!recordSaved){recordSaved=true;effects.PlayOneShot(finish,.5f);if(best<=0||race.ResultTime<best){best=race.ResultTime;if(!testing)try{File.WriteAllText(BestPath,best.ToString(System.Globalization.CultureInfo.InvariantCulture));}catch(Exception){Debug.LogWarning("Record could not be saved in this folder; the race remains playable.");}}}
            engineVolume=Mathf.Lerp(engineVolume,race.State==RaceState.Racing?.13f:0,Time.unscaledDeltaTime*5);engine.volume=engineVolume;engine.pitch=.7f+Mathf.Abs(race.Player.Speed)/25;
            MoveVisuals(false);
            if(testing){testElapsed+=Time.unscaledDeltaTime;if(!reported&&((completeTest&&race.State==RaceState.Finished)||(!completeTest&&testElapsed>14)||testElapsed>35)){reported=true;StartCoroutine(WriteTestReport());}}
        }
        void LateUpdate(){
            Racer player=race.Player;V2 f=player.Forward;Vector3 target=new Vector3(player.Position.X,race.Track.Height(player.Station)+.9f,player.Position.Z);
            Vector3 forward=new Vector3(f.X,0,f.Z),right=new Vector3(-f.Z,0,f.X);
            Vector3 desired=target-forward*9.6f+Vector3.up*3.7f+right*1.9f;
            Vector3 cameraPosition=Vector3.Lerp(chaseCamera.transform.position,desired,1-Mathf.Exp(-7*Time.unscaledDeltaTime));
            RaycastHit hit;Vector3 ray=cameraPosition-target;
            if(Physics.SphereCast(target,.35f,ray.normalized,out hit,ray.magnitude,~0,QueryTriggerInteraction.Ignore))cameraPosition=target+ray.normalized*Mathf.Max(1,hit.distance-.3f);
            chaseCamera.transform.position=cameraPosition;
            chaseCamera.transform.rotation=Quaternion.Slerp(chaseCamera.transform.rotation,Quaternion.LookRotation(target+forward*6-chaseCamera.transform.position),1-Mathf.Exp(-9*Time.unscaledDeltaTime));
            chaseCamera.fieldOfView=Mathf.Lerp(chaseCamera.fieldOfView,58+Mathf.Abs(player.Speed)*.15f,Time.unscaledDeltaTime*3);
        }
        void MoveVisuals(bool instant){
            for(int i=0;i<cars.Length;i++){Racer r=race.Cars[i];cars[i].position=new Vector3(r.Position.X,race.Track.Height(r.Station)+r.Bounce,r.Position.Z);cars[i].rotation=Quaternion.Euler(0,-r.Yaw*Mathf.Rad2Deg,-r.Steering*Mathf.Abs(r.Speed)*.035f);}
            if(instant){Racer p=race.Player;V2 f=p.Forward;chaseCamera.transform.position=new Vector3(p.Position.X-f.X*10,5,p.Position.Z-f.Z*10);chaseCamera.transform.LookAt(new Vector3(p.Position.X+f.X*5,1,p.Position.Z+f.Z*5));}
        }
        void OnApplicationFocus(bool focus){if(!focus&&!testing&&race!=null&&race.State==RaceState.Racing)race.TogglePause();}
        static string BestPath { get { return Path.Combine(Path.GetDirectoryName(Application.dataPath),"best-time.txt"); } }
        void WatchErrors(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)hadError=true;}
        void OnDestroy(){Application.logMessageReceived-=WatchErrors;if(mapTexture!=null)Destroy(mapTexture);}

        void PrepareAudio(){engine=gameObject.AddComponent<AudioSource>();engine.clip=Tone(76,.25f);engine.loop=true;engine.volume=0;engine.Play();effects=gameObject.AddComponent<AudioSource>();beep=Tone(660,.11f);finish=Tone(990,.5f);}
        static AudioClip Tone(float hz,float duration){int n=(int)(22050*duration);float[] data=new float[n];for(int i=0;i<n;i++){float t=i/22050f;data[i]=(Mathf.Sin(t*hz*2*Mathf.PI)*.5f+Mathf.Sin(t*hz*4*Mathf.PI)*.12f)*Mathf.Min(1,i/100f)*Mathf.Min(1,(n-i)/100f);}AudioClip clip=AudioClip.Create("Original synthesized game sound",n,1,22050,false);clip.SetData(data,0);return clip;}
        void PrepareMap(){mapTexture=new Texture2D(240,180,TextureFormat.RGBA32,false);Color[] pixels=new Color[240*180];for(int i=0;i<pixels.Length;i++)pixels[i]=Color.clear;for(int i=0;i<race.Track.Count;i++){
            V2 p=race.Track.Points[i];int x=(int)(95+p.X*.61f),y=(int)(90-p.Z*.61f);for(int dx=-2;dx<=2;dx++)for(int dy=-2;dy<=2;dy++)if(x+dx>=0&&x+dx<240&&y+dy>=0&&y+dy<180)pixels[(y+dy)*240+x+dx]=new Color(.69f,.77f,.58f);}
            mapTexture.SetPixels(pixels);mapTexture.Apply();}
        void Styles(){if(stylesReady)return;Font font=Font.CreateDynamicFontFromOSFont("Segoe UI",20);title=new GUIStyle{font=font,fontSize=42,fontStyle=FontStyle.Bold,normal={textColor=ink}};body=new GUIStyle{font=font,fontSize=21,normal={textColor=ink},wordWrap=true};big=new GUIStyle(title){fontSize=70};small=new GUIStyle(body){fontSize=15};stylesReady=true;}
        static void Panel(float x,float y,float w,float h,float alpha=.91f){GUI.color=new Color(.08f,.16f,.13f,alpha);GUI.DrawTexture(new Rect(x+3,y+5,w,h),Texture2D.whiteTexture);GUI.color=new Color(.11f,.22f,.17f,alpha);GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;}
        void Text(string s,float x,float y,GUIStyle style,Color color){Color old=style.normal.textColor;style.normal.textColor=color;GUI.Label(new Rect(x,y,1150,150),s,style);style.normal.textColor=old;}
        void Center(string s,float y,GUIStyle style,Color color){float width=style.CalcSize(new GUIContent(s)).x;Text(s,(1280-width)/2,y,style,color);}
        bool Button(string label,Rect rect){GUIStyle style=new GUIStyle(body){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};GUI.color=mint;bool pressed=GUI.Button(rect,label,style);GUI.color=Color.white;return pressed;}
        static string Clock(float time){return ((int)time/60).ToString("00")+":"+((int)time%60).ToString("00")+"."+((int)(time*100)%100).ToString("00");}
        void OnGUI(){
            if(race==null)return;Styles();hudScale=Mathf.Min(Screen.width/1280f,Screen.height/720f);GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*hudScale)/2,(Screen.height-720*hudScale)/2,0),Quaternion.identity,Vector3.one*hudScale);
            if(race.State==RaceState.Menu){Panel(36,50,460,620,.96f);Text("FROOOFAST",65,83,title,ink);Text("БОЛОТНЫЙ КУБОК",68,145,body,gold);Text("Три круга. Четыре лягушки.\nОдин победитель.",68,208,body,ink);
                Panel(67,308,395,66);if(Button("ENTER / НАЧАТЬ ЗАЕЗД",new Rect(67,308,395,66)))StartRace();
                Text("W / ↑     Газ\nS / ↓      Тормоз и задний ход\nA D / ← →  Повороты\nSPACE     Дрифт\nSHIFT      Ускорение\nR          Возврат на трассу\nESC        Пауза  ·  F11 полный экран",68,402,body,ink);
                Text(best>0?"РЕКОРД  "+Clock(best):"ПЕРВЫЙ УРОВЕНЬ",68,626,small,gold);return;}
            Panel(25,25,198,92);Text(race.Place(race.Player)+" / 4",44,31,title,gold);Text("ПОЗИЦИЯ",47,84,small,ink);
            Panel(1023,25,231,92);Text(Clock(race.Time),1042,36,new GUIStyle(title){fontSize=31},ink);Text("КРУГ "+race.Lap(race.Player)+" / 3",1046,84,small,gold);
            Panel(25,603,343,88);Text("БОЛОТНЫЙ КУБОК",43,616,small,gold);Text("SPACE  дрифт   ·   SHIFT  ускорение",43,643,small,ink);Text("R  возврат    ·    ESC  пауза",43,667,small,ink);
            Panel(1080,559,174,132);Text(Mathf.Abs((int)(race.Player.Speed*3.6f)).ToString(),1101,554,big,ink);Text("КМ/Ч",1113,628,small,gold);
            GUI.color=new Color(.28f,.4f,.28f);GUI.DrawTexture(new Rect(1103,665,125,10),Texture2D.whiteTexture);GUI.color=mint;GUI.DrawTexture(new Rect(1103,665,race.Player.BoostEnergy*1.25f,10),Texture2D.whiteTexture);GUI.color=Color.white;
            Panel(1014,135,240,180,.82f);GUI.DrawTexture(new Rect(1014,135,240,180),mapTexture);
            foreach(Racer r in race.Cars){GUI.color=r.Player?gold:new Color(r.Color[0],r.Color[1],r.Color[2]);GUI.DrawTexture(new Rect(1014+95+r.Position.X*.61f-4,135+90+r.Position.Z*.61f-4,9,9),Texture2D.whiteTexture);}GUI.color=Color.white;
            if(race.Player.Drifting){Panel(533,565,214,49);Center("ДРИФТ!",571,body,gold);}
            if(race.MessageTime>0){Panel(382,128,516,49);Center(race.Message,140,body,mint);}
            if(race.State==RaceState.Countdown){Panel(481,245,318,139,.94f);Center(race.Countdown>.5f?Mathf.CeilToInt(race.Countdown-.5f).ToString():"СТАРТ!",248,big,gold);Center("ГОТОВЬСЯ К ЗАЕЗДУ",345,small,ink);}
            if(race.State==RaceState.Paused){Panel(385,204,510,307,.97f);Center("ПАУЗА",231,title,ink);if(Button("ПРОДОЛЖИТЬ / ESC",new Rect(420,313,440,48)))race.TogglePause();if(Button("НАЧАТЬ ЗАНОВО / ENTER",new Rect(420,371,440,48)))StartRace();if(Button("ВЫЙТИ / Q",new Rect(420,432,440,48)))Application.Quit();}
            if(race.State==RaceState.Finished){Panel(345,122,590,477,.97f);Center(race.Place(race.Player)==1?"ПОБЕДА!":"ФИНИШ!",151,title,gold);Center("МЕСТО "+race.Place(race.Player)+" ИЗ 4",235,title,ink);Center(Clock(race.ResultTime),303,big,mint);if(Button("ЕЩЁ ОДИН ЗАЕЗД / ENTER",new Rect(390,431,500,63)))StartRace();if(Button("В МЕНЮ / ESC",new Rect(390,515,500,42))){race.Reset(false);MoveVisuals(true);}}
        }
        [Serializable]class TestReport { public bool passed;public string unity,gpu,state;public float time,speed,progress;public int gates,frames;public bool errors; }
        IEnumerator WriteTestReport(){
            Directory.CreateDirectory(reportDirectory);yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(reportDirectory,completeTest?"finish.png":"race.png"));yield return null;
            var report=new TestReport{unity=Application.unityVersion,gpu=SystemInfo.graphicsDeviceName,state=race.State.ToString(),time=race.Time,speed=race.Player.Speed,progress=race.Player.Progress,gates=race.Player.Gate,frames=Time.frameCount,errors=hadError};
            report.passed=!hadError&&report.frames>30&&(completeTest?race.State==RaceState.Finished&&race.Player.Gate==25:race.Player.Progress>20);
            File.WriteAllText(Path.Combine(reportDirectory,completeTest?"complete-test.json":"smoke-test.json"),JsonUtility.ToJson(report,true));
            yield return new WaitForSecondsRealtime(.8f);Application.Quit(report.passed?0:1);
        }
    }
}


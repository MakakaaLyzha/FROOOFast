using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace FroooFast
{
    /// <summary>Presentation/input layer; race rules live in Race, track geometry in Circuit.</summary>
    public sealed partial class SwampRaceGame : MonoBehaviour
    {
        public Transform[] cars;
        public Camera chaseCamera;
        public Material tireSmokeMaterial;
        TireSmoke tireSmoke;
        public float minimumTreeClearance,garageClearance;
        private Race race;
        private float accumulator,hudScale,best,engineVolume;
        private GUIStyle title,body,big,small,buttonStyle,emphasizedSmall;
        private MeshRenderer[][] vehicleRenderers;
        private bool[] vehicleVisible;
        private readonly GUIContent centeredContent=new GUIContent();
        private bool stylesReady,recordSaved,testing,completeTest,startTest,reported,boostPreview;
        private bool soundEnabled=true,soundCheckPassed;
        private bool hazardTest,hazardVerified;
        private string reportDirectory;
        private float testElapsed;
        private bool hadError;
        private AudioSource engine,effects;
        private AudioClip beep,finish;
        private int lastCountdown=4;
        private Texture2D mapTexture;
        private readonly Color ink=new Color(.95f,.96f,.87f),gold=new Color(.97f,.8f,.39f),mint=new Color(.78f,.89f,.57f);
        public Race Simulation { get { return race; } }
        [Serializable]class UserSettings { public bool soundEnabled=true; }
        static string SettingsPath { get { return Path.Combine(Path.GetDirectoryName(Application.dataPath),"settings.json"); } }
        void OnEnable(){if(Application.isPlaying&&race==null)Awake();}
        void Awake(){
            LoadProgress();race=new Race(selectedLevel,progress.selectedCar);Application.targetFrameRate=60;QualitySettings.vSyncCount=0;
            try { float.TryParse(File.ReadAllText(BestPath),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out best); } catch { best=0; }
            string[] args=Environment.GetCommandLineArgs();testing=Array.IndexOf(args,"--race-smoke-test")>=0;completeTest=Array.IndexOf(args,"--race-complete-test")>=0;startTest=Array.IndexOf(args,"--race-start-test")>=0;campaignTest=Array.IndexOf(args,"--campaign-test")>=0; lobbyTest=Array.IndexOf(args,"--lobby-test")>=0;testing|=completeTest||startTest||campaignTest||lobbyTest;
            boostPreview=Array.IndexOf(args,"--boost-preview")>=0;testing|=boostPreview;
            hazardTest=Array.IndexOf(args,"--hazard-test")>=0;testing|=hazardTest;
            for(int i=0;i+1<args.Length;i++)if(args[i]=="--level")selectedLevel=Mathf.Clamp(int.Parse(args[i+1]),0,2);
            if(testing){progress=new CampaignProgress();race=new Race(selectedLevel,0);}
            for(int i=0;testing&&i+1<args.Length;i++)if(args[i]=="--outfit")progress.outfit=Mathf.Clamp(int.Parse(args[i+1]),0,2);
            for(int i=0;i+1<args.Length;i++)if(args[i]=="--race-report-dir")reportDirectory=args[i+1];
            if(testing&&string.IsNullOrEmpty(reportDirectory))reportDirectory=Application.persistentDataPath;
            Application.logMessageReceived+=WatchErrors;
            try{if(File.Exists(SettingsPath)){var settings=JsonUtility.FromJson<UserSettings>(File.ReadAllText(SettingsPath));if(settings!=null)soundEnabled=settings.soundEnabled;}}catch{soundEnabled=true;}
            SetSound(soundEnabled,false);
            if(testing){bool original=soundEnabled;SetSound(false,false);bool muted=AudioListener.volume==0;SetSound(true,false);soundCheckPassed=muted&&AudioListener.volume==1;SetSound(original,false);}
            vehicleRenderers=new MeshRenderer[cars.Length][];vehicleVisible=new bool[cars.Length];
            for(int i=0;i<cars.Length;i++){vehicleRenderers[i]=cars[i].GetComponentsInChildren<MeshRenderer>(true);vehicleVisible[i]=true;}
            PrepareMap();PrepareAudio();tireSmoke=new TireSmoke(cars,tireSmokeMaterial);MoveVisuals(true);
            ShowLobby();if(testing&&!lobbyTest)StartRace();
            if(lobbyTest&&Array.IndexOf(args,"--outfit-preview")>=0){customizing=true;outfitTab=true;MoveLobbyCamera(true);}
            if(hazardTest)StartCoroutine(CheckHazardsInPlayer());
            Debug.Log("FROOO_RACE_READY | "+SystemInfo.graphicsDeviceName);
        }
        public void SetSound(bool enabled,bool save){
            soundEnabled=enabled;AudioListener.volume=enabled?1:0;
            if(save&&!testing)try{File.WriteAllText(SettingsPath,JsonUtility.ToJson(new UserSettings{soundEnabled=enabled},true));}catch(Exception){Debug.LogWarning("Sound preference could not be saved in this folder.");}
        }
        void StartRace(){
            race=new Race(selectedLevel,progress.selectedCar);race.Reset(true);runId=Guid.NewGuid().ToString("N");
            progress.lastLevel=selectedLevel;SaveProgress();accumulator=0;recordSaved=false;lastCountdown=4;
            tireSmoke.Reset();SetLocation(false);SelectVisualModels();PrepareMap();hazards[selectedLevel].Bind(race);MoveVisuals(true);
        }
        void Update(){
            if(Input.GetKeyDown(KeyCode.Return)&&(race.State==RaceState.Menu||race.State==RaceState.Finished||race.State==RaceState.Paused))StartRace();
            if(Input.GetKeyDown(KeyCode.E)&&race.State==RaceState.Menu){customizing=!customizing;if(!customizing)outfitTab=false;}
            if(Input.GetKeyDown(KeyCode.Escape)){
                if(race.State==RaceState.Finished){ShowLobby();}else if(race.State==RaceState.Menu){if(customizing||choosingTrack){customizing=false;choosingTrack=false;outfitTab=false;}else Application.Quit();}else if(race.State!=RaceState.Countdown)race.TogglePause();
            }
            if(Input.GetKeyDown(KeyCode.R)&&race.State==RaceState.Racing)race.Recover(race.Player);
            if(Input.GetKeyDown(KeyCode.Q)&&(race.State==RaceState.Paused||race.State==RaceState.Finished))Application.Quit();
            if(Input.GetKeyDown(KeyCode.F11))Screen.fullScreen=!Screen.fullScreen;
            if(Input.GetKeyDown(KeyCode.M))SetSound(!soundEnabled,true);
            DriveInput input=new DriveInput{
                Throttle=Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0,
                Brake=Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow),
                Steer=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0),
                Drift=Input.GetKey(KeyCode.Space),Boost=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift)};
            accumulator+=Mathf.Min(Time.unscaledDeltaTime,.1f)*((completeTest||campaignTest)?25:1);
            while(accumulator>=1f/120){if(testing){input=race.BotInput(race.Player);if(boostPreview&&race.Time>.5f&&race.Time<5){input.Throttle=1;input.Boost=true;}}race.Tick(1f/120,input);if(race.State==RaceState.Racing)hazards[selectedLevel].Step();accumulator-=1f/120;}
            if(race.State==RaceState.Countdown){int number=Mathf.CeilToInt(race.Countdown);if(number<lastCountdown){lastCountdown=number;effects.PlayOneShot(beep,.4f);}}
            if(race.State==RaceState.Finished&&!recordSaved){recordSaved=true;effects.PlayOneShot(finish,.5f);reward=progress.Complete(runId,selectedLevel,race.Place(race.Player),race.ResultTime);SaveProgress();best=progress.bestTimes[selectedLevel];}
            engineVolume=Mathf.Lerp(engineVolume,race.State==RaceState.Racing?.13f:0,Time.unscaledDeltaTime*5);engine.volume=engineVolume;engine.pitch=.7f+Mathf.Abs(race.Player.Speed)/25;
            tireSmoke.Update(race,input,Time.unscaledDeltaTime);
            MoveVisuals(false);
            if(campaignTest)CampaignTestStep();
            if(testing&&!campaignTest){testElapsed+=Time.unscaledDeltaTime;if(!reported&&Time.frameCount>=25&&(((startTest||lobbyTest)&&testElapsed>1.2f)||(boostPreview&&race.Time>3.2f)||(completeTest&&race.State==RaceState.Finished)||(!completeTest&&!startTest&&!lobbyTest&&!boostPreview&&testElapsed>14)||testElapsed>45)){reported=true;StartCoroutine(WriteTestReport());}}
        }
        void LateUpdate(){
            if(race.State==RaceState.Menu){MoveLobbyCamera(false);return;}
            Racer player=race.Player;V2 f=player.Forward;Vector3 target=new Vector3(player.Position.X,race.Track.Height(player.Station)+.9f,player.Position.Z);
            Vector3 forward=new Vector3(f.X,0,f.Z);
            bool grid=race.State==RaceState.Countdown;Vector3 right=new Vector3(f.Z,0,-f.X);
            Vector3 desired=target-forward*(grid?10.5f:5.5f)+Vector3.up*(grid?3.7f:2.4f)+(grid?Vector3.zero:right*3.7f);
            Vector3 cameraPosition=Vector3.Lerp(chaseCamera.transform.position,desired,1-Mathf.Exp(-7*Time.unscaledDeltaTime));
            RaycastHit hit;Vector3 ray=cameraPosition-target;
            if(Physics.SphereCast(target,.35f,ray.normalized,out hit,ray.magnitude,~0,QueryTriggerInteraction.Ignore))cameraPosition=target+ray.normalized*Mathf.Max(1,hit.distance-.3f);
            chaseCamera.transform.position=cameraPosition;
            chaseCamera.transform.rotation=Quaternion.Slerp(chaseCamera.transform.rotation,Quaternion.LookRotation(target+forward*(grid?6:2.2f)-chaseCamera.transform.position),1-Mathf.Exp(-9*Time.unscaledDeltaTime));
            chaseCamera.fieldOfView=Mathf.Lerp(chaseCamera.fieldOfView,grid?58:52+Mathf.Abs(player.Speed)*.08f,Time.unscaledDeltaTime*3);
            // A pursuing bot must not fill the camera when it drives through its position.
            for(int i=1;i<cars.Length;i++){
                Vector3 delta=cars[i].position-chaseCamera.transform.position;bool visible=delta.x*delta.x+delta.z*delta.z>25;
                if(vehicleVisible[i]==visible)continue;vehicleVisible[i]=visible;
                foreach(var renderer in vehicleRenderers[i])renderer.enabled=visible;
            }
        }
        void MoveVisuals(bool instant){
            for(int i=0;i<cars.Length;i++){Racer r=race.Cars[i];cars[i].position=new Vector3(r.Position.X,race.Track.Height(r.Station)+r.Bounce,r.Position.Z);float pitch=Mathf.Atan2(race.Track.Height(r.Station+1)-race.Track.Height(r.Station-1),2)*Mathf.Rad2Deg;cars[i].rotation=Quaternion.Euler(pitch,-r.Yaw*Mathf.Rad2Deg,-r.Steering*Mathf.Abs(r.Speed)*.035f);}
            if(instant){Racer p=race.Player;V2 f=p.Forward;chaseCamera.transform.position=new Vector3(p.Position.X-f.X*10.5f,race.Track.Height(p.Station)+4.6f,p.Position.Z-f.Z*10.5f);chaseCamera.transform.LookAt(new Vector3(p.Position.X+f.X*6,race.Track.Height(p.Station)+.9f,p.Position.Z+f.Z*6));}
        }
        void OnApplicationFocus(bool focus){if(!focus&&!testing&&race!=null&&race.State==RaceState.Racing)race.TogglePause();}
        static string BestPath { get { return Path.Combine(Path.GetDirectoryName(Application.dataPath),"best-time.txt"); } }
        void WatchErrors(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)hadError=true;}
        void OnDestroy(){Application.logMessageReceived-=WatchErrors;if(mapTexture!=null)Destroy(mapTexture);AudioListener.volume=1;}

        void PrepareAudio(){var sources=GetComponents<AudioSource>();engine=sources.Length>0?sources[0]:gameObject.AddComponent<AudioSource>();engine.clip=Tone(76,.25f);engine.loop=true;engine.volume=0;engine.Play();effects=sources.Length>1?sources[1]:gameObject.AddComponent<AudioSource>();beep=Tone(660,.11f);finish=Tone(990,.5f);}
        static AudioClip Tone(float hz,float duration){int n=(int)(22050*duration);float[] data=new float[n];for(int i=0;i<n;i++){float t=i/22050f;data[i]=(Mathf.Sin(t*hz*2*Mathf.PI)*.5f+Mathf.Sin(t*hz*4*Mathf.PI)*.12f)*Mathf.Min(1,i/100f)*Mathf.Min(1,(n-i)/100f);}AudioClip clip=AudioClip.Create("Original synthesized game sound",n,1,22050,false);clip.SetData(data,0);return clip;}
        void PrepareMap(){
            if(mapTexture!=null)Destroy(mapTexture);
            Vector2 min=new Vector2(float.MaxValue,float.MaxValue),max=new Vector2(float.MinValue,float.MinValue);
            foreach(V2 p in race.Track.Points){min=Vector2.Min(min,new Vector2(p.X,p.Z));max=Vector2.Max(max,new Vector2(p.X,p.Z));}
            mapCentre=(min+max)*.5f;float radius=1;foreach(V2 p in race.Track.Points)radius=Mathf.Max(radius,Vector2.Distance(new Vector2(p.X,p.Z),mapCentre));mapScale=92/radius;
            const int resolution=512;float ratio=resolution/216f;mapTexture=new Texture2D(resolution,resolution,TextureFormat.RGBA32,false){filterMode=FilterMode.Bilinear};Color[] pixels=new Color[resolution*resolution];
            for(float station=0;station<race.Track.Length;station+=.6f){V2 p=race.Track.At(station);float x=256+(p.X-mapCentre.x)*mapScale*ratio,y=256-(p.Z-mapCentre.y)*mapScale*ratio;
                int cx=Mathf.RoundToInt(x),cy=Mathf.RoundToInt(y);for(int dx=-11;dx<=11;dx++)for(int dy=-11;dy<=11;dy++){int px=cx+dx,py=cy+dy;if(px<0||px>=resolution||py<0||py>=resolution)continue;float alpha=Mathf.Clamp01(10-Vector2.Distance(new Vector2(px,py),new Vector2(x,y)));int index=py*resolution+px;if(alpha>pixels[index].a)pixels[index]=new Color(.72f,.71f,.67f,alpha);}
            }mapTexture.SetPixels(pixels);mapTexture.Apply();
        }
        void Styles(){if(stylesReady)return;Font font=Font.CreateDynamicFontFromOSFont("Segoe UI",20);title=new GUIStyle{font=font,fontSize=42,fontStyle=FontStyle.Bold,normal={textColor=ink}};body=new GUIStyle{font=font,fontSize=21,normal={textColor=ink},wordWrap=true};big=new GUIStyle(title){fontSize=70};small=new GUIStyle(body){fontSize=15};emphasizedSmall=new GUIStyle(small){fontStyle=FontStyle.BoldAndItalic};stylesReady=true;}
        static void Panel(float x,float y,float w,float h,float alpha=.91f){HudGraphics.Pill(new Rect(x,y,w,h),new Color(.075f,.08f,.075f,alpha));}
        void Text(string s,float x,float y,GUIStyle style,Color color){Color old=style.normal.textColor;style.normal.textColor=color;GUI.Label(new Rect(x,y,1150,150),s,style);style.normal.textColor=old;}
        void Center(string s,float y,GUIStyle style,Color color){centeredContent.text=s;float width=style.CalcSize(centeredContent).x;Text(s,(1280-width)/2,y,style,color);}
        bool Button(string label,Rect rect){
            if(buttonStyle==null){
                buttonStyle=new GUIStyle(GUI.skin.button){font=body.font,fontSize=20,alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
                foreach(var state in new[]{buttonStyle.normal,buttonStyle.hover,buttonStyle.active}){state.background=null;state.textColor=Color.white;}
                buttonStyle.hover.textColor=gold;
            }
            HudGraphics.Pill(rect,new Color(.13f,.14f,.13f,.95f));return GUI.Button(rect,label,buttonStyle);
        }
        string SoundLabel { get { return "ЗВУК: "+(soundEnabled?"ВКЛ":"ВЫКЛ")+"  [M]"; } }
        static string Clock(float time){return ((int)time/60).ToString("00")+":"+((int)time%60).ToString("00")+"."+((int)(time*100)%100).ToString("00");}
        void OnGUI(){
            if(race==null)return;Styles();hudScale=Mathf.Min(Screen.width/1280f,Screen.height/720f);GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*hudScale)/2,(Screen.height-720*hudScale)/2,0),Quaternion.identity,Vector3.one*hudScale);
            if(race.State==RaceState.Menu){LobbyGUI();return;}
            RaceGUI();
            if(race.MessageTime>0){Panel(382,128,516,49);Center(race.Message,140,body,mint);}
            if(race.State==RaceState.Countdown){Panel(539,239,202,99,.85f);bool number=race.Countdown>.5f;Center(number?Mathf.CeilToInt(race.Countdown-.5f).ToString():"СТАРТ!",number?236:253,number?big:title,gold);}
            if(race.State==RaceState.Paused){Panel(385,155,510,440,.97f);Center("ПАУЗА",207,title,ink);if(Button("ПРОДОЛЖИТЬ / ESC",new Rect(420,281,440,48)))race.TogglePause();if(Button("НАЧАТЬ ЗАНОВО / ENTER",new Rect(420,341,440,48)))StartRace();if(Button(SoundLabel,new Rect(420,401,440,48)))SetSound(!soundEnabled,true);if(Button("В ГАРАЖ",new Rect(420,461,440,48)))ShowLobby();if(Button("ВЫЙТИ / Q",new Rect(420,521,440,48)))Application.Quit();}
            if(race.State==RaceState.Finished)ResultsGUI();
        }
        IEnumerator CheckHazardsInPlayer(){
            race.State=RaceState.Racing;var p=race.Player;Transform pit=hazards[selectedLevel].potholes[0];p.Position=new V2(pit.position.x,pit.position.z);p.Speed=25;hazards[selectedLevel].Step();bool slowed=p.PotholeHits==1&&p.Speed<18;
            yield return new WaitForEndOfFrame();Transform obstacle=hazards[selectedLevel].obstacles[0];p.Position=new V2(obstacle.position.x,obstacle.position.z);p.Speed=25;p.HazardCooldown=0;hazards[selectedLevel].Step();hazardVerified=slowed&&p.ObstacleHits==1&&p.Knockback.Length>5;hadError|=!hazardVerified;
            p.Progress=race.Track.Length*.21f;MoveVisuals(true);yield return new WaitForSecondsRealtime(.18f);reported=true;yield return WriteTestReport();
        }
        [Serializable]class TestReport { public bool passed;public string unity,gpu,state;public float time,speed,progress;public int gates,frames,potholeHits,obstacleHits,width,height;public bool errors,soundToggleVerified,hazardVerified;public float smokeEmitted;public bool greenMapArrow;public float treeClearance,garageClearance; }
        IEnumerator WriteTestReport(){
            Directory.CreateDirectory(reportDirectory);yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(reportDirectory,lobbyTest?"lobby.png":startTest?"start.png":completeTest?"finish.png":"race.png"));yield return null;
            var report=new TestReport{unity=Application.unityVersion,gpu=SystemInfo.graphicsDeviceName,state=race.State.ToString(),time=race.Time,speed=race.Player.Speed,progress=race.Player.Progress,gates=race.Player.Gate,frames=Time.frameCount,errors=hadError,soundToggleVerified=soundCheckPassed,smokeEmitted=tireSmoke.Emitted,greenMapArrow=HudGraphics.Lime.g>.9f,treeClearance=minimumTreeClearance,garageClearance=garageClearance};
            report.potholeHits=race.Player.PotholeHits;report.obstacleHits=race.Player.ObstacleHits;report.hazardVerified=hazardVerified;report.width=Screen.width;report.height=Screen.height;
            report.passed=!hadError&&report.frames>10&&soundCheckPassed&&(lobbyTest?race.State==RaceState.Menu:startTest?race.State==RaceState.Countdown:completeTest?race.State==RaceState.Finished&&race.Player.Gate==25:race.Player.Progress>20);
            if(hazardTest)report.passed=!hadError&&soundCheckPassed&&hazardVerified;
            File.WriteAllText(Path.Combine(reportDirectory,lobbyTest?"lobby-test.json":startTest?"start-test.json":completeTest?"complete-test.json":"smoke-test.json"),JsonUtility.ToJson(report,true));
            yield return new WaitForSecondsRealtime(.8f);Application.Quit(report.passed?0:1);
        }
    }
}


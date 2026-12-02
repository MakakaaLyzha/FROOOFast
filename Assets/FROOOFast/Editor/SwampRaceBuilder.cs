using System;
using System.Collections.Generic;
using System.IO;
using FroooFast;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FroooFast.Editor
{
    public static class SwampRaceBuilder
    {
        const string ScenePath="Assets/FROOOFast/Scenes/SwampRace.unity";
        [MenuItem("FROOOFast/Create swamp race level")]
        public static void CreateLevel(){
            if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode first.");
            EditorSceneManager.SaveOpenScenes();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var preview=new Race();var track=preview.Track;
            var controller=new GameObject("Campaign controller").AddComponent<SwampRaceGame>();
            controller.levelRoots=new GameObject[3];controller.hazards=new RaceHazards[3];
            for(int level=0;level<3;level++){
                var circuit=new Circuit(level);controller.levelRoots[level]=WorldThemes.MakeLevel(circuit);
                if(level==0){controller.minimumTreeClearance=RaceGeometry.MinimumTreeClearance;controller.garageClearance=RaceGeometry.GarageClearance;}
                controller.hazards[level]=RaceHazards.Create(circuit,controller.levelRoots[level].transform);
            }
            controller.lobbyRoot=WorldThemes.MakeLobby().transform;
            controller.tireSmokeMaterial=new Material(Shader.Find("FROOOFast/TireSmoke")){name="Soft tyre smoke"};controller.lobbyCars=new Transform[3];controller.outfitViews=new Transform[3];
            Material vehicleMaterial=VehicleMaterial();
            for(int j=0;j<3;j++){
                var car=ImportedCar(j,vehicleMaterial,controller.lobbyRoot);car.transform.localPosition=new Vector3(0,.05f,0);car.transform.localRotation=Quaternion.Euler(0,0,0);car.transform.localScale=Vector3.one*1.2f;controller.lobbyCars[j]=car.transform;
                var frog=WorldThemes.MakeFrog(j,controller.lobbyRoot,true);frog.transform.localPosition=car.transform.TransformPoint(new Vector3(-1.38f,0,0))-controller.lobbyRoot.position;frog.transform.localScale=Vector3.one*.85f;frog.transform.localRotation=Quaternion.Euler(0,180,-6);controller.outfitViews[j]=frog.transform;
            }
            controller.cars=new Transform[4];controller.racingFrogs=new Transform[4];
            for(int i=0;i<4;i++){
                var car=new GameObject(i==0?"Player car":"Opponent "+i);controller.cars[i]=car.transform;
                for(int j=0;j<3;j++)ImportedCar(j,vehicleMaterial,car.transform);
                var driver=new GameObject("Driver outfits");driver.transform.SetParent(car.transform,false);controller.racingFrogs[i]=driver.transform;
                for(int j=0;j<3;j++){var frog=WorldThemes.MakeFrog(j,driver.transform,false);frog.transform.localPosition=new Vector3(-.70f,1.12f,-.1f);frog.transform.localScale=Vector3.one*.50f;}
                var r=preview.Cars[i];car.transform.position=new Vector3(r.Position.X,track.Height(r.Station),r.Position.Z);car.transform.rotation=Quaternion.Euler(0,-r.Yaw*Mathf.Rad2Deg,0);
            }
            var cameraObject=new GameObject("Chase camera");cameraObject.tag="MainCamera";var camera=cameraObject.AddComponent<Camera>();cameraObject.AddComponent<AudioListener>();camera.nearClipPlane=.12f;camera.farClipPlane=500;camera.fieldOfView=60;camera.backgroundColor=new Color(.67f,.80f,.70f);camera.clearFlags=CameraClearFlags.Skybox;camera.GetUniversalAdditionalCameraData().renderPostProcessing=true;camera.allowHDR=true;controller.chaseCamera=camera;
            var sunObject=new GameObject("Golden swamp sunlight");var sun=sunObject.AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.65f;sun.color=new Color(1,.95f,.83f);sun.shadows=LightShadows.Soft;sun.shadowStrength=.65f;sunObject.transform.rotation=Quaternion.Euler(48,-32,0);sun.GetUniversalAdditionalLightData();RenderSettings.sun=sun;
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.62f,.63f,.58f);RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=95;RenderSettings.fogEndDistance=280;RenderSettings.fogColor=new Color(.7f,.82f,.72f);
            Shader skyShader=Shader.Find("Skybox/Procedural");Material sky=null;if(skyShader!=null){sky=new Material(skyShader){name="Swamp sky"};sky.SetColor("_SkyTint",new Color(.69f,.8f,.83f));sky.SetFloat("_AtmosphereThickness",.85f);RenderSettings.skybox=sky;}
            var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/FROOOFast/Settings/FROOOFastURP.asset");
            if(pipeline==null)throw new Exception("URP asset is missing. Run initial project setup.");
            GraphicsSettings.defaultRenderPipeline=pipeline;QualitySettings.renderPipeline=pipeline;pipeline.shadowDistance=105;EditorUtility.SetDirty(pipeline);
            AddLook(controller.lobbyRoot.gameObject,false);
            for(int i=0;i<3;i++)AddLook(controller.levelRoots[i],i==2);
            foreach(Vector3 p in new[]{new Vector3(9,4.2f,-5.2f),new Vector3(5,4.2f,-5.2f),new Vector3(1,4.2f,-5.2f)}){
                var lamp=new GameObject("Warm workshop lamp");lamp.transform.SetParent(controller.lobbyRoot,false);lamp.transform.localPosition=p;var light=lamp.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.71f,.34f);light.range=6;light.intensity=2;light.shadows=LightShadows.None;light.GetUniversalAdditionalLightData();
            }
            // All generated meshes/materials are saved in one library, no hundreds of loose files.
            string artPath="Assets/FROOOFast/RaceArt.asset";
            // This is the one generated art library, never a user-supplied model folder.
            if(AssetDatabase.LoadMainAssetAtPath(artPath)!=null)AssetDatabase.DeleteAsset(artPath);
            var objects=new List<UnityEngine.Object>();var seen=new HashSet<UnityEngine.Object>();
            foreach(var go in scene.GetRootGameObjects()){
                foreach(var mf in go.GetComponentsInChildren<MeshFilter>(true))if(mf.sharedMesh!=null&&!EditorUtility.IsPersistent(mf.sharedMesh)&&seen.Add(mf.sharedMesh))objects.Add(mf.sharedMesh);
                foreach(var mr in go.GetComponentsInChildren<MeshRenderer>(true))foreach(var m in mr.sharedMaterials)if(m!=null&&!EditorUtility.IsPersistent(m)&&seen.Add(m)){objects.Add(m);foreach(string property in new[]{"_BaseMap","_BumpMap"})if(m.HasProperty(property)){var texture=m.GetTexture(property);if(texture!=null&&!EditorUtility.IsPersistent(texture)&&seen.Add(texture))objects.Add(texture);}}
            }
            if(sky!=null)objects.Add(sky);
            objects.Add(controller.tireSmokeMaterial);
            foreach(var go in scene.GetRootGameObjects())foreach(var volume in go.GetComponentsInChildren<Volume>(true)){
                if(volume.sharedProfile!=null&&seen.Add(volume.sharedProfile)){objects.Add(volume.sharedProfile);foreach(var component in volume.sharedProfile.components)if(seen.Add(component))objects.Add(component);}
            }
            AssetDatabase.CreateAsset(objects[0],artPath);for(int i=1;i<objects.Count;i++)AssetDatabase.AddObjectToAsset(objects[i],artPath);
            Directory.CreateDirectory("Assets/FROOOFast/Prefabs");
            if(AssetDatabase.LoadMainAssetAtPath("Assets/FROOOFast/Prefabs/WhiteFrogSedan.prefab")!=null)AssetDatabase.DeleteAsset("Assets/FROOOFast/Prefabs/WhiteFrogSedan.prefab");
            PrefabUtility.SaveAsPrefabAsset(controller.cars[0].gameObject,"Assets/FROOOFast/Prefabs/WhiteFrogYaris.prefab");
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            PlayerSettings.productName="FROOOFast";PlayerSettings.companyName="FROOOFast";PlayerSettings.bundleVersion="0.5.2";PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.runInBackground=true;PlayerSettings.colorSpace=ColorSpace.Linear;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
            V2 pf=preview.Player.Forward;camera.transform.position=controller.cars[0].position+new Vector3(-pf.X*10.5f,4.6f,-pf.Z*10.5f);camera.transform.LookAt(controller.cars[0].position+new Vector3(pf.X*6,.9f,pf.Z*6));
            for(int j=0;j<3;j++){controller.levelRoots[j].SetActive(false);controller.lobbyCars[j].gameObject.SetActive(j==0);controller.outfitViews[j].gameObject.SetActive(j==0);}
            foreach(var car in controller.cars)car.gameObject.SetActive(false);
            camera.transform.position=controller.lobbyRoot.position+new Vector3(-5,3,8.3f);camera.transform.LookAt(controller.lobbyRoot.position+new Vector3(-1.3f,1.9f,-2));
            EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();
            Directory.CreateDirectory("BuildReports");File.WriteAllText("BuildReports/layout-audit.json",JsonUtility.ToJson(new LayoutAudit{trees=RaceGeometry.TreesPlaced,minimumTreeClearance=controller.minimumTreeClearance,garageClearance=controller.garageClearance,straightStart=Math.Abs(track.Tangent(0).X)<.001f},true));
            Debug.Log("FROOO_RACE_SCENE_CREATED | "+artPath);
        }
        [MenuItem("FROOOFast/Build playable swamp race")]
        public static void Build(){
            if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.StandaloneWindows64)EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64);
            string output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../FROOOFast-Play/FROOOFast.exe"));
            string[] args=Environment.GetCommandLineArgs();for(int i=0;i+1<args.Length;i++)if(args[i]=="-froooBuildOutput")output=Path.GetFullPath(args[i+1]);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName=output,target=BuildTarget.StandaloneWindows64,options=BuildOptions.StrictMode});
            Directory.CreateDirectory("BuildReports");File.WriteAllText("BuildReports/race-build.txt","result="+result.summary.result+"\nerrors="+result.summary.totalErrors+"\nwarnings="+result.summary.totalWarnings+"\npath="+output+"\nbytes="+result.summary.totalSize);
            string notices=Path.Combine(Path.GetDirectoryName(output),"THIRD_PARTY_NOTICES.txt");
            File.WriteAllText(notices,"Vehicles: Kenney Car Kit 3.1 вЂ” CC0 1.0\nhttps://kenney.nl/assets/car-kit\nMirror: https://github.com/OmniTender-Systems/game-3d-assets/tree/main/vendor/kenney/car-kit\n\n"+File.ReadAllText("Assets/FROOOFast/Vehicles/License.txt"));
            if(result.summary.result!=BuildResult.Succeeded)throw new Exception("Race build failed, inspect Editor.log.");
            Debug.Log("FROOO_PLAYABLE_BUILD_READY | "+output);
        }
        [MenuItem("FROOOFast/Rebuild campaign and Windows player")]
        public static void BuildAll(){CreateLevel();Build();}
        static void AddLook(GameObject root,bool kitchen){
            var volume=root.AddComponent<Volume>();volume.isGlobal=true;volume.priority=1;var profile=ScriptableObject.CreateInstance<VolumeProfile>();profile.name=kitchen?"Warm breakfast light":"Soft swamp light";volume.sharedProfile=profile;
            var tone=profile.Add<Tonemapping>(true);tone.mode.Override(TonemappingMode.ACES);
            var colour=profile.Add<ColorAdjustments>(true);colour.postExposure.Override(.25f);colour.contrast.Override(8);colour.saturation.Override(8);
            var balance=profile.Add<WhiteBalance>(true);balance.temperature.Override(kitchen?12:5);
            var bloom=profile.Add<Bloom>(true);bloom.intensity.Override(.18f);bloom.threshold.Override(1.1f);bloom.scatter.Override(.55f);
        }
        static Material VehicleMaterial(){
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/FROOOFast/Vehicles/Textures/colormap.png");
            if(texture==null)throw new Exception("Kenney vehicle texture missing.");
            var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Kenney vehicle palette",mainTexture=texture,color=Color.white};material.SetFloat("_Smoothness",.35f);return material;
        }
        static GameObject ImportedCar(int variant,Material material,Transform parent){
            string[] files={"hatchback-sports","race","suv"};
            string path="Assets/FROOOFast/Vehicles/"+files[variant]+".fbx";
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(asset==null)throw new Exception("Vehicle model missing: "+path);
            var root=new GameObject(CampaignProgress.CarNames[variant]);
            var model=UnityEngine.Object.Instantiate(asset,root.transform);model.name="Kenney "+files[variant];model.transform.localRotation=Quaternion.Euler(0,180,0);
            Bounds bounds=new Bounds();bool first=true;foreach(var renderer in model.GetComponentsInChildren<MeshRenderer>()){
                renderer.sharedMaterial=material;if(first){bounds=renderer.bounds;first=false;}else bounds.Encapsulate(renderer.bounds);
            }
            if(first||bounds.size.z<.01f)throw new Exception("Vehicle has no usable geometry: "+path);
            float scale=3.8f/bounds.size.z;model.transform.localScale*=scale;
            model.transform.localPosition=new Vector3(-bounds.center.x*scale,-bounds.min.y*scale,-bounds.center.z*scale);
            if(variant==0)WhiteBody(model,material);
            root.transform.SetParent(parent,false);return root;
        }
        static void WhiteBody(GameObject model,Material palette){
            var pixels=new Texture2D(2,2);pixels.LoadImage(File.ReadAllBytes("Assets/FROOOFast/Vehicles/Textures/colormap.png"));
            var white=new Material(palette){name="White hatchback paint",mainTexture=null,color=new Color(.96f,.97f,.94f)};
            foreach(var filter in model.GetComponentsInChildren<MeshFilter>()){
                Mesh original=filter.sharedMesh;var uv=original.uv;var source=original.triangles;
                var paint=new List<int>();var rest=new List<int>();
                for(int i=0;i<source.Length;i+=3){
                    Vector2 sample=(uv[source[i]]+uv[source[i+1]]+uv[source[i+2]])/3;
                    Color c=pixels.GetPixel(Mathf.Clamp((int)(sample.x*pixels.width),0,pixels.width-1),Mathf.Clamp((int)(sample.y*pixels.height),0,pixels.height-1));
                    var target=c.g>c.r*1.35f&&c.g>c.b*1.15f&&c.g>.22f?paint:rest;
                    target.Add(source[i]);target.Add(source[i+1]);target.Add(source[i+2]);
                }
                if(paint.Count==0)continue;
                var mesh=UnityEngine.Object.Instantiate(original);mesh.name="White hatchback "+original.name;mesh.subMeshCount=2;mesh.SetTriangles(rest,0);mesh.SetTriangles(paint,1);filter.sharedMesh=mesh;filter.GetComponent<MeshRenderer>().sharedMaterials=new[]{palette,white};
            }
            UnityEngine.Object.DestroyImmediate(pixels);
        }
        [Serializable]class LayoutAudit { public int trees;public float minimumTreeClearance,garageClearance;public bool straightStart; }
    }
}

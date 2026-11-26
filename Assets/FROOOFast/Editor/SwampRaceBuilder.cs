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
            var preview=new Race();var track=preview.Track;var root=RaceGeometry.MakeWorld(track);
            var controller=new GameObject("Race controller").AddComponent<SwampRaceGame>();
            controller.minimumTreeClearance=RaceGeometry.MinimumTreeClearance;controller.garageClearance=RaceGeometry.GarageClearance;
            if(RaceGeometry.TreesPlaced==0||controller.minimumTreeClearance<1.8f||controller.garageClearance<1.8f)throw new Exception("Roadside scenery clearance check failed.");
            Color[] paints={new Color(.96f,.97f,.91f),new Color(.96f,.46f,.60f),new Color(.35f,.75f,.65f),new Color(.99f,.76f,.23f)};
            controller.cars=new Transform[4];
            for(int i=0;i<4;i++){var car=RaceGeometry.MakeCar(paints[i],null);car.name=i==0?"Player white Toyota Yaris":"Toyota Yaris opponent "+i;controller.cars[i]=car.transform;var r=preview.Cars[i];car.transform.position=new Vector3(r.Position.X,track.Height(r.Station),r.Position.Z);car.transform.rotation=Quaternion.Euler(0,-r.Yaw*Mathf.Rad2Deg,0);}
            var cameraObject=new GameObject("Chase camera");cameraObject.tag="MainCamera";var camera=cameraObject.AddComponent<Camera>();cameraObject.AddComponent<AudioListener>();camera.nearClipPlane=.12f;camera.farClipPlane=500;camera.fieldOfView=60;camera.backgroundColor=new Color(.67f,.80f,.70f);camera.clearFlags=CameraClearFlags.Skybox;camera.GetUniversalAdditionalCameraData();controller.chaseCamera=camera;
            var sunObject=new GameObject("Golden swamp sunlight");var sun=sunObject.AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.15f;sun.color=new Color(1,.95f,.83f);sun.shadows=LightShadows.Soft;sun.shadowStrength=.65f;sunObject.transform.rotation=Quaternion.Euler(48,-32,0);sun.GetUniversalAdditionalLightData();RenderSettings.sun=sun;
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.43f,.5f,.43f);RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=95;RenderSettings.fogEndDistance=280;RenderSettings.fogColor=new Color(.7f,.82f,.72f);
            Shader skyShader=Shader.Find("Skybox/Procedural");Material sky=null;if(skyShader!=null){sky=new Material(skyShader){name="Swamp sky"};sky.SetColor("_SkyTint",new Color(.69f,.8f,.83f));sky.SetFloat("_AtmosphereThickness",.85f);RenderSettings.skybox=sky;}
            var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/FROOOFast/Settings/FROOOFastURP.asset");
            if(pipeline==null)throw new Exception("URP asset is missing. Run initial project setup.");
            GraphicsSettings.defaultRenderPipeline=pipeline;QualitySettings.renderPipeline=pipeline;pipeline.shadowDistance=105;EditorUtility.SetDirty(pipeline);
            // All generated meshes/materials are saved in one library, no hundreds of loose files.
            string artPath="Assets/FROOOFast/RaceArt.asset";
            // This is the one generated art library, never a user-supplied model folder.
            if(AssetDatabase.LoadMainAssetAtPath(artPath)!=null)AssetDatabase.DeleteAsset(artPath);
            var objects=new List<UnityEngine.Object>();var seen=new HashSet<UnityEngine.Object>();
            foreach(var go in scene.GetRootGameObjects()){
                foreach(var mf in go.GetComponentsInChildren<MeshFilter>())if(mf.sharedMesh!=null&&seen.Add(mf.sharedMesh))objects.Add(mf.sharedMesh);
                foreach(var mr in go.GetComponentsInChildren<MeshRenderer>())foreach(var m in mr.sharedMaterials)if(m!=null&&!EditorUtility.IsPersistent(m)&&seen.Add(m))objects.Add(m);
            }
            if(sky!=null)objects.Add(sky);
            AssetDatabase.CreateAsset(objects[0],artPath);for(int i=1;i<objects.Count;i++)AssetDatabase.AddObjectToAsset(objects[i],artPath);
            Directory.CreateDirectory("Assets/FROOOFast/Prefabs");
            if(AssetDatabase.LoadMainAssetAtPath("Assets/FROOOFast/Prefabs/WhiteFrogSedan.prefab")!=null)AssetDatabase.DeleteAsset("Assets/FROOOFast/Prefabs/WhiteFrogSedan.prefab");
            PrefabUtility.SaveAsPrefabAsset(controller.cars[0].gameObject,"Assets/FROOOFast/Prefabs/WhiteFrogYaris.prefab");
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            PlayerSettings.productName="FROOOFast";PlayerSettings.companyName="FROOOFast";PlayerSettings.bundleVersion="0.3.0";PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.runInBackground=true;PlayerSettings.colorSpace=ColorSpace.Linear;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
            V2 pf=preview.Player.Forward;camera.transform.position=controller.cars[0].position+new Vector3(-pf.X*10.5f,4.6f,-pf.Z*10.5f);camera.transform.LookAt(controller.cars[0].position+new Vector3(pf.X*6,.9f,pf.Z*6));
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
            if(result.summary.result!=BuildResult.Succeeded)throw new Exception("Race build failed, inspect Editor.log.");
            Debug.Log("FROOO_PLAYABLE_BUILD_READY | "+output);
        }
        public static void BuildAll(){CreateLevel();Build();}
        [Serializable]class LayoutAudit { public int trees;public float minimumTreeClearance,garageClearance;public bool straightStart; }
    }
}

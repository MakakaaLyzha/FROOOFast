using UnityEngine;

namespace FroooFast
{
    public sealed class RaceHazards : MonoBehaviour
    {
        public Transform[] obstacles,warnings,potholes;
        V2[] pitCentres;
        Race race;
        public int Contacts {get;private set;}
        public void Bind(Race value){race=value;Contacts=0;pitCentres=new V2[potholes.Length];for(int i=0;i<potholes.Length;i++)pitCentres[i]=new V2(potholes[i].position.x,potholes[i].position.z);UpdateHazards(true);}
        public void Step(){
            if(race==null)return;
            foreach(Racer r in race.Cars){r.SurfaceGrip=1;r.InPothole=false;}
            UpdateHazards(false);
            foreach(Racer r in race.Cars)foreach(V2 pit in pitCentres){V2 d=r.Position-pit;if(V2.Dot(d,d)<4.4f){race.EnterPothole(r);break;}}
        }
        void LateUpdate(){if(race!=null)UpdateHazards(true);}
        void UpdateHazards(bool render){
            if(race==null)return;
            for(int i=0;i<obstacles.Length;i++){
                float station=race.Track.Length*(.21f+i*.235f);V2 p=race.Track.At(station),right=race.Track.Right(station);
                float time=race.Time,ground=race.Track.Height(station),lateral=0,height=ground+1.05f;bool visible=true,danger=true;
                if(race.Track.Level==0){
                    float phase=(time+i*2.7f)%10;
                    bool warn=phase<2.8f;if(render&&warnings[i].gameObject.activeSelf!=(warn&&race.State==RaceState.Racing))warnings[i].gameObject.SetActive(warn&&race.State==RaceState.Racing);
                    if(render)warnings[i].position=new Vector3(p.X,ground+.07f,p.Z);
                    visible=phase>=2.8f&&phase<6.7f;
                    float drop=Mathf.Clamp01((phase-2.8f)/1.1f);height+=18*(1-drop*drop);
                    lateral=phase>3.9f?(phase-3.9f)*4.8f:0;danger=phase>=3.65f&&phase<6.7f;
                }else {
                    if(render&&warnings[i].gameObject.activeSelf)warnings[i].gameObject.SetActive(false);
                    lateral=Mathf.Sin(time*(race.Track.Level==1?.65f:.45f)+i*2)*8.5f;
                }
                V2 pos=p+right*lateral;if(render){if(obstacles[i].gameObject.activeSelf!=visible)obstacles[i].gameObject.SetActive(visible);Quaternion rotation=Quaternion.Euler(time*65,0,time*38);if(race.Track.Level==2){Vector3 up=Quaternion.Inverse(rotation)*Vector3.up;height=ground+Mathf.Sqrt(up.x*up.x*1.16f*1.16f+up.y*up.y*.92f*.92f+up.z*up.z*1.14f*1.14f)+.02f;}obstacles[i].position=new Vector3(pos.X,height,pos.Z);obstacles[i].rotation=rotation;}
                if(!render&&danger&&visible&&race.State==RaceState.Racing)foreach(Racer r in race.Cars){
                    if((r.Position-pos).Length<2.0f&&height-ground<2.5f&&r.HazardCooldown<=0&&!r.Finished){race.Hit(r,pos,race.Track.Level==2?9:6);Contacts++;}
                }
            }
        }
        static Texture2D Peel(bool normal){
            const int size=256;var texture=new Texture2D(size,size,TextureFormat.RGBA32,true,normal){name=normal?"Mandarin peel normal":"Mandarin peel colour",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float n=Mathf.PerlinNoise(x*.51f,y*.51f),pore=Mathf.Pow(Mathf.Max(0,(n-.53f)*2.1f),2);
                if(normal){float dx=Mathf.PerlinNoise((x+1)*.51f,y*.51f)-n,dy=Mathf.PerlinNoise(x*.51f,(y+1)*.51f)-n;Vector3 v=new Vector3(-dx*.8f,-dy*.8f,1).normalized;pixels[y*size+x]=new Color(v.x*.5f+.5f,v.y*.5f+.5f,v.z*.5f+.5f,1);}
                else pixels[y*size+x]=Color.Lerp(new Color(1,.54f,.10f),new Color(.72f,.28f,.035f),pore*.9f+n*.12f);
            }texture.SetPixels(pixels);texture.Apply();return texture;
        }
        static Transform MakePothole(Circuit track,int index,Transform parent){
            float station=track.Length*(.12f+index*.29f);V2 p=track.At(station)+track.Right(station)*(index%2==0?2.5f:-2.5f);Vector3 centre=new Vector3(p.X,track.Height(station)+.055f,p.Z);var g=new RaceGeometry();
            for(int j=0;j<48;j++){
                float a=j*Mathf.PI/24,b=(j+1)*Mathf.PI/24;Vector3 u=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)),v=new Vector3(Mathf.Cos(b),0,Mathf.Sin(b));
                Vector3 outerA=PitVertex(track,centre+u*(2.2f+.1f*Mathf.Sin(j*2.4f))),outerB=PitVertex(track,centre+v*(2.2f+.1f*Mathf.Sin((j+1)*2.4f))),innerA=PitVertex(track,centre+u*1.72f),innerB=PitVertex(track,centre+v*1.72f);
                g.Face(outerA,outerB,innerB,innerA,new Color(.25f,.22f,.17f),Vector3.up);g.Face(centre,innerA,innerB,centre,new Color(.055f,.065f,.052f),Vector3.up);
            }
            var hole=g.Build("Pothole "+index,parent);hole.transform.position=centre;
            foreach(var filter in hole.GetComponentsInChildren<MeshFilter>()){var mesh=filter.sharedMesh;var vertices=mesh.vertices;for(int k=0;k<vertices.Length;k++)vertices[k]-=centre;mesh.vertices=vertices;mesh.RecalculateBounds();}
            return hole.transform;
        }
        static Vector3 PitVertex(Circuit track,Vector3 point){float side,distance;float station=track.Nearest(new V2(point.x,point.z),out side,out distance);point.y=track.Height(station)+.055f;return point;}
        public static RaceHazards Create(Circuit track,Transform parent){
            var root=new GameObject("Moving obstacles");root.transform.SetParent(parent,false);var h=root.AddComponent<RaceHazards>();h.obstacles=new Transform[3];h.warnings=new Transform[3];h.potholes=new Transform[3];
            Texture2D peel=track.Level==2?Peel(false):null,normal=track.Level==2?Peel(true):null;
            for(int i=0;i<3;i++){
                var g=new RaceGeometry(track.Level==2);Color color=track.Level==0?new Color(.41f,.43f,.37f):track.Level==1?new Color(.83f,.17f,.12f):new Color(1,.51f,.08f);
                g.Sphere(Vector3.zero,track.Level==2?new Vector3(1.16f,.92f,1.14f):new Vector3(1.1f,1.05f,.97f),color,track.Level==0?8:track.Level==2?32:16);
                if(track.Level==1){g.Tube(new Vector3(0,.9f,0),new Vector3(.1f,1.4f,0),.1f,RaceGeometry.Bark);g.Sphere(new Vector3(.4f,1.2f,0),new Vector3(.4f,.1f,.2f),RaceGeometry.Leaf,6);}
                if(track.Level==2){g.Tube(new Vector3(0,.86f,0),new Vector3(.02f,1.02f,.01f),.13f,new Color(.24f,.27f,.08f),.08f);for(int j=0;j<5;j++){float a=j*Mathf.PI*.4f;g.Sphere(new Vector3(Mathf.Cos(a)*.1f,.89f,Mathf.Sin(a)*.1f),new Vector3(.11f,.025f,.08f),new Color(.28f,.32f,.09f),10);}}
                h.obstacles[i]=g.Build(track.Level==0?"Falling rock":track.Level==1?"Rolling apple":"Rolling mandarin",root.transform).transform;
                if(track.Level==2)foreach(var renderer in h.obstacles[i].GetComponentsInChildren<MeshRenderer>())if(renderer.sharedMaterial.color==color){renderer.sharedMaterial.color=Color.white;renderer.sharedMaterial.SetTexture("_BaseMap",peel);renderer.sharedMaterial.SetTexture("_BumpMap",normal);renderer.sharedMaterial.EnableKeyword("_NORMALMAP");renderer.sharedMaterial.SetFloat("_BumpScale",.5f);renderer.sharedMaterial.SetFloat("_Smoothness",.24f);}
                h.potholes[i]=MakePothole(track,i,root.transform);
                var warning=new RaceGeometry();for(int j=0;j<24;j++){float a=j*Mathf.PI/12,b=(j+1)*Mathf.PI/12;warning.Tube(new Vector3(Mathf.Cos(a)*1.7f,0,Mathf.Sin(a)*1.7f),new Vector3(Mathf.Cos(b)*1.7f,0,Mathf.Sin(b)*1.7f),.10f,new Color(1,.67f,.15f));}
                h.warnings[i]=warning.Build("Landing warning",root.transform).transform;
            }return h;
        }
    }
}

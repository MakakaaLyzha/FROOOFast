using UnityEngine;

namespace FroooFast
{
    public sealed class RaceHazards : MonoBehaviour
    {
        public Transform[] obstacles,warnings;
        Race race;
        public int Contacts {get;private set;}
        public void Bind(Race value){race=value;Contacts=0;UpdateHazards();}
        public void Step(){
            if(race==null)return;
            foreach(Racer r in race.Cars)r.SurfaceGrip=1;
            UpdateHazards();
        }
        void UpdateHazards(){
            if(race==null)return;
            for(int i=0;i<obstacles.Length;i++){
                float station=race.Track.Length*(.21f+i*.235f);V2 p=race.Track.At(station),right=race.Track.Right(station);
                float time=race.Time,ground=race.Track.Height(station),lateral=0,height=ground+1.05f;bool visible=true,danger=true;
                if(race.Track.Level==0){
                    float phase=(time+i*2.7f)%10;
                    bool warn=phase<2.8f;warnings[i].gameObject.SetActive(warn&&race.State==RaceState.Racing);
                    warnings[i].position=new Vector3(p.X,ground+.07f,p.Z);
                    visible=phase>=2.8f&&phase<6.7f;
                    float drop=Mathf.Clamp01((phase-2.8f)/1.1f);height+=18*(1-drop*drop);
                    lateral=phase>3.9f?(phase-3.9f)*4.8f:0;danger=phase>=3.65f&&phase<6.7f;
                }else {
                    warnings[i].gameObject.SetActive(false);
                    lateral=Mathf.Sin(time*(race.Track.Level==1?.65f:.45f)+i*2)*8.5f;
                }
                V2 pos=p+right*lateral;obstacles[i].gameObject.SetActive(visible);obstacles[i].position=new Vector3(pos.X,height,pos.Z);obstacles[i].rotation=Quaternion.Euler(time*65,0,time*38);
                if(danger&&visible&&race.State==RaceState.Racing)foreach(Racer r in race.Cars){
                    if((r.Position-pos).Length<2.0f&&height-ground<2.5f&&r.HazardCooldown<=0&&!r.Finished){race.Hit(r);Contacts++;}
                }
            }
        }
        public static RaceHazards Create(Circuit track,Transform parent){
            var root=new GameObject("Moving obstacles");root.transform.SetParent(parent,false);var h=root.AddComponent<RaceHazards>();h.obstacles=new Transform[3];h.warnings=new Transform[3];
            for(int i=0;i<3;i++){
                var g=new RaceGeometry();Color color=track.Level==0?new Color(.41f,.43f,.37f):track.Level==1?new Color(.83f,.17f,.12f):new Color(1,.51f,.08f);
                g.Sphere(Vector3.zero,new Vector3(1.1f,1.05f,.97f),color,track.Level==0?5:12);
                if(track.Level==1){g.Tube(new Vector3(0,.9f,0),new Vector3(.1f,1.4f,0),.1f,RaceGeometry.Bark);g.Sphere(new Vector3(.4f,1.2f,0),new Vector3(.4f,.1f,.2f),RaceGeometry.Leaf,6);}
                h.obstacles[i]=g.Build(track.Level==0?"Falling rock":track.Level==1?"Rolling apple":"Rolling orange",root.transform).transform;
                var warning=new RaceGeometry();for(int j=0;j<24;j++){float a=j*Mathf.PI/12,b=(j+1)*Mathf.PI/12;warning.Tube(new Vector3(Mathf.Cos(a)*1.7f,0,Mathf.Sin(a)*1.7f),new Vector3(Mathf.Cos(b)*1.7f,0,Mathf.Sin(b)*1.7f),.10f,new Color(1,.67f,.15f));}
                h.warnings[i]=warning.Build("Landing warning",root.transform).transform;
            }return h;
        }
    }
}

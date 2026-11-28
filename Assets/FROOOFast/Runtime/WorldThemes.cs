using UnityEngine;

namespace FroooFast
{
    public static class WorldThemes
    {
        static Vector3 V(float x,float y,float z){return new Vector3(x,y,z);}
        static readonly Color Wood=new Color(.48f,.30f,.16f),Green=new Color(.24f,.47f,.20f),White=new Color(.92f,.90f,.80f);
        public static GameObject MakeLevel(Circuit track){
            GameObject root=RaceGeometry.MakeWorld(track);var g=new RaceGeometry();
            var random=new System.Random(410+track.Level);
            for(int i=0;i<72;i++){
                float s=i*track.Length/72;V2 p=track.At(s)+track.Right(s)*((i%2==0?1:-1)*(17+(float)random.NextDouble()*22));
                if(RaceGeometry.RoadClearance(track,p,track.Level==2?15:5)<2)continue;
                Vector3 c=V(p.X,-.6f,p.Z);
                if(track.Level==0){
                    if(i%3==0){g.Tube(c,c+Vector3.up*8,.4f,Wood,.19f);for(int j=0;j<4;j++)g.Tube(c+Vector3.up*(2+j*1.6f),c+Vector3.up*(5+j*1.5f),3.6f-j*.55f,Green,0);RaceGeometry.TreesPlaced++;RaceGeometry.MinimumTreeClearance=Mathf.Min(RaceGeometry.MinimumTreeClearance,RaceGeometry.RoadClearance(track,p,5));}
                    else if(i%3==1){for(int j=0;j<3;j++)g.Sphere(c+V(j*1.2f,1,0),V(1.5f,1.4f,1.6f),new Color(.32f,.55f,.23f),7);}
                    else {g.Sphere(c,V(6,.12f,4),new Color(.12f,.34f,.29f),12);g.Sphere(c+V(1,.18f,0),V(1.2f,.05f,.9f),Green,8);}
                }else if(track.Level==1){
                    g.Sphere(c,V(6,.7f,4),Wood,8);
                    for(int j=0;j<5;j++){
                        Vector3 plant=c+V(-3+j*1.4f,.8f,(i%2)*1.4f);
                        if(i%3==0){g.Tube(plant,plant+Vector3.up*3.4f,.30f,new Color(.95f,.42f,.08f),.05f);for(int k=0;k<3;k++)g.Tube(plant+Vector3.up*3,plant+V(k-1,4.7f,.5f),.12f,Green,.02f);}
                        else {g.Tube(plant,plant+Vector3.up*3,.1f,Green);g.Sphere(plant+Vector3.up*3,V(.6f,.5f,.6f),new Color(.98f,.64f,.20f),8);for(int k=0;k<5;k++){float a=k*Mathf.PI*.4f;g.Sphere(plant+V(Mathf.Cos(a)*.7f,3,Mathf.Sin(a)*.7f),V(.6f,.18f,.4f),new Color(.87f,.34f,.47f),7);}}
                    }
                    if(i%7==0){g.Tube(c,c+Vector3.up*7,.6f,Wood,.25f);g.Sphere(c+Vector3.up*7,V(5,4,4),Green,9);for(int j=0;j<4;j++)g.Sphere(c+V(j-2,6,(j%2)*2),Vector3.one*.7f,new Color(.83f,.18f,.12f),8);}
                }else{
                    switch(i%4){
                        case 0: Cup(g,c);break;
                        case 1:g.Tube(c,c+Vector3.up*.4f,5,White);g.Tube(c+Vector3.up*.4f,c+Vector3.up*.8f,4.6f,new Color(.76f,.83f,.76f));g.Sphere(c+Vector3.up*1.5f,V(2.2f,1.2f,2),new Color(.9f,.16f,.18f),10);break;
                        case 2:g.Sphere(c+Vector3.up*2.8f,V(2.5f,3.5f,2.3f),new Color(.87f,.12f,.20f),12);for(int j=0;j<5;j++)g.Tube(c+V(0,6,0),c+V((j-2)*.7f,6.7f,.6f),.18f,Green,.02f);break;
                        default:g.Tube(c,c+V(1,0,13),.55f,new Color(.74f,.76f,.71f));for(int j=0;j<4;j++)g.Tube(c+V((j-1.5f)*.7f,0,-4),c+V((j-1.5f)*.7f,0,1),.17f,new Color(.74f,.76f,.71f));break;
                    }
                }
            }
            if(track.Level==0){
                for(int i=0;i<22;i++){float a=i*Mathf.PI*2/22;Vector3 c=V(20+Mathf.Cos(a)*210,-2,Mathf.Sin(a)*190);if(RaceGeometry.RoadClearance(track,new V2(c.x,c.z),22+i%3*6)<2)continue;g.Tube(c,c+Vector3.up*(35+i%4*12),22+i%3*6,new Color(.37f,.43f,.36f),0);g.Tube(c+Vector3.up*(27+i%4*12),c+Vector3.up*(35+i%4*12),5,White,0);}
            }else if(track.Level==1){
                for(int i=-8;i<=8;i++){g.Tube(V(i*20,-1,-160),V(i*20,14,-160),1.3f,Wood,.8f);g.Tube(V(i*20,6,-160),V(i*20+20,6,-160),.7f,Wood);g.Tube(V(i*20,11,-160),V(i*20+20,11,-160),.7f,Wood);}
            }else{
                for(int i=-15;i<16;i++)g.Face(V(-230,-1.55f,i*14),V(230,-1.55f,i*14),V(230,-1.55f,i*14+.18f),V(-230,-1.55f,i*14+.18f),Wood,Vector3.up);
                g.Face(V(-250,-2,-180),V(-250,100,-180),V(260,100,-180),V(260,-2,-180),new Color(.85f,.78f,.64f),Vector3.forward);
                for(int i=0;i<5;i++){float x=-190+i*90;g.Face(V(x,35,-179),V(x+65,35,-179),V(x+65,90,-179),V(x,90,-179),new Color(.65f,.83f,.87f),Vector3.forward);g.Tube(V(x+32,35,-178),V(x+32,90,-178),1.3f,White);}
            }
            g.Build("Landscape and themed props",root.transform);return root;
        }
        static void Cup(RaceGeometry g,Vector3 c){
            g.Tube(c,c+Vector3.up*7,3.2f,White,3.8f);g.Tube(c+Vector3.up*7.02f,c+Vector3.up*7.05f,3.25f,new Color(.24f,.12f,.06f));
            for(int j=0;j<12;j++){float a=j*Mathf.PI*2/12,b=(j+1)*Mathf.PI*2/12;g.Tube(c+V(4+Mathf.Cos(a)*1.9f,3.5f+Mathf.Sin(a)*2.3f,0),c+V(4+Mathf.Cos(b)*1.9f,3.5f+Mathf.Sin(b)*2.3f,0),.55f,White);}
        }
        public static GameObject MakeLobby(){
            var g=new RaceGeometry();g.Face(V(-80,-.8f,-80),V(-80,-.8f,80),V(80,-.8f,80),V(80,-.8f,-80),new Color(.17f,.35f,.29f),Vector3.up);
            for(int j=0;j<26;j++){float z=-10+j*.8f;g.Face(V(-12,0,z),V(12,0,z),V(12,0,z+.73f),V(-12,0,z+.73f),new Color(.48f+j%3*.025f,.33f,.19f),Vector3.up);}
            foreach(float x in new[]{-10f,10f})foreach(float z in new[]{-6f,9f})g.Tube(V(x,-1,z),V(x,7,z),.35f,Wood);
            for(int j=0;j<18;j++){float x=-10+j*1.2f;g.Tube(V(x,0,10),V(x,7,10),.55f,Wood);}
            g.Face(V(-12,7,-8),V(0,10,-8),V(0,10,12),V(-12,7,12),new Color(.46f,.24f,.17f),V(-1,1,0));g.Face(V(0,10,-8),V(12,7,-8),V(12,7,12),V(0,10,12),new Color(.57f,.30f,.20f),V(1,1,0));
            // Workbench, tool rack, spare tyres and swamp foliage stay static.
            g.Face(V(-8,2.8f,7),V(8,2.8f,7),V(8,2.8f,9),V(-8,2.8f,9),RaceGeometry.Cream,Vector3.up);
            for(int i=0;i<8;i++){float x=-7+i*2;g.Tube(V(x,4,9.35f),V(x+.3f,5.5f,9.35f),.12f,RaceGeometry.Metal);g.Sphere(V(x+.3f,5.6f,9.35f),V(.33f,.23f,.15f),RaceGeometry.Metal,7);}
            for(int i=0;i<20;i++){float a=i*Mathf.PI*2/20;Vector3 c=V(Mathf.Cos(a)*24,-.6f,Mathf.Sin(a)*24);g.Tube(c,c+Vector3.up*7,.4f,Wood);g.Sphere(c+Vector3.up*7,V(4,3,4),Green,8);g.Sphere(c+V(2,.1f,1),V(3,.08f,2),new Color(.33f,.53f,.25f),8);}
            for(int i=0;i<3;i++)g.Tube(V(7,.1f+i*.7f,5),V(7,.7f+i*.7f,5),1.2f,new Color(.08f,.11f,.11f));
            var root=g.Build("Swamp workshop lobby");root.transform.position=V(650,0,0);return root;
        }
        public static GameObject MakeFrog(int outfit,Transform parent,bool standing){
            var g=new RaceGeometry();Color skin=new Color(.42f,.72f,.16f),dark=new Color(.06f,.11f,.07f),cloth=outfit==0?new Color(.97f,.4f,.12f):outfit==1?new Color(.20f,.45f,.68f):new Color(.8f,.65f,.21f);
            Vector3 hip=V(0,standing?1.05f:.2f,0),head=hip+V(0,1.15f,-.08f);
            g.Sphere(hip+V(0,.3f,0),V(.43f,.65f,.34f),skin);g.Sphere(hip+V(0,.3f,-.29f),V(.29f,.46f,.08f),new Color(.80f,.85f,.39f));g.Sphere(head,V(.58f,.43f,.44f),skin);
            foreach(float side in new[]{-1f,1f}){
                Vector3 eye=head+V(side*.32f,.32f,-.21f);g.Sphere(eye,V(.24f,.27f,.23f),skin);g.Sphere(eye+V(0,.01f,-.15f),V(.17f,.18f,.09f),White);g.Sphere(eye+V(0,.01f,-.22f),V(.09f,.12f,.035f),dark);g.Sphere(eye+V(-.03f,.07f,-.25f),Vector3.one*.035f,Color.white,6);
                Vector3 knee=hip+V(side*.35f,-.35f,.12f),foot=V(side*.4f,.12f,-.19f);if(standing){g.Tube(hip+V(side*.2f,0,0),knee,.18f,skin);g.Tube(knee,foot+V(0,.13f,0),.13f,skin);g.Sphere(foot,V(.28f,.12f,.40f),skin);}
                Vector3 shoulder=hip+V(side*.35f,.7f,0),elbow=hip+V(side*.64f,.30f,-.10f),hand=hip+V(side*(side>0?1.04f:.49f),side>0?.85f:.1f,-.25f);g.Tube(shoulder,elbow,.12f,skin);g.Tube(elbow,hand,.10f,skin);g.Sphere(hand,V(.19f,.09f,.17f),skin);
            }
            g.Tube(head+V(-.25f,-.12f,-.42f),head+V(.25f,-.12f,-.42f),.025f,dark);g.Sphere(hip+V(0,.9f,0),V(.45f,.10f,.35f),cloth);
            if(outfit==1){g.Tube(head+V(0,.38f,0),head+V(0,.55f,0),.53f,cloth,.4f);g.Sphere(head+V(0,.4f,-.39f),V(.56f,.055f,.30f),cloth);}
            if(outfit==2)foreach(float x in new[]{-.32f,.32f})g.Sphere(head+V(x,.32f,-.40f),V(.23f,.18f,.045f),new Color(.12f,.22f,.24f));
            return g.Build("Frog outfit "+outfit,parent);
        }
    }
}

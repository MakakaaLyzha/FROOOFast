using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FroooFast
{
    /// <summary>Original, deterministic meshes. Static scenery is batched by material.</summary>
    public sealed class RaceGeometry
    {
        sealed class Part { public List<Vector3> Vertices=new List<Vector3>();public List<int> Indices=new List<int>();public Color Color; }
        readonly Dictionary<Color,Part> parts=new Dictionary<Color,Part>();
        public static readonly Color Bark=new Color(.43f,.30f,.17f),Leaf=new Color(.35f,.60f,.28f),Cream=new Color(.91f,.86f,.65f),Metal=new Color(.55f,.64f,.65f);
        public static int TreesPlaced;
        public static float MinimumTreeClearance,GarageClearance;
        public static float RoadClearance(Circuit track,V2 point,float radius){float side,distance;track.Nearest(point,out side,out distance);return distance-Circuit.HalfWidth-radius;}
        static bool FreeOfRoad(Circuit track,V2 point,float radius){return RoadClearance(track,point,radius)>=1.8f;}
        public void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color,Vector3 normal){
            if(Vector3.Dot(Vector3.Cross(b-a,c-a),normal)<0){Vector3 swap=b;b=d;d=swap;}
            Part p;if(!parts.TryGetValue(color,out p)){p=new Part{Color=color};parts.Add(color,p);}
            int n=p.Vertices.Count;p.Vertices.AddRange(new[]{a,b,c,d});p.Indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
        }
        public void Sphere(Vector3 center,Vector3 size,Color color,int detail=12){
            for(int i=0;i<detail;i++)for(int j=0;j<detail*2;j++){
                Vector3 a=SpherePoint(i,j,detail),b=SpherePoint(i+1,j,detail),c=SpherePoint(i+1,j+1,detail),d=SpherePoint(i,j+1,detail);
                Vector3 normal=(a+b+c+d).normalized;
                Face(center+Vector3.Scale(a,size),center+Vector3.Scale(b,size),center+Vector3.Scale(c,size),center+Vector3.Scale(d,size),color,normal);
            }
        }
        static Vector3 SpherePoint(int i,int j,int detail){float a=i*Mathf.PI/detail,b=j*Mathf.PI/detail;return new Vector3(Mathf.Sin(a)*Mathf.Cos(b),Mathf.Cos(a),Mathf.Sin(a)*Mathf.Sin(b));}
        public void Tube(Vector3 a,Vector3 b,float radius,Color color,float endRadius=-1){
            if(endRadius<0)endRadius=radius;Vector3 up=(b-a).normalized,right=Vector3.Cross(up,Mathf.Abs(up.z)>.9f?Vector3.right:Vector3.forward).normalized,forward=Vector3.Cross(up,right);
            for(int i=0;i<12;i++){float t=i*Mathf.PI/6,u=(i+1)*Mathf.PI/6;Vector3 r=right*Mathf.Cos(t)+forward*Mathf.Sin(t),s=right*Mathf.Cos(u)+forward*Mathf.Sin(u);
                Face(a+r*radius,b+r*endRadius,b+s*endRadius,a+s*radius,color,(r+s).normalized);
                Face(b,b+s*endRadius,b+r*endRadius,b,color,up);
            }
        }
        public GameObject Build(string name,Transform parent=null){
            GameObject root=new GameObject(name);if(parent!=null)root.transform.SetParent(parent,false);
            foreach(Part p in parts.Values){GameObject child=new GameObject("Mesh");child.transform.SetParent(root.transform,false);Mesh mesh=new Mesh{name=name+" geometry",indexFormat=IndexFormat.UInt32};mesh.SetVertices(p.Vertices);mesh.SetTriangles(p.Indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
                child.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=child.AddComponent<MeshRenderer>();var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=p.Color,name=name+" material"};material.SetFloat("_Smoothness",.3f);renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.On;}
            return root;
        }
        static Vector3 V(float x,float y,float z){return new Vector3(x,y,z);}
        static Vector3 World(V2 point,float y){return V(point.X,y,point.Z);}
        void Ribbon(Circuit track,float start,float end,float left,float right,float height,Color color){
            V2 a=track.At(start),b=track.At(end),ra=track.Right(start),rb=track.Right(end);
            Face(World(a+ra*left,track.Height(start)+height),World(a+ra*right,track.Height(start)+height),World(b+rb*right,track.Height(end)+height),World(b+rb*left,track.Height(end)+height),color,Vector3.up);
        }
        public static GameObject MakeWorld(Circuit track){
            TreesPlaced=0;MinimumTreeClearance=float.MaxValue;GarageClearance=0;
            RaceGeometry g=new RaceGeometry();
            g.Face(V(-600,-1.6f,-600),V(-600,-1.6f,600),V(600,-1.6f,600),V(600,-1.6f,-600),new Color(.25f,.49f,.43f),Vector3.up);
            g.Sphere(V(30,-3,0),V(235,1.8f,205),new Color(.43f,.55f,.28f),16);
            for(int i=0;i<track.Count;i++){
                float a=track.Distances[i],b=track.Distances[i+1];g.Ribbon(track,a,b,-8.2f,8.2f,-.08f,new Color(.64f,.53f,.33f));g.Ribbon(track,a,b,-6.8f,6.8f,0,new Color(.26f,.32f,.30f));
                Color curb=i%4<2?new Color(.90f,.83f,.62f):new Color(.69f,.40f,.33f);
                g.Ribbon(track,a,b,-7.3f,-6.5f,.03f,curb);g.Ribbon(track,a,b,6.5f,7.3f,.03f,curb);
                if((int)(a/5)%3==0)g.Ribbon(track,a,b,-.07f,.07f,.02f,Cream);
                if(i%4==0)foreach(int side in new[]{-1,1}){V2 p=track.At(a)+track.Right(a)*(side*8.4f),q=track.At(a+7)+track.Right(a+7)*(side*8.4f);float y=track.Height(a);
                    g.Tube(World(p,y-.3f),World(p,y+1.2f),.13f,Bark,.1f);g.Tube(World(p,y+.7f),World(q,track.Height(a+7)+.7f),.09f,new Color(.61f,.46f,.26f));}
            }
            // One rigid rectangle perpendicular to the straight, not bent spline strips.
            V2 start=track.At(0),forward=track.Tangent(0),right=track.Right(0);
            for(int row=0;row<3;row++)for(int col=0;col<14;col++){
                float a=-1.05f+row*.7f,b=a+.7f,l=-6.5f+col*13f/14,r=l+13f/14,y=track.Height(0)+.045f;
                g.Face(World(start+forward*a+right*l,y),World(start+forward*a+right*r,y),World(start+forward*b+right*r,y),World(start+forward*b+right*l,y),(row+col)%2==0?Color.white:new Color(.1f,.15f,.14f),Vector3.up);
            }
            System.Random random=new System.Random(45);
            for(int i=0;i<track.Count;i+=5)foreach(int side in new[]{-1,1}){
                float s=track.Distances[i];V2 p=track.At(s)+track.Right(s)*(side*(13+(float)random.NextDouble()*13));
                if(i%15==0){float height=6+(float)random.NextDouble()*4;if(FreeOfRoad(track,p,5.8f)){g.Tree(p,height);TreesPlaced++;MinimumTreeClearance=Math.Min(MinimumTreeClearance,RoadClearance(track,p,5.8f));}}
                else {float height=2+(float)random.NextDouble()*2;if(FreeOfRoad(track,p,1.2f))g.Reeds(p,height);}
                if(i%10==0)g.Sphere(World(p,-.9f),V(5,.7f,4),new Color(.43f,.59f,.29f),8);
            }
            for(int i=0;i<85;i++){
                V2 p=new V2(-190+(float)random.NextDouble()*440,-195+(float)random.NextDouble()*390);float side,dist;track.Nearest(p,out side,out dist);if(dist<12)continue;
                g.Sphere(World(p,-.65f),V(1.9f,.07f,1.5f),new Color(.32f,.56f,.27f),8);
                if(i%3==0){for(int j=0;j<5;j++){float a=j*Mathf.PI*.4f;g.Sphere(World(p,-.4f)+V(Mathf.Cos(a)*.26f,0,Mathf.Sin(a)*.26f),V(.34f,.22f,.18f),new Color(.96f,.72f,.74f),6);}g.Sphere(World(p,-.2f),V(.15f,.12f,.15f),new Color(.98f,.77f,.24f),6);}
            }
            for(int i=0;i<18;i++){float s=i*track.Length/18;V2 p=track.At(s)+track.Right(s)*(i%2==0?15:-15);if(!FreeOfRoad(track,p,1.6f))continue;g.Tube(World(p,-.7f),World(p,.8f),.3f,Cream,.25f);g.Sphere(World(p,1),V(1.4f,.56f,1.4f),new Color(.8f,.36f,.3f),10);g.Sphere(World(p,1.49f)+V(.4f,0,0),V(.23f,.06f,.23f),Cream,6);}
            // Garage built from posts, planked platform and a pitched roof, no block placeholders.
            V2 garage=new V2();bool garagePlaced=false;
            for(float offset=26;offset<=100;offset+=4){V2 candidate=track.At(-25)+track.Right(-25)*-offset;if(!FreeOfRoad(track,candidate,10))continue;garage=candidate;garagePlaced=true;break;}
            if(!garagePlaced)throw new InvalidOperationException("No safe roadside garage position.");
            GarageClearance=RoadClearance(track,garage,10);float gx=garage.X,gz=garage.Z;
            for(int i=0;i<8;i++)g.Tube(V(gx-6+i*1.7f,-1,gz+5),V(gx-6+i*1.7f,4,gz+5),.24f,Bark);
            foreach(float x in new[]{gx-6,gx+6})g.Tube(V(x,-1,gz-4),V(x,4,gz-4),.3f,Bark);
            g.Face(V(gx-7,4,gz-5),V(gx,6.4f,gz-5),V(gx,6.4f,gz+6),V(gx-7,4,gz+6),new Color(.65f,.4f,.27f),V(-1,1,0));
            g.Face(V(gx,6.4f,gz-5),V(gx+7,4,gz-5),V(gx+7,4,gz+6),V(gx,6.4f,gz+6),new Color(.54f,.34f,.23f),V(1,1,0));
            for(int i=0;i<16;i++)g.Face(V(gx-6,.1f,gz-4+i*.6f),V(gx+6,.1f,gz-4+i*.6f),V(gx+6,.1f,gz-3.45f+i*.6f),V(gx-6,.1f,gz-3.45f+i*.6f),new Color(.59f,.43f,.25f),Vector3.up);
            GameObject world=g.Build("Swamp circuit");
            MakeGate(track,world.transform);
            foreach(var filter in world.GetComponentsInChildren<MeshFilter>())filter.gameObject.AddComponent<MeshCollider>().sharedMesh=filter.sharedMesh;
            return world;
        }
        void Tree(V2 p,float height){
            Tube(World(p,-1),World(p,height-1),.48f,Bark,.24f);Sphere(World(p,height-1),V(3.7f,3,3.4f),Leaf,8);Sphere(World(p,height)+V(-2,0,.6f),V(2.6f,2.6f,2.7f),new Color(.44f,.66f,.31f),8);Sphere(World(p,height+1)+V(1.6f,0,-1),V(2.7f,2.3f,2.5f),new Color(.51f,.69f,.34f),8);
        }
        void Reeds(V2 p,float height){for(int j=0;j<3;j++){Vector3 v=World(p,-.8f)+V((j-1)*.4f,0,(j%2)*.35f);Tube(v,v+Vector3.up*height,.06f,new Color(.49f,.6f,.25f),.03f);Sphere(v+Vector3.up*(height-.1f),V(.15f,.48f,.15f),new Color(.37f,.27f,.16f),6);}}
        static void MakeGate(Circuit track,Transform parent){
            RaceGeometry g=new RaceGeometry();g.Tube(V(-7.7f,0,0),V(-7.7f,6.5f,0),.32f,Bark);g.Tube(V(7.7f,0,0),V(7.7f,6.5f,0),.32f,Bark);g.Tube(V(-8,6.1f,0),V(8,6.1f,0),.25f,Bark);
            g.Face(V(-7,4.5f,.07f),V(7,4.5f,.07f),V(7,6,.07f),V(-7,6,.07f),new Color(.19f,.39f,.25f),Vector3.forward);
            g.Face(V(7,4.5f,-.07f),V(-7,4.5f,-.07f),V(-7,6,-.07f),V(7,6,-.07f),new Color(.19f,.39f,.25f),Vector3.back);
            foreach(float x in new[]{-8.7f,8.7f}){g.Sphere(V(x,5,0),V(.7f,1,.7f),new Color(.95f,.5f,.65f));g.Sphere(V(x+1,4,.3f),V(.6f,.85f,.6f),new Color(.99f,.76f,.24f));}
            GameObject gate=g.Build("Start and finish gate",parent);gate.transform.position=World(track.At(0),track.Height(0));gate.transform.rotation=Quaternion.Euler(0,-Maths.Heading(track.Tangent(0))*Mathf.Rad2Deg,0);
            foreach(int side in new[]{1}){
                GameObject label=new GameObject("FROOOFAST sign");label.transform.SetParent(gate.transform,false);label.transform.localPosition=V(0,5.24f,side*.09f);label.transform.localRotation=Quaternion.Euler(0,180,0);label.transform.localScale=Vector3.one;
                var text=label.AddComponent<TextMesh>();text.text="FROOOFAST / START";text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;text.fontSize=66;text.characterSize=.18f;text.color=Cream;text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.GetComponent<MeshRenderer>().sharedMaterial=text.font.material;
            }
        }
        public static GameObject MakeCar(Color paint,Transform parent){
            RaceGeometry g=new RaceGeometry();
            // Original low-poly Yaris-inspired five-door hatchback: short nose and upright hatch.
            float[][] rings={new[]{-1.92f,.60f,.20f,.71f},new[]{-1.73f,.88f,.29f,.75f},new[]{-1.05f,.94f,.36f,.79f},new[]{.85f,.95f,.39f,.81f},new[]{1.55f,.90f,.28f,.76f},new[]{1.80f,.72f,.16f,.68f}};
            for(int k=0;k<rings.Length-1;k++)for(int j=0;j<20;j++){
                float a=j*Mathf.PI/10,b=(j+1)*Mathf.PI/10;Vector3 p=Ring(rings[k],a),q=Ring(rings[k+1],a),r=Ring(rings[k+1],b),s=Ring(rings[k],b);g.Face(p,q,r,s,paint,V(Mathf.Cos(a),Mathf.Sin(a),0));
            }
            foreach(int end in new[]{0,rings.Length-1})for(int j=0;j<20;j++){
                float a=j*Mathf.PI/10,b=(j+1)*Mathf.PI/10;float[] r=rings[end];Vector3 center=V(0,r[3],r[0]);
                g.Face(center,Ring(r,a),Ring(r,b),center,paint,end==0?Vector3.back:Vector3.forward);
            }
            g.Sphere(V(0,1.96f,.28f),V(.84f,.105f,.90f),paint);
            Color glass=new Color(.2f,.35f,.37f),dark=new Color(.1f,.15f,.15f);
            g.Face(V(-.87f,1.12f,-1.05f),V(.87f,1.12f,-1.05f),V(.73f,1.90f,-.43f),V(-.73f,1.90f,-.43f),glass,Vector3.back);
            g.Face(V(-.81f,1.26f,1.61f),V(-.73f,1.90f,1.02f),V(.73f,1.90f,1.02f),V(.81f,1.26f,1.61f),glass,Vector3.forward);
            g.Face(V(-.81f,.77f,1.835f),V(.81f,.77f,1.835f),V(.81f,1.26f,1.63f),V(-.81f,1.26f,1.63f),paint,Vector3.forward);
            foreach(float side in new[]{-1f,1f}){
                g.Face(V(side*.89f,1.13f,-.97f),V(side*.74f,1.90f,-.40f),V(side*.74f,1.90f,.98f),V(side*.86f,1.23f,1.51f),glass,Vector3.right*side);
                g.Tube(V(side*.89f,1.13f,.23f),V(side*.74f,1.90f,.23f),.042f,paint);
                g.Tube(V(side*.86f,1.23f,1.51f),V(side*.74f,1.90f,.98f),.055f,paint);
                g.Sphere(V(side*1.02f,1.24f,-.79f),V(.16f,.10f,.19f),paint);
                g.Sphere(V(side*.96f,.80f,.04f),V(.016f,.022f,1.34f),dark);
                foreach(float z in new[]{-.34f,.71f})g.Sphere(V(side*.96f,1.12f,z),V(.022f,.025f,.11f),Metal);
                foreach(float z in new[]{-1.18f,1.19f}){
                    g.Tube(V(side*.86f,.40f,z),V(side*1.15f,.40f,z),.39f,dark);
                    g.Tube(V(side*1.16f,.40f,z),V(side*1.18f,.40f,z),.25f,Metal);
                    g.Sphere(V(side*1.20f,.40f,z),V(.025f,.09f,.09f),dark,8);
                }
            }
            g.Sphere(V(0,.55f,1.76f),V(.78f,.09f,.10f),paint);g.Sphere(V(0,.53f,-1.84f),V(.78f,.09f,.10f),paint);
            g.Sphere(V(0,.66f,-1.925f),V(.54f,.14f,.025f),dark);
            foreach(float x in new[]{-.69f,.69f}){g.Sphere(V(x,1.20f,1.75f),V(.115f,.27f,.055f),new Color(.85f,.13f,.19f));g.Sphere(V(x,1.00f,-1.73f),V(.23f,.115f,.08f),new Color(1,.96f,.76f));}
            g.Face(V(-.26f,.82f,1.845f),V(.26f,.82f,1.845f),V(.26f,1.03f,1.845f),V(-.26f,1.03f,1.845f),dark,Vector3.forward);
            // Small chrome badge and a rear wiper make the hatchback silhouette readable.
            g.Sphere(V(0,1.15f,1.70f),V(.065f,.045f,.025f),Metal,8);
            g.Tube(V(-.32f,1.31f,1.585f),V(.32f,1.31f,1.585f),.015f,dark);
            // Frog leans out of the driver's window. Separate anatomy, eyes and orange scarf.
            Vector3 head=V(-.87f,1.69f,-.22f);Color skin=new Color(.44f,.76f,.17f);
            g.Sphere(head,V(.33f,.29f,.30f),skin);g.Sphere(head+V(0,-.28f,.05f),V(.26f,.3f,.25f),skin);
            foreach(float x in new[]{-.17f,.17f}){g.Sphere(head+V(x,.24f,-.04f),V(.15f,.16f,.14f),skin);g.Sphere(head+V(x,.25f,-.15f),V(.1f,.11f,.05f),Cream);g.Sphere(head+V(x,.25f,-.19f),V(.046f,.075f,.027f),dark);}
            Color orange=new Color(.97f,.43f,.13f);g.Sphere(head+V(0,-.19f,0),V(.34f,.08f,.3f),orange);g.Sphere(head+V(-.2f,-.15f,.33f),V(.13f,.06f,.4f),orange);
            return g.Build("Toyota Yaris - frog hatchback",parent);
        }
        static Vector3 Ring(float[] r,float angle){float x=Mathf.Cos(angle),y=Mathf.Sin(angle);return V(Mathf.Sign(x)*Mathf.Pow(Mathf.Abs(x),.55f)*r[1],r[3]+Mathf.Sign(y)*Mathf.Pow(Mathf.Abs(y),.55f)*r[2],r[0]);}
    }
}


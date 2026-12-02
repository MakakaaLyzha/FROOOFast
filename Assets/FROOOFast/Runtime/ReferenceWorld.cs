using UnityEngine;

namespace FroooFast
{
    /// <summary>Playable reference compositions. Static meshes are grouped by material.</summary>
    public static class ReferenceWorld
    {
        static Vector3 V(float x,float y,float z){return new Vector3(x,y,z);}
        static readonly Color Timber=new Color(.63f,.39f,.18f),Cream=new Color(.96f,.91f,.77f),Green=new Color(.26f,.48f,.18f),Steel=new Color(.72f,.77f,.77f),Dark=new Color(.11f,.15f,.14f);
        static Vector3 At(Circuit t,float s,float side=0,float up=0){V2 p=t.At(s)+t.Right(s)*side;return V(p.X,t.Height(s)+up,p.Z);}
        static void Box(RaceGeometry g,Vector3 c,Vector3 size,Color color){
            Vector3 a=c-size*.5f,b=c+size*.5f;
            g.Face(V(a.x,b.y,a.z),V(a.x,b.y,b.z),V(b.x,b.y,b.z),V(b.x,b.y,a.z),color,Vector3.up);
            g.Face(V(a.x,a.y,a.z),V(b.x,a.y,a.z),V(b.x,a.y,b.z),V(a.x,a.y,b.z),color,Vector3.down);
            g.Face(V(a.x,a.y,a.z),V(a.x,b.y,a.z),V(b.x,b.y,a.z),V(b.x,a.y,a.z),color,Vector3.back);
            g.Face(V(b.x,a.y,b.z),V(b.x,b.y,b.z),V(a.x,b.y,b.z),V(a.x,a.y,b.z),color,Vector3.forward);
            g.Face(V(a.x,a.y,b.z),V(a.x,b.y,b.z),V(a.x,b.y,a.z),V(a.x,a.y,a.z),color,Vector3.left);
            g.Face(V(b.x,a.y,a.z),V(b.x,b.y,a.z),V(b.x,b.y,b.z),V(b.x,a.y,b.z),color,Vector3.right);
        }
        static void Ring(RaceGeometry g,Vector3 c,float radius,float thickness,Color color,bool vertical=false){
            Vector3 axis=vertical?Vector3.forward:Vector3.up;
            for(int i=0;i<32;i++){float a=i*Mathf.PI/16,b=(i+1)*Mathf.PI/16;Vector3 p=vertical?V(Mathf.Cos(a),Mathf.Sin(a),0):V(Mathf.Cos(a),0,Mathf.Sin(a));Vector3 q=vertical?V(Mathf.Cos(b),Mathf.Sin(b),0):V(Mathf.Cos(b),0,Mathf.Sin(b));
                for(int j=0;j<8;j++){float u=j*Mathf.PI/4,v=(j+1)*Mathf.PI/4;g.Face(c+p*(radius+Mathf.Cos(u)*thickness)+axis*Mathf.Sin(u)*thickness,c+q*(radius+Mathf.Cos(u)*thickness)+axis*Mathf.Sin(u)*thickness,c+q*(radius+Mathf.Cos(v)*thickness)+axis*Mathf.Sin(v)*thickness,c+p*(radius+Mathf.Cos(v)*thickness)+axis*Mathf.Sin(v)*thickness,color,(p+q)*Mathf.Cos((u+v)/2)+axis*2*Mathf.Sin((u+v)/2));}
            }
        }
        static void Lathe(RaceGeometry g,Vector3 c,Vector2[] profile,Color color){
            const int count=48;
            for(int row=0;row<profile.Length-1;row++)for(int i=0;i<count;i++){
                float a=i*Mathf.PI*2/count,b=(i+1)*Mathf.PI*2/count;Vector2 p=profile[row],q=profile[row+1];
                g.Face(c+V(Mathf.Cos(a)*p.x,p.y,Mathf.Sin(a)*p.x),c+V(Mathf.Cos(a)*q.x,q.y,Mathf.Sin(a)*q.x),c+V(Mathf.Cos(b)*q.x,q.y,Mathf.Sin(b)*q.x),c+V(Mathf.Cos(b)*p.x,p.y,Mathf.Sin(b)*p.x),color,V(Mathf.Cos((a+b)/2)*(q.y-p.y),p.x-q.x,Mathf.Sin((a+b)/2)*(q.y-p.y)));
            }
        }
        static void Label(Transform parent,string text,Vector3 p,float size,Color color,float yaw=0){
            var go=new GameObject(text);go.transform.SetParent(parent,false);go.transform.localPosition=p;go.transform.localRotation=Quaternion.Euler(0,yaw,0);
            var tm=go.AddComponent<TextMesh>();tm.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");tm.text=text;tm.anchor=TextAnchor.MiddleCenter;tm.alignment=TextAlignment.Center;tm.fontSize=72;tm.characterSize=size;tm.color=color;go.GetComponent<MeshRenderer>().sharedMaterial=tm.font.material;
        }
        public static Material WoodMaterial(Color color){var m=new Material(Shader.Find("FROOOFast/Timber")){name="Warm timber grain",color=color};return m;}
        static GameObject Wood(RaceGeometry g,string name,Transform parent){var go=g.Build(name,parent);foreach(var r in go.GetComponentsInChildren<MeshRenderer>()){r.sharedMaterial=WoodMaterial(r.sharedMaterial.color);r.sharedMaterial.SetFloat("_AlongX",name.Contains("Workshop")?1:0);}return go;}
        static void MirrorX(GameObject root){foreach(var filter in root.GetComponentsInChildren<MeshFilter>()){Mesh mesh=filter.sharedMesh;var vertices=mesh.vertices;var normals=mesh.normals;var indices=mesh.triangles;for(int i=0;i<vertices.Length;i++){vertices[i].x=-vertices[i].x;normals[i].x=-normals[i].x;}for(int i=0;i<indices.Length;i+=3){int swap=indices[i];indices[i]=indices[i+2];indices[i+2]=swap;}mesh.vertices=vertices;mesh.normals=normals;mesh.triangles=indices;mesh.RecalculateBounds();}}
        static void Lily(RaceGeometry g,Vector3 p,float size,bool flower){
            g.Sphere(p,V(size,.045f,size*.78f),new Color(.35f,.55f,.16f),14);
            if(flower){for(int j=0;j<8;j++){float a=j*Mathf.PI/4;g.Sphere(p+V(Mathf.Cos(a)*.26f,.16f,Mathf.Sin(a)*.26f)*size,V(.30f,.11f,.12f)*size,new Color(.97f,.67f,.72f),10);}g.Sphere(p+V(0,.21f,0)*size,V(.15f,.1f,.15f)*size,new Color(1,.76f,.18f),10);}
        }
        static void Tyre(RaceGeometry g,Vector3 p,float size){Ring(g,p,size,size*.3f,Dark,true);Ring(g,p,size*.69f,size*.06f,new Color(.27f,.31f,.29f),true);for(int j=0;j<20;j++){float a=j*Mathf.PI/10;g.Sphere(p+V(Mathf.Cos(a),Mathf.Sin(a),0)*size,V(.1f,.1f,.36f)*size,new Color(.18f,.21f,.20f),5);}}
        static void Leaf(RaceGeometry g,Vector3 start,Vector3 end,float width){
            Vector3 side=Vector3.Cross(end-start,Vector3.up).normalized,lastLeft=start,lastRight=start;
            for(int i=1;i<=8;i++){float t=i/8f;Vector3 centre=Vector3.Lerp(start,end,t)+Vector3.up*Mathf.Sin(t*Mathf.PI)*width*.5f;float w=Mathf.Sin(t*Mathf.PI)*width;Vector3 left=centre-side*w,right=centre+side*w;g.Face(lastLeft,lastRight,right,left,Green,Vector3.up);g.Face(left,right,lastRight,lastLeft,Green,Vector3.down);g.Tube((lastLeft+lastRight)*.5f,centre,.035f,new Color(.48f,.63f,.22f));lastLeft=left;lastRight=right;}
        }
        public static GameObject MakeLobby(){
            var root=new GameObject("Swamp workshop lobby");root.transform.position=V(650,0,0);
            var wood=new RaceGeometry();var props=new RaceGeometry();var nature=new RaceGeometry();
            // Foreground apron and workshop behind the car. The right half opens onto water.
            for(int j=0;j<38;j++){float z=-16+j*.8f;Box(wood,V(-1,-.16f,z),V(24,.30f,.75f),j%2==0?Timber:new Color(.54f,.34f,.16f));}
            for(int j=0;j<20;j++)Box(wood,V(-6+j*.62f,2.6f,-11),V(.57f,5.4f,.2f),new Color(.37f,.27f,.15f));
            foreach(float x in new[]{-11.6f,.7f}){wood.Tube(V(x,-1,-4.3f),V(x,5.8f,-4.3f),.22f,Timber);wood.Tube(V(x,-1,-11),V(x,5.8f,-11),.22f,Timber);}
            wood.Face(V(-12.8f,5.2f,-3),V(-5.5f,7.6f,-3),V(-5.5f,7.6f,-12.4f),V(-12.8f,5.2f,-12.4f),Timber,V(-1,2,0));
            wood.Face(V(-5.5f,7.6f,-3),V(2,5.2f,-3),V(2,5.2f,-12.4f),V(-5.5f,7.6f,-12.4f),Timber,V(1,2,0));
            wood.Tube(V(-12.3f,5.1f,-3.1f),V(1.6f,5.1f,-3.1f),.19f,Timber);
            Box(wood,V(-5.5f,1.7f,-9.2f),V(9.4f,.28f,1.5f),Timber);
            foreach(float x in new[]{-9.5f,-1.5f})foreach(float z in new[]{-9.8f,-8.6f})wood.Tube(V(x,.1f,z),V(x,1.6f,z),.12f,Timber);
            Box(props,V(-5.7f,5.4f,-3.12f),V(6.2f,1.15f,.18f),new Color(.19f,.37f,.25f));
            for(int i=0;i<10;i++){float x=-9.5f+i*.82f;props.Tube(V(x,3.15f,-10.7f),V(x+.15f,3.8f,-10.7f),.045f,Steel);Ring(props,V(x+.15f,3.86f,-10.7f),.15f,.035f,Steel,true);}
            Box(props,V(-1.9f,1,-9),V(1.4f,1.8f,.9f),new Color(.65f,.15f,.1f));for(int i=0;i<5;i++)props.Tube(V(-2.4f,.35f+i*.32f,-8.52f),V(-1.4f,.35f+i*.32f,-8.52f),.025f,Steel);
            for(int i=0;i<6;i++){Vector3 p=V(-8+i*.7f,1.9f,-9);props.Tube(p,p+Vector3.up*.65f,.14f,new Color(.29f,.48f,.29f));props.Tube(p+Vector3.up*.65f,p+Vector3.up*.8f,.07f,Steel);}
            Tyre(props,V(-10.6f,1.1f,-3.8f),.9f);Tyre(props,V(.6f,2.6f,-3.72f),.75f);Tyre(props,V(-10.2f,.8f,4),.7f);
            for(int i=0;i<3;i++){props.Tube(V(-10.4f,.05f+i*.45f,-6.5f),V(-10.4f,.45f+i*.45f,-6.5f),.9f,Dark);}
            foreach(Vector3 p in new[]{V(-10,0,-3.4f),V(.1f,0,-6.6f)}){Lathe(props,p,new[]{new Vector2(.7f,0),new Vector2(.82f,.12f),new Vector2(.82f,1.65f),new Vector2(.7f,1.8f)},new Color(.24f,.4f,.24f));for(int j=0;j<3;j++)Ring(props,p+Vector3.up*(.2f+j*.65f),.83f,.045f,Steel);}
            for(int i=0;i<4;i++){Vector3 p=V(-10+i*3.5f,4.6f,-4.5f);props.Tube(p,p+Vector3.up*.5f,.025f,Dark);Lathe(props,p,new[]{new Vector2(.42f,0),new Vector2(.37f,.17f),new Vector2(.14f,.3f)},Dark);props.Sphere(p,V(.32f,.035f,.32f),new Color(1,.81f,.43f),12);}
            // Dock recedes to the right, leaving a readable, inexpensive silhouette.
            for(int j=0;j<22;j++)Box(wood,V(12+j*.32f,.1f,-4-j*.65f),V(4.2f,.22f,.6f),Timber);
            for(int j=0;j<9;j++){Vector3 p=V(10+j*.8f,0,-5-j*1.7f);wood.Tube(p-Vector3.up*1.6f,p+Vector3.up*1.5f,.13f,Timber);}
            for(int i=0;i<28;i++){float a=i*2.4f;Vector3 p=V(13+Mathf.Cos(a)*19,-.68f,Mathf.Sin(a)*24);Lily(nature,p,.9f+i%4*.3f,i%4==0);}
            for(int i=0;i<24;i++){float a=i*Mathf.PI*2/24;Vector3 p=V(Mathf.Cos(a)*32,-.8f,Mathf.Sin(a)*28);nature.Tube(p,p+Vector3.up*(8+i%3),.35f,new Color(.27f,.25f,.12f),.15f);nature.Sphere(p+Vector3.up*(8+i%3),V(4,3,4),Green,10);}
            for(int i=0;i<24;i++){Vector3 p=V(14+i%5*1.7f,-.8f,-10+i*.8f);nature.Tube(p,p+V(.3f,4+i%3,0),.055f,Green,.015f);nature.Sphere(p+V(.3f,4+i%3,0),V(.15f,.5f,.15f),new Color(.43f,.27f,.1f),8);}
            for(int i=0;i<7;i++){float a=i*.9f;Leaf(nature,V(12,0,-2),V(12+Mathf.Cos(a)*5,3+i%3,Mathf.Sin(a)*5-2),.7f);Leaf(nature,V(-11,0,8),V(-11+Mathf.Cos(a)*4,2+i%3,8+Mathf.Sin(a)*4),.6f);}
            MirrorX(Wood(wood,"Workshop timber",root.transform));MirrorX(props.Build("Workshop tools and props",root.transform));MirrorX(nature.Build("Swamp garden",root.transform));
            var water=new RaceGeometry();water.Face(V(-90,-.8f,-90),V(-90,-.8f,90),V(90,-.8f,90),V(90,-.8f,-90),new Color(.2f,.44f,.32f),Vector3.up);var lake=water.Build("Reflective swamp",root.transform);foreach(var r in lake.GetComponentsInChildren<MeshRenderer>()){r.sharedMaterial.SetFloat("_Smoothness",.88f);r.sharedMaterial.SetFloat("_Metallic",.18f);}
            Label(root.transform,"FROOOFAST\nGARAGE",V(5.7f,5.4f,-2.98f),.075f,Cream,180);
            return root;
        }
        static void Mug(RaceGeometry g,Vector3 c,float radius,Color color,bool handleLeft=false){
            Lathe(g,c,new[]{new Vector2(radius*.82f,0),new Vector2(radius,.3f),new Vector2(radius*1.06f,radius*1.65f),new Vector2(radius*.97f,radius*1.72f),new Vector2(radius*.88f,radius*1.61f),new Vector2(radius*.80f,.35f)},color);
            Ring(g,c+Vector3.up*radius*1.69f,radius*.97f,radius*.07f,Cream);Ring(g,c+V((handleLeft?-1:1)*radius*1.30f,radius*.88f,0),radius*.60f,radius*.13f,color,true);
            g.Tube(c+Vector3.up*radius*1.55f,c+Vector3.up*radius*1.56f,radius*.87f,new Color(.22f,.105f,.035f));
            for(int j=0;j<9;j++){float a=j*1.9f;Ring(g,c+V(Mathf.Cos(a)*radius*.60f,radius*1.58f,Mathf.Sin(a)*radius*.6f),radius*.025f,radius*.009f,new Color(.65f,.39f,.16f));}
        }
        static void Berry(RaceGeometry g,Vector3 c,float size){
            g.Sphere(c+Vector3.up*size,V(size*.7f,size,size*.75f),new Color(.83f,.055f,.085f),18);
            for(int j=0;j<24;j++){float a=j*2.4f,y=.3f+(j%6)*.25f,r=Mathf.Sqrt(Mathf.Max(0,1-(y-1)*(y-1)));g.Sphere(c+V(Mathf.Cos(a)*r*.705f,y,Mathf.Sin(a)*r*.755f)*size,V(.026f,.055f,.022f)*size,new Color(1,.78f,.36f),5);}
            for(int j=0;j<6;j++){float a=j*Mathf.PI/3;g.Sphere(c+V(Mathf.Cos(a)*.3f,1.9f,Mathf.Sin(a)*.3f)*size,V(.5f,.06f,.17f)*size,Green,10);}
        }
        static void Plate(RaceGeometry g,Vector3 c,float size){Lathe(g,c,new[]{new Vector2(0,.18f),new Vector2(size*.67f,.18f),new Vector2(size*.85f,.3f),new Vector2(size,.65f),new Vector2(size, .8f),new Vector2(size*.82f,.5f),new Vector2(0,.4f)},Cream);Ring(g,c+Vector3.up*.76f,size*.93f,.09f,new Color(.36f,.62f,.61f));}
        static void ForkArch(RaceGeometry g,Circuit t,float station){
            // The clear opening is wider and taller than every selectable vehicle.
            Vector3 centre=At(t,station);V2 r=t.Right(station),f=t.Tangent(station);
            for(int side=-1;side<=1;side+=2)for(int tine=0;tine<4;tine++){
                Vector3 last=centre+V(r.X*side*8.1f,0,r.Z*side*8.1f)+V(f.X*(tine-1.5f)*.52f,0,f.Z*(tine-1.5f)*.52f);
                for(int j=1;j<=18;j++){float a=j*Mathf.PI/36;Vector3 next=centre+V(r.X*side*8.1f*Mathf.Cos(a),6.2f*Mathf.Sin(a),r.Z*side*8.1f*Mathf.Cos(a))+V(f.X*(tine-1.5f)*.52f,0,f.Z*(tine-1.5f)*.52f);g.Tube(last,next,.17f,Steel);last=next;}
            }
        }
        public static GameObject MakeKitchen(Circuit track){
            var root=new GameObject("Breakfast table circuit");var wood=new RaceGeometry();var props=new RaceGeometry();var food=new RaceGeometry();var room=new RaceGeometry();
            Box(wood,V(25,-.74f,10),V(470,2,350),new Color(.65f,.46f,.27f));
            for(int i=0;i<track.Count;i++){
                float a=track.Distances[i],b=track.Distances[i+1];Vector3 pa=At(track,a,-7.1f,-.02f),pb=At(track,a,7.1f,-.02f),pc=At(track,b,7.1f,-.02f),pd=At(track,b,-7.1f,-.02f);wood.Face(pa,pb,pc,pd,new Color(.72f,.53f,.32f),Vector3.up);
                if(i%2==0)foreach(int side in new[]{-1,1}){Color c=(i/2)%3==0?new Color(.94f,.42f,.61f):(i/2)%3==1?new Color(.43f,.77f,.34f):Cream;props.Tube(At(track,a,side*7.45f,.27f),At(track,b+1,side*7.45f,.27f),.24f,c);}
            }
            for(int row=0;row<3;row++)for(int col=0;col<14;col++){float z=-1.05f+row*.7f,x=-6.5f+col*13f/14;props.Face(V(x,.35f,z),V(x+13f/14,.35f,z),V(x+13f/14,.35f,z+.7f),V(x,.35f,z+.7f),(row+col)%2==0?Cream:Dark,Vector3.up);}
            Mug(props,V(-11.8f,0,12),2.7f,Cream,true);Plate(props,V(20,0,-18),8);for(int i=0;i<4;i++)Berry(food,V(17+i*2,1,-18+i%2*3),2.5f);
            // Toasted croissant segments and cereal bowl on the starting vista.
            for(int i=0;i<9;i++){float a=(i/8f)*Mathf.PI;food.Sphere(V(25+Mathf.Cos(a)*5,1.3f,-40+Mathf.Sin(a)*3),V(1.3f,1.8f,2),new Color(.78f+i%2*.08f,.40f,.10f),14);}
            for(int i=0;i<30;i++){
                float s=30+i*track.Length/30,side=i%2==0?1:-1;Vector3 p=At(track,s,side*(18+i%4*4));
                if(RaceGeometry.RoadClearance(track,new V2(p.x,p.z),11)<1)continue;p.y=0;
                if(i%4==0)Mug(props,p,4.7f,i%8==0?Cream:new Color(.63f,.79f,.82f));
                else if(i%4==1){Plate(props,p,7);for(int j=0;j<3;j++)Berry(food,p+V(j*2-2,1,j%2*2),2.2f);}
                else if(i%4==2){Lathe(props,p,new[]{new Vector2(2,0),new Vector2(4,1),new Vector2(6,5),new Vector2(6,5.4f),new Vector2(5.5f,5.1f),new Vector2(2,1)},Cream);for(int j=0;j<24;j++){float a=j*2.4f;Ring(food,p+V(Mathf.Cos(a)*(j%4+1),4.8f+j%3*.3f,Mathf.Sin(a)*(j%4+1)),.52f,.22f,j%3==0?new Color(.95f,.39f,.57f):j%3==1?new Color(1,.75f,.15f):new Color(.30f,.76f,.72f));}}
                else {props.Tube(p,p+V(0,.3f,10),.34f,Steel);food.Sphere(p+V(0,.2f,12),V(1.3f,.20f,2.3f),Steel);}
            }
            ForkArch(props,track,55);ForkArch(props,track,track.Length*.6f);
            for(int i=0;i<190;i++){
                float s=(i*.618f%1)*track.Length;Vector3 p=At(track,s,(i%2==0?1:-1)*(8.3f+i%8*.7f));p.y=.34f;food.Sphere(p,V(.10f+i%3*.07f,.09f,.16f),new Color(.72f,.43f,.16f),5);
            }
            // Large windows, chairs and plant silhouettes establish miniature scale.
            Box(room,V(25,48,-175),V(480,100,2),new Color(.87f,.80f,.64f));
            for(int i=0;i<5;i++){float x=-175+i*94;Box(room,V(x,60,-173),V(70,65,1),new Color(.67f,.83f,.85f));foreach(float dx in new[]{-36f,0,36f})Box(wood,V(x+dx,60,-171),V(2,69,2),Cream);foreach(float y in new[]{27f,60f,93f})Box(wood,V(x,y,-171),V(75,2,2),Cream);}
            for(int i=0;i<6;i++){float x=-170+i*75;foreach(float dx in new[]{-12f,12f}){wood.Tube(V(x+dx,-35,160),V(x+dx,24,160),1.4f,Timber);wood.Tube(V(x+dx,10,160),V(x+dx,10,180),1,Timber);}Box(wood,V(x,18,168),V(27,2,3),Timber);}
            for(int i=0;i<5;i++){Vector3 p=V(-155+i*83,0,-143);Lathe(props,p,new[]{new Vector2(6,0),new Vector2(8,14),new Vector2(7,15)},new Color(.65f,.33f,.18f));for(int j=0;j<9;j++){float a=j*2.4f;props.Tube(p+Vector3.up*14,p+Vector3.up*20,.25f,Green);Leaf(props,p+Vector3.up*20,p+V(Mathf.Cos(a)*16,24+j%3*3,Mathf.Sin(a)*16),3.4f);}}
            Wood(wood,"Kitchen timber and frames",root.transform);var ceramics=props.Build("Ceramics cutlery and breakfast",root.transform);foreach(var renderer in ceramics.GetComponentsInChildren<MeshRenderer>()){Color c=renderer.sharedMaterial.color;if(c.r>.7f&&Mathf.Abs(c.r-c.b)<.25f){renderer.sharedMaterial.SetFloat("_Smoothness",.8f);renderer.sharedMaterial.SetFloat("_Metallic",c.b>c.r?.65f:.04f);}}
            food.Build("Breakfast food and crumbs",root.transform);var backdrop=room.Build("Sunlit kitchen",root.transform);foreach(var renderer in backdrop.GetComponentsInChildren<MeshRenderer>()){Color c=renderer.sharedMaterial.color;if(c.b>.8f&&c.r<.8f){renderer.sharedMaterial.EnableKeyword("_EMISSION");renderer.sharedMaterial.SetColor("_EmissionColor",new Color(.8f,.91f,.92f)*1.2f);}}
            RaceGeometry.MakeGate(track,root.transform);return root;
        }
    }
}

using UnityEngine;

namespace FroooFast
{
    /// <summary>Small original UI graphics, drawn once and reused at every resolution.</summary>
    public static class HudGraphics
    {
        public static readonly Color Lime=new Color(.55f,.97f,.17f);
        static Texture2D rounded,circle,portrait,arrow,flag,stopwatch;
        static Texture2D[] gauges;
        public static Texture2D Rounded {get{if(rounded==null)rounded=Shape(64,64,(x,y)=>{float dx=Mathf.Max(Mathf.Abs(x-31.5f)-17,0),dy=Mathf.Max(Mathf.Abs(y-31.5f)-17,0);return dx*dx+dy*dy<=210?Color.white:Color.clear;});return rounded;}}
        public static Texture2D Circle {get{if(circle==null)circle=Shape(128,128,(x,y)=>Vector2.Distance(new Vector2(x,y),new Vector2(63.5f,63.5f))<63?Color.white:Color.clear);return circle;}}
        public static Texture2D Arrow {get{if(arrow==null)arrow=Shape(40,44,(x,y)=>{float dx=Mathf.Abs(x-19.5f);bool inside=y>4&&y<40&&dx<(40-y)*.51f+1;bool notch=y<15&&dx<(15-y)*.42f;return inside&&!notch?(dx>(40-y)*.51f-1?new Color(.12f,.22f,.08f):Color.white):Color.clear;});return arrow;}}
        public static Texture2D Flag {get{if(flag==null)flag=Shape(40,40,(x,y)=>{if(x>=7&&x<=10&&y>2&&y<37)return Color.white;if(x>10&&x<37&&y>17&&y<37)return ((int)((x-10)/6)+(int)((y-17)/5))%2==0?Color.white:new Color(.18f,.18f,.18f);return Color.clear;});return flag;}}
        public static Texture2D Stopwatch {get{if(stopwatch==null)stopwatch=Shape(44,44,(x,y)=>{float d=Vector2.Distance(new Vector2(x,y),new Vector2(22,20));return (d>14&&d<17)||(x>19&&x<25&&y>36&&y<41)||(x>21&&x<24&&y>20&&y<31)||(y>18&&y<21&&x>22&&x<31)?Color.white:Color.clear;});return stopwatch;}}
        public static Texture2D Portrait {get{if(portrait==null)portrait=Shape(128,128,(x,y)=>{
            Vector2 p=new Vector2(x,y);Color c=new Color(.20f,.24f,.17f);
            if(Vector2.Distance(p,new Vector2(64,64))>63)return Color.clear;
            if(Vector2.Distance(p,new Vector2(64,64))>58)return new Color(.9f,.91f,.80f);
            if(x>29&&x<100&&y>13&&y<35)c=new Color(.98f,.40f,.12f);
            if((x-64)*(x-64)/2200f+(y-58)*(y-58)/950f<1)c=new Color(.48f,.76f,.16f);
            if((x-64)*(x-64)/1450f+(y-48)*(y-48)/260f<1)c=new Color(.78f,.85f,.37f);
            foreach(int eye in new[]{43,86}){float d=Vector2.Distance(p,new Vector2(eye,86));if(d<21)c=new Color(.31f,.53f,.10f);if(d<16)c=new Color(.95f,.66f,.13f);if(d<12)c=new Color(.09f,.16f,.10f);if(Vector2.Distance(p,new Vector2(eye-4,91))<4)c=Color.white;}
            if(y>43&&y<46&&x>44&&x<88)c=new Color(.20f,.32f,.10f);return c;
        });return portrait;}}
        public static Texture2D Gauge(float speed){
            if(gauges==null){gauges=new Texture2D[17];for(int k=0;k<17;k++){int step=k;gauges[k]=Shape(160,160,(x,y)=>{
                Vector2 p=new Vector2(x-80,y-80);float d=p.magnitude;if(d>79)return Color.clear;Color c=new Color(.10f,.105f,.10f,.78f);
                float a=Mathf.Atan2(p.y,p.x)*Mathf.Rad2Deg;if(a< -45)a+=360;float u=(225-a)/270;
                if(d>63&&d<72&&u>=0&&u<=1)c=u<=step/16f?Lime:new Color(.70f,.71f,.67f,.6f);return c;
            });}}
            return gauges[Mathf.Clamp(Mathf.RoundToInt(speed/150*16),0,16)];
        }
        public static Texture2D Shape(int w,int h,System.Func<float,float,Color> sample){var t=new Texture2D(w,h,TextureFormat.RGBA32,false){name="Original HUD graphic",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};var pixels=new Color[w*h];for(int y=0;y<h;y++)for(int x=0;x<w;x++)pixels[y*w+x]=sample(x,y);t.SetPixels(pixels);t.Apply();return t;}
        public static void Draw(Texture2D texture,Rect rectangle,Color color){Color before=GUI.color;GUI.color=color;GUI.DrawTexture(rectangle,texture);GUI.color=before;}
        public static void Pill(Rect rectangle,Color color){Draw(Rounded,rectangle,color);}
    }
}

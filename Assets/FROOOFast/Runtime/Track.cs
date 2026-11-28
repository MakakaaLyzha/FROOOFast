using System;

namespace FroooFast
{
    public struct V2
    {
        public float X, Z;
        public V2(float x, float z) { X = x; Z = z; }
        public float Length { get { return (float)Math.Sqrt(X * X + Z * Z); } }
        public V2 Unit { get { float n = Length; return n > .0001f ? this / n : new V2(0, -1); } }
        public static V2 operator +(V2 a, V2 b) { return new V2(a.X + b.X, a.Z + b.Z); }
        public static V2 operator -(V2 a, V2 b) { return new V2(a.X - b.X, a.Z - b.Z); }
        public static V2 operator *(V2 a, float b) { return new V2(a.X * b, a.Z * b); }
        public static V2 operator /(V2 a, float b) { return new V2(a.X / b, a.Z / b); }
        public static float Dot(V2 a, V2 b) { return a.X * b.X + a.Z * b.Z; }
        public static V2 Lerp(V2 a, V2 b, float t) { return a + (b - a) * t; }
    }

    public sealed class Circuit
    {
        public const float HalfWidth = 6.8f;
        public const int Laps = 3;
        public readonly int Level;
        public readonly V2[] Points, Tangents;
        public readonly float[] Distances;
        public readonly float Length;
        public int Count { get { return Points.Length; } }

        public Circuit(int level=0)
        {
            Level=Math.Max(0,Math.Min(2,level));
            V2[] knots = {
                new V2(0,0),new V2(0,-70),new V2(30,-132),new V2(103,-144),
                new V2(160,-100),new V2(128,-36),new V2(181,29),new V2(155,100),
                new V2(80,126),new V2(9,84),new V2(-55,122),new V2(-109,59),
                new V2(-85,-13),new V2(-45,40),new V2(0,50)
            };
            if(Level==1)knots=new[]{new V2(0,0),new V2(0,-65),new V2(40,-110),new V2(100,-100),new V2(130,-45),new V2(90,0),new V2(135,60),new V2(110,115),new V2(35,130),new V2(-15,95),new V2(-70,120),new V2(-115,70),new V2(-105,10),new V2(-65,5),new V2(-35,55),new V2(0,50)};
            if(Level==2)knots=new[]{new V2(0,0),new V2(0,-70),new V2(45,-110),new V2(120,-90),new V2(150,-30),new V2(130,40),new V2(155,100),new V2(95,135),new V2(20,110),new V2(-55,130),new V2(-100,85),new V2(-105,20),new V2(-65,10),new V2(-40,55),new V2(0,50)};
            int n = knots.Length * 32;
            Points = new V2[n]; Tangents = new V2[n]; Distances = new float[n + 1];
            for (int i=0;i<n;i++) {
                int k=i/32; float t=(i%32)/32f, t2=t*t, t3=t2*t;
                V2 a=knots[(k+knots.Length-1)%knots.Length],b=knots[k],c=knots[(k+1)%knots.Length],d=knots[(k+2)%knots.Length];
                Points[i]=(b*2+(c-a)*t+(a*2-b*5+c*4-d)*t2+(b*3-a-c*3+d)*t3)*.5f;
                // A genuinely straight approach on both sides of the finish line.
                if(i<32||i>=n-32){float blend=Maths.Clamp((Math.Abs(Points[i].Z)-30)/20,0,1);blend=blend*blend*(3-2*blend);Points[i].X*=blend;}
            }
            for(int i=0;i<n;i++) {
                Distances[i+1]=Distances[i]+(Points[(i+1)%n]-Points[i]).Length;
                Tangents[i]=(Points[(i+1)%n]-Points[(i+n-1)%n]).Unit;
            }
            Length=Distances[n];
        }

        public float Wrap(float s) { return (s%Length+Length)%Length; }
        public V2 At(float distance) {
            float s=Wrap(distance); int lo=0,hi=Count-1;
            while(lo<hi){int mid=(lo+hi+1)/2;if(Distances[mid]<=s)lo=mid;else hi=mid-1;}
            float t=(s-Distances[lo])/(Distances[lo+1]-Distances[lo]);
            return V2.Lerp(Points[lo],Points[(lo+1)%Count],t);
        }
        public V2 Tangent(float s) { return (At(s+1)-At(s-1)).Unit; }
        public V2 Right(float s) { V2 t=Tangent(s); return new V2(t.Z,-t.X); }
        public float Height(float s) {
            float station=Wrap(s),u=station/Length,distance=Math.Min(station,Length-station),blend=Maths.Clamp((distance-40)/20,0,1);blend=blend*blend*(3-2*blend);
            float hill=Level==0?2.9f*(float)Math.Pow(Math.Sin(u*Math.PI*2),2):Level==1?.45f*(float)Math.Sin(u*Math.PI*6):u>.18f&&u<.31f?2.5f*(float)Math.Pow(Math.Sin((u-.18f)/.13f*Math.PI),2):0;
            return .3f+hill*blend;
        }

        public float Nearest(V2 p,out float lateral,out float distance) {
            float best=float.MaxValue,station=0; lateral=0;
            for(int i=0;i<Count;i++) {
                V2 a=Points[i],b=Points[(i+1)%Count],ab=b-a;
                float t=Maths.Clamp(V2.Dot(p-a,ab)/V2.Dot(ab,ab),0,1);
                V2 q=a+ab*t;float ds=V2.Dot(p-q,p-q);
                if(ds<best){best=ds;station=Distances[i]+ab.Length*t;V2 r=new V2(ab.Z,-ab.X).Unit;lateral=V2.Dot(p-q,r);}
            }
            distance=(float)Math.Sqrt(best); return station;
        }
    }

    public static class Maths
    {
        public static float Clamp(float v,float lo,float hi){return Math.Max(lo,Math.Min(hi,v));}
        public static float Angle(float v){while(v>(float)Math.PI)v-=(float)Math.PI*2;while(v<-(float)Math.PI)v+=(float)Math.PI*2;return v;}
        public static float Heading(V2 direction){return (float)Math.Atan2(direction.X,-direction.Z);}
        public static float Smooth(float current,float target,float rate,float dt){return current+(target-current)*(1-(float)Math.Exp(-rate*dt));}
    }
}

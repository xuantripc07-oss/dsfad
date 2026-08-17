using System.Drawing;

namespace DragonBridge3D_Studio;

public readonly struct Vec3
{
    public readonly double X, Y, Z;
    public Vec3(double x,double y,double z){X=x;Y=y;Z=z;}
    public static Vec3 operator +(Vec3 a,Vec3 b)=>new(a.X+b.X,a.Y+b.Y,a.Z+b.Z);
    public static Vec3 operator -(Vec3 a,Vec3 b)=>new(a.X-b.X,a.Y-b.Y,a.Z-b.Z);
    public static Vec3 operator -(Vec3 a)=>new(-a.X,-a.Y,-a.Z);
    public static Vec3 operator *(Vec3 a,double k)=>new(a.X*k,a.Y*k,a.Z*k);
    public static Vec3 operator /(Vec3 a,double k)=>a*(1.0/k);
    public double Length()=>Math.Sqrt(X*X+Y*Y+Z*Z);
    public Vec3 Unit(){double l=Length();return l<1e-10?new Vec3(0,0,0):this/l;}
    public static double Dot(Vec3 a,Vec3 b)=>a.X*b.X+a.Y*b.Y+a.Z*b.Z;
    public static Vec3 Cross(Vec3 a,Vec3 b)=>new(a.Y*b.Z-a.Z*b.Y,a.Z*b.X-a.X*b.Z,a.X*b.Y-a.Y*b.X);
    public static Vec3 Lerp(Vec3 a,Vec3 b,double t)=>a*(1-t)+b*t;
}

public readonly struct ScreenVertex
{
    public readonly float X,Y,Z;
    public readonly Vec3 World,Normal;
    public ScreenVertex(float x,float y,float z,Vec3 world,Vec3 normal){X=x;Y=y;Z=z;World=world;Normal=normal;}
}

public static class ColorUtil
{
    public static Color Scale(Color c,double k)
    {
        k=Math.Clamp(k,0,2.0);
        return Color.FromArgb(c.A,Math.Clamp((int)(c.R*k),0,255),Math.Clamp((int)(c.G*k),0,255),Math.Clamp((int)(c.B*k),0,255));
    }
    public static Color Mix(Color a,Color b,double t)=>Color.FromArgb(
        Math.Clamp((int)(a.A+(b.A-a.A)*t),0,255),Math.Clamp((int)(a.R+(b.R-a.R)*t),0,255),
        Math.Clamp((int)(a.G+(b.G-a.G)*t),0,255),Math.Clamp((int)(a.B+(b.B-a.B)*t),0,255));
}

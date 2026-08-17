using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace DragonBridge3D_Studio;

public enum SurfaceMode{Wireframe,Solid,SolidEdges,FaceNormals,Depth}
public enum HiddenMode{None,Painter,BackFace,ZBuffer,BackFaceZBuffer}

public sealed class Camera3D
{
    public double Yaw=-24,Pitch=15,Zoom=1.0;
    public Vec3 Target=new(0,0,12);
    public double Distance=760;
    public Vec3 Position
    {
        get{double y=Yaw*Math.PI/180,p=Pitch*Math.PI/180;return Target+new Vec3(Math.Cos(p)*Math.Cos(y),Math.Cos(p)*Math.Sin(y),Math.Sin(p))*Distance;}
    }
    public void Reset(){Yaw=-24;Pitch=15;Zoom=1;Target=new Vec3(0,0,12);Distance=760;}
}

public sealed class RenderStats
{
    public int InputTriangles,DrawnTriangles,CulledTriangles,Particles;
    public double RenderMs;
}

public sealed class SoftwareRenderer
{
    int width,height;
    int[] color=Array.Empty<int>();
    float[] depth=Array.Empty<float>();
    readonly Vec3 light=new Vec3(-.28,-.45,.85).Unit();
    public readonly RenderStats Stats=new();

    sealed class Item
    {
        public ScreenVertex A,B,C;
        public Color Color;
        public bool Emissive;
        public float AvgZ;
        public Vec3 FaceNormal;
    }

    public Bitmap Render(Scene scene,Camera3D cam,int w,int h,SurfaceMode surface,HiddenMode hidden,bool night)
    {
        var sw=System.Diagnostics.Stopwatch.StartNew();width=Math.Max(320,w);height=Math.Max(220,h);EnsureBuffers();Clear(night);
        Stats.InputTriangles=Stats.DrawnTriangles=Stats.CulledTriangles=0;Stats.Particles=scene.Particles.Count;
        Vec3 eye=cam.Position,forward=(cam.Target-eye).Unit(),right=Vec3.Cross(forward,new Vec3(0,0,1)).Unit(),up=Vec3.Cross(right,forward).Unit();
        var items=new List<Item>(scene.TriangleCount);
        foreach(var mesh in scene.Meshes)
        foreach(var t in mesh.T)
        {
            Stats.InputTriangles++;
            Vertex va=mesh.V[t.A],vb=mesh.V[t.B],vc=mesh.V[t.C];
            Vec3 fn=Vec3.Cross(vb.P-va.P,vc.P-va.P).Unit();Vec3 center=(va.P+vb.P+vc.P)/3.0;
            bool back=Vec3.Dot(fn,(eye-center).Unit())<=0;
            if((hidden==HiddenMode.BackFace||hidden==HiddenMode.BackFaceZBuffer)&&back){Stats.CulledTriangles++;continue;}
            if(!Project(va.P,va.N,eye,right,up,forward,cam,out var a)||!Project(vb.P,vb.N,eye,right,up,forward,cam,out var b)||!Project(vc.P,vc.N,eye,right,up,forward,cam,out var c))continue;
            items.Add(new Item{A=a,B=b,C=c,Color=t.Color,Emissive=t.Emissive,AvgZ=(a.Z+b.Z+c.Z)/3,FaceNormal=fn});
        }
        bool zbuf=hidden==HiddenMode.ZBuffer||hidden==HiddenMode.BackFaceZBuffer;
        if(hidden==HiddenMode.Painter)items.Sort((x,y)=>y.AvgZ.CompareTo(x.AvgZ));
        foreach(var it in items)
        {
            if(surface==SurfaceMode.Wireframe){DrawLine(it.A,it.B,Color.FromArgb(238,201,67).ToArgb(),false);DrawLine(it.B,it.C,Color.FromArgb(238,201,67).ToArgb(),false);DrawLine(it.C,it.A,Color.FromArgb(238,201,67).ToArgb(),false);continue;}
            RasterTriangle(it,zbuf,surface==SurfaceMode.Depth);
            if(surface==SurfaceMode.SolidEdges){int ec=Color.FromArgb(100,20,16,10).ToArgb();DrawLine(it.A,it.B,ec,zbuf);DrawLine(it.B,it.C,ec,zbuf);DrawLine(it.C,it.A,ec,zbuf);}
            if(surface==SurfaceMode.FaceNormals)DrawNormal(it,eye,right,up,forward,cam);
        }
        DrawParticles(scene.Particles,eye,right,up,forward,cam,zbuf);
        Stats.RenderMs=sw.Elapsed.TotalMilliseconds;
        return ToBitmap();
    }

    bool Project(Vec3 p,Vec3 n,Vec3 eye,Vec3 right,Vec3 up,Vec3 forward,Camera3D cam,out ScreenVertex s)
    {
        Vec3 d=p-eye;double x=Vec3.Dot(d,right),y=Vec3.Dot(d,up),z=Vec3.Dot(d,forward);
        if(z<25){s=default;return false;}double focal=Math.Min(width,height)*cam.Zoom*1.15;float sx=(float)(width*.5+x*focal/z),sy=(float)(height*.54-y*focal/z);s=new ScreenVertex(sx,sy,(float)z,p,n);return true;
    }
    void RasterTriangle(Item it,bool zbuf,bool depthView)
    {
        float minX=MathF.Max(0,MathF.Floor(MathF.Min(it.A.X,MathF.Min(it.B.X,it.C.X)))),maxX=MathF.Min(width-1,MathF.Ceiling(MathF.Max(it.A.X,MathF.Max(it.B.X,it.C.X))));
        float minY=MathF.Max(0,MathF.Floor(MathF.Min(it.A.Y,MathF.Min(it.B.Y,it.C.Y)))),maxY=MathF.Min(height-1,MathF.Ceiling(MathF.Max(it.A.Y,MathF.Max(it.B.Y,it.C.Y))));
        float area=Edge(it.A.X,it.A.Y,it.B.X,it.B.Y,it.C.X,it.C.Y);if(Math.Abs(area)<.01f)return;
        for(int y=(int)minY;y<=maxY;y++)for(int x=(int)minX;x<=maxX;x++)
        {
            float px=x+.5f,py=y+.5f;float w0=Edge(it.B.X,it.B.Y,it.C.X,it.C.Y,px,py)/area,w1=Edge(it.C.X,it.C.Y,it.A.X,it.A.Y,px,py)/area,w2=1-w0-w1;
            if(w0<-.0001f||w1<-.0001f||w2<-.0001f)continue;float z=w0*it.A.Z+w1*it.B.Z+w2*it.C.Z;int idx=y*width+x;if(zbuf&&z>=depth[idx])continue;
            Vec3 n=(it.A.Normal*w0+it.B.Normal*w1+it.C.Normal*w2).Unit();double lam=Math.Max(0,Vec3.Dot(n,light));double spec=Math.Pow(Math.Max(0,Vec3.Dot(n,(light+new Vec3(0,0,1)).Unit())),18);double k=it.Emissive?1.35:.28+.72*lam+.32*spec;
            Color c=depthView?DepthColor(z):ColorUtil.Scale(it.Color,k);if(it.Emissive)c=ColorUtil.Mix(c,Color.White,.15);color[idx]=c.ToArgb();if(zbuf)depth[idx]=z;
        }
        Stats.DrawnTriangles++;
    }
    Color DepthColor(float z){int q=Math.Clamp(255-(int)((z-250)*.45),25,245);return Color.FromArgb(q,q,q);}
    static float Edge(float ax,float ay,float bx,float by,float px,float py)=>(px-ax)*(by-ay)-(py-ay)*(bx-ax);
    void DrawLine(ScreenVertex a,ScreenVertex b,int argb,bool zbuf)
    {float dx=b.X-a.X,dy=b.Y-a.Y;int steps=Math.Max(1,(int)Math.Max(Math.Abs(dx),Math.Abs(dy)));for(int i=0;i<=steps;i++){float t=i/(float)steps;int x=(int)Math.Round(a.X+dx*t),y=(int)Math.Round(a.Y+dy*t);if(x<0||x>=width||y<0||y>=height)continue;float z=a.Z+(b.Z-a.Z)*t;int idx=y*width+x;if(!zbuf||z<=depth[idx]+1.5f)color[idx]=argb;}}
    void DrawNormal(Item it,Vec3 eye,Vec3 right,Vec3 up,Vec3 forward,Camera3D cam)
    {Vec3 c=(it.A.World+it.B.World+it.C.World)/3,n=c+it.FaceNormal*10;if(Project(c,it.FaceNormal,eye,right,up,forward,cam,out var a)&&Project(n,it.FaceNormal,eye,right,up,forward,cam,out var b))DrawLine(a,b,Color.LimeGreen.ToArgb(),false);}
    void DrawParticles(List<Particle> ps,Vec3 eye,Vec3 right,Vec3 up,Vec3 forward,Camera3D cam,bool zbuf)
    {foreach(var p in ps.OrderByDescending(p=>Vec3.Dot(p.P-eye,forward))){if(!Project(p.P,new Vec3(0,0,1),eye,right,up,forward,cam,out var v))continue;int r=Math.Clamp((int)(p.Size*cam.Zoom*420/Math.Max(180,v.Z)),1,15);for(int yy=-r;yy<=r;yy++)for(int xx=-r;xx<=r;xx++){if(xx*xx+yy*yy>r*r)continue;int x=(int)v.X+xx,y=(int)v.Y+yy;if(x<0||x>=width||y<0||y>=height)continue;int idx=y*width+x;if(zbuf&&v.Z>depth[idx])continue;double alpha=(1-Math.Sqrt(xx*xx+yy*yy)/(r+1.0))*p.Color.A/255.0;color[idx]=Blend(color[idx],p.Color,alpha);}}}
    static int Blend(int dst,Color src,double a){Color d=Color.FromArgb(dst);return Color.FromArgb(255,(int)(d.R*(1-a)+src.R*a),(int)(d.G*(1-a)+src.G*a),(int)(d.B*(1-a)+src.B*a)).ToArgb();}
    void EnsureBuffers(){int n=width*height;if(color.Length!=n){color=new int[n];depth=new float[n];}}
    void Clear(bool night)
    {for(int y=0;y<height;y++){double t=y/(double)height;Color sky=night?ColorUtil.Mix(Color.FromArgb(4,8,24),Color.FromArgb(20,58,83),t):ColorUtil.Mix(Color.FromArgb(88,164,225),Color.FromArgb(228,184,160),t);int c=sky.ToArgb();for(int x=0;x<width;x++){int i=y*width+x;color[i]=c;depth[i]=float.PositiveInfinity;}}// song
        for(int y=(int)(height*.68);y<height;y++){double t=(y-height*.68)/(height*.32);int c=ColorUtil.Mix(Color.FromArgb(16,64,88),Color.FromArgb(2,15,31),t).ToArgb();for(int x=0;x<width;x++)color[y*width+x]=c;}}
    Bitmap ToBitmap(){var bmp=new Bitmap(width,height,PixelFormat.Format32bppArgb);var data=bmp.LockBits(new Rectangle(0,0,width,height),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);Marshal.Copy(color,0,data.Scan0,color.Length);bmp.UnlockBits(data);return bmp;}
}

using System.Drawing;

namespace DragonBridge3D_Studio;

public sealed class Vertex
{
    public Vec3 P;
    public Vec3 N;
    public Vertex(Vec3 p){P=p;N=new Vec3(0,0,0);}
}
public sealed class Tri
{
    public int A,B,C;
    public Color Color;
    public bool Emissive;
    public Tri(int a,int b,int c,Color color,bool emissive=false){A=a;B=b;C=c;Color=color;Emissive=emissive;}
}
public sealed class Mesh
{
    public string Name;
    public readonly List<Vertex> V=new();
    public readonly List<Tri> T=new();
    public Mesh(string name){Name=name;}
    public int Add(Vec3 p){V.Add(new Vertex(p));return V.Count-1;}
    public void Face(int a,int b,int c,Color color,bool emissive=false)=>T.Add(new Tri(a,b,c,color,emissive));
    public void Quad(int a,int b,int c,int d,Color color,bool emissive=false){Face(a,b,c,color,emissive);Face(a,c,d,color,emissive);}
    public void RecalculateNormals()
    {
        for(int i=0;i<V.Count;i++)V[i].N=new Vec3(0,0,0);
        foreach(var t in T){Vec3 n=Vec3.Cross(V[t.B].P-V[t.A].P,V[t.C].P-V[t.A].P).Unit();V[t.A].N+=n;V[t.B].N+=n;V[t.C].N+=n;}
        for(int i=0;i<V.Count;i++)V[i].N=V[i].N.Unit();
    }
}
public sealed class Scene
{
    public readonly List<Mesh> Meshes=new();
    public readonly List<Particle> Particles=new();
    public int VertexCount=>Meshes.Sum(m=>m.V.Count);
    public int TriangleCount=>Meshes.Sum(m=>m.T.Count);
}
public sealed class Particle
{
    public Vec3 P,V;
    public double Life,Size;
    public Color Color;
    public ParticleKind Kind;
}
public enum ParticleKind{Fire,Ember,Smoke,Water,Mist}

public static class DragonBridgeBuilder
{
    static readonly Color Gold=Color.FromArgb(224,164,32), GoldHi=Color.FromArgb(255,218,75), GoldDark=Color.FromArgb(118,67,10);
    static readonly Color Steel=Color.FromArgb(54,64,78), SteelDark=Color.FromArgb(25,31,42);
    public static Scene Build()
    {
        var s=new Scene();
        s.Meshes.Add(BuildDeck());
        s.Meshes.Add(BuildPiers());
        s.Meshes.Add(BuildDragonBody());
        s.Meshes.Add(BuildDragonHead());
        s.Meshes.Add(BuildLotusTail());
        s.Meshes.Add(BuildLights());
        return s;
    }
    static Mesh BuildDeck()
    {
        var m=new Mesh("Mat cau va dam");
        Box(m,new Vec3(0,0,-2),560,42,8,Color.FromArgb(68,74,84),SteelDark);
        Box(m,new Vec3(0,-18,-9),565,5,11,Steel,SteelDark);Box(m,new Vec3(0,18,-9),565,5,11,Steel,SteelDark);
        for(int x=-270;x<=270;x+=18)Box(m,new Vec3(x,0,-10),3,39,5,Steel,SteelDark);
        for(int x=-265;x<=265;x+=20){Box(m,new Vec3(x,-20,5),1.5,1.5,14,Color.FromArgb(60,70,85),SteelDark);Box(m,new Vec3(x,20,5),1.5,1.5,14,Color.FromArgb(60,70,85),SteelDark);}
        m.RecalculateNormals();return m;
    }
    static Mesh BuildPiers()
    {
        var m=new Mesh("Tru cau");
        foreach(int x in new[]{-225,-150,-75,0,75,150,225}){Box(m,new Vec3(x,0,-39),18,29,62,Color.FromArgb(78,84,91),Color.FromArgb(38,44,52));Box(m,new Vec3(x,0,-72),34,43,6,Color.FromArgb(60,66,73),Color.FromArgb(32,37,44));}
        m.RecalculateNormals();return m;
    }
    static List<Vec3> BodyCenters()
    {
        var controls=new[]{new Vec3(-252,0,34),new Vec3(-225,0,55),new Vec3(-180,0,78),new Vec3(-125,0,30),new Vec3(-65,0,75),new Vec3(0,0,29),new Vec3(65,0,73),new Vec3(130,0,30),new Vec3(190,0,70),new Vec3(236,0,48),new Vec3(250,0,47)};
        var pts=new List<Vec3>();
        for(int seg=0;seg<controls.Length-3;seg++)for(int k=0;k<10;k++)
        {double t=k/10.0,t2=t*t,t3=t2*t;double b0=(-t3+3*t2-3*t+1)/6,b1=(3*t3-6*t2+4)/6,b2=(-3*t3+3*t2+3*t+1)/6,b3=t3/6;pts.Add(controls[seg]*b0+controls[seg+1]*b1+controls[seg+2]*b2+controls[seg+3]*b3);}
        pts.Add(controls[^2]);return pts;
    }
    static Mesh BuildDragonBody()
    {
        var m=new Mesh("Than rong B-spline");var c=BodyCenters();int sides=18;int[,] ring=new int[c.Count,sides];
        for(int i=0;i<c.Count;i++)
        {double u=i/(double)(c.Count-1),r=7.0+4.0*Math.Sin(Math.PI*u);Vec3 tangent=(c[Math.Min(i+1,c.Count-1)]-c[Math.Max(0,i-1)]).Unit();Vec3 n=Vec3.Cross(new Vec3(0,0,1),tangent).Unit();if(n.Length()<.1)n=new Vec3(0,1,0);Vec3 b=Vec3.Cross(tangent,n).Unit();
            for(int j=0;j<sides;j++){double a=2*Math.PI*j/sides;ring[i,j]=m.Add(c[i]+n*(Math.Cos(a)*r)+b*(Math.Sin(a)*r*.88));}}
        for(int i=0;i<c.Count-1;i++)for(int j=0;j<sides;j++){int k=(j+1)%sides;Color col=(j%3==0)?GoldHi:(j>sides/2?GoldDark:Gold);m.Quad(ring[i,j],ring[i+1,j],ring[i+1,k],ring[i,k],col);}
        // 37 cum vay, dung pyramid nho bam tren lung.
        for(int q=0;q<37;q++){int i=2+q*(c.Count-5)/36;Vec3 p=c[i];Vec3 tangent=(c[i+1]-c[i-1]).Unit();Vec3 side=new Vec3(0,1,0);Vec3 baseP=p+new Vec3(0,0,9);AddFin(m,baseP,tangent,side,q%2==0?GoldHi:Gold);}
        // Thanh treo tu than xuong bo mat cau.
        for(int i=5;i<c.Count-4;i+=5){AddBeam(m,c[i]+new Vec3(0,-7,-3),new Vec3(c[i].X,-18,2),1.0,GoldDark);AddBeam(m,c[i]+new Vec3(0,7,-3),new Vec3(c[i].X,18,2),1.0,GoldDark);}
        m.RecalculateNormals();return m;
    }
    static Mesh BuildDragonHead()
    {
        var m=new Mesh("Dau rong chi tiet");
        // Profiles dọc X: tâm, bán kính Y/Z, lệch Z. Kết quả có silhouette đầu ngẩng và mõm dài.
        var profiles=new (double x,double ry,double rz,double z)[]{(232,9,10,48),(241,15,16,50),(252,19,18,51),(264,17,15,49),(277,13,11,47),(289,9,8,44),(299,6,5,42)};
        int sides=18;int[,] r=new int[profiles.Length,sides];
        for(int i=0;i<profiles.Length;i++)for(int j=0;j<sides;j++){double a=2*Math.PI*j/sides;double yy=profiles[i].ry*Math.Cos(a),zz=profiles[i].z+profiles[i].rz*Math.Sin(a);if(j>8&&j<16)zz-=2.5;r[i,j]=m.Add(new Vec3(profiles[i].x,yy,zz));}
        for(int i=0;i<profiles.Length-1;i++)for(int j=0;j<sides;j++){int k=(j+1)%sides;Color col=j<9?GoldHi:GoldDark;m.Quad(r[i,j],r[i+1,j],r[i+1,k],r[i,k],col);}
        // Ham duoi rieng va khoang mieng sau.
        AddEllipsoid(m,new Vec3(282,0,34),20,12,5,14,7,Color.FromArgb(164,75,18));
        AddEllipsoid(m,new Vec3(270,0,58),11,17,7,14,7,GoldHi); // go mat
        AddEllipsoid(m,new Vec3(268,-16,57),4.6,2.8,4.5,10,6,Color.FromArgb(255,64,22),true);
        AddEllipsoid(m,new Vec3(268,16,57),4.6,2.8,4.5,10,6,Color.FromArgb(255,64,22),true);
        AddEllipsoid(m,new Vec3(269,-17,58),1.5,1.2,1.8,8,5,Color.FromArgb(255,245,170),true);
        AddEllipsoid(m,new Vec3(269,17,58),1.5,1.2,1.8,8,5,Color.FromArgb(255,245,170),true);
        // Tai va bom, rang.
        AddFin(m,new Vec3(246,-13,60),new Vec3(-1,0,.4).Unit(),new Vec3(0,-1,0),GoldHi,13);AddFin(m,new Vec3(246,13,60),new Vec3(-1,0,.4).Unit(),new Vec3(0,1,0),GoldHi,13);
        for(int i=0;i<6;i++){double x=272+i*4.0;Cone(m,new Vec3(x,-8,42),new Vec3(x,-8,35),2.0,8,Color.Ivory);Cone(m,new Vec3(x,8,42),new Vec3(x,8,35),2.0,8,Color.Ivory);}
        // Long may/bom tren dau.
        for(int i=0;i<8;i++){double x=240+i*5;AddFin(m,new Vec3(x,0,66+Math.Sin(i*.7)*2),new Vec3(1,0,0),new Vec3(0,0,1),i%2==0?GoldHi:Gold,8);}
        // Sung va rau la ong Bezier.
        AddTubeCurve(m,new[]{new Vec3(249,-11,62),new Vec3(238,-18,78),new Vec3(250,-23,90),new Vec3(267,-25,78)},2.1,8,Color.FromArgb(247,213,91));
        AddTubeCurve(m,new[]{new Vec3(249,11,62),new Vec3(238,18,78),new Vec3(250,23,90),new Vec3(267,25,78)},2.1,8,Color.FromArgb(247,213,91));
        AddTubeCurve(m,new[]{new Vec3(279,-10,45),new Vec3(300,-26,42),new Vec3(320,-34,55),new Vec3(339,-40,45)},1.0,7,GoldHi);
        AddTubeCurve(m,new[]{new Vec3(279,10,45),new Vec3(300,26,42),new Vec3(320,34,55),new Vec3(339,40,45)},1.0,7,GoldHi);
        m.RecalculateNormals();return m;
    }
    static Mesh BuildLotusTail()
    {
        var m=new Mesh("Duoi hoa sen");Vec3 c=new(-257,0,38);
        for(int layer=0;layer<3;layer++)for(int j=0;j<10;j++){double a=2*Math.PI*j/10+layer*.18;Vec3 radial=new Vec3(0,Math.Cos(a),Math.Sin(a));Vec3 side=new Vec3(0,-Math.Sin(a),Math.Cos(a));double len=22-layer*4,w=7-layer;int p0=m.Add(c+radial*2+side*w);int p1=m.Add(c+radial*(len*.55)+side*(w*.7)+new Vec3(-4-layer*2,0,0));int p2=m.Add(c+radial*len+new Vec3(-12-layer*4,0,0));int p3=m.Add(c+radial*(len*.55)-side*(w*.7)+new Vec3(-4-layer*2,0,0));int p4=m.Add(c+radial*2-side*w);m.Face(p0,p1,p2,layer==0?GoldHi:Gold);m.Face(p0,p2,p4,layer==0?GoldHi:Gold);m.Face(p4,p2,p3,GoldDark);}
        AddEllipsoid(m,c,9,9,9,14,8,GoldHi);m.RecalculateNormals();return m;
    }
    static Mesh BuildLights()
    {
        var m=new Mesh("Den LED");Color[] cs={Color.DeepSkyBlue,Color.Magenta,Color.FromArgb(255,190,35)};
        for(int x=-270;x<=270;x+=16){Color c=cs[Math.Abs(x/16)%3];AddEllipsoid(m,new Vec3(x,-20,7),1.6,1.6,1.6,6,4,c,true);AddEllipsoid(m,new Vec3(x,20,7),1.6,1.6,1.6,6,4,c,true);}
        m.RecalculateNormals();return m;
    }
    static void Box(Mesh m,Vec3 c,double dx,double dy,double dz,Color top,Color side)
    {double x=dx/2,y=dy/2,z=dz/2;int[] p={m.Add(c+new Vec3(-x,-y,-z)),m.Add(c+new Vec3(x,-y,-z)),m.Add(c+new Vec3(x,y,-z)),m.Add(c+new Vec3(-x,y,-z)),m.Add(c+new Vec3(-x,-y,z)),m.Add(c+new Vec3(x,-y,z)),m.Add(c+new Vec3(x,y,z)),m.Add(c+new Vec3(-x,y,z))};m.Quad(p[4],p[5],p[6],p[7],top);m.Quad(p[1],p[0],p[4],p[5],side);m.Quad(p[2],p[1],p[5],p[6],side);m.Quad(p[3],p[2],p[6],p[7],ColorUtil.Scale(side,.8));m.Quad(p[0],p[3],p[7],p[4],ColorUtil.Scale(side,.65));m.Quad(p[0],p[1],p[2],p[3],ColorUtil.Scale(side,.5));}
    static void AddEllipsoid(Mesh m,Vec3 c,double rx,double ry,double rz,int lon,int lat,Color color,bool emissive=false)
    {int[,] p=new int[lat+1,lon];for(int i=0;i<=lat;i++){double v=-Math.PI/2+Math.PI*i/lat;for(int j=0;j<lon;j++){double u=2*Math.PI*j/lon;p[i,j]=m.Add(c+new Vec3(rx*Math.Cos(v)*Math.Cos(u),ry*Math.Cos(v)*Math.Sin(u),rz*Math.Sin(v)));}}for(int i=0;i<lat;i++)for(int j=0;j<lon;j++){int k=(j+1)%lon;m.Quad(p[i,j],p[i,k],p[i+1,k],p[i+1,j],color,emissive);}}
    static void AddFin(Mesh m,Vec3 baseP,Vec3 tangent,Vec3 side,Color c,double h=9){int a=m.Add(baseP-side*3-tangent*3),b=m.Add(baseP+side*3-tangent*3),d=m.Add(baseP+tangent*3),tip=m.Add(baseP+tangent*1.5+new Vec3(0,0,h));m.Face(a,b,tip,c);m.Face(b,d,tip,ColorUtil.Scale(c,.8));m.Face(d,a,tip,ColorUtil.Scale(c,.65));}
    static void AddBeam(Mesh m,Vec3 a,Vec3 b,double r,Color c){Vec3 d=(b-a).Unit(),u=Vec3.Cross(d,new Vec3(0,0,1)).Unit();if(u.Length()<.1)u=new Vec3(0,1,0);Vec3 v=Vec3.Cross(d,u).Unit();int sides=6;int[] r0=new int[sides],r1=new int[sides];for(int i=0;i<sides;i++){double q=2*Math.PI*i/sides;r0[i]=m.Add(a+u*(Math.Cos(q)*r)+v*(Math.Sin(q)*r));r1[i]=m.Add(b+u*(Math.Cos(q)*r)+v*(Math.Sin(q)*r));}for(int i=0;i<sides;i++){int j=(i+1)%sides;m.Quad(r0[i],r1[i],r1[j],r0[j],c);}}
    static void Cone(Mesh m,Vec3 baseP,Vec3 tip,double r,int sides,Color c){Vec3 d=(tip-baseP).Unit(),u=Vec3.Cross(d,new Vec3(0,0,1)).Unit();if(u.Length()<.1)u=new Vec3(0,1,0);Vec3 v=Vec3.Cross(d,u);int it=m.Add(tip);for(int i=0;i<sides;i++){double a=2*Math.PI*i/sides,b=2*Math.PI*(i+1)/sides;int p=m.Add(baseP+u*(Math.Cos(a)*r)+v*(Math.Sin(a)*r));int q=m.Add(baseP+u*(Math.Cos(b)*r)+v*(Math.Sin(b)*r));m.Face(p,q,it,c);}}
    static void AddTubeCurve(Mesh m,Vec3[] cp,double radius,int sides,Color c){var pts=new List<Vec3>();for(int i=0;i<=24;i++){double t=i/24.0,s=1-t;pts.Add(cp[0]*(s*s*s)+cp[1]*(3*s*s*t)+cp[2]*(3*s*t*t)+cp[3]*(t*t*t));}int[,] r=new int[pts.Count,sides];for(int i=0;i<pts.Count;i++){Vec3 tan=(pts[Math.Min(i+1,pts.Count-1)]-pts[Math.Max(0,i-1)]).Unit(),u=Vec3.Cross(tan,new Vec3(0,0,1)).Unit();if(u.Length()<.1)u=new Vec3(0,1,0);Vec3 v=Vec3.Cross(tan,u).Unit();double rr=radius*(1-i/(double)pts.Count*.55);for(int j=0;j<sides;j++){double a=2*Math.PI*j/sides;r[i,j]=m.Add(pts[i]+u*(Math.Cos(a)*rr)+v*(Math.Sin(a)*rr));}}for(int i=0;i<pts.Count-1;i++)for(int j=0;j<sides;j++){int k=(j+1)%sides;m.Quad(r[i,j],r[i+1,j],r[i+1,k],r[i,k],c);}}
}

using System.Drawing.Drawing2D;

namespace DragonBridge3D_Studio;

public sealed class MainForm:Form
{
    readonly RenderPanel canvas=new(){Dock=DockStyle.Fill,BackColor=Color.Black,TabStop=true};
    readonly Panel side=new(){Dock=DockStyle.Right,Width=285,BackColor=Color.FromArgb(15,21,35),Padding=new Padding(12)};
    readonly Scene scene=DragonBridgeBuilder.Build();readonly Camera3D camera=new();readonly SoftwareRenderer renderer=new();
    readonly System.Windows.Forms.Timer timer=new(){Interval=30};readonly Random rnd=new(2026);
    readonly ComboBox cmbSurface=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=245};readonly ComboBox cmbHidden=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=245};
    readonly Label status=new(){ForeColor=Color.FromArgb(255,210,70),Width=245,Height=64};readonly Label stats=new(){ForeColor=Color.Gainsboro,Width=245,Height=80};
    readonly CheckBox night=new(){Text="Chế độ ban đêm + LED",Checked=true,ForeColor=Color.White,AutoSize=true};readonly CheckBox autoRotate=new(){Text="Tự động xoay",ForeColor=Color.White,AutoSize=true};
    Bitmap? frame;Point last;bool dragging;int animMode,fireRound=1,fireShot=1,waterBurst=1;double phase;double fps;DateTime lastFrame=DateTime.Now;
    public MainForm()
    {
        Text="DRAGON BRIDGE 3D STUDIO • BỀ MẶT ĐA GIÁC & KHỬ MẶT KHUẤT";Width=1500;Height=900;MinimumSize=new Size(1100,680);StartPosition=FormStartPosition.CenterScreen;KeyPreview=true;
        Controls.Add(canvas);Controls.Add(side);BuildUI();
        canvas.Paint+=PaintCanvas;canvas.MouseDown+=MouseDownCanvas;canvas.MouseMove+=MouseMoveCanvas;canvas.MouseUp+=(s,e)=>dragging=false;canvas.MouseWheel+=MouseWheelCanvas;canvas.MouseEnter+=(s,e)=>canvas.Focus();KeyDown+=KeyDownForm;timer.Tick+=Tick;timer.Start();
    }
    void BuildUI()
    {
        var title=new Label{Text="DRAGON BRIDGE\n3D STUDIO",ForeColor=Color.White,Font=new Font("Segoe UI",17,FontStyle.Bold),Dock=DockStyle.Top,Height=72};var f=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(0,8,0,0)};
        side.Controls.Add(f); side.Controls.Add(title); title.BringToFront();
        f.Controls.Add(Section("TRÌNH DIỄN"));f.Controls.Add(Button("▶ TOÀN BỘ",Color.FromArgb(177,116,24),(s,e)=>StartAll()));f.Controls.Add(Button("🔥 LỬA 2 × 9",Color.FromArgb(180,52,22),(s,e)=>StartFire()));f.Controls.Add(Button("💧 NƯỚC 3 ĐỢT",Color.FromArgb(18,103,173),(s,e)=>StartWater()));f.Controls.Add(Button("■ DỪNG",Color.FromArgb(65,72,88),(s,e)=>StopFx()));
        f.Controls.Add(Section("BỀ MẶT ĐA GIÁC"));cmbSurface.Items.AddRange(Enum.GetNames(typeof(SurfaceMode)));cmbSurface.SelectedItem=SurfaceMode.SolidEdges.ToString();cmbSurface.SelectedIndexChanged+=(s,e)=>canvas.Invalidate();f.Controls.Add(cmbSurface);
        f.Controls.Add(Section("KHỬ MẶT KHUẤT"));cmbHidden.Items.AddRange(Enum.GetNames(typeof(HiddenMode)));cmbHidden.SelectedItem=HiddenMode.BackFaceZBuffer.ToString();cmbHidden.SelectedIndexChanged+=(s,e)=>canvas.Invalidate();f.Controls.Add(cmbHidden);
        f.Controls.Add(Section("CAMERA"));f.Controls.Add(Button("GÓC HERO 3/4",Color.FromArgb(48,77,112),(s,e)=>Preset(-25,14,1.0,new Vec3(0,0,12))));f.Controls.Add(Button("CẬN ĐẦU RỒNG",Color.FromArgb(48,77,112),(s,e)=>Preset(-18,8,2.25,new Vec3(260,0,48))));f.Controls.Add(Button("TOÀN CẢNH NGANG",Color.FromArgb(48,77,112),(s,e)=>Preset(-3,7,.92,new Vec3(0,0,15))));f.Controls.Add(Button("ĐUÔI HOA SEN",Color.FromArgb(48,77,112),(s,e)=>Preset(160,10,2.1,new Vec3(-255,0,40))));
        f.Controls.Add(night);f.Controls.Add(autoRotate);f.Controls.Add(Section("THỐNG KÊ"));f.Controls.Add(stats);f.Controls.Add(status);f.Controls.Add(new Label{Text="Chuột trái: xoay • Con lăn: zoom\nF: lửa • W: nước • Space: toàn bộ\nH: đổi khử khuất • M: đổi bề mặt\nR: đặt lại camera",ForeColor=Color.Silver,Width=245,Height=90});
    }
    Label Section(string t)=>new(){Text=t,ForeColor=Color.FromArgb(255,202,67),Font=new Font("Segoe UI",9,FontStyle.Bold),AutoSize=true,Margin=new Padding(0,12,0,5)};
    Button Button(string t,Color c,EventHandler h){var b=new Button{Text=t,Width=245,Height=39,BackColor=c,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Font=new Font("Segoe UI",9,FontStyle.Bold),Margin=new Padding(0,0,0,6)};b.FlatAppearance.BorderSize=0;b.Click+=h;return b;}
    void PaintCanvas(object? s,PaintEventArgs e)
    {
        var sm=Enum.Parse<SurfaceMode>(cmbSurface.SelectedItem?.ToString()??"SolidEdges");var hm=Enum.Parse<HiddenMode>(cmbHidden.SelectedItem?.ToString()??"BackFaceZBuffer");
        frame?.Dispose();frame=renderer.Render(scene,camera,canvas.ClientSize.Width,canvas.ClientSize.Height,sm,hm,night.Checked);e.Graphics.DrawImageUnscaled(frame,0,0);DrawHUD(e.Graphics);
        var now=DateTime.Now;double dt=(now-lastFrame).TotalSeconds;if(dt>0)fps=fps*.88+.12/dt;lastFrame=now;
        stats.Text=$"Đỉnh: {scene.VertexCount:N0}\nTam giác: {renderer.Stats.InputTriangles:N0}\nLoại mặt: {renderer.Stats.CulledTriangles:N0}\nVẽ: {renderer.Stats.DrawnTriangles:N0} • FPS ≈ {fps:0}";
    }
    void DrawHUD(Graphics g)
    {
        g.SmoothingMode=SmoothingMode.AntiAlias;DrawFlag(g,new Rectangle(20,18,90,58));using var f=new Font("Segoe UI",13,FontStyle.Bold);using var b=new SolidBrush(Color.White);g.DrawString("CẦU RỒNG ĐÀ NẴNG",f,b,126,24);using var f2=new Font("Segoe UI",9);using var b2=new SolidBrush(Color.FromArgb(220,218,232,245));g.DrawString("Mô hình bề mặt đa giác • Software Z-buffer",f2,b2,127,51);
        int x=canvas.Width-190,y=22;using var bg=new SolidBrush(Color.FromArgb(150,8,18,34));g.FillRoundedRectangle(bg,new Rectangle(x,y,165,56),12);using var p=new Pen(Color.FromArgb(255,210,62),2);g.DrawArc(p,x+12,y+13,42,28,190,160);g.DrawArc(p,x+46,y+9,48,34,190,160);g.DrawString("ĐÀ NẴNG",new Font("Segoe UI",11,FontStyle.Bold),Brushes.White,x+67,y+27);
    }
    static void DrawFlag(Graphics g,Rectangle r){using var red=new SolidBrush(Color.FromArgb(218,37,29));g.FillRectangle(red,r);PointF[] star=new PointF[10];float cx=r.X+r.Width/2f,cy=r.Y+r.Height/2f,ro=r.Height*.30f,ri=ro*.382f;for(int i=0;i<10;i++){double a=-Math.PI/2+i*Math.PI/5;float rr=i%2==0?ro:ri;star[i]=new PointF(cx+(float)Math.Cos(a)*rr,cy+(float)Math.Sin(a)*rr);}using var gold=new SolidBrush(Color.FromArgb(255,224,35));g.FillPolygon(gold,star);}
    void Tick(object? s,EventArgs e){double dt=timer.Interval/1000.0;if(autoRotate.Checked)camera.Yaw+=dt*5;UpdateAnimation(dt);UpdateParticles(dt);canvas.Invalidate();}
    void StartAll(){InitFx(3);status.Text="Trình diễn toàn bộ";}void StartFire(){InitFx(1);status.Text="Lửa: lượt 1/2 • lần 1/9";}void StartWater(){InitFx(2);status.Text="Nước: đợt 1/3";}
    void InitFx(int m){animMode=m;fireRound=1;fireShot=1;waterBurst=1;phase=0;scene.Particles.Clear();}
    void StopFx(){animMode=0;scene.Particles.Clear();status.Text="Đã dừng hiệu ứng";}
    void UpdateAnimation(double dt)
    {
        if(animMode==0)return;phase+=dt;
        if(animMode==1||animMode==3)
        {
            if(phase<.38)SpawnFire(10);if(phase>=.70){phase=0;fireShot++;if(fireShot>9){fireShot=1;fireRound++;if(fireRound>2){if(animMode==3){animMode=2;waterBurst=1;phase=-.8;scene.Particles.Clear();return;}animMode=0;status.Text="Hoàn tất 18 lần phun lửa";return;}}}
            status.Text=$"Lửa: lượt {fireRound}/2 • lần {Math.Min(fireShot,9)}/9\nTổng {(fireRound-1)*9+Math.Min(fireShot,9)}/18";
        }
        else
        {
            if(phase>=0&&phase<2.1)SpawnWater(14);if(phase>=2.9){phase=0;waterBurst++;if(waterBurst>3){animMode=0;status.Text="Hoàn tất 3 đợt phun nước";return;}}status.Text=$"Nước: đợt {Math.Min(waterBurst,3)}/3";
        }
    }
    void SpawnFire(int n){for(int i=0;i<n;i++){double q=rnd.NextDouble();scene.Particles.Add(new Particle{P=new Vec3(300,(rnd.NextDouble()-.5)*3,42+(rnd.NextDouble()-.5)*2),V=new Vec3(115+rnd.NextDouble()*55,(rnd.NextDouble()-.5)*25,10+(rnd.NextDouble()-.5)*22),Life=.55+rnd.NextDouble()*.45,Size=7+rnd.NextDouble()*9,Kind=q<.15?ParticleKind.Smoke:q<.35?ParticleKind.Ember:ParticleKind.Fire,Color=q<.15?Color.FromArgb(90,90,82,76):q<.55?Color.FromArgb(220,255,72,12):Color.FromArgb(245,255,218,35)});}}
    void SpawnWater(int n){for(int i=0;i<n;i++)scene.Particles.Add(new Particle{P=new Vec3(300,(rnd.NextDouble()-.5)*4,42),V=new Vec3(95+rnd.NextDouble()*43,(rnd.NextDouble()-.5)*40,35+(rnd.NextDouble()-.5)*18),Life=1.4+rnd.NextDouble()*.8,Size=3+rnd.NextDouble()*4,Kind=rnd.NextDouble()<.18?ParticleKind.Mist:ParticleKind.Water,Color=Color.FromArgb(170,125+rnd.Next(100),215,255)});}
    void UpdateParticles(double dt){for(int i=scene.Particles.Count-1;i>=0;i--){var p=scene.Particles[i];p.Life-=dt;if(p.Life<=0){scene.Particles.RemoveAt(i);continue;}p.P+=p.V*dt;if(p.Kind==ParticleKind.Water||p.Kind==ParticleKind.Mist)p.V+=new Vec3(-3,0,-34)*dt;else if(p.Kind==ParticleKind.Smoke){p.V+=new Vec3(-15,0,15)*dt;p.Size*=1.015;}else{p.V+=new Vec3(-20,0,4)*dt;p.Size*=.985;}}if(scene.Particles.Count>2300)scene.Particles.RemoveRange(0,scene.Particles.Count-2300);}
    void MouseDownCanvas(object? s,MouseEventArgs e){if(e.Button==MouseButtons.Left){dragging=true;last=e.Location;}}void MouseMoveCanvas(object? s,MouseEventArgs e){if(!dragging)return;camera.Yaw+=(e.X-last.X)*.35;camera.Pitch=Math.Clamp(camera.Pitch-(e.Y-last.Y)*.3,-74,74);last=e.Location;canvas.Invalidate();}void MouseWheelCanvas(object? s,MouseEventArgs e){camera.Zoom=Math.Clamp(camera.Zoom*(e.Delta>0?1.1:.91),.35,3.2);canvas.Invalidate();}
    void KeyDownForm(object? s,KeyEventArgs e){if(e.KeyCode==Keys.F)StartFire();if(e.KeyCode==Keys.W)StartWater();if(e.KeyCode==Keys.Space)StartAll();if(e.KeyCode==Keys.Escape)StopFx();if(e.KeyCode==Keys.R){camera.Reset();canvas.Invalidate();}if(e.KeyCode==Keys.H){cmbHidden.SelectedIndex=(cmbHidden.SelectedIndex+1)%cmbHidden.Items.Count;}if(e.KeyCode==Keys.M){cmbSurface.SelectedIndex=(cmbSurface.SelectedIndex+1)%cmbSurface.Items.Count;}if(e.KeyCode==Keys.Left)camera.Yaw-=4;if(e.KeyCode==Keys.Right)camera.Yaw+=4;if(e.KeyCode==Keys.Up)camera.Pitch=Math.Min(74,camera.Pitch+4);if(e.KeyCode==Keys.Down)camera.Pitch=Math.Max(-74,camera.Pitch-4);}
    void Preset(double yaw,double pitch,double zoom,Vec3 target){camera.Yaw=yaw;camera.Pitch=pitch;camera.Zoom=zoom;camera.Target=target;canvas.Invalidate();}
}

public sealed class RenderPanel:Panel{public RenderPanel(){DoubleBuffered=true;ResizeRedraw=true;SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint,true);}}
public static class GraphicsExt{public static void FillRoundedRectangle(this Graphics g,Brush b,Rectangle r,int radius){using var path=new GraphicsPath();int d=radius*2;path.AddArc(r.X,r.Y,d,d,180,90);path.AddArc(r.Right-d,r.Y,d,d,270,90);path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.X,r.Bottom-d,d,d,90,90);path.CloseFigure();g.FillPath(b,path);}}

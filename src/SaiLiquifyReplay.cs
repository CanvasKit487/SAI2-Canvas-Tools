using System.IO;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Text;
using System.Threading.Tasks;

partial class Bridge:Form {
 [DllImport("user32")] static extern bool SetProcessDPIAware();
 [DllImport("user32")] static extern bool RegisterHotKey(IntPtr w,int id,int mods,int key);
 [DllImport("user32")] static extern bool UnregisterHotKey(IntPtr w,int id);
 [DllImport("user32")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32")] static extern IntPtr GetAncestor(IntPtr hwnd,int mode);
 [DllImport("user32")] static extern bool IsWindowEnabled(IntPtr hwnd);
 static IntPtr ActiveSai(){
 var w=GetForegroundWindow();var t=Title(w);
 if(t=="图层"||t=="工具"||t=="颜色"||t=="导航器"||t=="Layers"||t=="Layer"){
 var root=GetAncestor(w,3);if(IsWindowEnabled(root)&&Pid(root)==Pid(w)&&Sai(root))return root;}
 return w;}
 [DllImport("user32")] static extern bool SetForegroundWindow(IntPtr w);
 [DllImport("user32")] static extern int GetWindowThreadProcessId(IntPtr w,out int pid);
 [DllImport("user32",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr w,StringBuilder s,int n);
 [DllImport("user32")] static extern short GetAsyncKeyState(int k);
 [DllImport("user32")] static extern uint GetClipboardSequenceNumber();
 [DllImport("user32")] static extern IntPtr GetClipboardOwner();
 [DllImport("user32")] static extern bool OpenClipboard(IntPtr w);
 [DllImport("user32")] static extern bool CloseClipboard();
 [DllImport("user32")] static extern bool EmptyClipboard();
 [DllImport("user32")] static extern IntPtr GetClipboardData(int i);
 [DllImport("user32")] static extern IntPtr SetClipboardData(int i,IntPtr h);
 [DllImport("kernel32")] static extern IntPtr GlobalLock(IntPtr h);
 [DllImport("kernel32")] static extern IntPtr GlobalAlloc(int f,IntPtr n);
 [DllImport("kernel32")] static extern IntPtr GlobalFree(IntPtr h);
 [DllImport("kernel32")] static extern int GlobalSize(IntPtr h);
 [DllImport("kernel32")] static extern bool GlobalUnlock(IntPtr h);
 static int Pid(IntPtr w){int p;GetWindowThreadProcessId(w,out p);return p;}
 static string Title(IntPtr w){var s=new StringBuilder(1024);GetWindowText(w,s,1024);return s.ToString();}
 static bool Sai(IntPtr w){try{return Title(w).StartsWith("PaintTool SAI Ver.2")&&Title(w).Contains(" - ")&&Process.GetProcessById(Pid(w)).ProcessName.ToLower()=="sai2";}catch{return false;}}
 void Open(){for(int i=0;i<20;i++){if(OpenClipboard(Handle))return;Thread.Sleep(15);}throw new Exception("剪贴板正忙");}
 byte[] Read(int pid){
 Open();try{
 if(Pid(GetClipboardOwner())!=pid)throw new Exception("未收到 SAI 图像");
 var h=GetClipboardData(17);int size=GlobalSize(h);
 if(size<124||size>160000256)throw new Exception("需要普通图层，最大 4000 万像素");
 var p=GlobalLock(h);if(p==IntPtr.Zero)throw new Exception("读取失败");
 try{var b=new byte[size];Marshal.Copy(p,b,0,size);return b;}finally{GlobalUnlock(h);}
 }finally{CloseClipboard();}}
 void Write(byte[] b){
 var h=GlobalAlloc(2,(IntPtr)b.Length);if(h==IntPtr.Zero)throw new OutOfMemoryException();
 try{var p=GlobalLock(h);if(p==IntPtr.Zero)throw new OutOfMemoryException();
 Marshal.Copy(b,0,p,b.Length);GlobalUnlock(h);
 Open();try{if(!EmptyClipboard()||SetClipboardData(17,h)==IntPtr.Zero)throw new Exception("剪贴板写入失败");h=IntPtr.Zero;}finally{CloseClipboard();}
 }finally{if(h!=IntPtr.Zero)GlobalFree(h);}}
 NotifyIcon tray=new NotifyIcon();
 System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
 bool registered;volatile bool busy;
 Bridge(){
 var menu=new ContextMenu();menu.MenuItems.Add("原位液化  2.0  ·  Ctrl + Shift + L").Enabled=false;menu.MenuItems.Add("-");AddReplay(menu);
 tray.Icon=SystemIcons.Information;tray.Text="SAI · 液化 Ctrl+Shift+L | 回放 Ctrl+Shift+R";tray.ContextMenu=menu;tray.Visible=true;
 timer.Interval=100;timer.Tick+=delegate{
 bool want=!busy&&Sai(ActiveSai())&&Title(ActiveSai()).Contains("2026.04.05");
 Display(want);ReplayKey(want);if(want&&!registered){registered=RegisterHotKey(Handle,1,0x4006,76);if(!registered&&!warned){warned=true;Tell("Ctrl + Shift + L 已被占用");}}
 if(!want&&registered){UnregisterHotKey(Handle,1);registered=false;}
 };timer.Start();
 }
 bool warned;
 void Tell(string msg){tray.ShowBalloonTip(3500,"SAI 助手",msg,ToolTipIcon.Info);}
 protected override void WndProc(ref Message m){
 if(m.Msg==0x312&&!busy){if(m.WParam.ToInt32()==2){Toggle();return;}busy=true;if(bar!=null)bar.Hide();try{Run();}catch(Exception e){Log(e.Message);Tell(e.Message);}finally{busy=false;}return;}base.WndProc(ref m);}

 [StructLayout(LayoutKind.Sequential)]
 struct Rect{public int x,y,r,b;public Rectangle Box { get{return Rectangle.FromLTRB(x,y,r,b);} }}
 [DllImport("user32")] static extern bool GetWindowRect(IntPtr w,out Rect r);
 [DllImport("user32")] static extern int GetDlgCtrlID(IntPtr h);
 [DllImport("user32")] static extern IntPtr GetParent(IntPtr h);
 [DllImport("user32")] static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder b,int c);
 delegate bool EnumCb(IntPtr h,IntPtr p);
 [DllImport("user32")] static extern bool EnumChildWindows(IntPtr h,EnumCb cb,IntPtr p);
 [DllImport("user32")] static extern bool EnumWindows(EnumCb cb,IntPtr p);
 static Rectangle Box(IntPtr w){Rect r;GetWindowRect(w,out r);return r.Box;}
 static List<IntPtr> Windows(int pid){
 var a=new List<IntPtr>();
 EnumWindows(delegate(IntPtr h,IntPtr p){if(Pid(h)==pid&&IsWindowVisible(h)){
 a.Add(h);EnumChildWindows(h,delegate(IntPtr c,IntPtr d){if(IsWindowVisible(c))a.Add(c);return true;},IntPtr.Zero);}
 return true;},IntPtr.Zero);return a;}
 static string Class(IntPtr h){var s=new StringBuilder(200);GetClassName(h,s,200);return s.ToString();}
 [Conditional("TRACE_LIQUIFY")] static void Log(object msg){System.Diagnostics.Debug.WriteLine(msg);}

 [DllImport("user32")] static extern IntPtr WindowFromPoint(Point p);
 [DllImport("user32")] static extern bool PostMessage(IntPtr h,int m,IntPtr w,IntPtr l);
 [DllImport("dwmapi")] static extern int DwmFlush();
 [DllImport("user32")] static extern bool GetCursorPos(out Point p);
 IntPtr sai,layers,canvas,blend,scale,angle,activeDoc;
 int pid;
 string title;
 Rectangle panel,view;
 List<Rectangle> holes=new List<Rectangle>();
 void Setup(){
 sai=ActiveSai();if(!Sai(sai))throw new Exception("未检测到画布");
 pid=Pid(sai);title=Title(sai).Replace(" (*)","");
 for(int i=0;i<180&&(GetAsyncKeyState(17)<0||GetAsyncKeyState(16)<0||GetAsyncKeyState(76)<0);i++)Thread.Sleep(10);
 if(GetAsyncKeyState(76)<0||GetAsyncKeyState(17)<0||GetAsyncKeyState(16)<0||ActiveSai()!=sai)throw new Exception("请松开按键");
 if(GetForegroundWindow()!=sai){SetForegroundWindow(sai);Thread.Sleep(90);}
 layers=canvas=blend=scale=angle=activeDoc=IntPtr.Zero;holes.Clear();
 foreach(var h in Windows(pid)){
 int id=GetDlgCtrlID(h);
 if(id==131631)layers=h;
 if(id==131571)canvas=h;
 if(id==131613)blend=h;
 if(id==131548)scale=h;
 if(id==131552)angle=h;
 if(h!=sai&&Class(h)=="sflRootWindow")holes.Add(Box(h));
 if(activeDoc==IntPtr.Zero&&GetDlgCtrlID(GetParent(GetParent(h)))==131571&&Title(h).Contains("%"))activeDoc=h;
 }
 if(layers==IntPtr.Zero||canvas==IntPtr.Zero||scale==IntPtr.Zero||angle==IntPtr.Zero||activeDoc==IntPtr.Zero)throw new Exception("请显示图层面板和视图工具条");
 panel=Box(layers);view=Box(activeDoc);
 view.Width-=25;view.Height-=25;if(!Screen.FromHandle(sai).Bounds.Contains(view))throw new Exception("请把 SAI 窗口完整放在一个显示器上");
 if(view.Width<740||view.Height<140||!Screen.FromHandle(sai).Bounds.Contains(panel))throw new Exception("请展开窗口并显示图层面板");
 Log("view "+view+" panel "+panel+" "+Title(blend)+" scale="+Title(scale)+" angle="+Title(angle));
 Check();}
 void Check(){
 if(GetAsyncKeyState(1)<0||ActiveSai()!=sai||!IsWindowEnabled(sai)||Pid(sai)!=pid||Title(sai).Replace(" (*)","")!=title||Box(layers)!=panel||!IsWindowVisible(activeDoc)||Box(activeDoc).X!=view.X||Box(activeDoc).Y!=view.Y)throw new Exception("SAI 画布或焦点已变化，已停止");
 }
 void Key(string k,int wait=48){Check();SendKeys.SendWait(k);Thread.Sleep(wait);Check();}
 Bitmap Grab(Rectangle r){return Render(r==panel?layers:activeDoc,r,2);}
 static int[] Pixels(Bitmap b){
 var a=new int[b.Width*b.Height];var l=b.LockBits(new Rectangle(0,0,b.Width,b.Height),ImageLockMode.ReadOnly,b.PixelFormat);try{Marshal.Copy(l.Scan0,a,0,a.Length);}finally{b.UnlockBits(l);}return a;}
 int[] Frame(Rectangle r){DwmFlush();using(var b=Grab(r))return Pixels(b);}
 byte[] CopyLayer(){
 uint seq=GetClipboardSequenceNumber();Key("^c",35);
 for(int i=0;i<110&&seq==GetClipboardSequenceNumber();i++)Thread.Sleep(10);
 if(seq==GetClipboardSequenceNumber())throw new Exception("图层为空或不能复制");
 var raw=Read(pid);int width=Num(raw,4),height=Num(raw,8);
 if(width<1||height<1||width>32000||height>32000||Num(raw,0)!=124||BitConverter.ToInt16(raw,14)!=32||136L+4L*width*height>raw.Length)throw new Exception("SAI 复制格式不可用");
 Log("copy "+width+"x"+height);
 return raw;}
 static int Num(byte[] b,int i){return BitConverter.ToInt32(b,i);}
 static void Put(byte[] b,int i,int v){Buffer.BlockCopy(BitConverter.GetBytes(v),0,b,i,4);}
 static byte[] NewDib(byte[] b,int w,int h){
 if(w<1||h<1||(long)w*h>40000000)throw new Exception("超出 4000 万像素处理上限");
 var a=new byte[136+w*h*4];Buffer.BlockCopy(b,0,a,0,136);Put(a,4,w);Put(a,8,h);Put(a,20,4*w*h);return a;}
 void Paste(byte[] b){Check();Write(b);if(GetClipboardOwner()!=Handle)throw new Exception("剪贴板已改变");Key("^v",105);}

 [DllImport("user32")]static extern bool PrintWindow(IntPtr h,IntPtr dest,uint flags);
 static Bitmap Render(IntPtr hwnd,Rectangle r,uint flags){
 var b=new Bitmap(r.Width,r.Height,PixelFormat.Format32bppRgb);
 using(var g=Graphics.FromImage(b)){var dc=g.GetHdc();try{if(!PrintWindow(hwnd,dc,flags))throw new Exception("读取 SAI 画布失败");}finally{g.ReleaseHdc(dc);}}
 return b;}
 public class Cover:Form {
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ExStyle|=0x08000080;return cp;}}
 protected override void OnPaint(PaintEventArgs e){
 base.OnPaint(e);
 var r=new Rectangle((Width-226)/2,Height-55,226,38);
 using(var brush=new SolidBrush(Color.FromArgb(230,36,39,48)))
 using(var font=new Font("Microsoft YaHei UI",15,GraphicsUnit.Pixel)){
 e.Graphics.FillRectangle(brush,r);
 TextRenderer.DrawText(e.Graphics,"正在定位图层，请稍候…",font,r,Color.FromArgb(169,237,226),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);}}
 public Cover(Rectangle r,List<Rectangle> panels,Bitmap im){
 ShowInTaskbar=false;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
 Bounds=r;AutoScaleMode=AutoScaleMode.None;BackgroundImage=im;BackgroundImageLayout=ImageLayout.None;DoubleBuffered=true;
 var reg=new Region(ClientRectangle);foreach(var h in panels){var box=h;box.Offset(-r.X,-r.Y);reg.Exclude(box);}Region=reg;
 }
 }

 class Row{
 public int x,y;
 public int[] a;
 public int stride;
 public int color(int i,int j){return a[(y+j)*stride+x+i]&0xffffff;}
 public bool Visible{get{int n=0;for(int j=9;j<=25;j++)for(int i=13;i<27;i++)if((color(i,j)&255)<105)n++;return n>10;}}
 public bool Matches(Row other,int below){
 if(other==null||other.x!=x||other.stride!=stride||other.y+below*65+60>=other.a.Length/stride)return false;
 int wrong=0;
 for(int j=12;j<51;j++)for(int i=40;i<85;i++){
 int p=color(i,j),q=other.color(i,j+65*below);
 if(Math.Abs((p&255)-(q&255))+Math.Abs((p>>16)-(q>>16))+Math.Abs((p>>8&255)-(q>>8&255))>32)wrong++;}
 return wrong<55;}
 public bool Changed(Row r){
 int n=0;
 for(int j=7;j<60;j++)for(int i=40;i<Math.Min(stride-x-30,172);i++){
 int u=color(i,j),v=r.color(i,j);
 if(Math.Abs((u&255)-(v&255))+Math.Abs((u>>16)-(v>>16))+Math.Abs((u>>8&255)-(v>>8&255))>110)n++;}
 return n>=5;}
 public bool Inserted(Row now){
 if(!Matches(now,1)||!now.Visible)return false;
 // The old row must now be unselected with its original thumbnail and eye state.
 int n=0;
 for(int j=12;j<54;j++)if(now.color(4,65+j)>0xe0e0e0)n++;
 return n>29 && now.y==y && now.Visible && now.color(19,65+16)!=0xb0b0b0;}
 }
 static bool Edge(int c){return (c&255)>218 && (c>>16&255)>90 && (c>>16&255)<168 && (c>>8&255)<168 && (c>>8&255)>70;}
 Row Selected(){
 Check();var a=Frame(panel);int s=panel.Width;
 for(int y=0;y<panel.Height-62;y++)for(int x=0;x<Math.Min(100,s-100);x++){
 if(!Edge(a[(y+10)*s+x])||!Edge(a[(y+51)*s+x]))continue;
 var r=new Row{a=a,x=x,y=y,stride=s};
 if(!Edge(r.color(4,0))||!Edge(r.color(4,61))||!Edge(r.color(8,15))||!Edge(r.color(32,15))||(r.color(4,20)&255)<224)continue;
 return r;}
 throw new Exception("请完整显示所选普通图层，使用默认大小的图层缩略图");}
 Row AfterInsert(Row was){
 Row now=null;for(int i=0;i<6;i++){now=Selected();if(was.Inserted(now)&&was.Changed(now))return now;Thread.Sleep(55);}
 throw new Exception("未能确认新增图层，已停止，请检查图层面板");}
 void Eye(Row row,bool visible){
 var current=Selected();if(!row.Matches(current,0)||row.y!=current.y)throw new Exception("选中图层已改变");
 if(current.Visible==visible)return;
 int x=row.x+20,y=row.y+17;
 if(WindowFromPoint(new Point(panel.X+x,panel.Y+y))!=layers)throw new Exception("图层可见性按钮被遮挡");
 var p=(IntPtr)((y<<16)|x);
 PostMessage(layers,0x201,(IntPtr)1,p);PostMessage(layers,0x202,IntPtr.Zero,p);
 Thread.Sleep(70);var now=Selected();Log("eye "+now.Visible+" at "+x+","+y);
 if(now.Visible!=visible||!current.Matches(now,0))throw new Exception("切换图层可见性失败");}
 float ReadNumber(IntPtr h){
 string s=Title(h).Replace("%","").Replace("°","").Trim();float f;
 if(!float.TryParse(s,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out f))throw new Exception("无法读取视图比例 "+s);
 return f;}
 float zoom,rotation;
 Point saved;
 void Park(){GetCursorPos(out saved);Cursor.Position=new Point(view.X+view.Width/2,Box(scale).Y+6);Thread.Sleep(30);}
 void Restore(){Cursor.Position=saved;}

 class Spot{public double X,Y,U,V;public int N;}
 Dictionary<int,Spot> spots=new Dictionary<int,Spot>();
 byte[] Pattern(byte[] b,int width,int height){
 spots.Clear();var p=NewDib(b,width,height);
 int side=Math.Max(3,(int)Math.Ceiling(11/zoom));
 int cols=Math.Min(64,Math.Max(2,(int)(width*zoom/85)+2)),rows=Math.Min(64,Math.Max(2,(int)(height*zoom/85)+2));
 cols=Math.Min(cols,width/(side*2));rows=Math.Min(rows,height/(side*2));
 for(int j=0;j<rows;j++)for(int i=0;i<cols;i++){
 int x=(int)((i+.5)*width/cols-side*.5),y=(int)((j+.5)*height/rows-side*.5);
 int rgb=((12+i*3)<<16)|0xf900|(12+j*3);
 spots[rgb]=new Spot{X=x+side*.5,Y=y+side*.5};
 int d=rgb|unchecked((int)0xff000000);
 for(int v=y;v<y+side;v++)for(int u=x;u<x+side;u++){
 int k=136+((height-1-v)*width+u)*4;
 p[k]=(byte)d;p[k+1]=(byte)(d>>8);p[k+2]=(byte)(d>>16);p[k+3]=255;}}
 Put(p,136+(height-1)*width*4,unchecked((int)0xff80fc29));return p;}
 // Estimate the view transform from known pixel centers, excluding floating panels.
 Map Locate(int[] baseline,int[] marked){
 for(int i=0;i<marked.Length;i++){
 int rgb=marked[i]&0xffffff;
 if((rgb&0xff00)!=0xf900||rgb==(baseline[i]&0xffffff))continue;
 Spot s;if(!spots.TryGetValue(rgb,out s))continue;
 int x=i%view.Width,y=i/view.Width;
 s.U+=x+.5;s.V+=y+.5;s.N++;}
 var pts=new List<Spot>();
 foreach(var p in spots.Values)if(p.N>=9){p.U/=p.N;p.V/=p.N;pts.Add(p);}
 Log("marks "+pts.Count+" of "+spots.Count);
 if(pts.Count<3)return null;
 return FindView(pts);}

 // Fit an orthogonal transform in both orientations. SAI rounds zoom and angle labels.
 Map Fit(List<Spot> pts,int mirror){
 if(pts.Count<3)return null;
 double x=0,y=0,u=0,v=0,xx=0,yy=0,xy=0,a=0,b=0;
 foreach(var p in pts){x+=p.X;y+=p.Y;u+=p.U;v+=p.V;}
 x/=pts.Count;y/=pts.Count;u/=pts.Count;v/=pts.Count;
 foreach(var p in pts){
 double X=(p.X-x)*mirror,Y=p.Y-y,U=p.U-u,V=p.V-v;
 xx+=X*X;yy+=Y*Y;xy+=X*Y;a+=X*U+Y*V;b+=X*V-Y*U;}
 if(xx*yy-xy*xy<1)return null;
 var m=new Map(zoom,rotation,mirror);
 m.c=a/(xx+yy);m.s=b/(xx+yy);
 m.z=(float)Math.Sqrt(m.c*m.c+m.s*m.s);
 m.deg=(float)(Math.Atan2(m.s,m.c)*180/Math.PI);
 if(Math.Abs(m.z-zoom)>.0052+zoom*.012||Math.Abs(Math.Abs(m.deg)-Math.Abs(rotation))>1.4)return null;
 if(Math.Abs(m.c-zoom)<.0015&&rotation==0&&Math.Abs(m.s)<.001&&Math.Abs(zoom*8-Math.Round(zoom*8))<.0001){m.c=zoom;m.s=0;m.z=zoom;m.deg=0;}
 if(rotation==0){m.s=0;m.z=(float)m.c;}if(m.z<=0)return null;
 m.tx=u-m.X(x,y);m.ty=v-m.Y(x,y);
 return m;}
 static double Error(Map m,Spot p){
 double a=p.U-m.X(p.X,p.Y),b=p.V-m.Y(p.X,p.Y);return a*a+b*b;}
 Map FindView(List<Spot> pts){
 Map best=null;int top=0;var rng=new Random(417);
 foreach(int flip in new[]{1,-1}){
 for(int t=0;t<55;t++){
 var seed=pts;if(t>0)seed=new List<Spot>{pts[rng.Next(pts.Count)],pts[rng.Next(pts.Count)],pts[rng.Next(pts.Count)]};
 var m=Fit(seed,flip);if(m==null)continue;
 var good=pts.FindAll(p=>Error(m,p)<2.25);
 if(good.Count<=top||good.Count<Math.Max(3,pts.Count*.6))continue;
 var fit=Fit(good,flip);if(fit==null)continue;
 best=fit;top=good.Count;if(top==pts.Count)break;
 }}
 if(best!=null)Log("calibrated "+best.tx+","+best.ty+" scale "+best.z+" angle "+best.deg+" mirror "+best.flip+" points "+top);
 return best;}

 int offsetX,offsetY;
 Map Measure(byte[] b,Row original){
 int w=Num(b,4),h=Num(b,8);
 var mark=Pattern(b,w,h);
 if(Pid(GetClipboardOwner())!=pid)throw new Exception("剪贴板已改变");
 Key("^v",95);var dup=AfterInsert(original);Log("dup");
 var clean=Frame(view);
 Paste(mark);var tags=AfterInsert(dup);Log("tags");
 var frame=Frame(view);
 // Merge only two verified temporary layers. The source remains beneath both.
 if(!original.Matches(tags,2)||!dup.Inserted(Selected()))throw new Exception("副本校验未通过");
 Key("^e",85);var merged=Selected();
 if(!original.Inserted(merged))throw new Exception("临时图层未合并");
 byte[] anchored=null;
 Key("^a");
 try{anchored=CopyLayer();}
 finally{
 Check();Key("^z");var a=Selected();
 if(original.Inserted(a)&&merged.Matches(a,0))Key("^z",75);
 if(!dup.Inserted(Selected())||!original.Matches(Selected(),2))throw new Exception("定位层状态变化，请检查临时图层");
 Key("^z",90);
 if(!original.Inserted(Selected())||!dup.Matches(Selected(),0))throw new Exception("副本状态变化，请检查临时图层");
 Key("^z",90);
 var last=Selected();
 if(!original.Matches(last,0)||last.y!=original.y||!last.Visible)throw new Exception("请检查当前图层");
 Log("restored");}
 int aw=Num(anchored,4),ah=Num(anchored,8);offsetX=aw-w;offsetY=ah-h;
 Log("offset "+offsetX+","+offsetY);
 if(offsetX<0||offsetY<0||Num(anchored,136+4*(ah-1)*aw)!=unchecked((int)0xff80fc29))throw new Exception("画布原点校验失败");
 int checkedPixels=0,bad=0;
 for(int y=0;y<h;y++)for(int x=0;x<w;x++){
 int i=136+4*(y*w+x);if(b[i+3]==0)continue;
 int ax=x+offsetX,ay=h-1-y+offsetY;if(ax<w&&ay<h&&mark[136+4*((h-1-ay)*w+ax)+3]!=0)continue;
 int j=136+4*(y*aw+ax);checkedPixels++;
 for(int k=0;k<4;k++)if(Math.Abs(b[i+k]-anchored[j+k])>2){bad++;break;}}
 Log("checked "+checkedPixels+" bad "+bad);
 if(checkedPixels<1||bad>checkedPixels*.001)throw new Exception("无法确认原位像素");
 var m=Locate(clean,frame);
 if(m==null||w*zoom<125||h*zoom<90||Math.Max(aw/(float)w,ah/(float)h)>2.85){
 int width=Math.Max(aw,(int)(150/zoom)),height=Math.Max(ah,(int)(150/zoom));
 var grid=Pattern(b,width,height);
 clean=Frame(view);Paste(grid);AfterInsert(original);frame=Frame(view);
 Key("^z",100);if(!original.Matches(Selected(),0))throw new Exception("请检查定位层");
 m=Locate(clean,frame)??m;}
 if(m==null)throw new Exception("无法定位，请缩小视图以显示整个画布");
 return m;}

 void Run(bool gradient=false){
 Setup();
 zoom=ReadNumber(scale)/100;rotation=ReadNumber(angle);
 if(zoom<.04||zoom>32||!(Title(blend)=="正常"||Title(blend)=="Normal"))throw new Exception("请选择正常混合的普通图层");
 if(!Title(sai).Contains("2026.04.05"))throw new Exception("本版适用于 SAI2 2026.04.05");
 Park();
 byte[] output=null;Row row=null;Bitmap bg=null,original=null;
 try{
 row=Selected();Log("row "+row.x+","+row.y+" eye "+row.Visible);
 if(!row.Visible||row.y+195>=panel.Height-25)throw new Exception("请先显示图层，并在下方留出两行空间");
 original=Grab(view);Map m;byte[] b;
 using(var cover=new Cover(view,holes,original)){
 cover.Show();cover.Refresh();Check();
 Key("^a");try{b=CopyLayer();}finally{Key("^d");}
 try{m=Measure(b,row);}
 finally{
 // The calibration data must never be the image left on the clipboard.
 if(ActiveSai()==sai&&(GetClipboardOwner()==Handle||Pid(GetClipboardOwner())==pid)){
 var restored=Selected();
 if(row.Matches(restored,0)&&!row.Changed(restored)){
 Key("^a");try{var test=CopyLayer();
 if(test.Length!=b.Length)throw new Exception("图层尺寸变化，已取消");
 for(int k=136;k<test.Length;k++)if(test[k]!=b[k])throw new Exception("图层内容变化，已取消");
 }finally{Key("^d");}
 }else Write(b);
 }
 }
 try{Eye(row,false);DwmFlush();bg=Grab(view);}finally{if(ActiveSai()==sai)Eye(row,true);}
 cover.Close();}
 Restore();Check();
 using(var editor=new Editor(b,view,m,offsetX,offsetY,holes,original,bg,gradient)){
 if(editor.ShowDialog()!=DialogResult.OK)return;
 output=editor.Export();}
 }finally{if(original!=null)original.Dispose();if(bg!=null)bg.Dispose();if(bg==null)Restore();}
 if(output==null)return;
 SetForegroundWindow(sai);Thread.Sleep(100);Check();Park();
 try{
 var current=Selected();
 if(!row.Matches(current,0)||row.Changed(current)||row.y!=current.y||!current.Visible||zoom!=ReadNumber(scale)/100||rotation!=ReadNumber(angle))throw new Exception("图层或视图已变化，已取消写入");
 Paste(output);var result=AfterInsert(current);
 Log("pasted "+Num(output,4)+"x"+Num(output,8));
 HideSource(result,current);
 }finally{Restore();}
 }
 void HideSource(Row result,Row source){
 var r=Selected();
 if(!source.Inserted(r)||!result.Matches(r,0))throw new Exception("检查原图层可见性");
 int x=r.x+20,y=r.y+65+17;
 if(WindowFromPoint(new Point(panel.X+x,panel.Y+y))!=layers)throw new Exception("请手动隐藏原图层");
 var pt=(IntPtr)((y<<16)|x);
 PostMessage(layers,0x201,(IntPtr)1,pt);PostMessage(layers,0x202,IntPtr.Zero,pt);
 Thread.Sleep(100);var now=Selected();
 var prev=new Row{stride=now.stride,a=now.a,x=now.x,y=now.y+65};
 Log("original visible="+prev.Visible);
 if(prev.Visible)Tell("请手动隐藏原图层");}

 [STAThread] static void Main(){
 bool primary;using(var mutex=new Mutex(true,"Local\\SaiPushApril26",out primary)){
 if(!primary)return;
 SetProcessDPIAware();Application.EnableVisualStyles();
 using(var b=new Bridge()){try{Application.Run();}finally{b.tray.Dispose();b.timer.Dispose();}}
 }}
}

class Map{
 public double tx,ty,c,s;public float z,deg;public int flip;
 public Map(float zoom,float angle,int mirror){z=zoom;deg=angle;flip=mirror;c=Math.Cos(angle*Math.PI/180)*zoom;s=Math.Sin(angle*Math.PI/180)*zoom;}
 public double X(double x,double y){return tx+c*x*flip-s*y;}
 public double Y(double x,double y){return ty+s*x*flip+c*y;}
 public PointF Screen(double x,double y){return new PointF((float)X(x,y),(float)Y(x,y));}
 public PointF World(float x,float y){return new PointF((float)(((x-tx)*c+(y-ty)*s)*flip/(z*z)),(float)(((y-ty)*c-(x-tx)*s)/(z*z)));}
}

struct StrokePoint {
 public float x,y,r,s;public int mode;
 public StrokePoint(float a,float b,float radius,float strength,int type){x=a;y=b;r=radius;s=strength;mode=type;}
}
partial class Editor:Form {
 byte[] data;int W,H,stride,pad,iw,ih;
 int[] source,pixels;float[] u,v;
 Bitmap bmp;
 float zoom,radius=110,strength=.72f;
 int mode;
 string[] modes={"推移","膨胀","收缩","恢复"};
 Point cursor;
 
 List<List<StrokePoint>> history=new List<List<StrokePoint>>();
 int count;List<StrokePoint> stroke;

 Map map;
 Bitmap original,under;
 int left,top;
 PointF[] corners;
 Rectangle strip,dirty;
 static float lastRadius=88,lastStrength=.76f;
 public Editor(byte[] b,Rectangle bounds,Map transform,int dx,int dy,List<Rectangle> panels,Bitmap display,Bitmap backing,bool gradient=false){grad=gradient;
 original=display;under=backing;map=transform;zoom=map.z;radius=lastRadius;strength=lastStrength;
 data=b;W=BitConverter.ToInt32(b,4);H=BitConverter.ToInt32(b,8);
 stride=W*4;pad=grad?0:Math.Min(640,Math.Max(128,(int)(230/zoom)));iw=W+2*pad;ih=H+2*pad;
 if((long)iw*ih>54000000)throw new Exception("图层太大，请放大视图或减小画布");
 left=dx-pad;top=dy-pad;
 source=new int[iw*ih];pixels=new int[source.Length];if(!grad){u=new float[source.Length];v=new float[source.Length];}
 for(int y=0;y<H;y++)Buffer.BlockCopy(b,136+(H-1-y)*stride,source,4*((y+pad)*iw+pad),stride);
 Array.Copy(source,pixels,source.Length);
 bmp=new Bitmap(iw,ih,PixelFormat.Format32bppArgb);Sync(new Rectangle(0,0,iw,ih));
 Text="SAI Liquify · 原位液化";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=true;StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.None;Bounds=bounds;
 BackColor=Color.FromArgb(35,38,44);DoubleBuffered=true;Font=new Font("Microsoft YaHei UI",14,FontStyle.Regular,GraphicsUnit.Pixel);
 var reg=new Region(ClientRectangle);
 foreach(var r in panels){Rectangle hole=r;hole.Offset(-bounds.X,-bounds.Y);reg.Exclude(hole);}Region=reg;
 corners=new[]{map.Screen(left,top),map.Screen(left+iw,top),map.Screen(left,top+ih)};
 strip=new Rectangle((Width-718)/2,Height-60,718,45);
 Shown+=delegate{Activate();cursor=PointToClient(Cursor.Position);};
 if(grad)StartMap();Deactivate+=delegate{if(!choosing&&Visible&&DialogResult==DialogResult.None&&!IsDisposed){DialogResult=DialogResult.Cancel;Close();}};
 }
 protected override void Dispose(bool disposing){if(disposing&&tips!=null)tips.Dispose();if(disposing&&bmp!=null)bmp.Dispose();base.Dispose(disposing);}
 void Sync(Rectangle rect){
 var l=bmp.LockBits(rect,ImageLockMode.WriteOnly,bmp.PixelFormat);
 try{for(int y=0;y<rect.Height;y++)Marshal.Copy(pixels,(y+rect.Y)*iw+rect.X,l.Scan0+y*l.Stride,rect.Width);}finally{bmp.UnlockBits(l);}
 }
 static void Put(byte[] b,int offset,int n){Buffer.BlockCopy(BitConverter.GetBytes(n),0,b,offset,4);}
 public byte[] Export(){
 int right=0,bottom=0;bool changed=false;
 for(int y=Math.Max(0,-top);y<ih;y++)for(int x=Math.Max(0,-left);x<iw;x++)if((pixels[y*iw+x]>>24)!=0){if(source[y*iw+x]!=pixels[y*iw+x])changed=true;right=Math.Max(right,x+1);bottom=y+1;}
 if(!changed){for(int j=0;j<pixels.Length;j++)if(source[j]!=pixels[j]){changed=true;break;}if(!changed)return null;}
 int width=left+right,height=top+bottom;
 if(right==0||width<=0||height<=0||width>32000||height>32000||(long)width*height>40000000)throw new Exception("结果为空或超出范围，已保留原层");
 var result=new byte[136+width*height*4];Buffer.BlockCopy(data,0,result,0,136);Put(result,4,width);Put(result,8,height);Put(result,20,width*height*4);
 int start=Math.Max(0,-left);
 for(int y=Math.Max(0,-top);y<bottom;y++)Buffer.BlockCopy(pixels,4*(y*iw+start),result,136+((bottom-y-1)*width+start+left)*4,(right-start)*4);
 return result;
 }
 static float Mix(float[] a,int i,int w,float x,float y){return (a[i]*(1-x)+a[i+1]*x)*(1-y)+(a[i+w]*(1-x)+a[i+w+1]*x)*y;}
 static int Channel(int a,int b,int c,int d,int k,float p,float q,float r,float s,float alpha){
 return Math.Min(255,(int)((((a>>k)&255)*p+((b>>k)&255)*q+((c>>k)&255)*r+((d>>k)&255)*s)/alpha+.5f));}
 int Sample(float x,float y){
 if(x<0||y<0||x>=iw-1||y>=ih-1)return 0;
 int i=(int)y*iw+(int)x;x-=(int)x;y-=(int)y;
 int a=source[i],b=source[i+1],c=source[i+iw],d=source[i+iw+1];
 float p=(1-x)*(1-y)*(uint)(a>>24&255),q=x*(1-y)*(b>>24&255),r=(1-x)*y*(c>>24&255),s=x*y*(d>>24&255);
 float alpha=p+q+r+s;if(alpha<.5f)return 0;
 return ((int)(alpha+.5f)<<24)|(Channel(a,b,c,d,16,p,q,r,s,alpha)<<16)|(Channel(a,b,c,d,8,p,q,r,s,alpha)<<8)|Channel(a,b,c,d,0,p,q,r,s,alpha);
 }
 float[] tu=new float[0],tv=new float[0];
 void Stamp(StrokePoint t,float dx,float dy){
 float R=t.r;
 var box=Rectangle.Intersect(new Rectangle(0,0,iw,ih),Rectangle.FromLTRB((int)(t.x-R),(int)(t.y-R),(int)(t.x+R+2),(int)(t.y+R+2)));
 int n=box.Width*box.Height;if(n<=0)return;
 if(tu.Length<n){tu=new float[n];tv=new float[n];}
 Parallel.For(box.Top,box.Bottom,y=>{
 for(int x=box.Left;x<box.Right;x++){
 int i=y*iw+x,j=(y-box.Top)*box.Width+x-box.Left;
 float X=x-t.x,Y=y-t.y,f=1-(X*X+Y*Y)/(R*R);
 float a=u[i],b=v[i];
 if(f>0){
 f=f*f*t.s;
 if(t.mode==3){a*=1-f;b*=1-f;}
 else{
 float factor=t.mode==1?.15f:-.17f;
 float sx=Math.Max(0,Math.Min(iw-1.01f,x-f*(t.mode==0?dx:X*factor)));
 float sy=Math.Max(0,Math.Min(ih-1.01f,y-f*(t.mode==0?dy:Y*factor)));
 int k=(int)sy*iw+(int)sx;
 a=sx-x+Mix(u,k,iw,sx-(int)sx,sy-(int)sy);
 b=sy-y+Mix(v,k,iw,sx-(int)sx,sy-(int)sy);
 }
 pixels[i]=Sample(x+a,y+b);}
 tu[j]=a;tv[j]=b;
 }});
 for(int y=0;y<box.Height;y++){Array.Copy(tu,y*box.Width,u,(y+box.Top)*iw+box.Left,box.Width);Array.Copy(tv,y*box.Width,v,(y+box.Top)*iw+box.Left,box.Width);}
 Sync(box);
 }
 void Line(StrokePoint a,StrokePoint b){
 float dx=b.x-a.x,dy=b.y-a.y;
 int n=Math.Max(1,(int)Math.Ceiling(Math.Sqrt(dx*dx+dy*dy)/(.16*b.r)));
 for(int i=1;i<=n;i++){var t=b;t.x=a.x+dx*i/n;t.y=a.y+dy*i/n;Stamp(t,dx/n,dy/n);}
 }
 void Replay(){
 Array.Clear(u,0,u.Length);Array.Clear(v,0,v.Length);Array.Copy(source,pixels,source.Length);Sync(new Rectangle(0,0,iw,ih));
 for(int j=0;j<count;j++){var h=history[j];if(h[0].mode!=0)Stamp(h[0],0,0);for(int i=1;i<h.Count;i++)Line(h[i-1],h[i]);}Invalidate();}

 [StructLayout(LayoutKind.Sequential)]
 struct PenPacket {
 public uint type,id,frame,flags;public IntPtr device,hwnd;
 public Point pixel,himetric,raw,rawHm;public uint time,history;public int keys,info;
 public ulong performance;public int change;public uint penFlags,mask,pressure,rotation;public int tiltX,tiltY;
 }
 [DllImport("user32")]static extern bool GetPointerPenInfo(uint id,out PenPacket packet);
 float pressure=1;bool inPen;int penTick;
 protected override void WndProc(ref Message m){
 if(m.Msg==0x246||m.Msg==0x247||m.Msg==0x245){
 PenPacket p;
 if(GetPointerPenInfo((uint)(m.WParam.ToInt64()&65535),out p)&&p.type==3){
 if(m.Msg==0x246)pressure=1;Point q=PointToClient(p.pixel);inPen=true;penTick=Environment.TickCount;
 if((p.mask&1)!=0&&p.pressure>0)pressure=.1f+.9f*(float)Math.Sqrt(Math.Min(1,p.pressure/1024f));
 var e=new MouseEventArgs(MouseButtons.Left,1,q.X,q.Y,0);
 if(m.Msg==0x247){if(stroke!=null)OnMouseMove(e);OnMouseUp(e);}else if(m.Msg==0x246)OnMouseDown(e);else OnMouseMove(e);
 inPen=false;m.Result=IntPtr.Zero;return;
 }}
 if(m.Msg==0x2c0){m.Result=(IntPtr)0x10001;return;}
 base.WndProc(ref m);}
 bool Echo(){return !inPen&&penTick!=0&&unchecked((uint)(Environment.TickCount-penTick))<100;}
 StrokePoint Here(){var p=map.World(cursor.X+.5f,cursor.Y+.5f);return new StrokePoint(p.X-left-.5f,p.Y-top-.5f,Math.Min(1200,radius/zoom),strength*(inPen?pressure:1),mode);}
 Rectangle Circle(Point center){int size=(int)radius+7;return new Rectangle(center.X-size,center.Y-size,2*size+1,2*size+1);}
 void Changed(){var box=Circle(cursor);dirty=dirty.IsEmpty?box:Rectangle.Union(dirty,box);Invalidate(box);}
 protected override void OnMouseDown(MouseEventArgs e){
 if(grad){if(!Echo()){tips.Hide(this);MapDown(e);}return;}if(Echo()||e.Button!=MouseButtons.Left)return;
 cursor=e.Location;
 if(strip.Contains(cursor)){
 int i=cursor.X-strip.Left;
 if(i<280)mode=i/70;else if(i>=604)Finish();else if(i>=525){DialogResult=DialogResult.Cancel;Close();}
 Invalidate(strip);return;}
 if(!Circle(cursor).IntersectsWith(ClientRectangle))return;
 if(stroke!=null)EndStroke();
 stroke=new List<StrokePoint>();stroke.Add(Here());if(mode!=0)Stamp(Here(),0,0);Changed();Invalidate(strip);}
 protected override void OnMouseMove(MouseEventArgs e){
 if(grad){if(!Echo())MapMove(e);return;}if(Echo())return;
 var old=Circle(cursor);cursor=e.Location;var box=Rectangle.Union(old,Circle(cursor));
 if(stroke!=null){var prev=stroke[stroke.Count-1];var t=Here();if(prev.x!=t.x||prev.y!=t.y){
 if(t.mode!=0){float dist=(float)Math.Sqrt(Math.Pow(prev.x-t.x,2)+Math.Pow(prev.y-t.y,2));t.s*=Math.Min(1,dist/Math.Max(1,t.r*.11f));}
 Line(prev,t);stroke.Add(t);dirty=dirty.IsEmpty?box:Rectangle.Union(box,dirty);}}
 Invalidate(box);}
 void EndStroke(){if(stroke==null)return;
 if(stroke.Count>1||stroke[0].mode!=0){history.RemoveRange(count,history.Count-count);history.Add(stroke);count++;}stroke=null;Invalidate(strip);}
 protected override void OnMouseUp(MouseEventArgs e){if(grad){int sel=drag;ReleaseMap();if(sel>=0&&!moved&&!choosing)Pick(sel);return;}if(!Echo())EndStroke();}
 protected override void OnMouseCaptureChanged(EventArgs e){if(grad){if(!Capture)ReleaseMap();return;}if(!Capture&&!inPen)EndStroke();}
 protected override void OnMouseWheel(MouseEventArgs e){
 if(stroke!=null)return;
 if(grad)return;float f=e.Delta>0?1.13f:1/1.13f;
 if((ModifierKeys&Keys.Shift)!=0)strength=Math.Min(1,Math.Max(.05f,strength+Math.Sign(e.Delta)*.05f));
 else radius=Math.Min(650,Math.Max(4,radius*f));lastRadius=radius;lastStrength=strength;Invalidate();}
 void Finish(){EndStroke();DialogResult=(grad?mix==0:count==0)?DialogResult.Cancel:DialogResult.OK;Close();}
 protected override bool ProcessCmdKey(ref Message m,Keys k){
 if(k==Keys.Escape){DialogResult=DialogResult.Cancel;Close();return true;}
 if(k==Keys.Enter){Finish();return true;}
 if(stroke!=null)return true;
 if(grad)return true;if(k>=Keys.D1&&k<=Keys.D4)mode=k-Keys.D1;
 else if(k==(Keys.Control|Keys.Z)&&count>0){count--;Replay();}
 else if((k==(Keys.Control|Keys.Y)||k==(Keys.Control|Keys.Shift|Keys.Z))&&count<history.Count){count++;Replay();}
 else if(k==Keys.D0){radius=88;strength=.76f;}
 else if(k==Keys.OemOpenBrackets)radius=Math.Max(4,radius/1.13f);
 else if(k==Keys.OemCloseBrackets)radius=Math.Min(650,radius*1.13f);
 else return base.ProcessCmdKey(ref m,k);
 Invalidate();return true;}

 protected override void OnPaintBackground(PaintEventArgs e){}
 protected override void OnPaint(PaintEventArgs e){
 var g=e.Graphics;
 if(grad){PaintMap(g);return;}g.DrawImageUnscaled(original,0,0);
 if(!dirty.IsEmpty&&(count>0||stroke!=null)&&dirty.IntersectsWith(e.ClipRectangle)){
 var state=g.Save();
 g.SetClip(dirty,CombineMode.Intersect);
 g.DrawImageUnscaled(under,0,0);
 g.InterpolationMode=zoom>=3?InterpolationMode.NearestNeighbor:InterpolationMode.Bilinear;
 g.PixelOffsetMode=PixelOffsetMode.Half;
 g.DrawImage(bmp,corners,new Rectangle(0,0,iw,ih),GraphicsUnit.Pixel);
 g.Restore(state);}
 g.SmoothingMode=SmoothingMode.AntiAlias;
 if(!strip.Contains(cursor)){
 float r=Math.Min(radius,1200*zoom);
 using(var pen=new Pen(Color.FromArgb(135,0,0,0),3))g.DrawEllipse(pen,cursor.X-r,cursor.Y-r,2*r,2*r);
 g.DrawEllipse(Pens.White,cursor.X-r,cursor.Y-r,2*r,2*r);}
 if(strip.IntersectsWith(e.ClipRectangle)){
 int a=strip.X,t=strip.Y;
 using(var ink=new SolidBrush(Color.FromArgb(245,35,37,45)))
 using(var mint=new SolidBrush(Color.FromArgb(152,236,220))){
 g.FillRectangle(ink,strip);g.FillRectangle(mint,a+mode*70+4,t+5,65,35);
 for(int i=0;i<4;i++)g.DrawString((i+1)+" "+modes[i],Font,mode==i?ink:Brushes.White,a+11+70*i,t+12);
 g.DrawString(String.Format("半径 {0:0}   力度 {1:P0}   {2} 笔",Here().r,strength,count),Font,Brushes.White,a+298,t+12);
 g.DrawString("Esc 取消",Font,Brushes.LightGray,a+529,t+12);
 g.DrawString("Enter 确认",Font,mint,a+625,t+12);}}
 }
}

partial class Bridge {
 static readonly string Encoder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ffmpeg.exe");
 static string Expected {get{return File.ReadAllText(Encoder+".sha256").Trim().ToUpperInvariant();}}
 const int Fps=20;
 readonly string movies=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),"SAI2-Replay");
 bool keyR,conflict,closing;
 volatile bool stop;
 Task captureTask;
 MenuItem endRecording;
 [DllImport("user32")] static extern bool IsWindow(IntPtr h);
 [DllImport("user32")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32")] static extern IntPtr GetTopWindow(IntPtr h);
 void AddReplay(ContextMenu menu){
 menu.MenuItems.Add("绘画回放    Ctrl + Shift + R").Enabled=false;
 endRecording=menu.MenuItems.Add("停止并导出 MP4",delegate{StopMovie();});
 endRecording.Enabled=false;
 menu.MenuItems.Add("打开回放文件夹",delegate{try{System.IO.Directory.CreateDirectory(movies);Process.Start(new ProcessStartInfo(movies){UseShellExecute=true});}catch(Exception ex){Tell(ex.Message);}});
 menu.MenuItems.Add("-");
 menu.MenuItems.Add("退出助手",delegate{if(busy)return;if(captureTask==null)Application.Exit();else{closing=true;StopMovie();}});
 }
 void ReplayKey(bool want){
 if(want&&!keyR){keyR=RegisterHotKey(Handle,2,0x4006,82);
 if(!keyR&&!conflict){Tell("Ctrl + Shift + R 已被其他软件占用");conflict=true;}}
 if(!want&&keyR){UnregisterHotKey(Handle,2);keyR=false;}}
 void StopMovie(){if(captureTask==null)return;stop=true;endRecording.Enabled=false;tray.Text="SAI · 正在导出回放";}
 void Toggle(){
 if(captureTask!=null){StopMovie();return;}
 IntPtr host=ActiveSai();
 if(!Sai(host)||!Title(host).Contains("2026.04.05"))return;
 int id=Pid(host);IntPtr doc=IntPtr.Zero;
 foreach(var h in Windows(id)){
 if(GetDlgCtrlID(GetParent(GetParent(h)))==131571&&Title(h).Contains("%")){doc=h;break;}}
 if(doc==IntPtr.Zero){Tell("请先打开画布");return;}
 if(!File.Exists(Encoder)||!File.Exists(Encoder+".sha256")){Tell("请按说明配置 FFmpeg 编码器");return;}
 tracked=doc;frames=0;finishing=false;stop=false;endRecording.Enabled=true;tray.Icon=SystemIcons.Warning;
 tray.Text="SAI · 正在记录绘画 | Ctrl + Shift + R 导出";
 Tell("绘画回放已开启，再按 Ctrl + Shift + R 导出 MP4");
 captureTask=Task.Run(delegate{
 string result;
 try{result=Record(host,doc,id);}
 catch(Exception e){result="回放停止："+e.Message;try{File.WriteAllText(Path.Combine(movies,"合成错误.txt"),e.GetType().Name);}catch{}}
 BeginInvoke((Action)delegate{lastTitle=null;captureTask=null;endRecording.Enabled=false;tray.Icon=SystemIcons.Information;
 tray.Text="SAI · 液化 Ctrl+Shift+L | 回放 Ctrl+Shift+R";Tell(result);if(closing)Application.Exit();});
 });}
 static Rectangle Paper(Bitmap image){
 int w=image.Width,h=image.Height;
 int[] a=Pixels(image);
 int x0=w,y0=h,x1=0,y1=0;
 // Ignore the SAI workspace, using the 176 gray matte of this version.
 for(int y=2;y<h-2;y++){
 int lo=-1,hi=-1;
 for(int x=2;x<w-2;x++){
 int v=a[y*w+x];if((v&0xffffff)==0xb0b0b0)continue;
 if(lo<0)lo=x;hi=x;}
 if(hi-lo<6)continue;
 x0=Math.Min(x0,lo);x1=Math.Max(x1,hi);y0=Math.Min(y0,y);y1=y;}
 if(x1-x0<32||y1-y0<32)return new Rectangle(2,2,w-4,h-4);
 return Rectangle.FromLTRB(x0,y0,x1+1,y1+1);
 }
 static bool Different(byte[] before,byte[] current){
 if(before==null)return true;
 int changes=0;
 for(int k=0;k<current.Length;k+=4){
 if(Math.Abs(before[k]-current[k])+Math.Abs(before[k+1]-current[k+1])+Math.Abs(before[k+2]-current[k+2])>16&&++changes>=3)return true;}
 return false;}
 static byte[] CanvasFrame(Bitmap im,Rectangle rect,int w,int h){
 using(var b=new Bitmap(w,h,PixelFormat.Format32bppRgb)){
 using(var g=Graphics.FromImage(b)){
 g.Clear(Color.FromArgb(240,240,240));g.InterpolationMode=InterpolationMode.HighQualityBilinear;g.PixelOffsetMode=PixelOffsetMode.Half;
 float ratio=Math.Min(w/(float)rect.Width,h/(float)rect.Height);
 int tw=(int)Math.Round(rect.Width*ratio),th=(int)Math.Round(rect.Height*ratio);
 g.DrawImage(im,new Rectangle((w-tw)/2,(h-th)/2,tw,th),rect,GraphicsUnit.Pixel);}
 var l=b.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,b.PixelFormat);
 try{var data=new byte[4*w*h];Marshal.Copy(l.Scan0,data,0,data.Length);return data;}finally{b.UnlockBits(l);}
 }}
 static void VerifyEncoder(){
 using(var hash=System.Security.Cryptography.SHA256.Create())
 using(var f=System.IO.File.OpenRead(Encoder)){
 if(BitConverter.ToString(hash.ComputeHash(f)).Replace("-","")!=Expected)throw new Exception("编码器文件已变更");}}
 static Process StartVideo(string path,int w,int h){
 var info=new ProcessStartInfo(Encoder,"-hide_banner -loglevel error -n -f rawvideo -pix_fmt bgra -s "+w+"x"+h+" -framerate "+Fps+" -i pipe:0 -an -c:v libx264 -threads 3 -preset veryfast -crf 24 -maxrate 2500k -bufsize 5M -g 30 -pix_fmt yuv420p -movflags +frag_keyframe+empty_moov+default_base_moof -f mp4 \""+path+"\"");
 info.CreateNoWindow=true;info.UseShellExecute=false;info.RedirectStandardInput=true;info.RedirectStandardError=true;
 var proc=Process.Start(info);proc.BeginErrorReadLine();return proc;}
 string Record(IntPtr host,IntPtr doc,int id){
 VerifyEncoder();System.IO.Directory.CreateDirectory(movies);
 string path=System.IO.Path.Combine(movies,"SAI-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".mp4");
 string project=Project(Title(host));int width=0,height=0,count=0;
 byte[] last=null;Process ff=null;System.IO.Stream sink=null;
 string reason="";
 try{
 do{
 bool final=stop;
 if(!IsWindow(doc)||Pid(doc)!=id||!IsWindow(host)||Pid(host)!=id)break;
 if(!busy&&ActiveSai()==host&&IsWindowEnabled(host)&&!IsIconic(host)&&IsWindowVisible(doc)&&GetTopWindow(GetParent(doc))==doc){
 var r=Box(doc);r.Width-=25;r.Height-=25;
 if(r.Width>80&&r.Height>80&&(long)r.Width*r.Height<35000000){
 using(var image=Render(doc,r,2)){
 if(!busy&&ActiveSai()==host&&GetTopWindow(GetParent(doc))==doc){
 if(project==null)project=Project(Title(host));var crop=Paper(image);
 if(ff==null){
 double ratio=Math.Min(1,1280.0/Math.Max(crop.Width,crop.Height));
 width=Math.Max(2,2*(int)Math.Round(crop.Width*ratio/2));height=Math.Max(2,2*(int)Math.Round(crop.Height*ratio/2));
 ff=StartVideo(path,width,height);sink=ff.StandardInput.BaseStream;}
 var frame=CanvasFrame(image,crop,width,height);
 if(Different(last,frame)){
 int copies=last==null?10:1;
 for(int i=0;i<copies;i++)sink.Write(frame,0,frame.Length);
 last=frame;count++;frames+=copies;}
 }}}
 }
 if(final)break;
 if(ff!=null&&count%10==0&&System.IO.File.Exists(path)&&new System.IO.FileInfo(path).Length>=64L*1024*1024){reason="已达约 64 MB，";break;}
 if(count%10==0&&new System.IO.DriveInfo(System.IO.Path.GetPathRoot(path)).AvailableFreeSpace<512L*1024*1024){reason="磁盘余量较低，";break;}
 for(int k=0;k<10&&!stop;k++)Thread.Sleep(50);
 }while(true);
 finishing=true;if(last!=null)for(int i=0;i<30;i++)sink.Write(last,0,last.Length);
 }finally{
 if(ff!=null){try{if(sink!=null)sink.Close();if(!ff.WaitForExit(30000)||ff.ExitCode!=0)throw new Exception("视频编码未完成，请检查回放文件夹");}finally{ff.Dispose();}}}
 if(last==null)return "没有采到画布，未创建视频";
 if(project!=null)path=JoinVideo(movies,project,path,width,height);return reason+"已导出 "+System.IO.Path.GetFileName(path)+"，右键托盘图标可打开回放文件夹";
 }
}
partial class Bridge {
 class Bar:Form{
 public Bridge owner;
 public string label="",rec="";
 public Color dot;
  class Hint:Form{
 public Hint(){ShowInTaskbar=false;TopMost=true;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.None;BackColor=Color.FromArgb(250,250,250);Font=new Font("Microsoft YaHei UI",15,GraphicsUnit.Pixel);DoubleBuffered=true;}
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var c=base.CreateParams;c.ExStyle|=0x08000080;c.ClassStyle|=0x20000;return c;}}
 protected override void WndProc(ref Message m){if(m.Msg==132){m.Result=new IntPtr(-1);return;}base.WndProc(ref m);}
 protected override void OnPaint(PaintEventArgs e){e.Graphics.DrawRectangle(Pens.Black,0,0,Width-1,Height-1);TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,Color.Black,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter);}
 public void Popup(string t,Point p){Text=t;int w=TextRenderer.MeasureText(t,Font).Width+16;var r=Screen.FromPoint(p).WorkingArea;Bounds=new Rectangle(Math.Max(r.Left,Math.Min(r.Right-w,p.X)),p.Y+52<r.Bottom?p.Y+22:p.Y-35,w,28);Invalidate();Show();}
 }
 Hint tip=new Hint();
 System.Windows.Forms.Timer delay=new System.Windows.Forms.Timer();
 int hot=-1,pressed=-1;
 public bool block,expanded;
 public int offset;
 int Hit(Point p){
 if(p.X>=offset&&p.X<offset+35&&p.Y>=0&&p.Y<30)return 0;
 if(!expanded||p.X<3||p.X>=183||p.Y<34||p.Y>=183)return -1;
 if(p.Y<70)return 1;if(p.Y<106)return 2;if(p.Y>=147)return 4;if(p.Y>=111)return 3;return -1;}
 string Caption(int i){return i==1?(block?"正在合成…":rec=="开始录"?"开始录制":rec=="继续录"?"继续录制":rec):i==2?"打开回放文件夹":i==3?"液化":"渐变映射";}
 string Help(int i){
 if(i==0)return expanded?"收起菜单。":label+" · 打开回放和液化菜单。";
 if(i==2)return "查看已导出的回放视频。";
 if(i==4)return "按当前图层的明暗重新配色。";if(i==3)return "对当前普通图层进行液化。";
 if(block)return "正在合成回放，请稍候。";
 if(rec=="继续录")return "将这次绘画接到上次的回放后面。";
 if(rec=="停止并导出")return "停止录制，保存为 MP4 视频。";
 return label=="先保存可续录"?"建议先保存画稿，方便下次续录。":"记录当前画布的绘画过程。";}
 void HoverAt(int i){if(i==hot)return;delay.Stop();tip.Hide();hot=i;Invalidate();if(i>=0){delay.Interval=420;delay.Start();}}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);HoverAt(Hit(e.Location));}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);HoverAt(-1);if(expanded){delay.Interval=380;delay.Start();}}
 protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);if(!Visible){Expand(false);delay.Stop();tip.Hide();}}
 public void Expand(bool value){
 delay.Stop();tip.Hide();hot=-1;pressed=-1;
 if(expanded==value)return;
 expanded=value;
 int x=Left+offset;
 offset=value?Math.Max(0,Math.Min(151,x+186-Screen.FromPoint(Location).WorkingArea.Right)):0;
 Bounds=new Rectangle(x-offset,Top,value?186:35,value?187:30);
 if(value){var region=new Region(new Rectangle(offset,0,35,31));region.Union(new Rectangle(0,30,186,157));Region=region;}else Region=null;
 Invalidate();}
 public Bar(Bridge o){owner=o;Text="SAI 绘画面板";ShowInTaskbar=false;TopMost=true;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.None;Size=new Size(35,30);DoubleBuffered=true;BackColor=Color.FromArgb(248,248,248);Font=new Font("Microsoft YaHei UI",16,GraphicsUnit.Pixel);Cursor=Cursors.Hand;delay.Tick+=delegate{delay.Stop();var p=Cursor.Position;var pt=PointToClient(p);if(!ClientRectangle.Contains(pt)||(Region!=null&&!Region.IsVisible(pt))){Expand(false);return;}if(hot>=0&&Hit(pt)==hot)tip.Popup(Help(hot),p);};}
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var c=base.CreateParams;c.ExStyle|=0x08000080;return c;}}
 protected override void WndProc(ref Message m){if(m.Msg==33){m.Result=(IntPtr)3;return;}base.WndProc(ref m);}
 void WriteLabel(Graphics g,int x,int width,string t,Color c){TextRenderer.DrawText(g,t,Font,new Rectangle(x,0,width,44),c,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
 g.TranslateTransform(offset,0);g.FillRectangle(hot==0||expanded?Brushes.AliceBlue:Brushes.Transparent,0,0,35,30); using(var edge=new Pen(Color.FromArgb(228,228,228)))
 using(var path=new GraphicsPath()){
 path.AddArc(0,0,6,6,180,90);path.AddArc(28,0,6,6,270,90);path.AddArc(28,23,6,6,0,90);path.AddArc(0,23,6,6,90,90);path.CloseFigure();g.DrawPath(edge,path);}
 using(var pen=new Pen(Color.FromArgb(66,66,66),1.3f)){
 g.DrawEllipse(pen,10,7.5f,14,14);
 g.FillPolygon(Brushes.DimGray,new PointF[]{new PointF(15.5f,11),new PointF(21,14.5f),new PointF(15.5f,18)});}
 if(dot.R!=140)using(var b=new SolidBrush(dot==Color.Khaki?Color.DarkGoldenrod:Color.Crimson))g.FillEllipse(b,24,3,7,7); if(!expanded)return;
 g.ResetTransform();g.SmoothingMode=SmoothingMode.None;
 g.DrawRectangle(Pens.DimGray,0,30,185,156);
 g.DrawLine(Pens.Silver,4,108,181,108);
 for(int i=1;i<=4;i++){
 int y=i==1?34:i==2?70:i==3?111:147;
 bool off=block&&i==1;
 if(i==hot&&!off){g.FillRectangle(Brushes.AliceBlue,3,y,180,36);g.DrawRectangle(Pens.LightSkyBlue,3,y,179,35);}
 TextRenderer.DrawText(g,Caption(i),Font,new Rectangle(22,y,158,36),off?Color.Gray:Color.Black,TextFormatFlags.Left|TextFormatFlags.VerticalCenter);}
 }
 protected override void OnMouseDown(MouseEventArgs e){delay.Stop();tip.Hide();pressed=Hit(e.Location);}
 protected override void OnMouseUp(MouseEventArgs e){if(e.Button!=MouseButtons.Left||owner.busy)return;
 int item=Hit(e.Location);if(item!=pressed||item<0)return;
 if(item==0){Expand(!expanded);return;}
 if(block&&item==1)return;
 Expand(false); if(item==3||item==4){owner.busy=true;Hide();try{owner.Run(item==4);}catch(Exception ex){owner.Tell(ex.Message);}finally{owner.busy=false;}}
 else if(item==2){try{Directory.CreateDirectory(owner.movies);Process.Start(new ProcessStartInfo(owner.movies){UseShellExecute=true});}catch(Exception ex){owner.Tell(ex.Message);}}
 else owner.Toggle();}
 }
 Bar bar; IntPtr toolAnchor,anchorHost;
 IntPtr tracked;
 volatile int frames;
 volatile bool finishing;
 string lastTitle;
 string cached;
 DateTime nextRefresh;
 internal static string Project(string title){
 int split=title.IndexOf(" - ");if(split<0)return null;
 string full=title.Substring(split+3).Replace(" (*)","").Trim();
 if(!full.Contains("/")&&!full.Contains("\\"))return null;
 string file=full.Replace('\\','/');file=file.Substring(file.LastIndexOf('/')+1).Trim();
 foreach(char ch in Path.GetInvalidFileNameChars())file=file.Replace(ch,'_');
 if(file.Length>42)file=file.Substring(0,42);
 using(var hash=System.Security.Cryptography.SHA256.Create())return file+"-"+BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(full.ToUpperInvariant())),0,6).Replace("-","");
 }
 void Display(bool want){
 if(bar==null)bar=new Bar(this);
 if(!want||busy){if(bar.Visible)bar.Hide();return;}
 var host=ActiveSai();var box=Box(host);if(box.Width<560||IsIconic(host)){bar.Hide();return;}
 var t=Title(host);
 if(t!=lastTitle||DateTime.Now>nextRefresh){lastTitle=t;nextRefresh=DateTime.Now.AddSeconds(2);string key=Project(t);cached=key==null?"先保存可续录":File.Exists(Path.Combine(movies,key+".mp4"))?"已有回放":"未录制";}
 bool on=captureTask!=null,done=on&&(stop||finishing),paused=on&&!done&&(!IsWindow(tracked)||GetTopWindow(GetParent(tracked))!=tracked);
 bar.block=done;
 string label=done?"正在合成…":paused?"其他画布暂停":on?"录制中 "+(frames/Fps)+" 秒":cached;
 string rec=done?"请稍候":on?"停止并导出":cached=="已有回放"?"继续录":"开始录";
 if(bar.label!=label||bar.rec!=rec){bar.label=label;bar.rec=rec;bar.dot=done||paused?Color.Khaki:on?Color.FromArgb(255,118,120):Color.FromArgb(140,232,214);bar.Invalidate();}
 if(host!=anchorHost||!IsWindow(toolAnchor)||GetDlgCtrlID(toolAnchor)!=131559){
 anchorHost=host;toolAnchor=IntPtr.Zero;
 EnumChildWindows(host,delegate(IntPtr c,IntPtr d){if(GetDlgCtrlID(c)!=131559)return true;toolAnchor=c;return false;},IntPtr.Zero);}
 if(toolAnchor==IntPtr.Zero||!IsWindowVisible(toolAnchor)){bar.Hide();return;}
 var anchor=Box(toolAnchor);
 int x=anchor.Right+5,y=anchor.Top+(anchor.Height-30)/2;
 if(x+35>box.Right||y<box.Top){bar.Hide();return;}
 bar.Location=new Point(x-bar.offset,y);
 if(!bar.Visible)bar.Show();} internal static string JoinVideo(string folder,string key,string clip,int w,int h){
 string dest=Path.Combine(folder,key+".mp4"),info=dest+".size";
 if(!File.Exists(dest)){File.Move(clip,dest);File.WriteAllText(info,w+"x"+h);return dest;}
 if(!File.Exists(info))throw new Exception("旧回放缺少尺寸信息，已保留新片段");
 string size=File.ReadAllText(info).Trim();
 if(!System.Text.RegularExpressions.Regex.IsMatch(size,@"^\d{1,4}x\d{1,4}$"))throw new Exception("回放尺寸资料异常");
 string tmp=clip+".joined.mp4",manifest=clip+".txt";
 string cmd;
 if(size==w+"x"+h){
 File.WriteAllText(manifest,"file '"+Path.GetFileName(dest).Replace("'","'\\''")+"'\nfile '"+Path.GetFileName(clip)+"'\n",new UTF8Encoding(false));
 cmd="-f concat -safe 0 -i \""+Path.GetFileName(manifest)+"\" -c copy";
 }else{
 string wh=size.Replace('x',':');
 cmd="-i \""+dest+"\" -i \""+clip+"\" -filter_complex \"[0:v]setsar=1,setpts=PTS-STARTPTS[a];[1:v]scale="+wh+":force_original_aspect_ratio=decrease,pad="+wh+":(ow-iw)/2:(oh-ih)/2,setsar=1,setpts=PTS-STARTPTS[b];[a][b]concat=n=2:v=1:a=0[out]\" -map \"[out]\" -c:v libx264 -crf 21 -preset veryfast -threads 3 -pix_fmt yuv420p";
 }
 var pi=new ProcessStartInfo(Encoder,"-hide_banner -loglevel error -xerror -n "+cmd+" -movflags +faststart \""+tmp+"\""){CreateNoWindow=true,UseShellExecute=false,WorkingDirectory=folder};
 try{using(var p=Process.Start(pi)){p.WaitForExit();if(p.ExitCode!=0||!File.Exists(tmp)||new FileInfo(tmp).Length<800)throw new Exception("未能合成，原回放和新片段已保留");}
 File.Replace(tmp,dest,null);File.Delete(clip);return dest;}
 finally{if(File.Exists(manifest))File.Delete(manifest);}
 }
}







partial class Editor {
 bool grad,choosing,compare; int downX; bool moved; ToolTip tips;string hint;
 int mix=100,drag=-1,chosen=0;
 Rectangle dock;
 int[] lut=new int[256];
 List<int> stops=new List<int>(),colors=new List<int>();
 string[] names={"暮霞","海盐","琥珀","藤紫","青瓷","黑白"};
 string[] ramps={"181531 663663 D56472 FDB57A FFF6CF","0C203C 195778 50A9BB C6E8D9 FFFFF5","231617 713D27 C28148 F2C181 FFF6D9","1C1838 534881 9785C6 EFBEDC FFF9F2","112623 25615D 6F9984 D7D7A6 FFF5D8","000000 FFFFFF"};
 void LoadRamp(int n){
 stops.Clear();colors.Clear();string[] parts=ramps[n].Split(' ');
 for(int i=0;i<parts.Length;i++){stops.Add(i*255/(parts.Length-1));colors.Add(Convert.ToInt32(parts[i],16));}
 chosen=n;Recolor();}
 static int Blend(int a,int b,int w,int max){
 int v=0;
 for(int k=0;k<24;k+=8)v|=((((a>>k&255)*(max-w)+(b>>k&255)*w+max/2)/max)<<k);
 return v;}
 public static int Tone(int p,int[] table,int amount){
 if((p>>24)==0||amount==0)return p;
 int t=((p>>16&255)*54+(p>>8&255)*183+(p&255)*19+128)>>8;
 return (p&unchecked((int)0xff000000))|(amount==100?table[t]:Blend(p,table[t],amount,100));}
 void Recolor(){
 int j=1;
 for(int i=0;i<256;i++){while(i>stops[j])j++;
 lut[i]=Blend(colors[j-1],colors[j],i-stops[j-1],stops[j]-stops[j-1]);}
 Parallel.For(0,ih,y=>{int end=(y+1)*iw;for(int i=y*iw;i<end;i++)pixels[i]=Tone(source[i],lut,mix);});
 Sync(new Rectangle(0,0,iw,ih));Invalidate();}
 void StartMap(){
 if(Width<476||Height<235)throw new Exception("请放大 SAI 画布窗口再试");
 dock=new Rectangle((Width-464)/2,Height-213,464,198);
 tips=new ToolTip{InitialDelay=430,ReshowDelay=120};Text="渐变映射";LoadRamp(0);}
 static Color Ink(int rgb){return Color.FromArgb(rgb|unchecked((int)0xff000000));}
 void PaintMap(Graphics g){
 g.DrawImageUnscaled(compare||mix==0?original:under,0,0);
 if(!compare&&mix>0){
 g.InterpolationMode=zoom>=3?InterpolationMode.NearestNeighbor:InterpolationMode.Bilinear;
 g.PixelOffsetMode=PixelOffsetMode.Half;
 g.DrawImage(bmp,corners,new Rectangle(0,0,iw,ih),GraphicsUnit.Pixel);
 g.PixelOffsetMode=PixelOffsetMode.Default;}
 g.TranslateTransform(dock.X,dock.Y);
 g.FillRectangle(Brushes.WhiteSmoke,0,0,464,198);g.DrawRectangle(Pens.Gray,0,0,463,197);
 Action<string,int,int,int,bool> button=(t,x,y,w,on)=>{
 var r=new Rectangle(x,y,w,29);
 g.FillRectangle(on?Brushes.AliceBlue:Brushes.White,r);g.DrawRectangle(on?Pens.SteelBlue:Pens.LightGray,r);
 TextRenderer.DrawText(g,t,Font,r,Color.FromArgb(36,42,50),TextFormatFlags.PreserveGraphicsTranslateTransform|TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);};
 for(int i=0;i<6;i++){
 int x=16+73*i;button(names[i],x,11,66,chosen==i);
 var parts=ramps[i].Split(' ');
 using(var b=new LinearGradientBrush(new Rectangle(x,35,66,6),Ink(Convert.ToInt32(parts[0],16)),Ink(Convert.ToInt32(parts[parts.Length-1],16)),0f)){
 var cb=new ColorBlend(parts.Length);for(int j=0;j<parts.Length;j++){cb.Colors[j]=Ink(Convert.ToInt32(parts[j],16));cb.Positions[j]=j/(float)(parts.Length-1);}b.InterpolationColors=cb;g.FillRectangle(b,x,35,66,6);}}
 for(int i=0;i<=430;i++)using(var p=new Pen(Ink(lut[(i*255+215)/430])))g.DrawLine(p,17+i,55,17+i,78);
 for(int i=0;i<stops.Count;i++){
 int x=17+(stops[i]*430+127)/255;
 using(var b=new SolidBrush(Ink(colors[i])))g.FillRectangle(b,x-6,76,12,16);
 g.DrawRectangle(Pens.White,x-6,76,12,16);g.DrawRectangle(Pens.DimGray,x-7,75,14,18);}
 TextRenderer.DrawText(g,"强度",Font,new Point(13,111),Color.Black,TextFormatFlags.PreserveGraphicsTranslateTransform);
 g.FillRectangle(Brushes.LightGray,65,119,310,4);g.FillRectangle(Brushes.SteelBlue,65,119,mix*310/100,4);
 g.FillEllipse(Brushes.SteelBlue,58+mix*310/100,114,14,14);
 TextRenderer.DrawText(g,mix+"%",Font,new Point(391,111),Color.Black,TextFormatFlags.PreserveGraphicsTranslateTransform);
 button("反转",16,153,68,false);button("原图",94,153,68,compare);button("取消",288,153,73,false);button("确定",373,153,74,true);}
 void Pick(int i){
 choosing=true;drag=-1;
 try{using(var d=new ColorDialog{FullOpen=true,Color=Ink(colors[i])}){
 if(d.ShowDialog(this)==DialogResult.OK){colors[i]=d.Color.ToArgb()&0xffffff;chosen=-1;Recolor();}}}
 finally{choosing=false;Activate();}}
 int IndexAt(int x){int best=-1,d=10;for(int i=0;i<stops.Count;i++){int dist=Math.Abs(x-17-(stops[i]*430+127)/255);if(dist<d){best=i;d=dist;}}return best;}
 static int Level(int x){return Math.Max(0,Math.Min(255,((x-17)*255+215)/430));}
 void MapDown(MouseEventArgs e){
 int x=e.X-dock.X,y=e.Y-dock.Y;drag=-1;
 if(y>=52&&y<=96&&x>=9&&x<=455){
 int i=IndexAt(x);
 if(e.Button==MouseButtons.Right){if(i>0&&i<stops.Count-1){stops.RemoveAt(i);colors.RemoveAt(i);chosen=-1;Recolor();}return;}
 if(e.Button!=MouseButtons.Left)return;
 if(i>=0){if(y<75)Pick(i);else {drag=i;downX=x;moved=false;}return;}
 int t=Level(x);if(t<=0||t>=255||stops.Contains(t))return;
 i=stops.FindIndex(v=>v>t);stops.Insert(i,t);colors.Insert(i,lut[t]);chosen=-1;Recolor();Pick(i);return;}
 if(e.Button!=MouseButtons.Left)return;
 if(y>=10&&y<=42&&x>=16&&x<454&&(x-16)%73<=66)LoadRamp((x-16)/73);
 if(y>=106&&y<=136&&x>=55&&x<=385){drag=-2;MapMove(e);}
 if(y>=153&&y<=183){
 if(x>=16&&x<=84){colors.Reverse();stops.Reverse();for(int i=0;i<stops.Count;i++)stops[i]=255-stops[i];chosen=-1;Recolor();}
 if(x>=94&&x<=162){compare=true;Invalidate();}
 if(x>=288&&x<=361){DialogResult=DialogResult.Cancel;Close();}
 if(x>=373&&x<=447)Finish();}}
 void MapMove(MouseEventArgs e){
 int x=e.X-dock.X;
  int y=e.Y-dock.Y;
 string h="";
 if(drag==-1&&dock.Contains(e.Location)){
 if(y<=42)h="选择一组渐变颜色。";
 else if(y<=96)h="点击改色或加色，拖动中间色标，右键删除。";
 else if(y<=136)h="调整渐变映射强度。";
 else if(y>=153)h=x<85?"交换暗部和亮部的颜色。":x<163?"按住查看原图。":x>=373?"生成新图层并隐藏原层。":x>=288?"放弃这次调色。":"";
 }
 if(h!=hint){tips.SetToolTip(this,h);hint=h;}
 if(drag>=0&&!moved){if(Math.Abs(x-downX)<3)return;moved=true;}
 if(drag==-2){int a=Math.Min(100,Math.Max(0,((x-65)*100+155)/310));if(mix!=a){mix=a;Recolor();}}
 if(drag>0&&drag<stops.Count-1){int t=Math.Max(stops[drag-1]+1,Math.Min(stops[drag+1]-1,Level(x)));if(t!=stops[drag]){stops[drag]=t;chosen=-1;Recolor();}}}
 void ReleaseMap(){drag=-1;if(compare){compare=false;Invalidate();}}
}




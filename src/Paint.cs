using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
class Paint {
 static string Sai;
 delegate bool Visit(IntPtr hwnd,IntPtr arg);
 [DllImport("user32")] static extern bool EnumWindows(Visit f,IntPtr a);
 [DllImport("user32")] static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32")] static extern bool ShowWindowAsync(IntPtr h,int n);
 [DllImport("user32")] static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32")] static extern int GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,StringBuilder s,int n);
 static void Open(string path){ Process.Start(new ProcessStartInfo(path){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(path)}); }
 static bool Running(Process p,string path){try{return string.Equals(p.MainModule.FileName,path,StringComparison.OrdinalIgnoreCase);}catch{return false;}}
 [STAThread] static int Main(){
 string settings=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"sai-path.txt");
 try{
 if(File.Exists(settings))Sai=File.ReadAllText(settings).Trim();
 if(!File.Exists(Sai)||!string.Equals(Path.GetFileName(Sai),"sai2.exe",StringComparison.OrdinalIgnoreCase)){
 using(var d=new OpenFileDialog{Title="请选择已安装的 sai2.exe",Filter="PaintTool SAI 2|sai2.exe"}){
 if(d.ShowDialog()!=DialogResult.OK)return 0;
 if(!string.Equals(Path.GetFileName(d.FileName),"sai2.exe",StringComparison.OrdinalIgnoreCase))return 1;
 Sai=d.FileName;File.WriteAllText(settings,Sai);
 }}}
 catch(Exception e){MessageBox.Show(e.Message);return 1;}
 string helper=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"SaiLiquifyReplay.exe");
 string warning="";
 try {
 bool running=false;
 foreach(var p in Process.GetProcessesByName("SaiLiquifyReplay"))using(p){if(Running(p,helper))running=true;}
 if(!running)Open(helper);
 }catch(Exception e){warning="助手启动失败，请检查 SaiLiquifyReplay.exe。\n"+e.Message;}
 try {
 IntPtr win=IntPtr.Zero;
 EnumWindows(delegate(IntPtr h,IntPtr a){
 if(!IsWindowVisible(h))return true;
 var s=new StringBuilder(80);GetWindowText(h,s,80);
 if(!s.ToString().StartsWith("PaintTool SAI Ver.2"))return true;
 int pid;GetWindowThreadProcessId(h,out pid);
 try{using(var p=Process.GetProcessById(pid))if(Running(p,Sai)){win=h;return false;}}catch{}
 return true;},IntPtr.Zero);
 if(win==IntPtr.Zero)Open(Sai);
 else {if(IsIconic(win))ShowWindowAsync(win,9);SetForegroundWindow(win);}
 }catch(Exception e){warning+="\nSAI2 启动失败。\n"+e.Message;}
 if(warning.Length>0){MessageBox.Show(warning,"SAI2 一键绘画");return 1;}
 return 0;
 }}


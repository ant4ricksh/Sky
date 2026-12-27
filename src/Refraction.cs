using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.IO;
partial class Sky {
 // Bound sampling to the lens rectangle, and keep all pixels local.
 // Excluding this HWND avoids repeatedly refracting the UI into itself.
 [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr window,uint value);
 int shapeWidth,shapeHeight;
 Backdrop backdrop;
 bool lensAvailable;
 readonly string glassPreference=Path.Combine(data,"glass.txt");
 void SetGlass(bool enabled,bool save){
  if(backdrop!=null){backdrop.Dispose();backdrop=null;}
  bool active=false;
  if(enabled&&lensAvailable&&!testing){
   try{
    if(!SystemInformation.HighContrast && SetWindowDisplayAffinity(Handle,0x11)){
     GlassBackdrop(5);
     backdrop=new Backdrop(this);
     active=true;
    }
   }catch{}
  }
  if(!active){
   SetWindowDisplayAffinity(Handle,0);
   EnableGlass();
   Send(new{type="noBackdrop"});
  }
  if(save)File.WriteAllText(glassPreference,active?"lens":"blur");
  Send(new{type="glass",active});
 }
 sealed class Backdrop:IDisposable{
  readonly Sky owner;
  readonly Timer timer=new Timer{Interval=75};
  Bitmap surface;
  Graphics capture;
  byte[] bgra,previous,current;
  bool disposed;
  int lastW,lastH;
  public Backdrop(Sky sky){
   owner=sky;
   timer.Tick+=Tick;
   timer.Start();
  }
  void Tick(object sender,EventArgs e){
   if(disposed||!owner.Visible||owner.WindowState==FormWindowState.Minimized||owner.shapeWidth<10)return;
   try{
    int w=owner.shapeWidth,h=owner.shapeHeight;
    Point top=owner.PointToScreen(new Point((owner.ClientSize.Width-w)/2,(owner.ClientSize.Height-h)/2));
    if(w!=lastW||h!=lastH){
     ReleaseBuffer();
     surface=new Bitmap(w,h,PixelFormat.Format32bppRgb);
     capture=Graphics.FromImage(surface);
     bgra=new byte[w*h*4];
     lastW=w;lastH=h;
    }
    capture.CopyFromScreen(top,Point.Empty,new Size(w,h),CopyPixelOperation.SourceCopy);
    var map=surface.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
    try{Marshal.Copy(map.Scan0,bgra,0,bgra.Length);}
    finally{surface.UnlockBits(map);}
    int scale=Math.Max(2,(w+255)/256);
    int tw=w/scale,th=h/scale,bytes=tw*th*3;
    if(current==null||current.Length!=bytes)current=new byte[bytes];
    int j=0;
    for(int y=0;y<th;y++)for(int x=0;x<tw;x++){
     int i=((y*scale+scale/2)*w+x*scale+scale/2)*4;
     for(int c=2;c>=0;c--)current[j++]=(byte)((bgra[i+c]+bgra[i+c-4]+bgra[i+c-w*4]+bgra[i+c-4-w*4]+2)/4);
    }
    bool same=previous!=null&&previous.Length==bytes;
    if(same)for(int z=0;z<bytes;z++)if(Math.Abs(previous[z]-current[z])>3){same=false;break;}
    if(!same){
     owner.Send(new{type="backdrop",w=tw,h=th,pixels=Convert.ToBase64String(current)});
     byte[] swap=previous;previous=current;current=swap;
    }
   }catch{owner.SetGlass(false,false);}
  }
  void ReleaseBuffer(){
   if(capture!=null)capture.Dispose();
   if(surface!=null)surface.Dispose();
   surface=null;capture=null;bgra=previous=current=null;
  }
  public void Dispose(){
   disposed=true;timer.Dispose();ReleaseBuffer();
   if(owner.IsHandleCreated)SetWindowDisplayAffinity(owner.Handle,0);
  }
 }
}


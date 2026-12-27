using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
partial class Sky {
 [StructLayout(LayoutKind.Sequential)]
 struct FrameMargins {public int left,right,top,bottom;}
 [StructLayout(LayoutKind.Sequential)]
 struct Accent {public int state,flags,tint,animation;}
 [StructLayout(LayoutKind.Sequential)]
 struct CompositionData {public int attribute;public IntPtr data;public int size;}
 [DllImport("dwmapi.dll")]static extern int DwmExtendFrameIntoClientArea(IntPtr window,ref FrameMargins margin);
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr window,int attribute,ref int value,int size);
 [DllImport("user32.dll")]static extern int SetWindowCompositionAttribute(IntPtr window,ref CompositionData data);
 bool GlassBackdrop(int mode){
  var margins=new FrameMargins{left=-1,right=-1,top=-1,bottom=-1};
  DwmExtendFrameIntoClientArea(Handle,ref margins);
  int dark=1;
  DwmSetWindowAttribute(Handle,20,ref dark,4);
  if(mode==0){int acrylic=3;return DwmSetWindowAttribute(Handle,38,ref acrylic,4)==0;}
  var a=new Accent{state=mode==5?0:mode,tint=0,flags=0};
  var c=new CompositionData{attribute=19,size=Marshal.SizeOf(a)};
  c.data=Marshal.AllocHGlobal(c.size);
  try{Marshal.StructureToPtr(a,c.data,false);return SetWindowCompositionAttribute(Handle,ref c)!=0;}
  finally{Marshal.FreeHGlobal(c.data);}
 }
 void EnableGlass(){
  try{if(!GlassBackdrop(3))GlassBackdrop(0);}catch(EntryPointNotFoundException){GlassBackdrop(0);}
 }
}


using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;

partial class Sky : Form {
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 static readonly string root=AppDomain.CurrentDomain.BaseDirectory;
 static readonly string data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SkyVoice");
 static readonly string pref=Path.Combine(data,"mode.txt");
 static string Json(object o){return new JavaScriptSerializer().Serialize(o);}
 static dynamicObj Parse(string s){return new JavaScriptSerializer().Deserialize<dynamicObj>(s);}
 WebView2 view=new WebView2();
 Point anchor,origin;
 bool testing,ai,first;
 string page;
 [STAThread] static void Main(string[] args){
  SetProcessDPIAware();
  Application.EnableVisualStyles();
  Application.SetCompatibleTextRenderingDefault(false);
  bool test=args.Length==1&&args[0]=="--test";
  try{
   Directory.CreateDirectory(data);
   using(var single=new System.Threading.Mutex(true,"Local\\SkyVoiceApp"+(test?"Test":""),out owned)){
    if(owned) Application.Run(new Sky(test));
   }
  }catch(Exception e){if(test)File.WriteAllText("test.log",e.ToString());else MessageBox.Show(e.Message,"Sky");}
 }
 static string ResourceText(string name){
  using(var reader=new StreamReader(typeof(Sky).Assembly.GetManifestResourceStream(name)))return reader.ReadToEnd();
 }
 static bool owned;
 public Sky(bool test){
  InitSession();testing=test;Text="Sky";FormBorderStyle=FormBorderStyle.None;TopMost=!test;
  StartPosition=FormStartPosition.Manual; AutoScaleMode=AutoScaleMode.None;
  var screen=Screen.PrimaryScreen.WorkingArea;
  using(var g=CreateGraphics())ClientSize=new Size((int)(390*g.DpiX/96),(int)(320*g.DpiY/96));
  Location=new Point(screen.Right-Width-20,screen.Bottom-Height-20);
  BackColor=Color.Black;Shape(100,100,50);
  view.Dock=DockStyle.Fill;view.DefaultBackgroundColor=Color.Transparent;Controls.Add(view);
  first=!File.Exists(pref);ai=!first&&File.ReadAllText(pref)=="ai";
  Shown+=async delegate{
   try{
    EnableGlass();
    using(var reader=new StreamReader(typeof(Sky).Assembly.GetManifestResourceStream("Sky.html")))page=reader.ReadToEnd();
    page=page.Replace("/*FRAG*/",ResourceText("lens.frag")).Replace("/*SCRIPT*/",ResourceText("lens.js")+"\n"+ResourceText("app.js"));
    var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(data,test?"TestView":"View"));
    await view.EnsureCoreWebView2Async(env);
    var web=view.CoreWebView2;
    web.Settings.AreDevToolsEnabled=false;web.Settings.AreDefaultContextMenusEnabled=false;
    web.Settings.AreBrowserAcceleratorKeysEnabled=false;web.Settings.IsZoomControlEnabled=false;
    web.Settings.AreHostObjectsAllowed=false;view.AllowExternalDrop=false;
    web.NewWindowRequested+=(o,e)=>e.Handled=true;
    web.NavigationStarting+=(o,e)=>e.Cancel=e.Uri!="about:blank"&&!e.Uri.StartsWith("data:text/html");
    web.WebMessageReceived+=(o,e)=>Receive(e.TryGetWebMessageAsString());
    web.NavigateToString(page);
   }catch(Exception ex){Fail(ex);}
  };
  FormClosing+=delegate{if(backdrop!=null)backdrop.Dispose();StopAudio();if(request!=null)request.Cancel();if(voice!=null)voice.Dispose();};
 }
 void Fail(Exception ex){
  if(testing)File.WriteAllText("test.log",ex.ToString());
  else MessageBox.Show("Sky needs Microsoft Edge WebView2 and all extracted files.\n"+ex.Message,"Sky");
  Close();
 }
 void Shape(int w,int h,int radius){
  w=Math.Min(Width,w);h=Math.Min(Height,h);shapeWidth=w;shapeHeight=h;
  int d=Math.Min(Math.Min(w,h),radius*2),x=(Width-w)/2,y=(Height-h)/2;
  using(var p=new GraphicsPath()){
   p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
   p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();
   Region=new Region(p);
  }
 }
 void Send(object o){if(!IsDisposed&&!Disposing&&view.CoreWebView2!=null)view.CoreWebView2.PostWebMessageAsJson(Json(o));}
 void Status(string state,string sub,string text="",bool expand=false){
  Send(new{type="status",state,sub,text,live,expand});
 }
 void Ready(){Status(live?"listening":"ready",live?(Awake?"Go ahead":"Idle · Say “Hey Sky”"):ai?"Local AI · Whisper Small":"Lite · Mic off");}
 async void Receive(string msg){
  try{
   if(msg.StartsWith("shape:")){
    var a=Array.ConvertAll(msg.Substring(6).Split(','),int.Parse);Shape(a[0],a[1],a[2]);return;
   }
   if(msg.StartsWith("frost:")){
    int amount;
    if(!testing&&int.TryParse(msg.Substring(6),out amount)&&amount>=0&&amount<=100)
     File.WriteAllText(Path.Combine(data,"frost.txt"),amount.ToString());
    return;
   }
   switch(msg){
    case "grab":anchor=Cursor.Position;origin=Location;break;
    case "drag":
     var pt=Cursor.Position;var r=Screen.FromPoint(pt).WorkingArea;
     Location=new Point(Math.Min(r.Right-Width,Math.Max(r.Left,origin.X+pt.X-anchor.X)),Math.Min(r.Bottom-Height,Math.Max(r.Top,origin.Y+pt.Y-anchor.Y)));break;
    case "lens-ready":
     lensAvailable=true;
     SetGlass(!File.Exists(glassPreference)||File.ReadAllText(glassPreference)!="blur",false);
     break;
    case "lens-lost":lensAvailable=false;SetGlass(false,false);break;
    case "glass-on":case "glass-off":SetGlass(msg=="glass-on",true);
     break;
    case "ready":
     int frost=60;
     string file=Path.Combine(data,"frost.txt");
     if(!testing&&File.Exists(file)&&(!int.TryParse(File.ReadAllText(file),out frost)||frost<0||frost>100))frost=60;
     Send(new{type="frost",value=frost});
     ShowInputs();Ready();if(testing){await Tests();return;}if(first)Setup();else if(muted)WarnMute();break;
    case "approve":await Decide("run it");break;
    case "decline":await Decide("cancel");break;
    case "quit":Close();break;
    case "setup":if(request==null&&!loading&&pending==null){StopAudio();Ready();Setup();}break;
    case "skip":if(!installing){ai=false;SaveMode();if(muted)WarnMute();else Ready();}HideSetup();break;
    case "install":if(!installing)await Install();break;
    case "mic":case "live":
     if(request!=null||loading||pending!=null)return;
     if(mic!=null){StopAudio();Ready();}else await Listen(msg=="live");break;
    case "stop":if(request!=null)request.Cancel();StopAudio();Ready();break;
    case "help":if(request==null&&!loading&&pending==null){StopAudio();Help();}break;
    default:
     if(msg.StartsWith("input:")&&!loading&&request==null&&pending==null){
      StopAudio();ShowInputs(int.Parse(msg.Substring(6)));if(muted)WarnMute();else Ready();break;
     }
     if(msg.StartsWith("run:")&&request==null&&!loading&&pending==null){StopAudio();await Run(msg.Substring(4),false);}break;
   }
  }catch(Exception e){if(testing)Fail(e);else Status("ready","Please try again",e.Message,true);}
 }
 void Help(){
  Status(live?"listening":"ready","Using Sky",
   "Tap the mic and say “Open Calculator.” You can also type a command and press Enter. Both modes recognize English on this PC.\n\n"+
   "Hands-free mode\nTurn on Live and say “Hey Sky, open files.” You can also say “Hey Sky,” wait for the chime, then speak. Each accepted command gives you another 30 seconds. Say “Go to sleep” to end the session. Switch Live off to stop listening, even when Sky is folded.\n\n"+
   "Try in Lite\n“Open Chrome”\n“Search YouTube for jazz”\n“Volume up”\n“What time is it?”\n\n"+
   "Local AI\nChoose Local AI in settings to set up Ollama for longer tasks. Try “Write a Python program that lists prime numbers in VS Code.” Review the plan. In Live, wait for Sky to finish reading it, then say “Run it” or “Cancel.” Simple commands run immediately.\n\n"+
   "If Sky misses words, check the microphone in settings and watch the level meter. Pause after each request. Drag the glass to move Sky. Press Esc to fold it. Opening Help stops the mic.",true);
 }
}
class dynamicObj : System.Collections.Generic.Dictionary<string,object>{
 public string Get(string key){return ContainsKey(key)?Convert.ToString(this[key]):"";}
}


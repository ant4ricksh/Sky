using System;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;

partial class Sky {
 const string modelName="qwen3:4b-instruct";
 static HttpClient http=new HttpClient(new HttpClientHandler{UseProxy=false,AllowAutoRedirect=false}){
  BaseAddress=new Uri("http://127.0.0.1:11434/api/"),Timeout=TimeSpan.FromMinutes(5)};
 CancellationTokenSource request;
 bool installing,showing;
 string progress;
 static string OllamaPath(){
  return new[]{Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Programs\Ollama\ollama.exe"),
   Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"Ollama\ollama.exe")}.FirstOrDefault(File.Exists);
 }
 void SaveMode(){first=false;File.WriteAllText(pref,ai?"ai":"lite");}
 void Setup(string message=null){
  showing=true;
  string text=message??(installing?progress:"Choose Lite to open apps and search by voice. English speech stays on this PC. Local AI adds multi-step plans with Ollama via WinGet and Qwen3 4B (2.5 GB). Allow 7+ GB free.");
  Send(new{type="setup",text,busy=installing,button=installing?"Setting up…":ai?"Check & enable AI":"Set up local AI",skip=ai?"Switch to Lite":"Use Lite mode"});
 }
 void HideSetup(){showing=false;Send(new{type="hide"});}
 void Progress(string s){progress=s;if(showing)Setup(s);else if(request==null)Status(live?"listening":"ready",s);}
 static async Task<bool> Online(){
  using(var t=new CancellationTokenSource(1800)){
   try{
    using(var r=await http.GetAsync("version",t.Token))return r.IsSuccessStatusCode&&Parse(await r.Content.ReadAsStringAsync()).Get("version")!="";
   }catch{return false;}
  }
 }
 static async Task StartServer(){
  var exe=OllamaPath();
  string desktop=exe==null?null:Path.Combine(Path.GetDirectoryName(exe),"ollama app.exe");
  // Let the Windows app own the server, including after a WinGet install.
  for(int i=0;i<4;i++){await Task.Delay(600);if(await Online())return;}
  if(!Process.GetProcessesByName("ollama app").Any()&&!Process.GetProcessesByName("ollama").Any()){
   if(File.Exists(desktop))Process.Start(new ProcessStartInfo(desktop){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden});
   else if(exe!=null)Process.Start(new ProcessStartInfo(exe,"serve"){UseShellExecute=false,CreateNoWindow=true});
  }
  for(int i=0;i<30;i++){await Task.Delay(750);if(await Online())return;}
  throw new Exception("Open Ollama on this PC, then retry local AI setup.");
 }
 async Task Install(){
  installing=true;
  try{
   Progress("Checking local Ollama…");
   if(!await Online()){
    if(OllamaPath()==null){
     Progress("Downloading and installing Ollama with Windows Package Manager. This may take several minutes.");
     var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\WindowsApps\winget.exe");
     if(!File.Exists(path))throw new Exception("Windows App Installer is missing. Install Ollama from ollama.com, then retry.");
     int code=await Task.Run(()=>{
      using(var p=Process.Start(new ProcessStartInfo(path,"install --id Ollama.Ollama --exact --source winget --silent --disable-interactivity --accept-source-agreements --accept-package-agreements"){UseShellExecute=false,CreateNoWindow=true})){
       p.WaitForExit();return p.ExitCode;
      }
     });
     if(code!=0&&OllamaPath()==null&&!await Online())throw new Exception("WinGet failed ("+code+"). Check disk space and network, or install Ollama manually and retry.");
    }
    if(!await Online())await StartServer();
   }
   var tags=Parse(await http.GetStringAsync("tags"));
   var models=(System.Collections.IEnumerable)tags["models"];
   bool found=false;
   foreach(Dictionary<string,object> item in models)if(Convert.ToString(item["name"])==modelName)found=true;
   if(!found){
    Progress("Downloading Qwen3 4B…");
    using(var req=new HttpRequestMessage(HttpMethod.Post,"pull")){
     req.Content=Body(new{model=modelName,stream=true});
     using(var r=await http.SendAsync(req,HttpCompletionOption.ResponseHeadersRead)){
      r.EnsureSuccessStatusCode();
      using(var reader=new StreamReader(await r.Content.ReadAsStreamAsync())){
       string line;bool ok=false;
       while((line=await reader.ReadLineAsync())!=null){
        var b=Parse(line);
        if(b.ContainsKey("error"))throw new Exception(b.Get("error"));
        ok=b.Get("status")=="success";
        if(b.ContainsKey("completed")&&Convert.ToDouble(b["total"])>100000000)
         Progress("Downloading Qwen3 · "+(int)(100*Convert.ToDouble(b["completed"])/Convert.ToDouble(b["total"]))+"%");
       }
       if(!ok)throw new Exception("Incomplete download. Retry to resume.");
      }
     }
    }
   }
   ai=true;SaveMode();HideSetup();Status(live?"listening":"done","Local AI enabled","Tell Sky what you want to do. Review the proposed steps before they run.",true);
  }catch(Exception e){installing=false;if(showing)Setup(e.Message);else Status("ready","Setup paused",e.Message,true);}
  finally{installing=false;}
 }
 static StringContent Body(object value){return new StringContent(Json(value),Encoding.UTF8,"application/json");}
 static async Task<string> Generate(string system,string prompt,CancellationToken ct,object schema=null){
  var payload=new Dictionary<string,object>{{"model",modelName},{"system",system},{"prompt",prompt},{"stream",false},{"keep_alive","2m"},{"options",new{temperature=0.1,num_predict=1600,num_ctx=4096}}};
  if(schema!=null)payload["format"]=schema;
  using(var result=await http.PostAsync("generate",Body(payload),ct)){
   if(!result.IsSuccessStatusCode)throw new Exception("Check AI setup and available memory.");
   var reply=Parse(await result.Content.ReadAsStringAsync());
   if(reply.Get("done_reason")=="length")throw new Exception("Response too long. Try a smaller task.");
   string text=reply.Get("response").Trim();
   if(text=="")throw new Exception("Empty model response.");
   return text;
  }
 }
}

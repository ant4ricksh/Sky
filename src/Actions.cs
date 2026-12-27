using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Threading;
using System.Windows.Forms;
using System.Collections.Generic;
using NAudio.CoreAudioApi;

class Step {
 public string action{get;set;}
 public string target{get;set;}
 public string value{get;set;}
 public Step(){}
 public Step(string a,string t,string v=""){action=a;target=t;value=v;}
 public override string ToString(){return action+"  "+target+"  "+value;}
}
class Plan { public Step[] steps{get;set;} }
partial class Sky {
 static readonly string[] apps="edge|chrome|browser|youtube|files|downloads|documents|music|notes|calculator|paint|vscode|settings".Split('|');
 static readonly string[] sites="google|youtube|bing|github|wikipedia|maps|duckduckgo".Split('|');
 static readonly string[] extensions="txt|md|c|cpp|h|cs|java|py|js|ts|html|css|json|sql|csv|rs|go".Split('|');
 static readonly string[] actions="open|search|draft|answer|click|fill|volume".Split('|');
 static Step Quick(string q){
  q=Regex.Replace(q.Trim().ToLowerInvariant().TrimEnd('.','!','?'),@"\s+"," ");
  q=Regex.Replace(q,@"^(please |hey sky,? )+","");
  q=Regex.Replace(q,@"\b(you tube|youtuve)\b","youtube");
  q=Regex.Replace(q,@"\b(egdge|microsoft edge)\b","edge");
  q=Regex.Replace(q,@"\b(vs code|v s code|visual studio code|v\. s\. code)\b","vscode");
  if(Regex.IsMatch(q,@"^(open |launch |start )(?:the )?([\w ]+)$")){
   string name=Regex.Replace(q,@"^(open |launch |start )(the )?","");
   switch(name){case "note pad":case "notepad":name="notes";break;case "file explorer":case "explorer":name="files";break;case "google chrome":name="chrome";break;}
   if(apps.Contains(name))return new Step("open",name);
  }
  if(q=="time"||q=="what time is it")return new Step("time","");
  if(q=="help")return new Step("help","");
  if(q=="volume up"||q=="increase the volume")return new Step("volume","up");
  if(q=="volume down"||q=="decrease the volume")return new Step("volume","down");
  if(q=="mute"||q=="unmute")return new Step("volume",q);
  var match=Regex.Match(q,@"^(?:open (edge|chrome|browser)[ ,]*(?:and |then )?)?(?:(?:search (?:for )?youtube|open youtube)[ ,]*(?:and |then )?(?:in youtube )?)?(?:search (youtube|google|github|bing|wikipedia|maps|duckduckgo) (?:for )?|search (?:for )?|look up )(.+)$");
  if(match.Success&&!Regex.IsMatch(match.Groups[3].Value,@"\b(and then|then open|and open|and click|and type|and play|and write|then search)\b")){
   string site=match.Groups[2].Value;
   if(site=="")site=q.Contains("youtube")?"youtube":"google";
   string query=match.Groups[3].Value;
   if(query=="youtube"&&site=="youtube")return new Step("open","youtube",match.Groups[1].Value);
   if(!query.Contains(" in youtube")&&!query.Contains(" on youtube")&&!query.Contains(" on google"))
    return new Step("search",site+"@"+match.Groups[1].Value,query);
  }
  if(Regex.IsMatch(q,@"^(?:open vscode and )?(?:type|write|create) (?:a )?(?:code|program) (?:for |to )?(?:2 |two )?matrix mul+tiplication in (?:c|see)$"))
    return new Step("matrix","vscode");
  return null;
 }
 static string SearchUrl(string site,string query){
  string prefix;
  switch(site){
   case "youtube":prefix="https://www.youtube.com/results?search_query=";break;
   case "google":prefix="https://www.google.com/search?q=";break;
   case "bing":prefix="https://www.bing.com/search?q=";break;
   case "github":prefix="https://github.com/search?q=";break;
   case "wikipedia":prefix="https://en.wikipedia.org/wiki/Special:Search?search=";break;
   case "maps":prefix="https://www.google.com/maps/search/?api=1&query=";break;
   case "duckduckgo":prefix="https://duckduckgo.com/?q=";break;
   default:throw new Exception("Unknown search provider.");
  }
  return prefix+Uri.EscapeDataString(query);
 }
 static string FindApp(string name){
  string file=name=="edge"?@"Microsoft\Edge\Application\msedge.exe":name=="chrome"?@"Google\Chrome\Application\chrome.exe":@"Microsoft VS Code\Code.exe";
  foreach(var dir in new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs")}){
   var path=Path.Combine(dir,file);if(File.Exists(path))return path;
  }
  throw new Exception(name+" was not found in the usual install folders.");
 }
 static void Start(string exe,string arg=""){
  if(simulatedLaunches!=null){simulatedLaunches.Add(exe+" "+arg);return;}
  Process.Start(new ProcessStartInfo(exe,arg==""?"":"\""+arg+"\""){UseShellExecute=arg==""});
 }
 static void Browse(string browser,string url){
  if(browser=="chrome"||browser=="edge")Start(FindApp(browser),url);
  else Start(url);
 }
 static string OpenApp(string name,string browser){
  switch(name){
   case "vscode":case "edge":case "chrome":Start(FindApp(name));break;
   case "files":Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"));break;
   case "downloads":Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads"));break;
   case "music":Start(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic));break;
   case "documents":Start(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));break;
   case "notes":Start(Path.Combine(Environment.SystemDirectory,"notepad.exe"));break;
   case "paint":Start(Path.Combine(Environment.SystemDirectory,"mspaint.exe"));break;
   case "calculator":Start(Path.Combine(Environment.SystemDirectory,"calc.exe"));break;
   case "settings":Start("ms-settings:");break;
   case "browser":Browse(browser,"https://www.google.com/");break;
   case "youtube":Browse(browser,"https://www.youtube.com/");break;
   default:throw new Exception("Unsupported app.");
  }
  return "Opening "+name;
 }
 static string Draft(string filename,string body,bool code){
  var folder=Directory.CreateDirectory(Path.Combine(simulatedLaunches==null?Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments):Environment.CurrentDirectory,"Sky Drafts")).FullName;
  var path=Path.Combine(folder,Path.GetFileNameWithoutExtension(filename)+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+Path.GetExtension(filename));
  using(var fs=new FileStream(path,FileMode.CreateNew,FileAccess.Write))
  using(var writer=new StreamWriter(fs,new UTF8Encoding(false)))writer.Write(body);
  try{Start(code?FindApp("vscode"):Path.Combine(Environment.SystemDirectory,"notepad.exe"),path);}
  catch{return "Saved "+path+". Could not open the editor.";}
  return "Saved "+path;
 }
 static string Volume(string change){
  using(var devices=new MMDeviceEnumerator())
  using(var device=devices.GetDefaultAudioEndpoint(DataFlow.Render,Role.Multimedia)){
   var vol=device.AudioEndpointVolume;
   if(change=="up")vol.VolumeStepUp();else if(change=="down")vol.VolumeStepDown();else vol.Mute=change=="mute";
  }
  return "Audio · "+change;
 }
 async Task<string> Perform(Step step,CancellationToken ct){
  var t=step.target;var v=step.value;
  switch(step.action){
   case "time":return DateTime.Now.ToString("h:mm tt");
   case "volume":return Volume(t);
   case "open":return OpenApp(t,v);
   case "search":
    var parts=t.Split('@');Browse(parts.Length==2?parts[1]:"",SearchUrl(parts[0],v));return "Searching "+parts[0]+" for "+v;
   case "matrix":
    using(var r=new StreamReader(typeof(Sky).Assembly.GetManifestResourceStream("matrix.c")))return Draft("matrix.c",r.ReadToEnd(),true);
   case "draft":
    string body=await Generate("Write only the complete file contents. No markdown fences or introduction. Never execute anything.","Filename: "+t+"\nTask: "+v,ct);
    ct.ThrowIfCancellationRequested();
    body=Regex.Replace(body,@"\A\x60{3}[^\n]*\n([\s\S]*)\n\x60{3}\s*\z","$1");
    return Draft(t,body,!t.EndsWith(".txt")&&!t.EndsWith(".md"));
   case "answer":return await Generate("Give a concise answer. You have no access to the screen or tools. Never claim to have performed actions.",v,ct);
   case "click":case "fill":return await ControlApp(step,ct);
   default:throw new Exception("Unsupported task.");
  }
 }
}

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Threading;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Diagnostics;
using System.Windows.Automation;

partial class Sky {
 Step[] pending;
 int revision;
 static object Schema(){
  var str=new{type="string"};
  var item=new{type="object",properties=new{action=new{type="string",@enum=actions},target=str,value=str},required=new[]{"action","target","value"},additionalProperties=false};
  return new{type="object",properties=new{steps=new{type="array",items=item,minItems=1,maxItems=6}},required=new[]{"steps"},additionalProperties=false};
 }
 static string Rules(){
  return @"You plan Windows desktop tasks. Only use supported actions. Return steps in order. Never give shell commands. Each step has action,target,value. Empty value unless specified.
open: target one of "+string.Join(",",apps)+@". value empty.
search: target provider from "+string.Join(",",sites)+@" optionally followed by @edge or @chrome, value query. Combine opening a browser and searching a site into ONE search step.
draft: target a simple filename with extension "+string.Join(",",extensions)+@". value full detailed writing or coding request, not the output. Creates a new file and opens VS Code for code, Notepad for text. No separate open step.
volume: target up,down,mute,unmute.
click: target app:Exact button label. fill: target app:Exact field label, value desired text. Only in calculator,notes,paint,settings,edge,chrome. Use only when user requested a named control. Never guess coordinates, press enter, or click submit, delete or purchase.
answer: target empty, value original question. Use only for questions or to explain limitations if unsupported. No browsing or executing code via answer.
Never pretend you have read live screen content. Do not invent abilities.";
 }
 static bool Valid(Step s){
  if(s==null||s.target==null||s.value==null||s.target.Length>90||s.value.Length>600||
     (s.target+s.value).Any(c=>char.IsControl(c)||char.GetUnicodeCategory(c)==System.Globalization.UnicodeCategory.Format))return false;
  string t=s.target,v=s.value;
  switch(s.action){
   case "open":return apps.Contains(t)&&v=="";
   case "volume":return new[]{"mute","unmute","up","down"}.Contains(t)&&v=="";
   case "search":return v.Length>0&&sites.Contains(t.Split('@')[0])&&Regex.IsMatch(t,@"^[a-z]+(@edge|@chrome)?$");
   case "draft":return v.Length>0&&Regex.IsMatch(t,@"^[a-zA-Z0-9_-]{1,55}\.[a-z]+$")&&extensions.Contains(Path.GetExtension(t).Substring(1));
   case "answer":return t==""&&v.Length>0;
   case "click":case "fill":
    return Regex.IsMatch(t,@"^(calculator|notes|paint|settings|edge|chrome):[^:]+$")&&
     !Regex.IsMatch(t,@"delete|remove|reset|purchase|buy|pay|submit|send|install|execute|run|password|pin\b|confirm|allow|accept|sign in|publish|post|format|download",RegexOptions.IgnoreCase)&&
     (s.action=="click"?v=="":v.Length>0);
  }
  return false;
 }
 static Step[] ReadPlan(string json){
  var p=new JavaScriptSerializer().Deserialize<Plan>(json);
  if(p==null||p.steps==null||p.steps.Length<1||p.steps.Length>6||!p.steps.All(Valid))
   throw new Exception("Sky could not make a supported plan. Try a simpler request.");
  return p.steps;
 }
 static async Task<string> ControlApp(Step step,CancellationToken ct){
  string[] t=step.target.Split(':');
  var names=new Dictionary<string,string>{{"edge","msedge"},{"chrome","chrome"},{"notes","notepad"},{"settings","SystemSettings"},{"calculator","CalculatorApp"},{"paint","mspaint"}};
  await Task.Delay(1200,ct);
  return await Task.Run(()=>{
   var windows=Process.GetProcessesByName(names[t[0]]).Where(x=>x.MainWindowHandle!=IntPtr.Zero).ToArray();
   if(windows.Length!=1)throw new Exception("Open exactly one "+t[0]+" window and retry.");
   var win=AutomationElement.FromHandle(windows[0].MainWindowHandle);
   var controls=win.FindAll(TreeScope.Descendants,new AndCondition(
    new PropertyCondition(AutomationElement.NameProperty,t[1],PropertyConditionFlags.IgnoreCase),
    new PropertyCondition(AutomationElement.IsOffscreenProperty,false),
    new PropertyCondition(AutomationElement.IsEnabledProperty,true),
    new PropertyCondition(AutomationElement.ControlTypeProperty,step.action=="click"?ControlType.Button:ControlType.Edit)));
   if(controls.Count!=1||controls[0].Current.IsPassword)throw new Exception("Could not safely identify "+step.target+".");
   ct.ThrowIfCancellationRequested();
   var el=controls[0];
   if(step.action=="click")((InvokePattern)el.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
   else ((ValuePattern)el.GetCurrentPattern(ValuePattern.Pattern)).SetValue(step.value);
   return "Applied "+step.target;
  },ct);
 }
 static string Describe(Step s){
  switch(s.action){
   case "open":return "Open "+s.target;
   case "draft":return "Write "+s.target+" in Sky Drafts. "+s.value;
   case "search":return "Search "+s.target.Replace("@"," in ")+" for "+s.value;
   case "click":return "Click "+s.target;
   case "fill":return "Replace "+s.target+" with "+s.value;
   case "volume":return "Audio "+s.target;
   default:return "Answer "+s.value;
  }
 }
 void ClearPlan(){
  revision++;pending=null;
  if(voice!=null)voice.SpeakAsyncCancelAll();
  quietUntil=DateTime.MinValue;
  Send(new{type="review",show=false});
 }
 async void Review(Step[] plan){
  int token=++revision;
  pending=plan;RefreshSession();
  var lines=plan.Select((s,i)=>(i+1)+". "+Describe(s)).ToArray();
  Status(live?"listening":"ready",live?"Reading plan · Please wait":"Review the plan",string.Join("\n",lines),true);
  Send(new{type="review",show=true});
  if(live){
   try{
    if(voice==null)voice=new System.Speech.Synthesis.SpeechSynthesizer();
    quietUntil=DateTime.MaxValue;
    var finished=new TaskCompletionSource<bool>();
    EventHandler<System.Speech.Synthesis.SpeakCompletedEventArgs> done=(o,e)=>finished.TrySetResult(true);
    voice.SpeakCompleted+=done;
    voice.SpeakAsync(string.Join(". ",lines)+". Say run it, or cancel.");
    await Task.WhenAny(finished.Task,Task.Delay(90000));
    voice.SpeakCompleted-=done;
    if(token!=revision)return;
    quietUntil=DateTime.UtcNow.AddMilliseconds(300);
   }catch{quietUntil=DateTime.MinValue;}
  }
  if(live){
   await Task.Delay(310);
   if(token!=revision||IsDisposed)return;
   RefreshSession();
   Send(new{type="promptReady"});
   return;
  }
  await Task.Delay(45000);
  if(!IsDisposed&&token==revision){ClearPlan();Ready();}
 }
 async Task Decide(string choice){
  if(pending==null)return;
  RefreshSession();
  Step[] steps=pending;
  ClearPlan();
  if(choice=="run it")await Execute(steps,true);
  else Ready();
 }
 async Task Run(string raw,bool spoken){
  if(raw.Length>400)return;

  var fast=Quick(raw);
  if(fast!=null){
   RefreshSession();
   if(fast.action=="help"){Help();return;}
   await Execute(new[]{fast},spoken);return;
  }
  if(!ai){Status(live?"listening":"ready","Needs local AI");if(spoken)Say("This needs local A I.");return;}
  request=new CancellationTokenSource();
  var ct=request.Token;
  try{
   Status("working","Planning locally…","",true);
   if(!await Online())await StartServer();
   ct.ThrowIfCancellationRequested();
   Step[] plan=raw.StartsWith("ask ",StringComparison.OrdinalIgnoreCase)?new[]{new Step("answer","",raw.Substring(4))}:ReadPlan(await Generate(Rules(),raw,ct,Schema()));
   ct.ThrowIfCancellationRequested();
   request.Dispose();request=null;
   if(plan.Length==1&&plan[0].action=="answer")await Execute(plan,spoken);
   else Review(plan);
  }catch(OperationCanceledException){Ready();}
  catch(Exception e){Status(live?"listening":"ready","Could not plan",e.Message,true);}
  finally{if(request!=null){request.Dispose();request=null;}}
 }
 async Task Execute(Step[] steps,bool spoken){
  request=new CancellationTokenSource();
  var ct=request.Token;
  RefreshSession();
  var results=new List<string>();
  try{
   foreach(var step in steps){
    ct.ThrowIfCancellationRequested();
    Status("working","Step "+(results.Count+1)+" of "+steps.Length,string.Join("\n",results));
    results.Add(await Perform(step,ct));
   }
   ct.ThrowIfCancellationRequested();
   string text=string.Join("\n",results);
   Status(live?"listening":"done",live?"Go ahead":"Task complete",text,text.Length>65);
   if(spoken&&!testing)Say(text.Length<85?text:"Task complete. Details are in Sky.");
  }catch(OperationCanceledException){Status(live?"listening":"ready","Stopped",string.Join("\n",results));}
  catch(Exception e){results.Add(e.Message);Status(live?"listening":"ready","Stopped at step "+results.Count,string.Join("\n",results),true);if(spoken&&!testing)Say("I stopped. Check Sky for details.");}
  finally{request.Dispose();request=null;RefreshSession();}
 }
}

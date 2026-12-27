using System;
using System.IO;
using System.Threading.Tasks;
using System.Speech.Synthesis;
using System.Speech.AudioFormat;
using Microsoft.Web.WebView2.Core;
using System.Net.Http;
using System.Collections.Generic;
using System.Threading;
partial class Sky{
 static List<string> simulatedLaunches;
 class Mock:HttpMessageHandler{
  protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken ct){
   string body=req.RequestUri.AbsolutePath.EndsWith("/version")?Json(new{version="mock"}):
    req.Content.ReadAsStringAsync().Result.Contains("\"format\"")?
     Json(new{response=Json(new{steps=new[]{new Step("search","github@edge","audio"),new Step("draft","example.py","print hello")}})}):
     Json(new{response="print('hello')"});
   return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK){Content=new StringContent(body)});
  }
 }
 static void Check(bool ok,string what){if(!ok)throw new Exception("Failed "+what);File.AppendAllText("test.log",what+" passed\n");}
 static byte[] SamplePcm(string phrase){
  using(var synth=new SpeechSynthesizer())
  using(var buffer=new MemoryStream()){
   synth.SetOutputToAudioStream(buffer,new SpeechAudioFormatInfo(16000,AudioBitsPerSample.Sixteen,AudioChannel.Mono));
   synth.Speak(phrase);synth.SetOutputToNull();return buffer.ToArray();
  }
 }
 static List<byte[]> CaptureTest(SpeechDecoder decoder,byte[] pcm,int divisor=1,int lead=5){
  var filter=new FrontEnd();
  var clips=new List<byte[]>();
  for(int off=-lead*3200;off<pcm.Length+48000;off+=3200){
   var frame=new byte[3200];
   if(off>=0&&off<pcm.Length)Buffer.BlockCopy(pcm,off,frame,0,Math.Min(3200,pcm.Length-off));
   if(divisor>1)for(int i=0;i<frame.Length;i+=2){
    int value=BitConverter.ToInt16(frame,i)/divisor;
    frame[i]=(byte)value;frame[i+1]=(byte)(value>>8);
   }
   var clip=decoder.Feed(filter.Process(frame,frame.Length));
   if(clip!=null)clips.Add(clip);
  }
  return clips;
 }
 static string Transcript(SpeechDecoder decoder,string phrase,int divisor=1){
  var parts=CaptureTest(decoder,SamplePcm(phrase),divisor);
  var result=string.Join(" ",parts.ConvertAll(buf=>CheckSpeech(buf)));
  File.AppendAllText("test.log","Whisper Small "+phrase+" => "+result+Environment.NewLine);
  return result;
 }
 async Task SavePreview(string file){
  await Task.Delay(800);
  // A self-contained test wallpaper keeps real desktop pixels out of previews.
  await view.CoreWebView2.ExecuteScriptAsync(@"(()=>{
    const c=document.createElement('canvas');c.width=390;c.height=320;
    const g=c.getContext('2d'),grad=g.createLinearGradient(0,0,370,315);
    grad.addColorStop(0,'#060d27');grad.addColorStop(.5,'#142d68');grad.addColorStop(1,'#087fa7');
    g.fillStyle=grad;g.fillRect(0,0,390,320);
    function light(x,y,size,color){
     const h=g.createRadialGradient(x,y,0,x,y,size);
     h.addColorStop(0,color);h.addColorStop(1,'transparent');
     g.fillStyle=h;g.fillRect(0,0,390,320);
    }
    light(100,310,235,'#974dce');light(384,70,190,'#0ed2df');
    for(let i=0;i<68;i++){
     g.beginPath();g.moveTo(-10,215+i*1.1);
     g.bezierCurveTo(135,344-i*1.7,254,10+i*2,410,80-i*2);
     g.strokeStyle='rgba(155,222,255,'+(.025+.24*Math.pow(i/67,5))+')';g.stroke();
    }
    document.body.style.background='url('+c.toDataURL()+') center / cover no-repeat';
    document.body.style.height='100vh';
    const r=document.getElementById('orb').getBoundingClientRect();
    let bytes=g.getImageData(Math.round(r.left),Math.round(r.top),r.width,r.height).data,pixels='';
    for(let i=0;i<bytes.length;i+=4)pixels+=String.fromCharCode(bytes[i],bytes[i+1],bytes[i+2]);
    receivePixels({w:Math.round(r.width),h:Math.round(r.height),pixels:btoa(pixels)});
   })()");
  await Task.Delay(180);
  using(var fs=File.Create(file))await view.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,fs);
 }
 async Task Tests(){
  File.WriteAllText("test.log","UI ready\n");
  Check(Level(new byte[]{0,0,0,0},4)==0&&Level(new byte[]{0,128},2)==1,"peak measurement");
  File.AppendAllText("test.log","Input "+inputName+" muted="+muted+Environment.NewLine);
  Setup();await SavePreview("setup.png");
  HideSetup();Ready();await SavePreview("panel.png");
  var web=view.CoreWebView2;
  Check((await web.ExecuteScriptAsync("document.getElementById('panel').inert===false"))=="true","expand");
  File.AppendAllText("test.log","Renderer "+await web.ExecuteScriptAsync("document.getElementById('orb').dataset.renderer")+Environment.NewLine);
  Status("working","Planning locally…");await SavePreview("working.png");Ready();
  await web.ExecuteScriptAsync("document.getElementById('more').click()");await SavePreview("prefs.png");
  Check(await web.ExecuteScriptAsync("document.getElementById('frost').value==='60' && document.getElementById('prefs').scrollHeight<=document.getElementById('prefs').clientHeight+1")=="true","frost default and settings layout");
  Check(await web.ExecuteScriptAsync("(()=>{let f=document.getElementById('frost'); f.value=85;f.dispatchEvent(new Event('input'));const ok=document.getElementById('frostReadout').textContent==='85%';f.value=60;f.dispatchEvent(new Event('input'));return ok})()")=="true","frost slider");
  await web.ExecuteScriptAsync("document.getElementById('back').click()");
  if(muted){
   await Listen(false);
   Check(mic==null,"muted input blocked");
  }
  Send(new{type="inputs",list=new[]{"Test audio"},selected=-1,muted=false});
  Status("listening","Say a command · Tap to stop");
  for(int i=0;i<60;i++)Send(new{type="meter",level=Math.Pow(Math.Sin(i*.21),2)*(.4+.55*Math.Abs(Math.Sin(i*4.1))),partial="open calculator",silent=false});
  await SavePreview("scope.png");
  Check(await web.ExecuteScriptAsync("!document.getElementById('answer').textContent && !document.getElementById('orb').classList.contains('detail') && document.getElementById('orb').offsetWidth===332 && document.getElementById('orb').offsetHeight===174")=="true","no partial transcript or panel expansion");
  Check(await web.ExecuteScriptAsync("!document.getElementById('trace').hidden && document.getElementById('source').options.length>0")=="true","input selector and graph");
  ShowInputs();WarnMute();await SavePreview("muted.png");
  var fast=Quick("open egdge and search youtuve , in youtube search gyan therapy");
  Check(fast!=null&&fast.target=="youtube@edge"&&fast.value=="gyan therapy","chained browser search");
  Check(Quick("open vs code and type code for 2 matrix mulltiplication in c").action=="matrix","code template");
  Check(Quick("open chrome and run something")==null&&Quick("search for cats then open notes")==null,"compound fallback");
  Check(!Valid(new Step("draft","../x.exe","sample"))&&!Valid(new Step("run","cmd"))&&!Valid(new Step("click","edge:Delete")),"blocked actions");
  Check(Wake("open notes")==""&&Wake("hey sky open notes")=="open notes","wake gating");
  Check(SearchUrl("youtube","a & b").EndsWith("a%20%26%20b"),"query encoding");
  var plan=ReadPlan("{\"steps\":[{\"action\":\"search\",\"target\":\"github@edge\",\"value\":\"audio\"},{\"action\":\"draft\",\"target\":\"example.py\",\"value\":\"Read a wave file\"}]}");
  Check(plan.Length==2,"multi step");
  Review(plan);await SavePreview("review.png");
  Check(await web.ExecuteScriptAsync("document.getElementById('answer').textContent.includes('Search') && !document.getElementById('review').hidden")=="true","approval details retained");
  await web.ExecuteScriptAsync("document.querySelector('#decline').click()");
  await Task.Delay(300);Check(pending==null,"cancel button");
  Review(new[]{new Step("time","")});
  await Task.Delay(200);
  await web.ExecuteScriptAsync("document.querySelector('#approve').click()");
  await Task.Delay(300);Check(pending==null&&request==null,"run button");
  await web.ExecuteScriptAsync("document.querySelector('#closeBtn').click()");
  await SavePreview("orb.png");
  if(Environment.GetEnvironmentVariable("SKY_PREVIEW")=="1"){Close();return;}
  Check(NormalizeWords("hey sky could you open chrome please")=="hey sky open chrome","conversational phrasing");
  Check(CleanSpeech("Hey, Sky! Open Chrome.")=="hey sky open chrome","punctuated wake");
  Check(Incomplete("search youtube for")&&!Incomplete("search youtube for jazz"),"incomplete query");
  Check(Level(new FrontEnd().Process(new byte[3200],3200),3200)==0,"silence stays silent");
  string run="",cancel="";
  var sample=await Task.Run(()=>{
   using(var detector=new SpeechDecoder()){
    Check(CaptureTest(detector,new byte[64000]).Count==0,"silence rejected");
    var noise=new byte[64000];var rng=new Random(42);
    for(int i=0;i<noise.Length;i+=2){
     int v=rng.Next(-1300,1300);noise[i]=(byte)v;noise[i+1]=(byte)(v>>8);
    }
    Check(CaptureTest(detector,noise).Count==0,"steady noise rejected");
    Check(Transcript(detector,"Hey Sky.")=="hey sky","standalone audio wake");
    string other=Transcript(detector,"Hey guys, open calculator.");
    Check(other!="hey sky"&&Wake(other)=="","hey guys ignored");
    Check(Transcript(detector,"Open calculator.",16)=="open calculator","quiet command");
    run=Transcript(detector,"Run it.");cancel=Transcript(detector,"Cancel.");
    return Transcript(detector,"Hey Sky, open calculator.");
   }
  });
  Check(Wake(sample)=="open calculator","synthesized audio");
  Check(Json(Schema()).Contains("\"enum\""),"planner schema");
  Check(FindApp("edge").EndsWith("msedge.exe")&&FindApp("vscode").EndsWith("Code.exe"),"local app detection");
  Check(Parse("{\"version\":\"1.2\"}").Get("version")=="1.2","API decoding");
  simulatedLaunches=new List<string>();
  ai=false;live=true;Ready();
  await LiveSpeech("open calculator");
  Check(simulatedLaunches.Count==0&&!Awake,"idle ignores commands");
  await LiveSpeech("hey sky");
  Check(Awake&&shownSeconds==30,"standalone wake");
  awakeUntil=DateTime.UtcNow.AddSeconds(3);
  await LiveSpeech("open calculator");
  Check(simulatedLaunches.Count==1&&(awakeUntil-DateTime.UtcNow).TotalSeconds>29,"first command renews window");
  await LiveSpeech("open notes");
  Check(simulatedLaunches.Count==2,"second command without wake phrase");
  DateTime deadline=awakeUntil;
  await LiveSpeech("some background speech");
  Check(awakeUntil==deadline,"unrecognized speech does not reset window");
  await LiveSpeech("go to sleep");
  Check(!Awake&&!sessionClock.Enabled,"voice idle");
  await LiveSpeech("hey sky open calculator");
  Check(Awake&&simulatedLaunches.Count==3,"inline wake and execute");
  Send(new{type="inputs",list=new[]{"Test audio"},selected=-1,muted=false});
  Status("listening","Go ahead","Opening calculator",true);
  await SavePreview("countdown.png");
  await Task.Delay(15000);
  Check(Awake && shownSeconds>=12 && shownSeconds<=16,"countdown halfway through window");
  await Task.Delay(15500);
  await LiveSpeech("open calculator");
  Check(!Awake&&shownSeconds==0&&simulatedLaunches.Count==3,"timer expires and blocks action");
  await LiveSpeech("hey sky");StopAudio();
  Check(!sessionClock.Enabled&&!Awake,"mic off ends session");
  simulatedLaunches.Clear();
  live=true;RefreshSession();mic=new NAudio.Wave.WaveInEvent();
  using(var detector=new SpeechDecoder()){
   var clips=await Task.Run(()=>CaptureTest(detector,SamplePcm("Hey Sky, open calculator.")));
   foreach(var clip in clips)await QueueSpeech(mic,clip);
   Check(simulatedLaunches.Count==1&&simulatedLaunches[0].Contains("calc.exe"),"speech through command dispatch once");
   Idle();simulatedLaunches.Clear();
   var wakeAudio=CaptureTest(detector,SamplePcm("Hey Sky."))[0];
   var commandAudio=CaptureTest(detector,SamplePcm("Open calculator."))[0];
   var wakeJob=QueueSpeech(mic,wakeAudio);
   await QueueSpeech(mic,commandAudio);await wakeJob;
   Check(Awake&&simulatedLaunches.Count==1,"follow-up during recognition retained");
   Idle();simulatedLaunches.Clear();
   await QueueSpeech(mic,commandAudio);
   Check(!Awake&&simulatedLaunches.Count==0,"ambient commands ignored");
   var cancelled=QueueSpeech(mic,wakeAudio);ResetSpeech();await cancelled;
   Check(!Awake&&!checkingSpeech,"stale results discarded");
  }
  simulatedLaunches.Clear();var fakeMic=mic;mic=null;fakeMic.Dispose();StopAudio();
  var actualClient=http;
  http=new HttpClient(new Mock()){BaseAddress=new Uri("http://127.0.0.1:11434/api/")};ai=true;
  await Run("Find audio on GitHub and draft some Python",false);
  Check(pending!=null&&simulatedLaunches.Count==0,"no launch before approval");
  await SpokenDecision("no");Check(pending!=null&&simulatedLaunches.Count==0,"reject unrelated speech");
  await SpokenDecision(cancel);
  Check(pending==null&&simulatedLaunches.Count==0,"discarded plan");
  await Run("Find audio on GitHub and draft some Python",false);
  await SpokenDecision(run);
  Check(simulatedLaunches.Count==2&&simulatedLaunches[0].Contains("github.com/search?q=audio")&&simulatedLaunches[1].EndsWith(".py"),"mock planner to search and draft");
  var verified=await Task.Run(()=>{
   using(var detector=new SpeechDecoder()){
    return new[]{Transcript(detector,"Open Microsoft Edge and search YouTube for Gyan Therapy."),
     Transcript(detector,"Write a Python program that multiplies two matrices in VS Code.")};
   }
  });
  Check(verified[0].Contains("youtube")&&verified[1].Contains("python"),"Whisper English audio");
  if(Environment.GetEnvironmentVariable("SKY_TEST_OLLAMA")=="1"){
   http=actualClient;
   var search=Quick(verified[0]);Check(search!=null&&search.target=="youtube@edge","corrected search routing");
   var generated=ReadPlan(await Generate(Rules(),verified[1],CancellationToken.None,Schema()));
   File.AppendAllText("test.log","Local plan "+Json(generated)+Environment.NewLine);
   Check(Array.Exists(generated,s=>s.action=="draft"&&s.target.EndsWith(".py")),"local model plans Python draft");
  }
  File.AppendAllText("test.log","Complete");
  Close();
 }
}




using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Threading;
using NAudio.Wave;

partial class Sky {
 const string Vocabulary="Hey Sky, Windows, Microsoft Edge, Chrome, YouTube, Gyan Therapy, VS Code, Python, GitHub.";
 static string CleanSpeech(string text){
  text=Regex.Replace(text.ToLowerInvariant(),@"\s+"," ").Trim(' ','!','.',',','?','"');
  text=Regex.Replace(text,@"^hey[, ]+sky(?:e|k)?\b[!,.: ]*","hey sky ").Trim();
  text=Regex.Replace(text,@"\bv\. ?s\.? code\b","vs code");
  if(text.Length>400||text.Contains("[")||text.Contains("(")||text.Contains("♪")||text.Contains("gyan therapy, vs code, python"))return "";
  text=Regex.Replace(text,@"^(?:hey sky )+","hey sky ");
  text=Regex.Replace(text,@"\b(open|launch|start|search|find|write|play)[:,] ","$1 ");
  text=Regex.Replace(text,@"[,;] (and |then )"," $1");
  if(text=="thank you for watching"||text=="thanks for watching"||text=="you"||text=="thank you")return "";
  return NormalizeWords(text);
 }
 static string CheckSpeech(byte[] pcm,CancellationToken token=default(CancellationToken)){
  var text=Transcribe(pcm,token,false);
  // A short, ambiguous standalone call may wake Sky only when a second
  // decode agrees on the exact phrase. Never infer a command or approval.
  if(pcm.Length<96000 && Regex.IsMatch(text,@"^(here's sky|here sky|hay sky|hey skies|hey sky's|a sky)$"))
   return Transcribe(pcm,token,true)=="hey sky"?"hey sky":"";
  return text;
 }
 static string Transcribe(byte[] pcm,CancellationToken token,bool wakeOnly){
  token.ThrowIfCancellationRequested();
  // Allocate extra audio context for longer commands (50 steps per second).
  int context=wakeOnly?460:Math.Min(1500,Math.Max(340,pcm.Length/640+180));
  int threads=Math.Max(1,Math.Min(6,Environment.ProcessorCount-1));
  string dir=Path.Combine(root,"transcribe");
  var start=new ProcessStartInfo(Path.Combine(dir,"whisper-cli.exe"),
   "-m small.en.bin -nt -np -l en -nf -bs 3 -t "+threads+" -ac "+context+" --prompt \""+(wakeOnly?"Hey Sky.":Vocabulary)+"\" -of transcript -f -"){
   WorkingDirectory=dir,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,
   RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8};
  using(var p=Process.Start(start))
  using(token.Register(()=>{try{if(!p.HasExited)p.Kill();}catch{}})){
   var output=p.StandardOutput.ReadToEndAsync();
   var errors=p.StandardError.ReadToEndAsync();
   var write=Task.Run(()=>{
    using(var bin=new BinaryWriter(p.StandardInput.BaseStream)){
     bin.Write(Encoding.ASCII.GetBytes("RIFF"));bin.Write(36+pcm.Length);
     bin.Write(Encoding.ASCII.GetBytes("WAVEfmt "));bin.Write(16);
     bin.Write((short)1);bin.Write((short)1);bin.Write(16000);bin.Write(32000);
     bin.Write((short)2);bin.Write((short)16);bin.Write(Encoding.ASCII.GetBytes("data"));
     bin.Write(pcm.Length);bin.Write(pcm);
    }
   });
   if(!p.WaitForExit(30000)){p.Kill();throw new TimeoutException();}
   Task.WaitAll(write,output,errors);
   if(p.ExitCode!=0)throw new IOException("Speech check failed.");
   return CleanSpeech(output.Result);
  }
 }
 CancellationTokenSource listeningJob;
 bool checkingSpeech{get{return listeningJob!=null;}}
 byte[] following;
 string fragment="";
 DateTime fragmentUntil;
 void ResetSpeech(){
  fragment="";following=null;
  var job=listeningJob;listeningJob=null;
  if(job!=null)job.Cancel();
 }
 async Task QueueSpeech(WaveInEvent input,byte[] pcm){
  if(input!=mic||DateTime.UtcNow<quietUntil)return;
  if(checkingSpeech){
   // Keep one follow-up while the user waits for the wake chime.
   if(live&&request==null&&pending==null&&following==null)following=pcm;
   return;
  }
  var plan=pending;var action=request;
  int planId=revision;
  bool idle=live&&!Awake;
  if(pcm.Length==0){
   fragment="";
   if(!idle&&plan==null&&action==null){
    if(!live)StopAudio();
    Status(live?"listening":"ready","Try a shorter command");
   }
   return;
  }
  string text;
  var job=new CancellationTokenSource();
  listeningJob=job;
  try{
   if(!idle&&plan==null&&action==null)Status("listening","Recognizing speech…");
   text=await Task.Run(()=>CheckSpeech(pcm,job.Token));
   if(job!=listeningJob||mic!=input||IsDisposed||planId!=revision||plan!=pending||action!=request||DateTime.UtcNow<quietUntil){
    if(job==listeningJob)following=null;
    return;
   }
  }catch{
   if(job!=listeningJob||input!=mic||IsDisposed)return;
   following=null;fragment="";
   if(!live)StopAudio();
   if(plan==null&&action==null)Status(live?"listening":"ready","Speech unavailable","Check the transcribe folder and try again.",true);
   return;
  }finally{
   if(job==listeningJob)listeningJob=null;
   job.Dispose();
  }
  var next=following;following=null;
  if(plan!=null||action!=null){
   if(live)await LiveSpeech(text);
   return;
  }
  if(idle&&text!="hey sky"&&Wake(text)==""){
   if(next!=null)await QueueSpeech(input,next);
   return;
  }
  if(!idle&&live&&!Awake){Idle();return;}
  if(text==""){
   fragment="";
   if(!live)StopAudio();
   Status(live?"listening":"ready","Please repeat");
   return;
  }
  if(fragment!=""&&DateTime.UtcNow<fragmentUntil&&Wake(text)==""&&text!="hey sky"&&
     text!="go to sleep"&&text!="go idle"&&text!="cancel"&&text!="stop"&&Quick(text)==null)
   text=NormalizeWords(fragment+" "+text);
  fragment="";
  string command=Wake(text);
  if(Incomplete(text)&&text!="hey sky"){
   if(command!="")RefreshSession();
   fragment=command!=""?command:text;
   fragmentUntil=DateTime.UtcNow.AddSeconds(6);
   Status("listening","Go ahead");
  }else if(live)await LiveSpeech(text);
  else{StopAudio();await Run(command==""?text:command,true);}
  if(next!=null&&mic==input&&live&&planId==revision&&pending==null&&request==null&&
     (text=="hey sky"||fragment!=""))await QueueSpeech(input,next);
 }
}


using System;
using System.IO;
using System.Threading.Tasks;
using System.Speech.Synthesis;
using NAudio.Wave;

partial class Sky {
 WaveInEvent mic;
 SpeechSynthesizer voice;
 bool live,loading;
 DateTime quietUntil,awakeUntil;
 readonly object audioLock=new object();
 SpeechDecoder recognizer;
 async Task Listen(bool continuous){
  try{
   ShowInputs();
   if(muted){WarnMute();return;}
   loading=true;
   try{recognizer=new SpeechDecoder();}
   catch{Status("ready","Speech unavailable","Extract the entire Sky ZIP again, including app\\transcribe.",true);return;}
   if(voice!=null)voice.SpeakAsyncCancelAll();
   quietUntil=DateTime.MinValue;
   var input=new WaveInEvent{DeviceNumber=selected,WaveFormat=new WaveFormat(16000,16,1),BufferMilliseconds=100,NumberOfBuffers=8};
   mic=input;live=continuous;
   bool suppressed=false;
   int silence=0;
   var filter=new FrontEnd();
   input.DataAvailable+=(sender,e)=>{
    try{
     byte[] pcm=null;
     byte[] cleaned=filter.Process(e.Buffer,e.BytesRecorded);
     double level=Level(e.Buffer,e.BytesRecorded);
     silence=level<0.035?silence+1:0;
     bool silent=silence>=30;

     lock(audioLock){
      if(mic!=input)return;
      if(DateTime.UtcNow>=quietUntil){
       suppressed=false;
       pcm=recognizer.Feed(cleaned);
      }else if(!suppressed){recognizer.Reset();suppressed=true;}
     }
     BeginInvoke(new Action(async delegate{
      if(mic!=input)return;
      Meter(input,level,silent);
      if(pcm==null||mic!=input||DateTime.UtcNow<quietUntil)return;
      try{await QueueSpeech(input,pcm);}
      catch(Exception err){if(mic==input)Status("ready","Voice error",err.Message,true);}
     }));
    }catch{if(IsHandleCreated)BeginInvoke(new Action(()=>MicFailed(input)));}
   };
   input.RecordingStopped+=(s,e)=>{if(mic==input)MicFailed(input);input.Dispose();};
   input.StartRecording();loading=false;
   Status("listening",live?"Idle · Say “Hey Sky”":"Say a command · Tap to stop");
   if(!continuous){
    await Task.Delay(20000);
    if(mic==input&&!checkingSpeech){StopAudio();Status("ready","No command heard","Check the input above. Tap the microphone and say “open calculator” without the wake phrase.");}
   }
  }catch(Exception e){
   StopAudio();Status("ready","Microphone unavailable","Check the default microphone and Windows permissions. "+e.Message,true);
  }finally{loading=false;}
 }
 async Task SpokenDecision(string heard){
  if(heard=="cancel"||heard=="cancel it"||heard=="never mind")await Decide("cancel");
  else if(heard=="run it"||heard=="run it please")await Decide("run it");
 }
 static string Wake(string s){
  foreach(var prefix in new[]{"hey sky ","hey sky, ","hey skye ", "hey skyk "})
   if(s.StartsWith(prefix))return s.Substring(prefix.Length).Trim();
  return "";
 }
 void MicFailed(WaveInEvent input){if(mic!=input)return;StopAudio();Status("ready","Microphone disconnected","Reconnect your microphone and try again.",true);}
 void StopAudio(){
  live=false;ResetSpeech();EndSession();
  var input=mic;
  lock(audioLock){mic=null;if(recognizer!=null){recognizer.Dispose();recognizer=null;}}
  if(input!=null)try{input.StopRecording();}catch{input.Dispose();}
  if(voice!=null)voice.SpeakAsyncCancelAll();
 }
 void Say(string text){
  try{
   if(voice==null)voice=new SpeechSynthesizer();
   voice.SpeakAsyncCancelAll();
   if(live){
    quietUntil=DateTime.MaxValue;
    var prompt=new Prompt(text);
    EventHandler<SpeakCompletedEventArgs> done=null;
    done=(o,e)=>{
     if(e.Prompt!=prompt)return;
     voice.SpeakCompleted-=done;
     if(!e.Cancelled){
      quietUntil=DateTime.UtcNow.AddMilliseconds(250);
      if(IsHandleCreated)BeginInvoke(new Action(()=>{if(live&&sessionClock.Enabled)RefreshSession();}));
     }
    };
    voice.SpeakCompleted+=done;
    voice.SpeakAsync(prompt);
   }else voice.SpeakAsync(text);
  }catch{quietUntil=DateTime.MinValue;}
 }
}


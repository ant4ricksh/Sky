using System;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Sky {
 const int WindowSeconds=30;
 readonly Timer sessionClock=new Timer{Interval=200};
 int shownSeconds=-1;
 bool Awake {get{return live && awakeUntil>DateTime.UtcNow;}}
 void InitSession(){
  sessionClock.Tick+=delegate{TickSession();};
  FormClosed+=delegate{sessionClock.Dispose();};
 }
 void Countdown(int n){
  if(n==shownSeconds)return;
  shownSeconds=n;
  Send(new{type="countdown",seconds=n});
 }
 void RefreshSession(){
  if(!live)return;
  awakeUntil=DateTime.UtcNow.AddSeconds(WindowSeconds);
  Countdown(WindowSeconds);
  sessionClock.Start();
 }
 void EndSession(){
  awakeUntil=DateTime.MinValue;
  sessionClock.Stop();
  Countdown(0);
 }
 void Idle(){
  ResetSpeech();
  EndSession();
  if(pending!=null)ClearPlan();
  if(live)Ready();
 }
 void TickSession(){
  if(!live){EndSession();return;}
  // Don't count time spent executing a task or reading the approval prompt.
  if(checkingSpeech)return;
  if(request!=null||(pending!=null && quietUntil>DateTime.UtcNow)){
   RefreshSession();return;
  }
  int n=(int)Math.Ceiling((awakeUntil-DateTime.UtcNow).TotalSeconds);
  if(n<=0)Idle();else Countdown(n);
 }
 async Task LiveSpeech(string heard){
  if(!Awake && awakeUntil!=DateTime.MinValue && request==null)TickSession();
  string command=Wake(heard);
  if(request!=null){
   if(command=="stop"||command=="cancel"||(Awake&&(heard=="stop"||heard=="cancel")))request.Cancel();
   return;
  }
  if(pending!=null){
   if(heard=="go to sleep"||command=="go to sleep"){Idle();return;}
   await SpokenDecision(command==""?heard:command);
   return;
  }
  if(heard=="hey sky"||heard=="hey skye"||heard=="hey skyk"){
   RefreshSession();
   Status("listening","Go ahead");
   if(!testing)System.Media.SystemSounds.Asterisk.Play();
   return;
  }
  if(command!="")RefreshSession();
  else if(Awake)command=heard;
  else return;
  if(command=="go to sleep"||command=="go idle"){Idle();return;}
  if(!ai && Quick(command)==null){
   Status("listening","Try another command");
   return;
  }
  await Run(command,true);
 }
}

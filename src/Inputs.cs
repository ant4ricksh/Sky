using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using NAudio.Wave;
using NAudio.CoreAudioApi;
partial class Sky {
 DateTime checkAfter;
 int selected=-1;
 string inputPref=Path.Combine(data,"input.txt");
 bool muted;
 string inputName;
 void ShowInputs(int? choose=null){
  var list=new List<string>();
  try{
   var names=new List<string>();
   string standard="Windows default";
   using(var devices=new MMDeviceEnumerator()){
    using(var dev=devices.GetDefaultAudioEndpoint(DataFlow.Capture,Role.Multimedia))standard=dev.FriendlyName;
    foreach(var d in devices.EnumerateAudioEndPoints(DataFlow.Capture,DeviceState.Active))
     using(d)names.Add(d.FriendlyName);
   }
   list.Add("Default · "+standard);
   for(int i=0;i<WaveIn.DeviceCount;i++){
    string shortName=WaveIn.GetCapabilities(i).ProductName;
    list.Add(names.FirstOrDefault(n=>n.StartsWith(shortName))??shortName);
   }
   if(choose.HasValue&&choose.Value>=-1&&choose.Value<list.Count-1){
    selected=choose.Value;
    if(!testing)File.WriteAllText(inputPref,selected<0?"":list[selected+1]);
   }else if(File.Exists(inputPref))selected=Math.Max(-1,list.IndexOf(File.ReadAllText(inputPref))-1);
   else selected=-1;
   inputName=selected<0?standard:list[selected+1];
   muted=InputMuted();
  }catch{selected=-1;muted=false;inputName="Windows default";if(list.Count==0)list.Add(inputName);}
  Send(new{type="inputs",list,selected,muted});
 }
 bool InputMuted(){
  try{
   using(var devices=new MMDeviceEnumerator()){
    foreach(var d in devices.EnumerateAudioEndPoints(DataFlow.Capture,DeviceState.Active))
     using(d)if(d.FriendlyName==inputName)return d.AudioEndpointVolume.Mute;
   }
  }catch{}
  return false;
 }
 void WarnMute(){
  Status("ready","Microphone muted","Unmute your mic in Windows or select another input above. Then tap the mic or Live.",true);
 }
 static double Level(byte[] bytes,int length){
  int peak=0;
  for(int i=0;i+1<length;i+=2)peak=Math.Max(peak,Math.Abs((int)BitConverter.ToInt16(bytes,i)));
  return Math.Min(1,Math.Sqrt(peak/12000.0));
 }
 void Meter(WaveInEvent input,double level,bool silent){
  if(mic!=input||pending!=null||request!=null)return;
  if(silent && DateTime.UtcNow>checkAfter){
   checkAfter=DateTime.UtcNow.AddSeconds(2);
   if(InputMuted()){StopAudio();ShowInputs();WarnMute();return;}
  }
  Send(new{type="meter",level,silent});
 }
}

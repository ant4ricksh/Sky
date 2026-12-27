using System;
using System.Text.RegularExpressions;
partial class Sky {
 // Per-stream filtering and level control. The Windows mixer is never modified.
 sealed class FrontEnd{
  double lastIn,lastOut,gain=1,noise=22;
  readonly double[] filtered=new double[320];
  public byte[] Process(byte[] input,int count){
   var result=new byte[count];
   for(int start=0;start<count;start+=640){
    int n=Math.Min(320,(count-start)/2);
    if(n==0)break;
    double energy=0,peak=0;
    // A 75 Hz high pass rejects low frequency rumble and DC.
    for(int i=0;i<n;i++){
     double sample=BitConverter.ToInt16(input,start+2*i);
     lastOut=.971*(lastOut+sample-lastIn);lastIn=sample;
     filtered[i]=lastOut;energy+=lastOut*lastOut;peak=Math.Max(peak,Math.Abs(lastOut));
    }
    double rms=Math.Sqrt(energy/n);
    bool voiced=rms>Math.Max(25,2.55*noise);
    noise+=((rms<noise)?.08:.002)*(Math.Min(rms,3*noise+20)-noise);
    noise=Math.Max(5,Math.Min(noise,550));
    double goal=voiced?Math.Max(1,Math.Min(10,2350/(rms+1))):1;
    double end=gain+(goal-gain)*(voiced?.3:.065);
    double cap=30000/Math.Max(1,peak);
    for(int i=0;i<n;i++){
     double g=Math.Min(cap,gain+(end-gain)*(i+1)/n);
     int sample=(int)Math.Round(filtered[i]*g);
     result[start+2*i]=(byte)sample;result[start+2*i+1]=(byte)(sample>>8);
    }
    gain=Math.Min(end,cap);
   }
   return result;
  }
 }
 static string NormalizeWords(string text){
  text=Regex.Replace(text,@"^(hey sky|hey skye|hey skyk)[, !.]*\b","hey sky ").Trim();
  text=Regex.Replace(text,@"^(hey sky )?(?:please |can you |could you |would you )+(?=(?:open|launch|start|search|look up|show|play|write)\b)","$1");
  text=Regex.Replace(text,@"\s+please$","");
  if(text.StartsWith("hey sky opened ")){
   var corrected="open "+text.Substring("hey sky opened ".Length);
   if(Quick(corrected)!=null)text="hey sky "+corrected;
  }
  text=Regex.Replace(text,@"\b(open|launch|start|search) (you to|you too|you tube|youtube)(?= for |$)","$1 youtube");
  return text;
 }
 static bool Incomplete(string s){
  return Regex.IsMatch(s,@"\b(open|launch|start|search|look up|find|for|then|and|in|on|write|code for|play|please|could you|can you|ask)$");
 }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

partial class Sky {
 // The speech detector has no vocabulary. A word can reach Whisper even
 // when it is not in an English dictionary or occurs after a quiet onset.
 sealed class SpeechDecoder : IDisposable {
  const string Dll="whisper.dll";
  [StructLayout(LayoutKind.Sequential)]
  struct Options { public int threads,gpu,device; }
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
  static extern IntPtr LoadLibraryEx(string path,IntPtr file,uint flags);
  [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)]
  static extern IntPtr whisper_vad_init_from_file_with_params(byte[] path,Options options);
  [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)]
  [return:MarshalAs(UnmanagedType.I1)]
  static extern bool whisper_vad_detect_speech(IntPtr context,float[] audio,int count);
  [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)]
  static extern int whisper_vad_n_probs(IntPtr context);
  [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)]
  static extern IntPtr whisper_vad_probs(IntPtr context);
  [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)]
  static extern void whisper_vad_free(IntPtr context);
  static readonly string dir=Path.Combine(root,"transcribe");
  // Load only the bundled library and its dependencies, once per process.
  static readonly IntPtr library=LoadLibraryEx(Path.Combine(dir,Dll),IntPtr.Zero,0x1100);
  IntPtr context;
  readonly float[] history=new float[10240],scores=new float[20];
  readonly Queue<byte[]> chunks=new Queue<byte[]>();
  int bytes,quietMs,voiceMs;
  bool overflow;
  public SpeechDecoder(){
   if(library==IntPtr.Zero||!File.Exists(Path.Combine(dir,"small.en.bin"))||
      !File.Exists(Path.Combine(dir,"whisper-cli.exe")))throw new IOException("Missing speech files.");
   var path=Encoding.UTF8.GetBytes(Path.Combine(dir,"silero.bin")+"\0");
   context=whisper_vad_init_from_file_with_params(path,new Options{threads=1});
   if(context==IntPtr.Zero)throw new IOException("Silero failed to load.");
  }
  public void Dispose(){
   if(context!=IntPtr.Zero){whisper_vad_free(context);context=IntPtr.Zero;}
  }
  public void Reset(){
   chunks.Clear();bytes=quietMs=voiceMs=0;overflow=false;
   Array.Clear(history,0,history.Length);
  }
  bool Speaking(byte[] frame){
   int n=Math.Min(history.Length,frame.Length/2);
   Array.Copy(history,n,history,0,history.Length-n);
   int peak=0;
   for(int i=0;i<n;i++){
    int sample=BitConverter.ToInt16(frame,frame.Length-2*(n-i));
    history[history.Length-n+i]=sample/32768f;
    peak=Math.Max(peak,Math.Abs(sample));
   }
   if(peak<24)return false;
   // Silero evaluates 32 ms windows. Keep context but score only new audio.
   if(!whisper_vad_detect_speech(context,history,history.Length))throw new IOException("Speech detection failed.");
   int count=whisper_vad_n_probs(context);
   if(count<1||count>scores.Length)throw new IOException("Invalid speech scores.");
   Marshal.Copy(whisper_vad_probs(context),scores,0,count);
   for(int i=Math.Max(0,count-(n+511)/512);i<count;i++)
    if(scores[i]>=(voiceMs>0?.32f:.52f))return true;
   return false;
  }
  // Feed 100 ms microphone buffers. Retain 400 ms before the first
  // detected syllable. A long recording is rejected, never executed in parts.
  public byte[] Feed(byte[] frame){
   if(frame.Length<2)return null;
   bool speech=Speaking(frame);
   int ms=frame.Length/32;
   if(speech){voiceMs+=ms;quietMs=0;}else quietMs+=ms;
   if(!overflow){
    chunks.Enqueue(frame);bytes+=frame.Length;
    if(voiceMs==0)while(bytes>12800)bytes-=chunks.Dequeue().Length;
    if(bytes>800000){chunks.Clear();overflow=true;}
   }
   if(voiceMs==0||quietMs<700)return null;
   byte[] result=null;
   if(overflow)result=new byte[0];
   else if(voiceMs>=200){
    result=new byte[bytes];int pos=0;
    foreach(var part in chunks){Buffer.BlockCopy(part,0,result,pos,part.Length);pos+=part.Length;}
   }
   Reset();
   return result;
  }
 }
}

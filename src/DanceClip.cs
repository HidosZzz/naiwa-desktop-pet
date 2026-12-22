using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

namespace NaiLongDesktop {
 sealed class DanceClip : IDisposable {
  readonly string path;
  readonly int width,height,rate;
  readonly int[] offsets;
  readonly int maxRecord;
  FileStream frames;
  byte[] compressed;
  Bitmap image;
  int shown=-1;

  public int Count {get{return offsets.Length-1;}}
  public double Duration {get{return Count/(double)rate;}}

  public DanceClip(string path) {
   this.path=path;
   using(var stream=File.OpenRead(path)) using(var header=new BinaryReader(stream)) {
    if(header.ReadUInt32()!=0x32444c4e)throw new InvalidDataException("Invalid dance frame file.");
    width=header.ReadInt32();height=header.ReadInt32();rate=header.ReadInt32();
    int count=header.ReadInt32();
    if(width!=264||height!=469||rate!=30||count<1||count>1800)
     throw new InvalidDataException("Invalid dance frame dimensions or timing.");
    offsets=new int[count+1];
    for(int i=0;i<offsets.Length;i++)offsets[i]=header.ReadInt32();
    if(offsets[0]!=stream.Position||offsets[count]!=stream.Length)
     throw new InvalidDataException("Missing dance frame data.");
    for(int i=0;i<count;i++) {
     int length=offsets[i+1]-offsets[i];
     if(length<=0||length>width*height*4+4096)throw new InvalidDataException("Invalid dance frame size.");
     maxRecord=Math.Max(maxRecord,length);
    }
   }
  }

  public int FrameAt(double seconds) {
   return Math.Max(0,Math.Min(Count-1,(int)Math.Floor(seconds*rate+1e-7)));
  }

  public Bitmap Draw(double seconds) {
   int frame=FrameAt(seconds);
   if(frame==shown)return image;
   if(image==null) {
    frames=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,4096,FileOptions.RandomAccess);
    compressed=new byte[maxRecord];
    image=new Bitmap(width,height,PixelFormat.Format32bppPArgb);
   }
   int length=offsets[frame+1]-offsets[frame];
   frames.Position=offsets[frame];
   ReadExactly(frames,compressed,length);
   BitmapData destination=image.LockBits(new Rectangle(0,0,width,height),ImageLockMode.WriteOnly,image.PixelFormat);
   try {
    if(destination.Stride!=width*4)throw new InvalidDataException("Unexpected dance bitmap stride.");
    int bytes=width*height*4,decoded;
    if(RtlDecompressBuffer(2,destination.Scan0,bytes,compressed,length,out decoded)!=0||decoded!=bytes)
     throw new InvalidDataException("Corrupt dance frame.");
   }
   finally {image.UnlockBits(destination);}
   shown=frame;
   return image;
  }

  static void ReadExactly(Stream stream,byte[] buffer,int length) {
   for(int read=0;read<length;) {
    int next=stream.Read(buffer,read,length-read);
    if(next==0)throw new EndOfStreamException("Incomplete dance frame.");
    read+=next;
   }
  }

  public void Dispose() {
   if(image!=null){image.Dispose();image=null;}
   if(frames!=null){frames.Dispose();frames=null;}
   shown=-1;compressed=null;
  }
  [DllImport("ntdll.dll")]
  static extern int RtlDecompressBuffer(ushort format,IntPtr destination,int bytes,byte[] packed,int length,out int decoded);
 }

 sealed class DanceAudio : IDisposable {
  const string Device="nailong_dance";
  readonly string path;
  bool open;
  public bool Available {get{return open;}}

  public DanceAudio(string path) {this.path=path;}

  public bool PlayFrom(double seconds) {
   Stop();
   if(!open) {
    if(Command("open \""+path+"\" type waveaudio alias "+Device)!=0)return false;
    open=true;
    if(Command("set "+Device+" time format milliseconds")!=0){Dispose();return false;}
   }
   int offset=(int)(seconds*1000);
   if(Command("play "+Device+" from "+offset.ToString(CultureInfo.InvariantCulture))==0)return true;
   Dispose();return false;
  }

  public void Stop(){if(open)Command("stop "+Device);}
  public void Dispose(){if(open){Command("close "+Device);open=false;}}

  static uint Command(string command){return mciSendString(command,IntPtr.Zero,0,IntPtr.Zero);}

  [DllImport("winmm.dll",EntryPoint="mciSendStringW",CharSet=CharSet.Unicode)]
  static extern uint mciSendString(string command,IntPtr result,uint size,IntPtr window);
 }
}

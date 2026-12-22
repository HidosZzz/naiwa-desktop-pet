using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

namespace NaiLongDesktop {
 // Normal desk poses share one eye image so changing the hands cannot change the gaze.
 sealed class DeskGaze {
  const int PatchLeft=134,PatchTop=23,PatchWidth=183,PatchHeight=87;
  struct Eye {
   public float X,Y,RadiusX,RadiusY,PupilX,PupilY,PupilRadiusX,PupilRadiusY;
  }
  readonly int[] pixels=new int[PatchWidth*PatchHeight];
  readonly Eye left,right;

  public DeskGaze(FileStream atlas,int width,long offset=0) {
   byte[] row=new byte[PatchWidth*4];
   for(int y=0;y<PatchHeight;y++) {
    atlas.Position=offset+((long)(PatchTop+y)*width+PatchLeft)*4;
    for(int read=0;read<row.Length;) {
     int count=atlas.Read(row,read,row.Length-read);
     if(count==0)throw new EndOfStreamException("Missing idle eyes in "+atlas.Name);
     read+=count;
    }
    Buffer.BlockCopy(row,0,pixels,y*row.Length,row.Length);
   }
   left=MeasureEye(162,197);
   right=MeasureEye(247,278);
  }

  int At(int x,int y) {return (y-PatchTop)*PatchWidth+x-PatchLeft;}
  static int Value(int pixel) {
   return Math.Max(pixel&255,Math.Max((pixel>>8)&255,(pixel>>16)&255));
  }
  int RimDistance(int x,int y,int dx,int dy,int start) {
   for(int i=start;i<23;i++) {
    int at=At(x+i*dx,y+i*dy);
    if(Value(pixels[at])>=216&&Value(pixels[at+dy*PatchWidth+dx])>=216)return i;
   }
   return 23;
  }
  Eye MeasureEye(int start,int end) {
   int count=0,sumX=0,sumY=0,minX=end,maxX=start,minY=80,maxY=47;
   for(int y=47;y<80;y++)for(int x=start;x<end;x++) {
    int pixel=pixels[At(x,y)];
    if((uint)pixel>>24<=245||Value(pixel)>=70)continue;
    count++;sumX+=x;sumY+=y;
    minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);
    minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);
   }
   if(count<85||count>285||maxX-minX>18||maxY-minY>22)return default(Eye);
   float px=(float)sumX/count,py=(float)sumY/count;
   int cx=(int)Math.Round(px),cy=(int)Math.Round(py);
   int x0=cx-RimDistance(cx,cy,-1,0,10),x1=cx+RimDistance(cx,cy,1,0,10);
   int y0=cy-RimDistance(cx,cy,0,-1,13),y1=cy+RimDistance(cx,cy,0,1,13);
   return new Eye{X=(x0+x1)*.5f,Y=(y0+y1)*.5f,RadiusX=Math.Min(16,(x1-x0)*.5f-1.5f),RadiusY=Math.Min(18,(y1-y0)*.5f-1.5f),
    PupilX=px,PupilY=py,PupilRadiusX=(maxX-minX+1)*.5f+.35f,PupilRadiusY=(maxY-minY+1)*.5f+.35f};
  }
  static uint Blend(uint a,uint b,int t) {
   uint u=(uint)(256-t),v=(uint)t;
   return ((((a&0xff00ff)*u+(b&0xff00ff)*v)>>8)&0xff00ff)
       | (((((a>>8)&0xff00ff)*u+((b>>8)&0xff00ff)*v))&0xff00ff00);
  }
  public void Draw(BitmapData bitmap,float lookX,float lookY,float blink) {
   DrawEye(bitmap,left,lookX,lookY,blink);
   DrawEye(bitmap,right,lookX,lookY,blink);
  }

  unsafe void DrawEye(BitmapData bitmap,Eye eye,float lookX,float lookY,float blink) {
   if(eye.RadiusX==0)return;
   float travelX=eye.RadiusX-eye.PupilRadiusX-.45f,travelY=eye.RadiusY-eye.PupilRadiusY-.45f;
   if(travelX<=0||travelY<=0)return;
   float norm=Math.Max(1,(float)Math.Sqrt(lookX*lookX+lookY*lookY));
   float pupilX=eye.X+.97f*travelX*lookX/norm,pupilY=eye.Y+.97f*travelY*lookY/norm;
   float dx=pupilX-eye.PupilX,dy=pupilY-eye.PupilY;
   float centerX=(pupilX-eye.X)/eye.RadiusX,centerY=(pupilY-eye.Y)/eye.RadiusY;
   const float fadeStart=1.22f,fadeEnd=1.68f;
   float reach=(float)Math.Sqrt(fadeEnd);
   for(int y=(int)Math.Ceiling(eye.Y-reach*eye.RadiusY);y<=eye.Y+reach*eye.RadiusY;y++) {
    uint* row=(uint*)((byte*)bitmap.Scan0+y*bitmap.Stride);
    float v=(y-eye.Y)/eye.RadiusY;
    for(int x=(int)Math.Ceiling(eye.X-reach*eye.RadiusX);x<=eye.X+reach*eye.RadiusX;x++) {
     float u=(x-eye.X)/eye.RadiusX;
     float radius=u*u+v*v;
     if(radius>=fadeEnd)continue;
     uint color=(uint)pixels[At(x,y)];
     if(radius<1) {
      float px=(x-pupilX)/eye.PupilRadiusX,py=(y-pupilY)/eye.PupilRadiusY;
      float pupilDistance=px*px+py*py;
      float movement=1;
      if(pupilDistance>1){
       float pupilEdge=1/(float)Math.Sqrt(pupilDistance);
       float rim=HitEllipse(centerX,centerY,u-centerX,v-centerY);
       // Stretch the iris between the moving pupil edge and the fixed outer rim.
       movement=Math.Max(0,Math.Min(1,(rim-1)/Math.Max(.001f,rim-pupilEdge)));
      }
      float sx=x-dx*movement,sy=y-dy*movement;
      int ix=(int)sx,iy=(int)sy,n=At(ix,iy),tx=(int)((sx-ix)*256),ty=(int)((sy-iy)*256);
      color=Blend(Blend((uint)pixels[n],(uint)pixels[n+1],tx),
       Blend((uint)pixels[n+PatchWidth],(uint)pixels[n+PatchWidth+1],tx),ty);
     }
     if(blink>0&&radius<1.12f)color=CloseLids(color,u,v,radius,blink);
     if(radius<=fadeStart){row[x]=color;continue;}
     // Feather the surrounding skin without extending the pose's outline.
     if((color>>24)<245||(row[x]>>24)<245)continue;
     float weight=(fadeEnd-radius)/(fadeEnd-fadeStart);
     row[x]=Blend(row[x],color,(int)(256*weight*weight*(3-2*weight)));
    }
   }
  }
  static float Unit(float x){return Math.Max(0,Math.Min(1,x));}
  static uint CloseLids(uint open,float u,float v,float radius,float blink) {
   // The upper lid does most of the work. Both lids meet on a shallow curve.
   float seam=.15f-.11f*u*u;
   float upper=-1.21f+(1.21f+seam)*blink;
   float lower=1.19f+(seam-1.19f)*blink;
   float rim=Unit((1.12f-radius)/.20f);
   float covered=Math.Max(Unit((upper-v)*16+.5f),Unit((v-lower)*16+.5f));
   if(blink>=.98f)covered=1;
   float distance=Math.Min(Math.Abs(v-upper),Math.Abs(v-lower));
   float crease=Unit(1-distance*12)*Unit(blink*3);
   float light=1-Unit(u*u*.62f+(v+.40f)*(v+.40f)*.46f);
   int r=(int)(128+51*light-61*crease);
   int g=(int)(121+47*light-58*crease);
   int b=(int)(64+30*light-33*crease);
   uint lid=0xff000000u|((uint)r<<16)|((uint)g<<8)|(uint)b;
   return Blend(open,lid,(int)(256*covered*rim));
  }
  static float HitEllipse(float x,float y,float dx,float dy) {
   float a=dx*dx+dy*dy,b=x*dx+y*dy,c=x*x+y*y-1;
   return Math.Max(0,((float)Math.Sqrt(Math.Max(0,b*b-a*c))-b)/a);
  }
 }

 sealed class ArtPuppet : IDisposable {
  readonly int width,height;
  readonly int[] pixels;
  readonly Bitmap result;
  DeskGaze gaze;

  public ArtPuppet(int width,int height) {
   this.width=width;this.height=height;
   pixels=new int[width*height];
   result=new Bitmap(width,height,PixelFormat.Format32bppPArgb);
  }
  public void Load(FileStream source,long offset,byte[] buffer,DeskGaze gaze) {
   source.Position=offset;
   int length=pixels.Length*4;
   for(int position=0;position<length;) {
    int count=source.Read(buffer,0,Math.Min(buffer.Length,length-position));
    if(count==0)throw new EndOfStreamException("Missing pose pixels in "+source.Name);
    Buffer.BlockCopy(buffer,0,pixels,position,count);
    position+=count;
   }
   this.gaze=gaze;
  }
  public Bitmap Draw(float lookX,float lookY,float blink) {
   BitmapData data=result.LockBits(new Rectangle(0,0,width,height),ImageLockMode.WriteOnly,result.PixelFormat);
   try {
    Marshal.Copy(pixels,0,data.Scan0,pixels.Length);
    if(gaze!=null)gaze.Draw(data,lookX,lookY,blink);
   } finally {result.UnlockBits(data);}
   return result;
  }
  public void Dispose(){result.Dispose();}
 }

 sealed class SelectedCharacter : IDisposable {
  const int DeskWidth=440,DeskHeight=248;
  internal const int OriginalDeskCount=(int)DeskPose.Listening;
  const int DeskFrameBytes=DeskWidth*DeskHeight*4;
  sealed class Slot {
   public readonly ArtPuppet Puppet;
   public DeskPose Pose=(DeskPose)(-1);
   public bool FeetDown;
   public long Seen;
   public Slot(){Puppet=new ArtPuppet(DeskWidth,DeskHeight);}
  }
  readonly DanceClip dance;
  readonly FileStream atlas,variants;
  readonly DeskGaze gaze,seatedIdleGaze,seatedMouseGaze;
  readonly Slot[] slots=new Slot[2];
  readonly byte[] buffer=new byte[32768];
  long sequence;
  readonly Dictionary<DeskPose,PointF[]> contacts = new Dictionary<DeskPose,PointF[]>();
  Bitmap combinedDesk;
  public int Count { get {return dance.Count;} }
  public double DanceDuration {get{return dance.Duration;}}
  public int DeskCount { get {return Enum.GetValues(typeof(DeskPose)).Length;} }
  public SelectedCharacter(string dir) {
   string atlasPath=Path.Combine(dir,"desk-runtime.bgra");
   string variantPath=Path.Combine(dir,"desk-variants.bgra");
   if(new FileInfo(atlasPath).Length!=(long)OriginalDeskCount*DeskFrameBytes ||
      new FileInfo(variantPath).Length!=(2L*DeskCount-OriginalDeskCount)*DeskFrameBytes)
    throw new InvalidDataException("Desk texture table size does not match the key map.");
   atlas=File.OpenRead(atlasPath);
   variants=File.OpenRead(variantPath);
   gaze=new DeskGaze(atlas,DeskWidth);
   long seatedStart=(long)(DeskCount-OriginalDeskCount)*DeskFrameBytes;
   seatedIdleGaze=new DeskGaze(variants,DeskWidth,seatedStart);
   seatedMouseGaze=new DeskGaze(variants,DeskWidth,seatedStart+DeskFrameBytes);
   dance=new DanceClip(Path.Combine(dir,"dance.frames"));
   foreach(string line in File.ReadAllLines(Path.Combine(dir,"key-contacts.csv"))) {
    string[] values=line.Split(',');
    DeskPose pose=(DeskPose)Enum.Parse(typeof(DeskPose),values[0]);
    PointF[] rim=new PointF[4];
    for(int i=0;i<rim.Length;i++) rim[i]=new PointF(Parse(values[3+i*2]),Parse(values[4+i*2]));
    contacts.Add(pose,rim);
   }
  }
  static float Parse(string value) { return float.Parse(value,CultureInfo.InvariantCulture); }
  public Bitmap Dance(double t){return dance.Draw(t);}
  public int DanceFrameAt(double t){return dance.FrameAt(t);}
  public void ReleaseDance(){dance.Dispose();}
  public static bool SupportsBlink(DeskPose pose) {
   return (int)pose<OriginalDeskCount&&pose!=DeskPose.PointAtViewer&&pose!=DeskPose.Laugh&&
    pose!=DeskPose.Backspace&&pose!=DeskPose.Delete;
  }
  public Bitmap Desk(DeskPose pose, float gazeX, float gazeY, bool feetDown=false,float blink=0) {
   int target=0;
   for(int i=0;i<slots.Length;i++) {
    if(slots[i]!=null && slots[i].Pose==pose && slots[i].FeetDown==feetDown) {
     slots[i].Seen=++sequence;
     return slots[i].Puppet.Draw(gazeX,gazeY,blink);
    }
    if(slots[i]==null || (slots[target]!=null && slots[i].Seen<slots[target].Seen))target=i;
   }
   Slot slot=slots[target]??(slots[target]=new Slot());
   slot.Pose=(DeskPose)(-1);
   int frame=(int)pose;
   bool followsGaze=SupportsBlink(pose);
   FileStream source=atlas;
   if(feetDown || frame>=OriginalDeskCount) {
    source=variants;
    frame=feetDown?DeskCount-OriginalDeskCount+frame:frame-OriginalDeskCount;
   }
   DeskGaze frameGaze=followsGaze?gaze:null;
   if(feetDown&&pose==DeskPose.Idle)frameGaze=seatedIdleGaze;
   if(feetDown&&pose>=DeskPose.MouseMove&&pose<=DeskPose.MouseMiddle)frameGaze=seatedMouseGaze;
   slot.Puppet.Load(source,(long)frame*DeskFrameBytes,buffer,frameGaze);
   slot.Pose=pose;
   slot.FeetDown=feetDown;
   slot.Seen=++sequence;
   return slot.Puppet.Draw(gazeX,gazeY,blink);
  }
  public Bitmap Desk(DeskPose pose, DeskPose together, float gazeX, float gazeY, bool feetDown=false,float blink=0) {
   Bitmap primary=Desk(pose,gazeX,gazeY,feetDown,blink);
   // Both arms are already committed in the shushing deletion artwork.
   if(pose==DeskPose.Backspace||pose==DeskPose.Delete)return primary;
   PointF[] first, second;
   if(!contacts.TryGetValue(pose,out first) || !contacts.TryGetValue(together,out second)) return primary;
   if(combinedDesk==null)combinedDesk=new Bitmap(primary.Width,primary.Height,PixelFormat.Format32bppPArgb);

   PointF[] firstRim=VisibleRim(primary,first);
   PointF[] secondRim=VisibleRim(primary,second);
   using(Graphics g=Graphics.FromImage(combinedDesk)) {
    g.CompositingMode=CompositingMode.SourceCopy;
    g.DrawImageUnscaled(primary,0,0);
    g.CompositingMode=CompositingMode.SourceOver;
    g.SmoothingMode=SmoothingMode.AntiAlias;
    using(Pen mark=new Pen(Color.FromArgb(220,187,209,97),1.45f)) {
     for(int i=0;i<firstRim.Length;i+=2)g.DrawLine(mark,firstRim[i],firstRim[i+1]);
     for(int i=0;i<secondRim.Length;i+=2)g.DrawLine(mark,secondRim[i],secondRim[i+1]);
    }
   }
   return combinedDesk;
  }

  static PointF[] VisibleRim(Bitmap desk,PointF[] rim) {
   // Sample the lower edge and leave any section covered by skin untouched.
   PointF left=rim[0],right=rim[1];
   float y=left.Y*desk.Height;
   int row=(int)Math.Round(y);
   float lastX=left.X*desk.Width, limit=right.X*desk.Width;
   var segments=new List<PointF>();
   int start=-1;
   for(int x=(int)Math.Ceiling(lastX);x<=(int)Math.Floor(limit);x++) {
    Color pixel=desk.GetPixel(x,row);
    bool visible=pixel.A>=200 && pixel.R>=190 && pixel.R-pixel.G<=33 && pixel.G-pixel.B<=29;
    if(visible && start<0)start=x;
    if(!visible && start>=0) {
     if(x-start>1){segments.Add(new PointF(start,y));segments.Add(new PointF(x-1,y));}
     start=-1;
    }
   }
   if(start>=0 && limit-start>1){segments.Add(new PointF(start,y));segments.Add(new PointF(limit,y));}
   return segments.ToArray();
  }

  public void Dispose() {
   if(combinedDesk!=null)combinedDesk.Dispose();
   foreach(Slot slot in slots)if(slot!=null)slot.Puppet.Dispose();
   dance.Dispose();
   atlas.Dispose();
   variants.Dispose();
  }
 }
}

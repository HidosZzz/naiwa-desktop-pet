using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;

namespace NaiLongDesktop {
 sealed class GlassesAccessory : IDisposable {
  struct Eyes {
   public readonly PointF Left,Right;
   public Eyes(float lx,float ly,float rx,float ry) {
    Left=new PointF(lx,ly);Right=new PointF(rx,ry);
   }
  }

  static readonly Eyes DefaultDesk=new Eyes(181,60,261,64);
  // Landmarks on the source frame after cropping out the background and lenses.
  static readonly Eyes Reference=new Eyes(148,138,429,116);
  readonly Bitmap rim;
  readonly Eyes[] dance;
  readonly Dictionary<DeskPose,Eyes> seated=new Dictionary<DeskPose,Eyes>();

  public GlassesAccessory(string directory,int frameCount) {
   string[] lines=File.ReadAllLines(Path.Combine(directory,"glasses-dance.csv"));
   if(lines.Length!=frameCount)throw new InvalidDataException("Missing dance glasses landmarks.");
   dance=new Eyes[frameCount];
   for(int i=0;i<lines.Length;i++) {
    string[] row=lines[i].Split(',');
    if(row.Length!=4)throw new InvalidDataException("Invalid dance glasses landmarks.");
    dance[i]=new Eyes(Parse(row[0]),Parse(row[1]),Parse(row[2]),Parse(row[3]));
   }
   foreach(string line in File.ReadAllLines(Path.Combine(directory,"glasses-seated.csv"))) {
    string[] row=line.Split(',');
    if(row.Length!=5)throw new InvalidDataException("Invalid seated glasses landmarks.");
    var pose=(DeskPose)Enum.Parse(typeof(DeskPose),row[0]);
    seated.Add(pose,new Eyes(Parse(row[1]),Parse(row[2]),Parse(row[3]),Parse(row[4])));
   }
   rim=new Bitmap(Path.Combine(directory,"glasses-rim.png"));
  }

  static float Parse(string x) { return float.Parse(x,CultureInfo.InvariantCulture); }

  static Eyes DeskEyes(DeskPose pose) {
   switch(pose) {
    case DeskPose.Delete: case DeskPose.Backspace: return new Eyes(179,64,259,64);
    case DeskPose.PointAtViewer: return new Eyes(182,59,255,59);
    case DeskPose.Laugh: return new Eyes(180,93,259,93);
    case DeskPose.Listening: return new Eyes(243,93,282,99);
    case DeskPose.Thinking: return new Eyes(154,56,219,37);
    case DeskPose.Grass: return new Eyes(164,52,227,41);
    case DeskPose.SideEye: return new Eyes(166,61,226,49);
    case DeskPose.HandSigns: return new Eyes(165,43,232,32);
    case DeskPose.CrossedArms: return new Eyes(162,51,221,42);
    case DeskPose.Fist: return new Eyes(160,72,215,83);
    default: return DefaultDesk;
   }
  }

  public void DrawDesk(Graphics g,RectangleF destination,DeskPose pose,bool feetDown) {
   Eyes eyes;
   if(feetDown&&pose>=DeskPose.MouseMove&&pose<=DeskPose.MouseMiddle)pose=DeskPose.MouseMove;
   if(!feetDown || !seated.TryGetValue(pose,out eyes))eyes=DeskEyes(pose);
   Draw(g,destination,440,248,eyes,.18f);
  }

  public void DrawDance(Graphics g,RectangleF destination,int frame) {
   PointF[] hand=ForegroundHand(frame);
   if(hand==null) {
    Draw(g,destination,264,469,dance[frame],.08f);
    return;
   }
   GraphicsState state=g.Save();
   using(var foreground=new GraphicsPath()) {
    for(int i=0;i<hand.Length;i++)
     hand[i]=new PointF(destination.X+hand[i].X*destination.Width/264,
      destination.Y+hand[i].Y*destination.Height/469);
    foreground.AddPolygon(hand);
    g.SetClip(foreground,CombineMode.Exclude);
    Draw(g,destination,264,469,dance[frame],.08f);
   }
   g.Restore(state);
  }

  // The original dance is a flattened sprite. In these five frames the
  // foreground hand crosses the eyes, so keep the rim behind it.
  static PointF[] ForegroundHand(int frame) {
   switch(frame) {
    case 161: return Outline(116,120,128,111,145,107,152,101,168,105,185,112,190,132,112,136);
    case 162: case 163:
     return Outline(80,121,100,103,123,92,149,79,161,76,176,80,176,94,168,102,156,99,149,105,138,113,117,128,83,140);
    case 273: return Outline(112,126,127,117,144,113,152,108,169,110,188,118,192,133,112,141);
    case 274: return Outline(81,112,100,99,126,91,150,82,173,79,181,85,179,97,170,105,160,106,151,112,136,121,102,132,80,142);
    default:return null;
   }
  }

  static PointF[] Outline(params float[] coords) {
   var points=new PointF[coords.Length/2];
   for(int i=0;i<points.Length;i++)points[i]=new PointF(coords[i*2],coords[i*2+1]);
   return points;
  }

  void Draw(Graphics g,RectangleF view,int width,int height,Eyes eyes,float minVerticalScale) {
   float sx=Reference.Right.X-Reference.Left.X,sy=Reference.Right.Y-Reference.Left.Y;
   float tx=eyes.Right.X-eyes.Left.X,ty=eyes.Right.Y-eyes.Left.Y;
   float sourceDistance=(float)Math.Sqrt(sx*sx+sy*sy);
   float targetDistance=(float)Math.Sqrt(tx*tx+ty*ty);
   float h=targetDistance/sourceDistance,v=Math.Max(h,minVerticalScale);
   PointF[] corners={
    Map(0,0,view,width,height,eyes,sx,sy,tx,ty,sourceDistance,targetDistance,h,v),
    Map(rim.Width,0,view,width,height,eyes,sx,sy,tx,ty,sourceDistance,targetDistance,h,v),
    Map(0,rim.Height,view,width,height,eyes,sx,sy,tx,ty,sourceDistance,targetDistance,h,v)
   };
   g.DrawImage(rim,corners);
  }

  static PointF Map(float x,float y,RectangleF view,int width,int height,Eyes eyes,
   float sx,float sy,float tx,float ty,float sourceDistance,float targetDistance,float h,float v) {
   x-=Reference.Left.X;y-=Reference.Left.Y;
   float along=(x*sx+y*sy)/sourceDistance*h;
   float across=(y*sx-x*sy)/sourceDistance*v;
   float px=eyes.Left.X+(along*tx-across*ty)/targetDistance;
   float py=eyes.Left.Y+(along*ty+across*tx)/targetDistance;
   return new PointF(view.Left+px*view.Width/width,view.Top+py*view.Height/height);
  }

  public void Dispose(){rim.Dispose();}
 }
}

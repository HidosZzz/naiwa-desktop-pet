using System.Drawing;

namespace NaiLongDesktop {
 sealed class PetReaction {
  enum Stage { None, Pressed, WaitingForExit, Laughing }
  Stage stage;
  Point releasePoint;
  double pointUntil,laughUntil;

  public bool Active { get { return stage!=Stage.None; } }

  public void Press(double now) {
   stage=Stage.Pressed;
   pointUntil=now+.15;
  }

  public void Release(Point pointer) {
   if(stage!=Stage.Pressed)return;
   releasePoint=pointer;
   stage=Stage.WaitingForExit;
  }

  public void Cancel() {stage=Stage.None;}

  public DeskPose At(double now,Point pointer,bool inside) {
   if(stage==Stage.Pressed)return DeskPose.PointAtViewer;
   if(stage==Stage.WaitingForExit) {
    int dx=pointer.X-releasePoint.X,dy=pointer.Y-releasePoint.Y;
    if(inside||now<pointUntil||dx*dx+dy*dy<16)return DeskPose.PointAtViewer;
    stage=Stage.Laughing;
    laughUntil=now+1.1;
   }
   if(stage==Stage.Laughing && now<laughUntil)return DeskPose.Laugh;
   stage=Stage.None;
   return DeskPose.Idle;
  }
 }
}

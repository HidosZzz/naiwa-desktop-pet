using System;

namespace NaiLongDesktop {
 sealed class TypingSurprises {
  public static readonly DeskPose[] Choices = {
   DeskPose.Listening, DeskPose.Thinking, DeskPose.Grass, DeskPose.SideEye,
   DeskPose.HandSigns, DeskPose.CrossedArms, DeskPose.Fist
  };

  readonly Random random;
  readonly DeskPose[] bag = (DeskPose[])Choices.Clone();
  int next = Choices.Length;
  int remaining;
  double nextAllowed, starts, ends;
  DeskPose previous;
  DeskPose pending;

  public TypingSurprises(Random random) {
   this.random=random;
   remaining=random.Next(5,10);
  }

  public void Typing(double now) {
   if(--remaining>0 || now<nextAllowed) {
    remaining=Math.Max(0,remaining);
    return;
   }
   if(next==bag.Length)Shuffle();
   pending=previous=bag[next++];
   starts=now+.06;
   ends=starts+.48+random.NextDouble()*.22;
   nextAllowed=ends+1.8+random.NextDouble()*1.4;
   remaining=random.Next(5,10);
  }

  void Shuffle() {
   for(int i=bag.Length-1;i>0;i--) {
    int j=random.Next(i+1);
    DeskPose item=bag[i];bag[i]=bag[j];bag[j]=item;
   }
   if(bag[0]==previous) {
    int j=random.Next(1,bag.Length);
    bag[0]=bag[j];bag[j]=previous;
   }
   next=0;
  }

  public DeskPose At(double now) {
   return now>=starts&&now<ends?pending:DeskPose.Idle;
  }

  public void Cancel() { pending=DeskPose.Idle; }
 }
}

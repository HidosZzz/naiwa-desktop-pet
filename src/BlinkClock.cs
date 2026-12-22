using System;

namespace NaiLongDesktop {
 sealed class BlinkClock {
  public const double Duration=.225;
  readonly Random random;
  double next;
  double started=double.NegativeInfinity;

  public BlinkClock(Random random) {
   this.random=random;
   next=Interval();
  }

  // Onset-to-onset variation centered on about 17 blinks per minute.
  double Interval() {return 2.45+2.10*random.NextDouble();}

  public float At(double now,bool visible) {
   if(!visible)return 0;
   if(now>=next) {
    started=now;
    next=now+Interval();
   }
   return Progress(now-started);
  }

  public static float Progress(double elapsed) {
   float phase=(float)Math.Max(0,Math.Min(1,elapsed<.068?elapsed/.068:(Duration-elapsed)/.122));
   return phase*phase*(3-2*phase);
  }
 }
}

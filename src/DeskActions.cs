using System;
using System.Collections.Generic;

namespace NaiLongDesktop {
 enum DeskPose {
  Idle, MouseMove, MouseLeft, MouseRight, MouseMiddle, PointAtViewer, Laugh,
  Esc, Digit1, Digit2, Digit3, Digit4, Digit5, Digit6, Digit7, Digit8, Digit9, Digit0, Minus, Equal, Backspace,
  Tab, Q, W, E, R, T, Y, U, I, O, P, LeftBracket, RightBracket, Backslash,
  CapsLock, A, S, D, F, G, H, J, K, L, Semicolon, Quote, Enter,
  LeftShift, Z, X, C, V, B, N, M, Comma, Period, Slash, RightShift,
  LeftCtrl, Win, LeftAlt, Space, RightAlt, Menu, RightCtrl, Fn, Delete,
  Listening, Thinking, Grass, SideEye, HandSigns, CrossedArms, Fist
 }

 static class CompactKeyboard {
  // Windows Set 1 scan codes. 0x100 marks the E0 extended-key flag.
  static readonly Dictionary<int, DeskPose> byScan = CreateMapping();
  public static IEnumerable<KeyValuePair<int, DeskPose>> Keys { get { return byScan; } }
  public static int Count { get { return byScan.Count; } }

  static Dictionary<int, DeskPose> CreateMapping() {
   var keys = new Dictionary<int, DeskPose>();
   AddRow(keys, 0x01, DeskPose.Esc, DeskPose.Digit1, DeskPose.Digit2, DeskPose.Digit3,
    DeskPose.Digit4, DeskPose.Digit5, DeskPose.Digit6, DeskPose.Digit7, DeskPose.Digit8,
    DeskPose.Digit9, DeskPose.Digit0, DeskPose.Minus, DeskPose.Equal, DeskPose.Backspace);
   AddRow(keys, 0x0f, DeskPose.Tab, DeskPose.Q, DeskPose.W, DeskPose.E, DeskPose.R, DeskPose.T,
    DeskPose.Y, DeskPose.U, DeskPose.I, DeskPose.O, DeskPose.P, DeskPose.LeftBracket, DeskPose.RightBracket);
   AddRow(keys, 0x1e, DeskPose.A, DeskPose.S, DeskPose.D, DeskPose.F, DeskPose.G, DeskPose.H,
    DeskPose.J, DeskPose.K, DeskPose.L, DeskPose.Semicolon, DeskPose.Quote);
   AddRow(keys, 0x2a, DeskPose.LeftShift, DeskPose.Backslash, DeskPose.Z, DeskPose.X, DeskPose.C,
    DeskPose.V, DeskPose.B, DeskPose.N, DeskPose.M, DeskPose.Comma, DeskPose.Period, DeskPose.Slash, DeskPose.RightShift);
   keys.Add(0x1c, DeskPose.Enter);
   keys.Add(0x3a, DeskPose.CapsLock);
   keys.Add(0x1d, DeskPose.LeftCtrl);
   keys.Add(0x15b, DeskPose.Win);
   keys.Add(0x38, DeskPose.LeftAlt);
   keys.Add(0x39, DeskPose.Space);
   keys.Add(0x138, DeskPose.RightAlt);
   keys.Add(0x15d, DeskPose.Menu);
   keys.Add(0x11d, DeskPose.RightCtrl);
   keys.Add(0x153, DeskPose.Delete);
   // Fn has artwork, but no standard Windows keyboard scan code.
   return keys;
  }

  static void AddRow(Dictionary<int, DeskPose> keys, int scan, params DeskPose[] poses) {
   foreach(DeskPose pose in poses) keys.Add(scan++, pose);
  }

  public static bool TryGetPose(int virtualKey,int scanCode,int hookFlags,out DeskPose pose) {
   if(virtualKey==46 && scanCode==0x53) {
    // With Num Lock off, the keypad decimal key also emits Delete.
    pose=DeskPose.Delete;
    return true;
   }
   return byScan.TryGetValue(scanCode | ((hookFlags & 1) << 8), out pose);
  }
 }

 sealed class DeskActions {
  const double MinimumTapTime = .15;
  const double MouseMoveTime = .33;

  sealed class Trigger {
   public int Order;
   public bool IsDown;
   public double VisibleUntil;
  }

  readonly Dictionary<DeskPose,Trigger> triggers = new Dictionary<DeskPose,Trigger>();
  readonly Queue<DeskPose> keyboardFrames = new Queue<DeskPose>();
  DeskPose presented;
  double presentUntil;
  bool repeatGap;
  int order;
  double mouseMovedUntil;
  public bool HasKeyboardFrames { get { return presented!=DeskPose.Idle || keyboardFrames.Count!=0; } }
  public bool ShowingReleaseGap { get { return repeatGap; } }

  public bool Keyboard(DeskPose pose, bool pressed, double now, bool interrupt=false) {
   if(!pressed) { End(pose); return false; }
   if(IsHeld(pose))return false;
   mouseMovedUntil = 0;
   Begin(pose, true, now);
   if(interrupt) {
    presented=pose;
    presentUntil=now+.055;
    repeatGap=false;
   } else keyboardFrames.Enqueue(pose);
   return true;
  }

  public bool IsHeld(DeskPose pose) {
   Trigger trigger;
   return triggers.TryGetValue(pose,out trigger) && trigger.IsDown;
  }

  public bool Mouse(int message, double now) {
   switch(message) {
    case 0x0200: mouseMovedUntil = now + MouseMoveTime; break;
    case 0x0201: Begin(DeskPose.MouseLeft, true, now); return true;
    case 0x0202: End(DeskPose.MouseLeft); break;
    case 0x0204: Begin(DeskPose.MouseRight, true, now); return true;
    case 0x0205: End(DeskPose.MouseRight); break;
    case 0x0207: Begin(DeskPose.MouseMiddle, true, now); return true;
    case 0x0208: End(DeskPose.MouseMiddle); break;
    case 0x020A:
    case 0x020E:
     Trigger middle;
     if(!triggers.TryGetValue(DeskPose.MouseMiddle, out middle) || !middle.IsDown)
      Begin(DeskPose.MouseMiddle, false, now);
     return true;
   }
   return false;
  }

  void Begin(DeskPose pose, bool held, double now) {
   Trigger current;
   if(triggers.TryGetValue(pose, out current) && current.IsDown && held) return;
   triggers[pose] = new Trigger { Order = ++order, IsDown = held, VisibleUntil = now + MinimumTapTime };
  }

  void End(DeskPose pose) {
   Trigger current;
   if(triggers.TryGetValue(pose, out current)) current.IsDown = false;
  }

  public DeskPose At(double now, bool includeMouseMove = true, bool heldKeysOnly = false) {
   DeskPose result = includeMouseMove && now < mouseMovedUntil ? DeskPose.MouseMove : DeskPose.Idle;
   int newest = 0;
   foreach(KeyValuePair<DeskPose,Trigger> pair in triggers) {
    Trigger trigger = pair.Value;
    bool allowTap = !heldKeysOnly || pair.Key < DeskPose.Esc;
    if((trigger.IsDown || (allowTap && now < trigger.VisibleUntil)) && trigger.Order > newest) {
     newest = trigger.Order;
     result = pair.Key;
    }
   }
   return result;
  }

  public DeskPose NextFrame(double now, out DeskPose together) {
   together=DeskPose.Idle;
   if(now>=presentUntil) {
    if(keyboardFrames.Count!=0) {
     if(presented==keyboardFrames.Peek() && !repeatGap) {
      presented=DeskPose.Idle;
      presentUntil=now+.018;
      repeatGap=true;
      return DeskPose.Idle;
     }
     presented=keyboardFrames.Dequeue();
     presentUntil=now+(keyboardFrames.Count>=2?.032:.055);
     repeatGap=false;
    } else presented=DeskPose.Idle;
   }
   if(repeatGap) return DeskPose.Idle;
   DeskPose pose=presented==DeskPose.Idle?At(now,true,true):presented;
   Trigger primary;
   if(pose < DeskPose.Esc || !triggers.TryGetValue(pose,out primary) || !primary.IsDown) return pose;
   int newest=0;
   foreach(KeyValuePair<DeskPose,Trigger> pair in triggers) {
    if(pair.Key>=DeskPose.Esc && pair.Key!=pose && pair.Value.IsDown && pair.Value.Order>newest) {
     together=pair.Key;
     newest=pair.Value.Order;
    }
   }
   return pose;
  }

  public void Clear() {
   triggers.Clear();
   keyboardFrames.Clear();
   presented=DeskPose.Idle;
   presentUntil=0;
   repeatGap=false;
   order = 0;
   mouseMovedUntil = 0;
  }
 }
}

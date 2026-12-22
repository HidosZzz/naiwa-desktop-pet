using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Reflection;

[assembly: AssemblyTitle("奶龙桌宠")]
[assembly: AssemblyProduct("NaiLong Desktop Pet")]
[assembly: AssemblyVersion("2.9.7.0")]
[assembly: AssemblyFileVersion("2.9.7.0")]

namespace NaiLongDesktop {
 static class Program {
  [STAThread] static void Main(string[] args) {
   Native.SetProcessDPIAware();
   Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
   try {
    if (args.Length >= 2 && args[0] == "--preview") {
     using (PetWindow p = new PetWindow(false)) using (Bitmap b = p.Render(true)) b.Save(args[1], ImageFormat.Png);
     return;
    }
    if(args.Length==2&&args[0]=="--check-poses"){
     Directory.CreateDirectory(args[1]);
     using(PetWindow pet=new PetWindow(false))pet.CheckActions(args[1]);
     return;
    }
    if(args.Length==2&&args[0]=="--check-expressions"){
     Directory.CreateDirectory(args[1]);
     using(PetWindow pet=new PetWindow(false))pet.CheckExpressions(args[1]);
     return;
    }
    if(args.Length==2&&args[0]=="--check-idle-blink"){
     using(PetWindow pet=new PetWindow(false))pet.CheckIdleBlink(args[1]);
     return;
    }
    if(args.Length==2&&args[0]=="--check-keyboard-audit"){
     Directory.CreateDirectory(args[1]);
     using(PetWindow pet=new PetWindow(false))pet.CheckKeyboardAudit(args[1]);
     return;
    }
    if(args.Length==2&&args[0]=="--check-memory"){
     using(PetWindow pet=new PetWindow(false))pet.CheckMemory(args[1]);
     return;
    }
    if(args.Length==2&&args[0]=="--check-dance"){
     Directory.CreateDirectory(args[1]);
     using(PetWindow pet=new PetWindow(false))pet.CheckDance(args[1]);
     return;
    }
    if (args.Length >= 2 && args[0] == "--make-icon") {
     using (Bitmap src = new Bitmap(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","selected","dance.png")))
     using (Bitmap b = new Bitmap(256,256,PixelFormat.Format32bppArgb)) {
      using (Graphics g=Graphics.FromImage(b)) { g.Clear(Color.Transparent); g.InterpolationMode=InterpolationMode.HighQualityBicubic; g.DrawImage(src,new Rectangle(3,0,250,256),new Rectangle(130,155,690,710),GraphicsUnit.Pixel); }
      using(MemoryStream m=new MemoryStream()) { b.Save(m,ImageFormat.Png); byte[] png=m.ToArray(); using(BinaryWriter w=new BinaryWriter(File.Create(args[1]))) { w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)1);w.Write((byte)0);w.Write((byte)0);w.Write((byte)0);w.Write((byte)0);w.Write((ushort)1);w.Write((ushort)32);w.Write((uint)png.Length);w.Write((uint)22);w.Write(png); } }
     }
     return;
    }
    bool created; using(Mutex singleton=new Mutex(true,"Local\\NaiLongDesktopPet.Native.v1",out created)) {
     if (!created) return;
     Application.Run(new PetWindow(true));
    }
   } catch(Exception e) {
    if(args.Length>0){Console.Error.WriteLine(e);Environment.ExitCode=1;return;}
    string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"NaiLongDesktopPet");Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,"error.log"),e.ToString(),Encoding.UTF8);
    MessageBox.Show("奶龙暂时未能启动："+e.Message,"奶龙桌宠",MessageBoxButtons.OK,MessageBoxIcon.Error);
   }
  }
 }

 class Bubble { public string Text;public double Born; }
 class PetWindow : Form {
  const int LogicalWidth=440,LogicalHeight=460;
  static readonly int[] SizePercentages={25,35,45,55,65,80,100,125};
  const int MaxBubbles=5;
  const double BubbleLifetime=1.0;
  const double IdleDelay=1.0;
  readonly Stopwatch clock=Stopwatch.StartNew(); readonly SelectedCharacter sprites;
  readonly DeskActions actions=new DeskActions();readonly List<Bubble> bubbles=new List<Bubble>();
  readonly PetReaction reactions=new PetReaction();
  readonly TypingSurprises surprises;
  readonly string settingsFile;readonly bool live;
  readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
  readonly ContextMenuStrip menu=new ContextMenuStrip();NotifyIcon tray;LayeredSurface canvas;
  Bitmap lastSurface { get { return canvas==null?null:canvas.Image; } }
  Native.HookProc keyboardProc,mouseProc;IntPtr keyboardHook=IntPtr.Zero,mouseHook=IntPtr.Zero;
  float scale=1f; bool showBubbles=true,locked=false,continuous=false,paused=false,dragging=false,firstShown=false;
  bool feetDown,glasses,lastFeetDown,lastGlasses;
  Size ScaledSize { get {return new Size((int)Math.Round(LogicalWidth*scale),(int)Math.Round(LogicalHeight*scale));} }
  Point dragMouse,dragOrigin;
  bool dragMoved;
  double lastKey=-20,lastMouse=-20,lastPointer=-20;
  ToolStripMenuItem bubblesItem,lockItem,continuousItem,pauseItem,feetItem,glassesItem;
  readonly DanceAudio danceAudio;
  readonly GlassesAccessory glassesAccessory;
  bool danceOnce,dancePlaying;
  double dancePosition,lastDanceTick;
  int lastDanceFrame=-1;
  float gazeX,gazeY;
  readonly BlinkClock blinkClock=new BlinkClock(new Random());
  float lastBlink;
  int keyboardEvents=0,mouseEvents=0;
  DeskPose lastPose,lastTogether;
  DeskPose lastAction;
  bool lastDancing,lastHadBubbles;
  Point lastPresentedLocation;
  float lastGazeX,lastGazeY;
  double lastTick,nextHealth;
  int framesPresented,framesReused;
  int surprisesPresented;
  int idleBlinks;

  public void CheckDance(string target) {
   continuousItem.Checked=false;
   foreach(ToolStripItem item in menu.Items)
    if(item.Text=="跳一段舞")((ToolStripMenuItem)item).PerformClick();
   if(UpdateDance(7,false)||!UpdateDance(8,true)||dancePosition!=0)
    throw new InvalidOperationException("Single dance failed to start at frame zero after the menu closed.");
   if(!UpdateDance(8+296/30d,true)||sprites.DanceFrameAt(dancePosition)!=296||UpdateDance(18,true))
    throw new InvalidOperationException("Single dance did not reach the last frame and stop.");
   continuousItem.Checked=true;
   if(!UpdateDance(20,true)||!UpdateDance(30.1,true)||sprites.DanceFrameAt(dancePosition)!=6)
    throw new InvalidOperationException("Continuous dance failed to loop on time.");
   HandleKeyboard(65,0x1e,0,true,30.2);
   if(CanDance(30.25)||UpdateDance(30.25,CanDance(30.25)))
    throw new InvalidOperationException("Keyboard input did not take precedence over dance.");
   double resume=dancePosition;
   HandleKeyboard(65,0x1e,0,false,30.3);
   actions.Clear();
   if(!UpdateDance(31.2,CanDance(31.2))||dancePosition!=resume)
    throw new InvalidOperationException("Continuous dance did not resume where it paused.");
   continuousItem.Checked=false;
   int[] samples={0,28,100,113,151,166,184,241,292,296};
   for(int i=0;i<sprites.Count;i++) {
    double seconds=i/30d;
    if(sprites.DanceFrameAt(seconds)!=i)throw new InvalidOperationException("Unexpected dance frame number.");
    Bitmap art=sprites.Dance(seconds);
    if(art.GetPixel(0,0).A!=0)throw new InvalidOperationException("Dance background is not transparent.");
    if(Array.IndexOf(samples,i)>=0) {
     using(Bitmap picture=DrawFrame(seconds,true,DeskPose.Idle,DeskPose.Idle,true,null,seconds))
      picture.Save(Path.Combine(target,"dance-"+i.ToString("000")+".png"),ImageFormat.Png);
    }
   }
   sprites.ReleaseDance();
   File.WriteAllText(Path.Combine(target,"result.txt"),"frames="+sprites.Count+"\nduration="+sprites.DanceDuration.ToString(System.Globalization.CultureInfo.InvariantCulture));
  }

  public void CheckActions(string target) {
   scale=2;
   feetDown=glasses=false;
   continuous=false;
   showBubbles=false;
   SaveCheckedPose(target,DeskPose.Idle,0);
   if(CompactKeyboard.Count!=61 || SelectedCharacter.OriginalDeskCount!=69)
    throw new InvalidOperationException("Unexpected keyboard layout or desk asset count.");
   var poses=new HashSet<DeskPose>();
   double now=1;
   foreach(KeyValuePair<int,DeskPose> entry in CompactKeyboard.Keys){
    actions.Clear();
    int scan=entry.Key&0xff, flags=entry.Key>>8;
    if(!poses.Add(entry.Value))throw new InvalidOperationException("Duplicate keyboard pose.");
    HandleKeyboard(0,scan,flags,true,now);
    SaveCheckedPose(target,entry.Value,now+.05);
    HandleKeyboard(0,scan,flags,false,now+.06);
    ExpectPose(entry.Value,now+.10);
    ExpectPose(DeskPose.Idle,now+.20);
    HandleKeyboard(0,scan,flags,true,now+.25);
    ExpectPose(entry.Value,now+.50);
    HandleKeyboard(0,scan,flags,false,now+.51);
    ExpectPose(DeskPose.Idle,now+.52);
    now+=1;
   }
   // Fn can be rendered even when the keyboard firmware does not send an input event.
   actions.Clear();
   actions.Keyboard(DeskPose.Fn,true,now);
   SaveCheckedPose(target,DeskPose.Fn,now+.05);
   actions.Clear();
   var presses=new[]{0x201,0x204,0x207};
   var mousePoses=new[]{DeskPose.MouseLeft,DeskPose.MouseRight,DeskPose.MouseMiddle};
   for(int i=0;i<presses.Length;i++){
    now+=1;
    HandleMouse(presses[i],now);
    SaveCheckedPose(target,mousePoses[i],now+.05);
    ExpectPose(mousePoses[i],now+.30);
    HandleMouse(presses[i]+1,now+.31);
    ExpectPose(DeskPose.Idle,now+.32);
   }
   now+=1;
   HandleKeyboard(0,0x48,1,true,now); // Arrow Up is outside this physical layout.
   ExpectPose(DeskPose.Idle,now+.1);
   HandleMouse(0x200,now+.2);
   SaveCheckedPose(target,DeskPose.MouseMove,now+.24);
   ExpectPose(DeskPose.Idle,now+.6);
   now+=1;
   HandleKeyboard(65,0x1e,0,true,now);
   HandleKeyboard(74,0x24,0,true,now+.05);
   HandleMouse(0x200,now+.07);
   ExpectPose(DeskPose.J,now+.09);
   HandleKeyboard(74,0x24,0,false,now+.22);
   ExpectPose(DeskPose.A,now+.23);
   HandleMouse(0x204,now+.24);
   ExpectPose(DeskPose.MouseRight,now+.30);
   HandleMouse(0x205,now+.40);
   ExpectPose(DeskPose.A,now+.41);
   HandleKeyboard(65,0x1e,0,false,now+.42);
   ExpectPose(DeskPose.Idle,now+.43);
   HandleMouse(0x20A,now+.5);
   ExpectPose(DeskPose.MouseMiddle,now+.6);
   ExpectPose(DeskPose.Idle,now+.8);
   actions.Clear();
   HandleKeyboard(74,0x24,0,true,now+1);
   gazeX=-1;
   using(Bitmap b=Render(false,now+1.1))b.Save(Path.Combine(target,"GazeLeft.png"),ImageFormat.Png);
   gazeX=1;
   using(Bitmap b=Render(false,now+1.1))b.Save(Path.Combine(target,"GazeRight.png"),ImageFormat.Png);
   CheckTyping(target,now+2);
   CheckAltA(target,now+7);
   CheckBubbles(target,now+10);
   CheckRestingArm(target,now+12);
   CheckIdleTransition(target,now+15);
   CheckPetReactions(target,now+20);
  }

  public void CheckKeyboardAudit(string target) {
   scale=1.25f;showBubbles=true;glasses=false;continuous=false;
   double now=1;
   var report=new StringBuilder("posture\tscan_code\tpose\tbubble\n");
   foreach(bool seated in new[]{false,true}) {
    feetDown=seated;
    string posture=seated?"seated":"raised";
    string folder=Path.Combine(target,posture);
    Directory.CreateDirectory(folder);
    foreach(KeyValuePair<int,DeskPose> binding in CompactKeyboard.Keys) {
     actions.Clear();bubbles.Clear();lastAction=DeskPose.Idle;
     int scan=binding.Key&0xff,flags=binding.Key>>8;
     HandleKeyboard(0xe5,scan,flags,true,now);
     DeskPose partner;
     DeskPose pressed=DeskPoseAt(now+.015,out partner);
     if(pressed!=binding.Value||partner!=DeskPose.Idle||bubbles.Count!=1||bubbles[0].Text!=PoseLabel(pressed))
      throw new InvalidOperationException("Physical-key artwork or bubble mismatch: "+binding.Value);
     using(Bitmap frame=DrawFrame(now+.015,false,pressed,partner,false))
      frame.Save(Path.Combine(folder,pressed+".png"),ImageFormat.Png);
     report.AppendLine(posture+"\t"+binding.Key.ToString("X3")+"\t"+pressed+"\t"+bubbles[0].Text);
     HandleKeyboard(0xe5,scan,flags,false,now+.03);
     now+=1.2;
    }
   }
   VerifyPunctuation(0x1a,0xdb,DeskPose.LeftBracket,"[");
   VerifyPunctuation(0x1b,0xdd,DeskPose.RightBracket,"]");
   VerifyPunctuation(0x2b,0xdc,DeskPose.Backslash,"\\");
   VerifyPunctuation(0x33,0xbc,DeskPose.Comma,",");
   VerifyPunctuation(0x34,0xbe,DeskPose.Period,".");
   VerifyPunctuation(0x35,0xbf,DeskPose.Slash,"/");
   VerifyPunctuation(0x27,0xba,DeskPose.Semicolon,";");
   VerifyPunctuation(0x28,0xde,DeskPose.Quote,"'");
   File.WriteAllText(Path.Combine(target,"key-results.tsv"),report.ToString(),Encoding.UTF8);
   CheckOtherPhysicalKeys(target,now);
  }

  void CheckOtherPhysicalKeys(string target,double now) {
   // Keys outside the artwork's compact keyboard must never borrow a nearby press pose.
   var keys=new Dictionary<int,Keys> {
    {0x29,Keys.Oemtilde},{0x137,Keys.PrintScreen},{0x46,Keys.Scroll},{0x45,Keys.Pause},
    {0x152,Keys.Insert},{0x147,Keys.Home},{0x149,Keys.PageUp},{0x14f,Keys.End},{0x151,Keys.PageDown},
    {0x14b,Keys.Left},{0x148,Keys.Up},{0x14d,Keys.Right},{0x150,Keys.Down},{0x15c,Keys.RWin},
    {0x145,Keys.NumLock},{0x135,Keys.Divide},{0x37,Keys.Multiply},{0x4a,Keys.Subtract},
    {0x4e,Keys.Add},{0x11c,Keys.Enter},{0x53,Keys.Decimal}
   };
   for(int i=0;i<10;i++)keys.Add(new[]{0x52,0x4f,0x50,0x51,0x4b,0x4c,0x4d,0x47,0x48,0x49}[i],Keys.NumPad0+i);
   for(int i=0;i<12;i++)keys.Add(i<10?0x3b+i:0x57+i-10,Keys.F1+i);
   var report=new StringBuilder("scan_code\tkey\tbubble\n");
   foreach(KeyValuePair<int,Keys> binding in keys) {
    actions.Clear();bubbles.Clear();lastAction=DeskPose.Idle;
    int vk=(int)binding.Value,scan=binding.Key&0xff,flags=binding.Key>>8;
    HandleKeyboard(vk,scan,flags,true,now);
    DeskPose partner;
    if(DeskPoseAt(now+.015,out partner)!=DeskPose.Idle||partner!=DeskPose.Idle)
     throw new InvalidOperationException("Unexpected pose for extended keyboard key: "+binding.Value);
    report.AppendLine(binding.Key.ToString("X3")+"\t"+binding.Value+"\t"+(bubbles.Count==0?"":bubbles[0].Text));
    HandleKeyboard(vk,scan,flags,false,now+.03);
    now+=1.2;
   }
   actions.Clear();bubbles.Clear();lastAction=DeskPose.Idle;
   HandleKeyboard((int)Keys.Delete,0x53,0,true,now);
   DeskPose extra;
   if(DeskPoseAt(now+.015,out extra)!=DeskPose.Delete||bubbles.Count!=1||bubbles[0].Text!="Del")
    throw new InvalidOperationException("The keypad decimal key should act as Delete with Num Lock off.");
   File.WriteAllText(Path.Combine(target,"other-keys.tsv"),report.ToString(),Encoding.UTF8);
  }

  static void VerifyPunctuation(int scan,int virtualKey,DeskPose expected,string label) {
   foreach(int key in new[]{virtualKey,0xe5}) {
    DeskPose pose;
    if(!CompactKeyboard.TryGetPose(key,scan,0,out pose)||pose!=expected||PoseLabel(pose)!=label)
     throw new InvalidOperationException("Unexpected punctuation key mapping: "+expected);
   }
  }

  public void CheckExpressions(string target) {
   scale=1;
   feetDown=glasses=continuous=showBubbles=false;
   UpdatePoseMenu();
   DeskPose together;
   if(feetItem.Text!="放下玉足"||glassesItem.Text!="戴上眼镜")
    throw new InvalidOperationException("New actions are missing from the context menu.");
   using(Bitmap frame=Render(false,0))frame.Save(Path.Combine(target,"Idle-Up.png"),ImageFormat.Png);
   glassesItem.PerformClick();
   if(glassesItem.Text!="摘下眼镜"||!glasses||SelectDeskPose(10,DeskPose.Idle,out together)!=DeskPose.Idle)
    throw new InvalidOperationException("Glasses should dress the current pose without replacing it.");
   using(Bitmap frame=Render(false,10))frame.Save(Path.Combine(target,"Glasses-Up.png"),ImageFormat.Png);
   feetItem.PerformClick();
   if(feetItem.Text!="抬起玉足"||!feetDown||!glasses)
    throw new InvalidOperationException("Feet and glasses should toggle independently.");
   using(Bitmap frame=Render(false,11))frame.Save(Path.Combine(target,"Glasses-Down.png"),ImageFormat.Png);
   glassesItem.PerformClick();
   using(Bitmap frame=Render(false,12))frame.Save(Path.Combine(target,"Idle-Down.png"),ImageFormat.Png);
   foreach(DeskPose pose in TypingSurprises.Choices) {
    using(Bitmap frame=DrawFrame(12,false,pose,DeskPose.Idle,true))
     frame.Save(Path.Combine(target,pose+"-Down.png"),ImageFormat.Png);
   }
   foreach(DeskPose pose in new[]{DeskPose.A,DeskPose.J,DeskPose.Backspace,DeskPose.Laugh,DeskPose.PointAtViewer}) {
    using(Bitmap frame=DrawFrame(12,false,pose,DeskPose.Idle,true))
     frame.Save(Path.Combine(target,pose+"-Down.png"),ImageFormat.Png);
   }
   feetItem.PerformClick();
   if(feetDown||glasses||feetItem.Text!="放下玉足"||glassesItem.Text!="戴上眼镜")
    throw new InvalidOperationException("The menu did not restore the original pose.");

   CheckGlassesFrames(target);
   CheckRepairedTyping(target);
   CheckMouseArtwork(target);
   CheckBlink(target);
   var seen=new HashSet<DeskPose>();
   var currentBag=new HashSet<DeskPose>();
   DeskPose previous=DeskPose.Idle;
   double now=60;
   for(int burst=0;burst<100;burst++,now+=20) {
    DeskPose picked=DeskPose.Idle;
    for(int tap=0;tap<37&&picked==DeskPose.Idle;tap++) {
     double at=now+tap*.12;
     int key=tap%2==0?65:74,scan=tap%2==0?0x1e:0x24;
     DeskPose typed=tap%2==0?DeskPose.A:DeskPose.J;
     HandleKeyboard(0xe5,scan,0,true,at); // IME input uses scan codes even when Windows reports ProcessKey.
     HandleKeyboard(key,scan,0,false,at+.02);
     if(SelectDeskPose(at+.025,DeskPose.Idle,out together)!=typed)
      throw new InvalidOperationException("The key should appear before the expression.");
     picked=SelectDeskPose(at+.07,DeskPose.Idle,out together);
     if(picked==typed)picked=DeskPose.Idle;
     else {
      if(tap<4||tap>8)throw new InvalidOperationException("Typing expression arrived outside the new key interval.");
      if(Array.IndexOf(TypingSurprises.Choices,picked)<0||picked==previous)
       throw new InvalidOperationException("Typing selected an invalid or immediately repeated expression.");
      if(SelectDeskPose(at+.80,DeskPose.Idle,out together)!=typed)
       throw new InvalidOperationException("The typing pose did not resume after the expression.");
     }
    }
    if(picked==DeskPose.Idle)throw new InvalidOperationException("Sustained typing never triggered an expression.");
    seen.Add(picked);
    if(!currentBag.Add(picked))throw new InvalidOperationException("An expression repeated before all seven appeared.");
    if(currentBag.Count==TypingSurprises.Choices.Length)currentBag.Clear();
    previous=picked;
   }
   if(seen.Count!=TypingSurprises.Choices.Length)
    throw new InvalidOperationException("One or more selected expressions never appeared.");
   now+=20;
   for(int tap=0;tap<36;tap++) {
    double at=now+tap*.12;
    HandleKeyboard(65,0x1e,0,true,at);
    HandleKeyboard(65,0x1e,0,false,at+.02);
    SelectDeskPose(at+.025,DeskPose.Idle,out together);
    if(surprises.At(at+.075)==DeskPose.Idle)continue;
    HandleKeyboard(46,0x53,1,true,at+.08);
    bool shushed=false;
    for(double frame=at+.09;frame<at+.235&&!shushed;frame+=.016)
     shushed=SelectDeskPose(frame,DeskPose.Idle,out together)==DeskPose.Delete;
    if(surprises.At(at+.085)!=DeskPose.Idle||!shushed)
     throw new InvalidOperationException("Delete did not interrupt the expression.");
    File.WriteAllText(Path.Combine(target,"result.txt"),"typing_choices="+seen.Count+
     "\nbursts=100\nime=pass\nresume=pass\nmenu=pass\ndelete_priority=pass\nblink=pass\nglasses_dance_frames="+sprites.Count+"\n");
    return;
   }
   throw new InvalidOperationException("Could not exercise Delete during an expression.");
  }

  void CheckMouseArtwork(string target) {
   scale=1;
   foreach(bool seated in new[]{false,true}) {
    feetDown=seated;glasses=false;
    using(Bitmap moving=DrawFrame(12,false,DeskPose.MouseMove,DeskPose.Idle,true)) {
     foreach(DeskPose button in new[]{DeskPose.MouseLeft,DeskPose.MouseMiddle,DeskPose.MouseRight}) {
      using(Bitmap pressed=DrawFrame(12,false,button,DeskPose.Idle,true)) {
       for(int y=186;y<332;y++)for(int x=0;x<pressed.Width;x++)
        if(moving.GetPixel(x,y)!=pressed.GetPixel(x,y))
         throw new InvalidOperationException("A mouse click changed the torso or eye position.");
       pressed.Save(Path.Combine(target,(seated?"Seated-":"Raised-")+button+".png"),ImageFormat.Png);
      }
     }
    }
   }
   feetDown=false;
  }

  void CheckBlink(string target) {
   if(BlinkClock.Progress(0)!=0 || BlinkClock.Progress(.067)<.98f || BlinkClock.Progress(.090)!=1 ||
      BlinkClock.Progress(.155)<=0 || BlinkClock.Progress(.155)>=1 || BlinkClock.Progress(.225)!=0)
    throw new InvalidOperationException("The blink timeline does not close and reopen smoothly.");
   scale=1;
   foreach(bool seated in new[]{false,true}) {
    feetDown=seated;
    foreach(bool wearing in new[]{false,true}) {
     glasses=wearing;
     foreach(DeskPose pose in new[]{DeskPose.Idle,DeskPose.MouseMove,DeskPose.MouseLeft,DeskPose.LeftAlt}) {
      using(Bitmap open=DrawFrame(12,false,pose,DeskPose.Idle,true))
      using(Bitmap closed=DrawFrame(12,false,pose,DeskPose.Idle,true,null,0,1)) {
       int left=0,right=0;
       for(int y=215;y<292;y++)for(int x=135;x<315;x++) {
        if(open.GetPixel(x,y)==closed.GetPixel(x,y))continue;
        if(x<220)left++;else right++;
       }
       if(left<150||right<150)throw new InvalidOperationException("Both eyes must blink in "+pose);
       if(seated&&pose==DeskPose.Idle) {
        string suffix=wearing?"-Glasses":"";
        open.Save(Path.Combine(target,"Blink-Open"+suffix+".png"),ImageFormat.Png);
        closed.Save(Path.Combine(target,"Blink-Closed"+suffix+".png"),ImageFormat.Png);
        using(Bitmap middle=DrawFrame(12,false,pose,DeskPose.Idle,true,null,0,.65f))
         middle.Save(Path.Combine(target,"Blink-Mid"+suffix+".png"),ImageFormat.Png);
       }
      }
     }
    }
   }
   feetDown=glasses=false;
  }

  public void CheckIdleBlink(string path) {
   // Exercise the real timer and render path without installing input hooks.
   scale=.45f;
   Size=ScaledSize;
   feetDown=true;glasses=true;continuous=false;showBubbles=false;
   IntPtr handle=Handle;
   Exception failure=null;
   using(var check=new System.Windows.Forms.Timer{Interval=16}) {
    check.Tick+=delegate {
     try {
      Tick();
      if(clock.Elapsed.TotalSeconds<14)return;
      if(lastPose!=DeskPose.Idle || keyboardEvents!=0 || mouseEvents!=0 || idleBlinks<2)
       throw new InvalidOperationException("Idle blink did not continue without keyboard or mouse input.");
      File.WriteAllText(path,"seconds=14\nkeyboard_events=0\nmouse_events=0\nidle_blinks="+idleBlinks+"\n");
     } catch(Exception e) {failure=e;}
     check.Stop();
     Application.ExitThread();
    };
    check.Start();
    Application.Run();
   }
   if(canvas!=null){canvas.Dispose();canvas=null;}
   if(failure!=null)throw failure;
  }

  void CheckRepairedTyping(string target) {
   foreach(bool lowered in new[]{false,true}) {
    feetDown=lowered;
    using(Bitmap solo=DrawFrame(12,false,DeskPose.J,DeskPose.Idle,true))
    using(Bitmap chord=DrawFrame(12,false,DeskPose.J,DeskPose.LeftCtrl,true)) {
     for(int y=186;y<379;y++)for(int x=0;x<solo.Width;x++)
      if(solo.GetPixel(x,y)!=chord.GetPixel(x,y))
       throw new InvalidOperationException("A chord changed the body or shoulder silhouette.");
    }
   }
   scale=1.25f;
   glasses=true;
   feetDown=false;
   SaveRepairFrame(target,"J-125",DeskPose.J,DeskPose.Idle);
   SaveRepairFrame(target,"J-and-Ctrl-125",DeskPose.J,DeskPose.LeftCtrl);
   feetDown=true;
   SaveRepairFrame(target,"Mouse-Flat-125",DeskPose.MouseMove,DeskPose.Idle);
   SaveRepairFrame(target,"D-and-G-Flat-125",DeskPose.D,DeskPose.G);
   SaveRepairFrame(target,"G-Flat-125",DeskPose.G,DeskPose.Idle);
   SaveRepairFrame(target,"J-Flat-125",DeskPose.J,DeskPose.Idle);
   SaveRepairFrame(target,"U-Flat-125",DeskPose.U,DeskPose.Idle);
   SaveRepairFrame(target,"V-Flat-125",DeskPose.V,DeskPose.Idle);
   SaveRepairFrame(target,"Esc-Flat-125",DeskPose.Esc,DeskPose.Idle);
   SaveRepairFrame(target,"Alt-Left-Flat-125",DeskPose.LeftAlt,DeskPose.Idle);
   SaveRepairFrame(target,"Alt-Right-Flat-125",DeskPose.RightAlt,DeskPose.Idle);
   scale=1;
   feetDown=glasses=false;
  }

  void SaveRepairFrame(string target,string name,DeskPose pose,DeskPose secondary) {
   using(Bitmap frame=DrawFrame(12,false,pose,secondary,true))
    frame.Save(Path.Combine(target,name+".png"),ImageFormat.Png);
  }

  void CheckGlassesFrames(string target) {
   var poses=new List<DeskPose>{DeskPose.Idle,DeskPose.A,DeskPose.F,DeskPose.J,DeskPose.Backspace,
    DeskPose.Delete,DeskPose.MouseMove,DeskPose.MouseLeft,DeskPose.MouseRight,DeskPose.MouseMiddle,
    DeskPose.PointAtViewer,DeskPose.Laugh};
   poses.AddRange(TypingSurprises.Choices);
   foreach(bool lowered in new[]{false,true}) {
    feetDown=lowered;
    foreach(DeskPose pose in Enum.GetValues(typeof(DeskPose))) {
     glasses=false;
     using(Bitmap plain=DrawFrame(12,false,pose,DeskPose.Idle,true)) {
      glasses=true;
      using(Bitmap dressed=DrawFrame(12,false,pose,DeskPose.Idle,true)) {
       if(!FaceDiffers(plain,dressed,186,321))
        throw new InvalidOperationException("Missing glasses for "+pose);
       if(poses.Contains(pose))
        dressed.Save(Path.Combine(target,"Wearing-"+pose+(lowered?"-Down":"-Up")+".png"),ImageFormat.Png);
      }
     }
    }
   }
   for(int i=0;i<sprites.Count;i++) {
    glasses=false;
    using(Bitmap plain=DrawFrame(12,true,DeskPose.Idle,DeskPose.Idle,true,null,i/30d)) {
     glasses=true;
     using(Bitmap dressed=DrawFrame(12,true,DeskPose.Idle,DeskPose.Idle,true,null,i/30d)) {
      if(!FaceDiffers(plain,dressed,0,170))throw new InvalidOperationException("Missing dance glasses on frame "+i);
      if(i%28==0||i==161||i==274||i==sprites.Count-1)
       dressed.Save(Path.Combine(target,"Wearing-Dance-"+i.ToString("000")+".png"),ImageFormat.Png);
     }
    }
   }
   feetDown=glasses=false;
  }

  static bool FaceDiffers(Bitmap plain,Bitmap dressed,int firstRow,int lastRow) {
   for(int y=firstRow;y<lastRow;y+=2)for(int x=105;x<335;x+=2)
    if(plain.GetPixel(x,y)!=dressed.GetPixel(x,y))return true;
   return false;
  }

  void CheckPetReactions(string target,double now) {
   var over=new Point(180,260);
   var away=new Point(445,260);
   HandleMouse(0x0201,now); // Global mouse click by itself never starts a pet reaction.
   if(reactions.At(now+.02,away,false)!=DeskPose.Idle)
    throw new InvalidOperationException("Reaction started on a global click.");
   reactions.Press(now+.1);
   if(reactions.At(now+.12,over,true)!=DeskPose.PointAtViewer)
    throw new InvalidOperationException("Pet press failed to point.");
   using(Bitmap frame=DrawFrame(now+.12,false,DeskPose.PointAtViewer,DeskPose.Idle,true))
    frame.Save(Path.Combine(target,"ClickPoint-DesktopSize.png"),ImageFormat.Png);
   reactions.Release(over);
   if(reactions.At(now+.28,over,true)!=DeskPose.PointAtViewer ||
      reactions.At(now+.30,away,false)!=DeskPose.Laugh ||
      reactions.At(now+.7,away,false)!=DeskPose.Laugh ||
      reactions.At(now+1.5,away,false)!=DeskPose.Idle)
    throw new InvalidOperationException("Pet click and exit did not give a single laugh.");
   using(Bitmap frame=DrawFrame(now+.65,false,DeskPose.Laugh,DeskPose.Idle,true))
    frame.Save(Path.Combine(target,"LeaveLaugh-DesktopSize.png"),ImageFormat.Png);
   reactions.Press(now+1.6);
   reactions.Cancel(); // A drag cancels the click before releasing capture.
   reactions.Release(away);
   if(reactions.At(now+1.8,away,false)!=DeskPose.Idle)
    throw new InvalidOperationException("Drag incorrectly caused a laugh.");

   actions.Clear();
   reactions.Press(now+2);
   HandleKeyboard(46,0x53,1,true,now+2.02);
   if(reactions.Active)throw new InvalidOperationException("Keyboard did not interrupt a reaction.");
   ExpectFrame(DeskPose.Delete,DeskPose.Idle,now+2.03);
   HandleKeyboard(46,0x53,1,false,now+2.05);
   actions.Clear();
   HandleKeyboard(8,0x0e,0,true,now+2.2);
   ExpectFrame(DeskPose.Backspace,DeskPose.Idle,now+2.21);
   HandleKeyboard(8,0x0e,0,false,now+2.22);
   actions.Clear();
   HandleKeyboard(46,0x53,0,true,now+2.4);
   ExpectFrame(DeskPose.Delete,DeskPose.Idle,now+2.42);
   HandleKeyboard(46,0x53,0,false,now+2.44);

   actions.Clear();
   const int clientPoint=(205<<16)|130;
   Native.SendMessage(Handle,0x0201,new IntPtr(1),new IntPtr(clientPoint));
   double actualNow=clock.Elapsed.TotalSeconds;
   Point actualPointer=Cursor.Position;
   if(reactions.At(actualNow,actualPointer,true)!=DeskPose.PointAtViewer)
    throw new InvalidOperationException("Window left-button message did not point.");
   Native.SendMessage(Handle,0x0202,IntPtr.Zero,new IntPtr(clientPoint));
   var moved=new Point(actualPointer.X+400,actualPointer.Y);
   if(reactions.At(actualNow+.25,moved,false)!=DeskPose.Laugh)
    throw new InvalidOperationException("Window left-button release did not arm the exit reaction.");
   reactions.Cancel();
  }

  void CheckIdleTransition(string target,double now) {
   actions.Clear();lastAction=DeskPose.Idle;
   bubbles.Clear();
   showBubbles=false;
   HandleKeyboard(65,0x1e,0,true,now);
   HandleKeyboard(65,0x1e,0,false,now+.03);
   DeskPose together;
   if(DeskPoseAt(now+.08,out together)!=DeskPose.A ||
      DeskPoseAt(now+1.02,out together)!=DeskPose.A ||
      DeskPoseAt(now+1.04,out together)!=DeskPose.Idle)
    throw new InvalidOperationException("Keyboard idle transition failed.");
   HandleMouse(0x0200,now+1.18);
   if(DeskPoseAt(now+1.19,out together)!=DeskPose.MouseMove ||
      DeskPoseAt(now+2.17,out together)!=DeskPose.MouseMove ||
      DeskPoseAt(now+2.19,out together)!=DeskPose.Idle)
    throw new InvalidOperationException("Mouse idle transition failed.");
   using(Bitmap frame=Render(false,now+2.42))
    frame.Save(Path.Combine(target,"ChinRest-DesktopSize.png"),ImageFormat.Png);
  }

  public void CheckMemory(string path) {
   var report=new StringBuilder();
   showBubbles=true;
   foreach(float testScale in new[]{.65f,1.25f}) {
    scale=testScale;
    actions.Clear();
    bubbles.Clear();
    using(var surface=new LayeredSurface(ScaledSize)) {
     var mode=scale<1?"desktop":"largest";
     Bitmap frame=surface.Image;
     DrawFrame(0,false,DeskPose.Idle,DeskPose.Idle,true,frame);
     report.AppendLine(mode+"_idle="+Native.PrivateWorkingSet());
     ulong typing=0;
     double now=2;
     foreach(KeyValuePair<int,DeskPose> key in CompactKeyboard.Keys) {
      int scan=key.Key&0xff,flags=key.Key>>8;
      HandleKeyboard(0,scan,flags,true,now);
      DeskPose secondary,pose=DeskPoseAt(now+.04,out secondary);
      DrawFrame(now+.04,false,pose,secondary,false,frame);
      typing=Math.Max(typing,Native.PrivateWorkingSet());
      HandleKeyboard(0,scan,flags,false,now+.06);
      bubbles.RemoveAll(delegate(Bubble bubble){return now-bubble.Born>=BubbleLifetime;});
      now+=.12;
     }
     report.AppendLine(mode+"_typing="+typing);
     actions.Clear();
     HandleKeyboard(65,0x1e,0,true,now);
     HandleKeyboard(74,0x24,0,true,now+.01);
     DeskPose partner,pressed=DeskPoseAt(now+.02,out partner);
     DrawFrame(now+.02,false,pressed,partner,false,frame);
     report.AppendLine(mode+"_chord="+Native.PrivateWorkingSet());
     ulong reactionsMemory=0;
     foreach(DeskPose reaction in new[]{DeskPose.PointAtViewer,DeskPose.Laugh,DeskPose.Delete,DeskPose.Backspace}) {
      DrawFrame(now,false,reaction,DeskPose.Idle,true,frame);
      reactionsMemory=Math.Max(reactionsMemory,Native.PrivateWorkingSet());
     }
     report.AppendLine(mode+"_reactions="+reactionsMemory);
     ulong dancing=0;
     for(int i=0;i<sprites.Count;i++) {
      DrawFrame(now+i/30d,true,DeskPose.Idle,DeskPose.Idle,true,frame,i/30d);
      dancing=Math.Max(dancing,Native.PrivateWorkingSet());
     }
     report.AppendLine(mode+"_dance="+dancing);
    }
   }
   File.WriteAllText(path,report.ToString());
  }

  void CheckRestingArm(string target,double now) {
   actions.Clear();
   bubbles.Clear();
   scale=.65f;
   showBubbles=true;
   HandleKeyboard(164,0x38,0,true,now);
   HandleKeyboard(164,0x38,0,false,now+.06);
   HandleKeyboard(164,0x38,0,true,now+.24);
   using(Bitmap frame=Render(false,now+.28))
    frame.Save(Path.Combine(target,"LeftAlt-DesktopSize.png"),ImageFormat.Png);
  }

  void CheckAltA(string target,double now) {
   foreach(int flags in new[]{0,1}) {
    actions.Clear();
    now+=1;
    int virtualAlt=flags==0?164:165;
    DeskPose alt=flags==0?DeskPose.LeftAlt:DeskPose.RightAlt;
    HandleKeyboard(virtualAlt,0x38,flags,true,now);
    HandleKeyboard(65,0x1e,0,true,now+.01);
    ExpectFrame(alt,DeskPose.A,now+.03);
    using(Bitmap frame=Render(false,now+.04))
     frame.Save(Path.Combine(target,alt+"-A-first.png"),ImageFormat.Png);
    ExpectFrame(DeskPose.A,alt,now+.10);
    using(Bitmap frame=Render(false,now+.11))
     frame.Save(Path.Combine(target,alt+"-A-second.png"),ImageFormat.Png);
    HandleKeyboard(65,0x1e,0,false,now+.18);
    ExpectFrame(alt,DeskPose.Idle,now+.19);
    HandleKeyboard(virtualAlt,0x38,flags,false,now+.22);
    ExpectFrame(DeskPose.Idle,DeskPose.Idle,now+.24);
   }
  }

  void CheckBubbles(string target,double now) {
   actions.Clear();
   bubbles.Clear();
   scale=.65f;
   showBubbles=true;
   HandleKeyboard(0xe5,0x31,0,true,now); // IME virtual key still uses the physical N key.
   HandleKeyboard(78,0x31,0,false,now+.008);
   HandleKeyboard(73,0x17,0,true,now+.012);
   HandleKeyboard(73,0x17,0,false,now+.019);
   HandleKeyboard(162,0x1d,0,true,now+.024);
   HandleKeyboard(162,0x1d,0,false,now+.030);
   if(bubbles.Count!=3 || bubbles[0].Text!="N" || bubbles[1].Text!="I" || bubbles[2].Text!="Ctrl")
    throw new InvalidOperationException("Missing or mislabelled mapped-key bubbles.");
   using(Bitmap frame=Render(false,now+.10))
    frame.Save(Path.Combine(target,"KeyBubbles.png"),ImageFormat.Png);
   showBubbles=false;
   using(Bitmap frame=Render(false,now+.10))
    frame.Save(Path.Combine(target,"KeyBubblesDisabled.png"),ImageFormat.Png);
  }

  void CheckTyping(string target,double now) {
   actions.Clear();
   HandleKeyboard(78,0x31,0,true,now);
   HandleKeyboard(78,0x31,0,false,now+.004);
   HandleKeyboard(73,0x17,0,true,now+.008);
   HandleKeyboard(73,0x17,0,false,now+.012);
   ExpectFrame(DeskPose.N,DeskPose.Idle,now+.033);
   ExpectFrame(DeskPose.I,DeskPose.Idle,now+.10);
   ExpectFrame(DeskPose.Idle,DeskPose.Idle,now+.17);

   actions.Clear();
   now+=1;
   actions.Keyboard(DeskPose.N,true,now);
   actions.Keyboard(DeskPose.N,true,now+.005); // OS repeat while still physically held.
   actions.Keyboard(DeskPose.N,false,now+.01);
   actions.Keyboard(DeskPose.N,true,now+.014);
   actions.Keyboard(DeskPose.N,false,now+.017);
   ExpectFrame(DeskPose.N,DeskPose.Idle,now+.032);
   ExpectFrame(DeskPose.Idle,DeskPose.Idle,now+.095);
   ExpectFrame(DeskPose.N,DeskPose.Idle,now+.120);
   ExpectFrame(DeskPose.Idle,DeskPose.Idle,now+.19);

   actions.Clear();
   now+=1;
   HandleKeyboard(162,0x1d,0,true,now);
   HandleKeyboard(74,0x24,0,true,now+.008);
   ExpectFrame(DeskPose.LeftCtrl,DeskPose.J,now+.033);
   using(Bitmap b=Render(false,now+.035))b.Save(Path.Combine(target,"Together-LeftCtrl-J.png"),ImageFormat.Png);
   ExpectFrame(DeskPose.J,DeskPose.LeftCtrl,now+.10);
   HandleKeyboard(162,0x1d,0,false,now+.18);
   ExpectFrame(DeskPose.J,DeskPose.Idle,now+.19);
   HandleKeyboard(74,0x24,0,false,now+.235);
   ExpectFrame(DeskPose.Idle,DeskPose.Idle,now+.26);

   actions.Clear();
   now+=1;
   HandleKeyboard(163,0x1d,1,true,now);
   HandleKeyboard(76,0x26,0,true,now+.009);
   ExpectFrame(DeskPose.RightCtrl,DeskPose.L,now+.032);
   using(Bitmap b=Render(false,now+.035))b.Save(Path.Combine(target,"Together-RightCtrl-L.png"),ImageFormat.Png);
  }

  void ExpectFrame(DeskPose key,DeskPose together,double at) {
   DeskPose secondary;
   DeskPose actual=actions.NextFrame(at,out secondary);
   if(actual!=key || secondary!=together)
    throw new InvalidOperationException("Unexpected input frame: "+actual+" and "+secondary+"; expected "+key+" and "+together);
  }

  void ExpectPose(DeskPose expected,double at) {
   if(actions.At(at)!=expected)throw new InvalidOperationException("Unexpected desktop pose, expected "+expected);
  }

  void SaveCheckedPose(string target,DeskPose expected,double at) {
   ExpectPose(expected,at);
   using(Bitmap b=Render(false,at))b.Save(Path.Combine(target,expected+".png"),ImageFormat.Png);
  }

  public PetWindow(bool isLive) {
   live=isLive;
   surprises=new TypingSurprises(live?new Random():new Random(719));
   string assets=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","selected");
   sprites=new SelectedCharacter(assets);
   glassesAccessory=new GlassesAccessory(assets,sprites.Count);
   danceAudio=new DanceAudio(Path.Combine(assets,"dance.wav"));
   string data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"NaiLongDesktopPet");settingsFile=Path.Combine(data,"settings.ini");
   FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.None;
   Text="奶龙桌宠";SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);
   Rectangle screen=Screen.PrimaryScreen.WorkingArea;Location=new Point(screen.Right-460,screen.Bottom-465);ReadSettings();ClampPosition();Size=ScaledSize;
   BuildMenu();
   MouseDown+=OnPetMouseDown;MouseMove+=OnPetMouseMove;MouseUp+=OnPetMouseUp;
   MouseCaptureChanged+=delegate {
    if(dragging&&!Capture){dragging=false;reactions.Cancel();}
   };
   timer.Interval=16;timer.Tick+=delegate {Tick();};
   FormClosed+=delegate {timer.Stop();SaveSettings();if(keyboardHook!=IntPtr.Zero)Native.UnhookWindowsHookEx(keyboardHook);if(mouseHook!=IntPtr.Zero)Native.UnhookWindowsHookEx(mouseHook);if(tray!=null){tray.Visible=false;tray.Dispose();}if(canvas!=null)canvas.Dispose();danceAudio.Dispose();glassesAccessory.Dispose();sprites.Dispose();};
  }
  protected override bool ShowWithoutActivation {get{return true;}}
  protected override CreateParams CreateParams {get{CreateParams cp=base.CreateParams;cp.ExStyle|=0x00080000|0x00000080|0x08000000;if(locked)cp.ExStyle|=0x20;return cp;}}
  protected override void OnShown(EventArgs e){base.OnShown(e);if(firstShown)return;firstShown=true;
   if(live){InstallHooks();tray=new NotifyIcon();string iconPath=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","NaiLong.ico");tray.Icon=File.Exists(iconPath)?new Icon(iconPath):SystemIcons.Application;tray.Text="奶龙桌宠 · 右键设置";tray.ContextMenuStrip=menu;tray.DoubleClick+=delegate{locked=false;lockItem.Checked=false;UpdateClickThrough();ResetPosition();};tray.Visible=true;timer.Start();Tick();WriteHealth();}
  }
  void InstallHooks(){keyboardProc=KeyboardCallback;mouseProc=MouseCallback;IntPtr module=Native.GetModuleHandle(null);keyboardHook=Native.SetWindowsHookEx(13,keyboardProc,module,0);mouseHook=Native.SetWindowsHookEx(14,mouseProc,module,0);if(keyboardHook==IntPtr.Zero||mouseHook==IntPtr.Zero)throw new InvalidOperationException("键鼠监听初始化失败，请重新启动桌宠。");}
  IntPtr KeyboardCallback(int code,IntPtr wParam,IntPtr lParam) {
   if(code>=0&&!paused) {
    int message=wParam.ToInt32();
    bool pressed=message==0x100||message==0x104;
    if(pressed||message==0x101||message==0x105)
     HandleKeyboard(Marshal.ReadInt32(lParam),Marshal.ReadInt32(lParam,4),Marshal.ReadInt32(lParam,8),pressed,clock.Elapsed.TotalSeconds);
   }
   return Native.CallNextHookEx(keyboardHook,code,wParam,lParam);
  }

  IntPtr MouseCallback(int code,IntPtr wParam,IntPtr lParam) {
   if(code>=0&&!paused) HandleMouse(wParam.ToInt32(),clock.Elapsed.TotalSeconds);
   return Native.CallNextHookEx(mouseHook,code,wParam,lParam);
  }

  void HandleKeyboard(int vk,int scan,int flags,bool pressed,double now) {
   DeskPose pose=DeskPose.Idle;
   bool mapped=vk!=0xe7&&CompactKeyboard.TryGetPose(vk,scan,flags,out pose);
   bool deletion=pose==DeskPose.Delete||pose==DeskPose.Backspace;
   bool fresh=mapped&&actions.Keyboard(pose,pressed,now,deletion&&surprises.At(now)!=DeskPose.Idle);
   lastKey=now;
   if(!pressed)return;
   reactions.Cancel();
   keyboardEvents++;
   danceOnce=false;
   if(deletion)surprises.Cancel();
   if(fresh&&!menu.Visible&&IsTypingKey(pose)&&(flags&32)==0&&
      !actions.IsHeld(DeskPose.LeftCtrl)&&!actions.IsHeld(DeskPose.RightCtrl)&&
      !actions.IsHeld(DeskPose.LeftAlt)&&!actions.IsHeld(DeskPose.RightAlt)&&
      !actions.IsHeld(DeskPose.Win))surprises.Typing(now);
   if(!showBubbles || vk==0xe7)return;
   string label=mapped?PoseLabel(pose):KeyLabel(vk);
   if(label.Length==0)return;
   bubbles.Add(new Bubble{Text=label,Born=now});
   if(bubbles.Count>MaxBubbles)bubbles.RemoveAt(0);
  }

  void HandleMouse(int message,double now) {
   if(message>=0x0200&&message<=0x020e)lastPointer=now;
   if(!actions.Mouse(message,now))return;
   surprises.Cancel();
   lastMouse=now;
   danceOnce=false;
   mouseEvents++;
  }

  static bool IsTypingKey(DeskPose pose) {
   return (pose>=DeskPose.Digit1&&pose<=DeskPose.Equal)||(pose>=DeskPose.Q&&pose<=DeskPose.Backslash)||
    (pose>=DeskPose.A&&pose<=DeskPose.Enter)||(pose>=DeskPose.Z&&pose<=DeskPose.Slash)||pose==DeskPose.Space;
  }

  static string PoseLabel(DeskPose pose) {
   switch(pose) {
    case DeskPose.Backspace: return "⌫";
    case DeskPose.Delete: return "Del";
    case DeskPose.CapsLock: return "Caps";
    case DeskPose.Space: return "␣";
    case DeskPose.LeftShift: case DeskPose.RightShift: return "Shift";
    case DeskPose.LeftCtrl: case DeskPose.RightCtrl: return "Ctrl";
    case DeskPose.LeftAlt: case DeskPose.RightAlt: return "Alt";
    case DeskPose.Minus: return "-";
    case DeskPose.Equal: return "=";
    case DeskPose.LeftBracket: return "[";
    case DeskPose.RightBracket: return "]";
    case DeskPose.Backslash: return "\\";
    case DeskPose.Semicolon: return ";";
    case DeskPose.Quote: return "'";
    case DeskPose.Comma: return ",";
    case DeskPose.Period: return ".";
    case DeskPose.Slash: return "/";
   }
   string name=pose.ToString();
   return name.StartsWith("Digit",StringComparison.Ordinal)?name.Substring(5):name;
  }

  static string KeyLabel(int vk) {
   if(vk>=65&&vk<=90||vk>=48&&vk<=57)return ((char)vk).ToString();
   switch(vk) {
    case 8: return "⌫";
    case 9: return "Tab";
    case 13: return "Enter";
    case 16: case 160: case 161: return "Shift";
    case 17: case 162: case 163: return "Ctrl";
    case 18: case 164: case 165: return "Alt";
    case 20: return "Caps";
    case 27: return "Esc";
    case 32: return "␣";
    case 37: return "←";
    case 38: return "↑";
    case 39: return "→";
    case 40: return "↓";
    case 46: return "Del";
    case 186: return ";";
    case 187: return "=";
    case 188: return ",";
    case 189: return "-";
    case 190: return ".";
    case 191: return "/";
    case 192: return "`";
    case 219: return "[";
    case 220: return "\\";
    case 221: return "]";
    case 222: return "'";
    default: return "";
   }
  }

  void BuildMenu(){menu.Font=new Font("Microsoft YaHei UI",9f);ToolStripMenuItem title=new ToolStripMenuItem("奶龙桌宠");title.Enabled=false;menu.Items.Add(title);menu.Items.Add(new ToolStripSeparator());
   bubblesItem=new ToolStripMenuItem("显示按键气泡");bubblesItem.Checked=showBubbles;bubblesItem.CheckOnClick=true;bubblesItem.CheckedChanged+=delegate{showBubbles=bubblesItem.Checked;if(!showBubbles)bubbles.Clear();SaveSettings();};menu.Items.Add(bubblesItem);
   feetItem=new ToolStripMenuItem();feetItem.Click+=delegate{feetDown=!feetDown;UpdatePoseMenu();ShowMenuPose();};menu.Items.Add(feetItem);
   glassesItem=new ToolStripMenuItem();glassesItem.Click+=delegate{glasses=!glasses;UpdatePoseMenu();ShowMenuPose();};menu.Items.Add(glassesItem);
   UpdatePoseMenu();
   menu.Opening+=delegate{surprises.Cancel();};
   menu.Items.Add("跳一段舞",null,delegate{danceOnce=true;ResetDance();});
   continuousItem=new ToolStripMenuItem("一直跳舞");continuousItem.Checked=continuous;continuousItem.CheckOnClick=true;continuousItem.CheckedChanged+=delegate{continuous=continuousItem.Checked;danceOnce=false;ResetDance();SaveSettings();};menu.Items.Add(continuousItem);
   pauseItem=new ToolStripMenuItem("暂停动作");pauseItem.CheckOnClick=true;pauseItem.CheckedChanged+=delegate{paused=pauseItem.Checked;actions.Clear();reactions.Cancel();surprises.Cancel();bubbles.Clear();if(paused){dancePlaying=false;danceAudio.Stop();}};menu.Items.Add(pauseItem);
   ToolStripMenuItem sizes=new ToolStripMenuItem("大小");
   foreach(int percent in SizePercentages) {
    int chosen=percent;
    ToolStripMenuItem item=new ToolStripMenuItem(chosen+"%"){Tag=chosen};
    item.Click+=delegate{ResizePet(chosen);};
    sizes.DropDownItems.Add(item);
   }
   sizes.DropDownOpening+=delegate {
    foreach(ToolStripMenuItem item in sizes.DropDownItems)
     item.Checked=(int)item.Tag==(int)Math.Round(scale*100);
   };
   menu.Items.Add(sizes);
   lockItem=new ToolStripMenuItem("穿透锁定（从托盘解除）");lockItem.CheckOnClick=true;lockItem.CheckedChanged+=delegate{locked=lockItem.Checked;if(locked)reactions.Cancel();UpdateClickThrough();};menu.Items.Add(lockItem);
   menu.Items.Add("回到屏幕右下角",null,delegate{ResetPosition();});menu.Items.Add(new ToolStripSeparator());menu.Items.Add("退出奶龙",null,delegate{Close();});
  }
  void UpdatePoseMenu() {
   feetItem.Text=feetDown?"抬起玉足":"放下玉足";
   glassesItem.Text=glasses?"摘下眼镜":"戴上眼镜";
  }
  void ShowMenuPose() {
   actions.Clear();
   reactions.Cancel();
   surprises.Cancel();
   bubbles.Clear();
   lastAction=DeskPose.Idle;
   danceOnce=false;
   SaveSettings();
   Tick(true);
  }
  void UpdateClickThrough(){if(!IsHandleCreated)return;int style=Native.GetWindowLong(Handle,-20);if(locked)style|=0x20;else style&=~0x20;Native.SetWindowLong(Handle,-20,style);}
  void ResetPosition(){Rectangle r=Screen.FromPoint(Cursor.Position).WorkingArea;Location=new Point(r.Right-Width-18,r.Bottom-Height-6);SaveSettings();}
  void ResizePet(int percent) {
   Rectangle area=Screen.FromRectangle(Bounds).WorkingArea;
   scale=percent/100f;
   Size size=ScaledSize;
   int left=Math.Max(area.Left,Math.Min(Right-size.Width,area.Right-size.Width));
   int top=Math.Max(area.Top,Math.Min(Bottom-size.Height,area.Bottom-size.Height));
   Bounds=new Rectangle(new Point(left,top),size);
   SaveSettings();Tick();
  }
  void ClampPosition(){Rectangle union=Screen.AllScreens[0].WorkingArea;foreach(Screen s in Screen.AllScreens)union=Rectangle.Union(union,s.WorkingArea);if(Left<union.Left-100||Top<union.Top-50||Left>union.Right-80||Top>union.Bottom-80){Size size=ScaledSize;Location=new Point(union.Right-size.Width-15,union.Bottom-size.Height-8);}}
  void ReadSettings() {
   try {
    if(!File.Exists(settingsFile))return;
    foreach(string line in File.ReadAllLines(settingsFile)) {
     string[] p=line.Split('=');
     if(p.Length!=2)continue;
     int n; float f;
     if(p[0]=="x"&&int.TryParse(p[1],out n))Left=n;
     if(p[0]=="y"&&int.TryParse(p[1],out n))Top=n;
     if(p[0]=="scale"&&float.TryParse(p[1],System.Globalization.NumberStyles.Float,
         System.Globalization.CultureInfo.InvariantCulture,out f)&&!float.IsNaN(f))
      scale=Math.Max(SizePercentages[0]/100f,Math.Min(SizePercentages[SizePercentages.Length-1]/100f,f));
     if(p[0]=="bubbles")showBubbles=p[1]=="1";
     if(p[0]=="dance")continuous=p[1]=="1";
     if(p[0]=="feet_down")feetDown=p[1]=="1";
     if(p[0]=="glasses")glasses=p[1]=="1";
    }
   }catch{}
  }
  void SaveSettings() {
   if(!live)return;
   try {
    Directory.CreateDirectory(Path.GetDirectoryName(settingsFile));
    File.WriteAllText(settingsFile,"x="+Left+"\ny="+Top+
     "\nscale="+scale.ToString(System.Globalization.CultureInfo.InvariantCulture)+
     "\nbubbles="+(showBubbles?"1":"0")+"\ndance="+(continuous?"1":"0")+
     "\nfeet_down="+(feetDown?"1":"0")+"\nglasses="+(glasses?"1":"0")+"\n",Encoding.UTF8);
   }catch{}
  }
  void WriteHealth() {
   try {
    string path=Path.Combine(Path.GetDirectoryName(settingsFile),"runtime-status.txt");
    Directory.CreateDirectory(Path.GetDirectoryName(path));
    File.WriteAllLines(path,new[]{
     "version=2.9.7","process_id="+Process.GetCurrentProcess().Id,"scale_percent="+(int)Math.Round(scale*100),
     "keyboard_hook="+(keyboardHook!=IntPtr.Zero),"mouse_hook="+(mouseHook!=IntPtr.Zero),
     "key_bubbles="+showBubbles,"key_bindings="+CompactKeyboard.Count,"desk_poses="+sprites.DeskCount,
     "feet_down="+feetDown,"glasses="+glasses,"desk_pose="+lastPose,"surprises_presented="+surprisesPresented,
     "idle_blinks="+idleBlinks,
     "frames="+sprites.Count,"dance_frame="+lastDanceFrame,"dance_audio="+danceAudio.Available,
     "keyboard_events="+keyboardEvents,"mouse_events="+mouseEvents,"frames_presented="+framesPresented,
     "frames_reused="+framesReused,"private_working_set="+Native.PrivateWorkingSet()
    },Encoding.UTF8);
   }catch{}
  }
  void OnPetMouseDown(object sender,MouseEventArgs e) {
   if(locked)return;
   if(e.Button==MouseButtons.Right){reactions.Cancel();menu.Show(Cursor.Position);return;}
   if(e.Button!=MouseButtons.Left)return;
   dragging=true;dragMoved=false;dragMouse=Cursor.Position;dragOrigin=Location;Capture=true;
   if(!paused)reactions.Press(clock.Elapsed.TotalSeconds);
  }
  void OnPetMouseMove(object sender,MouseEventArgs e) {
   if(!dragging)return;
   Point pointer=Cursor.Position;
   int x=pointer.X-dragMouse.X,y=pointer.Y-dragMouse.Y;
   Size threshold=SystemInformation.DragSize;
   if(!dragMoved && Math.Abs(x)*2<threshold.Width && Math.Abs(y)*2<threshold.Height)return;
   dragMoved=true;
   reactions.Cancel();
   Location=new Point(dragOrigin.X+x,dragOrigin.Y+y);
  }
  void OnPetMouseUp(object sender,MouseEventArgs e) {
   if(e.Button!=MouseButtons.Left || !dragging)return;
   dragging=false;
   Capture=false;
   if(dragMoved)SaveSettings();
   else reactions.Release(Cursor.Position);
  }
  bool PointerOverPet(Point screen) {
   Bitmap art=lastSurface;
   if(art==null)return Bounds.Contains(screen);
   int x=screen.X-Left,y=screen.Y-Top;
   int pad=Math.Max(3,(int)Math.Round(6*scale));
   return VisiblePixel(art,x,y)||VisiblePixel(art,x-pad,y)||VisiblePixel(art,x+pad,y)||
    VisiblePixel(art,x,y-pad)||VisiblePixel(art,x,y+pad);
  }
  static bool VisiblePixel(Bitmap art,int x,int y) {
   return x>=0&&y>=0&&x<art.Width&&y<art.Height&&art.GetPixel(x,y).A>=18;
  }
  void Tick(bool forceDesk=false) {
   if(IsDisposed||!IsHandleCreated||(paused&&lastSurface!=null&&!forceDesk))return;
   double now=clock.Elapsed.TotalSeconds;
   bubbles.RemoveAll(delegate(Bubble b){return now-b.Born>=BubbleLifetime;});
   Point pointer=Cursor.Position;
   DeskPose reaction=reactions.Active?reactions.At(now,pointer,PointerOverPet(pointer)):DeskPose.Idle;
   bool dancing=UpdateDance(now,!forceDesk&&reaction==DeskPose.Idle&&!menu.Visible&&CanDance(now));
   int danceFrame=dancing?sprites.DanceFrameAt(dancePosition):-1;
   float cx=Left+221*scale,cy=Top+250*scale;
   float nearby=34*scale;
   double vx=pointer.X-cx,vy=pointer.Y-cy,norm=Math.Sqrt(vx*vx+vy*vy+nearby*nearby);
   double smoothing=1-Math.Exp(-Math.Max(.001,now-lastTick)/.073);
   gazeX+=(float)((vx/norm-gazeX)*smoothing);
   gazeY+=(float)((vy/norm-gazeY)*smoothing);
   lastTick=now;
   DeskPose together=DeskPose.Idle;
   DeskPose pose=dancing?DeskPose.Idle:SelectDeskPose(now,reaction,out together);
   float blink=blinkClock.At(now,!dancing&&SelectedCharacter.SupportsBlink(pose));
   bool hasBubbles=!dancing&&showBubbles&&bubbles.Count!=0;
   bool visualChanged=lastSurface==null || danceFrame!=lastDanceFrame || dancing!=lastDancing || hasBubbles || lastHadBubbles ||
    pose!=lastPose || together!=lastTogether || feetDown!=lastFeetDown || glasses!=lastGlasses || blink!=lastBlink ||
    lastSurface.Size!=Size || lastPresentedLocation!=Location ||
    (!dancing&&(Math.Abs(lastGazeX-gazeX)>.016 || Math.Abs(lastGazeY-gazeY)>.016));
   if(visualChanged) {
    if(canvas==null||canvas.Image.Size!=Size) {
     if(canvas!=null)canvas.Dispose();
     canvas=new LayeredSurface(Size);
    }
    DrawFrame(now,dancing,pose,together,false,canvas.Image,dancePosition,blink);
    canvas.Present(Handle,Location);
    if(pose==DeskPose.Idle&&blink>=.98f&&lastBlink<.98f)idleBlinks++;
    if(pose>=DeskPose.Listening&&pose!=lastPose)surprisesPresented++;
    lastPose=pose;
    lastTogether=together;
    lastFeetDown=feetDown;
    lastGlasses=glasses;
    lastDancing=dancing;
    lastDanceFrame=danceFrame;
    lastHadBubbles=hasBubbles;
    lastGazeX=gazeX;
    lastGazeY=gazeY;
    lastBlink=blink;
    lastPresentedLocation=Location;
    framesPresented++;
   }else framesReused++;
   if(live&&now>=nextHealth){WriteHealth();nextHealth=now+5;}
  }
  bool CanDance(double now){return !paused&&!actions.HasKeyboardFrames&&actions.At(now,false)==DeskPose.Idle&&now-lastKey>.7&&now-lastMouse>.55;}
  void ResetDance() {
   dancePosition=0;dancePlaying=false;
   danceAudio.Dispose();sprites.ReleaseDance();
  }
  bool UpdateDance(double now,bool allowed) {
   if(dancePlaying)dancePosition+=now-lastDanceTick;
   lastDanceTick=now;
   double duration=sprites.DanceDuration;
   bool loop=dancePosition>=duration&&continuous;
   if(dancePosition>=duration&&!continuous)danceOnce=false;
   if(!continuous&&!danceOnce) {
    if(dancePlaying||dancePosition>0)ResetDance();
    return false;
   }
   if(loop)dancePosition%=duration;
   if(!allowed) {
    if(dancePlaying)danceAudio.Stop();
    dancePlaying=false;
    return false;
   }
   if(live&&(!dancePlaying||loop))danceAudio.PlayFrom(dancePosition);
   dancePlaying=true;
   return true;
  }
  DeskPose DeskPoseAt(double now,out DeskPose together) {
   DeskPose pose=actions.NextFrame(now,out together);
   if(actions.ShowingReleaseGap)return DeskPose.Idle;
   if(pose!=DeskPose.Idle){lastAction=pose;return pose;}
   if(TimeSinceInput(now)<IdleDelay)return lastAction;
   lastAction=DeskPose.Idle;
   return lastAction;
  }
  DeskPose SelectDeskPose(double now,DeskPose reaction,out DeskPose together) {
   DeskPose pose=DeskPoseAt(now,out together);
   if(reaction!=DeskPose.Idle){together=DeskPose.Idle;return reaction;}
   DeskPose surprise=surprises.At(now);
   if(surprise!=DeskPose.Idle){together=DeskPose.Idle;return surprise;}
   return pose;
  }
  double TimeSinceInput(double now) {return now-Math.Max(lastKey,Math.Max(lastMouse,lastPointer));}
  public Bitmap Render(bool demo,double? testTime=null) {
    double now=testTime??clock.Elapsed.TotalSeconds;
    bool dancing=!demo&&(continuous||danceOnce)&&CanDance(now);
    DeskPose together=DeskPose.Idle;
    DeskPose pose=demo||dancing?DeskPose.Idle:SelectDeskPose(now,DeskPose.Idle,out together);
    return DrawFrame(now,dancing,pose,together,demo,null,dancePosition);
  }
  Bitmap DrawFrame(double now,bool dancing,DeskPose pose,DeskPose together,bool demo,Bitmap reusable=null,double danceTime=0,float blink=0) {
   Size size=ScaledSize;
   Bitmap surface=reusable??new Bitmap(size.Width,size.Height,PixelFormat.Format32bppPArgb);
   using(Graphics g=Graphics.FromImage(surface)){
    g.Clear(Color.Transparent);g.CompositingMode=CompositingMode.SourceOver;g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;g.ScaleTransform(scale,scale);
    if(dancing){
     Bitmap frame=sprites.Dance(danceTime);
     RectangleF danceView=new RectangleF(88,-30,264,469);
     g.DrawImage(frame,danceView);
     if(glasses)glassesAccessory.DrawDance(g,danceView,sprites.DanceFrameAt(danceTime));
    }else{
     Bitmap frame=sprites.Desk(pose,together,gazeX,gazeY,feetDown,blink);
     RectangleF deskView=new RectangleF(0,186,440,247.63f);
     g.DrawImage(frame,deskView);
     if(glasses)glassesAccessory.DrawDesk(g,deskView,pose,feetDown);
     DrawBubbles(g,now,demo);
    }
   }return surface;}
  void DrawBubbles(Graphics g,double now,bool demo) {
   if(!showBubbles || demo)return;
   float right=383;
   for(int i=bubbles.Count-1;i>=0;i--) {
    Bubble bubble=bubbles[i];
    double age=(now-bubble.Born)/BubbleLifetime;
    if(age<0 || age>=1)continue;
    int slot=bubbles.Count-1-i;
    int alpha=(int)(255*Math.Min(1,(1-age)*3));
    float y=342-31*(float)age-8*(slot%2);
    using(Font font=new Font("Segoe UI",bubble.Text.Length>3?16:18,FontStyle.Bold,GraphicsUnit.Pixel))
    using(StringFormat centered=new StringFormat(StringFormatFlags.NoWrap|StringFormatFlags.NoClip){Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}) {
     float width=Math.Max(32,(float)Math.Ceiling(g.MeasureString(bubble.Text,font,PointF.Empty,centered).Width)+10);
     DrawKeycap(g,bubble.Text,right-width/2,y,width,slot%2==0?3:-4,alpha,font,centered);
     right-=width+5;
    }
   }
  }
  void DrawKeycap(Graphics g,string text,float x,float y,float width,float rotation,int alpha,Font font,StringFormat centered) {
   GraphicsState state=g.Save();
   g.TranslateTransform(x,y);
   g.RotateTransform(rotation);
   RectangleF cap=new RectangleF(-width/2,-14,width,28);
   FillRound(g,new RectangleF(cap.X,cap.Y+3,cap.Width,cap.Height),6,Color.FromArgb(alpha*3/4,134,120,92));
   FillRound(g,cap,6,Color.FromArgb(alpha,255,251,239));
   using(Pen outline=new Pen(Color.FromArgb(alpha,225,209,177),1))
   using(GraphicsPath border=Round(cap,6))g.DrawPath(outline,border);
   using(Brush ink=new SolidBrush(Color.FromArgb(alpha,80,62,35))) {
    g.DrawString(text,font,ink,cap,centered);
   }
   g.Restore(state);
  }
  static GraphicsPath Round(RectangleF r,float radius){float d=Math.Min(radius*2,Math.Min(r.Width,r.Height));GraphicsPath p=new GraphicsPath();p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;}
  static void FillRound(Graphics g,RectangleF r,float radius,Color color){using(GraphicsPath p=Round(r,radius))using(Brush b=new SolidBrush(color))g.FillPath(b,p);}
  static void FillGradient(Graphics g,RectangleF r,float radius,Color top,Color bottom){using(GraphicsPath p=Round(r,radius))using(Brush b=new LinearGradientBrush(r,top,bottom,LinearGradientMode.Vertical))g.FillPath(b,p);}
  protected override void WndProc(ref Message m){if(m.Msg==0x84&&lastSurface!=null&&!locked&&!dragging){long p=m.LParam.ToInt64();int x=(short)(p&0xffff)-Left,y=(short)((p>>16)&0xffff)-Top;if(x<0||y<0||x>=lastSurface.Width||y>=lastSurface.Height||lastSurface.GetPixel(x,y).A<15){m.Result=new IntPtr(-1);return;}}base.WndProc(ref m);}
 }
 static class Native {
  [StructLayout(LayoutKind.Sequential)] struct MemoryInfo {
   public uint Size,PageFaults;
   public UIntPtr PeakWorkingSet,WorkingSet,PeakPagedPool,PagedPool,PeakNonPagedPool,NonPagedPool,
                  Commit,PeakCommit,PrivateCommit,PrivateWorkingSet;
   public ulong SharedCommit;
  }
  [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
  [DllImport("psapi.dll",ExactSpelling=true)] static extern bool GetProcessMemoryInfo(IntPtr process,ref MemoryInfo info,uint size);
  public static ulong PrivateWorkingSet(){
   var info=new MemoryInfo{Size=(uint)Marshal.SizeOf(typeof(MemoryInfo))};
   return GetProcessMemoryInfo(GetCurrentProcess(),ref info,info.Size)?info.PrivateWorkingSet.ToUInt64():0;
  }
  public delegate IntPtr HookProc(int code,IntPtr wParam,IntPtr lParam);
  [StructLayout(LayoutKind.Sequential)] public struct Point {public int X,Y;public Point(int x,int y){X=x;Y=y;}}
  [StructLayout(LayoutKind.Sequential)] public struct Size {public int Width,Height;public Size(int w,int h){Width=w;Height=h;}}
  [StructLayout(LayoutKind.Sequential,Pack=1)]public struct Blend{public byte BlendOp,BlendFlags,SourceConstantAlpha,AlphaFormat;}
  [StructLayout(LayoutKind.Sequential)]public struct MouseData{public Point Point;public uint MouseDataValue,Flags,Time;public IntPtr ExtraInfo;}
  [DllImport("user32.dll")]public static extern bool SetProcessDPIAware();
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]public static extern IntPtr GetModuleHandle(string name);
  [DllImport("user32.dll",SetLastError=true)]public static extern IntPtr SetWindowsHookEx(int id,HookProc proc,IntPtr module,uint thread);
  [DllImport("user32.dll")]public static extern bool UnhookWindowsHookEx(IntPtr hook);
  [DllImport("user32.dll")]public static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr wParam,IntPtr lParam);
  [DllImport("user32.dll")]public static extern IntPtr GetDC(IntPtr hWnd);
  [DllImport("user32.dll")]public static extern int ReleaseDC(IntPtr window,IntPtr dc);
  [DllImport("gdi32.dll")]public static extern IntPtr CreateCompatibleDC(IntPtr dc);
  [DllImport("gdi32.dll")]public static extern bool DeleteDC(IntPtr dc);
  [DllImport("gdi32.dll")]public static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
  [DllImport("gdi32.dll")]public static extern bool DeleteObject(IntPtr obj);
  [DllImport("user32.dll",SetLastError=true)]public static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dstDc,ref Point dst,ref Size size,IntPtr srcDc,ref Point src,uint color,ref Blend blend,uint flags);
  [DllImport("user32.dll")]public static extern int GetWindowLong(IntPtr hwnd,int index);
  [DllImport("user32.dll")]public static extern int SetWindowLong(IntPtr hwnd,int index,int value);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]public static extern IntPtr SendMessage(IntPtr hwnd,uint msg,IntPtr wParam,IntPtr lParam);
 }
}

using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace NaiLongDesktop {
 // GDI+ renders into the same pixels as UpdateLayeredWindow reads.
 sealed class LayeredSurface : IDisposable {
  IntPtr dc, dib, previous;
  public Bitmap Image { get; private set; }
  public LayeredSurface(Size size) {
   IntPtr screen=Native.GetDC(IntPtr.Zero);
   if(screen==IntPtr.Zero)throw new Win32Exception();
   try {
    dc=Native.CreateCompatibleDC(screen);
    if(dc==IntPtr.Zero)throw new Win32Exception();
    var info=new BitmapInfo { HeaderSize=40,Width=size.Width,Height=-size.Height,Planes=1,BitsPerPixel=32 };
    IntPtr pixels;
    dib=CreateDIBSection(dc,ref info,0,out pixels,IntPtr.Zero,0);
    if(dib==IntPtr.Zero || pixels==IntPtr.Zero)throw new Win32Exception();
    previous=Native.SelectObject(dc,dib);
    if(previous==IntPtr.Zero || previous==new IntPtr(-1))throw new Win32Exception();
    Image=new Bitmap(size.Width,size.Height,size.Width*4,PixelFormat.Format32bppPArgb,pixels);
   } catch {
    Dispose();
    throw;
   } finally {
    Native.ReleaseDC(IntPtr.Zero,screen);
   }
  }

  public void Present(IntPtr hwnd,Point location) {
   var position=new Native.Point(location.X,location.Y);
   var origin=new Native.Point(0,0);
   var size=new Native.Size(Image.Width,Image.Height);
   var blend=new Native.Blend { SourceConstantAlpha=255, AlphaFormat=1 };
   if(!Native.UpdateLayeredWindow(hwnd,IntPtr.Zero,ref position,ref size,dc,ref origin,0,ref blend,2))
    throw new Win32Exception();
  }

  public void Dispose() {
   if(Image!=null){Image.Dispose();Image=null;}
   if(previous!=IntPtr.Zero && previous!=new IntPtr(-1)){Native.SelectObject(dc,previous);previous=IntPtr.Zero;}
   if(dib!=IntPtr.Zero){Native.DeleteObject(dib);dib=IntPtr.Zero;}
   if(dc!=IntPtr.Zero){Native.DeleteDC(dc);dc=IntPtr.Zero;}
  }

  [StructLayout(LayoutKind.Sequential)] struct BitmapInfo {
   public uint HeaderSize;
   public int Width,Height;
   public ushort Planes,BitsPerPixel;
   public uint Compression,ImageSize;
   public int HorizontalResolution,VerticalResolution;
   public uint ColorsUsed,ImportantColors,Color;
  }

  [DllImport("gdi32.dll",SetLastError=true)]
  static extern IntPtr CreateDIBSection(IntPtr dc,ref BitmapInfo info,uint usage,
    out IntPtr pixels,IntPtr section,uint offset);
 }
}

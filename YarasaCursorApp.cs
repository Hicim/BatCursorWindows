﻿﻿﻿using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;
using Imaging = System.Drawing.Imaging;

namespace YarasaCursor
{
    // --- Persistent Settings ---
    public partial class AppSettings
    {
        public bool UseSticker = false;
        public double Size = 60;
        public double Speed = 5;
        public int AnimationSpeed = 100;
        public double FollowDistance = 85;
        public double PlayRadius = 150;
        public double Opacity = 100;
        public bool FollowMouse = true;
        public bool AutoBehavior = true;
        public bool FlipDirection = true;
        public bool AlwaysOnTop = true;
        public bool ClickThrough = false;
        public bool Romance=true,Drama=true,Collisions=true;
        public int Fps=90;
        public bool ShowFps=true;
        public int[] Pair={-1,-1,-1,-1,-1,-1},Ex={-1,-1,-1,-1,-1,-1},Cool=new int[6];
        public void ClearPairs(){TogetherSince=new long[6];LastParty=new long[6];Separated=new long[6];for(int i=0;i<6;i++){Pair[i]=Ex[i]=-1;Cool[i]=0;}}
        public bool PanelMotion = true;
        public bool ShowShadow = true;
        public bool NightCorners = false;
        public bool PetVisible = true;
        public bool RunAtStartup = true;
        public bool ScrollRoll = false;
        public bool SleepFade = false;
        public bool FreeRoam = false;
        public bool PauseForGames = false;
        public string ExtraGames = "";
        public string[] PetMenuOrder;
        internal static readonly string[] DefaultHidden={"short","roam","sit","play","stretch","purr","sticker","theme","through"};
        public string[] HiddenMenuItems=(string[])DefaultHidden.Clone();
        public bool Hearts=true, Naps=true, CornerLoops=true, FollowLine=true;
        public int Follower, Weather;
        public string[] Names={"Gece","Pembe","Mavi","Nane","Tarçın","Leylak"};
        public int[] Bonds=new int[36];
        public bool Memory=true;
        public bool[] Extras={true,true,true,false,true};
        public bool Personalities=true, Wave=true;
        public bool CatchUp=true, ParkEnabled=true;
        public bool English, UpdateAlerts=true;
        public int ParkSeconds=360, Darkness=50, SoloSeconds=180;
        public bool Explore=true,Hugs=false;
        public int[] Rounds=new int[6];
        public bool DarkTheme = true;
        public int Landscape;
        public bool TourComplete;
        public int TourIndex;
        public int[] TourMilliseconds=new int[7];
        public double PetX = -1;
        public double PetY = -1;
    }

    // --- Animation Definition & Loaded Frames ---
    public class AnimDef
    {
        public string Id;
        public string Tr;
        public string En;
        public bool AutoLoop;
        public AnimDef(string id, string tr, string en, bool autoLoop = true)
        {
            Id = id; Tr = tr; En = en; AutoLoop = autoLoop;
        }
    }

    public class AnimData
    {
        public AnimDef Def;
        internal bool Motion;
        public List<SpriteFrame> Frames = new List<SpriteFrame>();
        public List<int> DelaysMs = new List<int>();
        private int[] _ends;
        public SpriteFrame Sample(double seconds){
            if(_ends==null){
                _ends=new int[Frames.Count];
                int end=0;
                for(int i=0;i<_ends.Length;i++)_ends[i]=end+=DelaysMs[i];
            }
            int ms=(int)(seconds*1000)%_ends[_ends.Length-1];
            int lo=0,hi=_ends.Length-1;
            while(lo<hi){
                int mid=(lo+hi)/2;
                if(ms<_ends[mid])hi=mid;else lo=mid+1;
            }
            return Frames[lo];
        }
    }

    // Bundled GIFs repeat each pixel in a 4x4 block. Keep their original colors and
    // one byte per logical pixel. Reuse a single WPF surface per visible image.
    public sealed class SpriteFrame
    {
        public readonly int Width, Height;
        private readonly int[] _colors;
        private readonly byte[] _indices;
        [ThreadStatic] private static int[] _expanded;

        public SpriteFrame(int w, int h, int[] colors, byte[] indices = null)
        {
            Width = w; Height = h; _colors = colors; _indices = indices;
        }

        private static int Tint(int color,int model)
        {
            if(color==0||model<2)return color;
            int c=color&0xffffff;
            if(model<=4){
                if(c==0x18181C)c=model==2?0x3884D3:model==3?0x35B691:0xE98C39;
                else if(c==0x242832||c==0x4f4e66)c=model==2?0x20417A:model==3?0x1D655E:0x94402A;
            }else{
                if(c==0xffb8cc)c=0xDCC0FF;
                else if(c==0xf782ac)c=0xB185EC;
                else if(c==0x8b385f||c==0xd04b83)c=0x683A99;
                else if(c==0xffd7df)c=0xF4E0FF;
                else if(c==0xff416e)c=0x74DCD6;
            }
            return unchecked((int)0xff000000)|c;
        }

        static readonly int[] Blue={0x212975,0x356de9,0x97ddff},Gold={0x9b4920,0xffa727,0xffea89},
            Accessory={0x8c1938,0xe61c48,0xffddd5,0x19996e,0xff88c1,0xffdb54,0x912458};
        void PaintMask(int[] pixels,int slot,int[] palette){
            foreach(ushort e in ScarfMasks.Get(ScarfClip+slot*100,ScarfIndex))
                pixels[e&4095]=unchecked((int)0xff000000)|palette[e>>12];
        }
        internal int ScarfClip,ScarfIndex;
        private static readonly int[] Reds={unchecked((int)0xff8e1532),unchecked((int)0xffe51d39),unchecked((int)0xffff6061)};
        public void Draw(Image image,int model=0,int scarf=0)
        {
            if (ReferenceEquals(image.Tag, this)) return;
            WriteableBitmap surface = image.Source as WriteableBitmap;
            if (surface == null || surface.PixelWidth != Width || surface.PixelHeight != Height)
            {
                surface = new WriteableBitmap(Width, Height, 96, 96, PixelFormats.Pbgra32, null);
                image.Source = surface;
            }
            int[] pixels = _colors;
            if (_indices != null || model>=2)
            {
                int count=Width*Height;
                if (_expanded == null || _expanded.Length < count) _expanded = new int[count];
                pixels = _expanded;
                for (int i=0;i<count;i++) {
                    int color=_colors[_indices==null?i:_indices[i]];
                    pixels[i]=model<2?color:Tint(color,model);
                }
            }
            if(scarf!=0 && PetController.Girl(model) && ScarfClip>0 && Width==64 && Height==64 && _indices!=null){
                int color=scarf&3,hat=(scarf>>2)&3;
                if(color!=0)PaintMask(pixels,0,color==1?Reds:color==2?Blue:Gold);
                if(hat!=0)PaintMask(pixels,hat,Accessory);
                if((scarf&16)!=0)PaintMask(pixels,4,Accessory);
            }
            surface.WritePixels(new Int32Rect(0, 0, Width, Height), pixels, Width * 4, 0);
            image.Tag = this;
        }
    }

    internal sealed class AnimationCache
    {
        // Four travel clips, two interaction clips and a panel preview.
        private const int Capacity = 7;
        private readonly List<AnimData> _recent = new List<AnimData>(Capacity);
        private readonly string _root;
        private readonly int[] _stripe = new int[256 * 4];
        private readonly Dictionary<int, byte> _indices = new Dictionary<int, byte>();
        private bool _sticker;

        public AnimationCache(string root) { _root = root; }
        public void Clear() { _recent.Clear(); }

        public AnimData Get(string id, bool sticker)
        {
            if (sticker != _sticker)
            {
                Clear();
                _sticker = sticker;
            }
            AnimData data = Find(id);
            if (data == null && id != "01_idle") data = Find("01_idle");
            return data;
        }

        private AnimData Find(string id)
        {
            for (int i = 0; i < _recent.Count; i++)
            {
                AnimData hit = _recent[i];
                if (hit.Def.Id != id) continue;
                if (i != 0)
                {
                    _recent.RemoveAt(i);
                    _recent.Insert(0, hit);
                }
                return hit.Frames.Count == 0 ? null : hit;
            }
            bool pink = id.StartsWith("pink_", StringComparison.Ordinal);
            string key = pink ? id.Substring(5) : id;
            foreach (AnimDef original in PetController.Defs)
            {
                if (original.Id != key) continue;
                AnimDef def = pink ? new AnimDef(id, original.Tr, original.En, original.AutoLoop) : original;
                AnimData data = Decode(def, _sticker) ?? Decode(def, !_sticker);
                if(pink && data!=null){
                    int clip=int.Parse(key.Substring(0,2));
                    for(int i=0;i<data.Frames.Count;i++){
                        data.Frames[i].ScarfClip=clip;
                        data.Frames[i].ScarfIndex=i+(data.Motion?0:256);
                    }
                }
                if (_recent.Count == Capacity) _recent.RemoveAt(Capacity - 1);
                _recent.Insert(0, data ?? new AnimData { Def = def });
                return data;
            }
            return null;
        }

        // Optional indexed 64x64 clips. A replaced GIF takes priority over stale data.
        private AnimData ReadMotion(AnimDef def, string source)
        {
            string path = System.IO.Path.Combine(_root, "motion", new FileInfo(source).Directory.Name, def.Id + ".gz");
            try
            {
                if (!File.Exists(path) || File.GetLastWriteTimeUtc(source) > File.GetLastWriteTimeUtc(path)) return null;
                using (var file = File.OpenRead(path))
                using (var zip = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress))
                using (var reader = new BinaryReader(zip))
                {
                    if (reader.ReadInt32() != new FileInfo(source).Length) return null;
                    int count = reader.ReadInt32();
                    if (count < 1 || count > 256) return null;
                    var data = new AnimData { Def = def };
                    int[] palette = new int[256];
                    for (int i = 0; i < 256; i++) palette[i] = reader.ReadInt32();
                    for (int i = 0; i < count; i++)
                    {
                        int delay = reader.ReadUInt16();
                        if (delay < 1) return null;
                        data.DelaysMs.Add(delay);
                    }
                    data.Motion=true;
                    int scarfId=def.Id.StartsWith("pink_",StringComparison.Ordinal)?int.Parse(def.Id.Substring(5,2)):0;
                    byte[] previous=null,buffer=new byte[4096];
                    for (int i = 0; i < count; i++){
                        int offset=0;
                        while(offset<4096){
                            int n=reader.Read(buffer,offset,4096-offset);
                            if(n==0)return null;
                            offset+=n;
                        }
                        int j=0;
                        if(previous!=null)while(j<4096 && buffer[j]==previous[j])j++;
                        if(j==4096 && (scarfId==0 || ReferenceEquals(ScarfMasks.Get(scarfId,i),ScarfMasks.Get(scarfId,i-1))))data.Frames.Add(data.Frames[i-1]);
                        else{
                            previous=buffer;buffer=new byte[4096];
                            data.Frames.Add(new SpriteFrame(64,64,palette,previous));
                        }
                    }
                    return data;
                }
            }
            catch (InvalidDataException) { return null; }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        private AnimData Decode(AnimDef def, bool sticker)
        {
            string path = System.IO.Path.Combine(_root, sticker ? "animasyonlar_sticker" : "animasyonlar", def.Id + ".gif");
            if (!File.Exists(path)) return null;
            AnimData smooth = ReadMotion(def, path);
            if (smooth != null) return smooth;
            try
            {
                using (FileStream stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (Drawing.Bitmap gif = (Drawing.Bitmap)Drawing.Image.FromStream(stream))
                {
                    AnimData data = new AnimData { Def = def };
                    _indices.Clear();
                    int[] palette = new int[256];
                    int count = gif.GetFrameCount(Imaging.FrameDimension.Time);
                    byte[] delays = null;
                    if (Array.IndexOf(gif.PropertyIdList, 0x5100) >= 0)
                        delays = gif.GetPropertyItem(0x5100).Value;
                    for (int i = 0; i < count; i++)
                    {
                        gif.SelectActiveFrame(Imaging.FrameDimension.Time, i);
                        int cs = delays != null && delays.Length >= (i + 1) * 4 ? BitConverter.ToInt32(delays, i * 4) : 0;
                        data.DelaysMs.Add(cs > 0 ? Math.Max(25, cs * 10) : 80);
                        data.Frames.Add(ReadFrame(gif, palette));
                    }
                    return count == 0 ? null : data;
                }
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (ArgumentException) { return null; }
            catch (ExternalException) { return null; }
        }

        private SpriteFrame ReadFrame(Drawing.Bitmap gif, int[] palette)
        {
            int w = gif.Width, h = gif.Height;
            Imaging.BitmapData bits = gif.LockBits(new Drawing.Rectangle(0, 0, w, h),
                Imaging.ImageLockMode.ReadOnly, Imaging.PixelFormat.Format32bppPArgb);
            try
            {
                if (w == 256 && h == 256 && bits.Stride == w * 4)
                {
                    SpriteFrame compact = TryCompact(bits, palette);
                    if (compact != null) return compact;
                }
                // Keep custom replacements at full resolution if they have finer detail.
                int[] pixels = new int[checked(w * h)];
                for (int y = 0; y < h; y++)
                    Marshal.Copy(IntPtr.Add(bits.Scan0, y * bits.Stride), pixels, y * w, w);
                return new SpriteFrame(w, h, pixels);
            }
            finally { gif.UnlockBits(bits); }
        }

        private SpriteFrame TryCompact(Imaging.BitmapData bits, int[] palette)
        {
            byte[] indices = new byte[64 * 64];
            for (int y = 0; y < 64; y++)
            {
                Marshal.Copy(IntPtr.Add(bits.Scan0, y * 4 * bits.Stride), _stripe, 0, _stripe.Length);
                for (int x = 0; x < 64; x++)
                {
                    int color = _stripe[x * 4];
                    for (int j = x * 4; j < _stripe.Length; j += 256)
                        if (_stripe[j] != color || _stripe[j+1] != color || _stripe[j+2] != color || _stripe[j+3] != color)
                            return null;
                    byte index;
                    if (!_indices.TryGetValue(color, out index))
                    {
                        if (_indices.Count == palette.Length) return null;
                        index = (byte)_indices.Count;
                        palette[index] = color;
                        _indices.Add(color, index);
                    }
                    indices[y * 64 + x] = index;
                }
            }
            return new SpriteFrame(64, 64, palette, indices);
        }
    }


    // --- Win32 Native Helpers ---
    internal static class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X; public int Y; }

        [DllImport("user32.dll")]
        public static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        internal static extern bool SetWindowPos(IntPtr handle, IntPtr after, int x,int y,int width,int height,uint flags);
        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_TOOLWINDOW = 0x00000080;

        // Low-level mouse hook for global scroll-wheel detection
        public const int WH_MOUSE_LL = 14;
        public const int WM_MOUSEWHEEL = 0x020A;

        public delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);
    }

    // Only inspect the foreground window. Cache its executable while focus stays put.
    internal sealed class GameWindow
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, out int pid);
        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr window, out RECT rect);
        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr window, ref Native.POINT point);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr window, StringBuilder buffer, int capacity);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr window, StringBuilder buffer, int capacity);
        [DllImport("kernel32.dll")]
        private static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern bool QueryFullProcessImageName(IntPtr process, int flags, StringBuilder path, ref int size);
        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr handle);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr window, out RECT rect);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")]
        private static extern IntPtr GetTopWindow(IntPtr parent);
        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr window,uint command);
        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr window,int attribute,out int value,int size);

        internal Drawing.Rectangle Desktop;
        internal bool FrontBounds(out Drawing.Rectangle bounds)
        {
            var foreground=GetForegroundWindow();
            if(WindowBounds(foreground,out bounds))return true;
            IntPtr h=GetTopWindow(IntPtr.Zero);
            for(int n=0;n<384&&h!=IntPtr.Zero;n++,h=GetWindow(h,2)){
                if(h!=foreground&&WindowBounds(h,out bounds))return true;
            }
            return false;
        }

        private bool WindowBounds(IntPtr h,out Drawing.Rectangle bounds)
        {
            bounds=Drawing.Rectangle.Empty;
            int pid;
            RECT r;
            if(h==IntPtr.Zero || GetWindowThreadProcessId(h,out pid)==0 ||
                pid==_ownPid || !IsWindowVisible(h) || IsIconic(h) || !GetWindowRect(h,out r) ||
                r.Right-r.Left<180 || r.Bottom-r.Top<120)return false;
            int cloaked;
            if((Native.GetWindowLong(h,Native.GWL_EXSTYLE)&Native.WS_EX_TOOLWINDOW)!=0 ||
                (DwmGetWindowAttribute(h,14,out cloaked,4)==0&&cloaked!=0))return false;
            var name=new StringBuilder(128);
            GetClassName(h,name,name.Capacity);
            string kind=name.ToString();
            if(kind=="Progman"||kind=="WorkerW"||kind=="Shell_TrayWnd"||
               kind=="Shell_SecondaryTrayWnd"||kind=="#32768"||kind=="Windows.UI.Core.CoreWindow")return false;
            bounds=Drawing.Rectangle.FromLTRB(r.Left,r.Top,r.Right,r.Bottom);
            if(!Desktop.IsEmpty){
                bounds=Drawing.Rectangle.Intersect(bounds,Desktop);
                if(bounds.Width<180||bounds.Height<120)return false;
            }
            return true;
        }

        private static readonly HashSet<string> Games = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "cs2", "csgo", "valorant", "valorant-win64-shipping", "minecraft", "minecraft.windows",
            "minecraft.windows.gdk", "fortniteclient-win64-shipping", "league of legends", "robloxplayerbeta",
            "gta5", "gta5_enhanced", "rdr2", "r5apex", "dota2", "overwatch", "rainbowsix", "tslgame",
            "rocketleague", "terraria", "stardew valley", "fallguys_client_game", "eldenring"
        };
        private static readonly HashSet<string> DesktopApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "explorer", "shellexperiencehost", "startmenuexperiencehost", "searchhost", "lockapp",
            "chrome", "msedge", "firefox", "opera", "brave", "vivaldi", "vlc", "mpv", "potplayermini64",
            "steam", "steamwebhelper", "epicgameslauncher", "riotclientux", "riotclientservices",
            "minecraftlauncher", "battle.net", "discord", "code", "powerpnt", "obs64", "windowsterminal"
        };

        private readonly int _ownPid = Process.GetCurrentProcess().Id;
        private IntPtr _lastWindow;
        private int _lastPid;
        private string _path, _className;

        private static string ImagePath(int pid)
        {
            const uint QueryLimitedInformation = 0x1000;
            IntPtr handle = OpenProcess(QueryLimitedInformation, false, pid);
            if (handle != IntPtr.Zero)
            {
                try
                {
                    int size = 1024;
                    StringBuilder path = new StringBuilder(size);
                    if (QueryFullProcessImageName(handle, 0, path, ref size)) return path.ToString();
                }
                finally { CloseHandle(handle); }
            }
            try { using (Process p = Process.GetProcessById(pid)) return p.ProcessName + ".exe"; }
            catch (ArgumentException) { return ""; }
            catch (InvalidOperationException) { return ""; }
            catch (Win32Exception) { return ""; }
        }

        private static bool FullScreen(IntPtr window)
        {
            RECT client;
            Native.POINT origin = new Native.POINT();
            if (!GetClientRect(window, out client) || !ClientToScreen(window, ref origin)) return false;
            Drawing.Rectangle monitor = Forms.Screen.FromHandle(window).Bounds;
            return origin.X <= monitor.Left + 2 && origin.Y <= monitor.Top + 2 &&
                origin.X + client.Right >= monitor.Right - 2 && origin.Y + client.Bottom >= monitor.Bottom - 2;
        }

        internal static bool Matches(string path, string windowClass, string title, bool fullScreen, string extraGames)
        {
            if (windowClass == "Progman" || windowClass == "WorkerW" || windowClass == "Shell_TrayWnd") return false;
            string name = System.IO.Path.GetFileNameWithoutExtension(path);
            if (Games.Contains(name)) return true;
            if (!string.IsNullOrWhiteSpace(extraGames))
            {
                foreach (string entry in extraGames.Split(',', ';'))
                {
                    string game = entry.Trim();
                    if (game.Length > 0 && (game.Equals(name, StringComparison.OrdinalIgnoreCase) ||
                        game.Equals(name + ".exe", StringComparison.OrdinalIgnoreCase))) return true;
                }
            }
            if (DesktopApps.Contains(name)) return false;
            if (name.Equals("javaw", StringComparison.OrdinalIgnoreCase) ||
                name.Equals("java", StringComparison.OrdinalIgnoreCase) ||
                name.Equals("ApplicationFrameHost", StringComparison.OrdinalIgnoreCase))
            {
                if (title.IndexOf("Minecraft", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    windowClass == "GLFW30" || windowClass == "LWJGL") return true;
            }
            if (windowClass == "UnityWndClass" || windowClass == "UnrealWindow" ||
                windowClass == "Valve001" || name.EndsWith("-Win64-Shipping", StringComparison.OrdinalIgnoreCase))
                return true;
            return fullScreen || path.IndexOf(@"\steamapps\common\", StringComparison.OrdinalIgnoreCase) >= 0 ||
                path.IndexOf(@"\XboxGames\", StringComparison.OrdinalIgnoreCase) >= 0 ||
                path.IndexOf(@"\Epic Games\", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public bool IsActive(string extraGames, bool previouslyPaused)
        {
            IntPtr window = GetForegroundWindow();
            // Windows can have no foreground window for an instant during a focus switch.
            if (window == IntPtr.Zero) return previouslyPaused;
            int pid;
            if (GetWindowThreadProcessId(window, out pid) == 0 || pid == _ownPid || IsIconic(window)) return false;
            if (window != _lastWindow || pid != _lastPid)
            {
                _lastWindow = window;
                _lastPid = pid;
                _path = ImagePath(pid);
                StringBuilder buffer = new StringBuilder(256);
                GetClassName(window, buffer, buffer.Capacity);
                _className = buffer.ToString();
            }
            string title = "";
            if (_path.EndsWith("javaw.exe", StringComparison.OrdinalIgnoreCase) ||
                _path.EndsWith("java.exe", StringComparison.OrdinalIgnoreCase) ||
                _path.EndsWith("ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase))
            {
                StringBuilder buffer = new StringBuilder(256);
                GetWindowText(window, buffer, buffer.Capacity);
                title = buffer.ToString();
            }
            return Matches(_path, _className, title, FullScreen(window), extraGames);
        }
    }

    // --- Main Application ---
    public class Program
    {
        private static Mutex _mutex;
        public static void ReleaseSingleInstance()
        {
            if (_mutex != null) { try { _mutex.ReleaseMutex(); _mutex.Dispose(); } catch { } _mutex = null; }
        }

        [STAThread]
        public static void Main(string[] args)
        {
            AppDomain.CurrentDomain.UnhandledException+=delegate(object o,UnhandledExceptionEventArgs ev){LifeArt.Log(ev.ExceptionObject as Exception);};
            bool createdNew;
            _mutex = new Mutex(true, "YarasaCursor_SingleInstance_Mutex", out createdNew);
            if (!createdNew)
            {
                MessageBox.Show(L.T("Bat Cursor Windows zaten çalışıyor! Sağ alttaki sistem tepsisinden açabilirsin.", "Bat Cursor Windows is already running. Open it from the system tray."),
                    "Bat Cursor Windows", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
            Application app = new Application();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            bool startMinimized = (args != null && args.Length > 0 && args[0] == "--tray");
            PetController controller = new PetController(app, startMinimized);
            controller.Start();
            app.Run();
        }
    }

    public partial class PetController
    {
        public const string HangingSleep = "18_hanging_sleep";
        public const string Play = "17_play", Bounce = "19_ball_bounce", Hop = "20_hop";
        public const double MinPlayRadius = 40, MaxPlayRadius = 500;
        public static readonly AnimDef[] Defs = new AnimDef[]
        {
            new AnimDef("01_idle",          "Bekleme",          "Idle"),
            new AnimDef("02_walk",          "Yürüme",           "Walk"),
            new AnimDef("03_run",           "Koşma",            "Run"),
            new AnimDef("04_sit",           "Oturma",           "Sit"),
            new AnimDef("05_loading",       "Yükleniyor",       "Loading"),
            new AnimDef("06_sleep",         "Uyuma",            "Sleep"),
            new AnimDef("07_wake_up",       "Uyanma",           "Wake up", false),
            new AnimDef("08_left_paw",      "Sol Kanat",        "Left paw", false),
            new AnimDef("09_right_paw",     "Sağ Kanat",        "Right paw", false),
            new AnimDef("10_both_paws",     "İki Kanat",        "Both paws", false),
            new AnimDef("11_drag",          "Sürükleme",        "Drag"),
            new AnimDef("12_spin_and_fall", "Dönme ve Düşme",   "Spin and fall"),
            new AnimDef("13_purr_and_turn", "Mırlama",          "Purr and turn", false),
            new AnimDef("14_stretch",       "Gerinme",          "Stretch", false),
            new AnimDef("15_talk",          "Konuşma",          "Talk", false),
            new AnimDef("16_roll",          "Yuvarlanma",       "Roll", false),
            new AnimDef(Play,               "Oynama",           "Play"),
            new AnimDef(HangingSleep,       "Baş Aşağı Uyuma",  "Hanging sleep"),
            new AnimDef(Bounce,             "Top Sektirme",     "Ball bounce"),
            new AnimDef(Hop,                "Zıplama",          "Hop"),
            new AnimDef("21_greet", "Selam", "Greeting"),
            new AnimDef("22_heart", "Kalp Gönder", "Send a heart"),
            new AnimDef("23_high_five", "Çak Beşlik", "High five"),
            new AnimDef("24_dance", "Dans", "Dance"),
            new AnimDef("25_hearts", "Kalp Yağmuru", "Heart shower"),
            new AnimDef("26_figure","Sekiz Çiz","Figure eight"),
            new AnimDef("27_doze","Şekerleme","Doze"),
            new AnimDef("28_curious","Merak","Curious"),
            new AnimDef("29_love","Kalp Mesajı","Love note"),
            new AnimDef("30_flip","Hava Taklası","Sky flip"),
            new AnimDef("31_song","Melodi","Humming"),
            new AnimDef("32_party","Konfeti","Confetti"),
            new AnimDef("33_hug","İmlece Sarıl","Cursor hug"),
            new AnimDef("34_wow","Şaşırma","Surprise"),
            new AnimDef("35_watch","İzleme","Watch"),
            new AnimDef("36_laugh","Kıkırdama","Giggle"),
            new AnimDef("37_idea","Fikir","Idea"),
            new AnimDef("38_ledge","Kenarda Yürü","Ledge walk"),
            new AnimDef("39_cling","Pencereye Asıl","Hang on"),
            new AnimDef("40_spark","Hayranlık","Admire"),
            new AnimDef("41_sneeze","Hapşırma","Sneeze"),
            new AnimDef("42_scratch","Kaşınma","Scratch"),
            new AnimDef("43_hiccup","Hıçkırma","Hiccup"),
            new AnimDef("44_blush","Utanma","Blush"),
            new AnimDef("45_cry","Ağlama","Cry"),
            new AnimDef("46_laugh","Kahkaha","Laugh"),
            new AnimDef("47_groom","Kanat temizle","Groom"),
            new AnimDef("48_dizzy","Baş dönmesi","Dizzy"),
            new AnimDef("49_gasp","Şaşkınlık","Gasp"),
            new AnimDef("50_flower","Çiçek ver","Flower"),
            new AnimDef("51_embrace","Sarılma","Embrace"),
            new AnimDef("52_sulk","Küsme","Sulk"),
            new AnimDef("53_read","Kitap oku","Read"),
            new AnimDef("54_music","Kulaklık","Headphones"),
            new AnimDef("55_photo","Fotoğraf","Camera"),
            new AnimDef("56_rain","Şemsiye","Umbrella"),
            new AnimDef("57_star","Yıldız yakala","Catch star"),
            new AnimDef("58_peek","Saklanma","Peek"),
            new AnimDef("59_dream","Rüya","Dream"),
            new AnimDef("60_win","Zafer dansı","Victory"),
            new AnimDef("61_type","Yazı yaz","Type"),
            new AnimDef("62_swing","Sallanma","Swing"),
        };

        private readonly Application _app;
        private readonly bool _startMinimized;
        private readonly string _baseDir;
        private readonly string _settingsPath;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();

        private AppSettings _settings = new AppSettings();
        private readonly AnimationCache _animations;
        private Rect _panelBounds = Rect.Empty;
        private bool _panelMaximized;
        internal int PreviewModel;

        private PetWindow _petWin;
        private PlayCircleWindow _playCircle;
        private readonly List<string> _playChoices = new List<string>(3);
        private string _playAction = Play;
        private int _loopsLeft;
        private double _playPause;
        private Point _playCenter, _playFrom, _playTarget;
        private Rect _playScreen;
        private double _playElapsed, _playDuration;
        private bool _menuOpen;
        public bool Playing
        {
            get { return _manualLockAnim == Play; }
        }
        private ControlWindow _ctrlWin;
        private Forms.NotifyIcon _tray;

        // Runtime animation & behavior state
        private string _currentAnim = "01_idle";
        private string _manualLockAnim = null; // null = auto smart behavior
        private int _frameIndex = 0;
        private double _frameElapsedMs = 0;
        private string _oneShotNextAnim = null;

        private int _previewFrameIndex = 0;
        internal void RestartPreview(){_previewFrameIndex=0;_previewElapsedMs=0;}
        private double _previewElapsedMs = 0;

        private double _petX = 300;
        private double _petY = 300;
        private double _lastMouseX = 0;
        private double _lastMouseY = 0;
        private double _idleSeconds = 0;
        private double _randomActionCooldown = 12;
        private double _roamRollCooldown = 16;
        private bool _isRoaming = false;
        private double _roamTimeLeft = 0;
        public bool ContinuousRoam { get { return _isRoaming && double.IsPositiveInfinity(_roamTimeLeft); } }
        private int _lastRoamSecShown = -1;
        private double _roamPauseLeft = 0;
        private double _roamTargetX = 300;
        private double _roamTargetY = 300;
        private bool _facingRight = false;
        private bool _isFollowingMove = false;
        private double _flipCooldown = 0;
        private bool _isDragging = false;
        private double _dragStartX, _dragStartY;
        private double _dragOffsetX, _dragOffsetY;
        private bool _dragMoved = false;
        private bool _isFalling = false;
        private double _fallVelY = 0;
        private double _fallTargetY = 0;
        private double _currentOpacity = 1.0;
        private int _clickCycleIdx = 0;
        private int _tapCount = 0;
        private DispatcherTimer _tapTimer;
        private double _spinFollowSec = 0;
        private Random _rng = new Random();
        private EventWaitHandle _exitSignal;
        private bool _isExiting = false;

        // Global scroll wheel hook state
        private Native.LowLevelMouseProc _mouseHookProc;
        private IntPtr _mouseHookId = IntPtr.Zero;
        private volatile int _pendingScrollFlag = 0;
        private volatile int _pendingScrollDir = 0; // +1 up, -1 down
        private volatile int _pendingScrollPxX = 0;
        private volatile int _pendingScrollPxY = 0;
        private double _scrollRollHoldSec = 0;

        private DispatcherTimer _tickTimer;
        private DispatcherTimer _gameTimer;
        private readonly GameWindow _gameWindow = new GameWindow();
        private bool _gamePaused;
        private Stopwatch _sw = new Stopwatch();
        private long _lastTickMs = 0;

        private readonly string[] _clickReactions = new string[]
        {
            "08_left_paw", "09_right_paw", "10_both_paws", "13_purr_and_turn", "15_talk", "14_stretch", "16_roll"
        };
        private readonly string[] _ambientActions = new string[]
        {
            "14_stretch", "13_purr_and_turn", "15_talk", "08_left_paw", "09_right_paw", "16_roll"
        };

        public PetController(Application app, bool startMinimized)
        {
            _app = app;
            _startMinimized = startMinimized;
            _baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _animations = new AnimationCache(_baseDir);
            _settingsPath = System.IO.Path.Combine(_baseDir, "settings.json");
        }

        public void Start()
        {
            LoadSettings();
            L.English=_settings.English;
            SyncStartupRegistry(_settings.RunAtStartup, false);


            _petWin = new PetWindow(this);


            // Initialize starting position
            var home=SystemParameters.WorkArea;
            double margin=_settings.Size*.5;
            if (_settings.PetX>=home.Left+margin && _settings.PetX<=home.Right-margin &&
                _settings.PetY>=home.Top+margin && _settings.PetY<=home.Bottom-margin)
            {
                _petX = _settings.PetX;
                _petY = _settings.PetY;
            }
            else
            {
                _petX = home.Left+home.Width*.65;
                _petY = home.Top+home.Height*.55;
            }
            Native.POINT mp;
            if (Native.GetCursorPos(out mp))
            {
                _lastMouseX = mp.X;
                _lastMouseY = mp.Y;
            }

            _currentOpacity = _settings.Opacity / 100.0;
            _petWin.SetRuntimeOpacity(_currentOpacity);
            _gamePaused = _settings.PauseForGames && _gameWindow.IsActive(_settings.ExtraGames, false);
            ApplySettingsToPet();

            InitTray();
            if(_settings.UpdateAlerts&&Array.IndexOf(Environment.GetCommandLineArgs(),"--skip-check")<0)CheckRelease();
            if (!_startMinimized) ShowControlPanel();

            _tapTimer = new DispatcherTimer();
            _tapTimer.Interval = TimeSpan.FromMilliseconds(300);
            _tapTimer.Tick += OnTapTimerTick;
            _tickTimer = new DispatcherTimer(DispatcherPriority.Render);
            _tickTimer.Interval = TimeSpan.FromMilliseconds(15);
            _tickTimer.Tick += OnTick;
            if (!_gamePaused) ResumeAnimationClock();

            // This low-frequency check is independent of the animation clock.
            _gameTimer = new DispatcherTimer();
            _gameTimer.Interval = TimeSpan.FromMilliseconds(300);
            _exitSignal=new EventWaitHandle(false,EventResetMode.AutoReset,"Hicim.BatCursorWindows.Exit");
            _gameTimer.Tick += delegate { if(_exitSignal!=null&&_exitSignal.WaitOne(0))ExitApp();else CheckGamePause(); };
            _gameTimer.Start();
        }

        private void ResumeAnimationClock()
        {
            ResetGroupTimer();
            _sw.Start();
            _lastTickMs = _sw.ElapsedMilliseconds;
            InstallMouseHook();
            _tickTimer.Start();
        }

        public void CheckGamePause()
        {
            if (_isExiting || _tickTimer == null) return;
            SetGamePaused(_settings.PauseForGames && _gameWindow.IsActive(_settings.ExtraGames, _gamePaused));
        }

        private void SetGamePaused(bool pause)
        {
            if (pause == _gamePaused) return;
            _gamePaused = pause;if(pause){EndFriday();Audio.Stop();EndVisit();}
            if (pause)
            {
                CloseGroup();
                StopSpecial();ClearNight();
                RenderClock(false);_tickTimer.Stop();
                _sw.Stop();
                UninstallMouseHook();
                _tapTimer.Stop();
                _tapCount = 0;
                _pendingScrollFlag = 0;
                if (_isDragging)
                {
                    _isDragging = false;
                    _petWin.ReleaseMouseCapture();
                    if (_dragMoved)
                    {
                        if (Playing) BeginPlay();
                        SetPetAnim(Playing ? _playAction : (_manualLockAnim ?? "01_idle"), true);
                    }
                }
                if (_playCircle != null) _playCircle.Hide();
                _petWin.Hide();
            }
            else
            {
                if (_settings.PetVisible)
                {
                    _petWin.Show();
                }
                ResumeAnimationClock();
            }
            UpdateStatusLabel();
        }

        private void InstallMouseHook()
        {
            if (_mouseHookId != IntPtr.Zero) return;
            _mouseHookProc = MouseHookCallback;
            try
            {
                using (Process curProcess = Process.GetCurrentProcess())
                using (ProcessModule curModule = curProcess.MainModule)
                {
                    IntPtr modHandle = Native.GetModuleHandle(curModule.ModuleName);
                    _mouseHookId = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, _mouseHookProc, modHandle, 0);
                }
            }
            catch { }
        }

        private void UninstallMouseHook()
        {
            if (_mouseHookId != IntPtr.Zero)
            {
                try { Native.UnhookWindowsHookEx(_mouseHookId); } catch { }
                _mouseHookId = IntPtr.Zero;
            }
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && wParam.ToInt32() == Native.WM_MOUSEWHEEL)
            {
                try
                {
                    Native.MSLLHOOKSTRUCT hs = (Native.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.MSLLHOOKSTRUCT));
                    short delta = (short)((hs.mouseData >> 16) & 0xFFFF);
                    if (delta != 0)
                    {
                        _pendingScrollPxX = hs.pt.X;
                        _pendingScrollPxY = hs.pt.Y;
                        _pendingScrollDir = delta > 0 ? 1 : -1;
                        _pendingScrollFlag = 1;
                    }
                }
                catch { }
            }
            return Native.CallNextHookEx(_mouseHookId, nCode, wParam, lParam);
        }

        public AppSettings Settings { get { return _settings; } }
        public string BaseDir { get { return _baseDir; } }
        public string CurrentAnim { get { return _currentAnim; } }
        public string ManualLockAnim { get { return _manualLockAnim; } }

        public void ReloadAnimations()
        {
            _animations.Clear();
            if (_ctrlWin != null) _ctrlWin.HighlightActiveAnim();
        }

        private AnimData GetAnim(string id)
        {
            return _animations.Get(id, _settings.UseSticker);
        }

        // --- Animation State Switching ---
        private void SetPetAnim(string id, bool forceReset = false, string nextAfterOneShot = null)
        {
            if (!forceReset && _currentAnim == id) return;
            Voice(id,0);
            _currentAnim = id;
            _frameIndex = 0;
            _frameElapsedMs = 0;
            _oneShotNextAnim = nextAfterOneShot;
            UpdateStatusLabel();
        }

        public void TriggerManualAnim(string id)
        {
            _ambientPulse=_ambientClip=_ambientRoam=false;
            _pulseEnd=_chaseEnd=0;_response=null;_moment=0;_manualLockAnim = id;
            _spinFollowSec = 0;
            _tapCount = 0;
            if (_tapTimer != null) _tapTimer.Stop();
            if (Playing)
            {
                _playAction = Play;
                _loopsLeft = _rng.Next(2, 5);
                _playChoices.Clear();
                _playChoices.Add(Bounce);
                _playChoices.Add(Hop);
                BeginPlay();
            }
            _isRoaming = false;
            _roamTimeLeft = 0;
            _isFalling = false;
            SetPetAnim(id, true, null);
            if (!_settings.PetVisible)
            {
                _settings.PetVisible = true;
                SaveSettings();
                ApplySettingsToPet();
            }
            if (_ctrlWin != null) _ctrlWin.HighlightActiveAnim();
            UpdateStatusLabel();
        }

        public void EnableAutoMode()
        {
            _manualLockAnim = null;
            _isRoaming = false;
            _roamTimeLeft = 0;
            _idleSeconds = 0;
            _oneShotNextAnim = null;
            SetPetAnim("01_idle", false, null);
            if (_ctrlWin != null) _ctrlWin.HighlightActiveAnim();
            UpdateStatusLabel();
        }

        public void StartFreeRoam()
        {
            BeginRoam(10 + _rng.NextDouble() * 10);
        }

        private void BeginRoam(double duration)
        {
            if (_isDragging || _isFalling || !_settings.PetVisible) return;
            _manualLockAnim = null;
            _ambientRoam=false;
            _isRoaming = true;
            _roamTimeLeft = duration;
            _spinFollowSec = 0;
            _scrollRollHoldSec = 0;
            SetPetAnim("01_idle", true);
            _lastRoamSecShown = -1;
            _roamPauseLeft = 0;
            _roamRollCooldown = 20.0 + _rng.NextDouble() * 20.0;
            _idleSeconds = 0;
            _oneShotNextAnim = null;
            PickNextRoamWaypoint();
            if (_ctrlWin != null) _ctrlWin.HighlightActiveAnim();
            UpdateStatusLabel();
        }

        // Local play stays anchored at the starting position, independently of free roaming.
        private void BeginPlay()
        {
            _playCenter = new Point(_petX, _petY);
            PresentationSource src = PresentationSource.FromVisual(_petWin);
            Matrix toPixels = src == null ? Matrix.Identity : src.CompositionTarget.TransformToDevice;
            Point px = toPixels.Transform(_playCenter);
            Drawing.Rectangle area = Forms.Screen.FromPoint(new Drawing.Point((int)px.X, (int)px.Y)).WorkingArea;
            _playScreen = new Rect(ToDip(area.Left, area.Top), ToDip(area.Right, area.Bottom));
            _playDuration = 0;
        }

        // Finish each loop before changing actions. Use all three before reshuffling.
        private void AdvancePlayAction()
        {
            if (_playChoices.Count == 0)
            {
                _playChoices.Add(Play);
                _playChoices.Add(Bounce);
                _playChoices.Add(Hop);
                _playChoices.Remove(_playAction);
                _playChoices.Add(_playAction);
            }
            int index = _rng.Next(Math.Min(2, _playChoices.Count));
            _playAction = _playChoices[index];
            _playChoices.RemoveAt(index);
            _loopsLeft = _rng.Next(2, 5);
            SetPetAnim(_playAction, true);
        }

        public void SetPlayRadius(double radius)
        {
            _settings.PlayRadius = Math.Max(MinPlayRadius, Math.Min(MaxPlayRadius, radius));
            if (Playing && !_isDragging)
            {
                Vector offset = new Point(_petX, _petY) - _playCenter;
                if (offset.Length > _settings.PlayRadius)
                {
                    offset.Normalize();
                    Point edge = _playCenter + offset * _settings.PlayRadius;
                    _petX = edge.X;
                    _petY = edge.Y;
                }
                _playDuration = 0;
                UpdateStatusLabel();
            }
        }

        private void UpdatePlayMotion(double dt)
        {
            if (_playDuration == 0 || _playElapsed >= _playDuration + _playPause)
            {
                _playFrom = new Point(_petX, _petY);
                double pad = _settings.Size * 0.5;
                // Include the anchor even if the bat was dropped right at a screen edge.
                double left = Math.Min(_playCenter.X, _playScreen.Left + pad);
                double right = Math.Max(_playCenter.X, _playScreen.Right - pad);
                double top = Math.Min(_playCenter.Y, _playScreen.Top + pad);
                double bottom = Math.Max(_playCenter.Y, _playScreen.Bottom - pad);
                double distance = 0;
                for (int attempt = 0; attempt < 16; attempt++)
                {
                    double angle = _rng.NextDouble() * Math.PI * 2;
                    double r = Math.Sqrt(_rng.NextDouble()) * _settings.PlayRadius;
                    Point candidate = new Point(
                        Math.Max(left, Math.Min(right, _playCenter.X + Math.Cos(angle) * r)),
                        Math.Max(top, Math.Min(bottom, _playCenter.Y + Math.Sin(angle) * r)));
                    double length = (candidate - _playFrom).Length;
                    if (length <= distance) continue;
                    _playTarget = candidate;
                    distance = length;
                    if (distance >= _settings.PlayRadius * 0.4) break;
                }
                if (distance == 0) return;
                if (Math.Abs(_playTarget.X - _petX) > 10) _facingRight = _playTarget.X > _petX;
                _playDuration = Math.Max(0.5, distance / (95 + 9 * _settings.Speed));
                _playPause = 0.15 + _rng.NextDouble() * (_playAction == Bounce ? 1.8 : 0.75);
                _playElapsed = 0;
            }
            // Easing between two points inside the circle cannot overshoot its boundary.
            _playElapsed += dt;
            double t = Math.Min(1, _playElapsed / _playDuration);
            Point p = _playFrom + (_playTarget - _playFrom) * (t * t * (3 - 2 * t));
            _petX = p.X;
            _petY = p.Y;
        }

        private void UpdatePlayCircle()
        {
            bool show = _ctrlWin != null && _settings.PetVisible && _petWin.IsVisible && _ctrlWin.AdjustingPlayRadius;
            if (show)
            {
                if (_playCircle == null) _playCircle = new PlayCircleWindow();
                Point center = Playing && !(_isDragging && _dragMoved) ? _playCenter : new Point(_petX, _petY);
                _playCircle.Display(center, _settings.PlayRadius);
            }
            else if (_playCircle != null && _playCircle.IsVisible) _playCircle.Hide();
        }

        // Screen rectangles use device pixels. Physics and animation use WPF units.
        private Drawing.Rectangle _monitorPixels;
        private Rect _desktop = SystemParameters.WorkArea;
        private long _screenCheck;
        private void SyncScreen(Native.POINT cursor,long now)
        {
            if(now<_screenCheck && _monitorPixels.Contains(cursor.X,cursor.Y))return;
            _screenCheck=now+1000;
            var screen=Forms.Screen.FromPoint(new Drawing.Point(cursor.X,cursor.Y));
            var work=screen.WorkingArea;
            var next=new Rect(ToDip(work.Left,work.Top),ToDip(work.Right,work.Bottom));
            bool changed=!_monitorPixels.IsEmpty && (_monitorPixels!=screen.Bounds || next!=_desktop);
            _monitorPixels=screen.Bounds;
            _gameWindow.Desktop=work;
            _desktop=next;
            if(!changed)return;
            _groupIdleSince=now;
            ReleaseMain();
            StopSpecial();
            if(_isRoaming)PickNextRoamWaypoint();
        }

        private void PickNextRoamWaypoint()
        {
            Rect wa = _desktop;
            double pad = Math.Max(60, _settings.Size * 0.7);
            double minX = wa.Left + pad;
            double maxX = Math.Max(minX + 40, wa.Right - pad);
            double minY = wa.Top + pad;
            double maxY = Math.Max(minY + 40, wa.Bottom - pad);
            _roamTargetX = minX + _rng.NextDouble() * (maxX - minX);
            _roamTargetY = minY + _rng.NextDouble() * (maxY - minY);
        }

        public void UpdateStatusLabel()
        {
            if (_ctrlWin == null) return;
            string tr = _currentAnim;
            foreach (AnimDef d in Defs) { if (d.Id == _currentAnim) { tr = L.T(d.Tr,d.En); break; } }

            if (_gamePaused) _ctrlWin.SetStatus(L.T("Oyun için duraklatıldı", "Paused for a game"), true);
            else if (!_settings.PetVisible) _ctrlWin.SetStatus(L.T("Gizli", "Hidden"), false);
            else if(Together)_ctrlWin.SetStatus(_game==Game.Butterfly?L.T("Kelebek kovalamaca", "Butterfly chase"):
                _game==Game.Birthday?NameOf(_order[0])+L.T(" · Doğum günü"," · Birthday"):
                _game==Game.Family?L.T("Yavru yarasa","Baby bat"):_game==Game.Clean?L.T("Pencere temizliği","Window cleaning"):
                _game==Game.Picnic?L.T("Piknik","Picnic"):
                _game==Game.Ball?L.T("Top oyunu", "Ball game"):_game==Game.Hang?L.T("Pencerede uyku", "Window nap"):
                _game==Game.Season?L.T("Mevsim oyunu", "Seasonal play"):_game==Game.Rare?L.T("Yıldız dansı", "Star dance"):L.T("Arkadaşlarla geziyor", "Out with friends"),true);
            else if (Playing) _ctrlWin.SetStatus(tr + " · " + _settings.PlayRadius + " px", true);
            else if (_manualLockAnim != null) _ctrlWin.SetStatus(L.T("Sabit: ", "Pinned: ") + tr, true);
            else if (ContinuousRoam) _ctrlWin.SetStatus(L.T("Gezinme Modu · ", "Roaming · ") + tr, true);
            else if (_isRoaming) _ctrlWin.SetStatus(string.Format(L.T("Geziniyor ({0:0} sn) · {1}", "Roaming ({0:0} s) · {1}"), Math.Ceiling(_roamTimeLeft), tr), false);
            else if (_settings.FollowMouse) _ctrlWin.SetStatus(L.T("Takip Ediyor · ", "Following · ") + tr, false);
            else _ctrlWin.SetStatus(L.T("Serbest · ", "Free · ") + tr, false);
        }

        private Native.POINT _groupCursor;
        private long _groupIdleSince;
        private double _boost;

        private double CatchUp(double gap,double seconds)
        {
            if(!_settings.CatchUp){_boost=0;return 1;}
            double t=Math.Max(0,Math.Min(1,(gap-280)/620));
            double target=.45*t*t*(3-2*t);
            _boost+=(target-_boost)*(1-Math.Exp(-seconds*5));
            return 1+_boost;
        }

        private sealed class Friend
        {
            internal PetWindow Window;
            internal Point Position, Goal, Origin;
            internal Vector Velocity;
            internal double Clock, NextGoal, Speed, Delay, BumpUntil, SoloUntil;
            internal bool Flip, Running;
        }
        private Friend[] _friends;
        private Rect _range;
        private double _groupAge, _departure;
        private bool Together { get { return _friends!=null && _departure<0; } }

        public void ResetGroupTimer()
        {
            StopSpecial();_groupIdleSince=_sw.ElapsedMilliseconds;
            Native.GetCursorPos(out _groupCursor);
            ReleaseMain();
        }

        private void ReleaseMain()
        {
            if(!Together)return;
            _departure=0;
            EndEffect();
            if(_testing){_queued=-1;_testing=false;_groupIdleSince=_sw.ElapsedMilliseconds;}
            _idleSeconds=0;
            _boost=0;
            _petWin.SetRuntimeOpacity(_currentOpacity);
            if(Playing&&!_isExiting&&!_gamePaused&&_settings.PetVisible)BeginPlay();
            else if(_manualLockAnim==null && !_isRoaming)SetPetAnim("01_idle",true);
            if(_tickTimer!=null)_tickTimer.Interval=TimeSpan.FromMilliseconds(15);
            UpdateStatusLabel();
        }

        private void CloseGroup()
        {
            if(_friends==null)return;
            ReleaseMain();
            for(int i=0;i<6;i++)if(i!=MainBat)_friends[i].Window.Close();
            _friends=null;
        }

        private void PickGoal(Friend f)
        {
            f.Goal=new Point(_range.X+_rng.NextDouble()*_range.Width,
                             _range.Y+_rng.NextDouble()*_range.Height);
            f.NextGoal=_groupAge+2.5+_rng.NextDouble()*4;
            f.Speed=_rng.Next(3)==0?225+_rng.NextDouble()*60:85+_rng.NextDouble()*60;
            if(_settings.Personalities){
                // Individual pace and attention span, independent of cursor tracking.
                if(f==_friends[2])f.Speed*=1.22;
                if(f==_friends[3])f.Speed*=.76;
                if(f==_friends[4])f.NextGoal=_groupAge+1.6+_rng.NextDouble();
                if(f==_friends[5])f.Speed*=.90;
            }
            int who=Array.IndexOf(_friends,f);
            if(who>=0&&_settings.Living){
                f.Speed*=.68+.004*_settings.Energy[who];
                int corner=_settings.Favorite(who);
                if(_settings.Corners[who*4+corner]>3&&_rng.Next(4)==0)
                    f.Goal=new Point(_range.Left+_range.Width*((corner&1)==0?.1:.9),_range.Top+_range.Height*(corner<2?.1:.9));
            }
        }

        private void StartGroup()
        {
            // Keep the original window and its actual position throughout the handoff.
            _petWin.CropAt(-1);EndVisit();_pulseEnd=_chaseEnd=0;_moment=0;_grip=IntPtr.Zero;_drop=0;
            var screen=_gameWindow.Desktop.IsEmpty?Forms.Screen.PrimaryScreen.WorkingArea:_gameWindow.Desktop;
            _range=new Rect(ToDip(screen.Left,screen.Top),ToDip(screen.Right,screen.Bottom));
            double largest=_settings.Size;
            double pad=Math.Min(largest*.5,Math.Min(_range.Width,_range.Height)*.25);
            _range.Inflate(-pad,-pad);
            _friends=new Friend[6];
            _groupAge=0;_peaceEnd=0;
            _departure=-1;
            _game=Game.Free; _card=_deck.Length; _nextGame=5+_rng.NextDouble()*2;
            _testing=_queued>=0;
            if(_testing)_nextGame=1.1;
            int edge=0;
            for(int i=0;i<6;i++){
                PetWindow w=i==MainBat?_petWin:new PetWindow(this,true);
                Point pos=new Point(_petX,_petY);
                if(i!=MainBat){
                    w.ApplyVisualSettings(_settings,i);
                    pos=new Point(edge%2==0?_range.Right:_range.Left,
                        _range.Top+_range.Height*((edge+_rng.NextDouble())/5));
                    edge++;
                }
                var f=new Friend{Window=w,Position=pos,Clock=i*.19,
                    Delay=i==MainBat?-1:(edge-1)*.14,Flip=i==MainBat?_facingRight:i%2!=0};
                _friends[i]=f;
                PickGoal(f);
                if(i==MainBat)f.Speed=110;
            }
            if(_playCircle!=null)_playCircle.Hide();
            if(_tickTimer!=null)_tickTimer.Interval=TimeSpan.FromMilliseconds(30);
            UpdateStatusLabel();
        }

        // One shared timeline keeps encounters synchronized. Everyone else keeps roaming.
        private enum Game { Free, Hearts, Nap, Orbit, Trail, Wave, Butterfly, Ball, Hang, Season, Rare, Birthday, Family, Clean, Picnic }
        private Game _game;
        private readonly Game[] _deck={Game.Hearts,Game.Orbit,Game.Nap,Game.Trail,Game.Wave,Game.Butterfly,Game.Ball,Game.Hang,Game.Season,Game.Family,Game.Clean,Game.Picnic};
        private int _card,_first;
        private double _nextGame, _sceneTime, _duration, _travel, _radius, _phase, _checkBounds;
        private Point _center;
        private Drawing.Rectangle _front;
        internal static bool Girl(int i){return i==1||i==5;}
        private bool Enabled(Game g)
        {
            if(g>=Game.Birthday)return _settings.Activities[(int)g-(int)Game.Birthday];
            if((int)g>=(int)Game.Butterfly)return _settings.Extras[(int)g-(int)Game.Butterfly];
            return g==Game.Hearts?_settings.Hearts:g==Game.Nap?_settings.Naps:
                g==Game.Orbit?_settings.CornerLoops:g==Game.Wave?_settings.Wave:_settings.FollowLine;
        }

        private bool PlanOrbit()
        {
            if(!_gameWindow.FrontBounds(out _front))return false;
            Point a=ToDip(_front.Left,_front.Top), b=ToDip(_front.Right,_front.Bottom);
            _radius=Math.Min(84,Math.Min(_range.Width,_range.Height)*.13);
            _radius=Math.Min(_radius,Math.Min(b.X-a.X,b.Y-a.Y)*.34);
            if(_radius<24)return false;
            double best=double.MaxValue;
            for(int j=0;j<4;j++){
                double x=j%2==0?a.X:b.X,y=j<2?a.Y:b.Y;
                double margin=_settings.Size*.5+16;
                if(x<_range.Left-margin||x>_range.Right+margin||y<_range.Top-margin||y>_range.Bottom+margin)continue;
                Point p=new Point(Math.Max(_range.Left+_radius,Math.Min(_range.Right-_radius,x)),
                                  Math.Max(_range.Top+_radius,Math.Min(_range.Bottom-_radius,y)));
                for(int i=0;i<6;i++){
                    double cost=(p-_friends[i].Position).Length+_rng.Next(180);
                    if(cost<best){best=cost;_first=i;_center=p;}
                }
            }
            if(best==double.MaxValue)return false;
            Vector v=_friends[_first].Position-_center;
            _phase=Math.Atan2(v.Y,v.X);
            _checkBounds=_groupAge+.35;
            return true;
        }
        private Point Circle(double t)
        {
            double angle=_phase+t*(Math.PI*2/2.4);
            return _center+new Vector(Math.Cos(angle),Math.Sin(angle))*_radius;
        }
        private void PlanGame()
        {
            _nextGame=_groupAge+4;
            for(int tries=0;tries<_deck.Length;tries++){
                if(_card>=_deck.Length){
                    _card=0;
                    for(int k=_deck.Length-1;k>0;k--){
                        int j=_rng.Next(k+1);
                        Game temp=_deck[k];_deck[k]=_deck[j];_deck[j]=temp;
                    }
                }
                Game g;
                if(_testing){g=Extras[_queued];_queued=-1;}
                else if(tries==0&&Enabled(Game.Birthday)&&BirthdayToday()>=0)g=Game.Birthday;
                else if(tries==0&&_settings.Extras[4]&&_rng.Next(100)==0)g=Game.Rare;
                else g=_deck[_card++];
                if(!_testing&&!Enabled(g))continue;
                if(!Arrange(g)){
                    if(_testing){ReleaseMain();return;}
                    continue;
                }
                _game=g;
                if(_ctrlWin!=null)UpdateStatusLabel();
                _sceneTime=0;
                _sceneStep=0;lastGroupBeat=-1;
                for(int i=0;i<6;i++)_friends[i].Origin=_friends[i].Position;
                DrawEffect();
                return;
            }
        }
        private void TickGame(double dt)
        {
            if(_game==Game.Free){
                if(_groupAge>=_nextGame)PlanGame();
                return;
            }
            double rate=_settings.AnimationSpeed/100.0;
            rate=Math.Min(1.35,rate);
            _sceneStep=Math.Min(.055,dt*rate);
            _sceneTime+=_sceneStep;
            bool stop=_sceneTime>=_duration||(!_testing&&!Enabled(_game));
            if((_game==Game.Orbit||_game==Game.Hang||_game==Game.Clean)&&_groupAge>=_checkBounds){
                _checkBounds=_groupAge+.35;
                Drawing.Rectangle r;
                if(!_gameWindow.FrontBounds(out r)||r!=_front)stop=true;
            }
            if(!stop){GroupSound();DrawEffect();return;}
            EndEffect();
            if(_sceneTime>=_duration)FinishMemory();
            if(_testing){ReleaseMain();return;}
            foreach(var f in _friends)if(f.SoloUntil<=_groupAge)PickGoal(f);
            _game=Game.Free;
            if(_ctrlWin!=null)UpdateStatusLabel();
            _nextGame=_groupAge+3+_rng.NextDouble()*4;
            if(_betrayed>=0)_nextGame=Math.Max(_nextGame,_groupAge+5);
            else if(_settings.Romance&&_rng.Next(3)==0){
                int partner=Mate(_rng.Next(2)==0?1:5);
                if(partner>=0){
                    Friend solo=_friends[partner];
                    solo.SoloUntil=solo.NextGoal=_groupAge+3;
                    solo.Goal=Inside(_center.X+(_rng.Next(2)==0?-1:1)*_range.Width*.38,_center.Y-_range.Height*.28);
                }
            }
        }
        private bool Perform(int i,Friend f)
        {
            if(_game==Game.Free)return false;
            bool girl=Girl(i);
            double t=_sceneTime;
            Point pos=f.Origin;
            string id;
            bool flip=false;
            double opacity=1;
            if(_game!=Game.Wave){
                Ensemble(i,f,out pos,out id,out flip,out t);
                if(_settings.SleepFade&&(id.EndsWith("06_sleep")||id.EndsWith(HangingSleep)))opacity=.5;
            }else{
                int rank=0;
                for(int k=0;k<6;k++)
                    if(_friends[k].Origin.X<pos.X||(_friends[k].Origin.X==pos.X&&k<i))rank++;
                Vector drift=_arrivalVelocity[i]*(_sceneTime*Math.Exp(-4*_sceneTime));
                pos=Inside(pos.X+drift.X,pos.Y+drift.Y);
                t%=5.3;
                double jump=t<2.65?t-rank*.28:t-2.65-(5-rank)*.28;
                if(jump>=0&&jump<1.2){
                    pos.Y-=Math.Min(56,Math.Max(0,pos.Y-_range.Top))*Math.Pow(Math.Sin(jump*Math.PI/1.2),2);
                    id=girl?"pink_20_hop":"20_hop";
                    t=jump;
                }else id=girl?"pink_10_both_paws":"10_both_paws";
                flip=i%2==1;
            }
            if(_game!=Game.Butterfly&&_game!=Game.Trail){
                f.Velocity=_sceneStep>0?(pos-f.Position)/_sceneStep:new Vector();
                if(f.Velocity.Length>320)f.Velocity*=320/f.Velocity.Length;
            }
            f.Flip=flip;f.Position=pos;
            GroupFrame(f.Window,id,pos,flip,t,opacity,i);
            if(i==MainBat){_petX=pos.X;_petY=pos.Y;_facingRight=flip;}
            return true;
        }

        private void MoveFriend(int i,double dt)
        {
            Friend f=_friends[i];
            double age=_groupAge-f.Delay;
            if(age<0)return;
            bool leaving=_departure>=0;
            if(leaving&&!f.Window.IsVisible)return;
            if(!leaving&&(PeaceFrame(i,f)||Perform(i,f)))return;
            if(f.SoloUntil<=_groupAge&&(_groupAge>=f.NextGoal||(f.Goal-f.Position).Length<38))PickGoal(f);
            Point target=f.Goal;
            double speed=f.Speed;
            if(leaving){
                target=new Point(f.Position.X<_range.X+_range.Width*.5?_range.Left-100:_range.Right+100,
                                 f.Position.Y-160);
                speed=460;
            }else if(f.SoloUntil>_groupAge){
                speed=Math.Min(240,(target-f.Position).Length*3);
            }else if(Girl(i)&&Mate(i)>=0){
                var partner=_friends[Mate(i)];
                target=Inside(partner.Position.X+(partner.Position.X>_center.X?-1:1)*_settings.Size*.84,partner.Position.Y+9*Math.Sin(_groupAge*3));
                speed=Math.Min(320,(target-f.Position).Length*6);
            }
            Vector delta=target-f.Position;
            Vector desired=delta*(speed/Math.Max(1,delta.Length));
            if(!leaving){
                Avoid(i,f,ref desired);
            }
            f.Velocity+=(desired-f.Velocity)*(1-Math.Exp(-dt*5));
            Point next=f.Position+f.Velocity*dt;
            if(!leaving){
                next.X=Math.Max(Math.Min(f.Position.X,_range.Left),Math.Min(Math.Max(f.Position.X,_range.Right),next.X));
                next.Y=Math.Max(Math.Min(f.Position.Y,_range.Top),Math.Min(Math.Max(f.Position.Y,_range.Bottom),next.Y));
            }
            f.Position=next;
            if(Math.Abs(f.Velocity.X)>15)f.Flip=(i==1||i==5)?f.Velocity.X<0:f.Velocity.X>0;
            f.Running=f.Velocity.Length>(f.Running?155:185);
            f.Clock+=dt*_settings.AnimationSpeed/100;
            string id=f.Running?(i==1||i==5?"pink_03_run":"03_run"):(i==1||i==5?"pink_02_walk":"02_walk");
            double alpha=f.Delay<0?1:Math.Min(1,age*3);
            if(leaving)alpha*=Math.Max(0,1-_departure/.85);
            if(!leaving&&_groupAge<f.BumpUntil-.32){
                double u=(_groupAge-f.BumpUntil+.85)/.53;
                id=Clip(i,u<.65?"16_roll":"10_both_paws");
                next.Y-=Math.Sin(u*Math.PI)*Math.Min(24,_settings.Size*.4);
            }
            GroupFrame(f.Window,id,next,_settings.FlipDirection&&f.Flip,f.Clock,alpha,i);
            if(i==MainBat){_petX=next.X;_petY=next.Y;_facingRight=f.Flip;}
        }

        private bool UpdateGroup(long now,double dt)
        {
            Native.POINT p;
            if(!_settings.PetVisible||!Native.GetCursorPos(out p)){
                EndVisit();_groupIdleSince=now;CloseGroup();return false;
            }
            if(_settings.FollowMouse||_isDragging)SyncScreen(p,now);
            else if(now>=_screenCheck||_monitorPixels.IsEmpty){
                var src=PresentationSource.FromVisual(_petWin);
                var pos=new Point(_petX,_petY);
                if(src!=null&&src.CompositionTarget!=null)pos=src.CompositionTarget.TransformToDevice.Transform(pos);
                SyncScreen(new Native.POINT{X=(int)pos.X,Y=(int)pos.Y},now);
            }
            if(_isDragging||_isFalling||_menuOpen||
                (_ctrlWin!=null&&_ctrlWin.AdjustingPlayRadius)||
                p.X!=_groupCursor.X||p.Y!=_groupCursor.Y){
                _groupCursor=p;
                _groupIdleSince=now;
                ReleaseMain();
            }
            if(!_settings.ParkEnabled&&_queued<0&&!_testing&&Together)ReleaseMain();
            if(_friends==null){
                if(!_settings.ParkEnabled&&_queued<0)return false;
                if(now-_groupIdleSince<(_queued>=0?2000L:_settings.ParkSeconds*1000L))return false;
                StopSpecial();StartGroup();
                dt=0;
            }
            if(!Together){
                _departure+=dt;
                if(_departure>=.85){CloseGroup();return false;}
            }
            _groupAge+=dt;
            if(Together)TickGame(dt);
            for(int i=0;i<6;i++)if(Together||i!=MainBat)MoveFriend(i,dt);
            return Together;
        }

        private double _wingTime;
        internal double WingTime {get{return _wingTime;}}
        private long _nextWingPaint;
        internal SpriteFrame WingPreview(int model){
            AnimData data=GetAnim(Clip(model,"10_both_paws"));
            return data==null?null:data.Sample(_wingTime);
        }
        public SpriteFrame Portrait(bool pink)
        {
            AnimData d = GetAnim((pink ? "pink_" : "") + "10_both_paws");
            return d == null ? null : d.Frames[Math.Min(1, d.Frames.Count - 1)];
        }

        private static Point Glide(Point a, Point b, double fraction, double lift)
        {
            double t = Math.Max(0, Math.Min(1, fraction));
            return a + (b - a) * (t * t * (3 - 2 * t)) - new Vector(0, lift * Math.Sin(t * Math.PI));
        }

        private void GroupFrame(PetWindow window, string id, Point pos, bool flip, double time, double alpha,int model=0)
        {
            AnimData data = GetAnim(id);
            if (data == null) return;
            var sample=data.Sample(time);
            if(_friends!=null&&Together&&Mate(model)>=0){
                if(_game==Game.Nap&&id.EndsWith("51_embrace"))sample=Moments.Frame(model,69,time,_settings.UseSticker);
                if(_game==Game.Season&&_season==5&&_sceneTime>2&&_sceneTime<_duration-2)sample=Moments.Frame(model,70,_sceneTime,_settings.UseSticker);
                if(_game==Game.Hearts&&_sceneTime>=_travel){
                    if(_party>=0&&(model==_party||model==Mate(_party)))sample=Moments.Frame(model,73,_sceneTime,_settings.UseSticker);
                    else if(!Girl(model)&&_sceneTime-_travel<1.6&&_gift==Mate(model))sample=Moments.Frame(model,72,_sceneTime,_settings.UseSticker);
                }
            }
            if(Together&&_game==Game.Picnic&&_sceneTime>=_travel){double snack=_sceneTime-_travel-_rank[model]*1.3;if(snack>=0&&snack<2.3)sample=Moments.Frame(model,64+model%3,snack,_settings.UseSticker);}
            if(model==MainBat)Meter(sample,model,false);
            window.DrawGroup(id,sample,flip,model,_groupAge);
            window.SetPosition(pos.X, pos.Y);
            window.SetRuntimeOpacity(alpha * _settings.Opacity / 100);
            if (!window.IsVisible) window.Show();
        }

        // --- Main Loop (60 FPS) ---
        private long _lastRestPaint;
        private bool _renderClock;
        private double _due;
        private void RenderClock(bool active){
            if(_renderClock==active)return;
            _renderClock=active;
            if(active){
                _tickTimer.Stop();_due=0;
                CompositionTarget.Rendering+=RenderTick;
            }else{
                CompositionTarget.Rendering-=RenderTick;
                if(!_gamePaused&&!_isExiting)_tickTimer.Start();
            }
        }
        private void RenderTick(object sender,EventArgs e){
            if(_inTick||_gamePaused||_isExiting||_shading)return;
            double now=((RenderingEventArgs)e).RenderingTime.TotalMilliseconds;
            if(now+.4<_due)return;
            double step=1000.0/EffectiveRate;
            if(_due==0)_due=now;
            _due+=step*Math.Max(1,Math.Floor((now-_due)/step)+1);
            OnTick(sender,e);
        }
        private void TuneClock(){
            bool preview=_ctrlWin!=null&&_ctrlWin.PreviewOpen&&_ctrlWin.IsVisible&&_ctrlWin.WindowState!=WindowState.Minimized;
            bool asleep=_currentAnim=="06_sleep"||_currentAnim==HangingSleep;
            bool resting=!_isDragging&&!_isFalling&&!_isRoaming&&!Playing&&!_isFollowingMove&&
                (asleep||_currentAnim=="59_dream"||_currentAnim=="04_sit"||_currentAnim=="01_idle");
            bool active=preview||_friends!=null||(_settings.PetVisible&&!resting);
            RenderClock(active&&!_gamePaused&&!_isExiting);
            int ms=!_settings.PetVisible?100:asleep?75:42;
            if(_tickTimer.Interval.TotalMilliseconds!=ms)_tickTimer.Interval=TimeSpan.FromMilliseconds(ms);
        }
        private long _meterStart;
        private int _updates,_poses,_meterModel=-1;
        private SpriteFrame _meterFrame;
        private bool _meterPreview;
        private void Meter(SpriteFrame frame,int model,bool preview){
            if(!_settings.ShowFps||_ctrlWin==null||!_ctrlWin.IsVisible||_ctrlWin.WindowState==WindowState.Minimized||_ctrlWin.PreviewOpen!=preview){
                if(_ctrlWin==null||!_ctrlWin.IsVisible||!_settings.ShowFps)_meterStart=0;
                return;
            }
            long now=_sw.ElapsedMilliseconds;
            if(_meterStart==0||_meterModel!=model||_meterPreview!=preview||now-_meterStart>2000){
                _meterStart=now;_meterModel=model;_meterPreview=preview;
                _updates=_poses=0;_meterFrame=frame;
                _ctrlWin.SetRates("—","—");return;
            }
            _updates++;
            if(!ReferenceEquals(_meterFrame,frame)){_poses++;_meterFrame=frame;}
            long span=now-_meterStart;
            if(span<1000)return;
            _ctrlWin.SetRates(Math.Round(_updates*1000.0/span).ToString(),Math.Round(_poses*1000.0/span).ToString());
            _updates=_poses=0;_meterStart=now;
        }
        internal void ResetMeter(){_meterStart=0;}
        private bool _inTick;
        private void OnTick(object sender, EventArgs e){
            if(_inTick||_gamePaused||_isExiting||_shading)return;
            _inTick=true;
            try{TickCore();}finally{_inTick=false;}
        }
        private void TickCore()
        {
            if (_gamePaused) return;
            TuneClock();
            long now = _sw.ElapsedMilliseconds;
            double dtMs = now - _lastTickMs;
            if (dtMs > 100) dtMs = 100;
            _lastTickMs = now;
            double dtSec=dtMs/1000.0;LifePulse(now,dtSec);

            // 1) Update control panel preview animation
            if (_ctrlWin != null && _ctrlWin.PreviewOpen && _ctrlWin.IsVisible && _ctrlWin.WindowState != WindowState.Minimized)
            {
                AnimData pData = GetAnim(_ctrlWin.PreviewId);
                if (pData != null && pData.Frames.Count > 0)
                {
                    if (_previewFrameIndex >= pData.Frames.Count) _previewFrameIndex = 0;
                    _previewElapsedMs += dtMs * _settings.AnimationSpeed / 100.0;
                    while (_previewElapsedMs >= pData.DelaysMs[_previewFrameIndex])
                    {
                        _previewElapsedMs -= pData.DelaysMs[_previewFrameIndex];
                        _previewFrameIndex = (_previewFrameIndex + 1) % pData.Frames.Count;
                    }
                    {
                        Meter(pData.Frames[_previewFrameIndex],PreviewModel,true);
                        _ctrlWin.SetPreviewFrame(pData.Frames[_previewFrameIndex]);
                    }
                }
            }

            else if(_ctrlWin!=null && _ctrlWin.IsVisible && _ctrlWin.WindowState!=WindowState.Minimized){
                // Reuse the pet clock without forcing high-frequency rendering on settings pages.
                _wingTime+=dtSec*_settings.AnimationSpeed/100.0;
                if(now>=_nextWingPaint){
                    _nextWingPaint=now+32;
                    _ctrlWin.ShowWings();
                }
            }

            if(FridayTick(now))return;
            if(UpdateGroup(now,dtSec)){
                _petWin.Stars(false,now,false);
                Shade((_game==Game.Nap&&_sceneTime>=_travel+1.32&&_sceneTime<_duration-1.4)||
                    (_game==Game.Hang&&_sceneTime>=_travel),now);
                return;
            }
            // 2) Update floating desktop pet
            if (_petWin != null && _settings.PetVisible)
            {
                ResumeFollow(now);
                if(_friends==null)PartnerCall(now,false);
                _peekLine=-1;
                if(_isDragging)SampleDrag();
                else if(!WindowRide(now,dtSec)&&!Respond(now,dtSec)&&!Special(now))UpdatePetPhysics(dtSec,dtMs);
                Footsteps(now);
                AnimData aData = GetAnim(Clip(MainBat,_currentAnim));
                if (aData != null && aData.Frames.Count > 0)
                {
                    if (_frameIndex >= aData.Frames.Count) _frameIndex = 0;
                    _frameElapsedMs += dtMs * _settings.AnimationSpeed / 100.0;
                    while (_frameElapsedMs >= aData.DelaysMs[_frameIndex])
                    {
                        _frameElapsedMs -= aData.DelaysMs[_frameIndex];
                        if (_frameIndex + 1 >= aData.Frames.Count)
                        {
                            if (_oneShotNextAnim != null)
                            {
                                string nxt = _oneShotNextAnim;
                                _oneShotNextAnim = null;
                                SetPetAnim(nxt, true, null);
                            }
                            else if (Playing && !_isDragging && !_menuOpen && --_loopsLeft <= 0)
                            {
                                AdvancePlayAction();
                            }
                            else
                            {
                                _frameIndex = 0;
                            }
                        }
                        else
                        {
                            _frameIndex++;
                        }
                        if (Clip(MainBat,_currentAnim) != aData.Def.Id) break;
                    }
                    if(Clip(MainBat,_currentAnim)!=aData.Def.Id)aData=GetAnim(Clip(MainBat,_currentAnim))??aData;
                    // Keep the rising Zs readable regardless of the last travel direction.
                    bool reverse=Girl(MainBat)&&(_currentAnim=="02_walk"||_currentAnim=="03_run");
                    bool mirror=_settings.FlipDirection&&(_facingRight^reverse)&&_currentAnim!=HangingSleep;
                    bool resting=_currentAnim=="01_idle"||_currentAnim=="04_sit"||_currentAnim=="06_sleep"||_currentAnim==HangingSleep;
                    var drawn=_moment>0&&now<_pulseEnd&&!_isDragging&&_currentAnim==_response?Moments.Frame(MainBat,_moment,now*.001,_settings.UseSticker):aData.Frames[_frameIndex];
                    Meter(drawn,MainBat,false);
                    if(!resting||now-_lastRestPaint>=30||_frameIndex==0){
                        _petWin.SetFrame(drawn,mirror,MainBat);
                        _lastRestPaint=now;
                    }
                }
                if (_isRoaming && !ContinuousRoam)
                {
                    int secShown = (int)Math.Ceiling(Math.Max(0, _roamTimeLeft));
                    if (secShown != _lastRoamSecShown)
                    {
                        _lastRoamSecShown = secShown;
                        UpdateStatusLabel();
                    }
                }
                double baseOp = _settings.Opacity / 100.0;
                bool sleeping=_currentAnim=="59_dream"||_currentAnim=="06_sleep"||_currentAnim==HangingSleep;
                Shade(sleeping,now);
                double targetOp = (_settings.SleepFade && sleeping) ? baseOp * 0.5 : baseOp;
                if (Math.Abs(targetOp - _currentOpacity) > 0.004)
                {
                    double lerp = Math.Min(1.0, dtSec * 3.0);
                    _currentOpacity += (targetOp - _currentOpacity) * lerp;
                    if (Math.Abs(targetOp - _currentOpacity) <= 0.004) _currentOpacity = targetOp;
                    _petWin.SetRuntimeOpacity(_currentOpacity);
                }
                _petWin.Stars(_settings.TrailStars&&_isFollowingMove&&!Exploring,now,_facingRight);
                _petWin.CropAt(_peekLine);
                _petWin.SetPosition(_petX, _petY);
            }
            UpdatePlayCircle();
        }

        private void UpdatePetPhysics(double dtSec, double dtMs)
        {
            if (_isDragging || _menuOpen || (_ctrlWin != null && _ctrlWin.AdjustingPlayRadius)) return;
            if (Playing)
            {
                _pendingScrollFlag = 0;
                if (_oneShotNextAnim == null) UpdatePlayMotion(dtSec);
                return;
            }

            // Handle mouse wheel ONLY when cursor is hovering over the bat -> smooth somersault (16_roll)!
            if (_scrollRollHoldSec > 0) _scrollRollHoldSec -= dtSec;
            if (_pendingScrollFlag != 0)
            {
                _pendingScrollFlag = 0;
                Point scrollDip = ToDip(_pendingScrollPxX, _pendingScrollPxY);
            double half = _settings.Size * 0.55;
                bool overBat = (Math.Abs(scrollDip.X - _petX) <= half && Math.Abs(scrollDip.Y - _petY) <= half);
                if (overBat && _settings.ScrollRoll && _manualLockAnim == null && !_isFalling && _settings.PetVisible)
                {
                    if (!ContinuousRoam)
                    {
                        _isRoaming = false;
                        _roamTimeLeft = 0;
                    }
                    _idleSeconds = 0;
                    _scrollRollHoldSec = 0.45;
                    if (_currentAnim != "16_roll")
                    {
                    SetPetAnim("48_dizzy",true,"01_idle");
                    }
                    else
                    {
                        // Keep rolling smoothly while user continues scrolling over the bat
                        _oneShotNextAnim = "01_idle";
                    }
                }
            }
            if (_currentAnim == "16_roll" && _manualLockAnim == null && _scrollRollHoldSec > 0)
            {
                // Keep looping smoothly until scroll stops, then finish current cycle into Idle
                _oneShotNextAnim = null;
                return;
            }
            if (_currentAnim == "16_roll" && _manualLockAnim == null && _scrollRollHoldSec <= 0 && _oneShotNextAnim == null)
            {
                // Finish current roll cleanly and return to Idle
                _oneShotNextAnim = "01_idle";
                return;
            }

            // Handle fall after dragging high up
            if (_isFalling)
            {
                _fallVelY += 1600 * dtSec;
                _petY += _fallVelY * dtSec;
                if (_petY >= _fallTargetY)
                {
                    _petY = _fallTargetY;
                    _isFalling = false;
                    _fallVelY = 0;
                    SetPetAnim("01_idle", true, null);
                    _idleSeconds = 0;
                }
                return;
            }

            // Read cursor position in WPF logical DIPs
            Native.POINT rawMp;
            if (!Native.GetCursorPos(out rawMp)) return;
            Point mp = ToDip(rawMp.X, rawMp.Y);

            double mouseMoved = Math.Sqrt(Math.Pow(mp.X - _lastMouseX, 2) + Math.Pow(mp.Y - _lastMouseY, 2));
            _lastMouseX = mp.X;
            _lastMouseY = mp.Y;

            // If user locked a specific manual animation from control panel, stay put!
            if (_manualLockAnim != null) return;

            // Count down triple-click spin-and-follow timer (3-5 seconds while still following mouse!)
            if (_spinFollowSec > 0)
            {
                _spinFollowSec -= dtSec;
                if (_spinFollowSec <= 0)
                {
                    _spinFollowSec = 0;
                    if (_currentAnim == "12_spin_and_fall") SetPetAnim("01_idle", false, null);
                }
            }

            // Timed and continuous roaming share movement and spontaneous reactions.
            if (_isRoaming)
            {
                if (_flipCooldown > 0) _flipCooldown -= dtSec;
                if (!ContinuousRoam) _roamTimeLeft -= dtSec;
                if (_roamTimeLeft <= 0)
                {
                    _isRoaming = false;
                    _roamTimeLeft = 0;
                    _idleSeconds = 0;
                    SetPetAnim("01_idle", false, null);
                    UpdateStatusLabel();
                    return;
                }

                // Wait for any one-shot playful emote to complete
                if (_oneShotNextAnim != null) return;

                // Brief curious pause at a waypoint before picking another spot
                if (_roamPauseLeft > 0)
                {
                    _roamPauseLeft -= dtSec;
                    if (_currentAnim == "02_walk" || _currentAnim == "03_run")
                        SetPetAnim("01_idle");
                    return;
                }

                double rdx = _roamTargetX - _petX;
                double rdy = _roamTargetY - _petY;
                double rdist = Math.Sqrt(rdx * rdx + rdy * rdy);

                if (rdist > 14)
                {
                    // Gentle organic wandering speed (slower than frantic chase, faster if darting far)
                    double roamSpeed = rdist > 260 ? Math.Max(6, _settings.Speed * 0.95) : Math.Max(4, _settings.Speed * 0.58);
                    double factor = Math.Min(0.22, (roamSpeed * 0.011) * (dtMs / 16.0));
                    double stepX = rdx * factor;
                    double stepY = rdy * factor;
                    double maxStep = (roamSpeed * 1.45) * (dtMs / 16.0);
                    double stepLen = Math.Sqrt(stepX * stepX + stepY * stepY);
                    if (stepLen > maxStep && stepLen > 0)
                    {
                        stepX = stepX / stepLen * maxStep;
                        stepY = stepY / stepLen * maxStep;
                        stepLen = maxStep;
                    }
                    // Ensure bat keeps gently progressing toward target instead of crawling forever
                    if (stepLen < 1.1 && rdist > 0)
                    {
                        stepX = rdx / rdist * 1.1;
                        stepY = rdy / rdist * 1.1;
                        stepLen = 1.1;
                    }

                    _petX += stepX;
                    _petY += stepY;

                    if (Math.Abs(rdx) > 14 && Math.Abs(stepX) > 0.3 && _flipCooldown <= 0)
                    {
                        bool wantRight = rdx > 0;
                        if (wantRight != _facingRight)
                        {
                            _facingRight = wantRight;
                            _flipCooldown = 0.22;
                        }
                    }

                    if (rdist > 260 || stepLen > 5.8) SetPetAnim("03_run");
                    else SetPetAnim("02_walk");
                }
                else
                {
                    // Arrived at waypoint: pause briefly, maybe do a cute emote, then roam elsewhere!
                    _roamPauseLeft = 1.2 + _rng.NextDouble() * 2.2;
                    if (_rng.NextDouble() < 0.55)
                    {
                        string[] roamEmotes = new string[] { "14_stretch", "13_purr_and_turn", "15_talk", "08_left_paw", "09_right_paw", "16_roll", Play, Bounce, Hop };
                        SetPetAnim(roamEmotes[_rng.Next(roamEmotes.Length)], true, "01_idle");
                    }
                    else
                    {
                        SetPetAnim("01_idle");
                    }
                    PickNextRoamWaypoint();
                }
                return;
            }

            if(mouseMoved>2.5&&_oneShotNextAnim!=null&&_currentAnim.Length>2&&_currentAnim[0]>='4')SetPetAnim("01_idle");
            if (mouseMoved > 0 || _groupIdleSince==_lastTickMs)
            {
                if (_currentAnim == "06_sleep"||_currentAnim=="59_dream")
                {
                    SetPetAnim("01_idle", true);
                }
                _idleSeconds = 0;
            }
            else
            {
                _idleSeconds += dtSec;
            }

            if (_settings.FollowMouse)
            {
                if (_flipCooldown > 0) _flipCooldown -= dtSec;

                double toMouseX = mp.X - _petX;
                double toMouseY = mp.Y - _petY;
                double distToMouse = Math.Sqrt(toMouseX * toMouseX + toMouseY * toMouseY);

                double stopRadius = Math.Max(0, _settings.FollowDistance);
                double startRadius = stopRadius + 16; // hysteresis prevents edge jitter

                // Wait until Wake up finishes before chasing aggressively
                bool wakingUp = (_currentAnim == "07_wake_up");

                // Start chasing only when mouse moves BEYOND stopRadius + hysteresis
                // If user moves mouse TOWARD the bat (inside comfort zone), bat stays calmly in place!
                Rect vs = _desktop;
                double pad=Math.Min(_settings.Size*.5,Math.Min(vs.Width,vs.Height)*.25);
                vs.Inflate(-pad,-pad);
                bool crossing=_petX<vs.Left-3 || _petX>vs.Right+3 || _petY<vs.Top-3 || _petY>vs.Bottom+3;
                if (crossing || distToMouse > startRadius) _isFollowingMove = true;
                else if (distToMouse <= stopRadius + 3) _isFollowingMove = false;

                if (!wakingUp && _isFollowingMove && _oneShotNextAnim == null &&
                    !(_currentAnim == "06_sleep" && mouseMoved < 4))
                {
                    // Move directly toward the closest point on the comfort circle around the cursor
                    // (Never depends on _facingRight, so no flip-flop oscillation can ever occur!)
                    double ux = distToMouse > 0.001 ? toMouseX / distToMouse : 0;
                    double uy = distToMouse > 0.001 ? toMouseY / distToMouse : 0;
                    double targetX = mp.X - ux * stopRadius;
                    double targetY = mp.Y - uy * stopRadius;

                    if (targetX < vs.Left) targetX = vs.Left;
                    if (targetX > vs.Right) targetX = vs.Right;
                    if (targetY < vs.Top) targetY = vs.Top;
                    if (targetY > vs.Bottom) targetY = vs.Bottom;

                    double dx = targetX - _petX;
                    double dy = targetY - _petY;
                    double dist = Math.Sqrt(dx * dx + dy * dy);

                    if (dist > 2.5)
                    {
                        double factor = Math.Min(0.45, (_settings.Speed * 0.014) * (dtMs / 16.0));
                        double stepX = dx * factor;
                        double stepY = dy * factor;
                        double maxStep = (_settings.Speed * 2.2) * (dtMs / 16.0) * CatchUp(dist,dtSec);
                        double stepLen = Math.Sqrt(stepX * stepX + stepY * stepY);
                        if (stepLen > maxStep && stepLen > 0)
                        {
                            stepX = stepX / stepLen * maxStep;
                            stepY = stepY / stepLen * maxStep;
                            stepLen = maxStep;
                        }

                        _petX += stepX;
                        _petY += stepY;

                        if (Math.Abs(toMouseX) > 22 && Math.Abs(stepX) > 0.6 && _flipCooldown <= 0)
                        {
                            bool wantRight = (toMouseX > 0);
                            if (wantRight != _facingRight)
                            {
                                _facingRight = wantRight;
                                _flipCooldown = 0.22;
                            }
                        }

                        if (_spinFollowSec > 0) SetPetAnim("12_spin_and_fall");
                        else if (dist > 145 || stepLen > 6.5) SetPetAnim("03_run");
                        else SetPetAnim("02_walk");

                        _idleSeconds = 0;
                        return;
                    }
                    else
                    {
                        _isFollowingMove = false;
                    }
                }
            }
            else
            {
                _isFollowingMove = false;
            }

            // While triple-click spin timer is still active even if stationary near mouse
            if (_spinFollowSec > 0)
            {
                SetPetAnim("12_spin_and_fall");
                return;
            }

            // Idle / auto-behavior transitions when stationary
            if (_oneShotNextAnim == null && _settings.AutoBehavior)
            {
                if(_settings.Living&&_idleSeconds>=34&&_idleSeconds<41){
                    SetPetAnim("59_dream");
                }else if (_idleSeconds >= (DateTime.Now.Hour>=20||DateTime.Now.Hour<6?46:20)||(_settings.Living&&_settings.Energy[MainBat]<18&&_idleSeconds>16))
                {
                    SetPetAnim("06_sleep");
                }
                else if (_idleSeconds >= 10)
                {
                    if (_currentAnim != "04_sit" && _currentAnim != "06_sleep")
                        SetPetAnim("04_sit");
                }
                else if (_currentAnim == "02_walk" || _currentAnim == "03_run")
                {
                    SetPetAnim("01_idle");
                }

                // Occasional cute ambient animation OR chance-based free roaming (10-20s)!
                if (CanImprovise(_lastTickMs) && _idleSeconds >= 12 && _idleSeconds < 30 && (_currentAnim == "01_idle" || _currentAnim == "04_sit"))
                {
                    if (_settings.FreeRoam)
                    {
                        _roamRollCooldown -= dtSec;
                        if (_roamRollCooldown <= 0)
                        {
                            _roamRollCooldown = 18 + _rng.NextDouble() * 22;

                            if (_rng.NextDouble() < 0.18)
                            {
                                StartFreeRoam();_ambientRoam=true;_nextAmbient=_lastTickMs+60000;
                                return;
                            }
                        }
                    }
                    if (_idleSeconds < 25)
                    {
                        _randomActionCooldown -= dtSec;
                        if (_randomActionCooldown <= 0)
                        {
                            _randomActionCooldown = 10 + _rng.NextDouble() * 14;
                        string pick=_settings.Living?Personality():_ambientActions[_rng.Next(_ambientActions.Length)];
                            _ambientClip=true;_nextAmbient=_lastTickMs+45000;
                            SetPetAnim(pick, true, "01_idle");
                        }
                    }
                }
            }
            else if (_oneShotNextAnim == null && (_currentAnim == "02_walk" || _currentAnim == "03_run"))
            {
                SetPetAnim("01_idle");
            }
        }

        // Only use shell item geometry. Keep slow Explorer providers off the render thread.
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        private static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string type,string title);
        [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(Native.POINT pt);
        private volatile bool _looking;
        private volatile int[] _icon;
        private IntPtr _iconList;
        private void LocateIcon(){
            if(_looking||_isExiting)return;
            _looking=true;
            var searchArea=_monitorPixels;
            int offset=_rng.Next(1024);
            System.Threading.ThreadPool.QueueUserWorkItem(delegate{
                try{
                    IntPtr list=IntPtr.Zero;
                    foreach(string type in new[]{"Progman","WorkerW"}){
                        IntPtr h=IntPtr.Zero;
                        while((h=FindWindowEx(IntPtr.Zero,h,type,null))!=IntPtr.Zero){
                            IntPtr view=FindWindowEx(h,IntPtr.Zero,"SHELLDLL_DefView",null);
                            if(view!=IntPtr.Zero)list=FindWindowEx(view,IntPtr.Zero,"SysListView32",null);
                            if(list!=IntPtr.Zero)break;
                        }
                        if(list!=IntPtr.Zero)break;
                    }
                    if(list==IntPtr.Zero)return;
                    var root=System.Windows.Automation.AutomationElement.FromHandle(list);
                    var items=root.FindAll(System.Windows.Automation.TreeScope.Children,
                        new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.ControlTypeProperty,System.Windows.Automation.ControlType.ListItem));
                    for(int k=0;k<Math.Min(items.Count,12);k++){
                        Rect r=items[(offset+k)%items.Count].Current.BoundingRectangle;
                        if(r.IsEmpty||r.Width<8||r.Height<8)continue;
                        var p=new Native.POINT{X=(int)(r.Left+r.Width*.5),Y=(int)(r.Top+r.Height*.4)};
                        if(searchArea.Contains(p.X,p.Y)&&WindowFromPoint(p)==list){_iconList=list;_icon=new[]{p.X,p.Y,(int)r.Right};return;}
                    }
                }catch(System.Windows.Automation.ElementNotAvailableException){}
                catch(System.Runtime.InteropServices.COMException){}
                catch(InvalidOperationException){}
                catch(ArgumentException){}
                catch(System.TimeoutException){}
                catch(System.Runtime.InteropServices.InvalidComObjectException){}
                catch(System.UnauthorizedAccessException){}
                catch(System.ComponentModel.Win32Exception){}
                catch(NotSupportedException){}
                finally{_looking=false;}
            });
        }

        private static readonly string[] Reactions={"35_watch","34_wow","36_laugh","37_idea","40_spark","28_curious","15_talk"};
        private long _nextTrip,_nextHug=25000,_hugStart=-1,_tripStart=-1,_probe;
        private Point _entry,_ledgeA,_ledgeB;
        private Drawing.Rectangle _observed;
        private double _approach,_walk,_angle,_releaseSign;
        private int _reaction;
        private bool _hasWindow;
        private bool Exploring { get {return _tripStart>=0||_hugStart>=0;} }
        private void StopSpecial(){
            if(!Exploring)return;
            bool hug=_hugStart>=0;
            _hugStart=_tripStart=-1;
            if(hug&&_petWin!=null)_petWin.ApplyWin32Styles(_settings.ClickThrough);
            _idleSeconds=0;_isFollowingMove=false;
            if(!_isDragging&&!_isFalling&&_manualLockAnim==null&&!_isRoaming)SetPetAnim("01_idle",true);
        }
        private void StartHug(long now,Point mouse){
            _hugStart=now;_nextHug=now+90000;
            _entry=new Point(_petX,_petY);
            _angle=Math.Atan2(_petY-mouse.Y,_petX-mouse.X);
            _releaseSign=mouse.X>_desktop.Left+_desktop.Width*.5?-1:1;
            _petWin.ApplyWin32Styles(true);
        }
        private void Visit(long now){
            _tripStart=now;_probe=now+480;
            _reaction=_rng.Next(Reactions.Length-1);
            _entry=new Point(_petX,_petY);
            var monitor=Forms.Screen.FromRectangle(_monitorPixels);
            var area=monitor.WorkingArea;
            bool taskbar=++_visitKind%3==0;
            _peek=false;_perchHandle=GetForegroundWindow();
            var icon=_icon;_icon=null;
            if(icon!=null&&!monitor.Bounds.Contains(icon[0],icon[1]))icon=null;
            if(icon!=null&&WindowFromPoint(new Native.POINT{X=icon[0],Y=icon[1]})!=_iconList)icon=null;
            _hasWindow=_gameWindow.FrontBounds(out _observed);
            if(taskbar){icon=null;_hasWindow=false;}
            else if(icon!=null&&(!_hasWindow||_rng.Next(3)==0))_hasWindow=false;
            else icon=null;
            if(_hasWindow)area=Drawing.Rectangle.Intersect(area,_observed);
            if(area.Width<100||area.Height<80){area=monitor.WorkingArea;_hasWindow=false;}
            var a=ToDip(area.Left,area.Top);var b=ToDip(area.Right,area.Bottom);
            double size=_settings.Size;
            double inset=Math.Min((b.X-a.X)*.25,Math.Max(22,size*.48));
            double y=a.Y-size*.32;
            if(y<_desktop.Top+size*.48)y=a.Y+size*.48;
            bool left=_rng.Next(2)==0;
            int favorite=_settings.Favorite(MainBat);
            if(_settings.Living&&_settings.Corners[MainBat*4+favorite]>3&&_rng.Next(3)!=0)left=(favorite&1)==0;
            _ledgeA=new Point(left?a.X+inset:b.X-inset,y);
            double distance=Math.Min(b.X-a.X-2*inset,270+_rng.Next(230));
            _ledgeB=_ledgeA+new Vector(left?distance:-distance,0);
            if(taskbar){
                double edge=b.Y-size*.34;
                _ledgeA.Y=edge;_ledgeB.Y=edge;
                if(area.Top>monitor.Bounds.Top)_ledgeA.Y=_ledgeB.Y=a.Y+size*.38;
                if(area.Left>monitor.Bounds.Left||area.Right<monitor.Bounds.Right){
                    _ledgeA.X=_ledgeB.X=area.Left>monitor.Bounds.Left?a.X+size*.35:b.X-size*.35;
                    _ledgeA.Y=a.Y+size*.5;_ledgeB.Y=b.Y-size*.5;
                }
            }else if(!_hasWindow){
                if(icon!=null){
                    var work=Forms.Screen.FromPoint(new Drawing.Point(icon[0],icon[1])).WorkingArea;
                    _peek=true;
                    Point p=ToDip(icon[0],icon[1]);
                    _ledgeA=new Point(p.X,Math.Max(ToDip(work.Left,work.Top).Y+size*.46,p.Y-size*.55));
                }else _ledgeA=new Point(left?a.X+inset:b.X-inset,a.Y+(b.Y-a.Y)*.68);
                _ledgeB=_ledgeA;
            }
            _approach=Math.Max(.75,Math.Min(4,(_entry-_ledgeA).Length/380));
            _walk=(_ledgeB-_ledgeA).Length/100;
            LocateIcon();
        }
        private bool Special(long now){
            if(_friends!=null||_queued>=0||_menuOpen||_isDragging||_isFalling||_manualLockAnim!=null||
                ContinuousRoam||_spinFollowSec>0||(_ctrlWin!=null&&_ctrlWin.AdjustingPlayRadius)){
                StopSpecial();return false;
            }
            Point mouse=ToDip(_groupCursor.X,_groupCursor.Y);
            long idle=now-_groupIdleSince;
            if(_settings.Explore&&idle>=_settings.SoloSeconds*1000L&&(_tripStart>=0||(!_isFollowingMove&&now>=_nextTrip))){
                if(_isRoaming){_isRoaming=false;_roamTimeLeft=0;}
                if(_hugStart>=0)StopSpecial();
                if(_tripStart<0)Visit(now);
                if(_hasWindow&&now>=_probe){
                    _probe=now+480;
                    Drawing.Rectangle r;
                    if(!_gameWindow.FrontBounds(out r)||r!=_observed)Visit(now);
                }
                double t=(now-_tripStart)*.001;
                Point pos;
                string clip;
                if(t<_approach){
                    pos=Glide(_entry,_ledgeA,t/_approach,Math.Min(38,Math.Max(0,Math.Min(_entry.Y,_ledgeA.Y)-_desktop.Top-_settings.Size*.4)));
                    clip="03_run";
                }else if(t<_approach+_walk){
                    pos=Glide(_ledgeA,_ledgeB,(t-_approach)/_walk,0);clip="38_ledge";
                }else{
                    double wait=t-_approach-_walk;
                    pos=_ledgeB;
                    clip=(_peek||_hasWindow)&&wait<3?"58_peek":Reactions[(_reaction+(int)(wait/2.5))%Reactions.Length];
                    if(_hasWindow&&wait<3){
                        double edge=ToDip(_observed.Left,_observed.Top).Y;
                        if(edge>_desktop.Top+_settings.Size*.4){
                            double dip=Math.Pow(Math.Sin(wait*Math.PI/3),2);
                            pos.Y+=(edge-pos.Y+_settings.Size*.035)*dip;
                            _peekLine=Math.Max(0,Math.Min(_settings.Size,edge-pos.Y+_settings.Size*.5));
                            clip="35_watch";
                        }
                    }
                    if(_hasWindow&&wait>=5){
                        Point top=ToDip(_observed.Left,_observed.Top);
                        var perch=new Point(pos.X,Math.Max(top.Y+_settings.Size*.29,_desktop.Top+_settings.Size*.45));
                        pos=Glide(pos,perch,(wait-5)/.6,0);
                        clip=wait<5.6?"16_roll":"39_cling";
                    }
                    if(wait>=(_hasWindow?10:6)){_nextTrip=now+30000;StopSpecial();return false;}
                }
                if(Math.Abs(pos.X-_petX)>.1)_facingRight=(pos.X>_petX)^Girl(MainBat);
                _petX=pos.X;_petY=pos.Y;SetPetAnim(clip);return true;
            }
            if(_tripStart>=0)StopSpecial();
            if(!_settings.FollowMouse||!_settings.Hugs||_isRoaming){StopSpecial();return false;}
            if(_hugStart<0&&now>=_nextHug&&CanImprovise(now)&&idle>=15000&&_oneShotNextAnim==null&&(_petX-mouse.X)*(_petX-mouse.X)+(_petY-mouse.Y)*(_petY-mouse.Y)<62500){
                _nextHug=now+90000;
                if(_rng.Next(100)<12){_nextAmbient=now+45000;StartHug(now,mouse);}
            }
            if(_hugStart<0)return false;
            double elapsed=(now-_hugStart)*.001;
            if(elapsed>=4.6){StopSpecial();return false;}
            if(elapsed>=4.05){
                double offset=Math.Max(_settings.Size*.52,_settings.FollowDistance);
                var rest=mouse+new Vector(_releaseSign*offset,0);
                if(rest.X<_desktop.Left||rest.X>_desktop.Right)
                    rest.X=mouse.X-_releaseSign*offset;
                Point exit=Glide(mouse,rest,(elapsed-4.05)/.55,14);
                _petX=exit.X;_petY=exit.Y;SetPetAnim("21_greet");return true;
            }
            double u=Math.Min(1,elapsed/1.8);
            double theta=_angle+Math.PI*2*u*u*(3-2*u);
            double radius=Math.Max(40,_settings.Size*.85)*(1-Math.Pow(u,4));
            Point dest=mouse+new Vector(radius*Math.Cos(theta),radius*Math.Sin(theta));
            Point current=Glide(_entry,dest,elapsed/.32,0);
            _petX=current.X;_petY=current.Y;_facingRight=false;
            SetPetAnim(u<1?"03_run":"33_hug");
            return true;
        }
        private Point ToDip(int px, int py)
        {
            PresentationSource src = PresentationSource.FromVisual(_petWin);
            if (src != null && src.CompositionTarget != null)
            {
                Matrix m = src.CompositionTarget.TransformFromDevice;
                return m.Transform(new Point(px, py));
            }
            return new Point(px, py);
        }

        // --- Pet Mouse Interactions ---
        public void OnPetMouseDown(MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left) return;
            // Direct manipulation takes priority over timed reactions.
            _heldAt=_sw.ElapsedMilliseconds;_caught=_chaseEnd>_heldAt;_chaseEnd=_pulseEnd=0;_response=null;_moment=0;
            _isDragging = true;
            _dragMoved = false;
            _isFalling = false;
            if (!ContinuousRoam)
            {
                _isRoaming = false;
                _roamTimeLeft = 0;
            }
            Native.POINT mp;
            Native.GetCursorPos(out mp);
            Point dip = ToDip(mp.X, mp.Y);
            _dragStartX = dip.X;
            _dragStartY = dip.Y;
            _dragOffsetX = _petX - dip.X;
            _dragOffsetY = _petY - dip.Y;
            _petWin.CaptureMouse();
            TuneClock();
        }

        // Sample the newest pointer once per frame, even on high polling rate mice.
        private void SampleDrag()
        {
            Native.POINT mp;
            if(!Native.GetCursorPos(out mp))return;
            Point dip=ToDip(mp.X,mp.Y);
            if(_sw.ElapsedMilliseconds-_heldAt>2400)SetPetAnim("10_both_paws");
            double dx=dip.X-_dragStartX,dy=dip.Y-_dragStartY;
            if(!_dragMoved && dx*dx+dy*dy>25)
            {
                _dragMoved = true;
                _tapCount = 0;
                if (_tapTimer != null) _tapTimer.Stop();
                _spinFollowSec = 0;
                SetPetAnim("11_drag", true, null);
            }
            if (_dragMoved)
            {
                _petX = dip.X + _dragOffsetX;
                _petY = dip.Y + _dragOffsetY;
            }
        }

        public void OnPetMouseUp(MouseButtonEventArgs e)
        {
            if (!_isDragging) return;
            SampleDrag();
            if(_dragMoved)_petWin.SetPosition(_petX,_petY);
            _isDragging = false;
            _petWin.ReleaseMouseCapture();

            if (!_dragMoved)
            {
                if(_caught){_caught=false;React(73,"60_win",2000);return;}
                if(_sw.ElapsedMilliseconds-_heldAt>2400){SetPetAnim(_manualLockAnim??"01_idle",true);return;}
                if(_currentAnim=="06_sleep"||_currentAnim==HangingSleep||_currentAnim=="59_dream"){
                    if(_heldAt-_wakeAt<1300&&_wakeAt>0){_wakeAt=0;EnableAutoMode();React(68,"52_sulk",2200);}
                    else _wakeAt=_heldAt;
                    return;
                }
                _tapCount++;
                if (_tapCount >= 3)
                {
                    _tapCount = 0;
                    if (_tapTimer != null) _tapTimer.Stop();
                    if (ContinuousRoam)
                    {
                        SetPetAnim("12_spin_and_fall", true, "01_idle");
                        return;
                    }
                    // Triple-click: 3-5s spin and fall WHILE remaining in auto-follow mode!
                    _manualLockAnim = null;
                    _isRoaming = false;
                    _roamTimeLeft = 0;
                    _spinFollowSec = 3.0 + _rng.NextDouble() * 2.0; // strictly 3-5 seconds
                    SetPetAnim("12_spin_and_fall", true, null);
                    if (_ctrlWin != null) _ctrlWin.HighlightActiveAnim();
                    UpdateStatusLabel();
                    _idleSeconds = 0;
                }
                else
                {
                    if (_tapTimer != null)
                    {
                        _tapTimer.Stop();
                        _tapTimer.Start();
                    }
                }
            }
            else
            {
                if (Playing) BeginPlay();
                _settings.PetX = _petX;
                _settings.PetY = _petY;
                SaveSettings();

                // If dropped high up while Follow is off, spin & fall smoothly to near bottom!
                double floorY = _desktop.Bottom - _settings.Size * 0.55;
                if (!ContinuousRoam && !_settings.FollowMouse && _manualLockAnim == null && _petY < floorY - 120)
                {
                    _isFalling = true;
                    _fallVelY = 120;
                    _fallTargetY = floorY;
                    SetPetAnim("12_spin_and_fall", true, null);
                }
                else
                {
                    SetPetAnim(Playing ? _playAction : (_manualLockAnim ?? "01_idle"), true, null);
                }
            }
        }

        private void OnTapTimerTick(object sender, EventArgs e)
        {
            if (_tapTimer != null) _tapTimer.Stop();
            int count = _tapCount;
            _tapCount = 0;
            if (count <= 0 || _isDragging || _isFalling) return;

            if (count == 2)
            {
                if(_manualLockAnim==null&&!_isRoaming){React(63,"13_purr_and_turn",2200);return;}
                _spinFollowSec = 0;
                SetPetAnim("13_purr_and_turn", true, Playing ? _playAction : (_manualLockAnim ?? "01_idle"));
            }
            else
            {
                // A tap greets the user or responds to low energy.
                if(_manualLockAnim==null&&!_isRoaming){
                    React(0,_settings.Energy[MainBat]<24?"14_stretch":_rng.Next(2)==0?"21_greet":"44_blush",1200);return;
                }
                _spinFollowSec = 0;
                string react = _clickReactions[_clickCycleIdx % _clickReactions.Length];
                _clickCycleIdx++;
                SetPetAnim(react, true, Playing ? _playAction : (_manualLockAnim ?? "01_idle"));
            }
            if (_ctrlWin != null) _ctrlWin.HighlightActiveAnim();
            _idleSeconds = 0;
        }

        private static ControlTemplate MenuTemplate(string type,string content){
            return (ControlTemplate)System.Windows.Markup.XamlReader.Parse(
                @"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='"+type+"'>"+content+"</ControlTemplate>");
        }
        private static class MenuStyles {
            internal static readonly ControlTemplate Surface=MenuTemplate("ContextMenu",
                "<Border Background='#FC222228' BorderBrush='#554D4C59' BorderThickness='1' CornerRadius='14' Padding='5'><ScrollViewer VerticalScrollBarVisibility='Auto' HorizontalScrollBarVisibility='Disabled'><ItemsPresenter/></ScrollViewer></Border>");
            internal static readonly ControlTemplate Row=MenuTemplate("MenuItem",
                @"<Border x:Name='item' Background='Transparent' Padding='16,6' CornerRadius='4' MinWidth='212'>
                  <TextBlock Text='{TemplateBinding Header}' Foreground='#FAFAFA'/></Border>
                  <ControlTemplate.Triggers><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='item' Property='Background' Value='#443D61'/></Trigger></ControlTemplate.Triggers>");
            internal static readonly ControlTemplate Rule=MenuTemplate("Separator","<Border Height='1' Background='#507F9ABC' Margin='8,4'/>");
        }
        public ContextMenu BuildPetContextMenu()
        {
            ContextMenu cm = new ContextMenu {FontFamily=new FontFamily("Segoe UI"), FontSize=13};
            cm.Template=MenuStyles.Surface;
            cm.Opened += delegate {
                _menuOpen=true;
                if(_settings.PanelMotion&&!SystemParameters.HighContrast)ControlWindow.RevealMenu(cm);
            };
            cm.Closed += delegate { _menuOpen = false; };
            Separator pending = null;
            foreach (Control entry in PetMenuEntries(false))
            {
                if (MenuHidden((string)entry.Tag)) continue;
                if (entry is Separator) { pending = (Separator)entry; continue; }
                if (pending != null && cm.Items.Count > 0) cm.Items.Add(pending);
                pending = null;
                cm.Items.Add(entry);
            }
            if (cm.Items.Count == 0)
                cm.Items.Add(MakeMenuItem("order", L.T("Menü Sırasını Düzenle", "Edit menu order"), delegate { ShowControlPanel(); _ctrlWin.EditMenuOrder(); }));
            foreach(Control entry in cm.Items){
                if(entry is MenuItem)entry.Template=MenuStyles.Row;
                else entry.Template=MenuStyles.Rule;
            }
            return cm;
        }

        public bool MenuHidden(string id)
        {
            return _settings.HiddenMenuItems != null && Array.IndexOf(_settings.HiddenMenuItems, id) >= 0;
        }

        public List<Control> PetMenuEntries(bool defaults)
        {
            List<Control> entries = new List<Control>();
            entries.Add(MakeMenuItem("panel", L.T("Kontrol Panelini Aç", "Open control panel"), delegate { ShowControlPanel(); }));
            entries.Add(new Separator { Tag = "line1" });
            entries.Add(MakeMenuItem("auto", L.T("Otomatik Takip Modu", "Auto follow"), delegate { EnableAutoMode(); }));
            entries.Add(MakeMenuItem("short", L.T("Biraz Gezin (10-20 sn)", "Roam for 10–20 s"), delegate { StartFreeRoam(); }));
            entries.Add(MakeMenuItem("roam", ContinuousRoam ? L.T("Gezinmeyi Durdur", "Stop roaming") : L.T("Gezinme Modu", "Roam freely"), delegate
            {
                if (ContinuousRoam) EnableAutoMode();
                else BeginRoam(double.PositiveInfinity);
            }));
            entries.Add(MakeMenuItem("feedBerry",L.T("Çilek ver","Feed strawberry"),delegate{Interact(64);}));
            entries.Add(MakeMenuItem("feedCherry",L.T("Kiraz ver","Feed cherries"),delegate{Interact(65);}));
            entries.Add(MakeMenuItem("feedBanana",L.T("Muz ver","Feed banana"),delegate{Interact(66);}));
            entries.Add(MakeMenuItem("catch",L.T("Yakalamaca","Chase"),delegate{Interact(74);}));
            entries.Add(MakeMenuItem("sit", L.T("Otur", "Sit"), delegate { TriggerManualAnim("04_sit"); }));
            entries.Add(MakeMenuItem("sleep", L.T("Uyu", "Sleep"), delegate { TriggerManualAnim("06_sleep"); }));
            entries.Add(MakeMenuItem("hang", L.T("Baş Aşağı Uyu", "Sleep upside down"), delegate { TriggerManualAnim(HangingSleep); }));
            entries.Add(MakeMenuItem("play", L.T("Oyna", "Play"), delegate { TriggerManualAnim(Play); }));
            entries.Add(MakeMenuItem("stretch", L.T("Gerin", "Stretch"), delegate { TriggerManualAnim("14_stretch"); }));
            entries.Add(MakeMenuItem("purr", L.T("Mırla", "Purr"), delegate { TriggerManualAnim("13_purr_and_turn"); }));
            entries.Add(new Separator { Tag = "line2" });
            entries.Add(MakeMenuItem("sticker", _settings.UseSticker ? L.T("Sticker Çerçeve: Açık", "Sticker outline: On") : L.T("Sticker Çerçeve: Kapalı", "Sticker outline: Off"), delegate
            {
                _settings.UseSticker = !_settings.UseSticker;
                SaveSettings();
                if (_ctrlWin != null) _ctrlWin.RefreshUI();
            }));
            entries.Add(MakeMenuItem("theme", _settings.DarkTheme ? L.T("Tema: Koyu", "Theme: Dark") : L.T("Tema: Açık (Pembe)", "Theme: Light (pink)"), delegate
            {
                _settings.DarkTheme = !_settings.DarkTheme;
                SaveSettings();
                if (_ctrlWin != null) _ctrlWin.RefreshUI();
            }));
            entries.Add(MakeMenuItem("through", _settings.ClickThrough ? L.T("Tıklama Geçirgenliği: Açık", "Click-through: On") : L.T("Tıklama Geçirgenliği: Kapalı", "Click-through: Off"), delegate
            {
                _settings.ClickThrough = !_settings.ClickThrough;
                SaveSettings();
                ApplySettingsToPet();
                if (_ctrlWin != null) _ctrlWin.RefreshUI();
            }));
            entries.Add(MakeMenuItem("order", L.T("Menü Sırasını Düzenle", "Edit menu order"), delegate
            {
                ShowControlPanel();
                _ctrlWin.EditMenuOrder();
            }));
            entries.Add(MakeMenuItem("hide", L.T("Yarasayı Gizle", "Hide bat"), delegate
            {
                _settings.PetVisible = false;
                SaveSettings();
                ApplySettingsToPet();
                if (_ctrlWin != null) _ctrlWin.RefreshUI();
            }));
            entries.Add(new Separator { Tag = "line3" });
            entries.Add(MakeMenuItem("exit", L.T("Çıkış", "Exit"), delegate { ExitApp(); }));

            if (defaults || _settings.PetMenuOrder == null) return entries;
            // Retain new commands and ignore stale or duplicate saved IDs.
            List<Control> ordered = new List<Control>();
            foreach (string id in _settings.PetMenuOrder)
            {
                Control entry = entries.Find(item => (string)item.Tag == id);
                if (entry == null) continue;
                ordered.Add(entry);
                entries.Remove(entry);
            }
            ordered.AddRange(entries);
            return ordered;
        }

        private MenuItem MakeMenuItem(string id, string header, RoutedEventHandler onClick)
        {
            MenuItem mi = new MenuItem { Tag = id, Header = header };
            mi.Click += onClick;
            return mi;
        }

        private sealed class TrayColors:Forms.ProfessionalColorTable{
            public override Drawing.Color MenuItemSelected {get{return Drawing.Color.FromArgb(65,65,65);}}
            public override Drawing.Color MenuItemBorder {get{return MenuItemSelected;}}
            public override Drawing.Color MenuBorder {get{return MenuItemSelected;}}
            public override Drawing.Color ToolStripDropDownBackground {get{return Drawing.Color.FromArgb(37,37,37);}}
        }
        private void InitTray()
        {
            _tray = new Forms.NotifyIcon();
            _tray.Text = "Bat Cursor Windows";
            string icoPath = System.IO.Path.Combine(_baseDir, "yarasa.ico");
            if (File.Exists(icoPath))
            {
                try { _tray.Icon = new Drawing.Icon(icoPath); }
                catch { _tray.Icon = Drawing.SystemIcons.Application; }
            }
            else
            {
                _tray.Icon = Drawing.SystemIcons.Application;
            }

            Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip{
                ShowImageMargin=false,BackColor=Drawing.Color.FromArgb(37,37,37),ForeColor=Drawing.Color.White,
                Renderer=new Forms.ToolStripProfessionalRenderer(new TrayColors())};
            menu.Items.Add(L.T("Kontrol Panelini Aç", "Open control panel"), null, delegate { ShowControlPanel(); });
            menu.Items.Add(L.T("Yarasayı Göster / Gizle", "Show / hide bat"), null, delegate { TogglePetVisible(); });
            menu.Items.Add(L.T("Otomatik Takip Modu", "Auto follow"), null, delegate { EnableAutoMode(); });
            menu.Items.Add(L.T("Biraz Gezin (10-20 sn)", "Roam for 10–20 s"), null, delegate { StartFreeRoam(); });
            menu.Items.Add(L.T("Baş Aşağı Uyu", "Sleep upside down"), null, delegate { TriggerManualAnim(HangingSleep); });
            menu.Items.Add(L.T("Tıklama Geçirgenliğini Değiştir", "Toggle click-through"), null, delegate
            {
                _settings.ClickThrough = !_settings.ClickThrough;
                SaveSettings();
                ApplySettingsToPet();
                if (_ctrlWin != null) _ctrlWin.RefreshUI();
            });
            menu.Items.Add(L.T("Koyu / Açık Tema Değiştir", "Toggle theme"), null, delegate
            {
                _settings.DarkTheme = !_settings.DarkTheme;
                SaveSettings();
                if (_ctrlWin != null) _ctrlWin.RefreshUI();
            });
            menu.Items.Add(L.T("Animasyon Klasörünü Aç", "Open animations folder"), null, delegate { OpenFolder(); });
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add(L.T("Çıkış", "Exit"), null, delegate { ExitApp(); });
            _tray.ContextMenuStrip = menu;
            _tray.DoubleClick += delegate { ShowControlPanel(); };
            _tray.Visible = true;
        }

        public void ShowControlPanel()
        {
            if (_ctrlWin == null)
            {
                _ctrlWin = new ControlWindow(this);
                if (!_panelBounds.IsEmpty)
                {
                    _ctrlWin.WindowStartupLocation = WindowStartupLocation.Manual;
                    _ctrlWin.Left = _panelBounds.Left;
                    _ctrlWin.Top = _panelBounds.Top;
                    _ctrlWin.Width = _panelBounds.Width;
                    _ctrlWin.Height = _panelBounds.Height;
                    if (_panelMaximized) _ctrlWin.WindowState = WindowState.Maximized;
                }
                _ctrlWin.Closing += delegate {
                    _panelBounds = _ctrlWin.RestoreBounds;
                    _panelMaximized = _ctrlWin.WindowState == WindowState.Maximized;
                };
                _ctrlWin.Closed += delegate {
                    _ctrlWin = null;
                    if (_playCircle != null) { _playCircle.Close(); _playCircle = null; }
                };
                _ctrlWin.RefreshUI();
            }
            _ctrlWin.Show();
            if (_ctrlWin.WindowState == WindowState.Minimized) _ctrlWin.WindowState = WindowState.Normal;
            _ctrlWin.Activate();
        }

        public void TogglePetVisible()
        {
            _settings.PetVisible = !_settings.PetVisible;
            if(!_settings.PetVisible)Audio.Stop();
            SaveSettings();
            ApplySettingsToPet();
            if (_ctrlWin != null) _ctrlWin.RefreshUI();
            UpdateStatusLabel();
        }

        public void ApplySettingsToPet()
        {
            if (_petWin == null) return;
            if (!_settings.PetVisible) { CloseGroup(); ResetGroupTimer(); }
            if(!_settings.PetVisible||!_settings.NightCorners)ClearNight();
            if (Together) {
                for(int i=0;i<6;i++)_friends[i].Window.ApplyVisualSettings(_settings,i);
                return;
            }
            _petWin.ApplyVisualSettings(_settings);
            if(_hugStart>=0)_petWin.ApplyWin32Styles(true);
            if (_settings.PetVisible && !_gamePaused)
            {
                if (friday==null&&!_petWin.IsVisible) _petWin.Show();
            }
            else
            {
                EndFriday();EndVisit();if (_petWin.IsVisible) _petWin.Hide();
            }
            UpdateStatusLabel();
        }

        public void OpenFolder()
        {
            try { Process.Start("explorer.exe", _baseDir); } catch { }
        }

        internal static AppSettings DefaultPreferences(AppSettings old){
            // Personal records have their own reset action on the Team page.
            return new AppSettings{
                English=L.English,TourComplete=old.TourComplete,TourIndex=old.TourIndex,TourMilliseconds=old.TourMilliseconds,
                Names=old.Names,Bonds=old.Bonds,Rounds=old.Rounds,Journal=old.Journal,
                Pair=old.Pair,Ex=old.Ex,Cool=old.Cool,Crush=old.Crush,TogetherSince=old.TogetherSince,
                Pups=old.Pups,Birthdays=old.Birthdays,Celebrated=old.Celebrated,LastParty=old.LastParty,Separated=old.Separated,Energy=old.Energy,Corners=old.Corners,
                Playful=old.Playful,Quiet=old.Quiet,Visits=old.Visits
            };
        }
        public void ResetSettings()
        {
            CloseGroup();
            ResetGroupTimer();
            EndVisit();_pulseEnd=_chaseEnd=0;_response=null;_moment=0;_spinFollowSec=0;
            _settings=DefaultPreferences(_settings);
            ReadTeam();_queued=-1;
            CheckGamePause();
            SyncStartupRegistry(_settings.RunAtStartup, false);
            SaveSettings();
            ApplySettingsToPet();
            EnableAutoMode();
            if (_ctrlWin != null) _ctrlWin.RefreshUI();
        }

        public void SyncStartupRegistry(bool enable, bool showError = true)
        {
            try
            {
                RegistryKey rk = Registry.CurrentUser.OpenSubKey(
                    "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", true);
                if (rk == null) return;
                string old=rk.GetValue("YarasaCursor") as string;
                string prior=System.IO.Path.Combine(_baseDir,"YarasaCursor.exe");
                if(old!=null && old.StartsWith("\""+prior+"\"",StringComparison.OrdinalIgnoreCase))
                    rk.DeleteValue("YarasaCursor",false);
                if (enable)
                {
                    string exe = Process.GetCurrentProcess().MainModule.FileName;
                    rk.SetValue("Bat Cursor Windows", "\"" + exe + "\" --tray");
                }
                else
                {
                    rk.DeleteValue("Bat Cursor Windows", false);
                }
                rk.Close();
            }
            catch (Exception ex)
            {
                if (showError)
                    MessageBox.Show(L.T("Başlangıç ayarı güncellenemedi: ", "Could not update startup setting: ") + ex.Message, "Bat Cursor Windows");
            }
        }

        public void LoadSettings()
        {
            try
            {
                if (File.Exists(_settingsPath))
                {
                    string txt = File.ReadAllText(_settingsPath);
                    AppSettings loaded = _json.Deserialize<AppSettings>(txt);
                    if (loaded != null){
                        _settings=loaded;
                        if(!txt.Contains("\"TourComplete\""))_settings.TourComplete=true;
                        if(_settings.PetMenuOrder==null&&(_settings.HiddenMenuItems==null||_settings.HiddenMenuItems.Length==0))
                            _settings.HiddenMenuItems=(string[])AppSettings.DefaultHidden.Clone();
                    }
                }
            }
            catch { }
            ReadTeam();
            if (_settings.Size < 48) _settings.Size = 48;
            _settings.PlayRadius = Math.Max(MinPlayRadius, Math.Min(MaxPlayRadius, _settings.PlayRadius));
            if (_settings.Size > 240) _settings.Size = 240;
            if (_settings.Opacity < 25) _settings.Opacity = 25;
            if (_settings.Opacity > 100) _settings.Opacity = 100;
            _settings.AnimationSpeed = Math.Max(50, Math.Min(200, _settings.AnimationSpeed));
            if (_settings.Speed < 1) _settings.Speed = 1;
            if (_settings.Speed > 20) _settings.Speed = 20;
            _settings.SoloSeconds=Math.Max(5,Math.Min(10800,_settings.SoloSeconds));
            _settings.ParkSeconds=Math.Max(5,Math.Min(10800,_settings.ParkSeconds));
            _settings.Darkness=Math.Max(0,Math.Min(100,_settings.Darkness));
            if(_settings.TourMilliseconds==null||_settings.TourMilliseconds.Length!=7)_settings.TourMilliseconds=new int[7];
            _settings.TourIndex=Math.Max(0,Math.Min(6,_settings.TourIndex));
            if(_settings.Rounds==null||_settings.Rounds.Length!=6)_settings.Rounds=new int[6];
        }

        public void SaveSettings()
        {
            try
            {
                _settings.PetX = _petX;
                _settings.PetY = _petY;
                File.WriteAllText(_settingsPath, _json.Serialize(_settings));
            }
            catch { }
        }

        public bool IsExiting { get { return _isExiting; } }

        public void ExitApp()
        {
            if (_isExiting) return;
            _isExiting = true;EndFriday();Audio.Stop();EndVisit();
            ClearNight();
            SaveSettings();
            UninstallMouseHook();
            if (_tapTimer != null) _tapTimer.Stop();
            RenderClock(false);if (_tickTimer != null) _tickTimer.Stop();
            if (_gameTimer != null) _gameTimer.Stop();
            if(_exitSignal!=null){_exitSignal.Dispose();_exitSignal=null;}
            if (_tray != null)
            {
                _tray.Visible = false;
                _tray.Dispose();
                _tray = null;
            }
            if (_playCircle != null) { _playCircle.Close(); _playCircle = null; }
            CloseGroup();
            if (_petWin != null) _petWin.Close();
            if (_ctrlWin != null) _ctrlWin.Close();
            Program.ReleaseSingleInstance();
            _app.Shutdown(0);
        }
    }

    // --- Transparent Floating Desktop Pet Window ---
    // A separate, non-activating ring leaves the whole desktop clickable.
    public class PlayCircleWindow : Window
    {
        public PlayCircleWindow()
        {
            Title = L.T("Yarasa Oyun Alanı", "Bat play area");
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            Focusable = false;
            IsHitTestVisible = false;
            Grid ring = new Grid();
            ring.Children.Add(new Ellipse { Stroke = Brushes.Black, StrokeThickness = 5, Opacity = 0.38 });
            ring.Children.Add(new Ellipse { Stroke = Brushes.White, StrokeThickness = 3, Margin = new Thickness(1) });
            Content = ring;
            SourceInitialized += delegate
            {
                IntPtr handle = new WindowInteropHelper(this).Handle;
                int style = Native.GetWindowLong(handle, Native.GWL_EXSTYLE);
                Native.SetWindowLong(handle, Native.GWL_EXSTYLE,
                    style | Native.WS_EX_TRANSPARENT | Native.WS_EX_TOOLWINDOW);
            };
        }

        public void Display(Point center, double radius)
        {
            double side = radius * 2 + 5;
            if (Width != side) Width = Height = side;
            if (Left != center.X - side / 2) Left = center.X - side / 2;
            if (Top != center.Y - side / 2) Top = center.Y - side / 2;
            if (!IsVisible) Show();
        }
    }

    public class PetWindow : Window
    {
        private readonly PetController _ctrl;
        private readonly Image _img;
        private Image _previous;
        private string _pose;
        private double _lastGroupTime=-1;
        internal void DrawGroup(string id,SpriteFrame frame,bool flip,int model,double now){
            if(_pose!=id&&_lastGroupTime>=0&&now>=_lastGroupTime&&now-_lastGroupTime<.16&&
                !SystemParameters.HighContrast&&_img.Tag is SpriteFrame){
                if(_previous==null){
                    _previous=new Image{IsHitTestVisible=false,RenderTransformOrigin=new Point(.5,.5)};
                    RenderOptions.SetBitmapScalingMode(_previous,BitmapScalingMode.NearestNeighbor);
                    ((Grid)Content).Children.Add(_previous);
                }
                _previous.Tag=null;
                ((SpriteFrame)_img.Tag).Draw(_previous,model,_ctrl.Settings.Look(model));
                _previous.RenderTransform=new ScaleTransform(_flip.ScaleX,1);
                _previous.Opacity=0;
                _previous.BeginAnimation(OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(1,0,TimeSpan.FromMilliseconds(130)){FillBehavior=System.Windows.Media.Animation.FillBehavior.Stop});
                _img.BeginAnimation(OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(.1,1,TimeSpan.FromMilliseconds(120)){FillBehavior=System.Windows.Media.Animation.FillBehavior.Stop});
            }
            _lastGroupTime=now;_pose=id;
            SetFrame(frame,flip,model);
        }
        private readonly ScaleTransform _flip;
        private readonly DropShadowEffect _shadow;
        private double _size = 110;

        private readonly bool _visitor;
        public PetWindow(PetController ctrl, bool visitor = false)
        {
            _ctrl = ctrl;
            _visitor = visitor;
            ShowActivated = false;
            Title = L.T("Yarasa Overlay", "Bat overlay");
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            Topmost = true;
            Width = _size;
            Height = _size;

            _flip = new ScaleTransform(1, 1);
            _shadow = new DropShadowEffect();
            _shadow.Color=Color.FromRgb(12,9,27);
            _shadow.Direction=294;
            _shadow.RenderingBias=RenderingBias.Performance;

            _img = new Image();
            _img.Stretch = Stretch.Uniform;
            _img.RenderTransformOrigin = new Point(0.5, 0.5);
            _img.RenderTransform = _flip;
            RenderOptions.SetBitmapScalingMode(_img, BitmapScalingMode.NearestNeighbor);
            var layers=new Grid();layers.Children.Add(_img);Content=layers;
            if (visitor)
            {
                Title=L.T("Yarasa Arkadaşı", "Bat companion");
                IsHitTestVisible = false;
                SourceInitialized += delegate { ApplyWin32Styles(true); };
                return;
            }

            MouseDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ChangedButton == MouseButton.Right)
                {
                    ContextMenu cm = _ctrl.BuildPetContextMenu();
                    cm.IsOpen = true;
                    e.Handled = true;
                    return;
                }
                _ctrl.OnPetMouseDown(e);
            };
            MouseUp += delegate(object s, MouseButtonEventArgs e) { _ctrl.OnPetMouseUp(e); };
            SourceInitialized += delegate { ApplyWin32Styles(_ctrl.Settings.ClickThrough); };
        }

        internal void ApplyWin32Styles(bool clickThrough)
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            _handle=hwnd;
            if (hwnd == IntPtr.Zero) return;
            int ex = Native.GetWindowLong(hwnd, Native.GWL_EXSTYLE);
            ex |= Native.WS_EX_TOOLWINDOW;
            if (clickThrough) ex |= Native.WS_EX_TRANSPARENT;
            else ex &= ~Native.WS_EX_TRANSPARENT;
            Native.SetWindowLong(hwnd, Native.GWL_EXSTYLE, ex);
        }

        private TextBlock _dust;
        internal void Stars(bool on,long now,bool right){
            if(!on){if(_dust!=null)_dust.Visibility=Visibility.Collapsed;return;}
            if(_dust==null){
                _dust=new TextBlock{Text="✦ ·",Foreground=Brushes.Gold,IsHitTestVisible=false,VerticalAlignment=VerticalAlignment.Center};
                ((Grid)Content).Children.Add(_dust);
            }
            _dust.HorizontalAlignment=right?HorizontalAlignment.Left:HorizontalAlignment.Right;
            _dust.Visibility=Visibility.Visible;_dust.Opacity=.62+.35*Math.Sin(now*.009);
        }
        public void ApplyVisualSettings(AppSettings s,int model=-1)
        {
            _img.Tag=null;_size=s.Size;
            Width = _size;
            Height = _size;
            Topmost = s.AlwaysOnTop;
            _shadow.BlurRadius=Math.Max(4,Math.Min(16,_size*.081));
            _shadow.ShadowDepth=Math.Max(3,Math.Min(13,_size*.064));
            _shadow.Opacity=.45;
            _img.Effect = s.ShowShadow ? _shadow : null;
            ApplyWin32Styles(_visitor || s.ClickThrough);
        }

        public void SetRuntimeOpacity(double op)
        {
            if (op < 0.05) op = 0.05;
            if (op > 1.0) op = 1.0;
            if(Math.Abs(Opacity-op)>.0001)Opacity=op;
        }

        internal void SetProp(WriteableBitmap bitmap,double size,bool top)
        {
            _size=Width=Height=size;
            _img.Source=bitmap; Topmost=top;
            Title=L.T("Yarasa Animasyonu", "Bat animation");
        }
        private RectangleGeometry _crop;
        internal void CropAt(double line){
            if(line<0){if(_img.Clip!=null)_img.Clip=null;return;}
            if(_crop==null)_crop=new RectangleGeometry();
            _crop.Rect=new Rect(0,0,_size,line);
            if(_img.Clip!=_crop)_img.Clip=_crop;
        }
        private int _shownModel=-1;
        private int _shownScarf;
        public void SetFrame(SpriteFrame frame, bool flipX,int model=0)
        {
            int scarf=_ctrl.Settings.Look(model);
            if(_shownModel!=model||_shownScarf!=scarf){_shownScarf=scarf;_img.Tag=null;_shownModel=model;}
            frame.Draw(_img,model,scarf);
            double direction = flipX ? -1 : 1;
            if (_flip.ScaleX != direction) _flip.ScaleX = direction;
        }

        private IntPtr _handle;
        private int _pixelX=int.MinValue,_pixelY=int.MinValue;
        public void SetPosition(double centerX, double centerY)
        {
            var source=PresentationSource.FromVisual(this);
            if(source==null||source.CompositionTarget==null||_handle==IntPtr.Zero){
                Left=centerX-_size*.5;Top=centerY-_size*.5;
                _pixelX=_pixelY=int.MinValue;
                return;
            }
            Matrix scale=source.CompositionTarget.TransformToDevice;
            int x=(int)Math.Round((centerX-_size*.5)*scale.M11);
            int y=(int)Math.Round((centerY-_size*.5)*scale.M22);
            if(x==_pixelX&&y==_pixelY)return;
            // One native move for both axes, preserving size, z-order and activation.
            if(Native.SetWindowPos(_handle,IntPtr.Zero,x,y,0,0,0x0015)){
                _pixelX=x;_pixelY=y;
            }
        }
    }

    // --- Cat Cursor Inspired Pastel Control Panel Window ---
    public partial class ControlWindow : Window
    {
        private readonly PetController _ctrl;
        private SolidColorBrush _bgPage = BrushFromHex("#18161F");
        private SolidColorBrush _bgCard = BrushFromHex("#221F2D");
        private UniformGrid _roster;
        private StackPanel _stageControls;
        private ScrollViewer _lower;
        private Border _tour;
        private TextBlock _stepTitle, _stepBody;
        private Button _back, _next;
        private readonly DispatcherTimer _tourTimer=new DispatcherTimer();
        private readonly Stopwatch _tourClock=new Stopwatch();
        private const int TourDelay=3000;
        private void RecordTourTime(){
            if(!_tourClock.IsRunning)return;
            _tourClock.Stop();
            var progress=_ctrl.Settings.TourMilliseconds;
            progress[_step]=(int)Math.Min(TourDelay,Math.Max(0,progress[_step])+_tourClock.ElapsedMilliseconds);
            _tourClock.Reset();
        }
        private void UpdateCountdown(){
            RecordTourTime();
            _tourTimer.Stop();
            if(!_tour.IsVisible||WindowState==WindowState.Minimized){
                _tourClock.Stop();
                return;
            }
            long ms=_ctrl.Settings.TourComplete?0:TourDelay-_ctrl.Settings.TourMilliseconds[_step];
            string label=_step+1==_tourPages.Length?L.T("Bitir","Finish"):L.T("İleri  →","Next  →");
            _next.IsEnabled=ms<=0;
            _next.Content=ms<=0?label:label+"  ("+((ms+999)/1000)+L.T(" sn)"," s)");
            if(ms<=0){_tourClock.Stop();return;}
            _tourTimer.Interval=TimeSpan.FromMilliseconds((ms-1)%1000+1);
            _tourClock.Start();
            _tourTimer.Start();
        }
        private int _step;
        private readonly int[] _tourPages={0,1,2,7,8,6,3};
        private void BuildTour(DockPanel dock){
            var box=new StackPanel();
            _tour=new Border{BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(12),Padding=new Thickness(13,10,13,9),
                Margin=new Thickness(0,0,0,12),Child=box,Visibility=Visibility.Collapsed};
            DockPanel.SetDock(_tour,Dock.Top);dock.Children.Add(_tour);
            _stepTitle=new TextBlock{FontSize=16,FontWeight=FontWeights.Bold,TextWrapping=TextWrapping.Wrap};
            _stepBody=new TextBlock{FontSize=14,FontWeight=FontWeights.Bold,LineHeight=21,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,9)};
            box.Children.Add(_stepTitle);box.Children.Add(_stepBody);

            var buttons=new DockPanel{LastChildFill=false};
            var pad=new Thickness(12,6,12,6);
            _tourTimer.Tick+=delegate{UpdateCountdown();};
            _tour.IsVisibleChanged+=delegate{UpdateCountdown();};
            StateChanged+=delegate{UpdateCountdown();};
            Closed+=delegate{_tourTimer.Stop();RecordTourTime();if(!_ctrl.Settings.TourComplete)_ctrl.SaveSettings();};
            _back=MakePillButton(L.T("Geri","Back"),delegate{TourStep(_step-1);},pad);
            _next=MakePillButton("",delegate{if(!_next.IsEnabled||(!_ctrl.Settings.TourComplete&&_ctrl.Settings.TourMilliseconds[_step]<TourDelay))return;if(_step+1==_tourPages.Length)EndTour();else TourStep(_step+1);},pad);
            _staticButtons.Add(_back);
            DockPanel.SetDock(_next,Dock.Right);buttons.Children.Add(_next);
            DockPanel.SetDock(_back,Dock.Right);buttons.Children.Add(_back);box.Children.Add(buttons);
            var replay=MakePillButton(L.T("Öğreticiyi başlat","Start tutorial"),delegate{TourStep(0);},pad);
            var language=MakePillButton(L.English?"Türkçe":"English",delegate{_ctrl.ChangeLanguage();},pad);
            var tools=new WrapPanel{Margin=new Thickness(0,0,0,10)};
            tools.Children.Add(language);tools.Children.Add(replay);_pages[3].Children.Add(tools);
            _staticButtons.Add(language);_staticButtons.Add(replay);

        }
        private void TourStep(int step){
            if(step<0||step>=_tourPages.Length)return;
            RecordTourTime();
            if(!_ctrl.Settings.TourComplete)_ctrl.Settings.TourIndex=step;
            _step=step;
            _tour.Visibility=Visibility.Visible;
            SelectPage(_tourPages[step]);
            _back.IsEnabled=step>0;_back.Opacity=step>0?1:.4;
            _next.IsEnabled=false;
            string title,body;
            switch(step){
                case 0:
                    title=L.T("Takipçini seç","Choose your bat");
                    body=L.T("Soldan bir yarasa seç ve takip düğmesine bas. Görünüm’de boyutunu ve gölgesini ayarla.","Pick a bat on the left and press its follow button. Adjust size and shadow in Appearance.");
                    break;
                case 1:
                    title=L.T("Takip hızını ayarla","Adjust tracking");
                    body=L.T("Takip hızını ve imleçle yarasa arasındaki mesafeyi ayarla. Yarasayı taşımak için sürükle.","Set speed and pointer distance. Drag the bat to move it.");
                    break;
                case 2:
                    title=L.T("Arkadaşlarını çağır","Invite friends");
                    body=L.T("Bir oyun seç, Dene’ye bas ve fareyi iki saniye oynatma. Arkadaşlıkları Ekip’te görebilirsin.","Pick a game, press Try and keep the mouse still for two seconds. See friendships in Team.");
                    break;
                case 3:
                    title=L.T("Gardırobu dene","Try the wardrobe");
                    body=L.T("Pembe veya Leylak için bir aksesuar seç. Çıkarmak için aynı parçaya tekrar bas.","Choose an accessory for Pembe or Leylak. Press it again to remove it.");
                    break;
                case 4:
                    title=L.T("Başını okşa","Pet your bat");
                    body=L.T("İmleci tıklamadan yarasanın başında sağa sola gezdir. Meyve vermek veya yakalamaca oynamak için yarasaya sağ tıkla.","Move the pointer across its head without clicking. Right-click to offer fruit or play chase.");
                    break;
                case 5:
                    title=L.T("Bir hareket seç","Preview a move");
                    body=L.T("Hareketi solda izle. Masaüstündeki yarasa seni takip etmeye devam eder.","Watch the move on the left. Your desktop bat keeps following you.");
                    break;
                default:
                    title=L.T("Paneli yeniden aç","Reopen the panel");
                    body=L.T("Paneli kapatınca yarasa çalışır. Sağ tıkla paneli aç. Sistem’den dili ve FPS’i değiştir, Bilgi’den hata bildir.","Your bat stays active when the panel closes. Right-click to reopen it. Set language and FPS in System or report bugs in About.");
                    break;
            }
            _stepTitle.Text=(step+1)+" / "+_tourPages.Length+"    "+title;
            _stepBody.Text=body;
            UpdateCountdown();
        }
        private void EndTour(){
            _tour.Visibility=Visibility.Collapsed;
            _ctrl.Settings.TourComplete=true;
            _ctrl.SaveSettings();SelectPage(0);
        }
        internal bool PreviewOpen {get{return _page==6;}}
        internal void ShowWings(){
            if(PreviewOpen)return;
            var still=_page==8?Moments.Frame(Model,_momentDemo,_ctrl.WingTime,_ctrl.Settings.UseSticker):_ctrl.WingPreview(Model);
            if(still!=null)SetPreviewFrame(still);
        }
        private SolidColorBrush _bgPill = BrushFromHex("#2E2A3C");
        private SolidColorBrush _bgAccent = BrushFromHex("#D94B72");
        private SolidColorBrush _fgText = BrushFromHex("#F2ECF5");
        private SolidColorBrush _fgMuted = BrushFromHex("#ABA2BC");
        private SolidColorBrush _borderSoft = BrushFromHex("#3A354B");

        private Image _previewImg;
        private int Model { get { return _ctrl.PreviewModel; } }
        private int _lastModel=-1;
        private readonly ControlTemplate _sliderTemplate=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(
        @"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Slider'>
            <Grid Height='24' Background='Transparent'>
            <Border Height='6' CornerRadius='3' Background='#5584A0B8'/>
              <Track x:Name='PART_Track'>
                <Track.DecreaseRepeatButton>
                  <RepeatButton Command='Slider.DecreaseLarge' Focusable='False'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'>
            <Border Height='5' CornerRadius='3' Background='#9284EC'/>
                  </ControlTemplate></RepeatButton.Template></RepeatButton>
                </Track.DecreaseRepeatButton>
                <Track.Thumb>
            <Thumb Width='23' Height='19'><Thumb.Template><ControlTemplate TargetType='Thumb'>
            <Border Background='#F6FFFFFF' BorderBrush='#AA97C8E7' BorderThickness='1' CornerRadius='10'/>
                  </ControlTemplate></Thumb.Template></Thumb>
                </Track.Thumb>
                <Track.IncreaseRepeatButton>
                  <RepeatButton Command='Slider.IncreaseLarge' Focusable='False'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'>
                    <Border Background='Transparent'/>
                  </ControlTemplate></RepeatButton.Template></RepeatButton>
                </Track.IncreaseRepeatButton>
              </Track>
            </Grid>
            <ControlTemplate.Triggers><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.45'/></Trigger></ControlTemplate.Triggers>
        </ControlTemplate>");
        private string _selectedClip="01_idle";
        private CheckBox _hugs,_explore;
        private Slider _soloSlider;
        private TextBlock _darkLabel,_groupLabel,_soloLabel,_priority;
        private void UpdateWaitLabels(){
            var s=_ctrl.Settings;
            _soloLabel.Text=Duration(s.SoloSeconds);
            _groupLabel.Text=Duration(s.ParkSeconds);
            _priority.Visibility=s.Explore&&s.ParkEnabled&&s.SoloSeconds>=s.ParkSeconds?Visibility.Visible:Visibility.Collapsed;
        }
        private Slider _darkSlider,_groupSlider;
        private CheckBox _hearts,_naps,_corners,_lineGame;
        private CheckBox _groupEnabled,_catchUp;
        private static string Duration(int seconds)
        {
            if(seconds==0)return L.T("Kapalı", "Off");
            if(seconds<60)return seconds+L.T(" sn", " s");
            string label=seconds>=3600?(seconds/3600)+L.T(" sa", " h"):"";
            if(seconds%3600>=60)label+=" "+(seconds%3600/60)+L.T(" dk", " min");
            if(seconds%60!=0)label+=" "+(seconds%60)+L.T(" sn", " s");
            return label.Trim();
        }
        public string PreviewId {get{return PetController.Clip(Model,_selectedClip);} }
        private Border _stageBorder;
        private Border _headerCard, _leftCard, _rightCard, _divider;
        private List<TextBlock> _primaryTexts = new List<TextBlock>();
        private List<TextBlock> _mutedTexts = new List<TextBlock>();
        private List<TextBlock> _accentTexts = new List<TextBlock>();
        private List<Button> _staticButtons = new List<Button>();
        private List<CheckBox> _allChecks = new List<CheckBox>();
        private Ellipse _floorShadow;
        private TextBlock _statusBadge;
        private Border _statusPill;
        private Button _btnTogglePet;
        private Button _btnTheme;
        private Button _btnSticker;
        private Button _btnTrans;
        private Dictionary<string, Button> _animButtons = new Dictionary<string, Button>();

        private Slider _slSize, _slAnimationSpeed, _slSpeed, _slDist, _slOpacity, _slPlayRadius;
        public bool AdjustingPlayRadius
        {
            get
            {
                return IsVisible && (_slPlayRadius.IsMouseCaptureWithin ||
                    (_slPlayRadius.IsMouseOver && Mouse.LeftButton == MouseButtonState.Pressed) ||
                    (_slPlayRadius.IsKeyboardFocusWithin && (Keyboard.IsKeyDown(Key.Left) ||
                     Keyboard.IsKeyDown(Key.Right) || Keyboard.IsKeyDown(Key.Up) || Keyboard.IsKeyDown(Key.Down) ||
                     Keyboard.IsKeyDown(Key.Home) || Keyboard.IsKeyDown(Key.End) ||
                     Keyboard.IsKeyDown(Key.PageUp) || Keyboard.IsKeyDown(Key.PageDown))));
            }
        }
        private TextBlock _lblSize, _lblAnimationSpeed, _lblSpeed, _lblDist, _lblOpacity, _lblPlayRadius;
        private CheckBox _chkPauseForGames;
        private TextBox _extraGames;
        private Expander _extraGamesPanel;
        private CheckBox _chkFollow, _chkAuto, _chkFreeRoam, _chkScrollRoll, _chkSleepFade, _chkFlip, _chkTop, _chkClickThrough, _chkShadow, _chkStartup;
        private bool _updatingUI = false;

        private readonly StackPanel[] _pages=new StackPanel[9];
        private readonly Button[] _tabs=new Button[9], _faces=new Button[6];
        private readonly Image[] _icons=new Image[6];
        private string[] _names { get {return _ctrl.Settings.Names;} }
        private readonly string[] _traits={L.T("Öncü", "Leader"),L.T("Sosyal", "Social"),L.T("Hızlı", "Fast"),L.T("Sakin", "Calm"),L.T("Meraklı", "Curious"),L.T("Uykucu", "Sleepy")};
        private int _page;
        private ScrollViewer _settingsView;
        private CheckBox _wave,_personalities;
        private readonly Button[] _scenes=new Button[3],_fpsButtons=new Button[4];
        private readonly int[] _rates={24,30,60,90};
        private Border _rateTrack,_rateFocus;
        private readonly TranslateTransform _rateSlide=new TranslateTransform();
        private CheckBox _meterCheck;
        private Border _meterBox;
        private TextBlock _meterText;
        internal void SetRates(string updates,string poses){
            bool enabled=_ctrl.Settings.ShowFps;
            _meterBox.Visibility=enabled?Visibility.Visible:Visibility.Collapsed;
            if(!enabled)return;
            _meterText.Text=updates+" / "+_ctrl.EffectiveRate+" FPS   ·   "+poses+L.T(" poz/sn"," poses/s");
            if(!PreviewOpen&&!_ctrl.Settings.PetVisible)_meterText.Text=L.T("Yarasa gizli","Bat hidden");
        }
        private void RefreshRates(){
            _ctrl.ResetMeter();SetRates("—","—");
            _rateTrack.Background=_bgPill;_rateFocus.Background=_bgAccent;
            for(int i=0;i<4;i++){
                bool active=_ctrl.Settings.Fps==_rates[i];
                _fpsButtons[i].Background=Brushes.Transparent;
                _fpsButtons[i].Foreground=active?Brushes.White:_fgText;
                if(!active)continue;
                double x=_rateSlide.X,target=i*54;
                _rateSlide.BeginAnimation(TranslateTransform.XProperty,null);
                _rateSlide.X=target;
                if(MotionAllowed&&IsLoaded&&!_updatingUI&&x!=target)
                    _rateSlide.BeginAnimation(TranslateTransform.XProperty,Ease(x,target,245));
            }
        }
        private int _skyW,_skyH,_skyId=-1;
        private void SelectPage(int page)
        {
            if(page==7&&!PetController.Girl(Model)){_ctrl.PreviewModel=1;_previewImg.Tag=null;}
            int previous=_page;
            _page=page;if(previous!=page){_ctrl.ResetMeter();SetRates("—","—");}
            for(int i=0;i<_pages.Length;i++){
                var part=_pages[i];
                if(previous!=page&&i==previous&&MotionAllowed&&IsLoaded){
                    part.IsHitTestVisible=false;
                    part.IsEnabled=false;
                    var fade=Ease(part.Opacity,0,105);
                    fade.Completed+=delegate{if(part!=_pages[_page])part.Visibility=Visibility.Collapsed;};
                    part.BeginAnimation(OpacityProperty,fade);
                }else{
                    part.Visibility=page==i?Visibility.Visible:Visibility.Collapsed;
                    part.IsEnabled=part.IsHitTestVisible=page==i;
                }
                _tabs[i].Background=Brushes.Transparent;
                _tabs[i].BorderBrush=i==page?_iconSelected:_iconEdge;
                _tabs[i].Foreground=i==page?_fgText:_fgMuted;
            }
            if(previous!=page && (previous>=6||page>=6)){
                ((Panel)_roster.Parent).Children.Remove(_roster);
                (page>=6?_pages[page]:_stageControls).Children.Insert(0,_roster);
                for(int k=0;k<6;k++)_faces[k].Visibility=page==7&&!PetController.Girl(k)?Visibility.Collapsed:Visibility.Visible;
                _roster.Columns=page==7?2:6;
                _lower.Visibility=page>=6?Visibility.Collapsed:Visibility.Visible;
                _stageBorder.Margin=new Thickness(0,0,0,page>=6?0:10);
                FitLandscape();
                HighlightActiveAnim();
            }
            _settingsView.ScrollToTop();
            if(previous!=page){MoveIndicator(true);EnterGlass(_pages[page],previous<page?26:-26);}
        }
        private void Heading(Panel panel,string title,string hint)
        {
            var h=new TextBlock{Text=title,FontSize=24,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,4)};
            var note=new TextBlock{Text=hint,FontSize=12.5,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,18)};
            _primaryTexts.Add(h);_mutedTexts.Add(note);
            panel.Children.Add(h);panel.Children.Add(note);
        }
        private static int MixSky(int a,int b,double t){
            int k=(int)(Math.Max(0,Math.Min(1,t))*128),c=0;
            for(int j=0;j<24;j+=8)c|=((((a>>j)&255)*(128-k)+((b>>j)&255)*k)/128)<<j;
            return c;
        }
        private void FitLandscape(){
            int hour=DateTime.Now.Hour;
            int id=_ctrl.Settings.DaySky?(hour>=18&&hour<21?2:hour>=7&&hour<18?1:0):Math.Max(0,Math.Min(2,_ctrl.Settings.Landscape));
            for(int i=0;i<3;i++)if(_scenes[i]!=null){
                var chip=(Ellipse)_scenes[i].Content;
                chip.StrokeThickness=id==i?2.5:1;
                chip.Stroke=id==i?Brushes.White:BrushFromHex("#90FFFFFF");
                _scenes[i].Background=Brushes.Transparent;
            }
            double width=_stageBorder.ActualWidth,height=_stageBorder.ActualHeight;
            if(width<2||height<2)return;
            double unit=Math.Max(2,Math.Max(width/620,height/360));
            int w=Math.Max(1,(int)Math.Round(width/unit)),h=Math.Max(1,(int)Math.Round(height/unit));
            if(w==_skyW&&h==_skyH&&id==_skyId)return;
            if(_skyId>=0&&id!=_skyId&&MotionAllowed)_stageBorder.BeginAnimation(UIElement.OpacityProperty,Ease(.4,1,320));
            _skyW=w;_skyH=h;_skyId=id;
            double size=Math.Min(PreviewOpen?340:228,Math.Min(width*(PreviewOpen?.65:.49),height*.85));
            _previewImg.MaxWidth=_previewImg.MaxHeight=size;
            _floorShadow.Width=size*.49;
            _floorShadow.Height=size*.068;
            _floorShadow.Margin=new Thickness(0,0,0,Math.Max(6,height*.5-size*.39));
            var rgba=new int[w*h];
            int[] ramp=id==0?new[]{0x272253,0x483D81,0x7968AC,0xBD83AC,0xFFA592}:
                id==1?new[]{0x101939,0x183563,0x22678B,0x65C6B4,0xBEE5DA}:
                new[]{0x41255E,0x984E88,0xEF818A,0xFFC18A,0xFFE8AD};
            Action<int,int,int> dot=delegate(int x,int y,int c){
                if(x>=0&&x<w&&y>=0&&y<h)rgba[y*w+x]=unchecked((int)0xff000000)|c;
            };
            for(int y=0;y<h;y++){
                double u=Math.Min(4,4.9*y/h);
                int n=Math.Min(3,(int)u);
                int c=MixSky(ramp[n],ramp[n+1],u-n);
                for(int x=0;x<w;x++)dot(x,y,c);
            }
            if(id==1)for(int x=0;x<w;x++){
                double phase=x*9.0/w,edge=h*(.31+.10*Math.Sin(phase)+.048*Math.Sin(phase*2.5));
                double strength=.54+.15*Math.Sin(x*.52)+.12*Math.Cos(x*1.43);
                for(int y=0;y<edge;y++){
                    double t=y/edge;
                    dot(x,y,MixSky(rgba[y*w+x],0x63FFD0,t*t*strength*Math.Min(1,(1-t)*7)));
                }
            }
            var rand=new Random(18+id);
            for(int j=0;j<Math.Min(350,w*h/(id==2?1400:420));j++){
                int x=rand.Next(w),y=rand.Next(Math.Max(1,h*6/10));
                dot(x,y,0xFFEBCC);
                if(j%13==0)for(int r=-1;r<=1;r++){dot(x+r,y,0xFFDBBE);dot(x,y+r,0xFFDBBE);}
            }
            int radius=Math.Max(2,(int)(Math.Min(w,h)*(id==2?.135:.106)));
            int cx=(int)(w*(id==0?.17:.81)),cy=(int)(h*(id==2?.42:.25));
            for(int y=-radius;y<=radius;y++)for(int x=-radius;x<=radius;x++){
                double dx=x-.42*radius,dy=y+.33*radius;
                if(x*x+y*y<=radius*radius&&(id!=0||dx*dx+dy*dy>.84*radius*radius))
                    dot(cx+x,cy+y,id==1?0xDCF8FF:0xFFEDBC);
            }
            int[] hills=id==0?new[]{0x665186,0x433968,0x28254C}:
                id==1?new[]{0x427094,0x203F65,0x10243E}:new[]{0xAF567B,0x733961,0x372449};
            int horizon=(int)(h*.72);
            for(int layer=0;layer<3;layer++){
                int color=hills[layer];
                for(int x=0;x<w;x++){
                    double f=(double)x/w;
                    double wave=.085*Math.Sin(f*8-2+layer*.4)+.033*Math.Cos(x*.1+layer*3)+.016*Math.Sin(x*.34);
                    if(id==1)wave+=.13*(Math.Abs(2*(x%61)/61.0-1)-.6);
                    int top=(int)(h*((id==2?.54:.60)+layer*(id==2?.074:.115)+wave));
                    for(int y=top;y<h;y++)dot(x,y,color);
                    if(id==1&&layer==0&&top<h*.56)for(int y=top;y<top+(h*.56-top)*.43+rand.Next(2);y++)dot(x,y,0xB6D9E2);
                    if(layer>0&&x%5==0){
                        int sizeTree=rand.Next(4,Math.Max(6,Math.Min(25,h/8)));
                        for(int y=0;y<sizeTree+3;y++)for(int a=-y/4;a<=y/4;a++)dot(x+a,top-sizeTree+y,color);
                    }
                }
            }
            if(id==2)for(int y=horizon;y<h;y++){
                double t=(double)(y-horizon)/Math.Max(1,h-horizon);
                int water=MixSky(0xFF987E,0x603963,t);
                int glow=rand.Next(2,radius+4);
                int offset=rand.Next(31);
                for(int x=0;x<w;x++){
                    int c=Math.Abs(x-cx)<glow&&y%3!=0?0xFFE3A0:water;
                    if((x+offset)%31<3)c=MixSky(c,0xFFE9B6,.35);
                    if(Math.Min(x,w-x)<w*(.04+.23*t*t+.025*Math.Sin(y*.8)))c=0x342044;
                    dot(x,y,c);
                }
            }
            var bmp=BitmapSource.Create(w,h,96,96,PixelFormats.Pbgra32,null,rgba,w*4);
            bmp.Freeze();
            var brush=new ImageBrush(bmp){Stretch=Stretch.UniformToFill};brush.Freeze();
            _stageBorder.Background=brush;
        }
        private static ControlTemplate SwitchTemplate(){
            return GlassTemplate(@"TargetType='CheckBox'>
            <Grid Background='Transparent' MinHeight='34'>
              <Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions>
              <TextBlock Text='{TemplateBinding Content}' VerticalAlignment='Center' TextWrapping='Wrap' Margin='0,0,12,0'/>
                <Grid Grid.Column='1' Width='42' Height='22'>
                  <Border Name='track' Background='#88878C9B' CornerRadius='11'/>
                  <Border Name='lens' HorizontalAlignment='Left' Width='16' Height='16' Margin='3' CornerRadius='8' Background='White'/>
                </Grid>
              </Grid>
              <ControlTemplate.Triggers>
                <Trigger Property='IsChecked' Value='True'>
                  <Setter TargetName='track' Property='Background' Value='#806DE1'/>
                  <Setter TargetName='lens' Property='HorizontalAlignment' Value='Right'/>
                </Trigger>
                <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.45'/></Trigger>
                <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='track' Property='Opacity' Value='.83'/></Trigger>
                <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='track' Property='BorderBrush' Value='#BBABFF'/><Setter TargetName='track' Property='BorderThickness' Value='2'/></Trigger>
            </ControlTemplate.Triggers>");
        }

        private readonly ControlTemplate _switch=SwitchTemplate();

        public ControlWindow(PetController ctrl)
        {
            _ctrl = ctrl;
            Title = L.T("Bat Cursor Windows — Kontrol Paneli", "Bat Cursor Windows — Control panel");
            Width=Math.Min(1190,SystemParameters.WorkArea.Width);
            Height=Math.Min(826,SystemParameters.WorkArea.Height);
            MinWidth = Math.Min(840,SystemParameters.WorkArea.Width);
            MinHeight = Math.Min(560,SystemParameters.WorkArea.Height);
            UseLayoutRounding=true;
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
            Background = _bgPage;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = new FontFamily("Segoe UI");

            string icoPath = System.IO.Path.Combine(ctrl.BaseDir, "yarasa.ico");
            if (File.Exists(icoPath))
            {
                try { Icon = BitmapFrame.Create(new Uri(icoPath, UriKind.Absolute)); } catch { }
            }

            BuildLayout();


        }

        private static SolidColorBrush BrushFromHex(string hex)
        {
            return (SolidColorBrush)new BrushConverter().ConvertFromString(hex);
        }

        private Border Card(UIElement child, Thickness pad)
        {
            Border b = new Border();
            b.Background = _bgCard;
            b.CornerRadius = new CornerRadius(18);
            b.Padding = pad;
            b.Child = child;
            b.BorderThickness=new Thickness(1);b.BorderBrush=_borderSoft;
            return b;
        }

        private Button MakePillButton(string text, RoutedEventHandler onClick, Thickness pad)
        {
            Button btn = new Button();
            btn.Content = text;
            btn.Padding = pad;
            btn.Margin = new Thickness(0, 0, 7, 7);
            btn.FontSize = 12.5;
            btn.FontWeight = FontWeights.SemiBold;
            btn.Foreground = _fgText;
            btn.Background = _bgPill;
            btn.BorderThickness = new Thickness(0);
            btn.Cursor = Cursors.Hand;

            btn.BorderBrush=Brushes.Transparent;btn.Template=GlassButton;AnimatePill(btn);
            btn.Click += onClick;
            return btn;
        }

        private void SetPillActive(Button btn, bool active)
        {
            btn.Background=active?(_active??_bgAccent):_bgPill;
            btn.Foreground = active ? Brushes.White : _fgText;
        }

        private void BuildLayout()
        {
            Grid root = new Grid();
            root.Margin = new Thickness(20);
            var inputStyle=new Style(typeof(TextBox));
            inputStyle.Setters.Add(new Setter(TextBox.TemplateProperty,GlassInput));
            Resources[typeof(TextBox)]=inputStyle;
            StyleScroll();
            root.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition() { Height = new GridLength(1, GridUnitType.Star) });

            // --- Header Bar ---
            DockPanel header = new DockPanel();

            StackPanel brand = new StackPanel();
            brand.Orientation = Orientation.Horizontal;
            brand.VerticalAlignment = VerticalAlignment.Center;
            Image logo = new Image();
            logo.Width = 44; logo.Height = 44;
            logo.Margin = new Thickness(0, 0, 12, 0);
            RenderOptions.SetBitmapScalingMode(logo, BitmapScalingMode.NearestNeighbor);
            string icoPath = System.IO.Path.Combine(_ctrl.BaseDir, "yarasa.ico");
            if (File.Exists(icoPath))
            {
                try { var frames=new IconBitmapDecoder(new Uri(icoPath,UriKind.Absolute),BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames;
                foreach(var frame in frames)if(frame.PixelWidth==64)logo.Source=frame; } catch { }
            }
            logo.Margin=new Thickness(2);
            brand.Children.Add(new Border{Child=logo,Background=Wash(65,"#DBF8FF","#B1BCFF"),CornerRadius=new CornerRadius(23),Margin=new Thickness(0,0,14,0)});

            TextBlock h1 = new TextBlock();
            h1.Text = "Bat Cursor Windows";
            h1.FontSize = 21;
            h1.FontWeight = FontWeights.Bold;
            h1.Foreground = _fgText;
            _primaryTexts.Add(h1);

            _statusPill = new Border();
            _statusPill.Background = _bgPill;
            _statusPill.CornerRadius = new CornerRadius(14);
            _statusPill.Padding = new Thickness(12, 5, 12, 5);
            _statusPill.Margin = new Thickness(12, 0, 8, 0);
            _statusPill.HorizontalAlignment = HorizontalAlignment.Left;
            _statusPill.VerticalAlignment = VerticalAlignment.Center;
            _statusBadge = new TextBlock();
            _statusBadge.Text = L.T("Takip Ediyor", "Following");
            _statusBadge.FontSize = 12;
            _statusBadge.FontWeight = FontWeights.SemiBold;
            _statusBadge.TextTrimming = TextTrimming.CharacterEllipsis;
            _statusBadge.Foreground = _fgText;
            _statusPill.Child = _statusBadge;
            DockPanel.SetDock(brand, Dock.Left);
            header.Children.Add(brand);

            StackPanel topBtns = new StackPanel();
            topBtns.Orientation = Orientation.Horizontal;
            topBtns.VerticalAlignment = VerticalAlignment.Center;
            _btnTheme = MakePillButton(L.T("Açık Tema", "Light theme"), delegate
            {
                _ctrl.Settings.DarkTheme = !_ctrl.Settings.DarkTheme;
                _ctrl.SaveSettings();
                RefreshUI();
            }, new Thickness(9, 8, 9, 8));
            _btnTogglePet = MakePillButton(L.T("Yarasayı Gizle", "Hide bat"), delegate { _ctrl.TogglePetVisible(); }, new Thickness(9, 8, 9, 8));
            Button btnReload = MakePillButton(L.T("Yenile", "Refresh"), delegate { _ctrl.ReloadAnimations(); _ctrl.ApplySettingsToPet(); }, new Thickness(9, 8, 9, 8));
            Button btnFolder = MakePillButton(L.T("Klasör", "Folder"), delegate { _ctrl.OpenFolder(); }, new Thickness(9, 8, 9, 8));
            Button btnQuit = MakePillButton(L.T("Çıkış", "Exit"), delegate { _ctrl.ExitApp(); }, new Thickness(9, 8, 9, 8));
            btnQuit.Margin = new Thickness(0, 0, 0, 7);
            _staticButtons.Add(_btnTheme);
            _staticButtons.Add(btnReload);
            _staticButtons.Add(btnFolder);
            _staticButtons.Add(btnQuit);
            var reset=MakePillButton(L.T("Varsayılan Ayarlar", "Restore defaults"),delegate{ RestorePreferences(); },new Thickness(9,8,9,8));
            reset.ToolTip=L.T("İlk kurulum ayarlarına dön. İsimler ve anılar korunur.", "Restore initial settings. Names and memories are kept.");
            topBtns.Children.Add(SoundButton());
            _staticButtons.Add(reset);topBtns.Children.Add(reset);
            topBtns.Children.Add(_btnTheme);
            topBtns.Children.Add(_btnTogglePet);
            foreach(Button b in topBtns.Children)b.Margin=new Thickness(6,0,0,0);
            btnQuit.Margin=new Thickness(6,0,0,0);
            topBtns.Children.Add(btnQuit);
            DockPanel.SetDock(topBtns, Dock.Right);
            header.Children.Add(topBtns);
            header.Children.Add(_statusPill);
            var bar=new Grid();
            bar.Children.Add(header);
            brand.Children.Add(h1);
            h1.VerticalAlignment=VerticalAlignment.Center;
            _statusPill.Margin=new Thickness(16,0,0,0);
            bar.SizeChanged+=delegate{
                _statusPill.Visibility=bar.ActualWidth<920?Visibility.Collapsed:Visibility.Visible;
                h1.FontSize=bar.ActualWidth<920?18:22;
            };
            _headerCard = Card(bar, new Thickness(18, 12, 18, 10));
            _headerCard.Margin = new Thickness(0, 0, 0, 14);
            Grid.SetRow(_headerCard, 0);
            root.Children.Add(_headerCard);

            // --- Main Split Grid ---
            Grid main = new Grid();
            main.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1.06,GridUnitType.Star)});
            main.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(14) });
            main.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1.0, GridUnitType.Star) });
            Grid.SetRow(main, 1);

            // === LEFT: Preview Stage & Animation Buttons ===
            Grid leftPanel = new Grid();
            leftPanel.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star),MinHeight=135});
            leftPanel.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            StackPanel leftStack=_stageControls=new StackPanel();
            var lower=_lower=new ScrollViewer{Content=leftStack,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            leftPanel.SizeChanged+=delegate {lower.MaxHeight=Math.Max(152,leftPanel.ActualHeight-155);};
            Grid.SetRow(lower,1);leftPanel.Children.Add(lower);

            _stageBorder = new Border();
            _stageBorder.CornerRadius=new CornerRadius(22);
            _stageBorder.SizeChanged+=delegate{FitLandscape();};
            _stageBorder.Margin = new Thickness(0, 0, 0, 10);

            Grid stageGrid = new Grid();
            _floorShadow = new Ellipse();
            _floorShadow.Width=88; _floorShadow.Height=12;
            _floorShadow.Fill=new SolidColorBrush(Color.FromArgb(80,0,0,0));
            _floorShadow.VerticalAlignment = VerticalAlignment.Bottom;
            _floorShadow.Margin=new Thickness(0,0,0,16);
            stageGrid.Children.Add(_floorShadow);

            _previewImg = new Image();
            _previewImg.MaxWidth = 176; _previewImg.MaxHeight = 176;
            _previewImg.Stretch = Stretch.Uniform;
            _previewImg.VerticalAlignment = VerticalAlignment.Center;
            _previewImg.HorizontalAlignment = HorizontalAlignment.Center;
            RenderOptions.SetBitmapScalingMode(_previewImg, BitmapScalingMode.NearestNeighbor);
            stageGrid.Children.Add(_previewImg);

            RenderOptions.SetBitmapScalingMode(_stageBorder,BitmapScalingMode.NearestNeighbor);
            var roster=_roster=new UniformGrid{Rows=1,Columns=6,Margin=new Thickness(0,3,0,14)};
            for(int i=0;i<6;i++){
                int model=i;
                Image icon=new Image{Width=60,Height=60,Stretch=Stretch.Uniform};
                RenderOptions.SetBitmapScalingMode(icon,BitmapScalingMode.NearestNeighbor);
                _icons[i]=icon;
                var stack=new StackPanel();
                stack.Children.Add(icon);
                _labels[i]=new TextBlock{Text=_names[i],HorizontalAlignment=HorizontalAlignment.Center,FontSize=12,
                    MaxWidth=65,TextTrimming=TextTrimming.CharacterEllipsis};
                stack.Children.Add(_labels[i]);
                Button b=MakePillButton("",delegate{
                    if(_ctrl.PreviewModel!=model)EnterGlass(_previewImg,12);
                    _ctrl.PreviewModel=model;
                    _ctrl.RestartPreview();
                    _previewImg.Tag=null;
                    HighlightActiveAnim();
                },new Thickness(0,2,0,6));
                b.Content=stack;b.Margin=new Thickness(2,0,2,0);
                b.ToolTip=_names[i]+" · "+_traits[i];
                System.Windows.Automation.AutomationProperties.SetName(b,_names[i]);
                _faces[i]=b;roster.Children.Add(b);
            }
            leftStack.Children.Add(roster);
            ProfileControls(leftStack);


            _heroName=new TextBlock{Foreground=Brushes.White,FontWeight=FontWeights.SemiBold,FontSize=13,MaxWidth=156,TextTrimming=TextTrimming.CharacterEllipsis};
            stageGrid.Children.Add(new Border{Background=BrushFromHex("#96222C53"),BorderBrush=BrushFromHex("#72FFFFFF"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(18),Padding=new Thickness(13,6,13,6),Margin=new Thickness(13),HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Bottom,Child=_heroName});
            _meterText=new TextBlock{Foreground=Brushes.White,FontSize=11,FontWeight=FontWeights.SemiBold};
            _meterBox=new Border{Child=_meterText,Background=BrushFromHex("#CD19192A"),Padding=new Thickness(9,5,9,5),CornerRadius=new CornerRadius(9),Margin=new Thickness(10),HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom};
            _meterBox.ToolTip=L.T("Güncelleme / hedef FPS · saniyede değişen pozlar. Animasyonlar sekmesinde önizleme, diğer sekmelerde takipçi ölçülür.","Updates / target FPS · pose changes per second. Measures the preview in Animations and the follower elsewhere.");
            stageGrid.Children.Add(_meterBox);
            _stageBorder.Child = stageGrid;
            leftPanel.Children.Add(_stageBorder);


            var wrap=new System.Windows.Controls.Primitives.UniformGrid{Columns=4};
            foreach (AnimDef def in PetController.Defs)
            {
                string id = def.Id;
                bool play = id == PetController.Play;
                Button b = MakePillButton(play ? L.T("Oyna", "Play") : L.T(def.Tr,def.En), delegate
                {
                    _selectedClip=id;
                    EnterGlass(_previewImg,8);
                    _ctrl.RestartPreview();
                    HighlightActiveAnim();
                },new Thickness(2,5,2,5));
                b.Margin=new Thickness(3,4,3,4);
                b.MinHeight=36;
                b.FontSize=12;
                if(id=="12_spin_and_fall")b.Content=L.T("Takla", "Flip");
                if(id==PetController.HangingSleep)b.Content=L.T("Ters uyku", "Hang asleep");
                b.Content=new TextBlock{Text=(string)b.Content,TextWrapping=TextWrapping.Wrap,TextAlignment=TextAlignment.Center};
                b.ToolTip=L.T(def.Tr,def.En);
                _animButtons[id] = b;
                wrap.Children.Add(b);
            }
            wrap.SizeChanged+=delegate{
                int columns=wrap.ActualWidth<375?3:4;
                if(wrap.Columns!=columns)wrap.Columns=columns;
            };


            _leftCard = Card(leftPanel, new Thickness(16));
            Grid.SetColumn(_leftCard, 0);
            main.Children.Add(_leftCard);

            // === RIGHT: Settings Card ===
            ScrollViewer sv = new ScrollViewer();
            sv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            _settingsView=sv;
            var settingsDock=new DockPanel();
            var nav=_nav=new UniformGrid{Rows=9,Columns=1};
            string[] symbols={"\uE790","\uE962","\uE716","\uE713","\uE77B","\uE946","\uE768","\uE7E6","\uEB51"};
            var labels=new[]{L.T("Görünüm", "Appearance"),L.T("Hareketler", "Motion"),L.T("Grup", "Group"),L.T("Sistem", "System"),L.T("Ekip", "Team"),L.T("Bilgi", "About"),L.T("Animasyon","Animations"),L.T("Gardırop","Wardrobe"),L.T("Etkileşim","Interact")};
            var pages=new Grid();
            for(int i=0;i<labels.Length;i++){
                int page=i;
                Button tab=MakePillButton(labels[i],delegate{SelectPage(page);},new Thickness(1,10,1,10));
                var body=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center};
                _glyphs[i]=new TextBlock{FontFamily=new FontFamily("Segoe MDL2 Assets"),Text=symbols[i],FontSize=20,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,0,0,6)};
                body.Children.Add(_glyphs[i]);body.Children.Add(new TextBlock{Text=labels[i],HorizontalAlignment=HorizontalAlignment.Center});
                tab.Content=body;tab.FontSize=11.5;tab.Padding=new Thickness(0);
                tab.Margin=new Thickness(0);tab.VerticalAlignment=VerticalAlignment.Center;
                System.Windows.Automation.AutomationProperties.SetName(tab,labels[i]);_tabs[i]=tab;
                _pages[i]=new StackPanel{Margin=new Thickness(3,0,6,5)};
                pages.Children.Add(_pages[i]);
            }
            _pages[6].Children.Add(wrap);
            foreach(int index in new[]{0,1,2,4,7,8,6,3,5})nav.Children.Add(_tabs[index]);
            MountGlass(main,root);
            _divider=new Border{Height=0};
            DockPanel.SetDock(_divider,Dock.Top);settingsDock.Children.Add(_divider);
            Heading(_pages[0],L.T("Görünüm", "Appearance"),L.T("Boyutu, çerçeveyi ve animasyon hızını ayarla.", "Adjust size, outline and animation speed."));
            Heading(_pages[1],L.T("Hareket ve takip", "Motion and tracking"),L.T("İmleci izlerken ve kendi başına gezerken nasıl hareket edeceğini seç.", "Choose how your bat follows the pointer and explores."));
            Heading(_pages[2],L.T("Arkadaşlarla gezinme", "Group activities"),L.T("Fareyi hareket ettirdiğinde arkadaşlar ayrılır ve önceki moda dönersin.", "Move the mouse to end the gathering and resume the previous mode."));
            Heading(_pages[3],L.T("Sistem", "System"),L.T("Oyunlarda duraklatma, başlangıç ve sağ tık menüsü.", "Game pause, startup and context menu."));
            BuildTour(settingsDock);
            TeamPage();
            Information();
            StackPanel rightStack=_pages[2];
            _explore=AddCheck(rightStack,L.T("Tek başına pencereleri ve simgeleri keşfet","Explore windows and icons alone"),delegate(bool v){
                _ctrl.Settings.Explore=v;_soloSlider.IsEnabled=v;UpdateWaitLabels();_ctrl.ResetGroupTimer();_ctrl.SaveSettings();
            });
            _soloSlider=AddSlider(rightStack,L.T("Tek başına keşif başlangıcı","Start solo exploration"),1,114,1,out _soloLabel,delegate(double v){
                _ctrl.Settings.SoloSeconds=WaitSeconds((int)v);UpdateWaitLabels();_ctrl.ResetGroupTimer();_ctrl.SaveSettings();
            });
            _groupEnabled=AddCheck(rightStack,L.T("Fare hareketsizken birlikte gezip oynasınlar", "Play together when the mouse is idle"),delegate(bool v){
                _ctrl.Settings.ParkEnabled=v;
                _groupSlider.IsEnabled=v;UpdateWaitLabels();
                _ctrl.ResetGroupTimer();
                _ctrl.SaveSettings();
            });
            _groupSlider=AddSlider(rightStack,L.T("Grubu çağırma süresi","Call friends after"),1,114,1,out _groupLabel,delegate(double v){
                _ctrl.Settings.ParkSeconds=WaitSeconds((int)v);
                UpdateWaitLabels();
                _ctrl.ResetGroupTimer();
                _ctrl.SaveSettings();
            });
            _groupSlider.ToolTip=L.T("5 saniye – 3 saat. Kısa süreleri hassas ayarlamak için ok tuşlarını kullan.", "5 seconds to 3 hours. Use the arrow keys for finer control.");
            _priority=new TextBlock{Text=L.T("Grup önce başlayacak. Tek başına keşif için daha kısa bir süre seç.","Group takes priority. Choose a shorter wait for solo exploration."),TextWrapping=TextWrapping.Wrap};
            _mutedTexts.Add(_priority);rightStack.Children.Add(_priority);
            GameControls(rightStack);
            _personalities=AddCheck(rightStack,L.T("Karaktere göre davran", "Use individual personalities"),delegate(bool v){
                _ctrl.Settings.Personalities=v;_ctrl.SaveSettings();HighlightActiveAnim();
            });
            _wave=AddCheck(rightStack,L.T("Sırayla zıplama dalgası", "Jump wave"),delegate(bool v){
                _ctrl.Settings.Wave=v;_ctrl.SaveSettings();
            });
            _hearts=AddCheck(rightStack,L.T("Kalpli buluşmalar", "Heart exchanges"),delegate(bool v){
                _ctrl.Settings.Hearts=v; _ctrl.SaveSettings();
            });
            _naps=AddCheck(rightStack,L.T("Gerinme ve uyku molaları", "Stretch and nap breaks"),delegate(bool v){
                _ctrl.Settings.Naps=v; _ctrl.SaveSettings();
            });
            _corners=AddCheck(rightStack,L.T("Pencere köşelerinde tur at", "Circle window corners"),delegate(bool v){
                _ctrl.Settings.CornerLoops=v; _ctrl.SaveSettings();
            });
            _lineGame=AddCheck(rightStack,L.T("Peş peşe uçuş", "Fly in formation"),delegate(bool v){
                _ctrl.Settings.FollowLine=v; _ctrl.SaveSettings();
            });
            // Style Switch
            rightStack=_pages[0];
            TextBlock lblStyle = new TextBlock();
            lblStyle.Text = L.T("Çerçeve Stili", "Outline");
            lblStyle.FontSize = 12;
            lblStyle.FontWeight = FontWeights.SemiBold;
            lblStyle.Foreground = _fgMuted;
            lblStyle.Margin = new Thickness(0, 0, 0, 6);
            _mutedTexts.Add(lblStyle);
            rightStack.Children.Add(lblStyle);

            StackPanel styleRow = new StackPanel();
            styleRow.Orientation = Orientation.Horizontal;
            styleRow.Margin = new Thickness(0, 0, 0, 10);
            _btnSticker = MakePillButton(L.T("Sticker (Beyaz Çerçeve)", "Sticker (white outline)"), delegate
            {
                _ctrl.Settings.UseSticker = true;
                _ctrl.SaveSettings();
                RefreshUI();
            }, new Thickness(12, 7, 12, 7));
            _btnTrans = MakePillButton(L.T("Şeffaf", "Transparent"), delegate
            {
                _ctrl.Settings.UseSticker = false;
                _ctrl.SaveSettings();
                RefreshUI();
            }, new Thickness(14, 7, 14, 7));
            styleRow.Children.Add(_btnSticker);
            styleRow.Children.Add(_btnTrans);
            rightStack.Children.Add(styleRow);
            var choices=new UniformGrid{Columns=3,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(9)};
            Brush[] skies={Wash(80,"#4F4B9A","#E5B5DF"),Wash(80,"#24518B","#62EDC1"),Wash(80,"#CD567D","#FFCC76")};
            string[] titles={L.T("Ay Işığı","Moonlight"),L.T("Kutup Işıkları","Aurora"),L.T("Gün Batımı","Sunset")};
            for(int i=0;i<3;i++){
                int index=i;
                _scenes[i]=MakePillButton(titles[i],delegate{
                    _clockSky.IsChecked=false;_ctrl.Settings.Landscape=index;FitLandscape();_ctrl.SaveSettings();
                },new Thickness(0));
                var dot=_scenes[i];
                dot.Width=dot.Height=26;dot.Margin=new Thickness(0);
                dot.Content=new Ellipse{Width=18,Height=18,Fill=skies[i]};
                dot.ToolTip=titles[i];
                System.Windows.Automation.AutomationProperties.SetName(dot,titles[i]);
                choices.Children.Add(_scenes[i]);
            }
            stageGrid.Children.Add(choices);

            // Sliders
            _slSize = AddSlider(rightStack, L.T("Boyut", "Size"), 48, 240, 2, out _lblSize, delegate(double v)
            {
                _ctrl.Settings.Size = v;
                _lblSize.Text = string.Format("{0:0} px", v);
                _ctrl.ApplySettingsToPet();
                _ctrl.SaveSettings();
            });
            rightStack=_pages[1];
            _slSpeed = AddSlider(rightStack, L.T("Takip Hızı", "Follow speed"), 1, 20, 1, out _lblSpeed, delegate(double v)
            {
                _ctrl.Settings.Speed = v;
                _lblSpeed.Text = string.Format("{0:0}", v);
                _ctrl.SaveSettings();
            });
            _catchUp=AddCheck(rightStack,L.T("İmleç uzaklaşınca hafifçe hızlan", "Speed up slightly when the pointer moves far away"),delegate(bool v){
                _ctrl.Settings.CatchUp=v;
                _ctrl.SaveSettings();
            });
            rightStack=_pages[0];
            _slAnimationSpeed = AddSlider(rightStack, L.T("Animasyon Hızı", "Animation speed"), 50, 200, 5, out _lblAnimationSpeed, delegate(double v)
            {
                _ctrl.Settings.AnimationSpeed = (int)v;
                _lblAnimationSpeed.Text = "%" + (int)v;
                _ctrl.SaveSettings();
            });
            rightStack=_pages[1];
            _slDist = AddSlider(rightStack, L.T("İmleçten Mesafe", "Pointer distance"), 0, 150, 5, out _lblDist, delegate(double v)
            {
                _ctrl.Settings.FollowDistance = v;
                _lblDist.Text = string.Format("{0:0} px", v);
                _ctrl.SaveSettings();
            });
            rightStack=_pages[0];
            _slOpacity = AddSlider(rightStack, L.T("Opaklık", "Opacity"), 25, 100, 5, out _lblOpacity, delegate(double v)
            {
                _ctrl.Settings.Opacity = v;
                _lblOpacity.Text = string.Format("%{0:0}", v);
                _ctrl.ApplySettingsToPet();
                _ctrl.SaveSettings();
            });
            rightStack=_pages[1];
            _slPlayRadius = AddSlider(rightStack, L.T("Oyun alanı yarıçapı", "Play radius"), PetController.MinPlayRadius,
                PetController.MaxPlayRadius, 10, out _lblPlayRadius, delegate(double v)
            {
                _ctrl.SetPlayRadius(v);
                _lblPlayRadius.Text = string.Format("{0:0} px", v);
                _ctrl.SaveSettings();
            });
            _slPlayRadius.ToolTip = L.T("Yarasanın oyuna başladığı noktadan uzaklaşabileceği en fazla mesafe", "Maximum distance from the starting point");
            _slPlayRadius.IsMoveToPointEnabled = true;
            rightStack=_pages[3];
            var rateRow=new DockPanel{Margin=new Thickness(0,5,0,12),LastChildFill=true};
            var track=new Grid{Width=216,Height=28};
            _rateFocus=new Border{Width=54,CornerRadius=new CornerRadius(8),HorizontalAlignment=HorizontalAlignment.Left,RenderTransform=_rateSlide};
            track.Children.Add(_rateFocus);
            var rates=new UniformGrid{Columns=4};
            for(int i=0;i<_rates.Length;i++){
                int n=i;
                var btn=_fpsButtons[i]=MakePillButton(_rates[i].ToString(),delegate{
                    _ctrl.Settings.Fps=_rates[n];RefreshRates();_ctrl.SaveSettings();
                },new Thickness(0));
                btn.Margin=new Thickness(0);btn.FontSize=12;btn.ToolTip=_rates[i]+" FPS";
                rates.Children.Add(btn);
            }
            track.Children.Add(rates);
            _rateTrack=new Border{Child=track,CornerRadius=new CornerRadius(10),Padding=new Thickness(2)};
            DockPanel.SetDock(_rateTrack,Dock.Right);rateRow.Children.Add(_rateTrack);
            var rateTitle=new TextBlock{Text=L.T("Kare hızı (FPS)","Frame rate (FPS)"),VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap};
            _primaryTexts.Add(rateTitle);rateRow.Children.Add(rateTitle);rightStack.Children.Add(rateRow);
            SoundPacks(rightStack);
            _meterCheck=AddCheck(rightStack,L.T("Canlı FPS sayacını göster","Show live FPS counter"),delegate(bool v){
                _ctrl.Settings.ShowFps=v;_ctrl.ResetMeter();SetRates("—","—");_ctrl.SaveSettings();
            });
            _motion=AddCheck(rightStack,L.T("Menü animasyonları","Menu animations"),delegate(bool v){
                _ctrl.Settings.PanelMotion=v;_ctrl.SaveSettings();
            });
            _chkPauseForGames = AddCheck(rightStack, L.T("Oyun oynarken otomatik duraklat", "Pause automatically during games"), delegate(bool enabled)
            {
                _ctrl.Settings.PauseForGames = enabled;
                _extraGamesPanel.IsEnabled = enabled;
                _ctrl.CheckGamePause();
                _ctrl.SaveSettings();
            });
            _chkPauseForGames.ToolTip = L.T("Oyun ön plandayken tüm yarasaları gizler. Masaüstüne dönünce devam eder.", "Hide all bats while playing. Return to the desktop to resume.");
            _extraGamesPanel = new Expander { Header = L.T("Ek oyunlar", "Additional games"), FontSize = 12,
                Margin = new Thickness(0, 1, 0, 5) };
            StackPanel gameFields = new StackPanel { Margin = new Thickness(5, 4, 5, 6) };
            TextBlock gameHelp = new TextBlock { Text = L.T("Tanınmayan oyunların dosya adlarını oyun.exe, yaris.exe gibi virgülle ayır. Kaydetmek için Enter’a bas.", "Separate executable names with commas, e.g. game.exe, race.exe. Press Enter to save."),
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 5) };
            _mutedTexts.Add(gameHelp);
            gameFields.Children.Add(gameHelp);
            _extraGames = new TextBox { Padding = new Thickness(6, 4, 6, 4), TextWrapping = TextWrapping.Wrap };
            Action saveGames = delegate
            {
                string names = _extraGames.Text.Trim();
                if (_updatingUI || names == _ctrl.Settings.ExtraGames) return;
                _ctrl.Settings.ExtraGames = names;
                _ctrl.SaveSettings();
            };
            _extraGames.LostKeyboardFocus += delegate { saveGames(); };
            _extraGames.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Enter) { saveGames(); _extraGamesPanel.Focus(); e.Handled = true; }
            };
            gameFields.Children.Add(_extraGames);
            _extraGamesPanel.Content = gameFields;
            _extraGamesPanel.Expanded+=delegate{EnterGlass(gameFields,-10);};
            _extraGamesPanel.Collapsed+=delegate{EnterGlass(_extraGamesPanel,5);};
            rightStack.Children.Add(_extraGamesPanel);

            rightStack=_pages[1];
            _hugs=AddCheck(rightStack,L.T("Takip ederken ara sıra imlece sarıl","Occasionally hug the pointer"),delegate(bool v){_ctrl.Settings.Hugs=v;_ctrl.SaveSettings();});
            _chkFollow = AddCheck(rightStack, L.T("Fare imlecini takip et", "Follow the mouse pointer"), delegate(bool c)
            {
                _ctrl.Settings.FollowMouse = c;
                if (c) _ctrl.EnableAutoMode();
                _ctrl.SaveSettings();
                _ctrl.UpdateStatusLabel();
            });
            _chkAuto = AddCheck(rightStack, L.T("Otomatik otur, uyu ve arada oyna", "Sit, sleep and play automatically"), delegate(bool c)
            {
                _ctrl.Settings.AutoBehavior = c;
                _ctrl.SaveSettings();
            });
            _chkFreeRoam = AddCheck(rightStack, L.T("Şansa bağlı kendi başına gezin (10-20 sn)", "Randomly explore for 10–20 seconds"), delegate(bool c)
            {
                _ctrl.Settings.FreeRoam = c;
                _ctrl.SaveSettings();
            });
            _chkScrollRoll = AddCheck(rightStack, L.T("Yarasanın üstünde tekerlek çevirince takla at", "Scroll over the bat to flip"), delegate(bool c)
            {
                _ctrl.Settings.ScrollRoll = c;
                _ctrl.SaveSettings();
            });
            rightStack=_pages[0];
            _chkSleepFade = AddCheck(rightStack, L.T("Uyurken yarı şeffaf ol (%50)", "Half opacity while asleep (50%)"), delegate(bool c)
            {
                _ctrl.Settings.SleepFade = c;
                _ctrl.SaveSettings();
            });
            rightStack=_pages[1];
            _chkFlip = AddCheck(rightStack, L.T("Hareket yönüne göre sağa/sola dön", "Face the direction of motion"), delegate(bool c)
            {
                _ctrl.Settings.FlipDirection = c;
                _ctrl.SaveSettings();
            });
            rightStack=_pages[3];
            _chkTop = AddCheck(rightStack, L.T("Her zaman diğer pencerelerin üstünde", "Always on top"), delegate(bool c)
            {
                _ctrl.Settings.AlwaysOnTop = c;
                _ctrl.ApplySettingsToPet();
                _ctrl.SaveSettings();
            });
            _chkClickThrough = AddCheck(rightStack, L.T("Tıklama geçirgenliği (arkadaki uygulamalara tıkla)", "Click through to other windows"), delegate(bool c)
            {
                _ctrl.Settings.ClickThrough = c;
                _ctrl.ApplySettingsToPet();
                _ctrl.SaveSettings();
            });
            rightStack=_pages[0];
            _chkShadow = AddCheck(rightStack, L.T("Yarasaların gölgesini göster", "Show bat shadows"), delegate(bool c)
            {
                _ctrl.Settings.ShowShadow = c;
                _ctrl.ApplySettingsToPet();
                _ctrl.SaveSettings();
            });
            _nightToggle=AddCheck(rightStack,L.T("Uykuda ekran köşelerini karart", "Darken corners during sleep"),delegate(bool c){
                _darkSlider.IsEnabled=c; _ctrl.Settings.NightCorners=c; _ctrl.ApplySettingsToPet(); _ctrl.SaveSettings();
            });
            _darkSlider=AddSlider(rightStack,L.T("Köşe karanlığı", "Corner darkness"),0,100,1,out _darkLabel,delegate(double v){
                _ctrl.Settings.Darkness=(int)v; _darkLabel.Text="%"+(int)v;_ctrl.SaveSettings();
            });
            rightStack=_pages[3];
            _chkStartup = AddCheck(rightStack, L.T("Windows açılışında otomatik başlat", "Launch at Windows startup"), delegate(bool c)
            {
                _ctrl.Settings.RunAtStartup = c;
                _ctrl.SyncStartupRegistry(c, true);
                _ctrl.SaveSettings();
            });

            Button editOrder = MakePillButton(L.T("Sağ tık menüsünü düzenle", "Edit right-click menu"), delegate { EditMenuOrder(); }, new Thickness(14, 8, 14, 8));
            editOrder.HorizontalAlignment = HorizontalAlignment.Left;
            editOrder.Margin = new Thickness(0, 12, 0, 0);
            _staticButtons.Add(editOrder);
            rightStack.Children.Add(editOrder);

            Button btnReset=MakePillButton(L.T("Varsayılana dön", "Restore defaults"),delegate{RestorePreferences();},new Thickness(14,8,14,8));
            btnReset.HorizontalAlignment = HorizontalAlignment.Left;
            btnReset.Margin = new Thickness(0, 12, 0, 0);
            _staticButtons.Add(btnReset);
            rightStack.Children.Add(btnReset);

            var tools=new WrapPanel{Margin=new Thickness(0,16,0,0)};
            btnReload.Content=L.T("Animasyonları yenile", "Reload animations");btnFolder.Content=L.T("Klasörü aç", "Open folder");
            tools.Children.Add(btnReload);tools.Children.Add(btnFolder);rightStack.Children.Add(tools);
            LifePanel();sv.Content=pages;settingsDock.Children.Add(sv);
            _rightCard=Card(settingsDock,new Thickness(21,17,17,15));
            foreach(var cb in new[]{_demo,_weather}){
                cb.Template=GlassSelect;
                var style=new Style(typeof(ComboBoxItem));
                style.Setters.Add(new Setter(Control.ForegroundProperty,Brushes.White));
                style.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(8,5,8,5)));
                style.Setters.Add(new Setter(Control.TemplateProperty,GlassChoice));
                cb.ItemContainerStyle=style;
            }
            Grid.SetColumn(_rightCard, 2);
            main.Children.Add(_rightCard);
            if(!_ctrl.Settings.TourComplete)TourStep(_ctrl.Settings.TourIndex);

            Content = root;
        }

        private void RestorePreferences(){
            _ctrl.ResetSettings();
            _demo.SelectedIndex=0;
            _selectedClip="01_idle";_momentDemo=63;
            _ctrl.RestartPreview();
            SelectPage(_tour.Visibility==Visibility.Visible?_tourPages[_step]:0);
            RefreshUI();
        }
        public void EditMenuOrder()
        {
            Window dialog = new Window
            {
                Owner = this, Title = L.T("Sağ Tık Menüsünü Sırala", "Edit right-click menu"),
                Width = 440, Height = Math.Min(640, SystemParameters.WorkArea.Height - 30),
                MinWidth = 420, MinHeight = 320, Background = _bgPage,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false
            };
            DockPanel root = new DockPanel { Margin = new Thickness(18) };
            TextBlock title = new TextBlock
            {
                Text = L.T("Bir satır seç, taşı veya menüden kaldır.", "Select an item to move or remove it."),
                FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = _fgText,
                Margin = new Thickness(0, 0, 0, 12)
            };
            DockPanel.SetDock(title, Dock.Top);
            root.Children.Add(title);
            StackPanel actions = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
            DockPanel.SetDock(actions, Dock.Bottom);
            root.Children.Add(actions);
            ListBox list = new ListBox
            {
                Background = _bgCard, Foreground = _fgText, BorderThickness = new Thickness(0),
                Padding = new Thickness(6), FontSize = 13
            };
            root.Children.Add(list);
            dialog.Content = root;

            HashSet<string> hidden = new HashSet<string>();
            Button toggle = MakePillButton(L.T("Kaldır", "Remove"), delegate
            {
                ListBoxItem row = list.SelectedItem as ListBoxItem;
                if (row == null) return;
                string id = (string)row.Tag;
                if (!hidden.Remove(id)) hidden.Add(id);
                row.Opacity = hidden.Contains(id) ? 0.48 : 1;
                list.SelectedIndex = -1;
                list.SelectedItem = row;
            }, new Thickness(12, 8, 12, 8));
            list.SelectionChanged += delegate
            {
                ListBoxItem row = list.SelectedItem as ListBoxItem;
                toggle.Content = row != null && hidden.Contains((string)row.Tag) ? L.T("Ekle", "Add") : L.T("Kaldır", "Remove");
            };
            Action<bool> load = delegate(bool defaults)
            {
                hidden.Clear();
                list.Items.Clear();
                foreach (Control entry in _ctrl.PetMenuEntries(defaults))
                {
                    MenuItem command = entry as MenuItem;
                    if(defaults?Array.IndexOf(AppSettings.DefaultHidden,(string)entry.Tag)>=0:_ctrl.MenuHidden((string)entry.Tag)) hidden.Add((string)entry.Tag);
                    list.Items.Add(new ListBoxItem
                    {
                        Opacity = hidden.Contains((string)entry.Tag) ? 0.48 : 1,
                        Tag = entry.Tag, Padding = new Thickness(10, 4, 10, 4),
                        Content = command == null ? L.T("──────────  Ayırıcı  ──────────", "──────────  Divider  ──────────") : command.Header
                    });
                }
                list.SelectedIndex = 0;
                list.ScrollIntoView(list.SelectedItem);
            };
            Action<int> move = delegate(int step)
            {
                int target = list.SelectedIndex + step;
                if (list.SelectedIndex < 0 || target < 0 || target >= list.Items.Count) return;
                object item = list.SelectedItem;
                list.Items.RemoveAt(list.SelectedIndex);
                list.Items.Insert(target, item);
                list.SelectedIndex = target;
                list.ScrollIntoView(item);
            };
            Thickness pad = new Thickness(10, 8, 10, 8);
            StackPanel tools = new StackPanel { Orientation = Orientation.Horizontal };
            tools.Children.Add(toggle);
            tools.Children.Add(MakePillButton(L.T("↑ Yukarı", "↑ Up"), delegate { move(-1); }, pad));
            tools.Children.Add(MakePillButton(L.T("↓ Aşağı", "↓ Down"), delegate { move(1); }, pad));
            tools.Children.Add(MakePillButton(L.T("Varsayılan Sıra", "Default order"), delegate { load(true); }, pad));
            actions.Children.Add(tools);
            StackPanel confirm = new StackPanel
            {
                Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right
            };
            Button cancel = MakePillButton(L.T("İptal", "Cancel"), delegate { dialog.Close(); }, pad);
            cancel.IsCancel = true;
            confirm.Children.Add(cancel);
            Button save = MakePillButton(L.T("Kaydet", "Save"), delegate
            {
                List<string> order = new List<string>();
                foreach (ListBoxItem row in list.Items) order.Add((string)row.Tag);
                _ctrl.Settings.PetMenuOrder = order.ToArray();
                _ctrl.Settings.HiddenMenuItems = new List<string>(hidden).ToArray();
                _ctrl.SaveSettings();
                dialog.DialogResult = true;
            }, pad);
            SetPillActive(save, true);
            confirm.Children.Add(save);
            actions.Children.Add(confirm);
            load(false);
            dialog.ShowDialog();
        }


        private void ApplyTheme(bool dark)
        {
            if (dark)
            {
                _bgPage=BrushFromHex("#16171B");_bgCard=BrushFromHex("#23232B");
                _bgPill=BrushFromHex("#34343F");_bgAccent=BrushFromHex("#6955C4");
                _fgText=BrushFromHex("#F6F5FA");_fgMuted=BrushFromHex("#B6B5C7");_borderSoft=BrushFromHex("#393942");
            }else{
                _bgPage=BrushFromHex("#F3F3F7");_bgCard=BrushFromHex("#FFFFFF");
                _bgPill=BrushFromHex("#EDEDF4");_bgAccent=BrushFromHex("#6550BE");
                _fgText=BrushFromHex("#22212E");_fgMuted=BrushFromHex("#5D5B70");_borderSoft=BrushFromHex("#DDDDE8");
            }
            ApplyGlass(dark);
            _tour.Background=BrushFromHex(dark?"#272342":"#F0EDFF");
            _tour.BorderBrush=BrushFromHex(dark?"#A79CFF":"#8270C9");
            _stepTitle.Foreground=BrushFromHex(dark?"#FFDC88":"#51339F");
            _stepBody.Foreground=BrushFromHex(dark?"#FBFAFF":"#252044");
            SetPillActive(_next,true);
            SelectPage(_page);
            _divider.Background = _borderSoft;

            foreach (TextBlock t in _primaryTexts) t.Foreground = _fgText;
            foreach (TextBlock t in _mutedTexts) t.Foreground = _fgMuted;
            var accentText=dark?BrushFromHex("#BFB4FF"):_bgAccent;
            foreach(TextBlock t in _accentTexts)t.Foreground=accentText;
            foreach (CheckBox cb in _allChecks) cb.Foreground = _fgText;
            foreach (Button b in _staticButtons)
            {
                b.Background = _bgPill;
                b.Foreground = _fgText;
            }
            _btnTheme.Content = dark ? L.T("Açık Tema", "Light theme") : L.T("Koyu Tema", "Dark theme");
        }

        private Slider AddSlider(Panel parent, string label, double min, double max, double tick, out TextBlock valueLbl, Action<double> onChanged)
        {
            DockPanel row = new DockPanel();
            row.LastChildFill = false;
            row.Margin = new Thickness(0, 4, 0, 2);
            TextBlock t = new TextBlock();
            t.Text = label;
            t.FontSize = 12.5;
            t.FontWeight = FontWeights.SemiBold;
            t.Foreground = _fgText;
            _primaryTexts.Add(t);
            DockPanel.SetDock(t, Dock.Left);
            row.Children.Add(t);

            TextBlock val = new TextBlock();
            val.FontSize = 12;
            val.FontWeight = FontWeights.Bold;
            val.Foreground = _bgAccent;
            _accentTexts.Add(val);
            DockPanel.SetDock(val, Dock.Right);
            row.Children.Add(val);
            parent.Children.Add(row);

            Slider sl=new Slider{Template=_sliderTemplate,IsMoveToPointEnabled=true,Cursor=Cursors.Hand};
            System.Windows.Automation.AutomationProperties.SetName(sl,label);
            sl.Minimum = min; sl.Maximum = max;
            sl.TickFrequency = tick;
            sl.IsSnapToTickEnabled = true;
            sl.Margin = new Thickness(0, 0, 0, 8);
            sl.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e)
            {
                if (_updatingUI) return;
                onChanged(e.NewValue);
            };
            parent.Children.Add(sl);
            valueLbl = val;
            return sl;
        }

        private CheckBox AddCheck(Panel parent, string text, Action<bool> onChanged)
        {
            CheckBox cb = new CheckBox();
            cb.Content = text;
            cb.FontSize = 12.5;
            cb.Checked+=ShiftSwitch;cb.Unchecked+=ShiftSwitch;
            cb.Template=_switch;cb.Foreground=_fgText;
            cb.Margin = new Thickness(0, 4, 0, 5);
            cb.Cursor = Cursors.Hand;
            cb.Checked += delegate { if (!_updatingUI) onChanged(true); };
            cb.Unchecked += delegate { if (!_updatingUI) onChanged(false); };
            _allChecks.Add(cb);
            parent.Children.Add(cb);
            return cb;
        }

        public void SetPreviewFrame(SpriteFrame frame)
        {
            if(_lastModel!=Model){ _previewImg.Tag=null; _lastModel=Model; }
            frame.Draw(_previewImg,Model,_ctrl.Settings.Look(Model));
            _floorShadow.Visibility = PreviewOpen && PreviewId.EndsWith(PetController.HangingSleep)
                ? Visibility.Hidden : Visibility.Visible;
        }

        public void SetStatus(string text, bool isLocked)
        {
            _statusBadge.Text = text;
            _statusBadge.ToolTip = text;
            _statusPill.Background = isLocked ? _bgAccent : _bgPill;
            _statusBadge.Foreground = isLocked ? Brushes.White : _fgText;
        }


        public void HighlightActiveAnim()
        {
            RefreshTeam();
            ShowWings();
            for(int i=0;i<6;i++){
                SpriteFrame portrait=_ctrl.Portrait(i==1||i==5);
                if(portrait!=null)portrait.Draw(_icons[i],i,_ctrl.Settings.Look(i));
                _faces[i].Background=i==Model?_indicator.Background:Brushes.Transparent;
                _faces[i].Foreground=_fgText;
                _faces[i].BorderBrush=i==Model?_iconSelected:_iconEdge;
            }
            _heroName.Text=_names[Model]+(_ctrl.Settings.Personalities?"   ·   "+_traits[Model]:"");
            foreach(var kv in _animButtons)SetPillActive(kv.Value,kv.Key==_selectedClip);
        }

        public void RefreshUI()
        {
            _updatingUI = true;
            AppSettings s = _ctrl.Settings;
            ApplyTheme(s.DarkTheme);
            SyncAudio();
            AboutTheme();_nightToggle.IsChecked=s.NightCorners;
            _darkSlider.Value=s.Darkness;_darkLabel.Text="%"+s.Darkness;_darkSlider.IsEnabled=s.NightCorners;
            _rename.Background=_bgPill;_rename.Foreground=_fgText;_rename.CaretBrush=_fgText;
            _rename.BorderBrush=_borderSoft;
            _weather.SelectedIndex=s.Weather;
            RefreshRates();
            _love.IsChecked=s.Romance;_drama.IsChecked=s.Drama;_bumps.IsChecked=s.Collisions;
            _live.IsChecked=s.Living;_eco.IsChecked=s.Economy;_adaptive.IsChecked=s.Adaptive;_stars.IsChecked=s.TrailStars;
            _ride.IsChecked=s.Grab;_keys.IsChecked=s.Typing;_clockSky.IsChecked=s.DaySky;_rest.IsChecked=s.RestNotice;
            _social[0].IsChecked=s.Memory;
            for(int i=0;i<5;i++)_social[i+1].IsChecked=s.Extras[i];
            _personalities.IsChecked=s.Personalities;
            _wave.IsChecked=s.Wave;
            _chkPauseForGames.IsChecked = s.PauseForGames;
            _extraGamesPanel.IsEnabled = s.PauseForGames;
            _extraGamesPanel.Foreground = _fgText;
            _extraGames.Background = _bgPill;
            _extraGames.Foreground = _fgText;
            _extraGames.CaretBrush = _fgText;
            _extraGames.BorderBrush = _borderSoft;
            _extraGames.Text = s.ExtraGames ?? "";
            _hearts.IsChecked=s.Hearts;
            _naps.IsChecked=s.Naps;
            _corners.IsChecked=s.CornerLoops;
            _lineGame.IsChecked=s.FollowLine;
            _groupEnabled.IsChecked=s.ParkEnabled;
            _hugs.IsChecked=s.Hugs;_explore.IsChecked=s.Explore;
            _soloSlider.IsEnabled=s.Explore;_soloSlider.Value=WaitStep(s.SoloSeconds);
            _groupSlider.IsEnabled=s.ParkEnabled;
            _groupSlider.Value=WaitStep(s.ParkSeconds);
            UpdateWaitLabels();
            _catchUp.IsChecked=s.CatchUp;
            SetPillActive(_btnSticker, s.UseSticker);
            SetPillActive(_btnTrans, !s.UseSticker);
            _btnTogglePet.Content = s.PetVisible ? L.T("Yarasayı Gizle", "Hide bat") : L.T("Yarasayı Göster", "Show bat");
            SetPillActive(_btnTogglePet, !s.PetVisible);

            _slSize.Value = s.Size;
            _lblSize.Text = string.Format("{0:0} px", s.Size);
            _slAnimationSpeed.Value = s.AnimationSpeed;
            _lblAnimationSpeed.Text = "%" + s.AnimationSpeed;
            _slSpeed.Value = s.Speed;
            _lblSpeed.Text = string.Format("{0:0}", s.Speed);
            _slDist.Value = s.FollowDistance;
            _lblDist.Text = string.Format("{0:0} px", s.FollowDistance);
            _slOpacity.Value = s.Opacity;
            _lblOpacity.Text = string.Format("%{0:0}", s.Opacity);
            _slPlayRadius.Value = s.PlayRadius;
            _lblPlayRadius.Text = string.Format("{0:0} px", s.PlayRadius);

            _chkFollow.IsChecked = s.FollowMouse;
            _chkAuto.IsChecked = s.AutoBehavior;
            _chkFreeRoam.IsChecked = s.FreeRoam;
            _chkScrollRoll.IsChecked = s.ScrollRoll;
            _chkSleepFade.IsChecked = s.SleepFade;
            _chkFlip.IsChecked = s.FlipDirection;
            _chkTop.IsChecked = s.AlwaysOnTop;
            _chkClickThrough.IsChecked = s.ClickThrough;
            _meterCheck.IsChecked=s.ShowFps;_motion.IsChecked=s.PanelMotion;
            _chkShadow.IsChecked = s.ShowShadow;
            _chkStartup.IsChecked = s.RunAtStartup;

            FitLandscape();
            ShowWings();
            HighlightActiveAnim();
            _ctrl.UpdateStatusLabel();
            _updatingUI = false;
        }
    }
}

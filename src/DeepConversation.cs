// 深度沟通 · 初版（透明浮层风格）
// 热键 Pause：整屏截图 + 系统提示音；窗口常驻最上层，底板纯黑交给 TransparencyKey 抠掉，
// 只在桌面上留一条细边和一个「抓一张」按钮（m09524：去掉计数与文件名标签）。
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Media;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

static class Native
{
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("gdi32.dll")] public static extern int GetDeviceCaps(IntPtr hdc, int index);
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mod, uint vk);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] public static extern IntPtr GetLastError();
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }

    public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
    public const uint SWP_NOSIZE = 0x0001, SWP_NOMOVE = 0x0002, SWP_NOACTIVATE = 0x0010, SWP_SHOWWINDOW = 0x0040;
    [System.Runtime.InteropServices.DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
    public const int SW_HIDE = 0, SW_SHOWNA = 8;
    public const int WM_HOTKEY = 0x0312;
    public const uint VK_PAUSE = 0x13;
    public const int HOT_ID = 0x9101;

    // ==== 全局键盘钩子：RegisterHotKey 只给"按下"，拿不到"抬起" ====
    // 按住说话需要按下/抬起两个边沿，所以改成 WH_KEYBOARD_LL 低级钩子。
    public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll", SetLastError = true)]
    public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);
    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool UnhookWindowsHookEx(IntPtr hhk);
    [DllImport("user32.dll")]
    public static extern short GetAsyncKeyState(int vKey);
    [DllImport("user32.dll")]
    public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
    public static extern IntPtr GetModuleHandle(string lpModuleName);

    public const int WH_KEYBOARD_LL = 13;
    public const int WM_KEYDOWN_MSG = 0x0100;
    public const int WM_KEYUP_MSG = 0x0101;
    public const int WM_SYSKEYDOWN_MSG = 0x0104;
    public const int WM_SYSKEYUP_MSG = 0x0105;
    public const uint VK_SNAPSHOT = 0x2C;   // PrtSc：只截图，不碰录音


    // ==== 逐像素透明的分层窗口（m09665） ====
    // TransparencyKey 只能"一像素要么全透、要么全不透"，而且被抠掉的像素不接收鼠标，
    // 把按钮底色抠掉就等于把可点击区域挖空。改用 UpdateLayeredWindow：整块画到 32 位
    // 带 alpha 的位图上再推给系统，面板内部用 alpha=2 这种几乎看不见的底，既能透出桌面，
    // 又不会把整窗挖成空洞，按钮区间照旧可点。
    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize,
                                                  IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);
    [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
    [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr hdc);
    [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr hdc);
    [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr hdc, IntPtr hobj);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr hobj);

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT { public int x, y; }
    [StructLayout(LayoutKind.Sequential)]
    public struct SIZE { public int cx, cy; public SIZE(int w, int h) { cx = w; cy = h; } }
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct BLENDFUNCTION { public byte BlendOp; public byte BlendFlags; public byte SourceConstantAlpha; public byte AlphaFormat; }

    public const int ULW_ALPHA = 0x00000002;
    public const byte AC_SRC_ALPHA = 0x01;
    public const int WS_EX_LAYERED = 0x00080000;
    public const int ALPHA_FACE = 6;  // 按钮体内那层"几乎看不见"的底；太小会被当成 0 而穿透点击
    public const int ALPHA_TITLEBAR = 90;  // 顶部条半透明黑，约三成五，底下画面仍看得见
}

class DeepConversationForm : Form
{
    // 逻辑尺寸（会按 DPI 乘回去）
    const int W = 1200, H = 80;
    const int TitleH = 15, Pad = 5, Cut = 8;

    static readonly Color FaceA = Color.FromArgb(11, 28, 26);
    static readonly Color FaceB = Color.FromArgb(5, 15, 14);
    static readonly Color Edge = Color.FromArgb(94, 233, 201);
    static readonly Color TextC = Color.FromArgb(240, 249, 246);
    static readonly Color DimC = Color.FromArgb(118, 166, 158);

    readonly string root, logFile;
    string shotDir;                  // 截图保存目录（控制台改完会热重载）
    readonly string defDir;          // 默认截图目录，清空设置时回落到这里
    string lastShotCfg = null;       // 上一次生效的 shotDir 配置值，用来判断有没有真的改过
    readonly string dataDir;   // 程序自己所在的文件夹，客户端版不再依赖项目根
    readonly float dpi;
    Bitmap surface;                  // 分层窗口的离屏画布（32 位带 alpha）
    int lastTick = -9999;

    // m09559：RGB 渐变边框（色相缓慢转）+ 每次触发跑 1.1 秒彩灯
    double phase;                    // 色相推进量（度）
    int flashUntil = -1;
    Timer anim;

    // 按住 Pause：按下同时截图并让页面开始录音，抬起让页面停止录音并发送
    const int BridgePort = 49321;
    System.Threading.Thread keyThread;         // 轮询键状态的独立线程：不占 UI 线程（m28511）
    volatile bool keyStop;
    System.Threading.Thread bridgeThread;
    volatile int held;               // 1 = Pause 正按着
    volatile int seq;                // 每次按下/抬起自增，便于页面识别边沿
    volatile bool voiceHeld;         // 面板上显示「读取语音中……」
    string centerText;               // 居中显示的短提示（不滚动）
        volatile int lastHoldMs;
        string voiceMode = "hold";   // hold=按住说话；click=点一下开始、再点一下结束（m21423）    // 上一次按住时长（ms），页面据此决定发送还是丢弃（m21374）      // Pause 已按下、但还没到最短按住时长
    volatile bool shotKeyDown;       // PrtSc 是否还按着，用来挡长按重复
    bool pollVoice, pollShot, pollToggle;        // 上一轮轮询到的键状态，用来找边沿
    bool barHidden;                  // 字幕条是否被 Insert 收起来了
    int holdStartTick;
    int vkVoice = 0x13;              // 语音键，可在控制台改（config.json）
    int vkShot = 0x2C;               // 截图键，同上
    int vkToggle = 0x2D;             // 显示 / 隐藏字幕条，同上（Insert）
    string cfgFile;
    int scrollSpeed;        // 弹幕速度档位 -7~7，0 为默认（m17560）
    int uiW = W, uiH = H;   // 条的长宽（逻辑像素，乘 dpi 后生效）（m17623）
    float fontK = 1f;       // 字体放大倍数（m17718）
    bool blackText;         // 字体用黑色（默认白色）（m17864）
    static string fontName = "黑体";   // 正文字体：宋体 / 黑体（m17976）
    long cfgStamp = -1;
    int centerUntil = -1;
    int voiceReleaseUntil = -1;      // 松开后短暂显示「识别中……」（现在由页面推 /voice 决定，保留仅为兼容）
    volatile string voicePhase = "";  // 页面推来的语音阶段：recording / transcribing / 空
    volatile int shotSeq;    // 每截一张图加一（页面靠它判断有没有新图）
    string lang = "zh";   // 控制台选的界面语言，只影响条上显示的字
    static string curFamily = "宋体";   // 当前字族：按语言换，宋体里没有阿拉伯/泰/韩字形
    byte constAlpha = 255;   // 整条透明度（BLENDFUNCTION.SourceConstantAlpha），255=不透明
    volatile int bridgeHits;         // 桥被访问的次数，只用于本机测请求频率
    volatile string lastShotPath = "";   // 最近一张截图的完整路径，供 /shot/img 返回

    // 托盘图标（Windows 右下角通知区域）：左键单击 = 显示 / 隐藏字幕条（用户 m29510）
    NotifyIcon tray;
    Icon trayIcon;
    IntPtr trayIconHandle = IntPtr.Zero;

    static Color Hue(double h, int alpha)
    {
        h = ((h % 360) + 360) % 360;
        double c = 0.85 * 0.52;                       // s*l
        double x = c * (1 - Math.Abs((h / 60.0) % 2 - 1));
        double m = 0.52 - c;
        double r, g, b;
        if (h < 60) { r = c; g = x; b = 0; }
        else if (h < 120) { r = x; g = c; b = 0; }
        else if (h < 180) { r = 0; g = c; b = x; }
        else if (h < 240) { r = 0; g = x; b = c; }
        else if (h < 300) { r = x; g = 0; b = c; }
        else { r = c; g = 0; b = x; }
        return Color.FromArgb(alpha,
            (int)Math.Round((r + m) * 255), (int)Math.Round((g + m) * 255), (int)Math.Round((b + m) * 255));
    }

    static void EdgePoints(System.Collections.Generic.List<PointF> outp, float x, float y, float w, float h, float cut, float step)
    {
        PointF[] p = { new PointF(x + cut, y), new PointF(x + w, y), new PointF(x + w, y + h - cut),
                       new PointF(x + w - cut, y + h), new PointF(x, y + h), new PointF(x, y + cut) };
        for (int i = 0; i < p.Length; i++)
        {
            PointF a = p[i], b = p[(i + 1) % p.Length];
            float dx = b.X - a.X, dy = b.Y - a.Y;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            int n = Math.Max(1, (int)(len / step));
            for (int k = 0; k < n; k++)
            {
                float t = (float)k / n;
                outp.Add(new PointF(a.X + dx * t, a.Y + dy * t));
            }
        }
    }

    Rectangle btnRect, closeRect;
    int titleH;
    bool dragging;
    Point drag0, win0;
    Timer topTimer;

    Timer scroll;
    string marquee = "";
    float textShift;            // 文字垂直微调（物理像素，正=往下），由 偏移.txt 驱动；用户定稿 0
    string shiftFile;
    string posFile;          // 上次拖到的位置（x,y）
    long shiftStamp = -1;
    float marqueeX;
    float marqueeW;
    int marqueeLoops;   // 已循环遍数，满 3 遍恢复 LIVE
    string lastText = "";   // 上一条字幕，供鼠标点击重播
    bool thinking;      // 刚按过 LIVE、字幕还没回来，显示「分析中」
    int bridgeBeat;     // 桥最后一次被页面访问的时刻，用来判断页面还在不在
    int rollProbe;

    public DeepConversationForm()
    {
        dataDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
        root = dataDir;
        // 本插件的截图和日志都收在 深度沟通 文件夹里，不再散到项目根的 shots / logs
        // 截图存到「图片\深度沟通」，用户能在相册里直接找到（m16415）
        string pics = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        string logDir = Path.Combine(dataDir, "logs");
        Directory.CreateDirectory(logDir);
        logFile = Path.Combine(logDir, "deepconversation_" + DateTime.Now.ToString("yyyyMMdd") + ".log");

        // 滚动字幕的文件通道
        shiftFile = Path.Combine(dataDir, "偏移.txt");
        cfgFile = Path.Combine(dataDir, "config.json");
        LoadKeyConfig();
        // 英文版用英文文件名，中文版保持原样（用户要求两套互不干扰）
        bool enNames = (lang == "en");
        defDir = string.IsNullOrEmpty(pics)
            ? Path.Combine(root, enNames ? "Deep Conversation" : "深度沟通", "shots")
            : Path.Combine(pics, enNames ? "Deep Conversation" : "深度沟通");
        ApplyShotDir(false);
        if (enNames) shiftFile = Path.Combine(dataDir, "offset.txt");
        posFile = Path.Combine(dataDir, "Position 位置.txt");
        scroll = new Timer();
        scroll.Interval = 40;
        scroll.Tick += delegate { ScrollTick(); };
        scroll.Start();

        // 取系统 DPI（不用 CreateGraphics().DpiX：窗口句柄还没建时它偶尔返回 96，
        // 会导致整个面板按 1.0 缩放、凭空缩水一半，这是 22:35 那次点不中的真因）
        {
            IntPtr sdc = Native.GetDC(IntPtr.Zero);
            int sysDpi = Native.GetDeviceCaps(sdc, 88); // LOGPIXELSX
            Native.ReleaseDC(IntPtr.Zero, sdc);
            dpi = (sysDpi >= 96) ? sysDpi / 96f : 1f;
            if (dpi < 1f || dpi > 4f) dpi = 1f;
        }

        // WinForms 的 Form 自带一个默认图标（红黄蓝方块），不显式赋就会盖掉 exe 图标（m30196）
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        Text = "Deep Conversation 深度沟通";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = true;
        TopMost = true;
        // 不再用 TransparencyKey：它会把被抠掉的像素变成点击穿不过去的空洞（m09665）
        BackColor = Color.Black;
        TransparencyKey = Color.Empty;

        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
               | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

        ClientSize = new Size((int)(uiW * dpi), (int)(uiH * dpi));
        Location = new Point((int)(60 * dpi), (int)(120 * dpi));

        // 恢复上次拖到的位置（Position 位置.txt 里是 "x,y"，落在屏幕内才采用）
        try
        {
            if (File.Exists(posFile))
            {
                string[] xy = File.ReadAllText(posFile, Encoding.UTF8).Trim().Split(',');
                int px, py;
                if (xy.Length == 2 && int.TryParse(xy[0].Trim(), out px) && int.TryParse(xy[1].Trim(), out py))
                {
                    Rectangle vs = SystemInformation.VirtualScreen;
                    if (px > vs.Left - ClientSize.Width + 40 && px < vs.Right - 40
                        && py > vs.Top - 10 && py < vs.Bottom - 40)
                    {
                        // 只记下来，真正挪窗口放到 OnShown 用 Win32 做，避开 WinForms 的 DPI 换算
                        pendingX = px; pendingY = py;
                    }
                }
            }
        }
        catch { }

        surface = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);

        titleH = (int)(TitleH * dpi);
        int pad = (int)(Pad * dpi);
        closeRect = new Rectangle(ClientSize.Width - (int)(15 * dpi), (int)(2 * dpi), (int)(11 * dpi), (int)(11 * dpi));
        btnRect = new Rectangle(pad, titleH + (int)(3 * dpi), ClientSize.Width - pad * 2, ClientSize.Height - titleH - (int)(3 * dpi) - pad);

        // 用窗口区域把「标题条 + 按钮整块」框成可点区：这样按钮内部即便像素几乎全透，
        // 点击也不会穿到后面的窗口去（分层窗口是按 alpha 判点击的，只靠 alpha 会漏）
        using (GraphicsPath bp = Chamfer(btnRect.X, btnRect.Y, btnRect.Width, btnRect.Height, (float)(Cut * dpi)))
        {
            Region rg = new Region(new Rectangle(0, 0, ClientSize.Width, titleH));
            rg.Union(bp);
            Region = rg;
        }

        topTimer = new Timer();
        topTimer.Interval = 600;
        topTimer.Tick += delegate { KeepOnTop(); SavePos(); };
        topTimer.Start();

        // 边框色相缓慢旋转；有彩灯时每帧重绘
        anim = new Timer();
        anim.Interval = 70;
        anim.Tick += delegate
        {
            phase += thinking ? 12.0 : 3.0;   // 待命慢、分析中快（用户 m11757）
            if (phase > 1e6) phase = 0;
            Render();                       // 分层窗口靠主动推，不等 WM_PAINT
        };
        anim.Start();

        InitTray();

        Log("启动 OK  dpi=" + dpi.ToString("0.##") + "  client=" + ClientSize.Width + "x" + ClientSize.Height + "  root=" + root);
    }

    int MarqueeTargetLoops()
    {
        // 新字幕一律只滚一遍（用户 m21190）
        return 1;
    }

    void KeepOnTop()
    {
        if (!IsHandleCreated) return;
        // 收起状态下不能再带 SWP_SHOWWINDOW 来一次，否则会把它又显示出来
        if (barHidden) return;
        Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0,
            Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
    }

    // Insert：把整条收起来 / 再放出来。隐藏用 SW_HIDE（不占点击），
    // 显示用 SW_SHOWNA（不抢焦点）再查一次置顶，避免被别的窗口压下去。
    void ToggleBar()
    {
        if (!IsHandleCreated) return;
        barHidden = !barHidden;
        if (barHidden)
        {
            Native.ShowWindow(Handle, Native.SW_HIDE);
            Log("[ui  ] Insert -> 隐藏字幕条");
        }
        else
        {
            Native.ShowWindow(Handle, Native.SW_SHOWNA);
            KeepOnTop();
            Log("[ui  ] Insert -> 显示字幕条");
        }
    }

    // 右下角托盘图标：左键单击 = 显示 / 隐藏字幕条，右键出菜单（用户 m29510）
    void InitTray()
    {
        try
        {
            // 托盘用 exe 自带的图标（就是安装包里那个渐变气泡），保证三处完全一致
        trayIcon = LoadTrayIcon();
            tray = new NotifyIcon();
            tray.Icon = trayIcon;
            tray.Text = "Deep Conversation 深度沟通";
            tray.Visible = true;

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.ShowImageMargin = false;
            ToolStripMenuItem miConsole = new ToolStripMenuItem("Open Console 打开控制台");
            miConsole.Click += delegate { OpenConsole(); };
            ToolStripMenuItem miExit = new ToolStripMenuItem("Exit 退出");
            miExit.Click += delegate { Close(); };
            menu.Items.Add(miConsole);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(miExit);
            tray.ContextMenuStrip = menu;

            tray.MouseClick += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) ToggleBar();
            };
            Log("[ui  ] 托盘图标已创建");
        }
        catch (Exception ex) { Log("[ui  ] 托盘图标创建失败：" + ex.Message); }
    }

    Icon LoadTrayIcon()
    {
        // 托盘用专门的放大版（内嵌 tray.ico，内容比 exe 图标大约 20%）
        try
        {
            using (Stream s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("tray.ico"))
            {
                if (s != null)
                {
                    using (Icon tmp = new Icon(s))
                    {
                        return new Icon(tmp, SystemInformation.SmallIconSize);
                    }
                }
            }
        }
        catch { }
        try
        {
            Icon ic = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if (ic != null) return ic;
        }
        catch { }
        return MakeTrayIcon();   // 兜底：画一个纯代码的版本，保证托盘点得开
    }
    Icon MakeTrayIcon()
    {
        Bitmap b = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            Color body = Color.FromArgb(38, 41, 47);
            using (GraphicsPath bp = RoundRect(new Rectangle(2, 3, 28, 22), 9))
            {
                using (SolidBrush bb = new SolidBrush(body)) g.FillPath(bb, bp);
                using (Pen rim = new Pen(Color.White, 2f)) g.DrawPath(rim, bp);
            }
            Point[] tail = new Point[] { new Point(8, 23), new Point(16, 23), new Point(9, 31) };
            using (SolidBrush bb = new SolidBrush(body)) g.FillPolygon(bb, tail);
            using (Pen rim = new Pen(Color.White, 2f))
            {
                g.DrawLine(rim, 8, 23, 9, 31);
                g.DrawLine(rim, 9, 31, 16, 23);
            }
            using (SolidBrush ink = new SolidBrush(Color.White))
            {
                g.FillRectangle(ink, 9, 9, 4, 9);
                g.FillRectangle(ink, 14, 6, 4, 15);
                g.FillRectangle(ink, 19, 9, 4, 9);
            }
        }
        trayIconHandle = b.GetHicon();
        return Icon.FromHandle(trayIconHandle);
    }
    static GraphicsPath RoundRect(Rectangle r, int rad)
    {
        GraphicsPath p = new GraphicsPath();
        int d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    void OpenConsole()
    {
        try
        {
            // 先按两个已知名字找，再退回“目录里认名字里带 控制台/Console 的 exe”，
            // 这样用户给 exe 改名（例如加中英双语前缀）也不会失效。
            string[] names = { "深度沟通控制台.exe", "Deep Conversation Console.exe" };
            foreach (string n in names)
            {
                string p = Path.Combine(dataDir, n);
                if (File.Exists(p)) { Process.Start(new ProcessStartInfo(p) { WorkingDirectory = dataDir }); return; }
            }
            foreach (string p in Directory.GetFiles(dataDir, "*.exe"))
            {
                string fn = Path.GetFileName(p);
                if (fn.IndexOf("控制台", StringComparison.Ordinal) >= 0 ||
                    fn.IndexOf("Console", StringComparison.OrdinalIgnoreCase) >= 0)
                { Process.Start(new ProcessStartInfo(p) { WorkingDirectory = dataDir }); return; }
            }
            Log("[ui  ] 找不到控制台 exe");
        }
        catch (Exception ex) { Log("[ui  ] 打开控制台失败：" + ex.Message); }
    }

    void DisposeTray()
    {
        try
        {
            if (tray != null) { tray.Visible = false; tray.Dispose(); tray = null; }
            if (trayIcon != null) { trayIcon.Dispose(); trayIcon = null; }
            if (trayIconHandle != IntPtr.Zero) { Native.DestroyIcon(trayIconHandle); trayIconHandle = IntPtr.Zero; }
        }
        catch { }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        uiCtx = System.Threading.SynchronizationContext.Current;
        InitShutter();
        // 用轮询读键状态，不用 WH_KEYBOARD_LL 钩子。
        // 原因：Easy Anti-Cheat 这类反作弊会在内核拦非管理员的全局键盘钩子，
        // 钩子在桌面能用、进了游戏就收不到键（用户 m19320 实测）。
        // GetAsyncKeyState 只读键状态，不挂钩子，绕得开。
        // 用独立线程轮询，不用 WinForms Timer。
        // 原因：WM_TIMER 是低优先级消息，弹幕滚动时每 40ms 就要重绘一次整条，
        // 消息队列一直不空，定时器被饿死——滚的时候按 PrtSc 就没反应（用户 m28511 实测）。
        keyStop = false;
        keyThread = new System.Threading.Thread(KeyThreadLoop);
        keyThread.IsBackground = true;
        keyThread.Start();
        Log("[hot ] 开始轮询按键：" + KeyName(vkVoice) + " 按住说话，" + KeyName(vkShot) + " 截图");
        StartBridge();
        KeepOnTop();
        System.Threading.ThreadPool.QueueUserWorkItem(delegate { EnsurePluginLinked(); });   // 后台跑，别卡住首帧（m18932）
    }

    // 解压即用：每次启动都看一眼 DSH 那边有没有登记我们，没有就当场接上（用户 m18619/m18629）
    // 单包设计（m32030）：中英双语共存于同一份插件、同一个包名，不再按语种分 -ch / -en
    const string PkgName = "@local/deep-conversation";

    // 插件真身就在本文件夹的 plugin\ 里，DSH 那边只是一条链接，没有第二份副本
    // 结果复核：profile 里的依赖指向本目录的 plugin，且 node_modules 链接真的存在
    bool PluginLinkOk()
    {
        try
        {
            string profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                                          @".dsh\profiles\desktop");
            string pkg = Path.Combine(profile, "package.json");
            if (!File.Exists(pkg)) return false;
            string json = File.ReadAllText(pkg, Encoding.UTF8);
            Match m = Regex.Match(json, "\"" + PkgName + "\"\\s*:\\s*\"([^\"]+)\"");
            if (!m.Success) return false;
            string want = ("link:" + Path.Combine(dataDir, "plugin")).Replace('\\', '/');
            if (!string.Equals(m.Groups[1].Value.Replace('\\', '/'), want, StringComparison.OrdinalIgnoreCase)) return false;
            return Directory.Exists(Path.Combine(profile, @"node_modules\@local", PkgName.Substring("@local/".Length)));
        }
        catch { return false; }
    }
    void EnsurePluginLinked()
    {
        try
        {
            string ps1 = Path.Combine(dataDir, "install.ps1");
            if (!File.Exists(ps1)) return;                       // 只拿 exe 的人，跳过
            var psi = new ProcessStartInfo("powershell.exe",
                "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + ps1 + "\" -Quiet");
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            using (Process pr = Process.Start(psi))
            {
                string outp = pr.StandardOutput.ReadToEnd();
                string err = pr.StandardError.ReadToEnd();
                pr.WaitForExit(8000);
                // 不信脚本自己的 stdout，直接用结果复核：登记指向本目录 + 链接真的在（m18932 自测发现）
                bool ok = PluginLinkOk();
                bool changed = outp != null && outp.IndexOf("CHANGED", StringComparison.Ordinal) >= 0;
                if (ok && changed)
                {
                    Log("[link] 已把插件接进 DSH，等它重启后生效");
                    Say("已接入 DSH，重启 DSH 后生效", true, 4000);
                }
                else if (ok)
                {
                    Log("[link] DSH 那边已经接好了");
                }
                else
                {
                    string tail = ((outp ?? "") + " | " + (err ?? "")).Trim();
                    if (tail.Length > 300) tail = tail.Substring(tail.Length - 300);
                    Log("[link] 接入失败：登记或链接不对。脚本输出尾：" + tail.Replace("\r", " ").Replace("\n", " "));
                    Say("插件没接上，跑一次诊断.bat", true, 6000);
                }
            }
        }
        catch (Exception ex)
        {
            Log("[link] 自检失败 " + ex.GetType().Name + ": " + ex.Message);
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        keyStop = true;
        DisposeTray();
        base.OnFormClosing(e);
    }

    // 按键配置：控制台写 config.json，这里启动读一次，之后每半秒看一眼有没有改
    // 配置里的长宽变了就实时改窗口大小（m17623）
    void ApplySize()
    {
        try
        {
            Size want = new Size((int)(uiW * dpi), (int)(uiH * dpi));
            if (ClientSize == want) return;
            ClientSize = want;
            if (surface != null) surface.Dispose();
            surface = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);
            int pad2 = (int)(Pad * dpi);
            closeRect = new Rectangle(ClientSize.Width - (int)(15 * dpi), (int)(2 * dpi), (int)(11 * dpi), (int)(11 * dpi));
            btnRect = new Rectangle(pad2, titleH + (int)(3 * dpi), ClientSize.Width - pad2 * 2, ClientSize.Height - titleH - (int)(3 * dpi) - pad2);
            // 可点区域必须跟着重建，否则旧 Region 会把新窗口裁掉（m17662）
            using (GraphicsPath bp2 = Chamfer(btnRect.X, btnRect.Y, btnRect.Width, btnRect.Height, (float)(Cut * dpi)))
            {
                Region rg2 = new Region(new Rectangle(0, 0, ClientSize.Width, titleH));
                rg2.Union(bp2);
                Region = rg2;
            }
            Log("[cfg ] 尺寸改为 " + uiW + "x" + uiH);
            Render();
        }
        catch (Exception ex) { Log("[cfg ] 改尺寸失败 " + ex.Message); }
    }

    // 读 config.json 的 shotDir 并切过去；doLog=true 时写日志（控制台保存后热重载用）
    void ApplyShotDir(bool doLog)
    {
        string want = "";
        try
        {
            if (cfgFile != null && File.Exists(cfgFile))
                want = ReadJsonText(File.ReadAllText(cfgFile, Encoding.UTF8), "shotDir").Trim().Replace("\\\\", "\\");
        }
        catch { want = ""; }
        if (want == lastShotCfg) return;
        lastShotCfg = want;
        string target = defDir;
        if (want.Length > 0)
        {
            try
            {
                Directory.CreateDirectory(want);
                target = want;
            }
            catch { target = defDir; }
        }
        try { Directory.CreateDirectory(target); } catch { }
        shotDir = target;
        if (doLog) Log("[cfg ] 截图目录 -> " + shotDir);
    }

    void LoadKeyConfig()
    {
        try
        {
            if (cfgFile == null || !File.Exists(cfgFile)) return;
            cfgStamp = File.GetLastWriteTimeUtc(cfgFile).Ticks;
            string s = File.ReadAllText(cfgFile, Encoding.UTF8).Trim();
            // 文件正在被写入时只读到半截，别拿它改尺寸（m17662）
            if (s.Length < 8 || !s.EndsWith("}")) return;
            vkShot = ReadJsonInt(s, "shot", vkShot);
            vkVoice = ReadJsonInt(s, "voice", vkVoice);
            vkToggle = ReadJsonInt(s, "toggle", vkToggle);
            scrollSpeed = ReadJsonInt(s, "speed", 0);
            fontName = ReadJsonText(s, "face").IndexOf("song", StringComparison.OrdinalIgnoreCase) >= 0 ? "宋体" : "黑体";   // 默认黑体（m18100）
            blackText = ReadJsonText(s, "color").IndexOf("black", StringComparison.OrdinalIgnoreCase) >= 0;
            voiceMode = ReadJsonText(s, "voiceMode").IndexOf("click", StringComparison.OrdinalIgnoreCase) >= 0 ? "click" : "hold";
            int fk = ReadJsonInt(s, "font", 100);
            if (fk >= 50 && fk <= 1000) fontK = fk / 100f;
            Log("[cfg ] 字体=" + (int)(fontK * 100) + "% 颜色=" + (blackText ? "黑" : "白") + " 字形=" + fontName);
            string lc = ReadJsonText(s, "lang").Trim();
            lang = Array.IndexOf(BarCodes, lc) >= 0 ? lc : DetectLang();
            curFamily = FamilyForLang();
            int av = ReadJsonInt(s, "alpha", 100);   // 整条透明度 0~100
            if (av < 0) av = 0;
            if (av > 100) av = 100;
            constAlpha = (byte)Math.Round(av * 2.55);
            int w = ReadJsonInt(s, "w", uiW);
            int h = ReadJsonInt(s, "h", uiH);
            if (w >= 400 && w <= 3000) uiW = w;
            if (h >= 40 && h <= 800) uiH = h;
            if (scrollSpeed < -7) scrollSpeed = -7;
            if (scrollSpeed > 7) scrollSpeed = 7;
            Log("[cfg ] 按键：截图=" + KeyName(vkShot) + " 语音=" + KeyName(vkVoice) + " 速度=" + scrollSpeed + " 尺寸=" + uiW + "x" + uiH + " 透明度=" + ((int)Math.Round(constAlpha / 2.55)) + "%");
        }
        catch (Exception ex) { Log("[cfg ] 读取失败 " + ex.Message); }
    }

    static string ReadJsonText(string json, string key)
    {
        string pat = "\"" + key + "\":";
        int i = json.IndexOf(pat, StringComparison.Ordinal);
        if (i < 0) return "";
        i += pat.Length;
        while (i < json.Length && (json[i] == ' ' || json[i] == '\t')) i++;
        if (i >= json.Length || json[i] != '"') return "";
        int j = json.IndexOf('"', i + 1);
        return j > i ? json.Substring(i + 1, j - i - 1) : "";
    }

    static int ReadJsonInt(string json, string key, int fallback)
    {
        int i = json.IndexOf("\"" + key + "\"");
        if (i < 0) return fallback;
        int c = json.IndexOf(':', i);
        if (c < 0) return fallback;
        int j = c + 1;
        while (j < json.Length && (json[j] == ' ' || json[j] == '\t')) j++;
        int start = j;
        if (j < json.Length && json[j] == '-') j++;
        while (j < json.Length && char.IsDigit(json[j])) j++;
        if (j == start) return fallback;
        return int.Parse(json.Substring(start, j - start));
    }

    static string KeyName(int vk)
    {
        if (vk == 0x2C) return "PrtSc";
        if (vk == 0x13) return "Pause";
        if (vk >= 0x70 && vk <= 0x87) return "F" + (vk - 0x6F);
        if (vk >= 0x41 && vk <= 0x5A) return ((char)vk).ToString();
        if (vk >= 0x30 && vk <= 0x39) return ((char)vk).ToString();
        try { return ((Keys)vk).ToString(); } catch { return "0x" + vk.ToString("X2"); }
    }

    void ReleaseVoice()
    {
        held = 0;
        seq++;
        voiceHeld = false;
        voiceReleaseUntil = Environment.TickCount + 8000;
        Log("[hot ] Pause 抬起 -> 停止录音并发送");
    }

    // 每 20ms 读一次两个键的物理状态，只在边沿上做事。
    // 反作弊拦的是钩子，读键状态绕得开（用户 m19320）
    void KeyThreadLoop()
    {
        while (!keyStop)
        {
            PollKeys();
            System.Threading.Thread.Sleep(15);
        }
    }

    // 轮询线程只做「读键 + 判边沿」，真正的动作一律丢回 UI 线程执行，
    // 因为截图、渲染、动画都动 UI 对象
    void Post(Action a)
    {
        try
        {
            if (IsDisposed || !IsHandleCreated) return;
            BeginInvoke(a);
        }
        catch (Exception ex) { Log("[hot ] 派发失败 " + ex.GetType().Name + ": " + ex.Message); }
    }

    internal static string DetectLang()
    {
        try
        {
            System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.CurrentUICulture;
            string n = ci.Name;
            if (n.StartsWith("zh-TW") || n.StartsWith("zh-HK") || n.StartsWith("zh-MO")) return "zhTW";
            string two = ci.TwoLetterISOLanguageName;
            string[] ok = { "zh", "en", "ja", "ko", "fr", "de", "ru", "es", "it", "pt", "pl", "ar", "th", "vi" };
            return Array.IndexOf(ok, two) >= 0 ? two : "en";
        }
        catch { return "en"; }
    }
    void PollKeys()
    {
        try
        {
            bool vDown = (Native.GetAsyncKeyState(vkVoice) & 0x8000) != 0;
            bool sDown = (Native.GetAsyncKeyState(vkShot) & 0x8000) != 0;
            bool tDown = (Native.GetAsyncKeyState(vkToggle) & 0x8000) != 0;

            if (tDown != pollToggle)
            {
                pollToggle = tDown;
                if (tDown) Post(delegate { ToggleBar(); });
            }

            if (vDown != pollVoice)
            {
                pollVoice = vDown;
                if (vDown) Post(delegate { OnVoiceDown(); }); else Post(delegate { OnVoiceUp(); });
            }
            if (sDown != pollShot)
            {
                pollShot = sDown;
                if (sDown) Post(delegate { OnShotDown(); }); else shotKeyDown = false;   // 抬起要清掉，否则只响第一次
            }
        }
        catch (Exception ex)
        {
            Log("[hot ] 轮询异常 " + ex.Message);
        }
    }

    void OnVoiceDown()
    {
        if (voiceMode == "click")
        {
            if (held != 0)
            {
                lastHoldMs = Environment.TickCount - holdStartTick;
                ReleaseVoice();
                Log("[hot ] 点击模式：结束录音（" + lastHoldMs + "ms）");
                return;
            }
            held = 1; seq++; voiceHeld = true; voiceReleaseUntil = -1;
            holdStartTick = Environment.TickCount;
            Log("[hot ] 点击模式：开始录音");
            return;
        }
        if (held != 0) return;
        // 零延迟：按下就通知页面开始录音（m21374），误碰由页面在抬起时按 holdMs 丢弃
        held = 1;
        seq++;
        voiceHeld = true;
        voiceReleaseUntil = -1;
        holdStartTick = Environment.TickCount;
        Log("[hot ] Pause 按下 -> 开始录音（零延迟）");
    }

    void OnVoiceUp()
    {
        if (voiceMode == "click") return;
        if (held == 0) return;
        lastHoldMs = Environment.TickCount - holdStartTick;
        ReleaseVoice();
        Log("[hot ] Pause 抬起，录音 " + lastHoldMs + "ms");
    }

    void OnShotDown()
    {
        if (shotKeyDown) return;
        shotKeyDown = true;
        Log("[hot ] PrtSc 按下 -> 截图");
        Shoot("prtsc");
    }

    // 极简 HTTP 桥：页面轮询 /hold 拿 held 状态（TcpListener，免去 HttpListener 的 URL ACL）
    void StartBridge()
    {
        if (bridgeThread != null) return;
        bridgeThread = new System.Threading.Thread(BridgeLoop);
        bridgeThread.IsBackground = true;
        bridgeThread.Start();
    }

    void BridgeLoop()
    {
        try
        {
            var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, BridgePort);
            listener.Start();
            Log("[bridge] 监听 127.0.0.1:" + BridgePort);
            while (true)
            {
                using (var client = listener.AcceptTcpClient())
                using (var stream = client.GetStream())
                {
                    // 头可能被 TCP 拆包，也可能有浏览器预连接只连着不说话；
                    // 读到空行就停并设超时，避免一个空连接把整条桥卡死（m18373 审查）
                    var buffer = new byte[65536];   // 整段回复动辄几千字，4K 头会被截断
                    client.ReceiveTimeout = 1500;
                    client.SendTimeout = 1500;
                    int n = 0;
                    try
                    {
                        while (n < buffer.Length - 1)
                        {
                            int r = stream.Read(buffer, n, buffer.Length - n);
                            if (r <= 0) break;
                            n += r;
                            if (Encoding.ASCII.GetString(buffer, 0, n).IndexOf("\r\n\r\n", StringComparison.Ordinal) >= 0) break;
                        }
                    }
                    catch { }
                    if (n <= 0) continue;
                    string req = Encoding.ASCII.GetString(buffer, 0, n);
                    bridgeBeat = Environment.TickCount;
                    bridgeHits++;   // 只用来数请求频率（本机验 Worker 是否被节流），不参与任何判定
                    // /shot/img 直接把最近一张截图当 PNG 返回，页面插件取走去贴进输入框
                    if (req.StartsWith("GET /shot/img", StringComparison.Ordinal))
                    {
                        byte[] png = null;
                        string p = lastShotPath;
                        try { if (!string.IsNullOrEmpty(p) && File.Exists(p)) png = File.ReadAllBytes(p); } catch { }
                        if (png == null)
                        {
                            string nb = "no shot";
                            byte[] nh = Encoding.ASCII.GetBytes("HTTP/1.1 404 Not Found\r\nContent-Type: text/plain\r\nAccess-Control-Allow-Origin: *\r\nContent-Length: 7\r\nConnection: close\r\n\r\n" + nb);
                            try { stream.Write(nh, 0, nh.Length); stream.Flush(); } catch { }
                            continue;
                        }
                        string hh = "HTTP/1.1 200 OK\r\n"
                                  + "Content-Type: image/png\r\n"
                                  + "Access-Control-Allow-Origin: *\r\n"
                                  + "Cache-Control: no-store\r\n"
                                  + "Content-Length: " + png.Length + "\r\n"
                                  + "Connection: close\r\n\r\n";
                        byte[] header = Encoding.ASCII.GetBytes(hh);
                        try { stream.Write(header, 0, header.Length); stream.Write(png, 0, png.Length); stream.Flush(); } catch { }
                        continue;
                    }
                    // /voice?p=recording|transcribing 由页面推来，面板据此显示语音阶段（m17453）
                    if (req.StartsWith("GET /voice", StringComparison.Ordinal))
                    {
                        int pi = req.IndexOf("p=", StringComparison.Ordinal);
                        string pv = "";
                        if (pi > 0)
                        {
                            int pe = req.IndexOf(' ', pi);
                            if (pe < 0) pe = req.IndexOf('\r', pi);
                            if (pe < 0) pe = req.Length;
                            pv = req.Substring(pi + 2, pe - (pi + 2));
                        }
                        SetVoicePhase(pv);
                    }
                    // /busy?v=1|0 由页面按「DSH 是否在思考」推送，面板据此显示「分析中」（m17391）
                    if (req.StartsWith("GET /busy", StringComparison.Ordinal))
                    {
                        bool busy = req.IndexOf("v=1", StringComparison.Ordinal) > 0;
                        SetBusy(busy);
                    }
                    // /dbg?t=... 只记日志，用于诊断页面侧问题（m21302）
                    if (req.StartsWith("GET /dbg", StringComparison.Ordinal))
                    {
                        string d = "";
                        int qd = req.IndexOf("t=", StringComparison.Ordinal);
                        if (qd > 0)
                        {
                            int endd = req.IndexOf(' ', qd);
                            if (endd < 0) endd = req.IndexOf('\r', qd);
                            if (endd < 0) endd = req.Length;
                            try { d = Uri.UnescapeDataString(req.Substring(qd + 2, endd - (qd + 2))); } catch { d = "(decode fail)"; }
                        }
                        if (d.Length > 300) d = d.Substring(0, 300);
                        Log("[dbg ] " + d);
                    }                    // /say?t=... 让页面把一句话塞进滚动条（例如「未识别到语音」）
                    if (req.StartsWith("GET /say", StringComparison.Ordinal))
                    {
                        string t = "";
                        int q = req.IndexOf("t=", StringComparison.Ordinal);
                        if (q > 0)
                        {
                            int end = req.IndexOf(' ', q);
                            if (end < 0) end = req.IndexOf('\r', q);
                            if (end < 0) end = req.Length;
                            int amp = req.IndexOf('&', q);      // 别把后面的 &c=1 当成文字
                            if (amp > 0 && amp < end) end = amp;
                            try { t = Uri.UnescapeDataString(req.Substring(q + 2, end - (q + 2))); }
                            catch (Exception uex) { Log("[say ] 解码失败（URL 可能被截断）：" + uex.Message); t = ""; }
            if (t.Length > 5000) t = t.Substring(0, 5000) + "…";   // 字幕上限 5000 字（用户 m19574）
                        }
                        bool centered = req.IndexOf("c=1", StringComparison.Ordinal) > 0;
                        Say(t, centered);
                    }
                    string body = "{\"held\":" + held + ",\"seq\":" + seq + ",\"lang\":\"" + lang + "\",\"shot\":" + shotSeq + ",\"hits\":" + bridgeHits + ",\"holdMs\":" + lastHoldMs + ",\"name\":" + (string.IsNullOrEmpty(lastShotPath) ? "\"\"" : "\"" + Path.GetFileName(lastShotPath).Replace("\\", "\\\\") + "\"") + "}";
                    string head = "HTTP/1.1 200 OK\r\n"
                                + "Content-Type: application/json; charset=utf-8\r\n"
                                + "Access-Control-Allow-Origin: *\r\n"
                                + "Cache-Control: no-store\r\n"
                                + "Content-Length: " + Encoding.UTF8.GetByteCount(body) + "\r\n"
                                + "Connection: close\r\n\r\n";
                    byte[] payload = Encoding.UTF8.GetBytes(head + body);
                    try { stream.Write(payload, 0, payload.Length); stream.Flush(); } catch { }
                }
            }
        }
        catch (Exception ex)
        {
            Log("[bridge] 停止：" + ex.Message);
        }
    }

    // 页面告诉我们语音到哪一步了：录音中 / 转写中 / 结束（m17453）
    void SetVoicePhase(string phase)
    {
        try
        {
            BeginInvoke((Action)delegate
            {
                if (voicePhase == phase) return;
                voicePhase = phase;
                Render();
            });
        }
        catch { }
    }

    // 页面告诉我们 DSH 现在是不是在思考；思考中就显示「分析中」，结束就回待命（m17391）
    void SetBusy(bool busy)
    {
        try
        {
            BeginInvoke((Action)delegate
            {
                // 「分析中」一旦亮起就一直等，直到答案真的到达（Say 里清掉），
                // 不再跟着 busy=0 立刻熄灭——DSH 生成过程中会短暂空档，跟着它走会闪回「待命中」（用户 m18742）
                if (!busy) return;
                if (thinking) return;
                thinking = true;
                
                Log("[busy] DSH 开始思考");
                Render();
            });
        }
        catch { }
    }

    // 外部（页面）通过 /say?t=... 直接塞一句话进滚动条；带 c=1 则居中显示 3 秒
    void Say(string s, bool center = false, int ms = 3000)
    {
        if (string.IsNullOrWhiteSpace(s)) return;
        try
        {
            BeginInvoke((Action)delegate
            {
                string text = s.Replace("\r", " ").Replace("\n", " ").Trim();
                voicePhase = "";              // 有结果了，语音阶段收尾（m17453）
                if (text.Length == 0) return;
                if (center)
                {
                    centerText = text;
                    centerUntil = Environment.TickCount + ms;
                    voiceReleaseUntil = -1;      // 已经知道结果了，别再显示「识别中」（m15945）
                    // 居中提示不取消正在滚的字幕：提示消失后字幕接着滚（用户 m19434）
                    // 居中提示不打断「分析中」：截图提示可能在生成过程中出现（用户 m18742）
                    Log("[say ] 居中提示 " + text);
                    Render();
                    return;
                }
                thinking = false;            // 回复到了，退出「分析中」（m17316）
                marquee = text;
                lastText = text;             // 记下上一条，供鼠标点击重播（m21117）
                float sc0 = 2f * dpi;
                using (Bitmap tmp = new Bitmap(1, 1))
                using (Graphics gg = Graphics.FromImage(tmp))
                using (Font bf = new Font(fontName, 8f, FontStyle.Bold, GraphicsUnit.Point))
                    marqueeW = (float)Math.Ceiling(gg.MeasureString(marquee, bf).Width) * sc0 * fontK;
                marqueeX = ClientSize.Width;
                marqueeLoops = 0;
                thinking = false;
                Log("[say ] 新字幕 " + marquee.Length + " 字 " + (marquee.Length > 40 ? marquee.Substring(0, 40) + "…" : marquee));
                Render();
            });
        }
        catch { }
    }

    // ← 若切换最小化，保证还在最上层
    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        KeepOnTop();
    }

    void Shoot(string why)
    {
        int now = Environment.TickCount;
        if (why == "button" && now - lastTick < 400) return;   // 只有面板按钮需要防连点
        lastTick = now;
        flashUntil = now + 1100;         // m09559：彩灯亮 1.1 秒
        // 「分析中」不再由截图触发、也不再靠时间猜：改由页面按 DSH 是否在思考推送 /busy（m17391）
        marquee = ""; marqueeX = 0; marqueeW = 0; marqueeLoops = 0;
        Render();
        try
        {
            Rectangle b = Screen.PrimaryScreen.Bounds;
            PlayShutter();                    // 快门声（m15820）
            using (Bitmap bmp = new Bitmap(b.Width, b.Height, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                    g.CopyFromScreen(b.Left, b.Top, 0, 0, b.Size, CopyPixelOperation.SourceCopy);
                string name = "深度沟通_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".png";
                string path = Path.Combine(shotDir, name);
                bmp.Save(path, ImageFormat.Png);
                Log("[shot] " + why + " -> " + name + "  " + new FileInfo(path).Length + " B");
                // 同步放进剪贴板：客户在 AI 客户端输入框按一次 Ctrl+V 就能贴图（m16774）
                try
                {
                    using (Bitmap clip = new Bitmap(path))
                        Clipboard.SetImage(clip);
                    Log("[shot] 已放入剪贴板");
                }
                catch (Exception cex)
                {
                    Log("[shot] 剪贴板失败 " + cex.GetType().Name + ": " + cex.Message);
                }
                lastShotPath = path;
                shotSeq++;
            }
            // 按下要有回应：客户此刻在做「截图」这件事，条上就该显示它（用户 m18565 / m18568）
            Say(L("截图已保存", "Screenshot saved"), true, 1200);   // 只报"存下来了"，发没发出去由插件回执（m20412）
            thinking = true; // 截完就进分析中，别先闪回待命（用户 m19715）
            // 按下不再响提示音：改成按住说话后，每次按键都响一声太吵（用户 m15513）
        }
        catch (Exception ex)
        {
            Log("[shot] 失败 " + ex.GetType().Name + ": " + ex.Message);
        }
    }

    void Log(string line)
    {
        try { File.AppendAllText(logFile, DateTime.Now.ToString("HH:mm:ss") + " " + line + Environment.NewLine, System.Text.Encoding.UTF8); }
        catch { }
    }

    // ---------- 快门声 ----------
    // 第一次运行时生成 shutter.wav（两下短促的噪声脉冲，模拟机械快门），之后直接播放。
    // 想换声音就替换同目录的 shutter.wav，不用改代码。
    string shutterFile;
    System.Media.SoundPlayer shutterPlayer;
    System.Threading.SynchronizationContext uiCtx;

    void InitShutter()
    {
        try
        {
            shutterFile = Path.Combine(dataDir, "shutter.wav");
            if (!File.Exists(shutterFile)) WriteDefaultShutter(shutterFile);
            shutterPlayer = new System.Media.SoundPlayer(shutterFile);
            shutterPlayer.LoadAsync();
        }
        catch (Exception ex) { Log("[shot] 快门声不可用 " + ex.GetType().Name + ": " + ex.Message); }
    }

    void PlayShutter()
    {
        if (shutterPlayer == null) return;
        try
        {
            System.Threading.SynchronizationContext ctx = uiCtx;
            if (ctx != null) ctx.Post(delegate { try { shutterPlayer.Play(); } catch { } }, null);
        }
        catch { }
    }

    static void WriteDefaultShutter(string path)
    {
        const int rate = 22050;
        int n = (int)(rate * 0.16);
        short[] pcm = new short[n];
        Random rnd = new Random(7);
        // 两个脉冲：0ms 与 55ms，各约 18ms，指数衰减的带通噪声
        int[] starts = { 0, (int)(rate * 0.055) };
        for (int k = 0; k < starts.Length; k++)
        {
            int s0 = starts[k];
            int len = (int)(rate * 0.018);
            double prev = 0;
            for (int i = 0; i < len && s0 + i < n; i++)
            {
                double env = Math.Exp(-i / (rate * 0.004));
                double noise = rnd.NextDouble() * 2 - 1;
                double hp = noise - prev * 0.85;   // 一阶高通，听起来更脆
                prev = noise;
                pcm[s0 + i] = (short)(hp * env * 16000);
            }
        }
        using (MemoryStream ms = new MemoryStream())
        using (BinaryWriter w = new BinaryWriter(ms))
        {
            int dataBytes = n * 2;
            w.Write(new char[] { 'R', 'I', 'F', 'F' });
            w.Write(36 + dataBytes);
            w.Write(new char[] { 'W', 'A', 'V', 'E' });
            w.Write(new char[] { 'f', 'm', 't', ' ' });
            w.Write(16);
            w.Write((short)1); w.Write((short)1);
            w.Write(rate); w.Write(rate * 2);
            w.Write((short)2); w.Write((short)16);
            w.Write(new char[] { 'd', 'a', 't', 'a' });
            w.Write(dataBytes);
            foreach (short s in pcm) w.Write(s);
            File.WriteAllBytes(path, ms.ToArray());
        }
    }

    // ---------- 交互 ----------
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            if (closeRect.Contains(e.Location) || (e.Y < titleH && e.X > ClientSize.Width - (int)(30 * dpi)))
            {
                Close();
                return;
            }

            // 有东西在显示时（字幕在滚、分析中、居中提示、语音阶段），第一次点击先把它取消，回到待命（用户 m18845）
            bool centerOn = !string.IsNullOrEmpty(centerText) && Environment.TickCount < centerUntil;
            if (marquee.Length > 0 || thinking || centerOn || voicePhase.Length > 0)
            {
                marquee = ""; marqueeX = 0; marqueeW = 0; marqueeLoops = 0;
                centerText = ""; centerUntil = -1;
                thinking = false; voicePhase = ""; voiceReleaseUntil = -1;
                Log("[ui ] 点击取消当前显示，回到待命");
                Render();
                return;
            }
            if (e.Y < titleH)
            {
                dragging = true;
                drag0 = Cursor.Position;
                win0 = Location;
                return;
            }
            if (btnRect.Contains(e.Location))
            {
                // 分析中再点一下＝取消，回到待命，不解新图（用户 m11698）
                if (thinking)
                {
                    thinking = false;
                    Log("[roll] 取消分析");
                    Render();
                    return;
                }
                // 鼠标点击不再截图：键盘负责截图，鼠标负责看（用户 m21117）
                // 待命状态下点一下＝把上一条字幕重播一遍
                if (lastText.Length > 0)
                {
                    marquee = lastText;
                    marqueeX = ClientSize.Width;
                    marqueeLoops = 0;
                    float sc1 = 2f * dpi;
                    using (Bitmap tmp1 = new Bitmap(1, 1))
                    using (Graphics gg1 = Graphics.FromImage(tmp1))
                    using (Font bf1 = new Font(fontName, 8f, FontStyle.Bold, GraphicsUnit.Point))
                        marqueeW = (float)Math.Ceiling(gg1.MeasureString(marquee, bf1).Width) * sc1 * fontK;
                    Log("[ui ] 重播上一条字幕 " + marquee.Length + " 字");
                    Render();
                }
            }
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (dragging)
        {
            Point p = Cursor.Position;
            Location = new Point(win0.X + (p.X - drag0.X), win0.Y + (p.Y - drag0.Y));
        }
        Cursor = (e.Y < titleH) ? Cursors.SizeAll : Cursors.Hand;
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        dragging = false;
        base.OnMouseUp(e);
    }

    // ---------- 绘制 ----------
    static GraphicsPath Chamfer(float x, float y, float w, float h, float cut)
    {
        PointF[] pts = new PointF[] {
            new PointF(x + cut, y), new PointF(x + w, y),
            new PointF(x + w, y + h - cut), new PointF(x + w - cut, y + h),
            new PointF(x, y + h), new PointF(x, y + cut) };
        GraphicsPath p = new GraphicsPath();
        p.AddPolygon(pts);
        return p;
    }

    // 小字号硬边渲染后邻近插值放大＝像素风字体效果
    static void DrawPixelText(Graphics g, string text, float cx, float cy, float pt, Color color, float scale)
    {
        string famName = curFamily;
        float s2 = Math.Max(1f, (float)Math.Round(scale));
        // 黑体直接按目标尺寸出字，不做“小图放大”那一步（m18027）
        bool smooth = fontName == "黑体";
        float emPt = smooth ? pt * s2 : pt;
        float drawScale = smooth ? 1f : s2;
        scale = s2;
        using (Font f = new Font(famName, emPt, FontStyle.Bold, GraphicsUnit.Point))
        {
            Size sz;
            using (Bitmap probe = new Bitmap(1, 1))
            using (Graphics pg = Graphics.FromImage(probe))
            {
                pg.TextRenderingHint = smooth ? System.Drawing.Text.TextRenderingHint.AntiAliasGridFit : System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit;
                sz = Size.Ceiling(pg.MeasureString(text, f));
            }
            if (sz.Width < 2 || sz.Height < 2) return;

            using (Bitmap bmp = new Bitmap(sz.Width, sz.Height))
            {
                using (Graphics bg = Graphics.FromImage(bmp))
                {
                    bg.Clear(Color.Transparent);
                    bg.TextRenderingHint = smooth ? System.Drawing.Text.TextRenderingHint.AntiAliasGridFit : System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit;
                    bg.SmoothingMode = SmoothingMode.None;
                    using (SolidBrush b = new SolidBrush(color))
                    using (StringFormat sf = new StringFormat())
                    {
                        sf.Alignment = StringAlignment.Center;
                        sf.LineAlignment = StringAlignment.Center;
                        bg.DrawString(text, f, b, new RectangleF(0, 0, sz.Width, sz.Height), sf);
                    }
                }
                InterpolationMode old = g.InterpolationMode;
                g.InterpolationMode = smooth ? InterpolationMode.HighQualityBilinear : InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                float w = sz.Width * drawScale, h = sz.Height * drawScale;
                g.DrawImage(bmp, cx - w / 2f, cy - h / 2f, w, h);
                g.InterpolationMode = old;
            }
        }
    }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= Native.WS_EX_LAYERED;   // 没有它 UpdateLayeredWindow 不上屏
            return cp;
        }
    }

    // 把 surface 推给系统。alpha 为 0 的地方看不见，但窗口仍是完整矩形，点击不会漏下去。
    // 界面语言：控制台里选的 zh / en，只影响条上显示的文字
    // 条上只显示四个词，按控制台选的语言查这张表
    static readonly string[] BarCodes = { "zh", "zhTW", "en", "ja", "ko", "fr", "de", "ru", "es", "ar", "th", "vi", "it", "pt", "pl" };
    static readonly string[,] BarTr = new string[,]
    {
        { "待命中", "待命中", "Standby", "待機中", "대기 중", "En attente", "Bereit", "Ожидание", "En espera", "في الانتظار", "รออยู่", "Chờ", "In attesa", "Em espera", "Oczekiwanie" },
        { "读取语音中", "讀取語音中", "Listening", "音声を読み取り中", "음성 읽는 중", "Écoute", "Höre zu", "Слушаю", "Escuchando", "يستمع", "กำลังฟัง", "Đang nghe", "In ascolto", "A ouvir", "Słucham" },
        { "分析中", "分析中", "Thinking", "考え中", "생각 중", "Réflexion", "Denkt", "Думаю", "Pensando", "يفكر", "กำลังคิด", "Đang nghĩ", "Sto pensando", "A pensar", "Myślę" },
        { "截图已保存", "截圖已儲存", "Screenshot saved", "スクショ保存済み", "스크린샷 저장됨", "Capture enregistrée", "Screenshot gespeichert", "Снимок сохранён", "Captura guardada", "تم حفظ اللقطة", "บันทึกภาพแล้ว", "Đã lưu ảnh", "Schermata salvata", "Captura guardada", "Zrzut zapisany" },
    };

    int BarRow(string zh)
    {
        for (int i = 0; i < BarTr.GetLength(0); i++) if (BarTr[i, 0] == zh) return i;
        return -1;
    }

    // 有些文字宋体里没有字形（阿拉伯、泰、韩），按语言换一个系统自带的字族
    string FamilyForLang()
    {
        switch (lang)
        {
            case "ja": return "Meiryo";
            case "ko": return "Malgun Gothic";
            case "ar": return "Segoe UI";
            case "th": return "Leelawadee UI";
            default: return fontName;
        }
    }
    string L(string zh, string en)
    {
        int idx = Array.IndexOf(BarCodes, lang); if (idx < 0) idx = 0;
        int row = BarRow(zh); if (row >= 0) return BarTr[row, idx];
        return idx == 2 ? en : zh;
    }
    void PushLayered()
    {
        if (surface == null) return;
        IntPtr screen = Native.GetDC(IntPtr.Zero);
        IntPtr mem = Native.CreateCompatibleDC(screen);
        IntPtr hbmp = surface.GetHbitmap(Color.FromArgb(0));
        IntPtr old = Native.SelectObject(mem, hbmp);

        Native.POINT src = new Native.POINT();
        Native.POINT dst = new Native.POINT();
        dst.x = Left;
        dst.y = Top;
        Native.SIZE size = new Native.SIZE(surface.Width, surface.Height);
        Native.BLENDFUNCTION bf = new Native.BLENDFUNCTION();
        bf.BlendOp = 0;                 // AC_SRC_OVER
        bf.BlendFlags = 0;
        bf.SourceConstantAlpha = constAlpha;   // 整条透明度，逐像素 alpha 仍由位图自带
        bf.AlphaFormat = Native.AC_SRC_ALPHA;

        Native.UpdateLayeredWindow(Handle, screen, ref dst, ref size, mem, ref src, 0, ref bf, Native.ULW_ALPHA);

        Native.SelectObject(mem, old);
        Native.DeleteObject(hbmp);
        Native.DeleteDC(mem);
        Native.ReleaseDC(IntPtr.Zero, screen);
    }

    protected override void OnPaint(PaintEventArgs e) { Render(); }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (pendingX != int.MinValue && IsHandleCreated)
        {
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST, pendingX, pendingY, 0, 0,
                Native.SWP_NOSIZE | Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
            lastPosX = pendingX; lastPosY = pendingY;
            Log("[pos] 恢复位置 " + pendingX + "," + pendingY);
        }
        Render();
    }

    protected override void OnLocationChanged(EventArgs e)
    {
        base.OnLocationChanged(e);
        if (surface != null) Render();          // 分层窗口移位置要重新推一次
    }

    // 记住位置：用 Win32 的窗口矩形，绕开 DPI 换算差异
    int pendingX = int.MinValue, pendingY;
    int lastPosX = int.MinValue, lastPosY = int.MinValue;
    void SavePos()
    {
        if (posFile == null || !IsHandleCreated) return;
        Native.RECT r;
        if (!Native.GetWindowRect(Handle, out r)) return;
        if (r.L == lastPosX && r.T == lastPosY) return;
        lastPosX = r.L; lastPosY = r.T;
        try { File.WriteAllText(posFile, r.L + "," + r.T, Encoding.UTF8); }
        catch { }
    }

    // 分层窗口不走普通 WM_PAINT，一切绘制都由这里主动推上去
    Font mf;
    Font MarqueeFont()
    {
        if (mf == null) mf = new Font(fontName, 17f, FontStyle.Bold, GraphicsUnit.Point);
        return mf;
    }

        // 每 40ms 推进滚动
    void ScrollTick()
    {

        rollProbe++;
        if (rollProbe >= 12)
        {
            rollProbe = 0;
            // 控制台改完键，这里半秒内生效，不用重启面板
            try
            {
                if (cfgFile != null && File.Exists(cfgFile))
                {
                    long st = File.GetLastWriteTimeUtc(cfgFile).Ticks;
                    if (st != cfgStamp)
                    {
                        LoadKeyConfig();
                        ApplySize();
                        ApplyShotDir(true);
                    }
                }
            }
            catch { }
            try
            {
                // 文字垂直微调：改 偏移.txt 里的数字即可，正数往下、负数往上（物理像素）
                if (File.Exists(shiftFile))
                {
                    long st2 = File.GetLastWriteTimeUtc(shiftFile).Ticks;
                    if (st2 != shiftStamp)
                    {
                        shiftStamp = st2;
                        float v;
                        if (float.TryParse(File.ReadAllText(shiftFile, Encoding.UTF8).Trim(),
                                           System.Globalization.NumberStyles.Float,
                                           System.Globalization.CultureInfo.InvariantCulture, out v))
                        {
                            if (v < -40f) v = -40f;
                            if (v > 40f) v = 40f;
                            textShift = v;
                            Log("[shift] 文字上下偏移 " + v.ToString("0.#"));
                            Render();
                        }
                    }
                }
            }
            catch { }
        }
        if (marquee.Length > 0)
        {
            marqueeX -= 6f * (float)Math.Pow(2.0, scrollSpeed / 3.5);
            if (marqueeX + marqueeW < 0)
            {
                // 跑完一遍：按长度决定滚几遍，长文只滚一遍免得等太久
                marqueeLoops++;
                if (marqueeLoops >= MarqueeTargetLoops())
                {
                    marquee = ""; marqueeX = 0; marqueeW = 0; marqueeLoops = 0;
                    Log("[roll] 跑完 " + MarqueeTargetLoops() + " 遍 恢复待命");
                }
                else marqueeX = ClientSize.Width;
            }
            Render();
        }
    }

    void Render()
    {
        if (IsDisposed || !IsHandleCreated) return;
        if (surface == null)
        {
            surface = new Bitmap(Math.Max(1, ClientSize.Width), Math.Max(1, ClientSize.Height), PixelFormat.Format32bppPArgb);
        }
        using (Graphics g = Graphics.FromImage(surface))
        {
            g.Clear(Color.Transparent);              // 全透明打底
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float s = dpi;
            float bx = btnRect.X, by = btnRect.Y, bw = btnRect.Width, bh = btnRect.Height;
            float cut = Cut * s;

            // 像素风：关掉文字抗锯齿
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit;

            // 顶部条：半透明黑打底，标题和关闭键压在亮画面上也读得清
            using (SolidBrush tb = new SolidBrush(Color.FromArgb(Native.ALPHA_TITLEBAR, 0, 0, 0)))
                g.FillRectangle(tb, 0, 0, ClientSize.Width, titleH);

            // 按钮体：几乎看不见的一层底（alpha=2），只为保住点击、不挡桌面
            using (GraphicsPath body = Chamfer(bx, by, bw, bh, cut))
            using (SolidBrush face = new SolidBrush(Color.FromArgb(Native.ALPHA_FACE, 0, 0, 0)))
                g.FillPath(face, body);

        // 边框：沿周长逐段换色相＝真正的 RGB 渐变环，随 phase 转动
        // 边框加粗到两倍；不再有跑马灯，颜色本身转得更快（用户 m11723）
            Color textCol = blackText ? Color.FromArgb(0, 0, 0) : TextC;
            Color shadowCol = blackText ? Color.FromArgb(235, 150, 152, 155) : Color.FromArgb(235, 10, 10, 12);   // 黑字配灰边（m17920）
        System.Collections.Generic.List<PointF> ring = new System.Collections.Generic.List<PointF>();
        EdgePoints(ring, bx, by, bw, bh, cut, 4f * s);
        for (int i = 0; i < ring.Count; i++)
        {
            PointF a = ring[i], b2 = ring[(i + 1) % ring.Count];
            double hue = phase + i * (360.0 / ring.Count);
            // 按住 Pause 录音时整圈变纯红（用户 m15956），松开恢复彩虹环
            Color edge = voiceHeld ? Color.FromArgb(255, 255, 0, 0) : Hue(hue, 255);
            using (Pen seg = new Pen(edge, 4.0f * s))
            {
                seg.StartCap = LineCap.Round;
                seg.EndCap = LineCap.Round;
                g.DrawLine(seg, a, b2);
            }
        }

        // 文字：先小字号渲染成位图，再用邻近插值放大＝真正的像素风
        // 底色已透明，加一层近黑描影保证在亮背景上也看得清（纯黑会被抠掉，故用 10,10,12）
        bool centerOn = !string.IsNullOrEmpty(centerText) && Environment.TickCount < centerUntil;

        // 先定状态字：录音 / 转写 / 思考 时，状态压过滚动中的旧字幕（用户 m18541：旧字幕还在滚，按住键没变「读取语音中」）
        string idle = null;
        if (voiceHeld || voicePhase == "recording")
            idle = L("读取语音中", "Listening") + new string('.', 1 + (Environment.TickCount / 350) % 6);
        else if (voicePhase == "transcribing")
            idle = L("分析中", "Thinking") + new string('.', 1 + (Environment.TickCount / 350) % 6);
        else if (thinking)
        {
            if (Environment.TickCount - bridgeBeat > 5000)    // 页面不在了，就别再显示「分析中」
            {
                thinking = false;
                Log("[roll] 分析中 超时 回到待命");
            }
            else
                idle = L("分析中", "Thinking") + new string('.', 1 + (Environment.TickCount / 350) % 6);
        }

        if (centerOn)
        {
            // 短提示词居中显示，不滚动（用户 m15898）
            float sc = 2f * s * fontK;
            float ccx = bx + bw / 2f;
            float ccy = by + bh / 2f - 1.2f * s + textShift + 4.5f * s;
            DrawPixelText(g, centerText, ccx + 1.6f * s * fontK, ccy + 1.6f * s * fontK, 8f, shadowCol, sc);
            DrawPixelText(g, centerText, ccx, ccy, 8f, textCol, sc);
        }
        else if (idle != null)
        {
            float cy2 = by + bh / 2f - 1.2f * s + textShift + 4.5f * s;   // 中文比拉丁字低，同弹幕
            DrawPixelText(g, idle, bx + bw / 2f + 1.6f * s * fontK, cy2 + 1.6f * s * fontK, 8f, shadowCol, 2f * s * fontK);
            DrawPixelText(g, idle, bx + bw / 2f, cy2, 8f, textCol, 2f * s * fontK);
        }
        else if (marquee.Length > 0)
        {
            // 与「抓一张」完全同一套像素字，只是位置跟着 marqueeX 走
            float sc = 2f * s * fontK;
            float mcx = marqueeX + marqueeW / 2f;
            float mcy = by + bh / 2f - 1.2f * s + textShift + 4.5f * s;   // 中文字形墨迹比拉丁字低，实测补 6.7 像素与 LIVE 齐平
            DrawPixelText(g, marquee, mcx + 1.6f * s * fontK, mcy + 1.6f * s * fontK, 8f, shadowCol, sc);
            DrawPixelText(g, marquee, mcx, mcy, 8f, textCol, sc);
        }
        else
        {
            // 待命态：3.6 秒一个呼吸周期，透明度 120~255 缓慢起落
            double ph = (Environment.TickCount % 3600) / 3600.0 * Math.PI * 2.0;
            int ba = (int)Math.Round(187.5 + 67.5 * Math.Sin(ph));
            if (ba < 120) ba = 120; else if (ba > 255) ba = 255;
            Color cMain = Color.FromArgb(ba, textCol.R, textCol.G, textCol.B);
            Color cShadow = blackText ? Color.FromArgb((int)(ba * 0.92), 150, 152, 155) : Color.FromArgb((int)(ba * 0.92), 10, 10, 12);
            float cy0 = by + bh / 2f - 1.2f * s + textShift + 4.5f * s;   // 中文字形墨迹低，同弹幕
            DrawPixelText(g, L("待命中", "Standby"), bx + bw / 2f + 1.6f * s * fontK, cy0 + 1.6f * s * fontK, 8f, cShadow, 2f * s * fontK);
            DrawPixelText(g, L("待命中", "Standby"), bx + bw / 2f, cy0, 8f, cMain, 2f * s * fontK);
        }
        // 标题用不开抗锯齿的小字，避免放大后压出窗口
        using (Font tf = new Font("宋体", 6.5f, FontStyle.Bold, GraphicsUnit.Point))
        using (SolidBrush db = new SolidBrush(DimC))
            g.DrawString("Deep  Conversation   " + ((lang == "zhTW") ? "深度溝通" : (lang == "zh") ? "深度沟通" : "") + "   Design  by  AlphaSeventeen" + ((lang == "zh" || lang == "zhTW") ? "拾期" : ""), tf, db, Pad * s + 1f * s, 1.5f * s);

        using (Pen cp = new Pen(Color.FromArgb(150, DimC.R, DimC.G, DimC.B), 1.4f * s))
        {
            int cw = closeRect.Width, chh = closeRect.Height;
            g.DrawLine(cp, closeRect.X, closeRect.Y, closeRect.X + cw, closeRect.Y + chh);
            g.DrawLine(cp, closeRect.X + cw, closeRect.Y, closeRect.X, closeRect.Y + chh);
        }

        }

        PushLayered();
    }
}

static class Program
{
    [STAThread]
    static void Main()
    {
        bool isFirst;
        using (System.Threading.Mutex mtx = new System.Threading.Mutex(true, "DeepConversation_SingleInstance_v1", out isFirst))
        {
            if (!isFirst) return;
            Native.SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new DeepConversationForm());
            GC.KeepAlive(mtx);
        }
    }
}

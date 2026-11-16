// 深度沟通控制台：设定「截图分析」和「语音输入」用哪个键
// 编译：csc /target:winexe /codepage:65001 /out:深度沟通控制台.exe Console.cs
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

class ConsoleApp : Form
{
    const int WH_KEYBOARD_LL = 13;
    const int WM_KEYDOWN = 0x0100;
    const int WM_SYSKEYDOWN = 0x0104;

    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, HookProc fn, IntPtr mod, uint tid);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);

    delegate IntPtr HookProc(int code, IntPtr w, IntPtr l);

    IntPtr hookField;              // 必须存字段，否则委托会被回收
    HookProc hookProc;
    int capturing = 0;             // 0 无、1 截图键、2 语音键

    int vkShot = 0x2C;             // PrtSc
    int vkVoice = 0x13;            // Pause
    int speed;                     // 弹幕速度档位
    int uiW = 1200, uiH = 80;      // 条的长宽
    string cfgPath;

    Label tip;
    Button btnShot, btnVoice, btnSave, btnReset;
    NumericUpDown numSpeed, numW, numH, numFont;
    ComboBox cbColor, cbFace;
    string textColor = "white";
    string textFace = "hei";

    public ConsoleApp()
    {
        Text = "深度沟通控制台  Design  by  Alphaseventeen";
        ClientSize = new Size(430, 545);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(24, 24, 26);
        ForeColor = Color.FromArgb(225, 228, 232);
        Font = new Font("微软雅黑", 9f);

        string root = Path.GetFullPath(Path.Combine(Application.StartupPath, ".."));
        cfgPath = Path.Combine(Application.StartupPath, "config.json");

        Label t1 = new Label();
        t1.Text = "截图分析（按下截图，我来读图）";
        t1.SetBounds(24, 20, 260, 22);
        t1.ForeColor = Color.FromArgb(150, 158, 168);
        Controls.Add(t1);

        btnShot = MakeButton(24, 44, 300);
        btnShot.Click += delegate { StartCapture(1); };
        Controls.Add(btnShot);

        Label t2 = new Label();
        t2.Text = "语音输入（按住说话，松开发送）";
        t2.SetBounds(24, 86, 320, 22);
        t2.ForeColor = Color.FromArgb(150, 158, 168);
        Controls.Add(t2);

        btnVoice = MakeButton(24, 110, 300);
        btnVoice.Click += delegate { StartCapture(2); };
        Controls.Add(btnVoice);

        Label t3 = new Label();
        t3.Text = "弹幕速度（-7 最慢 · 0 默认 · 7 最快）";
        t3.SetBounds(24, 152, 380, 22);
        t3.ForeColor = Color.FromArgb(150, 158, 168);
        Controls.Add(t3);

        numSpeed = new NumericUpDown();
        numSpeed.SetBounds(24, 176, 300, 26);
        numSpeed.Minimum = -7;
        numSpeed.Maximum = 7;
        numSpeed.Value = 0;
        numSpeed.BackColor = Color.FromArgb(32, 32, 36);
        numSpeed.ForeColor = Color.FromArgb(225, 228, 232);
        numSpeed.BorderStyle = BorderStyle.FixedSingle;
        Controls.Add(numSpeed);

        Label t4 = new Label();
        t4.Text = "条长宽（宽 400~3000 · 高 40~800）";
        t4.SetBounds(24, 210, 380, 22);
        t4.ForeColor = Color.FromArgb(150, 158, 168);
        Controls.Add(t4);

        numW = new NumericUpDown();
        numW.SetBounds(24, 234, 144, 26);
        numW.Minimum = 400;
        numW.Maximum = 3000;
        numW.Value = 1200;
        numW.Increment = 10;
        numW.BackColor = Color.FromArgb(32, 32, 36);
        numW.ForeColor = Color.FromArgb(225, 228, 232);
        numW.BorderStyle = BorderStyle.FixedSingle;
        Controls.Add(numW);

        numH = new NumericUpDown();
        numH.SetBounds(180, 234, 144, 26);
        numH.Minimum = 40;
        numH.Maximum = 800;
        numH.Value = 80;
        numH.Increment = 2;
        numH.BackColor = Color.FromArgb(32, 32, 36);
        numH.ForeColor = Color.FromArgb(225, 228, 232);
        numH.BorderStyle = BorderStyle.FixedSingle;
        Controls.Add(numH);

        tip = new Label();
        Label t5 = new Label();
        t5.Text = "字体大小（50% ~ 1000%，100% 为默认）";
        t5.ForeColor = Color.FromArgb(160, 166, 175);
        t5.BackColor = Color.Transparent;
        t5.SetBounds(24, 268, 380, 22);
        Controls.Add(t5);

        numFont = new NumericUpDown();
        numFont.SetBounds(24, 292, 300, 26);
        numFont.Minimum = 50;
        numFont.Maximum = 1000;
        numFont.Value = 100;
        numFont.Increment = 10;
        numFont.BackColor = Color.FromArgb(32, 32, 36);
        numFont.ForeColor = Color.FromArgb(225, 228, 232);
        numFont.BorderStyle = BorderStyle.FixedSingle;
        Controls.Add(numFont);
        Label t6 = new Label();
        t6.Text = "字体颜色";
        t6.ForeColor = Color.FromArgb(150, 158, 168);
        t6.SetBounds(24, 322, 200, 22);
        Controls.Add(t6);

        cbColor = new ComboBox();
        cbColor.SetBounds(24, 346, 300, 26);
        cbColor.DropDownStyle = ComboBoxStyle.DropDownList;
        cbColor.Items.Add("白色");
        cbColor.Items.Add("黑色");
        cbColor.SelectedIndex = 0;
        cbColor.SelectedIndexChanged += delegate { textColor = cbColor.SelectedIndex == 1 ? "black" : "white"; };
        cbColor.BackColor = Color.FromArgb(32, 32, 36);
        cbColor.ForeColor = Color.FromArgb(225, 228, 232);
        cbColor.FlatStyle = FlatStyle.Flat;
        Controls.Add(cbColor);
        Label t7 = new Label();
        t7.Text = "字体风格";
        t7.ForeColor = Color.FromArgb(150, 158, 168);
        t7.SetBounds(24, 384, 200, 22);
        Controls.Add(t7);

        cbFace = new ComboBox();
        cbFace.SetBounds(24, 408, 300, 26);
        cbFace.DropDownStyle = ComboBoxStyle.DropDownList;
        cbFace.Items.Add("黑体");
        cbFace.Items.Add("像素体");
        cbFace.SelectedIndex = 0;
        cbFace.SelectedIndexChanged += delegate { textFace = cbFace.SelectedIndex == 0 ? "hei" : "song"; };
        cbFace.BackColor = Color.FromArgb(32, 32, 36);
        cbFace.ForeColor = Color.FromArgb(225, 228, 232);
        cbFace.FlatStyle = FlatStyle.Flat;
        Controls.Add(cbFace);
        tip.SetBounds(24, 452, 384, 22);
        tip.ForeColor = Color.FromArgb(120, 200, 170);
        tip.Text = "";
        Controls.Add(tip);

        btnSave = MakeButton(20, 486, 122);
        btnSave.Text = "保存";
        btnSave.Click += delegate { SaveConfig(); };
        Controls.Add(btnSave);

        btnReset = MakeButton(154, 486, 122);
        btnReset.Text = "恢复默认";
        btnReset.Click += delegate
        {
            vkShot = 0x2C; vkVoice = 0x13; numSpeed.Value = 0; numW.Value = 1200; numH.Value = 80; numFont.Value = 100; cbColor.SelectedIndex = 0; textColor = "white"; cbFace.SelectedIndex = 0; textFace = "hei";
            SaveConfig();
            tip.Text = "已恢复 PrtSc / Pause";
            Refresh();
        };
        Controls.Add(btnReset);

        Button btnClose = MakeButton(288, 486, 122);
        btnClose.Text = "关闭";
        btnClose.Click += delegate { Close(); };
        Controls.Add(btnClose);

        LoadConfig();
        RefreshLabels();

        // 每次切回这个窗口都重读一次配置，避免显示过期值（m17817）
        Activated += delegate { if (capturing == 0) { LoadConfig(); RefreshLabels(); } };

        hookProc = Hook;
        hookField = SetWindowsHookEx(WH_KEYBOARD_LL, hookProc, GetModuleHandle(null), 0);
    }

    Button MakeButton(int x, int y, int w)
    {
        Button b = new Button();
        b.SetBounds(x, y, w, 34);
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 1;
        b.FlatAppearance.BorderColor = Color.FromArgb(70, 76, 86);
        b.BackColor = Color.FromArgb(36, 37, 41);
        b.ForeColor = Color.FromArgb(230, 234, 240);
        return b;
    }

    static string KeyName(int vk)
    {
        if (vk == 0x2C) return "PrtSc";
        if (vk == 0x13) return "Pause";
        if (vk == 0x2D) return "Insert";
        if (vk == 0x2E) return "Delete";
        if (vk == 0x24) return "Home";
        if (vk == 0x23) return "End";
        if (vk == 0x21) return "PageUp";
        if (vk == 0x22) return "PageDown";
        if (vk >= 0x70 && vk <= 0x87) return "F" + (vk - 0x6F);
        if (vk >= 0x30 && vk <= 0x39) return ((char)vk).ToString();
        if (vk >= 0x41 && vk <= 0x5A) return ((char)vk).ToString();
        try { return ((Keys)vk).ToString(); }
        catch { return "0x" + vk.ToString("X2"); }
    }

    void RefreshLabels()
    {
        btnShot.Text = capturing == 1 ? "请按键…" : KeyName(vkShot);
        btnVoice.Text = capturing == 2 ? "请按键…" : KeyName(vkVoice);
    }

    void StartCapture(int which)
    {
        capturing = which;
        tip.Text = "现在按一个键，作为" + (which == 1 ? "截图" : "语音") + "键（Esc 取消）";
        RefreshLabels();
    }

    IntPtr Hook(int code, IntPtr w, IntPtr l)
    {
        if (code >= 0 && capturing != 0)
        {
            int msg = w.ToInt32();
            if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN)
            {
                int vk = Marshal.ReadInt32(l);
                if (vk == 0x1B)   // Esc 取消
                {
                    capturing = 0;
                    tip.Text = "已取消";
                    RefreshLabels();
                    return (IntPtr)1;
                }
                // 修饰键不算，等真正的主键
                if (vk == 0x10 || vk == 0x11 || vk == 0x12 || vk == 0x5B || vk == 0x5C)
                    return CallNextHookEx(hookField, code, w, l);

                if (capturing == 1) vkShot = vk; else vkVoice = vk;
                tip.Text = "已设定 " + KeyName(vk) + "，记得点保存";
                capturing = 0;
                RefreshLabels();
                return (IntPtr)1;   // 吃掉这次按键
            }
        }
        return CallNextHookEx(hookField, code, w, l);
    }

    // config.json 只放这两个数字，够用且好手改
    void LoadConfig()
    {
        try
        {
            if (!File.Exists(cfgPath)) { numSpeed.Value = 0; return; }
            string s = File.ReadAllText(cfgPath, Encoding.UTF8);
            vkShot = ReadInt(s, "shot", vkShot);
            vkVoice = ReadInt(s, "voice", vkVoice);
            speed = ReadInt(s, "speed", 0);
            int w = ReadInt(s, "w", uiW);
            int h = ReadInt(s, "h", uiH);
            if (w >= 400 && w <= 3000) uiW = w;
            if (h >= 40 && h <= 800) uiH = h;
            if (speed < -7) speed = -7;
            if (speed > 7) speed = 7;
            int f = ReadInt(s, "font", 100);
            if (f >= 50 && f <= 1000) numFont.Value = f;
            int i2 = s.IndexOf("\"color\"");
            if (i2 >= 0)
            {
                int c2 = s.IndexOf(':', i2);
                if (c2 > 0)
                {
                    string v = s.Substring(c2 + 1).Trim();
                    textColor = v.StartsWith("\"black") ? "black" : "white";
                    cbColor.SelectedIndex = textColor == "black" ? 1 : 0;
                }
            }
            int i3 = s.IndexOf("\"face\"");
            if (i3 >= 0)
            {
                int c3 = s.IndexOf(':', i3);
                if (c3 > 0)
                {
                    string v3 = s.Substring(c3 + 1).Trim();
                    textFace = v3.StartsWith("\"song") ? "song" : "hei";
                    cbFace.SelectedIndex = textFace == "hei" ? 0 : 1;
                }
            }
        }
        catch { }
    }

    static int ReadInt(string json, string key, int fallback)
    {
        int i = json.IndexOf("\"" + key + "\"");
        if (i < 0) return fallback;
        int c = json.IndexOf(':', i);
        if (c < 0) return fallback;
        int j = c + 1;
        while (j < json.Length && (json[j] == ' ' || json[j] == '\t')) j++;
        int start = j;
        while (j < json.Length && char.IsDigit(json[j])) j++;
        if (j == start) return fallback;
        return int.Parse(json.Substring(start, j - start));
    }

    void SaveConfig()
    {
        textColor = cbColor.SelectedIndex == 1 ? "black" : "white";   // 以控件当前值为准（m17904）
        textFace = cbFace.SelectedIndex == 0 ? "hei" : "song";
        string s = "{\r\n  \"shot\": " + vkShot + ",\r\n  \"voice\": " + vkVoice + ",\r\n  \"speed\": " + (int)numSpeed.Value + ",\r\n  \"w\": " + (int)numW.Value + ",\r\n  \"h\": " + (int)numH.Value + ",\r\n  \"font\": " + (int)numFont.Value + ",\r\n  \"color\": \"" + textColor + "\",\r\n  \"face\": \"" + textFace + "\"\r\n}\r\n";
        File.WriteAllText(cfgPath, s, new UTF8Encoding(false));
        tip.Text = "已保存：" + KeyName(vkShot) + " / " + KeyName(vkVoice) + " / 速度 " + (int)numSpeed.Value + " / 尺寸 " + (int)numW.Value + "x" + (int)numH.Value + " / 字体 " + (int)numFont.Value + "% / 颜色 " + (textColor == "black" ? "黑" : "白");
        RefreshLabels();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (hookField != IntPtr.Zero) UnhookWindowsHookEx(hookField);
        base.OnFormClosing(e);
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.Run(new ConsoleApp());
    }
}

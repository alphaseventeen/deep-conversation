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
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);

    delegate IntPtr HookProc(int code, IntPtr w, IntPtr l);

    IntPtr hookField;              // 必须存字段，否则委托会被回收
    HookProc hookProc;
    int capturing = 0;             // 0 无、1 截图键、2 语音键、3 显示/隐藏键

    int vkShot = 0x2C;             // PrtSc
    int vkVoice = 0x13;            // Pause
    int vkToggle = 0x2D;           // Insert：显示 / 隐藏字幕条
    int speed;                     // 弹幕速度档位
    int uiW = 1200, uiH = 80;      // 条的长宽
    string cfgPath;

    Panel content;
    static readonly Color T_Bg = Color.FromArgb(13, 15, 19);
    static readonly Color T_Panel = Color.FromArgb(22, 26, 33);
    static readonly Color T_PanelHot = Color.FromArgb(31, 37, 47);
    static readonly Color T_PanelDown = Color.FromArgb(17, 21, 27);
    static readonly Color T_Line = Color.FromArgb(40, 47, 58);
    static readonly Color T_Accent = Color.FromArgb(78, 205, 196);
    static readonly Color T_AccentSoft = Color.FromArgb(52, 116, 112);
    static readonly Color T_Text = Color.FromArgb(230, 235, 242);
    static readonly Color T_Dim = Color.FromArgb(138, 148, 160);
    int hotGlyph = 0;
    Label t1, t2, t3, t4, t5, t6, t7, t8, t9, tLang;
    Label t10;
    Chips cbLang;
    string lang = "zh";
    Button btnShot, btnVoice, btnToggle, btnSave, btnReset, btnPath;
    Label tShot;
    string shotDir = "";
    Stepper numSpeed, numW, numH, numFont, numAlpha;
    Chips cbColor, cbFace, cbMode;
    string voiceMode = "hold";
    string textColor = "white";
    string textFace = "hei";

    public ConsoleApp()
    {
        // WinForms 默认图标会盖掉 exe 图标，显式取一次（m30196）
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        Text = "深度沟通控制台  Design  by  AlphaSeventeen";
        FormBorderStyle = FormBorderStyle.None;
        ClientSize = new Size(520, 782);
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(13, 15, 19);
        ForeColor = Color.FromArgb(230, 235, 242);
        Font = new Font("微软雅黑", 9f);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

        content = new Panel();
        content.SetBounds(0, 36, 520, 746);
        content.BackColor = Color.FromArgb(13, 15, 19);
        Controls.Add(content);

        string root = Path.GetFullPath(Path.Combine(Application.StartupPath, ".."));
        cfgPath = Path.Combine(Application.StartupPath, "config.json");

        t1 = new Label();
        t1.Text = "截图分析按键";
        t1.SetBounds(24, 20, 380, 22);
        t1.ForeColor = Color.FromArgb(138, 148, 160);
        t1.Font = new Font("微软雅黑", 8.5f);
        content.Controls.Add(t1);

        btnShot = MakeButton(24, 42, 472);
        btnShot.Click += delegate { StartCapture(1); };
        content.Controls.Add(btnShot);

        t2 = new Label();
        t2.Text = "语音输入按键";
        t2.SetBounds(24, 80, 440, 22);
        t2.ForeColor = Color.FromArgb(138, 148, 160);
        t2.Font = new Font("微软雅黑", 8.5f);
        content.Controls.Add(t2);

        btnVoice = MakeButton(24, 102, 472);
        btnVoice.Click += delegate { StartCapture(2); };
        content.Controls.Add(btnVoice);

        t10 = new Label();
        t10.Text = "显示 / 隐藏字幕条按键";
        t10.SetBounds(24, 140, 440, 22);
        t10.ForeColor = Color.FromArgb(138, 148, 160);
        t10.Font = new Font("微软雅黑", 8.5f);
        content.Controls.Add(t10);

        btnToggle = MakeButton(24, 162, 472);
        btnToggle.Click += delegate { StartCapture(3); };
        content.Controls.Add(btnToggle);

        tShot = new Label();
        tShot.SetBounds(24, 200, 440, 22);
        tShot.ForeColor = Color.FromArgb(138, 148, 160);
        tShot.Font = new Font("微软雅黑", 8.5f);
        content.Controls.Add(tShot);

        btnPath = MakeButton(24, 222, 472);
        btnPath.Click += delegate { BeginInvoke(new Action(PickShotDir)); };
        content.Controls.Add(btnPath);

        t3 = new Label();
        t3.Text = "弹幕速度（-7 最慢 · 0 默认 · 7 最快）";
        t3.SetBounds(24, 312, 470, 22);
        t3.ForeColor = Color.FromArgb(138, 148, 160);
        content.Controls.Add(t3);

        numSpeed = new Stepper();
        numSpeed.SetBounds(24, 334, 472, 26);
        numSpeed.Minimum = -7;
        numSpeed.Maximum = 7;
        numSpeed.Value = 0;
        numSpeed.BackColor = Color.FromArgb(22, 26, 33);
        numSpeed.ForeColor = Color.FromArgb(225, 228, 232);
        numSpeed.BorderStyle = BorderStyle.None;
        content.Controls.Add(numSpeed);

        t4 = new Label();
        t4.Text = "字幕条宽高（宽 400~3000 · 高 40~800）";
        t4.SetBounds(24, 364, 470, 22);
        t4.ForeColor = Color.FromArgb(138, 148, 160);
        content.Controls.Add(t4);

        numW = new Stepper();
        numW.SetBounds(24, 386, 230, 26);
        numW.Minimum = 400;
        numW.Maximum = 3000;
        numW.Value = 1200;
        numW.Increment = 10;
        numW.BackColor = Color.FromArgb(22, 26, 33);
        numW.ForeColor = Color.FromArgb(225, 228, 232);
        numW.BorderStyle = BorderStyle.None;
        content.Controls.Add(numW);

        numH = new Stepper();
        numH.SetBounds(266, 386, 230, 26);
        numH.Minimum = 40;
        numH.Maximum = 800;
        numH.Value = 80;
        numH.Increment = 2;
        numH.BackColor = Color.FromArgb(22, 26, 33);
        numH.ForeColor = Color.FromArgb(225, 228, 232);
        numH.BorderStyle = BorderStyle.None;
        content.Controls.Add(numH);

        t5 = new Label();
        t5.Text = "字体大小（50% ~ 1000%，100% 为默认）";
        t5.ForeColor = Color.FromArgb(160, 166, 175);
        t5.BackColor = Color.Transparent;
        t5.SetBounds(24, 416, 470, 22);
        content.Controls.Add(t5);

        numFont = new Stepper();
        numFont.SetBounds(24, 438, 472, 26);
        numFont.Minimum = 50;
        numFont.Maximum = 1000;
        numFont.Value = 100;
        numFont.Increment = 10;
        numFont.BackColor = Color.FromArgb(22, 26, 33);
        numFont.ForeColor = Color.FromArgb(225, 228, 232);
        numFont.BorderStyle = BorderStyle.None;
        content.Controls.Add(numFont);
        t6 = new Label();
        t6.Text = "字体颜色";
        t6.ForeColor = Color.FromArgb(138, 148, 160);
        t6.SetBounds(24, 520, 260, 22);
        content.Controls.Add(t6);

        cbColor = new Chips();
        cbColor.SetBounds(24, 542, 472, 26);
        cbColor.DropDownStyle = ComboBoxStyle.DropDownList;
        cbColor.Items.Add("白色");
        cbColor.Items.Add("黑色");
        cbColor.SelectedIndex = 0;
        cbColor.SelectedIndexChanged += delegate { textColor = cbColor.SelectedIndex == 1 ? "black" : "white"; };
        cbColor.BackColor = Color.FromArgb(22, 26, 33);
        cbColor.ForeColor = Color.FromArgb(225, 228, 232);
        cbColor.FlatStyle = FlatStyle.Flat;
        content.Controls.Add(cbColor);
        t7 = new Label();
        t7.Text = "字体风格";
        t7.ForeColor = Color.FromArgb(138, 148, 160);
        t7.SetBounds(24, 572, 260, 22);
        content.Controls.Add(t7);

        cbFace = new Chips();
        cbFace.SetBounds(24, 594, 472, 26);
        cbFace.DropDownStyle = ComboBoxStyle.DropDownList;
        cbFace.Items.Add("黑体");
        cbFace.Items.Add("像素体");
        cbFace.SelectedIndex = 0;
        cbFace.SelectedIndexChanged += delegate { textFace = cbFace.SelectedIndex == 0 ? "hei" : "song"; };
        cbFace.BackColor = Color.FromArgb(22, 26, 33);
        cbFace.ForeColor = Color.FromArgb(225, 228, 232);
        cbFace.FlatStyle = FlatStyle.Flat;
        content.Controls.Add(cbFace);
        t8 = new Label();
        t8.Text = "录音模式";
        t8.ForeColor = Color.FromArgb(138, 148, 160);
        t8.SetBounds(24, 260, 260, 22);
        content.Controls.Add(t8);

        cbMode = new Chips();
        cbMode.SetBounds(24, 282, 472, 26);
        cbMode.DropDownStyle = ComboBoxStyle.DropDownList;
        cbMode.Items.Add("按住说话");
        cbMode.Items.Add("按下开始录音，再次按下结束录音并发送");
        cbMode.SelectedIndex = 0;
        cbMode.SelectedIndexChanged += delegate { voiceMode = cbMode.SelectedIndex == 1 ? "click" : "hold"; };
        cbMode.BackColor = Color.FromArgb(22, 26, 33);
        cbMode.ForeColor = Color.FromArgb(225, 228, 232);
        cbMode.FlatStyle = FlatStyle.Flat;
        content.Controls.Add(cbMode);

        t9 = new Label();
        t9.Text = "字幕条透明度（0% ~ 100%）";
        t9.ForeColor = Color.FromArgb(138, 148, 160);
        t9.SetBounds(24, 468, 380, 22);
        content.Controls.Add(t9);

        numAlpha = new Stepper();
        numAlpha.SetBounds(24, 490, 472, 26);
        numAlpha.Minimum = 0;
        numAlpha.Maximum = 100;
        numAlpha.Value = 100;
        numAlpha.Increment = 5;
        numAlpha.BackColor = Color.FromArgb(22, 26, 33);
        numAlpha.ForeColor = Color.FromArgb(225, 228, 232);
        numAlpha.BorderStyle = BorderStyle.None;
        content.Controls.Add(numAlpha);

        tLang = new Label();
        tLang.SetBounds(24, 624, 380, 22);
        tLang.ForeColor = Color.FromArgb(138, 148, 160);
        content.Controls.Add(tLang);

        cbLang = new Chips();
        cbLang.SetBounds(24, 646, 472, 26);
        cbLang.DropDownStyle = ComboBoxStyle.DropDownList;
        for (int li = 0; li < LangNames.Length; li++) cbLang.Items.Add(LangNames[li]);
        cbLang.SelectedIndex = 0;
        cbLang.BackColor = Color.FromArgb(22, 26, 33);
        cbLang.ForeColor = Color.FromArgb(225, 228, 232);
        cbLang.FlatStyle = FlatStyle.Flat;
        cbLang.SelectedIndexChanged += delegate { int ix = cbLang.SelectedIndex; if (ix >= 0 && ix < LangCodes.Length) lang = LangCodes[ix]; ApplyLang(); };
        content.Controls.Add(cbLang);

        btnSave = MakeButton(20, 692, 240);
        btnSave.Text = "保存";
        btnSave.Click += delegate { SaveConfig(); };
        content.Controls.Add(btnSave);

        btnReset = MakeButton(268, 692, 240);
        btnReset.Text = "恢复默认";
        btnReset.Click += delegate
        {
            vkShot = 0x2C; vkVoice = 0x13; vkToggle = 0x2D; numSpeed.Value = 0; numW.Value = 1200; numH.Value = 80; numFont.Value = 100; cbColor.SelectedIndex = 0; textColor = "white"; cbFace.SelectedIndex = 0; textFace = "hei"; cbMode.SelectedIndex = 0; voiceMode = "hold"; numAlpha.Value = 100; shotDir = "";
            SaveConfig();
            Refresh();
        };
        content.Controls.Add(btnReset);



        LoadConfig();
        ApplyLang();
        RefreshLabels();

        // 每次切回这个窗口都重读一次配置，避免显示过期值（m17817）

        hookProc = Hook;
        hookField = SetWindowsHookEx(WH_KEYBOARD_LL, hookProc, GetModuleHandle(null), 0);
    }

    bool En { get { return lang == "en"; } }

    // 界面语言：编码顺序与下面这张表一致，config.json 里存的是编码
    internal static readonly string[] LangCodes = { "zh", "zhTW", "en", "ja", "ko", "fr", "de", "ru", "es", "ar", "th", "vi", "it", "pt", "pl" };
    internal static readonly string[] LangNames = { "简体中文", "繁體中文", "English", "日本語", "한국어", "Français", "Deutsch", "Русский", "Español", "العربية", "ไทย", "Tiếng Việt", "Italiano", "Português", "Polski" };

    // 每行一种文案，每列一种语言
    static readonly string[,] Tr = new string[,]
    {
        { "截图分析按键", "截圖分析按鍵", "Screenshot key", "スクリーンショットキー", "스크린샷 키", "Touche capture", "Screenshot-Taste", "Клавиша снимка", "Tecla de captura", "مفتاح لقطة الشاشة", "ปุ่มจับภาพหน้าจอ", "Phím chụp màn hình", "Tasto cattura", "Tecla de captura", "Klawisz zrzutu" },
        { "语音输入按键", "語音輸入按鍵", "Voice key", "音声入力キー", "음성 입력 키", "Touche micro", "Sprachtaste", "Клавиша голоса", "Tecla de voz", "مفتاح الصوت", "ปุ่มเสียง", "Phím giọng nói", "Tasto voce", "Tecla de voz", "Klawisz głosu" },
        { "显示 / 隐藏字幕条按键", "顯示 / 隱藏字幕條按鍵", "Show / hide bar key", "字幕バー表示キー", "자막 표시 키", "Touche barre", "Leistentaste", "Клавиша панели", "Tecla de barra", "مفتاح إظهار الشريط", "ปุ่มซ่อนแถบ", "Phím ẩn/hiện thanh", "Tasto barra", "Tecla de barra", "Klawisz paska" },
        { "录音模式", "錄音模式", "Recording mode", "録音モード", "녹음 모드", "Mode d'enregistrement", "Aufnahmemodus", "Режим записи", "Modo de grabación", "وضع التسجيل", "โหมดบันทึก", "Chế độ ghi âm", "Modalità registrazione", "Modo de gravação", "Tryb nagrywania" },
        { "按住说话", "按住說話", "Hold to talk", "押して話す", "눌러서 말하기", "Maintenir pour parler", "Zum Sprechen halten", "Удерживать для речи", "Mantener para hablar", "اضغط للتحدث", "กดค้างเพื่อพูด", "Giữ để nói", "Tieni premuto per parlare", "Manter para falar", "Przytrzymaj, aby mówić" },
        { "按下开始录音，再次按下结束录音并发送", "按下開始錄音，再次按下結束錄音並傳送", "Press to start, press again to stop and send", "押して録音開始、もう一度押して送信", "눌러 녹음 시작, 다시 눌러 전송", "Appuyer pour démarrer, rappuyer pour envoyer", "Drücken zum Start, erneut zum Senden", "Нажать для записи, ещё раз для отправки", "Pulsar para grabar, otra vez para enviar", "اضغط للبدء، واضغط مرة أخرى للإرسال", "กดเริ่มบันทึก กดอีกครั้งเพื่อส่ง", "Nhấn để ghi, nhấn lại để gửi", "Premi per iniziare, premi di nuovo per inviare", "Premir para gravar, premir outra vez para enviar", "Naciśnij, aby nagrać, naciśnij ponownie, aby wysłać" },
        { "弹幕速度（-7 最慢 · 0 默认 · 7 最快）", "彈幕速度（-7 最慢 · 0 預設 · 7 最快）", "Scroll speed (-7 slowest · 0 default · 7 fastest)", "スクロール速度（-7 最遅 · 0 標準 · 7 最速）", "스크롤 속도 (-7 느림 · 0 기본 · 7 빠름)", "Vitesse (-7 lente · 0 défaut · 7 rapide)", "Geschwindigkeit (-7 langsam · 0 Standard · 7 schnell)", "Скорость (-7 медленно · 0 обычная · 7 быстро)", "Velocidad (-7 lenta · 0 normal · 7 rápida)", "سرعة التمرير (-7 أبطأ · 0 افتراضي · 7 أسرع)", "ความเร็ว (-7 ช้า · 0 ปกติ · 7 เร็ว)", "Tốc độ (-7 chậm · 0 mặc định · 7 nhanh)", "Velocità (-7 lenta · 0 predefinita · 7 veloce)", "Velocidade (-7 lenta · 0 padrão · 7 rápida)", "Prędkość (-7 wolno · 0 domyślnie · 7 szybko)" },
        { "字幕条宽高（宽 400~3000 · 高 40~800）", "字幕條寬高（寬 400~3000 · 高 40~800）", "Bar size (w 400~3000 · h 40~800)", "バーサイズ（幅 400~3000 · 高 40~800）", "바 크기 (너비 400~3000 · 높이 40~800)", "Taille (l 400~3000 · h 40~800)", "Größe (B 400~3000 · H 40~800)", "Размер (ш 400~3000 · в 40~800)", "Tamaño (an 400~3000 · al 40~800)", "الحجم (عرض 400~3000 · ارتفاع 40~800)", "ขนาด (กว้าง 400~3000 · สูง 40~800)", "Kích thước (rộng 400~3000 · cao 40~800)", "Dimensione (l 400~3000 · h 40~800)", "Tamanho (l 400~3000 · a 40~800)", "Rozmiar (szer 400~3000 · wys 40~800)" },
        { "字体大小（50% ~ 1000%，100% 为默认）", "字體大小（50% ~ 1000%，100% 為預設）", "Font size (50% ~ 1000%, 100% default)", "文字サイズ（50% ~ 1000%、100% 標準）", "글자 크기 (50% ~ 1000%, 100% 기본)", "Taille du texte (50% ~ 1000%, 100% par défaut)", "Schriftgröße (50% ~ 1000%, 100% Standard)", "Размер шрифта (50% ~ 1000%, 100% обычный)", "Tamaño de letra (50% ~ 1000%, 100% normal)", "حجم الخط (50% ~ 1000%، 100% افتراضي)", "ขนาดตัวอักษร (50% ~ 1000%, 100% ปกติ)", "Cỡ chữ (50% ~ 1000%, 100% mặc định)", "Dimensione testo (50% ~ 1000%, 100% predefinito)", "Tamanho da letra (50% ~ 1000%, 100% padrão)", "Rozmiar czcionki (50% ~ 1000%, 100% domyślnie)" },
        { "字幕条透明度（0% ~ 100%）", "字幕條透明度（0% ~ 100%）", "Bar opacity (0% ~ 100%)", "バー透明度（0% ~ 100%）", "자막 투명도 (0% ~ 100%)", "Opacité (0% ~ 100%)", "Deckkraft (0% ~ 100%)", "Прозрачность (0% ~ 100%)", "Opacidad (0% ~ 100%)", "الشفافية (0% ~ 100%)", "ความโปร่งใส (0% ~ 100%)", "Độ trong suốt (0% ~ 100%)", "Opacità (0% ~ 100%)", "Opacidade (0% ~ 100%)", "Krycie (0% ~ 100%)" },
        { "字体颜色", "字體顏色", "Text color", "文字色", "글자색", "Couleur du texte", "Textfarbe", "Цвет текста", "Color del texto", "لون النص", "สีตัวอักษร", "Màu chữ", "Colore testo", "Cor do texto", "Kolor tekstu" },
        { "白色", "白色", "White", "白", "흰색", "Blanc", "Weiß", "Белый", "Blanco", "أبيض", "สีขาว", "Trắng", "Bianco", "Branco", "Biały" },
        { "黑色", "黑色", "Black", "黒", "검정", "Noir", "Schwarz", "Чёрный", "Negro", "أسود", "สีดำ", "Đen", "Nero", "Preto", "Czarny" },
        { "字体风格", "字體風格", "Font style", "書体", "글꼴", "Style de police", "Schriftschnitt", "Стиль шрифта", "Estilo de letra", "نمط الخط", "รูปแบบตัวอักษร", "Kiểu chữ", "Stile carattere", "Estilo da letra", "Styl czcionki" },
        { "黑体", "黑體", "Hei (smooth)", "ゴシック", "고딕", "Hei (lissé)", "Hei (glatt)", "Хэй (сглаж.)", "Hei (suave)", "Hei (ناعم)", "Hei (เรียบ)", "Hei (mượt)", "Hei (morbido)", "Hei (suave)", "Hei (gładki)" },
        { "像素体", "像素體", "Pixel", "ピクセル", "픽셀", "Pixel", "Pixel", "Пиксель", "Píxel", "بكسل", "พิกเซล", "Pixel", "Pixel", "Pixel", "Piksel" },
        { "语言", "語言", "Language", "言語", "언어", "Langue", "Sprache", "Язык", "Idioma", "اللغة", "ภาษา", "Ngôn ngữ", "Lingua", "Idioma", "Język" },
        { "保存", "儲存", "Save", "保存", "저장", "Enregistrer", "Speichern", "Сохранить", "Guardar", "حفظ", "บันทึก", "Lưu", "Salva", "Guardar", "Zapisz" },
        { "恢复默认", "恢復預設", "Defaults", "既定値に戻す", "기본값", "Par défaut", "Standard", "По умолчанию", "Predeterminados", "الافتراضي", "ค่าเริ่มต้น", "Mặc định", "Predefiniti", "Padrão", "Domyślne" },
        { "深度沟通控制台", "深度溝通控制台", "Deep Conversation Console", "深度コミュニケーション コンソール", "딥 커뮤니케이션 콘솔", "Console Deep Conversation", "Deep Conversation Konsole", "Консоль Deep Conversation", "Consola Deep Conversation", "وحدة تحكم Deep Conversation", "คอนโซล Deep Conversation", "Bảng điều khiển Deep Conversation", "Console Deep Conversation", "Consola Deep Conversation", "Konsola Deep Conversation" },
        { "截图保存路径", "截圖儲存路徑", "Screenshot folder", "スクリーンショット保存先", "스크린샷 저장 경로", "Dossier des captures", "Screenshot-Ordner", "Папка скриншотов", "Carpeta de capturas", "مجلد لقطات الشاشة", "โฟลเดอร์ภาพหน้าจอ", "Thư mục ảnh chụp", "Cartella screenshot", "Pasta de capturas", "Folder zrzutów ekranu" },
        { "选择截图保存的文件夹", "選擇截圖儲存的資料夾", "Choose a folder for screenshots", "スクリーンショットの保存先を選択", "스크린샷 저장 폴더 선택", "Choisir un dossier pour les captures", "Ordner für Screenshots wählen", "Выберите папку для скриншотов", "Elige una carpeta para las capturas", "اختر مجلدًا للقطات الشاشة", "เลือกโฟลเดอร์สำหรับภาพหน้าจอ", "Chọn thư mục lưu ảnh chụp", "Scegli una cartella per gli screenshot", "Escolha uma pasta para as capturas", "Wybierz folder na zrzuty ekranu" },
    };

    int LangIndex()
    {
        int i = Array.IndexOf(LangCodes, lang);
        return i < 0 ? 0 : i;
    }

    string T(int row) { return Tr[row, LangIndex()]; }

    static readonly string[] TitlePrefixes = { "深度沟通控制台", "深度溝通控制台", "Deep Conversation Console", "深度コミュニケーション コンソール", "딥 커뮤니케이션 콘솔", "Console Deep Conversation", "Deep Conversation Konsole", "Консоль Deep Conversation", "Consola Deep Conversation", "وحدة تحكم Deep Conversation", "คอนโซล Deep Conversation", "Bảng điều khiển Deep Conversation" };

    void ApplyLang()
    {
        Text = (LangIndex() == 0 || LangIndex() == 1) ? "Deep Conversation Console   " + T(19) : "Deep Conversation Console";
        t1.Text = T(0);
        t2.Text = T(1);
        t10.Text = T(2);
        t8.Text = T(3);
        t3.Text = T(6);
        t4.Text = T(7);
        t5.Text = T(8);
        t9.Text = T(9);
        t6.Text = T(10);
        t7.Text = T(13);
        tLang.Text = "Language 语言";   // 这一行固定双语，不跟随界面语言

        int ci = cbColor.SelectedIndex, fi = cbFace.SelectedIndex, mi = cbMode.SelectedIndex;
        cbColor.Items.Clear();
        cbColor.Items.Add(T(11));
        cbColor.Items.Add(T(12));
        cbColor.SelectedIndex = ci < 0 ? 0 : ci;
        cbColor.Invalidate();

        cbFace.Items.Clear();
        cbFace.Items.Add(T(14));
        cbFace.Items.Add(T(15));
        cbFace.SelectedIndex = fi < 0 ? 0 : fi;
        cbFace.Invalidate();

        cbMode.Items.Clear();
        cbMode.Items.Add(T(4));
        cbMode.Items.Add(T(5));
        cbMode.SelectedIndex = mi < 0 ? 0 : mi;
        cbMode.Invalidate();

        if (tShot != null) tShot.Text = T(20);
        btnSave.Text = T(17);
        btnReset.Text = T(18);
        RefreshLabels();
        Invalidate();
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
    internal static GraphicsPath Round(Rectangle r, int rad)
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

    void PickShotDir()
    {
        string init = (shotDir != "" && Directory.Exists(shotDir)) ? shotDir : "";
        SetForegroundWindow(Handle);
        string picked = FolderPicker.Show(IntPtr.Zero, T(21), init);
        if (picked != null && picked.Length > 0)
        {
            shotDir = picked;
            RefreshLabels();
        }
    }

    Button MakeButton(int x, int y, int w)
    {
        Button b = new Button();
        b.SetBounds(x, y, w, 34);
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.BackColor = T_Panel;
        b.ForeColor = T_Text;
        b.Cursor = Cursors.Hand;
        b.UseVisualStyleBackColor = false;
        bool hot = false, down = false;
        b.MouseEnter += delegate { hot = true; b.Invalidate(); };
        b.MouseLeave += delegate { hot = false; down = false; b.Invalidate(); };
        b.MouseDown += delegate { down = true; b.Invalidate(); };
        b.MouseUp += delegate { down = false; b.Invalidate(); };
        b.Paint += delegate(object s, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, b.Width - 1, b.Height - 1);
            using (GraphicsPath path = Round(r, 8))
            {
                Color fill = down ? T_PanelDown : (hot ? T_PanelHot : T_Panel);
                using (SolidBrush br = new SolidBrush(fill)) g.FillPath(br, path);
                Color bc = down ? T_Accent : (hot ? T_AccentSoft : T_Line);
                using (Pen pn = new Pen(bc, 1.2f)) g.DrawPath(pn, path);
            }
            TextRenderer.DrawText(g, b.Text, b.Font, new Rectangle(0, 0, b.Width, b.Height),
                b.Enabled ? T_Text : T_Dim,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        };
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
        if (btnToggle != null) btnToggle.Text = capturing == 3 ? "请按键…" : KeyName(vkToggle);
        if (btnPath != null)
        {
            string defDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), lang == "en" ? "Deep Conversation" : "深度沟通");
        btnPath.Text = shotDir == "" ? defDir : shotDir;
        }
    }

    void StartCapture(int which)
    {
        capturing = which;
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
                    RefreshLabels();
                    return (IntPtr)1;
                }
                // 修饰键不算，等真正的主键
                if (vk == 0x10 || vk == 0x11 || vk == 0x12 || vk == 0x5B || vk == 0x5C)
                    return CallNextHookEx(hookField, code, w, l);

                if (capturing == 1) vkShot = vk;
                else if (capturing == 3) vkToggle = vk;
                else vkVoice = vk;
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
            vkToggle = ReadInt(s, "toggle", vkToggle);
            shotDir = ReadStr(s, "shotDir", "").Replace("\\\\", "\\");
            speed = ReadInt(s, "speed", 0);
            int w = ReadInt(s, "w", uiW);
            int h = ReadInt(s, "h", uiH);
            if (w >= 400 && w <= 3000) uiW = w;
            if (h >= 40 && h <= 800) uiH = h;
            if (speed < -7) speed = -7;
            if (speed > 7) speed = 7;
            int f = ReadInt(s, "font", 100);
            if (f >= 50 && f <= 1000) numFont.Value = f;
            string lc = ReadStr(s, "lang", "zh");
            lang = Array.IndexOf(LangCodes, lc) >= 0 ? lc : DetectLang();
            cbLang.SelectedIndex = Array.IndexOf(LangCodes, lang);
            int av = ReadInt(s, "alpha", 100);   // 0~100
            if (av >= 0 && av <= 100) numAlpha.Value = av;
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
            int i4 = s.IndexOf("\"voiceMode\"");
            if (i4 >= 0)
            {
                int c4 = s.IndexOf(':', i4);
                if (c4 > 0)
                {
                    string v4 = s.Substring(c4 + 1).Trim();
                    voiceMode = v4.StartsWith("\"click") ? "click" : "hold";
                    cbMode.SelectedIndex = voiceMode == "click" ? 1 : 0;
                }
            }
        }
        catch { }
    }

    // 读字符串字段，返回不带引号的值
    static string ReadStr(string json, string key, string fallback)
    {
        int i = json.IndexOf("\"" + key + "\"");
        if (i < 0) return fallback;
        int c = json.IndexOf(':', i);
        if (c < 0) return fallback;
        int q1 = json.IndexOf('"', c + 1);
        if (q1 < 0) return fallback;
        int q2 = json.IndexOf('"', q1 + 1);
        if (q2 < 0) return fallback;
        return json.Substring(q1 + 1, q2 - q1 - 1);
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
        string s = "{\r\n  \"shot\": " + vkShot + ",\r\n  \"voice\": " + vkVoice + ",\r\n  \"toggle\": " + vkToggle + ",\r\n  \"speed\": " + (int)numSpeed.Value + ",\r\n  \"w\": " + (int)numW.Value + ",\r\n  \"h\": " + (int)numH.Value + ",\r\n  \"font\": " + (int)numFont.Value + ",\r\n  \"color\": \"" + textColor + "\",\r\n  \"face\": \"" + textFace + "\",\r\n  \"voiceMode\": \"" + voiceMode + "\",\r\n  \"alpha\": " + (int)numAlpha.Value + ",\r\n  \"lang\": \"" + lang + "\",\r\n  \"shotDir\": \"" + shotDir.Replace("\\", "\\\\") + "\"\r\n}\r\n";
        File.WriteAllText(cfgPath, s, new UTF8Encoding(false));
        RefreshLabels();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (hookField != IntPtr.Zero) UnhookWindowsHookEx(hookField);
        base.OnFormClosing(e);
    }

    [STAThread]
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (SolidBrush bgb = new SolidBrush(T_Bg)) g.FillRectangle(bgb, ClientRectangle);

        // 标题
        {
            string brand = "Deep Conversation Console";
            string eng = (LangIndex() == 0 || LangIndex() == 1) ? T(19) : "";
            string sig = "Design by AlphaSeventeen" + ((LangIndex() == 0 || LangIndex() == 1) ? "拾期" : "");
            int limit = Width - 90;
            float[] bSizes = new float[] { 10f, 9.5f, 9f, 8.5f, 8f };
            float[] sSizes = new float[] { 7f, 6.5f, 6f, 5.5f, 5f };
            bool done = false;
            for (int pass = 0; pass < 2 && !done; pass++)
            {
                bool withEng = (pass == 0) && eng.Length > 0;
                for (int bi = 0; bi < bSizes.Length && !done; bi++)
                {
                    for (int si = 0; si < sSizes.Length && !done; si++)
                    {
                        using (Font fT = new Font("微软雅黑", bSizes[bi], FontStyle.Bold))
                        using (Font fS = new Font("微软雅黑", sSizes[si]))
                        {
                            int bw = TextRenderer.MeasureText(g, brand, fT, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width;
                            int engW = withEng ? TextRenderer.MeasureText(g, eng, fS, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width : 0;
                            int sigW = TextRenderer.MeasureText(g, sig, fS, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width;
                            int total = 20 + bw + 8 + (withEng ? engW + 12 : 0) + sigW;
                            if (total > limit) continue;
                            TextRenderer.DrawText(g, brand, fT, new Point(20, 8), T_Text, TextFormatFlags.NoPadding);
                            int x = 20 + bw + 8;
                            if (withEng)
                            {
                                TextRenderer.DrawText(g, eng, fS, new Point(x, 13), T_Dim, TextFormatFlags.NoPadding);
                                x += engW + 12;
                            }
                            TextRenderer.DrawText(g, sig, fS, new Point(x, 13), T_Dim, TextFormatFlags.NoPadding);
                            done = true;
                        }
                    }
                }
            }
        }
        // 顶栏分隔与渐变色带
        using (LinearGradientBrush lb = new LinearGradientBrush(new Point(0, 35), new Point(520, 35),
            Color.FromArgb(78, 205, 196), Color.FromArgb(160, 120, 230)))
        using (Pen gp = new Pen(lb, 2f)) g.DrawLine(gp, 12, 35, Width - 12, 35);

        // 两个窗口按钮
        DrawGlyph(g, Width - 66, 0, false);
        DrawGlyph(g, Width - 34, 0, true);

        // 外框
        using (GraphicsPath path = Round(new Rectangle(0, 0, Width - 1, Height - 1), 10))
        using (Pen pn = new Pen(T_Line, 1.4f)) g.DrawPath(pn, path);
    }

    void DrawGlyph(Graphics g, int x, int y, bool close)
    {
        bool hot = (close && hotGlyph == 2) || (!close && hotGlyph == 1);
        Rectangle r = new Rectangle(x, y, 32, 36);
        if (hot)
        {
            using (SolidBrush bb = new SolidBrush(close ? Color.FromArgb(180, 62, 62) : T_PanelHot)) g.FillRectangle(bb, r);
        }
        using (Pen pn = new Pen(close ? (hot ? Color.White : T_Dim) : (hot ? Color.White : T_Dim), 1.6f))
        {
            int cx = r.X + 16, cy = r.Y + 18;
            if (close) { g.DrawLine(pn, cx - 5, cy - 5, cx + 5, cy + 5); g.DrawLine(pn, cx + 5, cy - 5, cx - 5, cy + 5); }
            else { g.DrawLine(pn, cx - 6, cy + 1, cx + 6, cy + 1); }
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        int g2 = 0;
        if (e.Y < 36)
        {
            if (e.X >= Width - 34) g2 = 2;
            else if (e.X >= Width - 66) g2 = 1;
        }
        if (g2 != hotGlyph) { hotGlyph = g2; Invalidate(new Rectangle(Width - 70, 0, 70, 36)); }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        if (hotGlyph != 0) { hotGlyph = 0; Invalidate(new Rectangle(Width - 70, 0, 70, 36)); }
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && e.Y < 36)
        {
            if (e.X >= Width - 34) { Close(); return; }
            if (e.X >= Width - 66) { WindowState = FormWindowState.Minimized; return; }
            ReleaseCapture();
            SendMessage(Handle, 0x00A1, (IntPtr)2, IntPtr.Zero);
            return;
        }
        base.OnMouseDown(e);
    }
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.Run(new ConsoleApp());
    }
}

// ── 自绘控件：数值步进器与选项切换器（控制台视觉统一） ─────────────
class Stepper : Control
{
    public decimal Minimum = 0, Maximum = 100, Increment = 1;
    public BorderStyle BorderStyle { get; set; }
    public event EventHandler ValueChanged;

    decimal v = 0;
    TextBox box;
    bool syncing;

    public decimal Value
    {
        get { return v; }
        set
        {
            decimal nv = value;
            if (nv < Minimum) nv = Minimum;
            if (nv > Maximum) nv = Maximum;
            if (nv == v && box != null) return;
            v = nv;
            SyncBox();
            Invalidate();
            if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
        }
    }

    public Stepper()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Height = 26;
        Cursor = Cursors.IBeam;

        box = new TextBox();
        box.BorderStyle = BorderStyle.None;
        box.BackColor = Color.FromArgb(22, 26, 33);
        box.ForeColor = Color.FromArgb(230, 235, 242);
        box.TextAlign = HorizontalAlignment.Left;
        box.Text = "0";
        box.KeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; CommitBox(); }
            else if (e.KeyCode == Keys.Escape) { SyncBox(); }
            else if (e.KeyCode == Keys.Up) { e.SuppressKeyPress = true; Step(+1); }
            else if (e.KeyCode == Keys.Down) { e.SuppressKeyPress = true; Step(-1); }
        };
        box.KeyPress += delegate(object s, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && e.KeyChar != '-') e.Handled = true;
        };
        box.LostFocus += delegate { CommitBox(); };
        Controls.Add(box);
    }

    void SyncBox()
    {
        if (box == null) return;
        syncing = true;
        box.Text = ((long)v).ToString();
        syncing = false;
    }

    void CommitBox()
    {
        if (syncing) return;
        decimal nv;
        if (!decimal.TryParse(box.Text.Trim(), out nv)) { SyncBox(); return; }
        Value = nv;
        SyncBox();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        if (box != null) box.Font = Font;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (box == null) return;
        box.SetBounds(11, Math.Max(1, (Height - box.PreferredHeight) / 2), Math.Max(20, Width - 22), box.PreferredHeight);
    }

    void Step(int dir)
    {
        decimal nv = v + dir * Increment;
        if (nv < Minimum) nv = Minimum;
        if (nv > Maximum) nv = Maximum;
        if (nv != v) Value = nv;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (GraphicsPath path = ConsoleApp.Round(r, 7))
        {
            using (SolidBrush br = new SolidBrush(Color.FromArgb(22, 26, 33))) g.FillPath(br, path);
            using (Pen pn = new Pen(Color.FromArgb(40, 47, 58), 1.2f)) g.DrawPath(pn, path);
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        Step(e.Delta > 0 ? 1 : -1);
        base.OnMouseWheel(e);
    }
}

class Chips : Control
{
    public System.Collections.ArrayList Items = new System.Collections.ArrayList();
    public ComboBoxStyle DropDownStyle { get; set; }
    public FlatStyle FlatStyle { get; set; }
    public event EventHandler SelectedIndexChanged;

    int idx = -1;
    public int SelectedIndex
    {
        get { return idx; }
        set
        {
            int v = value;
            if (v < -1) v = -1;
            if (v >= Items.Count) v = Items.Count - 1;
            idx = v; Invalidate(); if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
        }
    }

    public Chips()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
        Height = 26;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (GraphicsPath path = ConsoleApp.Round(r, 7))
        {
            using (SolidBrush br = new SolidBrush(Color.FromArgb(22, 26, 33))) g.FillPath(br, path);
            using (Pen pn = new Pen(Color.FromArgb(40, 47, 58), 1.2f)) g.DrawPath(pn, path);
        }
        string s = (idx >= 0 && idx < Items.Count) ? Items[idx].ToString() : "";
        TextRenderer.DrawText(g, s, Font, new Rectangle(12, 0, Width - 44, Height),
            Color.FromArgb(230, 235, 242), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        using (Pen pn = new Pen(Color.FromArgb(138, 148, 160), 1.6f))
        {
            int cx = Width - 20, cy = Height / 2;
            g.DrawLine(pn, cx - 4, cy - 2, cx, cy + 2);
            g.DrawLine(pn, cx, cy + 2, cx + 4, cy - 2);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (Items.Count == 0) { base.OnMouseDown(e); return; }
        if (tdd != null) ClosePopup();
        else OpenPopup();
        base.OnMouseDown(e);
    }

    ToolStripDropDown tdd;
    int popHot = -1;

    void OpenPopup()
    {
        if (tdd != null) { tdd.Close(); tdd = null; }
        const int rowH = 28;
        ListBox lb = new ListBox();
        lb.BorderStyle = BorderStyle.None;
        lb.DrawMode = DrawMode.OwnerDrawFixed;
        lb.ItemHeight = rowH;
        lb.IntegralHeight = false;
        lb.BackColor = Color.FromArgb(22, 26, 33);
        lb.ForeColor = Color.FromArgb(230, 235, 242);
        lb.Font = Font;
        for (int i = 0; i < Items.Count; i++) lb.Items.Add(Items[i].ToString());
        lb.SelectedIndex = idx;
        lb.Width = Width;
        lb.Height = Math.Min(Items.Count, 16) * rowH + 4;
        lb.DrawItem += delegate(object s2, DrawItemEventArgs e2)
        {
            bool hot = (e2.State & DrawItemState.Selected) != 0;
            using (SolidBrush bg = new SolidBrush(hot ? Color.FromArgb(31, 37, 47) : Color.FromArgb(22, 26, 33)))
                e2.Graphics.FillRectangle(bg, e2.Bounds);
            Color fc = e2.Index == idx ? Color.FromArgb(78, 205, 196) : Color.FromArgb(230, 235, 242);
            TextRenderer.DrawText(e2.Graphics, lb.Items[e2.Index].ToString(), Font,
                new Rectangle(e2.Bounds.X + 10, e2.Bounds.Y, e2.Bounds.Width - 12, e2.Bounds.Height), fc,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        };
        lb.Click += delegate
        {
            if (lb.SelectedIndex >= 0) SelectedIndex = lb.SelectedIndex;
            if (tdd != null) tdd.Close();
        };

        ToolStripControlHost host = new ToolStripControlHost(lb);
        host.Margin = Padding.Empty;
        host.Padding = Padding.Empty;
        host.AutoSize = false;
        host.Size = lb.Size;

        tdd = new ToolStripDropDown();
        tdd.Padding = new Padding(1);
        tdd.Margin = Padding.Empty;
        tdd.AutoSize = false;
        tdd.DropShadowEnabled = false;
        tdd.BackColor = Color.FromArgb(52, 116, 112);
        tdd.Items.Add(host);
        tdd.Size = new Size(lb.Width + 2, lb.Height + 2);
        int below = Screen.FromControl(this).WorkingArea.Bottom - PointToScreen(new Point(0, Height + 2)).Y;
        tdd.Show(this, below >= tdd.Height ? new Point(0, Height + 2) : new Point(0, -tdd.Height - 2));
    }
    void ClosePopup()
    {
        if (tdd != null) { tdd.Close(); tdd = null; }
        popHot = -1;
    }
    void PaintPopup(Graphics g, int rowH)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (GraphicsPath path = ConsoleApp.Round(r, 8))
        {
            using (SolidBrush br = new SolidBrush(Color.FromArgb(22, 26, 33))) g.FillPath(br, path);
            using (Pen pn = new Pen(Color.FromArgb(52, 116, 112), 1.2f)) g.DrawPath(pn, path);
        }
        for (int i = 0; i < Items.Count; i++)
        {
            Rectangle ir = new Rectangle(4, 4 + i * rowH, Width - 8, rowH - 2);
            if (i == popHot)
            {
                using (GraphicsPath ip = ConsoleApp.Round(ir, 6))
                using (SolidBrush hb = new SolidBrush(Color.FromArgb(31, 37, 47))) g.FillPath(hb, ip);
            }
            Color fc = i == idx ? Color.FromArgb(78, 205, 196) : Color.FromArgb(230, 235, 242);
            TextRenderer.DrawText(g, Items[i].ToString(), Font, new Rectangle(ir.X + 10, ir.Y, ir.Width - 12, ir.Height), fc,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }
}


public static class FolderPicker
{
    [ComImport, Guid("42f85136-db7e-439c-85f1-e4075d135fc8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFileDialog
    {
        [PreserveSig] int Show(IntPtr parent);
        void SetFileTypes(uint c, IntPtr rg);
        void SetFileTypeIndex(uint i);
        void GetFileTypeIndex(out uint i);
        void Advise(IntPtr p, out uint c);
        void Unadvise(uint c);
        void SetOptions(uint f);
        void GetOptions(out uint f);
        void SetDefaultFolder(IShellItem p);
        void SetFolder(IShellItem p);
        void GetFolder(out IShellItem p);
        void GetCurrentSelection(out IShellItem p);
        void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string n);
        void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string n);
        void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string t);
        void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string t);
        void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string t);
        void GetResult(out IShellItem p);
        void AddPlace(IShellItem p, int fdap);
        void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string e);
        void Close(int hr);
        void SetClientGuid(ref Guid g);
        void ClearClientData();
        void SetFilter(IntPtr f);
    }

    const uint FOS_PICKFOLDERS = 0x20;
    const uint FOS_FORCEFILESYSTEM = 0x40;
    const uint FOS_PATHMUSTEXIST = 0x800;
    const uint SIGDN_FILESYSPATH = 0x80058000;

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void SHCreateItemFromParsingName(string name, IntPtr bind, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out IShellItem item);

    public static string Show(IntPtr owner, string title, string initial)
    {
        Type t = Type.GetTypeFromCLSID(new Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7"));
        IFileDialog dlg = (IFileDialog)Activator.CreateInstance(t);
        try
        {
            uint opts;
            dlg.GetOptions(out opts);
            dlg.SetOptions(opts | FOS_PICKFOLDERS | FOS_FORCEFILESYSTEM | FOS_PATHMUSTEXIST);
            if (!string.IsNullOrEmpty(title)) dlg.SetTitle(title);
            if (!string.IsNullOrEmpty(initial) && System.IO.Directory.Exists(initial))
            {
                try
                {
                    IShellItem item = null;
                    Guid iid = typeof(IShellItem).GUID;
                    SHCreateItemFromParsingName(initial, IntPtr.Zero, ref iid, out item);
                    if (item != null) dlg.SetFolder(item);
                }
                catch { }
            }
            int hr = dlg.Show(owner);
            if (hr != 0) return null;
            IShellItem res;
            dlg.GetResult(out res);
            if (res == null) return null;
            IntPtr p;
            res.GetDisplayName(SIGDN_FILESYSPATH, out p);
            string path = Marshal.PtrToStringUni(p);
            Marshal.FreeCoTaskMem(p);
            return path;
        }
        finally
        {
            if (dlg != null) Marshal.ReleaseComObject(dlg);
        }
    }
}

[ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IShellItem
{
    void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
    void GetParent(out IShellItem ppsi);
    void GetDisplayName(uint sigdnName, out IntPtr ppszName);
    void GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);
    void Compare(IShellItem psi, uint hint, out int piOrder);
}

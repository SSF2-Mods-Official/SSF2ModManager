using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

internal static class Program
{
    private const string Caption = "SSF2 Test Build — Check for Updates";
    private const string WindowClassName = "SSF2TesterUpdaterWindow";

    private const int IdStatusLabel = 101;
    private const int IdProgressBar = 102;
    private const int IdChangelogEdit = 103;
    private const int IdPrimaryBtn = 104;
    private const int IdCloseBtn = 105;

    private const uint WmCreate = 0x0001;
    private const uint WmDestroy = 0x0002;
    private const uint WmCommand = 0x0111;
    private const uint WmSetFont = 0x0030;
    private const uint WmAppUpdate = 0x8001;
    private const uint EmSetTextEx = 0x0400 + 97;
    private const uint EmSetBkGndColor = 0x0400 + 67;

    private const uint WsOverlapped = 0x00000000;
    private const uint WsCaption = 0x00C00000;
    private const uint WsSysMenu = 0x00080000;
    private const uint WsMinimizeBox = 0x00020000;
    private const uint WsVisible = 0x10000000;
    private const uint WsChild = 0x40000000;
    private const uint WsTabStop = 0x00010000;
    private const uint WsVScroll = 0x00200000;
    private const uint WsBorder = 0x00800000;

    private const uint EsLeft = 0x0000;
    private const uint EsMultiline = 0x0004;
    private const uint EsAutoVScroll = 0x0040;
    private const uint EsReadOnly = 0x0800;

    private const uint BsDefPushButton = 0x0001;
    private const uint BsPushButton = 0x0000;

    private const uint PbsMarquee = 0x08;
    private const uint PbmSetRange32 = 0x0406;
    private const uint PbmSetPos = 0x0402;
    private const uint PbmSetMarquee = 0x040A;

    private const int GwlStyle = -16;
    private const int SwShow = 5;
    private const uint IccProgressClass = 0x00000020;

    private static readonly string[] TargetProcessNames =
    {
        "SSF2ModManager",
        "SSF2",
        "adl",
        "Ssf2DebugHost"
    };

    private static readonly Regex PercentRegex = new(@"(\d{1,3})%", RegexOptions.Compiled);

    private static IntPtr _hwndMain;
    private static IntPtr _hwndStatus;
    private static IntPtr _hwndProgress;
    private static IntPtr _hwndLog;
    private static IntPtr _hwndPrimary;
    private static IntPtr _hwndClose;
    private static IntPtr _font;

    private static string _repo = "";
    private static string? _git;
    private static bool _busy;
    private static bool _updateAvailable;
    private static bool _updateCompleted;

    private static readonly object _uiLock = new();
    private static string _pendingStatus = "";
    private static string _pendingLog = "";
    private static int _pendingPercent = -1;
    private static bool _pendingMarquee = true;
    private static string _pendingPrimaryText = "Update Now";
    private static bool _pendingPrimaryEnabled;
    private static bool _pendingCloseEnabled = true;

    [StructLayout(LayoutKind.Sequential)]
    private struct InitCommonControlsExStruct
    {
        public int dwSize;
        public uint dwICC;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WndClassEx
    {
        public int cbSize;
        public uint style;
        public IntPtr lpfnWndProc;
        public int cbClsExtra;
        public int cbWndExtra;
        public IntPtr hInstance;
        public IntPtr hIcon;
        public IntPtr hCursor;
        public IntPtr hbrBackground;
        public string? lpszMenuName;
        public string lpszClassName;
        public IntPtr hIconSm;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Msg
    {
        public IntPtr hwnd;
        public uint message;
        public IntPtr wParam;
        public IntPtr lParam;
        public uint time;
        public int ptX;
        public int ptY;
    }

    private delegate IntPtr WndProcDelegate(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    private static WndProcDelegate? _wndProcKeepAlive;

    private static bool _isRichEdit;

    [StructLayout(LayoutKind.Sequential)]
    private struct SetTextEx
    {
        public uint flags;
        public uint codepage;
    }

    [DllImport("comctl32.dll", SetLastError = true)]
    private static extern bool InitCommonControlsEx(ref InitCommonControlsExStruct lpInitCtrls);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr LoadLibraryW(string lpLibFileName);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandleW(string? lpModuleName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessageW(IntPtr hWnd, uint msg, ref SetTextEx wParam, byte[] lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern ushort RegisterClassExW(ref WndClassEx lpwcx);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateWindowExW(
        uint dwExStyle, string lpClassName, string lpWindowName, uint dwStyle,
        int x, int y, int nWidth, int nHeight,
        IntPtr hWndParent, IntPtr hMenu, IntPtr hInstance, IntPtr lpParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr DefWindowProcW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool UpdateWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int GetMessageW(out Msg lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

    [DllImport("user32.dll")]
    private static extern bool TranslateMessage(ref Msg lpMsg);

    [DllImport("user32.dll")]
    private static extern IntPtr DispatchMessageW(ref Msg lpMsg);

    [DllImport("user32.dll")]
    private static extern void PostQuitMessage(int nExitCode);

    [DllImport("user32.dll")]
    private static extern bool PostMessageW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessageW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool SetWindowTextW(IntPtr hWnd, string lpString);

    [DllImport("user32.dll")]
    private static extern bool EnableWindow(IntPtr hWnd, bool bEnable);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    [DllImport("user32.dll")]
    private static extern uint GetWindowLongW(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    private static extern uint SetWindowLongW(IntPtr hWnd, int nIndex, uint dwNewLong);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr LoadCursorW(IntPtr hInstance, IntPtr lpCursorName);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateFontW(
        int nHeight, int nWidth, int nEscapement, int nOrientation, int fnWeight,
        uint fdwItalic, uint fdwUnderline, uint fdwStrikeOut, uint fdwCharSet,
        uint fdwOutputPrecision, uint fdwClipPrecision, uint fdwQuality, uint fdwPitchAndFamily,
        string lpszFace);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

    [STAThread]
    private static int Main(string[] args)
    {
        var repo = RepoRoot(args);
        if (repo == null)
        {
            MessageBoxW(IntPtr.Zero, "This update check has to stay in the test build folder.", Caption, 0x30u);
            return 1;
        }

        if (!args.Contains("--from-temp"))
        {
            var temp = Path.Combine(Path.GetTempPath(), "ssf2-check-updates.exe");
            File.Copy(Environment.ProcessPath!, temp, overwrite: true);
            var again = new ProcessStartInfo(temp) { UseShellExecute = false };
            again.ArgumentList.Add("--from-temp");
            again.ArgumentList.Add(repo);
            Process.Start(again);
            return 0;
        }

        _repo = repo;

        var icc = new InitCommonControlsExStruct
        {
            dwSize = Marshal.SizeOf<InitCommonControlsExStruct>(),
            dwICC = IccProgressClass
        };
        InitCommonControlsEx(ref icc);

        var hInstance = GetModuleHandleW(null);
        _wndProcKeepAlive = WndProc;
        var wc = new WndClassEx
        {
            cbSize = Marshal.SizeOf<WndClassEx>(),
            lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_wndProcKeepAlive),
            hInstance = hInstance,
            hCursor = LoadCursorW(IntPtr.Zero, (IntPtr)32512),
            hbrBackground = (IntPtr)(15 + 1), // COLOR_3DFACE + 1
            lpszClassName = WindowClassName
        };
        RegisterClassExW(ref wc);

        const int winW = 620;
        const int winH = 440;
        var screenW = GetSystemMetrics(0);
        var screenH = GetSystemMetrics(1);
        var x = Math.Max(40, (screenW - winW) / 2);
        var y = Math.Max(40, (screenH - winH) / 2);

        _hwndMain = CreateWindowExW(
            0,
            WindowClassName,
            Caption,
            WsOverlapped | WsCaption | WsSysMenu | WsMinimizeBox | WsVisible,
            x, y, winW, winH,
            IntPtr.Zero, IntPtr.Zero, hInstance, IntPtr.Zero);

        if (_hwndMain == IntPtr.Zero)
            return 1;

        ShowWindow(_hwndMain, SwShow);
        UpdateWindow(_hwndMain);

        Task.Run(CheckUpdatesWorker);

        while (GetMessageW(out var msg, IntPtr.Zero, 0, 0) > 0)
        {
            TranslateMessage(ref msg);
            DispatchMessageW(ref msg);
        }

        if (_font != IntPtr.Zero)
            DeleteObject(_font);
        return 0;
    }

    private static IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        switch (msg)
        {
            case WmCreate:
            {
                var hInst = GetModuleHandleW(null);
                _font = CreateFontW(-14, 0, 0, 0, 400, 0, 0, 0, 1, 0, 0, 5, 0, "Segoe UI");

                _hwndStatus = CreateWindowExW(
                    0, "STATIC", "Checking for updates...",
                    WsChild | WsVisible,
                    16, 14, 572, 22,
                    hWnd, (IntPtr)IdStatusLabel, hInst, IntPtr.Zero);

                _hwndProgress = CreateWindowExW(
                    0, "msctls_progress32", "",
                    WsChild | WsVisible | PbsMarquee,
                    16, 42, 572, 20,
                    hWnd, (IntPtr)IdProgressBar, hInst, IntPtr.Zero);
                SendMessageW(_hwndProgress, PbmSetRange32, IntPtr.Zero, (IntPtr)100);
                SendMessageW(_hwndProgress, PbmSetMarquee, (IntPtr)1, (IntPtr)30);

                _isRichEdit = LoadLibraryW("msftedit.dll") != IntPtr.Zero;
                _hwndLog = CreateWindowExW(
                    0x00000200, // WS_EX_CLIENTEDGE
                    _isRichEdit ? "RICHEDIT50W" : "EDIT", "",
                    WsChild | WsVisible | WsVScroll | WsBorder | EsLeft | EsMultiline | EsAutoVScroll | EsReadOnly,
                    16, 74, 572, 276,
                    hWnd, (IntPtr)IdChangelogEdit, hInst, IntPtr.Zero);
                if (_isRichEdit && _hwndLog != IntPtr.Zero)
                    SendMessageW(_hwndLog, EmSetBkGndColor, IntPtr.Zero, (IntPtr)0x00FFFFFF);

                _hwndPrimary = CreateWindowExW(
                    0, "BUTTON", "Checking...",
                    WsChild | WsVisible | WsTabStop | BsDefPushButton,
                    316, 362, 176, 30,
                    hWnd, (IntPtr)IdPrimaryBtn, hInst, IntPtr.Zero);
                EnableWindow(_hwndPrimary, false);

                _hwndClose = CreateWindowExW(
                    0, "BUTTON", "Close",
                    WsChild | WsVisible | WsTabStop | BsPushButton,
                    500, 362, 88, 30,
                    hWnd, (IntPtr)IdCloseBtn, hInst, IntPtr.Zero);

                foreach (var ctl in new[] { _hwndStatus, _hwndLog, _hwndPrimary, _hwndClose })
                    SendMessageW(ctl, WmSetFont, _font, (IntPtr)1);
                return IntPtr.Zero;
            }

            case WmAppUpdate:
                ApplyUiSnapshot();
                return IntPtr.Zero;

            case WmCommand:
            {
                var id = (int)(wParam.ToInt64() & 0xFFFF);
                if (id == IdCloseBtn && !_busy)
                {
                    PostQuitMessage(0);
                    return IntPtr.Zero;
                }
                if (id == IdPrimaryBtn && !_busy)
                {
                    if (_updateCompleted || !_updateAvailable)
                    {
                        LaunchModManager();
                        PostQuitMessage(0);
                    }
                    else
                    {
                        _busy = true;
                        Task.Run(InstallUpdateWorker);
                    }
                    return IntPtr.Zero;
                }
                break;
            }

            case WmDestroy:
                PostQuitMessage(0);
                return IntPtr.Zero;
        }
        return DefWindowProcW(hWnd, msg, wParam, lParam);
    }

    private static void PostUi(
        string status,
        string? logText = null,
        int? percent = null,
        bool? marquee = null,
        string? primaryText = null,
        bool? primaryEnabled = null,
        bool? closeEnabled = null)
    {
        lock (_uiLock)
        {
            _pendingStatus = status;
            if (logText != null) _pendingLog = logText;
            if (percent.HasValue) _pendingPercent = Math.Clamp(percent.Value, 0, 100);
            if (marquee.HasValue) _pendingMarquee = marquee.Value;
            if (primaryText != null) _pendingPrimaryText = primaryText;
            if (primaryEnabled.HasValue) _pendingPrimaryEnabled = primaryEnabled.Value;
            if (closeEnabled.HasValue) _pendingCloseEnabled = closeEnabled.Value;
        }
        if (_hwndMain != IntPtr.Zero)
            PostMessageW(_hwndMain, WmAppUpdate, IntPtr.Zero, IntPtr.Zero);
    }

    private static void ApplyUiSnapshot()
    {
        string status, log, primaryText;
        int percent;
        bool marquee, primaryEnabled, closeEnabled;
        lock (_uiLock)
        {
            status = _pendingStatus;
            log = _pendingLog;
            percent = _pendingPercent;
            marquee = _pendingMarquee;
            primaryText = _pendingPrimaryText;
            primaryEnabled = _pendingPrimaryEnabled;
            closeEnabled = _pendingCloseEnabled;
        }

        SetWindowTextW(_hwndStatus, status);
        SetLogContent(log);
        SetWindowTextW(_hwndPrimary, primaryText);
        EnableWindow(_hwndPrimary, primaryEnabled);
        EnableWindow(_hwndClose, closeEnabled);

        var style = GetWindowLongW(_hwndProgress, GwlStyle);
        if (marquee)
        {
            if ((style & PbsMarquee) == 0)
                SetWindowLongW(_hwndProgress, GwlStyle, style | PbsMarquee);
            SendMessageW(_hwndProgress, PbmSetMarquee, (IntPtr)1, (IntPtr)30);
        }
        else
        {
            if ((style & PbsMarquee) != 0)
            {
                SendMessageW(_hwndProgress, PbmSetMarquee, IntPtr.Zero, IntPtr.Zero);
                SetWindowLongW(_hwndProgress, GwlStyle, style & ~PbsMarquee);
            }
            if (percent >= 0)
                SendMessageW(_hwndProgress, PbmSetPos, (IntPtr)percent, IntPtr.Zero);
        }
    }

    private static void SetLogContent(string text)
    {
        if (_isRichEdit && text.StartsWith("{\\rtf", StringComparison.Ordinal))
        {
            var st = new SetTextEx { flags = 0, codepage = 65001 }; // CP_UTF8
            var raw = Encoding.UTF8.GetBytes(text + "\0");
            SendMessageW(_hwndLog, EmSetTextEx, ref st, raw);
            return;
        }

        // Plain text fallback (strip RTF if RichEdit isn't loaded)
        SetWindowTextW(_hwndLog, text.Replace("\r\n", "\n").Replace("\n", "\r\n"));
    }

    private static string BuildChangelogRtf(string heading, string rawGitLog, string? footerNote)
    {
        if (!_isRichEdit)
        {
            var plain = new StringBuilder();
            plain.AppendLine(heading);
            plain.AppendLine(new string('-', Math.Min(48, heading.Length)));
            foreach (var rec in (rawGitLog ?? "").Split('\x1e', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = rec.Trim().Split('\x1f');
                if (parts.Length < 3) continue;
                var pSubj = StripBom(parts[2]);
                plain.AppendLine($"* {pSubj} ({parts[1].Trim()} | {parts[0].Trim()})");
                if (parts.Length >= 4 && !string.IsNullOrWhiteSpace(parts[3]))
                {
                    foreach (var line in parts[3].Split('\n', StringSplitOptions.RemoveEmptyEntries))
                        plain.AppendLine($"    {StripBom(line)}");
                }
            }
            if (!string.IsNullOrWhiteSpace(footerNote))
            {
                plain.AppendLine();
                plain.AppendLine(footerNote);
            }
            return plain.ToString();
        }

        var rtf = new StringBuilder();
        rtf.Append(@"{\rtf1\ansi\deff0{\fonttbl{\f0 Segoe UI;}}");
        rtf.Append(@"{\colortbl;\red25\green25\blue28;\red110\green115\blue125;\red0\green102\blue204;}");
        rtf.Append(@"\viewkind4\uc1\pard\cf1\f0\fs22\b ");
        rtf.Append(EscapeRtf(heading));
        rtf.Append(@"\b0\fs19\par\pard\sa60\par");

        var records = (rawGitLog ?? "").Split('\x1e', StringSplitOptions.RemoveEmptyEntries);
        if (records.Length == 0)
        {
            rtf.Append(@"\cf2 No commit history found.\cf1\par");
        }
        else
        {
            foreach (var rec in records)
            {
                var parts = rec.Trim().Split('\x1f');
                if (parts.Length < 3)
                    continue;
                var hash = parts[0].Trim();
                var date = parts[1].Trim();
                var subj = StripBom(parts[2]);
                var body = parts.Length >= 4 ? StripBom(parts[3]) : "";

                rtf.Append(@"\pard\sa20\cf1\b ");
                rtf.Append(EscapeRtf(subj));
                rtf.Append(@"\b0  \cf2\fs17 (");
                rtf.Append(EscapeRtf(date));
                rtf.Append(@" \u8226? ");
                rtf.Append(EscapeRtf(hash));
                rtf.Append(@")\cf1\fs19\par");

                if (!string.IsNullOrWhiteSpace(body))
                {
                    foreach (var rawLine in body.Split('\n'))
                    {
                        var line = rawLine.Trim();
                        if (string.IsNullOrWhiteSpace(line))
                            continue;
                        if (line.StartsWith("- ", StringComparison.Ordinal) || line.StartsWith("* ", StringComparison.Ordinal))
                        {
                            line = line[2..].Trim();
                            rtf.Append(@"\pard\li240\sa20\cf1 \u8226?  ");
                        }
                        else
                        {
                            rtf.Append(@"\pard\li240\sa20\cf2 ");
                        }
                        rtf.Append(EscapeRtf(line));
                        rtf.Append(@"\par");
                    }
                }
                rtf.Append(@"\pard\sa60\par");
            }
        }

        if (!string.IsNullOrWhiteSpace(footerNote))
        {
            rtf.Append(@"\pard\sa40\cf3\b Note: \b0\cf1 ");
            rtf.Append(EscapeRtf(footerNote).Replace("\n", @"\line "));
            rtf.Append(@"\par");
        }

        rtf.Append('}');
        return rtf.ToString();
    }

    private static string StripBom(string s)
    {
        var t = (s ?? "").Trim();
        while (t.StartsWith('\uFEFF') || t.StartsWith("\u00EF\u00BB\u00BF", StringComparison.Ordinal))
        {
            t = t.StartsWith('\uFEFF') ? t[1..].TrimStart() : t[3..].TrimStart();
        }
        return t;
    }

    private static string EscapeRtf(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var ch in s)
        {
            if (ch == '\\') sb.Append(@"\\");
            else if (ch == '{') sb.Append(@"\{");
            else if (ch == '}') sb.Append(@"\}");
            else if (ch == '\r') { }
            else if (ch == '\n') sb.Append(@"\line ");
            else if (ch > 127) sb.Append($@"\u{(int)ch}?");
            else sb.Append(ch);
        }
        return sb.ToString();
    }

    private static void CheckUpdatesWorker()
    {
        _busy = true;
        try
        {
            _git = FindGit();
            if (_git == null)
            {
                PostUi(
                    "GitHub Desktop / Git is not installed.",
                    "Install GitHub Desktop, sign in with the GitHub account invited to this test, then run Check for Updates again.\n\nhttps://desktop.github.com",
                    percent: 0, marquee: false, primaryText: "Close", primaryEnabled: false, closeEnabled: true);
                return;
            }

            if (Run(_git, _repo, "rev-parse", "--abbrev-ref", "@{u}") == null)
            {
                PostUi(
                    "Folder is not connected to GitHub.",
                    "This folder is not connected to the GitHub test repository yet.",
                    percent: 0, marquee: false, primaryText: "Close", primaryEnabled: false, closeEnabled: true);
                return;
            }

            PostUi("Checking GitHub for the latest test build...", "Fetching latest commit info from origin...",
                marquee: true, primaryText: "Checking...", primaryEnabled: false, closeEnabled: true);

            var fetched = RunWithProgress(_git, _repo, out _, line =>
            {
                var pct = ParsePercent(line);
                if (pct.HasValue)
                    PostUi($"Downloading update metadata... {pct.Value}%", percent: pct.Value, marquee: false);
            }, "fetch", "--progress", "origin");

            if (fetched == null)
            {
                PostUi(
                    "Could not reach GitHub.",
                    "GitHub did not let this folder download updates.\nOpen GitHub Desktop, sign in with the invited account, then try again.",
                    percent: 0, marquee: false, primaryText: "Close", primaryEnabled: false, closeEnabled: true);
                return;
            }

            var local = Run(_git, _repo, "rev-parse", "HEAD");
            var remote = Run(_git, _repo, "rev-parse", "@{u}");
            if (local == null || remote == null)
            {
                PostUi(
                    "Could not read commit state.",
                    "Open GitHub Desktop and click Fetch origin.",
                    percent: 0, marquee: false, primaryText: "Close", primaryEnabled: false, closeEnabled: true);
                return;
            }

            if (local == remote)
            {
                _updateAvailable = false;
                var recent = Run(_git, _repo, "log", "-n", "6", "--format=%h%x1f%ad%x1f%s%x1f%b%x1e", "--date=short") ?? "";
                PostUi(
                    "You are up to date!",
                    BuildChangelogRtf("You're Up to Date — Recent Changes", recent, null),
                    percent: 100, marquee: false, primaryText: "Launch Mod Manager", primaryEnabled: true, closeEnabled: true);
                return;
            }

            _updateAvailable = true;
            var countStr = Run(_git, _repo, "rev-list", "--count", "HEAD..@{u}") ?? "?";
            var incomingLog = Run(_git, _repo, "log", "-n", "20", "--format=%h%x1f%ad%x1f%s%x1f%b%x1e", "--date=short", "HEAD..@{u}") ?? "";
            var running = FindRunningTargetProcesses();
            var btnLabel = running.Count > 0 ? "Close SSF2 & Update" : "Download & Install";
            string? note = running.Count > 0
                ? $"Currently running: {string.Join(", ", running.Select(p => p.ProcessName).Distinct())}. Clicking Update will close SSF2 Mod Manager and SSF2 cleanly."
                : null;

            PostUi(
                $"Update available ({countStr} new commit(s)).",
                BuildChangelogRtf($"What's New — {countStr} Update(s) Available", incomingLog, note),
                percent: 0, marquee: false, primaryText: btnLabel, primaryEnabled: true, closeEnabled: true);
        }
        finally
        {
            _busy = false;
        }
    }

    private static void InstallUpdateWorker()
    {
        try
        {
            if (_git == null)
                return;

            PostUi("Closing SSF2 Mod Manager and SSF2...", marquee: true,
                primaryText: "Updating...", primaryEnabled: false, closeEnabled: false);
            KillRunningTargetProcesses();

            Run(_git, _repo, "restore", "--", "SSF2 Shell/Credits.txt");
            var backup = ClearConflicts(_git, _repo);

            var incomingLog = Run(_git, _repo, "log", "-n", "20", "--format=%h%x1f%ad%x1f%s%x1f%b%x1e", "--date=short", "HEAD..@{u}") ?? "";
            PostUi("Downloading and applying update...",
                BuildChangelogRtf("Downloading & Applying Update…", incomingLog, null),
                percent: 5, marquee: false, primaryText: "Updating...", primaryEnabled: false, closeEnabled: false);

            var pull = RunWithProgress(_git, _repo, out var pullError, line =>
            {
                var pct = ParsePercent(line);
                var cleanLine = line.Trim();
                if (pct.HasValue)
                    PostUi($"Applying update... {pct.Value}% ({cleanLine})", percent: pct.Value, marquee: false);
                else if (!string.IsNullOrWhiteSpace(cleanLine))
                    PostUi(cleanLine, marquee: false);
            }, "pull", "--ff-only", "--progress");

            if (pull == null)
            {
                PostUi(
                    "Update failed.",
                    PullFailureMessage(pullError),
                    percent: 0, marquee: false, primaryText: "Retry Update", primaryEnabled: true, closeEnabled: true);
                return;
            }

            _updateCompleted = true;
            _updateAvailable = false;
            var footer = backup != null
                ? "Files you modified were backed up to:\n" + backup
                : null;

            PostUi(
                "Update complete!",
                BuildChangelogRtf("Update Installed Successfully!", incomingLog, footer),
                percent: 100, marquee: false, primaryText: "Launch Mod Manager", primaryEnabled: true, closeEnabled: true);
        }
        finally
        {
            _busy = false;
        }
    }

    private static List<Process> FindRunningTargetProcesses()
    {
        var found = new List<Process>();
        foreach (var name in TargetProcessNames)
        {
            try { found.AddRange(Process.GetProcessesByName(name)); }
            catch { }
        }
        return found;
    }

    private static void KillRunningTargetProcesses()
    {
        var procs = FindRunningTargetProcesses();
        foreach (var p in procs)
        {
            try
            {
                if (!p.HasExited)
                    p.CloseMainWindow();
            }
            catch { }
        }

        if (procs.Count > 0)
            Thread.Sleep(600);

        foreach (var p in FindRunningTargetProcesses())
        {
            try
            {
                if (!p.HasExited)
                {
                    p.Kill(entireProcessTree: true);
                    p.WaitForExit(4000);
                }
            }
            catch { }
            finally { p.Dispose(); }
        }

        foreach (var p in procs)
            p.Dispose();
        Thread.Sleep(250);
    }

    private static void LaunchModManager()
    {
        var exe = Path.Combine(_repo, "SSF2ModManager.exe");
        if (!File.Exists(exe))
            return;
        try
        {
            Process.Start(new ProcessStartInfo(exe)
            {
                WorkingDirectory = _repo,
                UseShellExecute = true
            });
        }
        catch { }
    }

    private static int? ParsePercent(string line)
    {
        var m = PercentRegex.Match(line);
        if (m.Success && int.TryParse(m.Groups[1].Value, out var pct))
            return Math.Clamp(pct, 0, 100);
        return null;
    }

    /// <summary>
    /// git pull refuses to run when a file the tester changed is also changed by the update.
    /// Copies those files to runtime\update-backup\&lt;time&gt; and puts the committed version back.
    /// </summary>
    private static string? ClearConflicts(string git, string repo)
    {
        var incoming = Paths(Run(git, repo, "diff", "--name-only", "-z", "HEAD", "@{u}"));
        if (incoming.Count == 0)
            return null;
        var changed = Paths(Run(git, repo, "diff", "--name-only", "-z", "HEAD"));
        var untracked = Paths(Run(git, repo, "ls-files", "--others", "--exclude-standard", "-z"));

        var tracked = changed.Where(incoming.Contains).ToList();
        var loose = untracked.Where(incoming.Contains).ToList();
        if (tracked.Count == 0 && loose.Count == 0)
            return null;

        var backup = Path.Combine(repo, "runtime", "update-backup", DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        foreach (var rel in tracked.Concat(loose))
        {
            var source = Path.Combine(repo, rel.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(source))
                continue;
            var target = Path.Combine(backup, rel.Replace('/', Path.DirectorySeparatorChar));
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(source, target, overwrite: true);
            }
            catch { }
        }

        foreach (var rel in tracked)
            Run(git, repo, "checkout", "HEAD", "--", rel);
        foreach (var rel in loose)
        {
            try { File.Delete(Path.Combine(repo, rel.Replace('/', Path.DirectorySeparatorChar))); }
            catch { }
        }
        return Directory.Exists(backup) ? backup : null;
    }

    private static HashSet<string> Paths(string? zeroSeparated) =>
        new((zeroSeparated ?? "").Split('\0', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            StringComparer.OrdinalIgnoreCase);

    private static string PullFailureMessage(string error)
    {
        var locked = error.Contains("unable to unlink", StringComparison.OrdinalIgnoreCase)
                     || error.Contains("Permission denied", StringComparison.OrdinalIgnoreCase)
                     || error.Contains("being used by another process", StringComparison.OrdinalIgnoreCase)
                     || error.Contains("Invalid argument", StringComparison.OrdinalIgnoreCase);
        if (locked)
            return "The update could not finish because a file is still in use. Close any remaining SSF2 / Mod Manager windows and click Retry Update.";
        var detail = error.Trim();
        if (detail.Length > 600)
            detail = detail[..600] + "...";
        return "The update could not finish.\n\n" + detail;
    }

    private static string? RepoRoot(string[] args)
    {
        var flagged = Array.IndexOf(args, "--from-temp");
        var start = flagged >= 0 && flagged + 1 < args.Length
            ? args[flagged + 1]
            : Path.GetDirectoryName(Environment.ProcessPath);
        var dir = start;
        for (var i = 0; i < 6 && !string.IsNullOrWhiteSpace(dir); i++)
        {
            if (Directory.Exists(Path.Combine(dir, ".git")) || File.Exists(Path.Combine(dir, ".git")))
                return dir;
            dir = Path.GetDirectoryName(dir);
        }
        return null;
    }

    private static string? FindGit()
    {
        var candidates = new List<string>
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Git", "cmd", "git.exe")
        };
        var desktop = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GitHubDesktop");
        if (Directory.Exists(desktop))
        {
            candidates.AddRange(Directory.GetDirectories(desktop, "app-*")
                .OrderByDescending(d => d, StringComparer.OrdinalIgnoreCase)
                .Select(d => Path.Combine(d, "resources", "app", "git", "cmd", "git.exe")));
        }
        var path = Environment.GetEnvironmentVariable("PATH");
        if (!string.IsNullOrWhiteSpace(path))
        {
            foreach (var entry in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                candidates.Add(Path.Combine(entry.Trim('"'), "git.exe"));
        }
        return candidates.FirstOrDefault(File.Exists);
    }

    private static string? Run(string git, string repo, params string[] arguments) =>
        Run(git, repo, out _, arguments);

    private static string? Run(string git, string repo, out string error, params string[] arguments)
    {
        error = "";
        var psi = CreateGitStartInfo(git, repo, arguments);
        using var proc = Process.Start(psi);
        if (proc == null)
            return null;
        var stderr = proc.StandardError.ReadToEndAsync();
        var output = proc.StandardOutput.ReadToEnd().Trim();
        proc.WaitForExit();
        error = stderr.Result;
        return proc.ExitCode == 0 ? output : null;
    }

    private static string? RunWithProgress(
        string git,
        string repo,
        out string error,
        Action<string> onProgressLine,
        params string[] arguments)
    {
        error = "";
        var psi = CreateGitStartInfo(git, repo, arguments);
        using var proc = Process.Start(psi);
        if (proc == null)
            return null;

        var errBuf = new StringBuilder();
        var errTask = Task.Run(() =>
        {
            var buf = new char[256];
            var line = new StringBuilder();
            int read;
            while ((read = proc.StandardError.Read(buf, 0, buf.Length)) > 0)
            {
                for (var i = 0; i < read; i++)
                {
                    var ch = buf[i];
                    if (ch == '\r' || ch == '\n')
                    {
                        if (line.Length > 0)
                        {
                            var s = line.ToString();
                            errBuf.AppendLine(s);
                            onProgressLine(s);
                            line.Clear();
                        }
                    }
                    else
                    {
                        line.Append(ch);
                    }
                }
            }
            if (line.Length > 0)
            {
                var s = line.ToString();
                errBuf.AppendLine(s);
                onProgressLine(s);
            }
        });

        var output = proc.StandardOutput.ReadToEnd().Trim();
        proc.WaitForExit();
        errTask.Wait();
        error = errBuf.ToString();
        return proc.ExitCode == 0 ? output : null;
    }

    private static ProcessStartInfo CreateGitStartInfo(string git, string repo, string[] arguments)
    {
        var psi = new ProcessStartInfo(git)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        psi.ArgumentList.Add("-c");
        psi.ArgumentList.Add("core.quotepath=off");
        psi.ArgumentList.Add("-C");
        psi.ArgumentList.Add(repo);
        foreach (var argument in arguments)
            psi.ArgumentList.Add(argument);
        psi.Environment["GIT_TERMINAL_PROMPT"] = "0";
        return psi;
    }
}

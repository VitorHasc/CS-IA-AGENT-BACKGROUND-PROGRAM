using System.Runtime.InteropServices;
using System.Text;

namespace IAmodal
{
    public partial class Form1 : Form
    {
        private TextBox txtInput;
        private Panel borderPanel;
        private Button btnClose;

        private const int HOTKEY_ID = 9000;
        private const uint MOD_CONTROL = 0x0002;

        private IntPtr _hookId = IntPtr.Zero;
        private LowLevelKeyboardProc _hookProc;

        public Form1()
        {
            InitializeComponent();
            ConfigureWindow();
            CreateBorder();
            CreateInput();
            _hookProc = HookCallback;
            Visible = false;
        }

        private void ConfigureWindow()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.FromArgb(30, 30, 30);
            Opacity = 0.95;
            TopMost = true;
            Width = 370;
            Height = 60;

            Region = Region.FromHrgn(CreateRoundRectRgn(0, 0, Width, Height, 15, 15));
            var screen = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(screen.Left + 20, screen.Bottom - Height - 20);
        }

        private void CreateBorder()
        {
            borderPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(3), BackColor = Color.FromArgb(30, 30, 30) };
            borderPanel.Paint += (s, e) => ControlPaint.DrawBorder(e.Graphics, borderPanel.ClientRectangle,
                Color.CornflowerBlue, 3, ButtonBorderStyle.Solid,
                Color.CornflowerBlue, 3, ButtonBorderStyle.Solid,
                Color.CornflowerBlue, 3, ButtonBorderStyle.Solid,
                Color.CornflowerBlue, 3, ButtonBorderStyle.Solid);
            Controls.Add(borderPanel);
        }

        private void CreateInput()
        {
            btnClose = new Button();
            btnClose.Text = "X";
            btnClose.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            btnClose.Size = new Size(26, 26);
            btnClose.FlatStyle = FlatStyle.Flat;
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.BackColor = Color.FromArgb(40, 40, 40);
            btnClose.ForeColor = Color.White;
            btnClose.Cursor = Cursors.Hand;
            btnClose.Click += (s, e) => HideModal();

            txtInput = new TextBox { Font = new Font("Segoe UI", 12), Height = 30, BackColor = Color.FromArgb(40, 40, 40), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            txtInput.KeyDown += TxtInput_KeyDown;

            borderPanel.Controls.Add(btnClose);
            borderPanel.Controls.Add(txtInput);

            borderPanel.Resize += (s, e) =>
            {
                int paddingLeft = 8;
                int gap = 8;
                btnClose.Location = new Point(paddingLeft, (borderPanel.Height - btnClose.Height) / 2);
                int txtLeft = btnClose.Right + gap;
                int txtRightPadding = 8;
                txtInput.Width = Math.Max(120, borderPanel.Width - txtLeft - txtRightPadding);
                txtInput.Location = new Point(txtLeft, (borderPanel.Height - txtInput.Height) / 2);
            };
            borderPanel.PerformLayout();
        }

        private void TxtInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                Console.WriteLine("Digitado: " + txtInput.Text);
                txtInput.Clear();
                HideModal();
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                HideModal();
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            RegisterHotKey(Handle, HOTKEY_ID, MOD_CONTROL, (int)Keys.P);
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_HOTKEY = 0x0312;
            if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_ID)
            {
                ShowModal();
                InstallHook();
                txtInput.Focus();
            }
            base.WndProc(ref m);
        }

        private void ShowModal()
        {
            const int SW_SHOWNOACTIVATE = 4;
            ShowWindow(Handle, SW_SHOWNOACTIVATE);
            Opacity = 0.95;
            Enabled = true;
            Visible = true;
        }

        private void HideModal()
        {
            Opacity = 0.0;
            Enabled = false;
            ActiveControl = null;
            UninstallHook();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            UnregisterHotKey(Handle, HOTKEY_ID);
            UninstallHook();
            base.OnFormClosing(e);
        }
        private void InstallHook()
        {
            if (_hookId != IntPtr.Zero) return;
            _hookId = SetWindowsHookEx(WH_KEYBOARD_LL, _hookProc, GetModuleHandle(null), 0);
        }

        private void UninstallHook()
        {
            if (_hookId == IntPtr.Zero) return;
            UnhookWindowsHookEx(_hookId);
            _hookId = IntPtr.Zero;
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            const int WM_KEYDOWN = 0x0100;
            const int WM_SYSKEYDOWN = 0x0104;
            if (nCode >= 0 && Visible && (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN))
            {
                var kb = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
                uint vk = kb.vkCode;
                const uint VK_RETURN = 0x0D, VK_ESCAPE = 0x1B, VK_BACK = 0x08;

                if (vk == VK_ESCAPE)
                {
                    BeginInvoke((Action)(() => HideModal()));
                    return (IntPtr)1;
                }
                if (vk == VK_RETURN)
                {
                    BeginInvoke((Action)(() => { Console.WriteLine("Digitado: " + txtInput.Text); txtInput.Clear(); HideModal(); }));
                    return (IntPtr)1;
                }
                if (vk == VK_BACK)
                {
                    BeginInvoke((Action)(() => { if (!string.IsNullOrEmpty(txtInput.Text)) { int s = txtInput.SelectionStart; if (s > 0) { txtInput.Text = txtInput.Text.Remove(s - 1, 1); txtInput.SelectionStart = s - 1; } } }));
                    return (IntPtr)1;
                }

                byte[] state = new byte[256];
                GetKeyboardState(state);
                var sb = new StringBuilder(4);
                int res = ToUnicode(vk, kb.scanCode, state, sb, sb.Capacity, 0);
                if (res > 0)
                {
                    char ch = sb[0];
                    PostMessage(txtInput.Handle, WM_CHAR, (IntPtr)ch, IntPtr.Zero);
                    return (IntPtr)1;
                }
            }
            return CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        private const int WH_KEYBOARD_LL = 13;
        private const int WM_CHAR = 0x0102;

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT { public uint vkCode; public uint scanCode; public uint flags; public uint time; public IntPtr dwExtraInfo; }

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, int vk);
        [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")] private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);
        [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")] private static extern bool GetKeyboardState(byte[] lpKeyState);
        [DllImport("user32.dll")] private static extern int ToUnicode(uint wVirtKey, uint wScanCode, byte[] lpKeyState, [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pwszBuff, int cchBuff, uint wFlags);
        [DllImport("kernel32.dll", CharSet = CharSet.Auto)] private static extern IntPtr GetModuleHandle(string lpModuleName);
        [DllImport("user32.dll", CharSet = CharSet.Auto)] private static extern bool PostMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("Gdi32.dll", EntryPoint = "CreateRoundRectRgn")] private static extern IntPtr CreateRoundRectRgn(int nLeftRect, int nTopRect, int nRightRect, int nBottomRect, int nWidthEllipse, int nHeightEllipse);

        [DllImport("user32.dll")] private static extern IntPtr CallWindowProc(IntPtr lpPrevWndFunc, IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();

        private const uint WM_KEYDOWN = 0x0100;
    }
}

using Microsoft.Data.Sqlite;
using Microsoft.Web.WebView2.Core;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using static AI_Agent.Agent;
using static AI_Agent.Global;

namespace AI_Agent
{
    public partial class FormMain : Form
    {
        private CancellationTokenSource? _cts;
        private readonly SqliteConnection? _sqliteConnection;
        private bool _isFirstLoad = true;

        [DllImport("Gdi32.dll", EntryPoint = "CreateRoundRectRgn")]
        private static extern IntPtr CreateRoundRectRgn(
                        int nLeftRect, int nTopRect,
                        int nRightRect, int nBottomRect,
                        int nWidthEllipse, int nHeightEllipse);

        [DllImport("Gdi32.dll")] private static extern IntPtr CreateRectRgn(int l, int t, int r, int b);
        [DllImport("Gdi32.dll")] private static extern int CombineRgn(IntPtr dest, IntPtr src1, IntPtr src2, int mode);
        [DllImport("Gdi32.dll")] private static extern bool DeleteObject(IntPtr obj);

        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        [DllImport("user32.dll")]

        private static extern bool ReleaseCapture();
        public FormMain()
        {
            KillExistingLlamaServers();

            _ = InitializeAgentAsync();
            if (!ServerModelExist)
            {
                throw new Exception("Server model missing");
            }

            InitializeComponent();

            _ = InitializeWebViewAsync(webViewChat, wwwIndexPath)
            .ContinueWith(t =>
            {
                if (t.IsFaulted)
                    MessageBox.Show($"خطأ في تهيئة المتصفح: {t.Exception?.InnerException?.Message}");
            }, TaskScheduler.FromCurrentSynchronizationContext());

            ServerState.OnServerStateChanged += ServerStateChanged;
        }
        private void ServerStateChanged(bool started)
        {
            // لأن الحدث قد يأتي من Thread آخر
            if (InvokeRequired)
            {
                Invoke(new Action(() => ServerStateChanged(started)));
                return;
            }

            Dom.HideOverlay("loadingOverlay");

            webViewChat.Enabled = started;
        }


        private void FormMain_Load(object sender, EventArgs e)
        {
            buttonSettings.Text = "\uE115";

            labelCaption.Text = Text;
        }

        private void webViewChat_NavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            SetupHtmlTemplate();
        }
        private void webViewChat_WebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            if (!ServerState.IsServerStarted) return;

            string msg;
            try
            {
                msg = e.TryGetWebMessageAsString();
            }
            catch (ArgumentException)
            {
                msg = e.WebMessageAsJson;
            }

            if (string.IsNullOrEmpty(msg)) return;

            userRequest = "";
            using var data = JsonDocument.Parse(msg);
            userRequest = data.RootElement.GetSafeString("text");

            string type = data.RootElement.GetSafeString("type");

            if (type == "send")
            {
                _cts = new CancellationTokenSource();

                _ = Task.Run(async () =>
                {
                    await Agent.StreamResponse(_cts.Token, chunk =>
                    {
                        string json;

                        if (chunk == "<think-block>")
                            json = JsonSerializer.Serialize(new { type = "think_start" });

                        else if (chunk == "</think-block>")
                            json = JsonSerializer.Serialize(new { type = "think_end" });

                        else if (chunk == "__done__")
                            json = JsonSerializer.Serialize(new { type = "done" });

                        else if (chunk.StartsWith("__msg__"))
                        {
                            string errorText = chunk["__msg__".Length..];
                            string tokenJson = JsonSerializer.Serialize(new { type = "token", text = $"\n\n_{errorText}_" });
                            webViewChat.Invoke(() => webViewChat.CoreWebView2.PostWebMessageAsJson(tokenJson));
                            json = JsonSerializer.Serialize(new { type = "done" });
                        }

                        else
                            json = JsonSerializer.Serialize(new { type = "token", text = chunk });

                        webViewChat.Invoke(() => webViewChat.CoreWebView2.PostWebMessageAsJson(json));

                        return Task.CompletedTask;

                    }, ModelThinking);
                });
            }
            else if (type == "stop")
            {
                _cts?.Cancel();
                _ = Agent.CancelCurrentRequestAsync();
            }
        }

        private void FormMain_FormClosed(object sender, FormClosedEventArgs e)
        {
            Agent.Dispose();
        }

        private void webViewChat_NavigationStarting(object sender, CoreWebView2NavigationStartingEventArgs e)
        {
            if (_isFirstLoad)
            {
                _isFirstLoad = false;
                return;
            }

            e.Cancel = true;
            string uriToOpen = e.Uri;

            Task.Run(() =>
            {
                try
                {
                    using (var process = new Process())
                    {
                        process.StartInfo = new ProcessStartInfo
                        {
                            FileName = uriToOpen,
                            UseShellExecute = true,
                            WindowStyle = ProcessWindowStyle.Normal
                        };
                        process.Start();
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"خطأ فتح الرابط: {ex.Message}");
                }
            });
        }

        private void FormMain_FormClosing(object sender, FormClosingEventArgs e)
        {
            KillExistingLlamaServers();
        }

        private void panelHeader_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(Handle, 0xA1, 0x2, 0);
            }
        }

        private void buttonClose_Click(object sender, EventArgs e)
        {
            Close();
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);

            if (m.Msg == WM_NCHITTEST)
            {
                var cursor = this.PointToClient(Cursor.Position);
                int x = cursor.X, y = cursor.Y, w = Width, h = Height;

                if (x <= borderSize && y <= borderSize) m.Result = (IntPtr)HTTOPLEFT;
                else if (x >= w - borderSize && y <= borderSize) m.Result = (IntPtr)HTTOPRIGHT;
                else if (x <= borderSize && y >= h - borderSize) m.Result = (IntPtr)HTBOTTOMLEFT;
                else if (x >= w - borderSize && y >= h - borderSize) m.Result = (IntPtr)HTBOTTOMRIGHT;
                else if (x <= borderSize) m.Result = (IntPtr)HTLEFT;
                else if (x >= w - borderSize) m.Result = (IntPtr)HTRIGHT;
                else if (y <= borderSize) m.Result = (IntPtr)HTTOP;
                else if (y >= h - borderSize) m.Result = (IntPtr)HTBOTTOM;
            }
        }

        private void buttonMaximize_Click(object sender, EventArgs e)
        {
            WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
        }

        private void buttonMinimize_Click(object sender, EventArgs e)
        {
            WindowState = WindowState == FormWindowState.Minimized ? FormWindowState.Normal : FormWindowState.Minimized;
        }

        private static void SetRoundedTop(Control control, int radius)
        {
            IntPtr topRegion = CreateRoundRectRgn(0, 0, control.Width, control.Height, radius, radius);
            IntPtr bottomRegion = CreateRectRgn(0, control.Height / 2, control.Width, control.Height);
            IntPtr combined = CreateRectRgn(0, 0, 0, 0);

            CombineRgn(combined, topRegion, bottomRegion, 2);

            control.Region = Region.FromHrgn(combined);

            DeleteObject(topRegion);
            DeleteObject(bottomRegion);
            DeleteObject(combined);
        }

        private static void SetRoundedBottom(Control control, int radius)
        {
            IntPtr bottomRegion = CreateRoundRectRgn(0, 0, control.Width, control.Height, radius, radius);
            IntPtr topRegion = CreateRectRgn(0, 0, control.Width, control.Height / 2);
            IntPtr combined = CreateRectRgn(0, 0, 0, 0);

            CombineRgn(combined, bottomRegion, topRegion, 2);

            control.Region = Region.FromHrgn(combined);

            DeleteObject(bottomRegion);
            DeleteObject(topRegion);
            DeleteObject(combined);
        }

        private void FormMain_Resize(object sender, EventArgs e)
        {
            Region = Region.FromHrgn(CreateRoundRectRgn(0, 0, Width, Height, 20, 20));
            SetRoundedBottom(panelFooter, 20);
            SetRoundedTop(panelHeader, 20);
        }

        private void buttonSettings_Click(object sender, EventArgs e)
        {
            using var frm = new FormSettings();
            frm.ShowDialog(this); // Modal
        }

        private void webViewChat_CoreWebView2InitializationCompleted(object sender, CoreWebView2InitializationCompletedEventArgs e)
        {
            if (e.IsSuccess)
            {
                Dom = new WebViewDom(webViewChat.CoreWebView2);
            }
        }
    }
}
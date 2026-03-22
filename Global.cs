using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System.Diagnostics;
using System.Management;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace AI_Agent
{
    internal class Global
    {
        public static WebViewDom Dom;

        public static string LangSearchApiKey = "sk-a989b1856f9b49ba9581247486ece666";
        public static bool ServerModelExist = false;

        public static bool RequestHasTools = false;
        public static bool RequestShouldThink = false;
        public static string RequestToolName = "";
        public static bool ToolSuppressModelResponse = false;

        public const int MaxTokens = 8000;
        public const double Temperature = 0.7;
        public static ChatHistory? _chatHistory;

        public static string AppSiteName = "agent.ai";
        public static readonly string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
        public static string wwwRoot = Path.Combine(baseDirectory, "wwwroot");
        public static string wwwSettingsPath = $"https://{AppSiteName}/settings.html";
        public static string wwwIndexPath = $"https://{AppSiteName}/index.html";

        public static string dbSettingsPath = Path.Combine(baseDirectory, "data", "Settings.db");
        public static string connectionDbSettings = $"Data Source={dbSettingsPath};";

        public static string modelName = "";
        public static string modelPath = "";
        public static readonly string serverName = "agent-server.exe";
        public static readonly string mySecretApiKey = "no-api";
        public static readonly string portNumber = "8081";
        public static readonly string hostIP = "127.0.0.1";
        public static readonly string hostPath = "/v1/chat/completions";
        public static readonly string serverPath = Path.Combine(baseDirectory, "AgentServer", "CPU", serverName);
        public static bool ModelThinking = false;
        public static string ModelContextSize = "16000";
        public static string ModelBatchSize = "2000";
        public static string ModelGpuLayers = "100";
        public static string userRequest = "";

        public const int WM_NCHITTEST = 0x84;
        public const int HTLEFT = 10;
        public const int HTRIGHT = 11;
        public const int HTTOP = 12;
        public const int HTTOPLEFT = 13;
        public const int HTTOPRIGHT = 14;
        public const int HTBOTTOM = 15;
        public const int HTBOTTOMLEFT = 16;
        public const int HTBOTTOMRIGHT = 17;
        public const int borderSize = 8;

        public static readonly HttpClient HttpClient = new(new HttpClientHandler { Proxy = null, UseProxy = false })
        { Timeout = Timeout.InfiniteTimeSpan };

        public static StringContent CreateJsonContent(string json) => new(json, Encoding.UTF8, "application/json");

        static Global()
        {
            HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", mySecretApiKey);
        }

        public static bool TryFindModelFile()
        {
            try
            {
                string modelsFolder = Path.Combine(baseDirectory, "models");

                if (!Directory.Exists(modelsFolder))
                    return false;

                var files = Directory.GetFiles(modelsFolder, "*.gguf");

                if (files.Length > 0)
                {
                    modelPath = files[0];
                    modelName = Path.GetFileName(modelPath);
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ خطأ أثناء البحث عن الموديل: {ex.Message}");
            }

            return false;
        }
        public static async Task InitializeWebViewAsync(WebView2 webview, string wwwPath)
        {
            var env = await CoreWebView2Environment.CreateAsync();
            await webview.EnsureCoreWebView2Async(env);
            webview.CoreWebView2.SetVirtualHostNameToFolderMapping(AppSiteName, wwwRoot,
                CoreWebView2HostResourceAccessKind.Allow);
            webview.CoreWebView2.Navigate(wwwPath);
        }
        public static void SetupHtmlTemplate()
        {
            Dom.InjectCss(@":root {
                        --user-bg: #222222;
                        --assistant-bg: #444444;
                        --pre-bg: #515151;
                        --assistant-border: #636363;
                        --page-bg: #3e3e3e;
                        --color-df: #c9c9c9;
                        --msg-radius: 12px;
                        --max-width: 80%;
                        --font: 'Segoe UI', Tahoma, Arial, sans-serif;
                    }
                    html, body {
                        height: 100%;
                        margin: 0;
                        padding: 0;
                        background: var(--page-bg);
                        color: var(--color-df);
                        font-family: var(--font);
                        direction: rtl;
                        -webkit-font-smoothing: antialiased;
                        -moz-osx-font-smoothing: grayscale;
                    }
                    hr {
                        height: 2px;
                        background: linear-gradient(to right, #333, #ccc, #333);
                        border: none;
                        margin: 15px 0;
                    }
                    #loadingOverlay {
                        position: fixed;
                        inset: 0;
                        background: #333333; /* خلفية داكنة */
                        display: flex;
                        align-items: center;
                        justify-content: center;
                        z-index: 99999;
                        transition: opacity 0.6s ease; /* تأثير Fade-Out */
                        opacity: 1;
                    }
                    .loading-box {
                        text-align: center;
                        font-size: 28px;
                        color: #f0f0f0; /* نص فاتح */
                        box-shadow: 0 0 20px rgba(0,0,0,0.5);
                        padding: 40px 60px;
                        border-radius: 12px;
                    }
                    .loading-text {
                        margin-top: 20px;
                        font-weight: bold;
                        color: #e0e0e0;
                    }
                    .spinner {
                        width: 60px;
                        height: 60px;
                        border: 6px solid rgba(255,255,255,0.2);
                        border-top-color: #4da3ff; /* لون الدوران */
                        border-radius: 50%;
                        margin: 0 auto;
                        animation: spin 1s linear infinite;
                    }
                    @keyframes spin {
                        to {
                            transform: rotate(360deg);
                        }
                    }
                    #loadingOverlay.fade-out {
                        opacity: 0;
                        pointer-events: none;
                    }
                    .app {
                        display: flex;
                        flex-direction: column;
                        height: 100vh;
                        box-sizing: border-box;
                        padding: 6px;
                        gap: 6px;
                        max-width: 1100px;
                        margin: 0 auto;
                    }");

            Dom.SetText("loadingMessage", "يرجى الانتظار جاري تحميل النموذج ...");
            Dom.SetHtml("btnSend", "<i class=\"fa-solid fa-chevron-left\"></i>");
            Dom.SetAttribute("btnSend", "title", "إرسال");

            Dom.SetHtml("btnStop", "<i class=\"fa-solid fa-stop\"></i>");
            Dom.SetAttribute("btnStop", "title", "توقّف");
            Dom.SetStyle("btnStop", "background", "#d9534f");

            Dom.AddCssRule("button:disabled", @"opacity: 0.5; cursor: not-allowed;");
        }
    }

    public static class ChildProcessTracker
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr CreateJobObject(IntPtr lpJobAttributes, string? lpName);

        [DllImport("kernel32.dll")]
        static extern bool SetInformationJobObject(IntPtr hJob, int JobObjectInfoClass, IntPtr lpJobObjectInfo, int cbJobObjectInfo);

        [DllImport("kernel32.dll")]
        static extern bool AssignProcessToJobObject(IntPtr hJob, IntPtr hProcess);

        private static IntPtr _jobHandle;

        static ChildProcessTracker()
        {
            // إنشاء "Job" لربط العمليات
            _jobHandle = CreateJobObject(IntPtr.Zero, null);

            var info = new JOBOBJECT_BASIC_LIMIT_INFORMATION
            {
                LimitFlags = 0x2000 // JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE
            };

            var extendedInfo = new JOBOBJECT_EXTENDED_LIMIT_INFORMATION { BasicLimitInformation = info };
            int length = Marshal.SizeOf(extendedInfo);
            IntPtr ptr = Marshal.AllocHGlobal(length);
            Marshal.StructureToPtr(extendedInfo, ptr, false);

            SetInformationJobObject(_jobHandle, 9, ptr, length); // 9 = JobObjectExtendedLimitInformation
            Marshal.FreeHGlobal(ptr);
        }

        public static void AddProcess(Process process)
        {
            AssignProcessToJobObject(_jobHandle, process.Handle);
        }

        [StructLayout(LayoutKind.Sequential)]
        struct JOBOBJECT_BASIC_LIMIT_INFORMATION { public long PerProcessUserTimeLimit; public long PerJobUserTimeLimit; public uint LimitFlags; public UIntPtr MinimumWorkingSetSize; public UIntPtr MaximumWorkingSetSize; public uint ActiveProcessLimit; public UIntPtr Affinity; public uint PriorityClass; public uint SchedulingClass; }

        [StructLayout(LayoutKind.Sequential)]
        struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION { public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation; public IO_COUNTERS IoCounters; public UIntPtr ProcessMemoryLimit; public UIntPtr JobMemoryLimit; public UIntPtr PeakProcessMemoryLimit; public UIntPtr PeakJobMemoryLimit; }

        [StructLayout(LayoutKind.Sequential)]
        struct IO_COUNTERS { public ulong ReadOperationCount; public ulong WriteOperationCount; public ulong OtherOperationCount; public ulong ReadTransferCount; public ulong WriteTransferCount; public ulong OtherTransferCount; }
    }
    public static class JsonExtensions
    {
        public static string GetSafeString(this JsonElement element, string propertyName)
        {
            if (element.TryGetProperty(propertyName, out JsonElement prop) && prop.ValueKind != JsonValueKind.Null)
            {
                return prop.GetString() ?? string.Empty;
            }
            return string.Empty;
        }
    }

    public static class ServerState
    {
        private static bool _isServerStarted = false;

        public static bool IsServerStarted
        {
            get => _isServerStarted;
            set
            {
                if (_isServerStarted != value)
                {
                    _isServerStarted = value;
                    OnServerStateChanged?.Invoke(value);
                }
            }
        }

        public static event Action<bool> OnServerStateChanged;
    }

    public class WebViewDom
    {
        private readonly CoreWebView2 _web;

        public WebViewDom(CoreWebView2 web)
        {
            _web = web;
        }

        public void SetText(string elementId, string text)
        {
            string js = $"document.getElementById('{elementId}').textContent = `{Escape(text)}`;";
            _web.ExecuteScriptAsync(js);
        }

        public void SetHtml(string elementId, string html)
        {
            string js = $"document.getElementById('{elementId}').innerHTML = `{Escape(html)}`;";
            _web.ExecuteScriptAsync(js);
        }

        public void Show(string elementId)
        {
            string js = $"document.getElementById('{elementId}').style.display = 'block';";
            _web.ExecuteScriptAsync(js);
        }

        public void Hide(string elementId)
        {
            string js = $"document.getElementById('{elementId}').style.display = 'none';";
            _web.ExecuteScriptAsync(js);
        }

        public void SetStyle(string elementId, string property, string value)
        {
            string js = $"document.getElementById('{elementId}').style['{property}'] = '{value}';";
            _web.ExecuteScriptAsync(js);
        }
        public void AddClass(string elementId, string className)
        {
            string js = $"document.getElementById('{elementId}').classList.add('{className}');";
            _web.ExecuteScriptAsync(js);
        }

        public void RemoveClass(string elementId, string className)
        {
            string js = $"document.getElementById('{elementId}').classList.remove('{className}');";
            _web.ExecuteScriptAsync(js);
        }
        public void AddCssRule(string selector, string css)
        {
            // نهرب الـ CSS من الـ backtick
            var safeCss = css.Replace("`", "\\`");

            string js = $@"
                (function() {{
                    let style = document.getElementById('dynamicCssRules');
                    if (!style) {{
                        style = document.createElement('style');
                        style.id = 'dynamicCssRules';
                        document.head.appendChild(style);
                    }}
                    style.innerHTML += `{selector} {{ {safeCss} }}` + '\n';
                }})();";

            _web.ExecuteScriptAsync(js);
        }
        public void InjectCss(string css)
        {
            string js = @"
            (function() {
                let style = document.getElementById('dynamicCss');
                if (!style) {
                    style = document.createElement('style');
                    style.id = 'dynamicCss';
                    document.head.appendChild(style);
                }
                style.innerHTML = `" + css.Replace("`", "\\`") + @"`;})();";

            _web.ExecuteScriptAsync(js);
        }
        public void RunJs(string js)
        {
            _web.ExecuteScriptAsync(js);
        }
        public void HideOverlay(string id, int delay = 700)
        {
            _web.ExecuteScriptAsync($"document.getElementById('{id}').classList.add('fade-out');");

            _web.ExecuteScriptAsync($@"
                setTimeout(() => {{
                    const el = document.getElementById('{id}');
                    if (el) el.style.display = 'none';
                }}, {delay});");
        }
        public void SetAttribute(string elementId, string attribute, string value)
        {
            string js = $@"
                (function() {{
                    const el = document.getElementById('{elementId}');
                    if (!el) return;
                    el.setAttribute('{attribute}', `{Escape(value)}`);
                }})();";

            _web.ExecuteScriptAsync(js);
        }
        public async Task<string?> GetAttribute(string elementId, string attribute)
        {
            string js = $@"
                (function() {{
                    const el = document.getElementById('{elementId}');
                    if (!el) return null;
                    return el.getAttribute('{attribute}');
                }})();";

            string result = await _web.ExecuteScriptAsync(js);

            if (result == "null" || result == "undefined")
                return null;

            if (result.StartsWith("\"") && result.EndsWith("\""))
                result = result.Substring(1, result.Length - 2);

            return result;
        }
        private string Escape(string s)
        {
            return s.Replace("`", "\\`").Replace("\\", "\\\\");
        }
    }
}

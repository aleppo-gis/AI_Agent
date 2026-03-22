using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using static AI_Agent.Global;
using static AI_Agent.MyTools;


namespace AI_Agent
{
    internal class Agent
    {
        public static Kernel? _kernel;
        public static IChatCompletionService? _chatService;
        private static Process? _serverProcess;
        private static bool _isDisposing = false;
        private static int _currentSlotId = -1;

        public static async Task StreamResponse(CancellationToken token, Func<string, Task> onChunk,bool enableThinking = false)
        {
            if (_chatHistory == null || _kernel == null) return;

            RepairChatHistory();

            _chatHistory.AddUserMessage(userRequest);

            bool success = false;

            try
            {
                var activeTools = await RouteToolsAsync(token);
                bool hasTools = activeTools.Length > 0;
                bool shouldThink = enableThinking && !hasTools;

                // ✅ حدّث الـ globals للعرض البصري بعد الحساب
                RequestHasTools = hasTools;
                RequestShouldThink = shouldThink;
                string currentToolName="";

                while (true)
                {
                    var result = await SendRequestAsync(activeTools, hasTools, shouldThink, onChunk, token);

                    if (token.IsCancellationRequested)
                    {
                        await onChunk("__msg__<div class='error-message'>[تم إلغاء الرد من قبل المستخدم]</div>");
                        return;
                    }

                    // تنفيذ الـ tool إذا طُلب
                    if (result.FinishReason == "tool_calls" && !string.IsNullOrEmpty(result.ToolName))
                    {
                        currentToolName = result.ToolName;
                        await HandleToolCallAsync(result, onChunk, token);
                        if (ToolSuppressModelResponse)
                        {
                            success = true;
                            break;
                        }
                        continue;
                    }

                    // انتهى الرد بدون tool
                    if (result.Response.Length > 0)
                    {
                        _chatHistory.AddAssistantMessage(result.Response.ToString());
                        success = true;
                    }
                    break;
                }

                if(hasTools && currentToolName.Length>0)
                {
                    await onChunk($"__msg__<div class='tool-message'>Tool Used : {currentToolName}</div>");
                }
                if (token.IsCancellationRequested)
                {
                    await onChunk("__msg__<div class='error-message'>[تم إلغاء الرد من قبل المستخدم]</div>");
                }
            }
            catch (OperationCanceledException)
            {
                await onChunk("__msg__<div class='error-message'>[تم إلغاء الرد من قبل المستخدم]</div>");
            }
            catch (Exception ex)
            {
                await onChunk($"__msg__<div class='error-message'>[خطأ في الاتصال: {ex.Message}]</div>");
            }
            finally
            {
                await onChunk(success
                    ? "__msg__<div class='success-status'>✓ انتهى الرد</div>"
                    : "__done__");
            }
        }

        private static void RepairChatHistory()
        {
            if (_chatHistory == null || _kernel == null) return;

            while (_chatHistory.Count > 0)
            {
                var last = _chatHistory[^1];

                if (last.Role == AuthorRole.Tool || last.Role == AuthorRole.User)
                {
                    _chatHistory.RemoveAt(_chatHistory.Count - 1);
                    continue;
                }
                break;
            }
        }

        private class RequestResult
        {
            public StringBuilder Response { get; } = new();
            public string FinishReason { get; set; } = "";
            public string ToolCallId { get; set; } = "";
            public string ToolName { get; set; } = "";
            public string ToolArguments { get; set; } = "";
            public bool ThinkStarted { get; set; }
            public bool ThinkEnded { get; set; }
        }

        private static async Task<RequestResult> SendRequestAsync(object[] activeTools, bool hasTools, bool shouldThink, Func<string, Task> onChunk, CancellationToken token)
        {
            _currentSlotId = -1;

            var messages = _chatHistory!.Select(m => new
            {
                role = m.Role.Label,
                content = m.Content ?? ""
            }).ToList();

            if (hasTools)
            {
                messages.Insert(0, new
                {
                    role = "system",
                    content = """
                    CRITICAL: Always call the appropriate tool to get fresh data.
                    Never reuse tool results from conversation history.
                    Always call the tool even if similar data exists in history.
                    """
                });
            }

            string requestBody = hasTools
                ? JsonSerializer.Serialize(new
                {
                    model = "local-model",
                    messages = messages,
                    stream = true,
                    max_tokens = MaxTokens,
                    temperature = Temperature,
                    tools = activeTools,
                    chat_template_kwargs = new { enable_thinking = false }
                })
                : JsonSerializer.Serialize(new
                {
                    model = "local-model",
                    messages = messages,
                    stream = true,
                    max_tokens = MaxTokens,
                    temperature = Temperature,
                    chat_template_kwargs = new { enable_thinking = shouldThink }
                });

            var result = new RequestResult();

            using var httpContent = CreateJsonContent(requestBody);
            using var request = new HttpRequestMessage(HttpMethod.Post, $"http://{hostIP}:{portNumber}{hostPath}")
            { Content = httpContent };
            using var response = await Global.HttpClient.SendAsync(request,
                HttpCompletionOption.ResponseHeadersRead, token);

            response.EnsureSuccessStatusCode();

            using var stream = await response.Content.ReadAsStreamAsync(token);
            using var reader = new StreamReader(stream);

            while (!token.IsCancellationRequested)
            {
                string? line;
                try { line = await reader.ReadLineAsync(token); }
                catch (OperationCanceledException) { break; }

                if (line == null) break;
                if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data:")) continue;

                string jsonPart = line["data:".Length..].Trim();
                if (jsonPart == "[DONE]") break;

                await ParseChunkAsync(jsonPart, result, onChunk);
            }

            // أغلق التفكير إن لم يُغلق
            if (result.ThinkStarted && !result.ThinkEnded)
                await onChunk("</think-block>");

            return result;
        }

        public static async Task CancelCurrentRequestAsync()
        {
            if (_currentSlotId < 0) return;

            int slotToCancel = _currentSlotId;
            _currentSlotId = -1;

            try
            {
                // llama-server يدعم إلغاء الـ slot عبر DELETE
                using var request = new HttpRequestMessage(
                    HttpMethod.Delete,
                    $"http://{hostIP}:{portNumber}/slots/{slotToCancel}");

                await Global.HttpClient.SendAsync(request, CancellationToken.None);
                Debug.WriteLine($"[Slot] cancelled slot: {slotToCancel}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Slot] cancel error: {ex.Message}");
            }
        }
        // ====================================================
        // تحليل كل chunk وإرساله فوراً
        // ====================================================
        private static async Task ParseChunkAsync(
            string jsonPart, RequestResult result, Func<string, Task> onChunk)
        {
            try
            {
                using var doc = JsonDocument.Parse(jsonPart);
                var choice = doc.RootElement.GetProperty("choices")[0];
                var delta = choice.GetProperty("delta");

                // ✅ احفظ slot_id من أول chunk
                if (_currentSlotId < 0 &&
                    doc.RootElement.TryGetProperty("slot_id", out var slotId) &&
                    slotId.ValueKind == JsonValueKind.Number)
                {
                    _currentSlotId = slotId.GetInt32();
                    Debug.WriteLine($"[Slot] current slot: {_currentSlotId}");
                }

                // finish_reason
                if (choice.TryGetProperty("finish_reason", out var fr) &&
                    fr.ValueKind == JsonValueKind.String)
                    result.FinishReason = fr.GetString() ?? "";

                // tool_calls
                if (delta.TryGetProperty("tool_calls", out var toolCalls) &&
                    toolCalls.ValueKind == JsonValueKind.Array)
                {
                    foreach (var tc in toolCalls.EnumerateArray())
                    {
                        if (tc.TryGetProperty("id", out var id))
                            result.ToolCallId = id.GetString() ?? "";

                        if (tc.TryGetProperty("function", out var fn))
                        {
                            if (fn.TryGetProperty("name", out var nm))
                                result.ToolName = nm.GetString() ?? "";
                            if (fn.TryGetProperty("arguments", out var args))
                                result.ToolArguments += args.GetString() ?? "";
                        }
                    }
                    return;
                }

                // reasoning_content
                if (delta.TryGetProperty("reasoning_content", out var rc) &&
                    rc.ValueKind == JsonValueKind.String)
                {
                    string? chunk = rc.GetString();
                    if (!string.IsNullOrEmpty(chunk))
                    {
                        if (!result.ThinkStarted)
                        {
                            result.ThinkStarted = true;
                            await onChunk("<think-block>");
                        }
                        await onChunk(chunk);
                    }
                }

                // content
                if (delta.TryGetProperty("content", out var cv) &&
                    cv.ValueKind == JsonValueKind.String)
                {
                    string? chunk = cv.GetString();
                    if (!string.IsNullOrEmpty(chunk))
                    {
                        if (result.ThinkStarted && !result.ThinkEnded)
                        {
                            result.ThinkEnded = true;
                            await onChunk("</think-block>");
                        }
                        result.Response.Append(chunk);
                        await onChunk(chunk);
                    }
                }
            }
            catch (JsonException) { }
        }
        private static async Task HandleToolCallAsync(
                RequestResult result,
                Func<string, Task> onChunk,
                CancellationToken token)
        {
            if (result.Response.Length > 0)
                _chatHistory!.AddAssistantMessage(result.Response.ToString());

            string toolResult = await ExecuteToolAsync(
                result.ToolName, result.ToolArguments, token);

            // ✅ للمستخدم: محتوى العرض فقط بدون برومبت
            string displayContent = result.ToolName == "web_search"
                ? Websearchtool.LastSearchDisplayContent
                : toolResult;

            if (!string.IsNullOrEmpty(displayContent))
                await onChunk(displayContent + "<hr>");

            // ✅ للنموذج: toolResult كاملاً مع البرومبت
            _chatHistory!.Add(new ChatMessageContent(
                AuthorRole.Tool,
                toolResult,
                metadata: new Dictionary<string, object?> { ["ToolCallId"] = result.ToolCallId }
            ));
        }
        public static async Task InitializeAgentAsync()
        {
            if (!TryFindModelFile())
            {
                ServerModelExist = false;
            }
            else
            {
                ServerModelExist = true;
            }

            ServerState.IsServerStarted = await StartLlamaServerWithWaitAsync();

            if (ServerState.IsServerStarted)
            {
                //MessageBox.Show("تشغيل محرك الذكاء الاصطناعي بنجاح.");
            }
            else
            {
                ServerState.IsServerStarted = false;
                Application.Exit();
            }

            var builder = Kernel.CreateBuilder();

            builder.AddOpenAIChatCompletion(modelId: "local-model", apiKey: mySecretApiKey,
                    endpoint: new Uri($"http://{hostIP}:{portNumber}"));

            _kernel = builder.Build();
            _chatService = _kernel.GetRequiredService<IChatCompletionService>();
            _chatHistory = [];
        }


        private static void StartLlamaServer()
        {
            try
            {
                _serverProcess = new Process();
                _serverProcess.StartInfo.FileName = serverPath;

                var args = new StringBuilder();
                args.Append($" -m \"{modelPath}\"");
                args.Append($" --port {portNumber}");
                args.Append($" --host {hostIP}");
                args.Append($" -c {ModelContextSize}");
                args.Append($" -b {ModelBatchSize}");
                args.Append($" --mlock");
                args.Append($" --embedding");
                args.Append($" --pooling mean");
                args.Append($" -t {Environment.ProcessorCount / 2}");
                args.Append($" -tb {Environment.ProcessorCount / 2}");
                args.Append($" --cont-batching");
                args.Append($" --n-gpu-layers {ModelGpuLayers}");
                args.Append($" --warmup");
                args.Append($" --cache-type-k q8_0");
                args.Append($" --cache-type-v q8_0");
                args.Append($" --parallel 4");
                args.Append($" --defrag-thold 0.1");

                _serverProcess.StartInfo.Arguments = args.ToString();

                _serverProcess.StartInfo.CreateNoWindow = false;
                _serverProcess.StartInfo.UseShellExecute = true;

                _serverProcess.Start();
                ChildProcessTracker.AddProcess(_serverProcess);


                _serverProcess.EnableRaisingEvents = true;
                _serverProcess.Exited += (sender, e) =>
                {
                    if (_isDisposing) return;
                    MessageBox.Show("توقف محرك الذكاء الاصطناعي.. سيتم إغلاق التطبيق.");
                    _isDisposing = true;
                    try { _serverProcess?.Kill(); } catch { }
                    Process.GetCurrentProcess().Kill();
                };

                AppDomain.CurrentDomain.ProcessExit += (s, e) =>
                {
                    Dispose();
                    _isDisposing = true;
                    try { _serverProcess?.Kill(); } catch { }
                };
            }
            catch (Exception)
            {
                Application.Exit();
            }
        }


        public static async Task<bool> StartLlamaServerWithWaitAsync()
        {
            StartLlamaServer();

            int maxAttempts = 30;
            int delayBetweenAttempts = 1000;

            for (int i = 0; i < maxAttempts; i++)
            {
                try
                {
                    // ✅ CancellationToken بدل Timeout
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                    var response = await Global.HttpClient.GetAsync($"http://{hostIP}:{portNumber}/health", cts.Token);

                    if (response.IsSuccessStatusCode)
                    {
                        Debug.WriteLine($"✅ السيرفر جاهز للإستخدام بعد {i} ثانية.");
                        return true;
                    }
                }
                catch
                {
                    Debug.WriteLine($"⏳ جاري انتظار إقلاع السيرفر... محاولة {i + 1}/{maxAttempts}");
                }

                await Task.Delay(delayBetweenAttempts);

                if (_serverProcess == null || _serverProcess.HasExited)
                {
                    Debug.WriteLine("❌ فشل الإقلاع: العملية انهارت فوراً.");
                    return false;
                }
            }

            Debug.WriteLine("❌ انتهى الوقت: السيرفر لم يستجب في الوقت المحدد.");
            return false;
        }
        public static void KillExistingLlamaServers()
        {
            try
            {
                string cleanName = Path.GetFileNameWithoutExtension(serverName);

                Process[] runningProcesses = Process.GetProcessesByName(cleanName);

                if (runningProcesses.Length > 0)
                {
                    foreach (var process in runningProcesses)
                    {
                        try
                        {
                            process.Kill();
                            process.WaitForExit(1000);
                        }
                        catch (Exception) { }
                    }
                }
            }
            catch (Exception) { }
        }

        public static void Dispose()
        {
            _isDisposing = true;
            try { _serverProcess?.Kill(); } catch { }
            _serverProcess?.Dispose();
            KillExistingLlamaServers();
        }
    }
}
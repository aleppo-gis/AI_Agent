using System.Diagnostics;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using static AI_Agent.Global;
using static AI_Agent.Websearchtool;

namespace AI_Agent
{
    internal class MyTools
    {
        private static readonly string _dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "database.db");
        private static readonly string _dbSchema = """
            Tables:
            - sales (id INTEGER, product TEXT, amount REAL, date TEXT)
            - products (id INTEGER, name TEXT, price REAL, category TEXT)
            - customers (id INTEGER, name TEXT, email TEXT, city TEXT)
            """;

        public static async Task<string> ExecuteSqlToolAsync(string userText, CancellationToken token)
        {
            var sqlQuery = await GenerateSqlAsync(userText, token);
            if (string.IsNullOrWhiteSpace(sqlQuery))
                return "__error__لم أتمكن من توليد استعلام SQL مناسب";

            Debug.WriteLine($"[SQL] Generated: {sqlQuery}");
            return (sqlQuery);
        }
        public static async Task<string> GenerateSqlAsync(string userText, CancellationToken token)
        {
            var prompt = $"""
                Generate a SQLite SELECT query based on the user's question.
                Reply with ONLY the SQL query. No explanation. No markdown. No extra text.

                Database schema:
                {_dbSchema}

                Today's date: {DateTime.Now:yyyy-MM-dd}

                Examples:
                Question: show all sales → SELECT * FROM sales;
                Question: مبيعات الشهر الحالي → SELECT * FROM sales WHERE strftime('%Y-%m', date) = strftime('%Y-%m', 'now');
                Question: أفضل 5 منتجات → SELECT name, price FROM products ORDER BY price DESC LIMIT 5;

                Question: {userText} →
                """;

            var requestBody = JsonSerializer.Serialize(new
            {
                model = "local-model",
                messages = new[]
                {
                    new { role = "system", content = "You are a SQL query generator. Reply with SQL only." },
                    new { role = "user",   content = prompt }
                },
                stream = false,
                max_tokens = 150,
                temperature = 0.0,
                chat_template_kwargs = new { enable_thinking = false }
            });

            try
            {

                using var httpContent = CreateJsonContent(requestBody);
                using var request = new HttpRequestMessage(HttpMethod.Post, $"http://{hostIP}:{portNumber}{hostPath}")
                { Content = httpContent };
                using var response = await Global.HttpClient.SendAsync(request,
                    HttpCompletionOption.ResponseHeadersRead, token);

                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync(token);
                using var doc = JsonDocument.Parse(json);
                var result = doc.RootElement
                                   .GetProperty("choices")[0]
                                   .GetProperty("message")
                                   .GetProperty("content")
                                   .GetString()?.Trim() ?? "";

                result = result
                    .Replace("```sql", "")
                    .Replace("```", "")
                    .Trim();

                if (!result.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
                {
                    Debug.WriteLine($"[SQL] Rejected non-SELECT query: {result}");
                    return "";
                }

                return result;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SQL] GenerateSql error: {ex.Message}");
                return "";
            }
        }
        public static string ExecuteQuery(string sqlQuery)
        {
            try
            {
                using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={_dbPath}");
                connection.Open();

                using var command = connection.CreateCommand();
                command.CommandText = sqlQuery;

                using var reader = command.ExecuteReader();

                var sb = new StringBuilder();
                sb.AppendLine("<div class='sql-result'>");
                sb.AppendLine($"<div class='sql-query'><code>{EscapeHtml(sqlQuery)}</code></div>");
                sb.AppendLine("<table class='data-table'><thead><tr>");

                for (int i = 0; i < reader.FieldCount; i++)
                    sb.AppendLine($"<th>{EscapeHtml(reader.GetName(i))}</th>");

                sb.AppendLine("</tr></thead><tbody>");

                int rowCount = 0;
                while (reader.Read())
                {
                    sb.AppendLine("<tr>");
                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        var value = reader.IsDBNull(i) ? "-" : reader.GetValue(i).ToString() ?? "-";
                        sb.AppendLine($"<td>{EscapeHtml(value)}</td>");
                    }
                    sb.AppendLine("</tr>");
                    rowCount++;
                }

                sb.AppendLine("</tbody></table>");
                sb.AppendLine($"<div class='row-count'>{rowCount} نتيجة</div>");
                sb.AppendLine("</div>");

                Debug.WriteLine($"[SQL] Executed successfully, {rowCount} rows");
                return sb.ToString();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SQL] ExecuteQuery error: {ex.Message}");
                return $"<div class='error-message'>خطأ في تنفيذ الاستعلام: {EscapeHtml(ex.Message)}</div>";
            }
        }

        private static string EscapeHtml(string text) =>
            text.Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;")
                .Replace("\"", "&quot;");

        public static readonly Dictionary<string, object[]> _toolCategories = new()
        {
            ["datetime"] =
            [
                new {
                type = "function",
                function = new {
                    name        = "get_current_datetime",
                    description = "Returns the current date and time",
                    parameters  = new { type = "object", properties = new { } }}
                }
            ],

            ["database"] =
            [
                new {
                type = "function",
                function = new {
                    name        = "query_database",
                    description = "Queries the database and returns results as a table",
                    parameters  = new {
                        type       = "object",
                        properties = new {
                            question = new {
                                type        = "string",
                                description = "The user's question in natural language"
                            }
                    },
                    required = new[] { "question" }
                    }
                }
                }
            ],

            ["system_info"] =
            [
                new {
            type = "function",
            function = new {
                name        = "get_system_info",
                description = "Returns computer hardware and OS specifications",
                parameters  = new {
                    type       = "object",
                    properties = new {
                        category = new {
                            type        = "string",
                            description = "Category: cpu, ram, gpu, disk, os, all",
                            @enum       = new[] { "cpu", "ram", "gpu", "disk", "os", "all" }
                        }
                    },
                    required = new[] { "category" }
                }
            }
        }
            ],
            ["web_search"] =
            [
                new {
                    type = "function",
                    function = new {
                        name        = "web_search",
                        description = "Searches the web and returns summarized results with deep analysis",
                        parameters  = new {
                            type       = "object",
                            properties = new {
                                query = new {
                                    type        = "string",
                                    description = "The search query"
                                }
                            },
                            required = new[] { "query" }
                        }
                    }
                }
            ],
        };

        public static async Task<object[]> RouteToolsAsync(CancellationToken token)
        {
            var categoryList = string.Join(", ", _toolCategories.Keys);

            var prompt = $"""
                Available categories: {categoryList}, none

                Examples:
                Question: What time is it? → datetime
                Question: كم الساعة؟ → datetime
                Question: وش الوقت؟ → datetime
                Question: show sales this month → database
                Question: مبيعات الشهر الحالي → database
                Question: كم عدد العملاء؟ → database
                Question: what is my CPU? → system_info
                Question: كم سعة الرام؟ → system_info
                Question: ما مواصفات جهازي؟ → system_info
                Question: كم مساحة الهارد؟ → system_info
                Question: ما نظام التشغيل؟ → system_info
                Question: كم سعة الفيديو كارد؟ → system_info
                Question: What is AI? → none
                Question: كيف حالك؟ → none
                Question: ابحث عن آخر أخبار الذكاء الاصطناعي → web_search
                Question: search for best laptops 2025 → web_search
                Question: ما هي أحدث أخبار تقنية؟ → web_search
                Question: كيف تعمل الطاقة الشمسية؟ → web_search
                Question: ابحث عن علاج السكري → web_search
                Reply with ONLY the category name. No explanation. No Markdown. No extra text.

                Question: {userRequest} →
                """;

            var requestBody = JsonSerializer.Serialize(new
            {
                model = "local-model",
                messages = new[]
                {
                new { role = "system", content = "You are a tool classifier. Reply with category names only." },
                new { role = "user",   content = prompt }
        },
                stream = false,
                max_tokens = 20,
                temperature = 0.0,
                chat_template_kwargs = new { enable_thinking = false }
            });

            try
            {
                using var httpContent = CreateJsonContent(requestBody);
                using var request = new HttpRequestMessage(HttpMethod.Post, $"http://{hostIP}:{portNumber}{hostPath}")
                { Content = httpContent };
                using var response = await Global.HttpClient.SendAsync(request,
                    HttpCompletionOption.ResponseHeadersRead, token);

                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync(token);
                using var doc = JsonDocument.Parse(json);
                var result = doc.RootElement
                                   .GetProperty("choices")[0]
                                   .GetProperty("message")
                                   .GetProperty("content")
                                   .GetString()?.Trim().ToLower() ?? "none";

                result = result.Split('\n')[0].Split('.')[0].Trim();

                RequestToolName=($"[{result}]");

                if (result == "none" || string.IsNullOrWhiteSpace(result))
                    return [];

                var requestedCategories = result
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(c => c.Trim())
                    .Where(c => _toolCategories.ContainsKey(c))
                    .ToList();

                Debug.WriteLine($"[Router] matched: {string.Join(", ", requestedCategories)}");

                var selectedTools = new List<object>();
                foreach (var category in requestedCategories)
                {
                    if (_toolCategories.TryGetValue(category, out var tools))
                        selectedTools.AddRange(tools);
                }

                return [.. selectedTools];
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Router] error: {ex.Message}");
                return [];
            }
        }
        public static async Task<string> ExecuteToolAsync(string toolName, string arguments, CancellationToken token)
        {
            // استخرج arguments
            string question = userRequest;
            string category = "all";
            try
            {
                if (!string.IsNullOrWhiteSpace(arguments))
                {
                    using var doc = JsonDocument.Parse(arguments);
                    if (doc.RootElement.TryGetProperty("question", out var q))
                        question = q.GetString() ?? userRequest;
                    if (doc.RootElement.TryGetProperty("category", out var cat))
                        category = cat.GetString() ?? "all";
                }
            }
            catch { }

            return toolName switch
            {
                "get_current_datetime" => $"توقيت الجهاز الحالي : <br>"+DateTime.Now.ToString("dddd, dd MMMM yyyy - hh:mm:ss tt"),
                "query_database" => await ExecuteSqlToolAsync(question, token),
                "get_system_info" => GetSystemInfo(category),
                "web_search" => await ExecuteWebSearchAsync(
                    !string.IsNullOrEmpty(arguments)
                        ? JsonDocument.Parse(arguments).RootElement
                            .TryGetProperty("query", out var q) ? q.GetString() ?? userRequest : userRequest
                        : userRequest,
                    token),// ✅ جديد
                _ => $"Tool '{toolName}' غير معروف"
            };
        }

        public static string GetSystemInfo(string category)
        {
            return category.ToLower() switch
            {
                "cpu" => GetCpuInfo(),
                "ram" => GetRamInfo(),
                "gpu" => GetGpuInfo(),
                "disk" => GetDiskInfo(),
                "os" => GetOsInfo(),
                "all" => GetAllInfo(),
                _ => GetAllInfo()
            };
        }
        public static string GetCpuInfo()
        {
            try
            {
                var sb = new StringBuilder();
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_Processor");
                foreach (ManagementObject obj in searcher.Get())
                {
                    sb.AppendLine($"CPU Name: {obj["Name"]}");
                    sb.AppendLine($"Cores: {obj["NumberOfCores"]}");
                    sb.AppendLine($"Logical Processors: {obj["NumberOfLogicalProcessors"]}");
                    sb.AppendLine($"Max Clock Speed: {obj["MaxClockSpeed"]} MHz");
                    sb.AppendLine($"Architecture: {(obj["AddressWidth"]?.ToString() == "64" ? "x64" : "x86")}");
                    sb.AppendLine($"Cache L2: {obj["L2CacheSize"]} KB");
                    sb.AppendLine($"Cache L3: {obj["L3CacheSize"]} KB");
                }
                return sb.ToString().Trim();
            }
            catch (Exception ex)
            {
                return $"Error getting CPU info: {ex.Message}";
            }
        }

        public static string GetRamInfo()
        {
            try
            {
                var sb = new StringBuilder();
                long totalBytes = 0;
                long availableBytes = 0;

                using var perfSearcher = new ManagementObjectSearcher("SELECT * FROM Win32_OperatingSystem");
                foreach (ManagementObject obj in perfSearcher.Get())
                {
                    totalBytes = Convert.ToInt64(obj["TotalVisibleMemorySize"]) * 1024;
                    availableBytes = Convert.ToInt64(obj["FreePhysicalMemory"]) * 1024;
                }

                long usedBytes = totalBytes - availableBytes;
                sb.AppendLine($"Total RAM: {totalBytes / (1024 * 1024 * 1024.0):F1} GB");
                sb.AppendLine($"Used RAM: {usedBytes / (1024 * 1024 * 1024.0):F1} GB");
                sb.AppendLine($"Available RAM: {availableBytes / (1024 * 1024 * 1024.0):F1} GB");
                sb.AppendLine($"Usage: {(usedBytes * 100.0 / totalBytes):F1}%");

                using var ramSearcher = new ManagementObjectSearcher("SELECT * FROM Win32_PhysicalMemory");
                int stickNum = 1;
                foreach (ManagementObject obj in ramSearcher.Get())
                {
                    long size = Convert.ToInt64(obj["Capacity"]);
                    string speed = obj["Speed"]?.ToString() ?? "N/A";
                    string type = GetMemoryType(obj["MemoryType"]?.ToString() ?? "0");
                    sb.AppendLine($"Stick {stickNum}: {size / (1024 * 1024 * 1024.0):F0} GB {type} @ {speed} MHz");
                    stickNum++;
                }

                return sb.ToString().Trim();
            }
            catch (Exception ex)
            {
                return $"Error getting RAM info: {ex.Message}";
            }
        }

        public static string GetMemoryType(string typeCode)
        {
            return typeCode switch
            {
                "20" => "DDR",
                "21" => "DDR2",
                "24" => "DDR3",
                "26" => "DDR4",
                "34" => "DDR5",
                _ => "DDR"
            };
        }

        public static string GetGpuInfo()
        {
            try
            {
                var sb = new StringBuilder();
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_VideoController");
                int gpuNum = 1;
                foreach (ManagementObject obj in searcher.Get())
                {
                    string name = obj["Name"]?.ToString() ?? "Unknown";
                    // تجاهل الـ virtual adapters
                    if (name.Contains("Microsoft", StringComparison.OrdinalIgnoreCase) &&
                        name.Contains("Basic", StringComparison.OrdinalIgnoreCase))
                        continue;

                    long vram = Convert.ToInt64(obj["AdapterRAM"] ?? 0);
                    sb.AppendLine($"GPU {gpuNum}: {name}");
                    sb.AppendLine($"VRAM: {vram / (1024 * 1024 * 1024.0):F1} GB");
                    sb.AppendLine($"Driver Version: {obj["DriverVersion"]}");
                    sb.AppendLine($"Resolution: {obj["CurrentHorizontalResolution"]}x{obj["CurrentVerticalResolution"]}");
                    sb.AppendLine($"Refresh Rate: {obj["CurrentRefreshRate"]} Hz");
                    gpuNum++;
                }
                return sb.ToString().Trim();
            }
            catch (Exception ex)
            {
                return $"Error getting GPU info: {ex.Message}";
            }
        }

        public static string GetDiskInfo()
        {
            try
            {
                var sb = new StringBuilder();
                foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady))
                {
                    sb.AppendLine($"Drive {drive.Name}");
                    sb.AppendLine($"  Label: {drive.VolumeLabel}");
                    sb.AppendLine($"  Type: {drive.DriveType}");
                    sb.AppendLine($"  Format: {drive.DriveFormat}");
                    sb.AppendLine($"  Total: {drive.TotalSize / (1024 * 1024 * 1024.0):F1} GB");
                    sb.AppendLine($"  Free: {drive.AvailableFreeSpace / (1024 * 1024 * 1024.0):F1} GB");
                    sb.AppendLine($"  Used: {(drive.TotalSize - drive.AvailableFreeSpace) / (1024 * 1024 * 1024.0):F1} GB");
                    sb.AppendLine($"  Usage: {((drive.TotalSize - drive.AvailableFreeSpace) * 100.0 / drive.TotalSize):F1}%");
                }
                return sb.ToString().Trim();
            }
            catch (Exception ex)
            {
                return $"Error getting disk info: {ex.Message}";
            }
        }

        public static string GetOsInfo()
        {
            try
            {
                var sb = new StringBuilder();
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_OperatingSystem");
                foreach (ManagementObject obj in searcher.Get())
                {
                    sb.AppendLine($"OS: {obj["Caption"]}");
                    sb.AppendLine($"Version: {obj["Version"]}");
                    sb.AppendLine($"Build: {obj["BuildNumber"]}");
                    sb.AppendLine($"Architecture: {obj["OSArchitecture"]}");
                    sb.AppendLine($"Install Date: {ManagementDateTimeConverter.ToDateTime(obj["InstallDate"].ToString()).ToShortDateString()}");
                    sb.AppendLine($"Last Boot: {ManagementDateTimeConverter.ToDateTime(obj["LastBootUpTime"].ToString())}");
                }

                sb.AppendLine($"Machine Name: {Environment.MachineName}");
                sb.AppendLine($"User: {Environment.UserName}");
                sb.AppendLine($".NET Version: {RuntimeInformation.FrameworkDescription}");

                return sb.ToString().Trim();
            }
            catch (Exception ex)
            {
                return $"Error getting OS info: {ex.Message}";
            }
        }

        public static string GetAllInfo()
        {
            return $"""
        === CPU ===
        {GetCpuInfo()}

        === RAM ===
        {GetRamInfo()}

        === GPU ===
        {GetGpuInfo()}

        === Disks ===
        {GetDiskInfo()}

        === OS ===
        {GetOsInfo()}
        """;
        }

    }
}

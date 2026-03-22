using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using static AI_Agent.Global;

namespace AI_Agent
{
    internal class Websearchtool
    {
        private const int SearchResultsCount = 2;
        private const int PageContentMaxChars = 250;
        public static string LastSearchDisplayContent = "";

        private static readonly HttpClient SearchClient =
            new(new HttpClientHandler { UseProxy = true, AllowAutoRedirect = true })
            {
                Timeout = TimeSpan.FromSeconds(120),
            };

        public static async Task<string> ExecuteWebSearchAsync(string query, CancellationToken token)
        {
            Debug.WriteLine($"[Search] query: {query}");

            LastSearchDisplayContent = "";

            if (string.IsNullOrWhiteSpace(LangSearchApiKey))
                return "خطأ: لم يتم إعداد مفتاح LangSearch API";

            var results = await SearchLangSearchAsync(query, token);

            if (results.Count == 0)
                return $"لم أجد نتائج للبحث عن: {query}";

            Debug.WriteLine($"[Search] found {results.Count} results");

            var summaries = new List<PageSummary>();
            foreach (var result in results.Take(SearchResultsCount))
            {
                if (token.IsCancellationRequested) break;

                if (!string.IsNullOrWhiteSpace(result.Summary))
                {
                    summaries.Add(new PageSummary(result.Title, result.Url, result.Summary));
                    Debug.WriteLine($"[Search] used API summary: {result.Url}");
                    continue;
                }

                var content = await FetchPageContentAsync(result.Url, token);
                var summary = string.IsNullOrWhiteSpace(content)
                    ? new PageSummary(result.Title, result.Url, result.Snippet)
                    : await SummarizePageAsync(result, content, query, token);

                summaries.Add(summary);
                Debug.WriteLine($"[Search] processed: {result.Url}");
            }

            if (summaries.Count == 0)
                return "لم أتمكن من قراءة محتوى الصفحات";

            // ✅ بناء محتويين منفصلين
            LastSearchDisplayContent = BuildDisplayContent(query, summaries);
            return BuildPromptContext(query, summaries);
        }


        // ====================================================
        // البحث عبر LangSearch API
        // ====================================================
        private record SearchResult(
            string Title,
            string Url,
            string Snippet,
            string Summary = "");

        private static async Task<List<SearchResult>> SearchLangSearchAsync(string query, CancellationToken token)
        {
            var results = new List<SearchResult>();
            try
            {
                var requestBody = JsonSerializer.Serialize(new
                {
                    query = query,
                    freshness = "noLimit",
                    summary = true,
                    count = SearchResultsCount * 2
                });

                using var request = new HttpRequestMessage(
                    HttpMethod.Post, "https://api.langsearch.com/v1/web-search");

                request.Headers.Add("Authorization", $"Bearer {LangSearchApiKey}");
                request.Content = new StringContent(
                    requestBody, System.Text.Encoding.UTF8, "application/json");

                using var response = await SearchClient.SendAsync(request, token);

                if (!response.IsSuccessStatusCode)
                {
                    var err = await response.Content.ReadAsStringAsync(token);
                    Debug.WriteLine($"[Search] LangSearch error: {err}");
                    return results;
                }

                var json = await response.Content.ReadAsStringAsync(token);
                Debug.WriteLine($"[Search] response length: {json.Length}");

                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                if (root.TryGetProperty("code", out var code) && code.GetInt32() != 200)
                {
                    Debug.WriteLine($"[Search] error code: {code}");
                    return results;
                }

                if (!root.TryGetProperty("data", out var data)) return results;
                if (!data.TryGetProperty("webPages", out var webPages)) return results;
                if (!webPages.TryGetProperty("value", out var value)) return results;

                foreach (var item in value.EnumerateArray())
                {
                    if (results.Count >= SearchResultsCount * 2) break;

                    string title = item.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
                    string url = item.TryGetProperty("url", out var u) ? u.GetString() ?? "" : "";
                    string snippet = item.TryGetProperty("snippet", out var s) ? s.GetString() ?? "" : "";
                    string summary = item.TryGetProperty("summary", out var sm) ? sm.GetString() ?? "" : "";

                    if (!string.IsNullOrEmpty(url) && url.StartsWith("http"))
                    {
                        results.Add(new SearchResult(title, url, snippet, summary));
                        Debug.WriteLine($"[Search] result: {title}");
                    }
                }

                Debug.WriteLine($"[Search] total results: {results.Count}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Search] LangSearch error: {ex.Message}");
            }

            return results.Take(SearchResultsCount).ToList();
        }


        // ====================================================
        // قراءة محتوى الصفحة
        // ====================================================
        private static async Task<string> FetchPageContentAsync(
            string url, CancellationToken token)
        {
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, cts.Token);

                var html = await SearchClient.GetStringAsync(url, linked.Token);
                return ExtractTextFromHtml(html);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Search] Fetch error {url}: {ex.Message}");
                return "";
            }
        }

        private static string ExtractTextFromHtml(string html)
        {
            try
            {
                html = RemoveHtmlSection(html, "script");
                html = RemoveHtmlSection(html, "style");
                html = RemoveHtmlSection(html, "nav");
                html = RemoveHtmlSection(html, "footer");
                html = RemoveHtmlSection(html, "header");
                html = RemoveHtmlSection(html, "link");
                html = RemoveHtmlSection(html, "img");

                string text = StripHtmlTags(html);

                var lines = text.Split('\n')
                    .Select(l => l.Trim())
                    .Where(l => l.Length > 40)
                    .Distinct();

                text = string.Join("\n", lines);

                if (text.Length > PageContentMaxChars)
                    text = text[..PageContentMaxChars] + "...";

                return text;
            }
            catch { return ""; }
        }

        private static string RemoveHtmlSection(string html, string tag)
        {
            int start;
            while ((start = html.IndexOf($"<{tag}", StringComparison.OrdinalIgnoreCase)) >= 0)
            {
                int end = html.IndexOf($"</{tag}>", start, StringComparison.OrdinalIgnoreCase);
                if (end < 0) break;
                html = html[..start] + html[(end + tag.Length + 3)..];
            }
            return html;
        }

        private static string StripHtmlTags(string html)
        {
            var sb = new StringBuilder();
            bool inTag = false;
            foreach (char c in html)
            {
                if (c == '<') inTag = true;
                else if (c == '>') inTag = false;
                else if (!inTag) sb.Append(c);
            }
            return WebUtility.HtmlDecode(sb.ToString());
        }


        // ====================================================
        // تلخيص الصفحة
        // ====================================================
        private record PageSummary(string Title, string Url, string Summary);

        private static async Task<PageSummary> SummarizePageAsync(
            SearchResult result, string content, string query, CancellationToken token)
        {
            var trimmedContent = content.Length > 2000 ? content[..2000] + "..." : content;

            var prompt = $"""
                    Summarize the following web page in relation to: "{query}"
                    Focus only on relevant information.
                    Reply in the same language as the query.
                    Keep it under 100 words.
 
                    Page: {result.Title}
                    Content:
                    {trimmedContent}
                    """;

            var requestBody = JsonSerializer.Serialize(new
            {
                model = "local-model",
                messages = new[]
                {
                    new { role = "system", content = "You are a concise web content summarizer." },
                    new { role = "user",   content = prompt }
                },
                stream = false,
                max_tokens = 2000,
                temperature = 0.8,
                chat_template_kwargs = new { enable_thinking = false }
            });

            try
            {
                using var httpContent = CreateJsonContent(requestBody);
                using var request = new HttpRequestMessage(HttpMethod.Post,
                    $"http://{hostIP}:{portNumber}{hostPath}")
                { Content = httpContent };

                using var response = await Global.HttpClient.SendAsync(request, token);
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync(token);
                using var doc = JsonDocument.Parse(json);
                var summary = doc.RootElement
                                   .GetProperty("choices")[0]
                                   .GetProperty("message")
                                   .GetProperty("content")
                                   .GetString()?.Trim() ?? result.Snippet;

                return new PageSummary(result.Title, result.Url, summary);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Search] Summarize error: {ex.Message}");
                return new PageSummary(result.Title, result.Url, result.Snippet);
            }
        }


        // ====================================================
        // ما يُعرض للمستخدم - بدون برومبت
        // ====================================================
        private static string BuildDisplayContent(string query, List<PageSummary> summaries)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"🔍 نتائج البحث عن: **{query}**");
            sb.AppendLine();

            for (int i = 0; i < summaries.Count; i++)
            {
                var s = summaries[i];
                sb.AppendLine($"**[{i + 1}] {s.Title}**");
                sb.AppendLine($"🔗 {s.Url}");
                sb.AppendLine(s.Summary);
                sb.AppendLine();
            }

            return sb.ToString().Trim();
        }


        // ====================================================
        // ما يُرسل للنموذج - مع البرومبت
        // ====================================================
        private static string BuildPromptContext(string query, List<PageSummary> summaries)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"Web search results for: \"{query}\"");

            for (int i = 0; i < summaries.Count; i++)
            {
                var s = summaries[i];
                sb.AppendLine($"\n[Source {i + 1}]: {s.Title}");
                sb.AppendLine($"URL: {s.Url}");
                sb.AppendLine(s.Summary);
            }

            sb.AppendLine("Based on the above sources, provide a comprehensive analysis in the user's language.");

            return sb.ToString();
        }
    }
}

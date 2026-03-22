using Microsoft.Data.Sqlite;
using Microsoft.Web.WebView2.Core;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using static AI_Agent.Global;

namespace AI_Agent
{
    public partial class FormSettings : Form
    {
        public FormSettings()
        {
            InitializeComponent();
            _ = InitializeWebViewAsync(webView2Settings, wwwSettingsPath);
        }

        private void WebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            string json = e.WebMessageAsJson;
            var doc = JsonDocument.Parse(json);

            if (doc.RootElement.TryGetProperty("action", out var action))
            {
                if (action.GetString() == "bulkUpdate")
                {
                    var changes = doc.RootElement.GetProperty("changes");
                    foreach (var change in changes.EnumerateObject())
                    {
                        _ = UpdateSettingInDatabase(change.Name, newValue: change.Value.GetString() ?? string.Empty);
                    }
                }
            }
        }

        public async Task SendSettingsToWebViewAsync()
        {
            var settings = LoadSettingsFromDatabase();
            var options = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };
            var json = JsonSerializer.Serialize(settings, options);
            webView2Settings.CoreWebView2.PostWebMessageAsJson(json);
        }

        public static List<AppSetting> LoadSettingsFromDatabase()
        {
            var list = new List<AppSetting>();

            using var conn = new SqliteConnection(connectionDbSettings);
            conn.Open();

            using var cmd = new SqliteCommand("SELECT * FROM AppSettings ORDER BY SettingCategory, SettingKey", conn);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                list.Add(new AppSetting
                {
                    SettingId = reader.GetInt32(reader.GetOrdinal("SettingId")),
                    SettingKey = reader.GetString(reader.GetOrdinal("SettingKey")),
                    SettingValue = reader["SettingValue"]?.ToString() ?? string.Empty,
                    SettingCategory = reader["SettingCategory"]?.ToString() ?? string.Empty,
                    SettingType = reader.GetString(reader.GetOrdinal("SettingType")),
                    SettingOptions = reader["SettingOptions"]?.ToString() ?? string.Empty,
                    SettingLabel = reader["SettingLabel"]?.ToString() ?? string.Empty,
                    SettingHint = reader["SettingHint"]?.ToString() ?? string.Empty,
                    LastUpdatedUtc = reader["LastUpdatedUtc"]?.ToString() ?? string.Empty
                });
            }

            conn.Close();
            return list;
        }

        public static bool UpdateSettingInDatabase(string key, string newValue)
        {
            try
            {
                using var conn = new SqliteConnection(connectionDbSettings);
                conn.Open();

                using var cmd = new SqliteCommand(@"UPDATE AppSettings
                    SET SettingValue = @value WHERE SettingKey = @key;", conn);

                cmd.Parameters.AddWithValue("@value", newValue);
                cmd.Parameters.AddWithValue("@key", key);

                int affected = cmd.ExecuteNonQuery();
                conn.Close();

                return affected > 0;
            }
            catch
            {
                return false;
            }
        }

        private async void FormSettings_Load(object sender, EventArgs e)
        {
        }

        private void webView21_NavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            _ = SendSettingsToWebViewAsync();
        }
    }
}
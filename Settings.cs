using System;
using System.Collections.Generic;
using System.Text;

namespace AI_Agent
{
    public class ConfigMessage
    {
        public string Action { get; set; }
        public string Key { get; set; }
        public string Value { get; set; }
    }
    public class AppSetting
    {
        public int SettingId { get; set; }
        public string SettingKey { get; set; }
        public string SettingValue { get; set; }
        public string SettingCategory { get; set; }
        public string SettingType { get; set; }
        public string SettingOptions { get; set; }
        public string SettingLabel { get; set; }
        public string SettingHint { get; set; }
        public string LastUpdatedUtc { get; set; }
    }
}

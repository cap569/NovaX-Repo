using System;
using System.Collections.Generic;

namespace NovaX.Models
{
    public class FastFlagModel
    {
        public string Name { get; set; } = string.Empty;
        public string Key { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Category { get; set; } = "General";
        public bool IsEnabled { get; set; }
    }

    public class FastFlagPreset
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public Dictionary<string, object> Flags { get; set; } = new();
    }
}

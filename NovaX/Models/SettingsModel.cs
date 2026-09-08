using System.Collections.Generic;

namespace NovaX.Models
{
    public class SettingsModel
    {
        public bool TopMost { get; set; } = false;
        public bool AutoUpdateEnabled { get; set; } = true;
        public bool AutoInject { get; set; } = false;
        public bool AutoExecute { get; set; } = true;
        public bool ClearOnExecute { get; set; } = false;
        public bool FpsUnlocker { get; set; } = true;
        public int TargetFps { get; set; } = 99999;
        public bool MultiInstanceEnabled { get; set; } = false;
        public bool PotatoModeEnabled { get; set; } = false;
        public bool TelemetryBlockEnabled { get; set; } = false;
        public double WindowOpacity { get; set; } = 1.0;
        public int EditorFontSize { get; set; } = 14;
        public bool MinimapEnabled { get; set; } = true;
        public bool WordWrapEnabled { get; set; } = false;
        public string Theme { get; set; } = "NovaX";
        public string CustomAccentHex { get; set; } = "#2684ff";
        public string Language { get; set; } = "en";
        public double WindowWidth { get; set; } = 956;
        public double WindowHeight { get; set; } = 580;
        public double SidebarWidth { get; set; } = 190.4;
        public bool DiscordRpcEnabled { get; set; } = true;
        public string DiscordRpcDetails { get; set; } = "Editing Main.luau";
        public string DiscordRpcState { get; set; } = "NovaX V2.3.5";
        public string DiscordRpcClientId { get; set; } = "1541885330506911784";
        public bool DiscordRpcShowGame { get; set; } = false;
        public string DiscordRpcLargeImageUrl { get; set; } = "https://cdn.corenexis.com/files/b/91718921440.png";
        public string DiscordRpcLargeImageText { get; set; } = "NovaX V2.3.5";
        public string DiscordRpcSmallImageText { get; set; } = "Rogue - Level 100";
        public string DiscordRpcPartyId { get; set; } = "ae488379-351d-4a4f-ad32-2b9b01c91657";
        public int DiscordRpcPartySize { get; set; } = 1;
        public int DiscordRpcPartyMax { get; set; } = 1;
        public long DiscordRpcStartTimestamp { get; set; } = 1507665886;
        public long DiscordRpcEndTimestamp { get; set; } = 150766588888;
        public bool IsMaximized { get; set; } = false;
        public List<string> FavoriteScriptIds { get; set; } = new();
        public bool IsScriptDrawerOpen { get; set; } = true;
        public string EditorFontFamily { get; set; } = "JetBrains Mono";
        public double GlowIntensity { get; set; } = 1.0;
        public string AttachNotifyTitle { get; set; } = "NovaX V2.3.5";
        public string AttachNotifyBody { get; set; } = "Successfully Attached!";
        public bool ConsoleAutoScroll { get; set; } = true;
        public bool HasCompletedWelcome { get; set; } = false;
        public bool FirstRunCompleted { get; set; } = false;
    }
}

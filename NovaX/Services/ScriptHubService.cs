using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using NovaX.Models;

namespace NovaX.Services
{
    public class ScriptHubService
    {
        private static ScriptHubService? _instance;
        public static ScriptHubService Instance => _instance ??= new ScriptHubService();

        private readonly HttpClient _httpClient;
        public ObservableCollection<ScriptItemModel> Scripts { get; } = new ObservableCollection<ScriptItemModel>();
        public ObservableCollection<ScriptItemModel> ScriptBloxScripts { get; } = new ObservableCollection<ScriptItemModel>();
        public string ScriptsDirectory => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "scripts");

        public bool IsLoadingScriptBlox { get; private set; }
        public event Action? OnScriptBloxLoaded;

        public ScriptHubService()
        {
            _httpClient = new HttpClient();
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "NovaX-Executor/2.1");
            _httpClient.Timeout = TimeSpan.FromSeconds(8);

            EnsureScriptsDirectory();
            LoadLocalAndBuiltInScripts();
            _ = FetchScriptBloxScriptsAsync();
            _ = FetchCommunityCloudHubsAsync();
        }

        public void EnsureScriptsDirectory()
        {
            try
            {
                if (!Directory.Exists(ScriptsDirectory))
                {
                    Directory.CreateDirectory(ScriptsDirectory);
                }
            }
            catch { }
        }

        public void LoadLocalAndBuiltInScripts()
        {
            Scripts.Clear();

            Scripts.Add(new ScriptItemModel
            {
                Title = "Infinite Yield FE",
                Description = "The legendary admin commands suite with over 200+ features.",
                Category = "Admin",
                Icon = "GeoCode",
                IsBuiltIn = true,
                GameName = "Universal",
                Views = 2400000,
                IsVerified = true,
                ScriptCode = "loadstring(game:HttpGet('https://raw.githubusercontent.com/EdgeIY/infiniteyield/master/source'))()"
            });

            Scripts.Add(new ScriptItemModel
            {
                Title = "Dex Explorer V4",
                Description = "Full in-game hierarchy explorer, remote caller & property modifier.",
                Category = "Utilities",
                Icon = "GeoSearch",
                IsBuiltIn = true,
                GameName = "Universal",
                Views = 1850000,
                IsVerified = true,
                ScriptCode = "loadstring(game:HttpGet('https://raw.githubusercontent.com/infyiff/backup/main/dex.lua'))()"
            });

            Scripts.Add(new ScriptItemModel
            {
                Title = "SimpleSpy V2.2",
                Description = "Real-time RemoteEvent and RemoteFunction logger and code generator.",
                Category = "Utilities",
                Icon = "GeoPulse",
                IsBuiltIn = true,
                GameName = "Universal",
                Views = 950000,
                IsVerified = true,
                ScriptCode = "loadstring(game:HttpGet('https://raw.githubusercontent.com/exxtremestuffs/SimpleSpySource/master/SimpleSpy.lua'))()"
            });

            Scripts.Add(new ScriptItemModel
            {
                Title = "Hydroxide Luau Inspector",
                Description = "Advanced Luau dynamic analysis suite with Upvalue, Constant and Closure spy.",
                Category = "Utilities",
                Icon = "GeoCode",
                IsBuiltIn = true,
                GameName = "Universal",
                Views = 620000,
                IsVerified = true,
                ScriptCode = "loadstring(game:HttpGet('https://raw.githubusercontent.com/Upbolt/Hydroxide/revision/init.lua'))()"
            });

            Scripts.Add(new ScriptItemModel
            {
                Title = "UNC Environment Benchmark",
                Description = "Official Unified Naming Convention compatibility and standard tests.",
                Category = "Testing",
                Icon = "GeoCheckCircle",
                IsBuiltIn = true,
                GameName = "Universal",
                Views = 380000,
                IsVerified = true,
                ScriptCode = "loadstring(game:HttpGet('https://raw.githubusercontent.com/unified-naming-convention/NamingStandard/main/UNCCheckEnv.lua'))()"
            });

            Scripts.Add(new ScriptItemModel
            {
                Title = "Fly & Noclip GUI",
                Description = "Smooth flying navigation and wall clipping controller with configurable speed.",
                Category = "Utilities",
                Icon = "GeoRocket",
                IsBuiltIn = true,
                GameName = "Universal",
                Views = 780000,
                IsVerified = true,
                ScriptCode = "loadstring(game:HttpGet('https://raw.githubusercontent.com/EdgeIY/infiniteyield/master/source'))()"
            });

            Scripts.Add(new ScriptItemModel
            {
                Title = "Universal Visuals & ESP",
                Description = "Chams, Box ESP and tracers highlight with NovaX glow for all games.",
                Category = "Visuals",
                Icon = "GeoEye",
                IsBuiltIn = true,
                GameName = "Universal",
                Views = 510000,
                IsVerified = true,
                ScriptCode = @"-- Universal Highlight ESP (NovaX V2)
local Players = game:GetService('Players')
local LocalPlayer = Players.LocalPlayer

local function applyEsp(player)
    if player == LocalPlayer then return end
    local function onChar(char)
        local highlight = Instance.new('Highlight')
        highlight.FillColor = Color3.fromRGB(38, 132, 255)
        highlight.OutlineColor = Color3.fromRGB(255, 255, 255)
        highlight.FillTransparency = 0.5
        highlight.OutlineTransparency = 0
        highlight.Parent = char
    end
    player.CharacterAdded:Connect(onChar)
    if player.Character then onChar(player.Character) end
end

for _, p in ipairs(Players:GetPlayers()) do applyEsp(p) end
Players.PlayerAdded:Connect(applyEsp)
print('[NovaX] Universal ESP Activated!')"
            });

            Scripts.Add(new ScriptItemModel
            {
                Title = "Blox Fruits — Redz Hub",
                Description = "Top rated auto-farm, mastery, sea events, auto raid & auto quest hub.",
                Category = "GameHubs",
                Icon = "GeoSword",
                IsBuiltIn = true,
                GameName = "Blox Fruits",
                Views = 3100000,
                IsVerified = true,
                ScriptCode = "loadstring(game:HttpGet('https://raw.githubusercontent.com/realredz/BloxFruits/main/Source.lua'))()"
            });

            Scripts.Add(new ScriptItemModel
            {
                Title = "Blox Fruits — Hoho Hub V3",
                Description = "Fast fruit sniper, auto bounty, auto dungeon and sea beasts farm.",
                Category = "GameHubs",
                Icon = "GeoSword",
                IsBuiltIn = true,
                GameName = "Blox Fruits",
                Views = 2400000,
                IsVerified = true,
                ScriptCode = "loadstring(game:HttpGet('https://raw.githubusercontent.com/acsu123/HOHO_HUB/main/HoHoHub.lua'))()"
            });

            Scripts.Add(new ScriptItemModel
            {
                Title = "Rivals — Sheeshable Hub",
                Description = "Silent aimbot, weapon modifications, player chams and rage visuals.",
                Category = "GameHubs",
                Icon = "GeoTarget",
                IsBuiltIn = true,
                GameName = "Rivals",
                Views = 1900000,
                IsVerified = true,
                ScriptCode = "loadstring(game:HttpGet('https://raw.githubusercontent.com/Sheeshable/Rivals/main/source.lua'))()"
            });

            Scripts.Add(new ScriptItemModel
            {
                Title = "Fisch — Speed Hub X",
                Description = "Auto fishing, perfect cast, auto sell, infinite gold and rod teleports.",
                Category = "GameHubs",
                Icon = "GeoFish",
                IsBuiltIn = true,
                GameName = "Fisch",
                Views = 1650000,
                IsVerified = true,
                ScriptCode = "loadstring(game:HttpGet('https://raw.githubusercontent.com/AhmadV99/Speed-Hub-X/main/Speed%20Hub%20X.lua'))()"
            });

            Scripts.Add(new ScriptItemModel
            {
                Title = "Brookhaven — Ice Hub",
                Description = "FE avatar troll, house admin, speed boost, vehicle flight & unlocks.",
                Category = "GameHubs",
                Icon = "GeoGlobe",
                IsBuiltIn = true,
                GameName = "Brookhaven RP",
                Views = 1450000,
                IsVerified = true,
                ScriptCode = "loadstring(game:HttpGet('https://raw.githubusercontent.com/IceMå±…/IceHub/main/Brookhaven.lua'))()"
            });

            Scripts.Add(new ScriptItemModel
            {
                Title = "TSB — KJ Moveset & Combos",
                Description = "The Strongest Battlegrounds auto combo, KJ awakening and side dash.",
                Category = "GameHubs",
                Icon = "GeoLightning",
                IsBuiltIn = true,
                GameName = "Strongest Battlegrounds",
                Views = 1380000,
                IsVerified = true,
                ScriptCode = "loadstring(game:HttpGet('https://raw.githubusercontent.com/skibiditoilet/KJ/main/source.lua'))()"
            });

            Scripts.Add(new ScriptItemModel
            {
                Title = "Blade Ball — Auto Parry",
                Description = "Automated AI parry timing, curved ball predictions and visual trajectory.",
                Category = "GameHubs",
                Icon = "GeoTarget",
                IsBuiltIn = true,
                GameName = "Blade Ball",
                Views = 2200000,
                IsVerified = true,
                ScriptCode = "loadstring(game:HttpGet('https://raw.githubusercontent.com/FFJ1/Roblox-Exploits/main/scripts/BladeBall.lua'))()"
            });

            Scripts.Add(new ScriptItemModel
            {
                Title = "MM2 — Eclipse Hub",
                Description = "Murder Mystery 2 auto farm coins, silent aim for sheriff & godmode.",
                Category = "GameHubs",
                Icon = "GeoSword",
                IsBuiltIn = true,
                GameName = "Murder Mystery 2",
                Views = 1750000,
                IsVerified = true,
                ScriptCode = "loadstring(game:HttpGet('https://raw.githubusercontent.com/Ethanoj1/EclipseMM2/master/Source'))()"
            });

            Scripts.Add(new ScriptItemModel
            {
                Title = "Doors — MSPaint V2",
                Description = "Complete entities ESP, auto book finder, door unblocker and light speed.",
                Category = "GameHubs",
                Icon = "GeoEye",
                IsBuiltIn = true,
                GameName = "Doors",
                Views = 1600000,
                IsVerified = true,
                ScriptCode = "loadstring(game:HttpGet('https://raw.githubusercontent.com/RegularVynixu/Vynixius/main/Doors/Script.lua'))()"
            });

            Scripts.Add(new ScriptItemModel
            {
                Title = "Arsenal — Owl Hub",
                Description = "Universal FPS aim assist, FOV circle, silent aim and bullet tracers.",
                Category = "GameHubs",
                Icon = "GeoTarget",
                IsBuiltIn = true,
                GameName = "Arsenal",
                Views = 2100000,
                IsVerified = true,
                ScriptCode = "loadstring(game:HttpGet('https://raw.githubusercontent.com/CriShoux/OwlHub/master/OwlHub.txt'))()"
            });

            Scripts.Add(new ScriptItemModel
            {
                Title = "Da Hood — Swagmode Hub",
                Description = "Lock aimbot, anti-lock, fly, speed modification and cash auto grab.",
                Category = "GameHubs",
                Icon = "GeoLightning",
                IsBuiltIn = true,
                GameName = "Da Hood",
                Views = 1950000,
                IsVerified = true,
                ScriptCode = "loadstring(game:HttpGet('https://raw.githubusercontent.com/lerkermer/lua-projects/master/SwagModeV002'))()"
            });

            try
            {
                if (Directory.Exists(ScriptsDirectory))
                {
                    var files = Directory.GetFiles(ScriptsDirectory, "*.*")
                        .Where(f => f.EndsWith(".lua") || f.EndsWith(".luau") || f.EndsWith(".txt"));

                    foreach (var file in files)
                    {
                        string fileName = Path.GetFileName(file);
                        string content = File.ReadAllText(file);
                        Scripts.Add(new ScriptItemModel
                        {
                            Title = Path.GetFileNameWithoutExtension(file),
                            Description = $"Local script from {fileName}",
                            Category = "Local",
                            Icon = "GeoFolder",
                            IsBuiltIn = false,
                            ScriptCode = content,
                            LocalPath = file,
                            GameName = "Local Script"
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"Could not scan local scripts folder: {ex.Message}");
            }

            RefreshFavoriteStates();
        }

        public async Task FetchCommunityCloudHubsAsync()
        {
            await Task.Delay(500);
            App.Current?.Dispatcher?.Invoke(() =>
            {
                OnScriptBloxLoaded?.Invoke();
            });
        }

        public async Task FetchScriptBloxScriptsAsync(string query = "", int page = 1)
        {
            IsLoadingScriptBlox = true;
            try
            {
                string url = string.IsNullOrWhiteSpace(query)
                    ? $"https://scriptblox.com/api/script/fetch?page={page}"
                    : $"https://scriptblox.com/api/script/search?q={Uri.EscapeDataString(query)}&page={page}";

                var response = await _httpClient.GetStringAsync(url);
                using var doc = JsonDocument.Parse(response);

                if (doc.RootElement.TryGetProperty("result", out var resultEl) &&
                    resultEl.TryGetProperty("scripts", out var scriptsArr))
                {
                    App.Current?.Dispatcher?.Invoke(() =>
                    {
                        if (page == 1)
                        {
                            ScriptBloxScripts.Clear();
                        }

                        foreach (var el in scriptsArr.EnumerateArray())
                        {
                            string id = el.TryGetProperty("_id", out var idProp) ? idProp.GetString() ?? "" : "";
                            string title = el.TryGetProperty("title", out var titleProp) ? titleProp.GetString() ?? "Unknown Script" : "Unknown Script";
                            string scriptCode = el.TryGetProperty("script", out var scriptProp) ? scriptProp.GetString() ?? "" : "";
                            int views = el.TryGetProperty("views", out var viewsProp) ? viewsProp.GetInt32() : 0;
                            bool verified = el.TryGetProperty("verified", out var verProp) && verProp.GetBoolean();
                            bool requiresKey = el.TryGetProperty("key", out var keyProp) && keyProp.GetBoolean();

                            string gameName = "Roblox Game";
                            string? imgUrl = null;

                            if (el.TryGetProperty("game", out var gameEl))
                            {
                                if (gameEl.TryGetProperty("name", out var gName)) gameName = gName.GetString() ?? "Roblox";
                                if (gameEl.TryGetProperty("imageUrl", out var gImg)) imgUrl = gImg.GetString();
                            }

                            if (string.IsNullOrEmpty(imgUrl) && el.TryGetProperty("image", out var imgEl))
                            {
                                imgUrl = imgEl.GetString();
                            }

                            if (!string.IsNullOrEmpty(imgUrl) && imgUrl.StartsWith("/"))
                            {
                                imgUrl = "https://scriptblox.com" + imgUrl;
                            }

                            var model = new ScriptItemModel
                            {
                                Id = id,
                                Title = title,
                                Description = $"From ScriptBlox for {gameName}",
                                Category = "ScriptBlox",
                                ScriptCode = scriptCode,
                                Icon = "GeoGlobe",
                                GameName = gameName,
                                ImageUrl = imgUrl,
                                Views = views,
                                IsVerified = verified,
                                RequiresKey = requiresKey,
                                IsScriptBlox = true
                            };

                            ScriptBloxScripts.Add(model);
                        }
                        RefreshFavoriteStates();
                    });
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"ScriptBlox API: {ex.Message}");
            }
            finally
            {
                IsLoadingScriptBlox = false;
                OnScriptBloxLoaded?.Invoke();
            }
        }

        public void RefreshFavoriteStates()
        {
            var favs = ConfigService.Instance.Settings.FavoriteScriptIds;
            foreach (var s in Scripts)
            {
                string key = string.IsNullOrEmpty(s.Id) ? s.Title : s.Id;
                s.IsFavorite = favs.Contains(key);
            }
            foreach (var s in ScriptBloxScripts)
            {
                string key = string.IsNullOrEmpty(s.Id) ? s.Title : s.Id;
                s.IsFavorite = favs.Contains(key);
            }
        }

        public bool ToggleFavorite(ScriptItemModel script)
        {
            var favs = ConfigService.Instance.Settings.FavoriteScriptIds;
            string key = string.IsNullOrEmpty(script.Id) ? script.Title : script.Id;

            if (favs.Contains(key))
            {
                favs.Remove(key);
                script.IsFavorite = false;
            }
            else
            {
                favs.Add(key);
                script.IsFavorite = true;
            }

            ConfigService.Instance.Save();
            return script.IsFavorite;
        }
    }
}


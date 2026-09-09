using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NovaX.Models;

namespace NovaX.Services
{
    public class ScriptHubService
    {
        private static ScriptHubService? _instance;
        public static ScriptHubService Instance => _instance ??= new ScriptHubService();

        private readonly IScriptProvider _provider;
        private readonly Dictionary<(string Query, int Page), (DateTimeOffset Expires, ScriptSearchResult Result)> _cache = new();
        private CancellationTokenSource? _activeSearch;
        private Task? _activeTask;
        private (string Query, int Page) _activeKey;
        private string _loadedQuery = "";
        public string LoadedSearchQuery => _loadedQuery;
        public ScriptSearchStatus LastSearchStatus { get; private set; } = ScriptSearchStatus.Success;
        public int CurrentPage { get; private set; }
        public bool HasMorePages { get; private set; }
        public ObservableCollection<ScriptItemModel> Scripts { get; } = new ObservableCollection<ScriptItemModel>();
        public ObservableCollection<ScriptItemModel> ScriptBloxScripts { get; } = new ObservableCollection<ScriptItemModel>();
        public string ScriptsDirectory => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "scripts");

        public bool IsLoadingScriptBlox { get; private set; }
        public event Action? OnScriptBloxLoaded;

        public ScriptHubService(IScriptProvider? provider = null)
        {
            _provider = provider ?? new ScriptBloxProvider();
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

        // The existing collections and completion event remain the UI contract.
        public async Task FetchScriptBloxScriptsAsync(string query = "", int page = 1,
            CancellationToken cancellationToken = default, bool forceRefresh = false)
        {
            var dispatcher = App.Current?.Dispatcher;
            if (dispatcher != null && !dispatcher.CheckAccess())
            {
                await dispatcher.InvokeAsync(() => FetchScriptBloxScriptsAsync(query, page, cancellationToken, forceRefresh)).Task.Unwrap();
                return;
            }
            cancellationToken.ThrowIfCancellationRequested();
            ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
            query = query?.Trim() ?? "";
            var key = (query, page);
            if (_activeTask is { IsCompleted: false } && _activeKey == key && _activeSearch?.IsCancellationRequested == false)
            {
                await _activeTask.WaitAsync(cancellationToken);
                return;
            }
            _activeSearch?.Cancel();
            var source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _activeSearch = source;
            _activeKey = key;
            _activeTask = FetchPageAsync(key, source, forceRefresh);
            await _activeTask;
            cancellationToken.ThrowIfCancellationRequested();
        }

        private async Task FetchPageAsync((string Query, int Page) key, CancellationTokenSource source, bool forceRefresh)
        {
            IsLoadingScriptBlox = true;
            // Ensure the active task is assigned even for a synchronous cached result.
            await Task.Yield();
            try
            {
                source.Token.ThrowIfCancellationRequested();
                foreach (var expired in _cache.Where(x => x.Value.Expires <= DateTimeOffset.UtcNow
                    || (forceRefresh && x.Key.Query == key.Query)).Select(x => x.Key).ToArray())
                    _cache.Remove(expired);
                ScriptSearchResult result;
                if (!forceRefresh && _cache.TryGetValue(key, out var cached)) result = cached.Result;
                else
                {
                    result = await SearchPagesAsync(key.Query, key.Page, source.Token);
                    source.Token.ThrowIfCancellationRequested();
                    if (result.Status == ScriptSearchStatus.Success)
                    {
                        if (_cache.Count >= 16) _cache.Remove(_cache.MinBy(x => x.Value.Expires).Key);
                        _cache[key] = (DateTimeOffset.UtcNow.AddSeconds(30), result);
                    }
                }
                source.Token.ThrowIfCancellationRequested();
                if (!ReferenceEquals(_activeSearch, source)) return;
                LastSearchStatus = result.Status;
                if (result.Status != ScriptSearchStatus.Success)
                {
                    LogService.Instance.Warn("Script Hub online search unavailable; local scripts remain available.");
                    return;
                }
                // Never mix pages belonging to different searches, or append out of order.
                if (key.Page != 1 && (_loadedQuery != key.Query || key.Page != CurrentPage + 1)) return;
                if (key.Page == 1) ScriptBloxScripts.Clear();
                var ids = ScriptBloxScripts.Where(s => !string.IsNullOrEmpty(s.Id)).Select(s => s.Id).ToHashSet();
                foreach (var model in result.Scripts)
                    if (string.IsNullOrEmpty(model.Id) || ids.Add(model.Id)) ScriptBloxScripts.Add(model);
                _loadedQuery = key.Query;
                CurrentPage = result.Page;
                HasMorePages = result.HasMore;
                RefreshFavoriteStates();
            }
            catch (OperationCanceledException) when (source.IsCancellationRequested)
            {
                // Superseded requests must not clear results or notify over the newer request.
            }
            finally
            {
                if (ReferenceEquals(_activeSearch, source))
                {
                    _activeSearch = null;
                    IsLoadingScriptBlox = false;
                    OnScriptBloxLoaded?.Invoke();
                }
                source.Dispose();
            }
        }
        private async Task<ScriptSearchResult> SearchPagesAsync(string query, int page, CancellationToken cancellationToken)
        {
            // The current UI has no next-page action. Expand explicit searches only,
            // leaving the initial feed and explicit page requests unchanged.
            if (string.IsNullOrWhiteSpace(query) || page != 1)
                return await _provider.SearchAsync(query, page, cancellationToken);

            using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            budget.CancelAfter(TimeSpan.FromSeconds(25));
            var scripts = new List<ScriptItemModel>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            int lastPage = 0;
            bool hasMore = true;
            for (int current = 1; current <= 6 && scripts.Count < 120 && hasMore; current++)
            {
                ScriptSearchResult result;
                try { result = await _provider.SearchAsync(query, current, budget.Token); }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    break; // Retain completed pages when the overall search budget expires.
                }
                cancellationToken.ThrowIfCancellationRequested();
                if (result.Status != ScriptSearchStatus.Success)
                {
                    if (lastPage == 0) return result;
                    break;
                }
                foreach (var script in result.Scripts)
                {
                    string id = !string.IsNullOrEmpty(script.Id) ? script.Id
                        : Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                            System.Text.Encoding.UTF8.GetBytes(script.Title + "\n" + script.GameName + "\n" + script.ScriptCode)));
                    if (ids.Add(id)) scripts.Add(script);
                    if (scripts.Count == 120) break;
                }
                lastPage = result.Page;
                hasMore = result.HasMore && result.Scripts.Count > 0;
            }
            return new(scripts, lastPage, hasMore,
                lastPage == 0 ? ScriptSearchStatus.Unavailable : ScriptSearchStatus.Success);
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


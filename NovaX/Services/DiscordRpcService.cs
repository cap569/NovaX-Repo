using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace NovaX.Services
{
    public class DiscordRpcService
    {
        private static DiscordRpcService? _instance;
        public static DiscordRpcService Instance => _instance ??= new DiscordRpcService();

        public const string DefaultClientId = "1541885330506911784";
        public const string DefaultTransparentLogoUrl = "https://cdn.corenexis.com/files/b/91718921440.png";

        private NamedPipeClientStream? _pipe;
        private CancellationTokenSource? _cts;
        private readonly SemaphoreSlim _pipeLock = new(1, 1);
        private long _startTimestamp;
        private string? _currentGame = null;
        private string _currentView = "Editor";
        private string _currentTabName = "Main.luau";
        private bool _isReady = false;

        public bool IsConnected => _pipe != null && _pipe.IsConnected && _isReady;

        public DiscordRpcService()
        {
            _startTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        public void Start()
        {
            if (_cts != null) return;
            _cts = new CancellationTokenSource();
            Task.Run(() => ConnectionLoopAsync(_cts.Token));
        }

        public void Stop()
        {
            _cts?.Cancel();
            _cts = null;
            ClearPresence();
            ClosePipe();
        }

        public void SetCurrentView(string viewName, string? tabName = null)
        {
            _currentView = viewName;
            if (!string.IsNullOrEmpty(tabName)) _currentTabName = tabName;
            TriggerUpdate();
        }

        public void SetActiveTabName(string tabName)
        {
            if (!string.IsNullOrWhiteSpace(tabName))
            {
                _currentTabName = tabName;
                if (_currentView.Equals("Editor", StringComparison.OrdinalIgnoreCase))
                {
                    TriggerUpdate();
                }
            }
        }

        public void ApplySettings()
        {
            if (!ConfigService.Instance.Settings.DiscordRpcEnabled)
            {
                ClearPresence();
                ClosePipe();
            }
            else
            {
                if (IsConnected)
                {
                    _ = SendActivityPayloadAsync();
                }
                else
                {
                    Task.Run(() => TryConnectToDiscord());
                }
            }
        }

        public void UpdatePresence(string? details = null, string? state = null, string? gameName = null)
        {
            if (gameName != null) _currentGame = string.IsNullOrWhiteSpace(gameName) ? null : gameName;

            if (ConfigService.Instance.Settings.DiscordRpcEnabled)
            {
                TriggerUpdate();
            }
        }

        public void TriggerUpdate()
        {
            if (IsConnected)
            {
                _ = SendActivityPayloadAsync();
            }
        }

        public void ClearPresence()
        {
            if (_pipe != null && _pipe.IsConnected)
            {
                try
                {
                    string clearPayload = JsonSerializer.Serialize(new
                    {
                        cmd = "SET_ACTIVITY",
                        args = new { pid = Process.GetCurrentProcess().Id, activity = (object?)null },
                        nonce = Guid.NewGuid().ToString()
                    });
                    _ = WriteFrameAsync(1, clearPayload);
                }
                catch { }
            }
        }

        private async Task ConnectionLoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    if (ConfigService.Instance.Settings.DiscordRpcEnabled && !IsConnected)
                    {
                        await TryConnectToDiscord();
                    }
                }
                catch { }

                await Task.Delay(5000, token).ContinueWith(_ => { });
            }
        }

        private async Task TryConnectToDiscord()
        {
            ClosePipe();

            string clientId = !string.IsNullOrWhiteSpace(ConfigService.Instance.Settings.DiscordRpcClientId)
                ? ConfigService.Instance.Settings.DiscordRpcClientId.Trim()
                : DefaultClientId;

            for (int i = 0; i < 10; i++)
            {
                try
                {
                    string pipeName = $"discord-ipc-{i}";
                    var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
                    await pipe.ConnectAsync(350);

                    if (pipe.IsConnected)
                    {
                        _pipe = pipe;

                        // Send Handshake (Opcode 0)
                        string handshake = JsonSerializer.Serialize(new { v = 1, client_id = clientId });
                        await WriteFrameAsync(0, handshake);

                        // Start reading incoming frames
                        _ = Task.Run(ReadIncomingFramesAsync);
                        return;
                    }
                }
                catch
                {
                    // Try next pipe
                }
            }
        }

        private async Task ReadIncomingFramesAsync()
        {
            var pipe = _pipe;
            if (pipe == null) return;

            byte[] header = new byte[8];
            try
            {
                while (pipe.IsConnected)
                {
                    int read = await pipe.ReadAsync(header, 0, 8);
                    if (read < 8) break;

                    int opcode = BitConverter.ToInt32(header, 0);
                    int length = BitConverter.ToInt32(header, 4);

                    if (length > 0 && length < 65536)
                    {
                        byte[] buffer = new byte[length];
                        int totalRead = 0;
                        while (totalRead < length)
                        {
                            int chunk = await pipe.ReadAsync(buffer, totalRead, length - totalRead);
                            if (chunk <= 0) break;
                            totalRead += chunk;
                        }

                        if (opcode == 1) // FRAME
                        {
                            string json = Encoding.UTF8.GetString(buffer, 0, totalRead);
                            using var doc = JsonDocument.Parse(json);
                            var root = doc.RootElement;

                            if (root.TryGetProperty("evt", out var evtProp) && evtProp.GetString() == "READY")
                            {
                                _isReady = true;
                                LogService.Instance.Success("[Discord RPC] Connected to Discord Rich Presence!");
                                await SendActivityPayloadAsync();
                            }
                        }
                    }

                    if (opcode == 2) // Close opcode
                    {
                        break;
                    }
                }
            }
            catch { }
            finally
            {
                ClosePipe();
            }
        }

        public async Task SendActivityPayloadAsync()
        {
            if (_pipe == null || !_pipe.IsConnected || !_isReady || !ConfigService.Instance.Settings.DiscordRpcEnabled) return;

            try
            {
                var settings = ConfigService.Instance.Settings;

                string details;
                if (!string.IsNullOrEmpty(_currentGame) && settings.DiscordRpcShowGame)
                {
                    details = $"Playing: {_currentGame}";
                }
                else if (!string.IsNullOrWhiteSpace(settings.DiscordRpcDetails) &&
                         !settings.DiscordRpcDetails.Equals("Editing Main.luau", StringComparison.OrdinalIgnoreCase) &&
                         !settings.DiscordRpcDetails.Equals("Editing Luau Script", StringComparison.OrdinalIgnoreCase))
                {
                    details = settings.DiscordRpcDetails;
                }
                else
                {
                    switch (_currentView?.ToLowerInvariant())
                    {
                        case "home":
                        case "dashboard":
                            details = "Exploring Dashboard";
                            break;
                        case "hub":
                        case "scripthub":
                            details = "Browsing Script Hub";
                            break;
                        case "console":
                        case "output":
                            details = "Viewing Output Console";
                            break;
                        case "roblox":
                            details = "Managing Roblox Instances";
                            break;
                        case "settings":
                        case "config":
                            details = "Browsing Settings";
                            break;
                        case "credits":
                            details = "Viewing Credits & Info";
                            break;
                        case "editor":
                        default:
                            string tabName = !string.IsNullOrWhiteSpace(_currentTabName) ? _currentTabName : "Main.luau";
                            details = $"Editing {tabName}";
                            break;
                    }
                }

                string state = !string.IsNullOrWhiteSpace(settings.DiscordRpcState) ? settings.DiscordRpcState : "NovaX V2";
                string largeImage = !string.IsNullOrWhiteSpace(settings.DiscordRpcLargeImageUrl)
                    ? settings.DiscordRpcLargeImageUrl.Trim()
                    : DefaultTransparentLogoUrl;

                string largeText = !string.IsNullOrWhiteSpace(settings.DiscordRpcLargeImageText)
                    ? settings.DiscordRpcLargeImageText
                    : "NovaX V2";

                string smallText = !string.IsNullOrWhiteSpace(settings.DiscordRpcSmallImageText)
                    ? settings.DiscordRpcSmallImageText
                    : "Rogue - Level 100";

                string partyId = !string.IsNullOrWhiteSpace(settings.DiscordRpcPartyId)
                    ? settings.DiscordRpcPartyId
                    : "ae488379-351d-4a4f-ad32-2b9b01c91657";

                var activityObj = new
                {
                    details = details,
                    state = state,
                    timestamps = new
                    {
                        start = settings.DiscordRpcStartTimestamp > 0 ? settings.DiscordRpcStartTimestamp : 1507665886L,
                        end = settings.DiscordRpcEndTimestamp > 0 ? settings.DiscordRpcEndTimestamp : 150766588888L
                    },
                    assets = new
                    {
                        large_image = largeImage,
                        large_text = largeText,
                        small_text = smallText
                    },
                    party = new
                    {
                        id = partyId,
                        size = new int[]
                        {
                            settings.DiscordRpcPartySize > 0 ? settings.DiscordRpcPartySize : 1,
                            settings.DiscordRpcPartyMax > 0 ? settings.DiscordRpcPartyMax : 1
                        }
                    }
                };

                string payload = JsonSerializer.Serialize(new
                {
                    cmd = "SET_ACTIVITY",
                    args = new
                    {
                        pid = Process.GetCurrentProcess().Id,
                        activity = activityObj
                    },
                    nonce = Guid.NewGuid().ToString()
                });

                await WriteFrameAsync(1, payload);
            }
            catch
            {
                ClosePipe();
            }
        }

        private async Task WriteFrameAsync(int opcode, string json)
        {
            if (_pipe == null || !_pipe.IsConnected) return;

            try
            {
                await _pipeLock.WaitAsync();
                try
                {
                    if (_pipe == null || !_pipe.IsConnected) return;

                    byte[] jsonBytes = Encoding.UTF8.GetBytes(json);
                    byte[] header = new byte[8];
                    BitConverter.GetBytes(opcode).CopyTo(header, 0);
                    BitConverter.GetBytes(jsonBytes.Length).CopyTo(header, 4);

                    await _pipe.WriteAsync(header, 0, 8);
                    await _pipe.WriteAsync(jsonBytes, 0, jsonBytes.Length);
                    await _pipe.FlushAsync();
                }
                finally
                {
                    _pipeLock.Release();
                }
            }
            catch
            {
                ClosePipe();
            }
        }

        private void ClosePipe()
        {
            _isReady = false;
            try
            {
                _pipe?.Dispose();
            }
            catch { }
            _pipe = null;
        }
    }
}

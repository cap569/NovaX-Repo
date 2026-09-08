using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using NovaX.Models;
using QuorumAPI;

namespace NovaX.Services
{
    public enum AttachState
    {
        Disconnected,
        Attaching,
        Attached,
        Error
    }

    public class InjectionService
    {
        private static InjectionService? _instance;
        public static InjectionService Instance => _instance ??= new InjectionService();

        public AttachState State { get; private set; } = AttachState.Disconnected;
        public string StatusText { get; private set; } = "Disconnected";
        public string TargetProcessName { get; set; } = "RobloxPlayerBeta";
        public int TargetPid { get; set; } = 0;

        public event Action<AttachState, string>? StateChanged;

        private QuorumModule? _quorum;
        private int _quorumInstanceId = 0;
        private bool _quorumInitialized = false;
        private readonly object _initLock = new object();
        private CancellationTokenSource? _watcherCts;
        private int _lastAutoExecutedPid = 0;

        public InjectionService()
        {
            TraceLog("InjectionService constructor invoked.");
            if (Application.Current?.Dispatcher != null && !Application.Current.Dispatcher.CheckAccess())
            {
                Application.Current.Dispatcher.InvokeAsync(InitializeQuorumApi);
            }
            else
            {
                InitializeQuorumApi();
            }
        }

        private static readonly string[] RobloxProcessNames = new[]
        {
            "RobloxPlayerBeta",
            "RobloxPlayer",
            "Windows10Universal"
        };

        private int _lastLoggedDetectedPid = -1;

        private void TraceLog(string message)
        {
            string ts = DateTime.Now.ToString("HH:mm:ss.fff");
            LogService.Instance.Info($"[Velocity Trace {ts}] {message}");
        }

        private void TraceSuccess(string message)
        {
            string ts = DateTime.Now.ToString("HH:mm:ss.fff");
            LogService.Instance.Success($"[Velocity Trace {ts}] {message}");
        }

        private void TraceWarn(string message)
        {
            string ts = DateTime.Now.ToString("HH:mm:ss.fff");
            LogService.Instance.Warn($"[Velocity Trace {ts}] {message}");
        }

        private void TraceError(string message)
        {
            string ts = DateTime.Now.ToString("HH:mm:ss.fff");
            LogService.Instance.Error($"[Velocity Trace {ts}] {message}");
        }

        public Process? GetRobloxProcess()
        {
            foreach (var name in RobloxProcessNames)
            {
                var procs = Process.GetProcessesByName(name);
                foreach (var p in procs)
                {
                    try
                    {
                        if (!p.HasExited && !p.ProcessName.Contains("CrashHandler", StringComparison.OrdinalIgnoreCase))
                        {
                            if (_lastLoggedDetectedPid != p.Id)
                            {
                                _lastLoggedDetectedPid = p.Id;
                                TraceLog($"[Roblox Detection] Found {p.ProcessName} (PID: {p.Id})");
                            }
                            return p;
                        }
                    }
                    catch
                    {
                        if (!p.HasExited)
                        {
                            if (_lastLoggedDetectedPid != p.Id)
                            {
                                _lastLoggedDetectedPid = p.Id;
                                TraceLog($"[Roblox Detection] Found {p.ProcessName} (PID: {p.Id})");
                            }
                            return p;
                        }
                    }
                }
            }

            if (_lastLoggedDetectedPid != 0)
            {
                _lastLoggedDetectedPid = 0;
                TraceLog("[Roblox Detection] Roblox client not found.");
            }
            return null;
        }

        public bool IsRobloxOpen()
        {
            return GetRobloxProcess() != null;
        }

        public bool IsAttached()
        {
            if (State == AttachState.Attached) return true;
            try
            {
                if (_quorum != null)
                {
                    bool attached = _quorum.IsAttached();
                    if (attached)
                    {
                        var proc = GetRobloxProcess();
                        TargetPid = proc != null ? proc.Id : 0;
                        SetState(AttachState.Attached, TargetPid > 0 ? $"Attached (PID: {TargetPid})" : "Attached");
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                TraceWarn($"IsAttached check EXCEPTION: {ex.GetType().Name} - {ex.Message}");
            }
            return false;
        }

        public void SetDisconnected()
        {
            TargetPid = 0;
            SetState(AttachState.Disconnected, "Disconnected");
        }

        public void SetAutoAttach(bool enabled)
        {
            try
            {
                TraceLog($"BEFORE SetAutoAttach({enabled}) on instance #{_quorumInstanceId}");
                _quorum?.SetAutoAttach(enabled);
                TraceLog($"AFTER SetAutoAttach({enabled}) completed.");
            }
            catch (Exception ex)
            {
                TraceError($"SetAutoAttach EXCEPTION: {ex.GetType().Name} - {ex.Message}");
            }
        }

        public void InitializeQuorumApi()
        {
            lock (_initLock)
            {
                if (_quorumInitialized)
                {
                    TraceLog($"InitializeQuorumApi skipped (already initialized on instance #{_quorumInstanceId}).");
                    return;
                }

                try
                {
                    string exePath = Process.GetCurrentProcess().MainModule?.FileName ?? "Unknown";
                    string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                    Environment.CurrentDirectory = baseDir;

                    string dllPath = typeof(QuorumModule).Assembly.Location;
                    string binDir = Path.Combine(baseDir, "bin");
                    string autoExecDir = Path.Combine(baseDir, "AutoExec");
                    string workspaceDir = Path.Combine(baseDir, "Workspace");
                    string scriptsDir = Path.Combine(baseDir, "Scripts");

                    if (!Directory.Exists(binDir)) Directory.CreateDirectory(binDir);
                    if (!Directory.Exists(autoExecDir)) Directory.CreateDirectory(autoExecDir);
                    if (!Directory.Exists(workspaceDir)) Directory.CreateDirectory(workspaceDir);
                    if (!Directory.Exists(scriptsDir)) Directory.CreateDirectory(scriptsDir);

                    string decompilerPath = Path.Combine(binDir, "Decompiler.exe");
                    string enginePath = Path.Combine(binDir, "erto3e4rortoergn.exe");
                    string versionPath = Path.Combine(binDir, "current_version.txt");

                    TraceLog($"PATHS: Exe='{exePath}' | Dll='{dllPath}' | BaseDir='{baseDir}' | CurrentDir='{Environment.CurrentDirectory}'");
                    TraceLog($"RUNTIME FILES: Decompiler={(File.Exists(decompilerPath) ? "OK" : "MISSING")} | Engine={(File.Exists(enginePath) ? "OK" : "MISSING")} | Version={(File.Exists(versionPath) ? "OK" : "MISSING")}");

                    TraceLog("BEFORE QuorumModule._AutoUpdateLogs = false");
                    QuorumModule._AutoUpdateLogs = false;
                    TraceLog("AFTER QuorumModule._AutoUpdateLogs");

                    TraceLog("BEFORE new QuorumModule()");
                    _quorum = new QuorumModule();
                    _quorumInstanceId = _quorum.GetHashCode();
                    TraceSuccess($"AFTER new QuorumModule() -> created instance #{_quorumInstanceId}");

                    TraceLog($"BEFORE StartCommunication() on instance #{_quorumInstanceId}");
                    _quorum.StartCommunication();
                    TraceSuccess($"AFTER StartCommunication() returned normally on instance #{_quorumInstanceId}");

                    // Initialize documented Logger / Output
                    try
                    {
                        TraceLog("BEFORE QuorumModule.UseOutput(true)");
                        QuorumModule.UseOutput(true);
                        TraceLog("AFTER QuorumModule.UseOutput(true)");

                        if (QuorumModule.Logger != null)
                        {
                            QuorumModule.Logger.OnLog += (msg, color) =>
                            {
                                TraceLog($"[Velocity Logger Callback] {msg}");
                            };
                            QuorumModule.Logger.SetLogSource(COP.LogSource.All);
                            TraceLog("AFTER Logger.OnLog and SetLogSource registered.");
                        }
                    }
                    catch (Exception exLog)
                    {
                        TraceWarn($"Logger setup notice (non-fatal): {exLog.Message}");
                    }

                    try
                    {
                        string notifyTitle = !string.IsNullOrWhiteSpace(ConfigService.Instance.Settings.AttachNotifyTitle)
                            ? ConfigService.Instance.Settings.AttachNotifyTitle
                            : "NovaX V2";
                        string notifyBody = !string.IsNullOrWhiteSpace(ConfigService.Instance.Settings.AttachNotifyBody)
                            ? ConfigService.Instance.Settings.AttachNotifyBody
                            : "Successfully Attached!";

                        TraceLog($"BEFORE SetAttachNotify('{notifyTitle}', '{notifyBody}')");
                        QuorumModule.SetAttachNotify(notifyTitle, notifyBody);
                        TraceLog("AFTER SetAttachNotify completed.");
                    }
                    catch (Exception exNotify)
                    {
                        TraceWarn($"SetAttachNotify EXCEPTION: {exNotify.GetType().Name} - {exNotify.Message}");
                    }

                    bool autoAttach = ConfigService.Instance.Settings?.AutoInject ?? false;
                    try
                    {
                        TraceLog($"BEFORE SetAutoAttach({autoAttach})");
                        _quorum.SetAutoAttach(autoAttach);
                        TraceLog("AFTER SetAutoAttach completed.");
                    }
                    catch (Exception exAuto)
                    {
                        TraceWarn($"SetAutoAttach EXCEPTION: {exAuto.GetType().Name} - {exAuto.Message}");
                    }

                    _quorumInitialized = true;
                    TraceSuccess($"Velocity API integration initialized successfully (Instance #{_quorumInstanceId}).");

                    StartSmartAttachWatcher();
                }
                catch (Exception ex)
                {
                    TraceError($"InitializeQuorumApi FATAL EXCEPTION at {ex.TargetSite?.Name}: {ex.GetType().Name} - {ex.Message}");
                }
            }
        }

        public void StopCommunication()
        {
            try
            {
                TraceLog($"BEFORE StopCommunication() on instance #{_quorumInstanceId}");
                _watcherCts?.Cancel();
                _quorum?.StopCommunication();
                TraceSuccess($"AFTER StopCommunication() completed on instance #{_quorumInstanceId}");
            }
            catch (Exception ex)
            {
                TraceWarn($"StopCommunication EXCEPTION: {ex.GetType().Name} - {ex.Message}");
            }
        }

        private void StartSmartAttachWatcher()
        {
            _watcherCts?.Cancel();
            _watcherCts = new CancellationTokenSource();
            var token = _watcherCts.Token;

            Task.Run(async () =>
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        bool robloxOpen = IsRobloxOpen();
                        if (robloxOpen)
                        {
                            bool apiAttached = _quorum != null && _quorum.IsAttached();
                            if (apiAttached)
                            {
                                if (State != AttachState.Attached)
                                {
                                    var proc = GetRobloxProcess();
                                    TargetPid = proc != null ? proc.Id : 0;
                                    TraceSuccess($"Watcher detected attached state on instance #{_quorumInstanceId} (PID: {TargetPid}).");
                                    SetState(AttachState.Attached, TargetPid > 0 ? $"Attached (PID: {TargetPid})" : "Attached");
                                }
                            }
                            else
                            {
                                if (State == AttachState.Attached)
                                {
                                    TraceLog($"Watcher detected detached state on instance #{_quorumInstanceId}.");
                                    SetDisconnected();
                                }
                                else if (ConfigService.Instance.Settings?.AutoInject == true && State == AttachState.Disconnected)
                                {
                                    TraceLog("Watcher triggering AutoInject...");
                                    await InjectAsync();
                                }
                            }
                        }
                        else
                        {
                            if (State != AttachState.Disconnected)
                            {
                                TraceLog("Watcher detected Roblox closed.");
                                SetDisconnected();
                            }
                        }
                    }
                    catch (Exception exWatcher)
                    {
                        TraceWarn($"Watcher loop exception: {exWatcher.Message}");
                    }

                    await Task.Delay(1500, token);
                }
            }, token);
        }

        private void SetState(AttachState state, string message)
        {
            bool wasAttached = State == AttachState.Attached;
            State = state;
            StatusText = message;
            StateChanged?.Invoke(state, message);

            if (state == AttachState.Attached && !wasAttached)
            {
                Task.Run(() => ExecuteAutoExecuteScriptsAsync());
            }
            else if (state == AttachState.Disconnected)
            {
                _lastAutoExecutedPid = 0;
            }
        }

        public async Task ExecuteAutoExecuteScriptsAsync()
        {
            if (TargetPid != 0 && TargetPid == _lastAutoExecutedPid) return;
            _lastAutoExecutedPid = TargetPid;

            await Task.Delay(1200);

            try
            {
                string autoExecDir = Path.Combine(ScriptHubService.Instance.ScriptsDirectory, "AutoExecute");
                if (!Directory.Exists(autoExecDir)) return;

                var files = Directory.GetFiles(autoExecDir, "*.*")
                    .Where(f => f.EndsWith(".lua", StringComparison.OrdinalIgnoreCase) ||
                                f.EndsWith(".luau", StringComparison.OrdinalIgnoreCase) ||
                                f.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(f => f)
                    .ToList();

                if (files.Count == 0) return;

                TraceLog($"[AutoExecute] Found {files.Count} script(s) in AutoExecute folder. Running...");

                foreach (var file in files)
                {
                    try
                    {
                        string filename = Path.GetFileName(file);
                        string code = await File.ReadAllTextAsync(file);
                        if (!string.IsNullOrWhiteSpace(code))
                        {
                            bool executed = await ExecuteScriptAsync(code);
                            if (executed)
                                TraceSuccess($"[AutoExecute] Auto-executed: '{filename}'");
                            else
                                TraceWarn($"[AutoExecute] Failed to run: '{filename}'");
                        }
                    }
                    catch (Exception ex)
                    {
                        TraceError($"[AutoExecute] File read error: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                TraceWarn($"[AutoExecute] Execution cycle warning: {ex.Message}");
            }
        }

        public async Task<bool> InjectAsync()
        {
            TraceLog($"=== INJECTASYNC INVOKED (Current State: {State}, Quorum Instance: #{_quorumInstanceId}) ===");

            if (State == AttachState.Attached && _quorum != null && _quorum.IsAttached())
            {
                TraceLog("NovaX is already confirmed attached.");
                return true;
            }

            if (!IsRobloxOpen())
            {
                SetState(AttachState.Disconnected, "Roblox Not Found");
                TraceWarn("Roblox process not detected. Please open Roblox first.");
                return false;
            }

            if (!_quorumInitialized || _quorum == null)
            {
                TraceLog("QuorumModule not initialized prior to InjectAsync — initializing now...");
                InitializeQuorumApi();
            }

            SetState(AttachState.Attaching, "Attaching...");
            TraceLog("Starting NovaX V2.3 injection sequence via Velocity API...");

            try
            {
                var proc = GetRobloxProcess();
                TargetPid = proc != null ? proc.Id : 0;
                TraceLog($"Target Roblox Process: {proc?.ProcessName} (PID: {TargetPid})");

                try
                {
                    string notifyTitle = !string.IsNullOrWhiteSpace(ConfigService.Instance.Settings.AttachNotifyTitle)
                        ? ConfigService.Instance.Settings.AttachNotifyTitle
                        : "NovaX V2";
                    string notifyBody = !string.IsNullOrWhiteSpace(ConfigService.Instance.Settings.AttachNotifyBody)
                        ? ConfigService.Instance.Settings.AttachNotifyBody
                        : "Successfully Attached!";
                    QuorumModule.SetAttachNotify(notifyTitle, notifyBody);
                    TraceLog($"SetAttachNotify('{notifyTitle}', '{notifyBody}') executed.");
                }
                catch (Exception exNotify)
                {
                    TraceWarn($"SetAttachNotify EXCEPTION: {exNotify.GetType().Name} - {exNotify.Message}");
                }

                if (_quorum == null)
                {
                    SetState(AttachState.Error, "Velocity initialization timed out — check Console");
                    TraceError("QuorumModule instance is null.");
                    return false;
                }

                TraceLog($"BEFORE Attach invocation on instance #{_quorumInstanceId} (Target PID: {TargetPid})...");

                if (TargetPid > 0)
                {
                    try
                    {
                        TraceLog($"BEFORE await _quorum.Attach({TargetPid}) [noCmd=false]");
                        var attachResult = await _quorum.Attach(TargetPid, false);
                        TraceLog($"AFTER await _quorum.Attach({TargetPid}) -> RETURN: {attachResult}");
                    }
                    catch (Exception exAttachPid)
                    {
                        TraceError($"_quorum.Attach({TargetPid}) EXCEPTION at {exAttachPid.TargetSite?.Name}: {exAttachPid.GetType().Name} - {exAttachPid.Message}");
                    }
                }
                else
                {
                    try
                    {
                        TraceLog("BEFORE await _quorum.AttachAPI() [noCmd=false]");
                        await _quorum.AttachAPI(false);
                        TraceLog("AFTER await _quorum.AttachAPI() returned.");
                    }
                    catch (Exception exAttachApi)
                    {
                        TraceError($"_quorum.AttachAPI() EXCEPTION at {exAttachApi.TargetSite?.Name}: {exAttachApi.GetType().Name} - {exAttachApi.Message}");
                    }
                }

                // Check immediate attachment status
                bool immediateAttached = _quorum.IsAttached();
                bool immediatePidAttached = TargetPid > 0 && _quorum.IsPIDAttached(TargetPid);
                TraceLog($"Immediate post-attach status check: IsAttached={immediateAttached}, IsPIDAttached({TargetPid})={immediatePidAttached}");

                if (immediateAttached || immediatePidAttached)
                {
                    if (TargetPid == 0)
                    {
                        var freshProc = GetRobloxProcess();
                        if (freshProc != null) TargetPid = freshProc.Id;
                    }
                    SetState(AttachState.Attached, TargetPid > 0 ? $"Attached (PID: {TargetPid})" : "Attached");
                    TraceSuccess($"Successfully attached to Roblox via Velocity API! (PID: {TargetPid})");
                    return true;
                }

                // Poll with bounded timeout (20 intervals * 500ms = 10.0s max)
                TraceLog("Beginning 10-second polling loop for Velocity confirmation...");
                for (int i = 1; i <= 20; i++)
                {
                    await Task.Delay(500);
                    if (_quorum != null)
                    {
                        bool pollAttached = _quorum.IsAttached();
                        bool pollPidAttached = TargetPid > 0 && _quorum.IsPIDAttached(TargetPid);

                        if (i % 4 == 0 || pollAttached || pollPidAttached)
                        {
                            TraceLog($"[Poll {i}/20 ({i * 0.5:F1}s)] IsAttached={pollAttached}, IsPIDAttached({TargetPid})={pollPidAttached}");
                        }

                        if (pollAttached || pollPidAttached)
                        {
                            if (TargetPid == 0)
                            {
                                var freshProc = GetRobloxProcess();
                                if (freshProc != null) TargetPid = freshProc.Id;
                            }
                            SetState(AttachState.Attached, TargetPid > 0 ? $"Attached (PID: {TargetPid})" : "Attached");
                            TraceSuccess($"Successfully confirmed attached to Roblox via Velocity API! (Poll #{i}, PID: {TargetPid})");
                            return true;
                        }
                    }
                }

                // 10s Timeout reached — update UI cleanly and log full diagnostics
                SetState(AttachState.Error, "Velocity initialization timed out — check Console");
                TraceWarn($"[Velocity Timeout] Attachment polling timed out after 10.0s on instance #{_quorumInstanceId}. Last IsAttached={_quorum?.IsAttached()}, IsPIDAttached({TargetPid})={(_quorum != null && TargetPid > 0 ? _quorum.IsPIDAttached(TargetPid) : false)}.");
                return false;
            }
            catch (Exception ex)
            {
                SetState(AttachState.Error, "Velocity initialization timed out — check Console");
                TraceError($"Injection FATAL EXCEPTION at {ex.TargetSite?.Name}: {ex.GetType().Name} - {ex.Message}");
                return false;
            }
        }

        public Task<bool> ExecuteScriptAsync(string script)
        {
            if (string.IsNullOrWhiteSpace(script))
            {
                TraceWarn("Cannot execute empty script.");
                return Task.FromResult(false);
            }

            if (State != AttachState.Attached || _quorum == null || !_quorum.IsAttached())
            {
                TraceWarn("NovaX is not attached. Please click Attach first.");
                return Task.FromResult(false);
            }

            TraceLog($"BEFORE ExecuteScript on instance #{_quorumInstanceId} ({script.Length} chars)...");

            try
            {
                var result = _quorum.ExecuteScript(script);
                TraceSuccess($"AFTER ExecuteScript -> RETURN: {result} | Preview: {GetScriptPreview(script)}");
                return Task.FromResult(true);
            }
            catch (Exception ex)
            {
                TraceError($"ExecuteScript EXCEPTION: {ex.GetType().Name} - {ex.Message}");
                return Task.FromResult(false);
            }
        }

        public void KillRoblox()
        {
            try
            {
                TraceLog("BEFORE QuorumModule.KillRoblox()");
                QuorumModule.KillRoblox();
                SetDisconnected();
                TraceSuccess("AFTER QuorumModule.KillRoblox() completed.");
            }
            catch (Exception ex)
            {
                TraceError($"KillRoblox EXCEPTION: {ex.GetType().Name} - {ex.Message}");
            }
        }

        private string GetScriptPreview(string script)
        {
            var firstLine = script.Trim().Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
            if (firstLine.Length > 60) return firstLine.Substring(0, 57) + "...";
            return firstLine;
        }
    }
}

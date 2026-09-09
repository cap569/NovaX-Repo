using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace NovaX.Bootstrapper.Services
{
    public class BootstrapperLocalizationService
    {
        private static BootstrapperLocalizationService? _instance;
        public static BootstrapperLocalizationService Instance => _instance ??= new BootstrapperLocalizationService();

        // Default language is strictly English
        public string CurrentLanguage { get; private set; } = "en";

        private readonly Dictionary<string, Dictionary<string, string>> _translations = new()
        {
            ["en"] = new Dictionary<string, string>
            {
                ["App_Title"] = "NovaX Bootstrapper V2.4.0",
                ["Tagline"] = "NEXT-GEN LUAU EXECUTION ENGINE",
                ["Btn_Install"] = "Install",
                ["Btn_Update"] = "Update",
                ["Btn_Repair"] = "Repair",
                ["Btn_Launch"] = "Launch",
                ["Status_NotInstalled"] = "Ready to install NovaX V2.4.0",
                ["Status_UpdateAvailable"] = "Update available for NovaX V2.4.0",
                ["Status_Installed"] = "NovaX V2.4.0 is installed and ready",
                ["Status_Installing"] = "Installing...",
                ["Status_Downloading"] = "Downloading...",
                ["Status_Verifying"] = "Verifying...",
                ["Status_Ready"] = "Ready",
                ["Status_Failed"] = "Failed",
                ["Step_Init"] = "Initializing NovaX bootstrap environment...",
                ["Step_CheckingUpdates"] = "Checking for latest NovaX updates...",
                ["Step_DownloadingUpdate"] = "Downloading latest NovaX update ({0}%)...",
                ["Step_Extracting"] = "Installing update files...",
                ["Step_UpToDate"] = "NovaX is up to date!",
                ["Step_WebView2"] = "Checking Microsoft Edge WebView2 Runtime...",
                ["Step_DownloadingWebView2"] = "Downloading & installing Microsoft Edge WebView2...",
                ["Step_DownloadingVCRedist"] = "Downloading & installing Visual C++ Runtime...",
                ["Step_Integrity"] = "Verifying NovaX core files & workspace directories...",
                ["Step_Protocols"] = "Syncing FastFlags & engine protocols...",
                ["Step_Ready"] = "Ready! Launching NovaX V2.4.0...",
                ["Status_Error_NotFound"] = "Error: NovaX.exe binary not found.",
                ["Status_Error_Generic"] = "Bootstrap error: {0}",
                ["Notice_Title"] = "NovaX V2.4.0 Ready!",
                ["Notice_Desc"] = "NovaX V2.4.0 has been installed and saved to your Downloads folder for easy access.",
                ["Notice_Path_Label"] = "Installed Location:",
                ["Notice_Btn_Launch"] = "Open NovaX V2.4.0",
                ["Notice_Auto_Countdown"] = "Auto-launching in {0}s...",
                ["Btn_Retry"] = "Retry",
                ["Btn_Close"] = "Close",
                ["ToolTip_Minimize"] = "Minimize",
                ["ToolTip_Close"] = "Close"
            },
            ["pt-BR"] = new Dictionary<string, string>
            {
                ["App_Title"] = "NovaX Bootstrapper V2.4.0",
                ["Tagline"] = "AMBIENTE DE EXECUÇÃO LUAU DE NOVA GERAÇÃO",
                ["Btn_Install"] = "Instalar",
                ["Btn_Update"] = "Atualizar",
                ["Btn_Repair"] = "Reparar",
                ["Btn_Launch"] = "Abrir",
                ["Status_NotInstalled"] = "Pronto para instalar o NovaX V2.4.0",
                ["Status_UpdateAvailable"] = "Atualização disponível para NovaX V2.4.0",
                ["Status_Installed"] = "NovaX V2.4.0 está instalado e pronto",
                ["Status_Installing"] = "Instalando...",
                ["Status_Downloading"] = "Baixando...",
                ["Status_Verifying"] = "Verificando...",
                ["Status_Ready"] = "Pronto",
                ["Status_Failed"] = "Falhou",
                ["Step_Init"] = "Inicializando ambiente do bootstrapper...",
                ["Step_CheckingUpdates"] = "Verificando atualizações do NovaX...",
                ["Step_DownloadingUpdate"] = "Baixando atualização mais recente ({0}%)...",
                ["Step_Extracting"] = "Instalando arquivos da atualização...",
                ["Step_UpToDate"] = "NovaX já está atualizado!",
                ["Step_WebView2"] = "Verificando dependências e WebView2...",
                ["Step_DownloadingWebView2"] = "Baixando e instalando Microsoft Edge WebView2...",
                ["Step_DownloadingVCRedist"] = "Baixando e instalando Visual C++ Runtime...",
                ["Step_Integrity"] = "Verificando integridade dos arquivos e diretórios...",
                ["Step_Protocols"] = "Sincronizando FastFlags e protocolos do motor...",
                ["Step_Ready"] = "Pronto! Iniciando NovaX V2.4.0...",
                ["Status_Error_NotFound"] = "Erro: Binário NovaX.exe não encontrado.",
                ["Status_Error_Generic"] = "Erro no bootstrapper: {0}",
                ["Notice_Title"] = "NovaX V2.4.0 Pronto!",
                ["Notice_Desc"] = "O NovaX V2.4.0 foi instalado e salvo na sua pasta de Downloads para fácil acesso.",
                ["Notice_Path_Label"] = "Local Salvo:",
                ["Notice_Btn_Launch"] = "Abrir NovaX V2.4.0",
                ["Notice_Auto_Countdown"] = "Iniciando em {0}s...",
                ["Btn_Retry"] = "Tentar Novamente",
                ["Btn_Close"] = "Fechar",
                ["ToolTip_Minimize"] = "Minimizar",
                ["ToolTip_Close"] = "Fechar"
            },
            ["es"] = new Dictionary<string, string>
            {
                ["App_Title"] = "NovaX Bootstrapper V2.4.0",
                ["Tagline"] = "MOTOR DE EJECUCIÓN LUAU DE PRÓXIMA GENERACIÓN",
                ["Btn_Install"] = "Instalar",
                ["Btn_Update"] = "Actualizar",
                ["Btn_Repair"] = "Reparar",
                ["Btn_Launch"] = "Abrir",
                ["Status_NotInstalled"] = "Listo para instalar NovaX V2.4.0",
                ["Status_UpdateAvailable"] = "Actualización disponible para NovaX V2.4.0",
                ["Status_Installed"] = "NovaX V2.4.0 está instalado y listo",
                ["Status_Installing"] = "Instalando...",
                ["Status_Downloading"] = "Descargando...",
                ["Status_Verifying"] = "Verificando...",
                ["Status_Ready"] = "Listo",
                ["Status_Failed"] = "Error",
                ["Step_Init"] = "Inicializando entorno del bootstrapper...",
                ["Step_CheckingUpdates"] = "Buscando actualizaciones de NovaX...",
                ["Step_DownloadingUpdate"] = "Descargando última versión ({0}%)...",
                ["Step_Extracting"] = "Instalando archivos de actualización...",
                ["Step_UpToDate"] = "¡NovaX está actualizado!",
                ["Step_WebView2"] = "Comprobando dependencias y WebView2...",
                ["Step_DownloadingWebView2"] = "Descargando e instalando Microsoft Edge WebView2...",
                ["Step_DownloadingVCRedist"] = "Descargando e instalando Visual C++ Runtime...",
                ["Step_Integrity"] = "Verificando archivos base y directorios...",
                ["Step_Protocols"] = "Sincronizando FastFlags y protocolos...",
                ["Step_Ready"] = "¡Listo! Iniciando NovaX V2.4.0...",
                ["Status_Error_NotFound"] = "Error: No se encontró el binario NovaX.exe.",
                ["Status_Error_Generic"] = "Error en el bootstrapper: {0}",
                ["Notice_Title"] = "¡NovaX V2.4.0 Listo!",
                ["Notice_Desc"] = "NovaX V2.4.0 se ha instalado y guardado en tu carpeta de Descargas para un acceso rápido.",
                ["Notice_Path_Label"] = "Ubicación Guardada:",
                ["Notice_Btn_Launch"] = "Abrir NovaX V2.4.0",
                ["Notice_Auto_Countdown"] = "Iniciando en {0}s...",
                ["Btn_Retry"] = "Reintentar",
                ["Btn_Close"] = "Cerrar",
                ["ToolTip_Minimize"] = "Minimizar",
                ["ToolTip_Close"] = "Cerrar"
            },
            ["ru"] = new Dictionary<string, string>
            {
                ["App_Title"] = "NovaX Bootstrapper V2.4.0",
                ["Tagline"] = "ДВИЖОК ВЫПОЛНЕНИЯ LUAU НОВОГО ПОКОЛЕНИЯ",
                ["Btn_Install"] = "Установить",
                ["Btn_Update"] = "Обновить",
                ["Btn_Repair"] = "Восстановить",
                ["Btn_Launch"] = "Запустить",
                ["Status_NotInstalled"] = "Готово к установке NovaX V2.4.0",
                ["Status_UpdateAvailable"] = "Доступно обновление для NovaX V2.4.0",
                ["Status_Installed"] = "NovaX V2.4.0 установлен и готов",
                ["Status_Installing"] = "Установка...",
                ["Status_Downloading"] = "Загрузка...",
                ["Status_Verifying"] = "Проверка...",
                ["Status_Ready"] = "Готово",
                ["Status_Failed"] = "Ошибка",
                ["Step_Init"] = "Инициализация среды бутстраппера...",
                ["Step_CheckingUpdates"] = "Проверка обновлений NovaX...",
                ["Step_DownloadingUpdate"] = "Загрузка обновления ({0}%)...",
                ["Step_Extracting"] = "Установка файлов обновления...",
                ["Step_UpToDate"] = "NovaX обновлен до последней версии!",
                ["Step_WebView2"] = "Проверка зависимостей и WebView2...",
                ["Step_DownloadingWebView2"] = "Загрузка и установка Microsoft Edge WebView2...",
                ["Step_DownloadingVCRedist"] = "Загрузка и установка Visual C++ Runtime...",
                ["Step_Integrity"] = "Проверка целостности файлов и папок...",
                ["Step_Protocols"] = "Синхронизация FastFlags и протоколов...",
                ["Step_Ready"] = "Готово! Запуск NovaX V2.4.0...",
                ["Status_Error_NotFound"] = "Ошибка: Файл NovaX.exe не найден.",
                ["Status_Error_Generic"] = "Ошибка загрузчика: {0}",
                ["Notice_Title"] = "NovaX V2.4.0 Готов!",
                ["Notice_Desc"] = "NovaX V2.4.0 установлен и сохранен в папку Загрузки для быстрого доступа.",
                ["Notice_Path_Label"] = "Расположение:",
                ["Notice_Btn_Launch"] = "Открыть NovaX V2.4.0",
                ["Notice_Auto_Countdown"] = "Запуск через {0}с...",
                ["Btn_Retry"] = "Повторить",
                ["Btn_Close"] = "Закрыть",
                ["ToolTip_Minimize"] = "Свернуть",
                ["ToolTip_Close"] = "Закрыть"
            },
            ["zh-CN"] = new Dictionary<string, string>
            {
                ["App_Title"] = "NovaX Bootstrapper V2.4.0",
                ["Tagline"] = "下一代 LUAU 脚本执行引擎",
                ["Btn_Install"] = "安装",
                ["Btn_Update"] = "更新",
                ["Btn_Repair"] = "修复",
                ["Btn_Launch"] = "启动",
                ["Status_NotInstalled"] = "准备安装 NovaX V2.4.0",
                ["Status_UpdateAvailable"] = "NovaX V2.4.0 有可用更新",
                ["Status_Installed"] = "NovaX V2.4.0 已安装就绪",
                ["Status_Installing"] = "正在安装...",
                ["Status_Downloading"] = "正在下载...",
                ["Status_Verifying"] = "正在校验...",
                ["Status_Ready"] = "就绪",
                ["Status_Failed"] = "失败",
                ["Step_Init"] = "正在初始化引导程序环境...",
                ["Step_CheckingUpdates"] = "正在检查 NovaX 最新更新...",
                ["Step_DownloadingUpdate"] = "正在下载最新版本 ({0}%)...",
                ["Step_Extracting"] = "正在安装更新文件...",
                ["Step_UpToDate"] = "NovaX 已是最新版本！",
                ["Step_WebView2"] = "正在检查环境依赖和 WebView2...",
                ["Step_DownloadingWebView2"] = "正在下载并自动安装 Microsoft Edge WebView2...",
                ["Step_DownloadingVCRedist"] = "正在下载并自动安装 Visual C++ 运行库...",
                ["Step_Integrity"] = "正在校验核心文件和工作区目录...",
                ["Step_Protocols"] = "正在同步 FastFlags 和协议...",
                ["Step_Ready"] = "就绪！正在启动 NovaX V2.4.0...",
                ["Status_Error_NotFound"] = "错误：未找到 NovaX.exe 核心程序。",
                ["Status_Error_Generic"] = "引导错误：{0}",
                ["Notice_Title"] = "NovaX V2.4.0 安装就绪！",
                ["Notice_Desc"] = "NovaX V2.4.0 已成功安装并保存在您的下载文件夹中，方便随时启动。",
                ["Notice_Path_Label"] = "保存路径：",
                ["Notice_Btn_Launch"] = "立即启动 NovaX V2.4.0",
                ["Notice_Auto_Countdown"] = "将在 {0} 秒后自动启动...",
                ["Btn_Retry"] = "重试",
                ["Btn_Close"] = "关闭",
                ["ToolTip_Minimize"] = "最小化",
                ["ToolTip_Close"] = "关闭"
            }
        };

        public BootstrapperLocalizationService()
        {
            AutoDetectLanguage();
        }

        public void SetLanguage(string lang)
        {
            if (_translations.ContainsKey(lang))
            {
                CurrentLanguage = lang;
            }
        }

        private void AutoDetectLanguage()
        {
            try
            {
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string configPath = Path.Combine(localAppData, "NovaX", "config", "settings.json");
                if (File.Exists(configPath))
                {
                    string json = File.ReadAllText(configPath);
                    using var doc = JsonDocument.Parse(json);
                    if (doc.RootElement.TryGetProperty("Language", out var langProp))
                    {
                        string? lang = langProp.GetString();
                        if (!string.IsNullOrEmpty(lang) && _translations.ContainsKey(lang))
                        {
                            CurrentLanguage = lang;
                            return;
                        }
                    }
                }
            }
            catch { }

            try
            {
                var culture = System.Globalization.CultureInfo.CurrentUICulture;
                string name = culture.Name.ToLowerInvariant();
                if (name.StartsWith("pt"))
                {
                    CurrentLanguage = "pt-BR";
                    return;
                }
                if (name.StartsWith("es"))
                {
                    CurrentLanguage = "es";
                    return;
                }
            }
            catch { }

            CurrentLanguage = "en";
        }

        public string Get(string key, string fallback = "")
        {
            if (_translations.TryGetValue(CurrentLanguage, out var dict) && dict.TryGetValue(key, out var val))
            {
                return val;
            }
            if (_translations["en"].TryGetValue(key, out var enVal))
            {
                return enVal;
            }
            return string.IsNullOrEmpty(fallback) ? key : fallback;
        }
    }
}

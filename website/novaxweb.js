document.addEventListener("DOMContentLoaded", () => {
    let editorInstance = null;
    let fallbackTextarea = document.getElementById("fallbackEditor");
    let currentTabId = "tab_1";
    let contextTargetTabId = null;
    let tabs = [
        {
            id: "tab_1",
            title: "Main.lua",
            code: `-- NovaX Web Studio — Cloud Luau IDE\nlocal Players = game:GetService("Players")\nlocal LocalPlayer = Players.LocalPlayer\n\nprint("[NovaX] Web Studio active for " .. LocalPlayer.Name)\nloadstring(game:HttpGet("https://raw.githubusercontent.com/EdgeIY/infiniteyield/master/source"))()`
        },
        {
            id: "tab_2",
            title: "AutoFarm.lua",
            code: `-- Redz Hub Blox Fruits AutoFarm\ngetgenv().AutoFarmLevel = true\ngetgenv().FastAttack = true\ngetgenv().AutoSeaEvents = true\n\nloadstring(game:HttpGet("https://raw.githubusercontent.com/realredz/BloxFruits/main/Source.lua"))()\nprint("[NovaX] AutoFarm enabled!")`
        }
    ];

    const savedTabs = localStorage.getItem("novax_web_tabs");
    if (savedTabs) {
        try {
            const parsed = JSON.parse(savedTabs);
            if (Array.isArray(parsed) && parsed.length > 0) {
                tabs = parsed;
                currentTabId = localStorage.getItem("novax_current_tab") || tabs[0].id;
                if (!tabs.find(t => t.id === currentTabId)) {
                    currentTabId = tabs[0].id;
                }
            }
        } catch (e) { }
    }

    const translations = {
        en: {
            title_web: "NovaX Web Studio",
            nav_home: "Home",
            nav_hub: "Script Hub",
            nav_download: "Get App",
            btn_send_app: "Send to App",
            sidebar_files: "SAVED SCRIPTS",
            sidebar_vault: "POPULAR SCRIPTS",
            btn_new_file: "New Script",
            search_placeholder: "Search scripts...",
            act_send: "Send to NovaX",
            act_save: "Save Tab",
            act_copy: "Copy",
            act_export: "Export",
            act_import: "Import",
            act_format: "Format",
            act_minify: "Minify",
            act_clear: "Clear",
            act_snippets: "Snippets",
            status_ready: "Ready",
            status_saved: "Saved locally",
            status_saving: "Saving...",
            toast_sent: "Sent to NovaX Desktop App!",
            toast_copied: "Code copied to clipboard!",
            toast_exported: "Script exported successfully!",
            toast_cleared: "Workspace cleared!",
            toast_formatted: "Luau code formatted successfully!",
            toast_tab_saved: "Tab saved successfully!",
            toast_tab_renamed: "Tab renamed to ",
            toast_tab_duplicated: "Tab duplicated!",
            help_title: "NovaX Web Studio Guide & Shortcuts",
            help_shortcuts_title: "Keyboard Shortcuts",
            help_mouse_title: "Right-Click Superpowers",
            help_mouse_desc: "Right-click any tab to rename, duplicate, export, copy, format, or execute directly in NovaX Desktop!",
            sc_send: "Send script to NovaX App",
            sc_save: "Save tab locally",
            sc_find: "Find in editor",
            sc_format: "Beautify & Format code",
            help_how_title: "1-Click Execution",
            help_how_desc: "Clicking 'Send to NovaX' sends your code directly to the NovaX desktop client on your PC via novax:// protocol for instant execution in Roblox!",
            help_templates_title: "Quick Starter Templates",
            ctx_run: "Send to NovaX",
            ctx_rename: "Rename Tab",
            ctx_duplicate: "Duplicate Tab",
            ctx_save: "Save Tab",
            ctx_export: "Download .lua",
            ctx_format: "Format Code",
            ctx_copy: "Copy Code",
            ctx_clear: "Clear Code",
            ctx_close: "Close Tab",
            ctx_close_others: "Close Other Tabs",
            ctx_delete: "Delete Tab",
            modal_rename_title: "Rename Tab",
            modal_rename_label: "New Script Name:",
            btn_cancel: "Cancel",
            btn_save: "Save"
        },
        es: {
            title_web: "NovaX Web Studio",
            nav_home: "Inicio",
            nav_hub: "Centro de Scripts",
            nav_download: "Descargar App",
            btn_send_app: "Enviar a la App",
            sidebar_files: "SCRIPTS GUARDADOS",
            sidebar_vault: "SCRIPTS POPULARES",
            btn_new_file: "Nuevo Script",
            search_placeholder: "Buscar scripts...",
            act_send: "Enviar a NovaX",
            act_save: "Guardar Pestaña",
            act_copy: "Copiar",
            act_export: "Exportar",
            act_import: "Importar",
            act_format: "Formatear",
            act_minify: "Minificar",
            act_clear: "Limpiar",
            act_snippets: "Snippets",
            status_ready: "Listo",
            status_saved: "Guardado local",
            status_saving: "Guardando...",
            toast_sent: "Â¡Enviado a NovaX Desktop!",
            toast_copied: "Â¡Código copiado al portapapeles!",
            toast_exported: "Â¡Script exportado correctamente!",
            toast_cleared: "Â¡Espacio de trabajo limpiado!",
            toast_formatted: "Â¡Código Luau formateado correctamente!",
            toast_tab_saved: "Â¡Pestaña guardada correctamente!",
            toast_tab_renamed: "Pestaña renombrada a ",
            toast_tab_duplicated: "Â¡Pestaña duplicada!",
            help_title: "Guía y Atajos de NovaX Web Studio",
            help_shortcuts_title: "Atajos de Teclado",
            help_mouse_title: "Superpoderes del Clic Derecho",
            help_mouse_desc: "Haz clic derecho en cualquier pestaña para renombrar, duplicar, exportar, copiar, formatear o ejecutar directamente en NovaX Desktop.",
            sc_send: "Enviar script a NovaX App",
            sc_save: "Guardar pestaña localmente",
            sc_find: "Buscar en el editor",
            sc_format: "Embellecer y Formatear código",
            help_how_title: "Ejecución en 1 Clic",
            help_how_desc: "Al hacer clic en 'Enviar a NovaX', el código se envÃ­a directamente al cliente NovaX de tu PC mediante el protocolo novax:// para ejecutarse al instante en Roblox.",
            help_templates_title: "Plantillas Rápidas de Inicio",
            ctx_run: "Enviar a NovaX",
            ctx_rename: "Renombrar Pestaña",
            ctx_duplicate: "Duplicar Pestaña",
            ctx_save: "Guardar Pestaña",
            ctx_export: "Descargar .lua",
            ctx_format: "Formatear Código",
            ctx_copy: "Copiar Código",
            ctx_clear: "Limpiar Código",
            ctx_close: "Cerrar Pestaña",
            ctx_close_others: "Cerrar Otras Pestañas",
            ctx_delete: "Eliminar Pestaña",
            modal_rename_title: "Renombrar Pestaña",
            modal_rename_label: "Nuevo Nombre del Script:",
            btn_cancel: "Cancelar",
            btn_save: "Guardar"
        },
        pt: {
            title_web: "NovaX Web Studio",
            nav_home: "Início",
            nav_hub: "Script Hub",
            nav_download: "Baixar App",
            btn_send_app: "Enviar ao App",
            sidebar_files: "SCRIPTS SALVOS",
            sidebar_vault: "SCRIPTS POPULARES",
            btn_new_file: "Novo Script",
            search_placeholder: "Buscar scripts...",
            act_send: "Enviar ao NovaX",
            act_save: "Salvar Aba",
            act_copy: "Copiar",
            act_export: "Exportar",
            act_import: "Importar",
            act_format: "Formatar",
            act_minify: "Minificar",
            act_clear: "Limpar",
            act_snippets: "Snippets",
            status_ready: "Pronto",
            status_saved: "Salvo no navegador",
            status_saving: "Salvando...",
            toast_sent: "Enviado para o aplicativo NovaX!",
            toast_copied: "Código copiado com sucesso!",
            toast_exported: "Script exportado com sucesso!",
            toast_cleared: "Ãrea de código limpa!",
            toast_formatted: "Código Luau formatado com sucesso!",
            toast_tab_saved: "Aba salva com sucesso!",
            toast_tab_renamed: "Aba renomeada para ",
            toast_tab_duplicated: "Aba duplicada com sucesso!",
            help_title: "Guia e Atalhos do NovaX Web Studio",
            help_shortcuts_title: "Atalhos do Teclado",
            help_mouse_title: "Superpoderes do Botão Direito",
            help_mouse_desc: "Clique com o botão direito em qualquer aba para renomear, duplicar, salvar, copiar, formatar ou executar diretamente no NovaX Desktop!",
            sc_send: "Enviar script para o NovaX App",
            sc_save: "Salvar aba localmente",
            sc_find: "Buscar no editor",
            sc_format: "Formatar e Organizar código",
            help_how_title: "Execução em 1 Clique",
            help_how_desc: "Ao clicar em 'Enviar ao NovaX', o código Ã© transmitido diretamente para o NovaX instalado no seu PC via protocolo novax:// para execução imediata no Roblox!",
            help_templates_title: "Modelos e Estruturas Prontas",
            ctx_run: "Enviar ao NovaX",
            ctx_rename: "Renomear Aba",
            ctx_duplicate: "Duplicar Aba",
            ctx_save: "Salvar Aba",
            ctx_export: "Baixar arquivo .lua",
            ctx_format: "Formatar Código",
            ctx_copy: "Copiar Código",
            ctx_clear: "Limpar Código",
            ctx_close: "Fechar Aba",
            ctx_close_others: "Fechar Outras Abas",
            ctx_delete: "Deletar Aba",
            modal_rename_title: "Renomear Aba",
            modal_rename_label: "Novo Nome do Script:",
            btn_cancel: "Cancelar",
            btn_save: "Salvar"
        }
    };

    let currentLang = localStorage.getItem("novax_lang") || "en";
    let currentTheme = localStorage.getItem("novax_theme") || "blue";

    function showToast(message, icon = "fa-circle-check") {
        const toastContainer = document.getElementById("toastContainer");
        if (!toastContainer) return;
        const toast = document.createElement("div");
        toast.className = "toast";
        toast.innerHTML = `<i class="fa-solid ${icon}" style="color: var(--cyan)"></i> <span>${message}</span>`;
        toastContainer.appendChild(toast);
        setTimeout(() => toast.remove(), 3200);
    }

    function applyLanguage(lang) {
        if (!translations[lang]) lang = "en";
        currentLang = lang;
        localStorage.setItem("novax_lang", lang);

        document.querySelectorAll("[data-i18n]").forEach(elem => {
            const key = elem.getAttribute("data-i18n");
            if (translations[lang][key]) {
                elem.textContent = translations[lang][key];
            }
        });

        document.querySelectorAll("[data-i18n-placeholder]").forEach(elem => {
            const key = elem.getAttribute("data-i18n-placeholder");
            if (translations[lang][key]) {
                elem.placeholder = translations[lang][key];
            }
        });

        const currentLangLabel = document.getElementById("currentLangLabel");
        if (currentLangLabel) {
            currentLangLabel.textContent = lang === "pt" ? "PT" : lang === "es" ? "ES" : "EN";
        }
    }

    function initLanguageDropdown() {
        const btnLang = document.getElementById("btnLang");
        const langMenu = document.getElementById("langMenu");
        if (!btnLang || !langMenu) return;

        btnLang.addEventListener("click", (e) => {
            e.stopPropagation();
            document.getElementById("themeMenu")?.classList.remove("show");
            langMenu.classList.toggle("show");
        });

        document.addEventListener("click", () => langMenu.classList.remove("show"));

        document.querySelectorAll(".lang-item").forEach(item => {
            item.addEventListener("click", () => {
                const lang = item.getAttribute("data-lang");
                applyLanguage(lang);
                langMenu.classList.remove("show");
            });
        });
    }

    function applyTheme(themeName) {
        currentTheme = themeName;
        document.body.setAttribute("data-theme", themeName);
        localStorage.setItem("novax_theme", themeName);

        const currentThemeLabel = document.getElementById("currentThemeLabel");
        if (currentThemeLabel) {
            const labels = {
                blue: "NovaX Blue",
                black: "OLED Black",
                purple: "Neon Purple",
                ocean: "Midnight Ocean"
            };
            currentThemeLabel.textContent = labels[themeName] || "Theme";
        }

        document.querySelectorAll(".theme-item").forEach(item => {
            item.classList.toggle("active", item.getAttribute("data-theme") === themeName);
        });

        if (window.monaco && editorInstance) {
            const monacoThemeMap = {
                blue: "NovaXTheme",
                black: "NovaXBlack",
                purple: "NovaXPurple",
                ocean: "NovaXOcean"
            };
            monaco.editor.setTheme(monacoThemeMap[themeName] || "vs-dark");
        }
    }

    function initThemeDropdown() {
        const btnTheme = document.getElementById("btnTheme");
        const themeMenu = document.getElementById("themeMenu");
        if (!btnTheme || !themeMenu) return;

        btnTheme.addEventListener("click", (e) => {
            e.stopPropagation();
            document.getElementById("langMenu")?.classList.remove("show");
            themeMenu.classList.toggle("show");
        });

        document.addEventListener("click", () => themeMenu.classList.remove("show"));

        document.querySelectorAll(".theme-item").forEach(item => {
            item.addEventListener("click", () => {
                const theme = item.getAttribute("data-theme");
                applyTheme(theme);
                themeMenu.classList.remove("show");
                showToast(`Theme switched to ${item.textContent.trim()}!`, "fa-palette");
            });
        });
    }

    let saveTimeout = null;
    function saveTabsToStorage(isManual = false) {
        const currentTab = tabs.find(t => t.id === currentTabId);
        if (currentTab) {
            currentTab.code = getEditorCode();
        }

        const saveDot = document.getElementById("saveDot");
        const statusSave = document.getElementById("statusSave");
        if (saveDot) saveDot.classList.add("saving");
        if (statusSave) statusSave.textContent = translations[currentLang]?.status_saving || "Saving...";

        clearTimeout(saveTimeout);
        saveTimeout = setTimeout(() => {
            localStorage.setItem("novax_web_tabs", JSON.stringify(tabs));
            localStorage.setItem("novax_current_tab", currentTabId);
            if (saveDot) saveDot.classList.remove("saving");
            if (statusSave) {
                statusSave.textContent = translations[currentLang]?.status_saved || "Saved locally";
            }
        }, isManual ? 50 : 250);

        if (isManual) {
            showToast(translations[currentLang]?.toast_tab_saved || "Tab saved successfully!", "fa-floppy-disk");
        }
    }

    function getEditorCode() {
        if (editorInstance) {
            return editorInstance.getValue();
        }
        return fallbackTextarea ? fallbackTextarea.value : "";
    }

    function setEditorCode(code) {
        if (editorInstance) {
            editorInstance.setValue(code);
        } else if (fallbackTextarea) {
            fallbackTextarea.value = code;
        }
        updateStats();
    }

    function updateStats() {
        const code = getEditorCode();
        const chars = code.length;
        const kb = (new Blob([code]).size / 1024).toFixed(1);
        const statusChars = document.getElementById("statusChars");
        if (statusChars) {
            statusChars.textContent = `${chars} chars • ${kb} KB`;
        }
    }

    function renderTabs() {
        const tabsList = document.getElementById("tabsList");
        if (!tabsList) return;

        tabsList.innerHTML = "";
        tabs.forEach(tab => {
            const tabElem = document.createElement("div");
            tabElem.className = `tab ${tab.id === currentTabId ? "active" : ""}`;
            tabElem.setAttribute("data-id", tab.id);
            tabElem.innerHTML = `
                <i class="fa-solid fa-file-code" style="color: var(--cyan)"></i>
                <span class="tab-title">${tab.title}</span>
                <span class="tab-close" data-id="${tab.id}"><i class="fa-solid fa-xmark"></i></span>
            `;

            tabElem.addEventListener("click", (e) => {
                if (e.target.classList.contains("tab-close")) return;
                switchTab(tab.id);
            });

            const closeBtn = tabElem.querySelector(".tab-close");
            closeBtn.addEventListener("click", (e) => {
                e.stopPropagation();
                closeTab(tab.id);
            });

            tabElem.addEventListener("dblclick", () => {
                openRenameModal(tab.id);
            });

            tabElem.addEventListener("contextmenu", (e) => {
                e.preventDefault();
                openContextMenu(e.clientX, e.clientY, tab.id);
            });

            tabElem.addEventListener("auxclick", (e) => {
                if (e.button === 1) {
                    e.preventDefault();
                    closeTab(tab.id);
                }
            });

            tabsList.appendChild(tabElem);
        });
    }

    function switchTab(tabId) {
        const currentTab = tabs.find(t => t.id === currentTabId);
        if (currentTab) {
            currentTab.code = getEditorCode();
        }

        currentTabId = tabId;
        const nextTab = tabs.find(t => t.id === tabId);
        if (nextTab) {
            setEditorCode(nextTab.code);
        }
        renderTabs();
        saveTabsToStorage();
    }

    function addNewTab(title = "Untitled.lua", code = "-- New Luau Script\n") {
        const newId = "tab_" + Date.now();
        tabs.push({
            id: newId,
            title: title,
            code: code
        });
        switchTab(newId);
    }

    function duplicateTab(tabId) {
        const sourceTab = tabs.find(t => t.id === tabId);
        if (!sourceTab) return;
        const sourceCode = (tabId === currentTabId) ? getEditorCode() : sourceTab.code;
        const baseTitle = sourceTab.title.replace(/\.lua$/i, "");
        const newTitle = `${baseTitle}_copy.lua`;
        addNewTab(newTitle, sourceCode);
        showToast(translations[currentLang]?.toast_tab_duplicated || "Tab duplicated!", "fa-copy");
    }

    function closeTab(tabId) {
        if (tabs.length <= 1) {
            showToast("Cannot close the last tab!", "fa-triangle-exclamation");
            return;
        }
        const index = tabs.findIndex(t => t.id === tabId);
        if (index >= 0) {
            tabs.splice(index, 1);
            if (currentTabId === tabId) {
                currentTabId = tabs[Math.max(0, index - 1)].id;
                setEditorCode(tabs.find(t => t.id === currentTabId).code);
            }
            renderTabs();
            saveTabsToStorage();
        }
    }

    function closeOtherTabs(targetTabId) {
        if (tabs.length <= 1) return;
        const targetTab = tabs.find(t => t.id === targetTabId);
        if (!targetTab) return;
        tabs = [targetTab];
        switchTab(targetTabId);
        showToast("Closed other tabs!", "fa-broom");
    }

    function deleteTab(tabId) {
        if (tabs.length <= 1) {
            const currentTab = tabs[0];
            currentTab.code = "-- Empty Script\n";
            setEditorCode(currentTab.code);
            saveTabsToStorage(true);
            showToast("Tab emptied!", "fa-trash-can");
            return;
        }
        closeTab(tabId);
        showToast("Tab deleted!", "fa-trash-can");
    }

    function openContextMenu(x, y, tabId) {
        contextTargetTabId = tabId;
        const menu = document.getElementById("tabContextMenu");
        if (!menu) return;

        const maxX = window.innerWidth - 210;
        const maxY = window.innerHeight - 340;
        menu.style.left = `${Math.min(x, maxX)}px`;
        menu.style.top = `${Math.min(y, maxY)}px`;
        menu.classList.add("show");
    }

    function initContextMenu() {
        const menu = document.getElementById("tabContextMenu");
        if (!menu) return;

        document.addEventListener("click", () => menu.classList.remove("show"));
        window.addEventListener("resize", () => menu.classList.remove("show"));

        menu.querySelectorAll(".ctx-item").forEach(item => {
            item.addEventListener("click", (e) => {
                e.stopPropagation();
                menu.classList.remove("show");
                const action = item.getAttribute("data-action");
                handleContextAction(action, contextTargetTabId);
            });
        });
    }

    function handleContextAction(action, tabId) {
        const targetTab = tabs.find(t => t.id === tabId) || tabs.find(t => t.id === currentTabId);
        if (!targetTab) return;

        switch (action) {
            case "run":
                const codeToRun = (tabId === currentTabId) ? getEditorCode() : targetTab.code;
                if (!codeToRun.trim()) {
                    showToast("Code is empty!", "fa-triangle-exclamation");
                    return;
                }
                window.location.href = `novax://execute?code=${encodeURIComponent(codeToRun)}`;
                showToast(translations[currentLang]?.toast_sent || "Sent to NovaX Desktop!", "fa-rocket");
                break;
            case "rename":
                openRenameModal(tabId);
                break;
            case "duplicate":
                duplicateTab(tabId);
                break;
            case "save":
                if (tabId === currentTabId) {
                    saveTabsToStorage(true);
                } else {
                    saveTabsToStorage(true);
                }
                break;
            case "export":
                const exportCode = (tabId === currentTabId) ? getEditorCode() : targetTab.code;
                const blob = new Blob([exportCode], { type: "text/plain;charset=utf-8" });
                const a = document.createElement("a");
                a.href = URL.createObjectURL(blob);
                a.download = targetTab.title.endsWith(".lua") ? targetTab.title : targetTab.title + ".lua";
                a.click();
                showToast(translations[currentLang]?.toast_exported || "Script exported successfully!", "fa-download");
                break;
            case "format":
                if (tabId !== currentTabId) switchTab(tabId);
                const raw = getEditorCode();
                setEditorCode(beautifyLuau(raw));
                saveTabsToStorage();
                showToast(translations[currentLang]?.toast_formatted || "Luau code formatted!", "fa-wand-magic-sparkles");
                break;
            case "copy":
                const copyCode = (tabId === currentTabId) ? getEditorCode() : targetTab.code;
                navigator.clipboard.writeText(copyCode);
                showToast(translations[currentLang]?.toast_copied || "Code copied to clipboard!", "fa-copy");
                break;
            case "clear":
                if (tabId !== currentTabId) switchTab(tabId);
                setEditorCode("-- Workspace Cleared\n");
                saveTabsToStorage();
                showToast(translations[currentLang]?.toast_cleared || "Workspace cleared!", "fa-broom");
                break;
            case "close":
                closeTab(tabId);
                break;
            case "close_others":
                closeOtherTabs(tabId);
                break;
            case "delete":
                deleteTab(tabId);
                break;
        }
    }

    let renamingTabId = null;
    function openRenameModal(tabId) {
        renamingTabId = tabId;
        const targetTab = tabs.find(t => t.id === tabId);
        if (!targetTab) return;

        const renameModal = document.getElementById("renameModal");
        const renameInput = document.getElementById("renameTabInput");
        if (renameModal && renameInput) {
            renameInput.value = targetTab.title;
            renameModal.classList.add("show");
            setTimeout(() => {
                renameInput.focus();
                renameInput.select();
            }, 50);
        }
    }

    function initRenameModal() {
        const renameModal = document.getElementById("renameModal");
        const renameInput = document.getElementById("renameTabInput");
        const btnConfirm = document.getElementById("btnConfirmRename");
        const btnCancel = document.getElementById("btnCancelRename");
        const btnClose = document.getElementById("btnCloseRename");

        const close = () => renameModal?.classList.remove("show");

        const submitRename = () => {
            if (!renamingTabId || !renameInput) return;
            const newTitle = renameInput.value.trim();
            if (newTitle) {
                const targetTab = tabs.find(t => t.id === renamingTabId);
                if (targetTab) {
                    targetTab.title = newTitle;
                    renderTabs();
                    saveTabsToStorage();
                    showToast((translations[currentLang]?.toast_tab_renamed || "Tab renamed to ") + newTitle, "fa-pen-to-square");
                }
            }
            close();
        };

        if (btnConfirm) btnConfirm.addEventListener("click", submitRename);
        if (btnCancel) btnCancel.addEventListener("click", close);
        if (btnClose) btnClose.addEventListener("click", close);

        if (renameInput) {
            renameInput.addEventListener("keydown", (e) => {
                if (e.key === "Enter") {
                    e.preventDefault();
                    submitRename();
                } else if (e.key === "Escape") {
                    close();
                }
            });
        }

        if (renameModal) {
            renameModal.addEventListener("click", (e) => {
                if (e.target === renameModal) close();
            });
        }
    }

    const popularVault = [
        {
            title: "Infinite Yield FE",
            code: `loadstring(game:HttpGet("https://raw.githubusercontent.com/EdgeIY/infiniteyield/master/source"))()\nprint("[NovaX] Infinite Yield Loaded!")`
        },
        {
            title: "Redz Hub Blox Fruits",
            code: `loadstring(game:HttpGet("https://raw.githubusercontent.com/realredz/BloxFruits/main/Source.lua"))()\nprint("[NovaX] Redz Hub Loaded!")`
        },
        {
            title: "Rivals Sheeshable Hub",
            code: `loadstring(game:HttpGet("https://raw.githubusercontent.com/Sheeshable/Rivals/main/hub.lua"))()\nprint("[NovaX] Rivals Aimbot Attached!")`
        },
        {
            title: "Fisch Speed Hub X",
            code: `loadstring(game:HttpGet("https://raw.githubusercontent.com/AhmadV99/SpeedHubX/main/Fisch.lua"))()\nprint("[NovaX] Fisch Auto-Fishing Loaded!")`
        },
        {
            title: "Dex Explorer V4",
            code: `loadstring(game:HttpGet("https://raw.githubusercontent.com/infyiff/backup/main/dex.lua"))()\nprint("[NovaX] Dex V4 Explorer Opened!")`
        },
        {
            title: "Blade Ball Auto-Parry",
            code: `loadstring(game:HttpGet("https://raw.githubusercontent.com/FFJ1/Roblox-Exploits/main/BladeBall.lua"))()\nprint("[NovaX] Blade Ball Curve Parry Loaded!")`
        }
    ];

    function renderVault() {
        const vaultContainer = document.getElementById("vaultList");
        if (!vaultContainer) return;

        vaultContainer.innerHTML = "";
        popularVault.forEach((script, idx) => {
            const item = document.createElement("div");
            item.className = "script-item";
            item.innerHTML = `
                <div class="script-info">
                    <i class="fa-solid fa-bolt script-icon"></i>
                    <span class="script-name">${script.title}</span>
                </div>
            `;
            item.addEventListener("click", () => {
                addNewTab(script.title.replace(/\s+/g, "_") + ".lua", script.code);
                showToast(`Loaded ${script.title} into new tab!`, "fa-bolt");
                const webSidebar = document.getElementById("webSidebar");
                const sidebarBackdrop = document.getElementById("sidebarBackdrop");
                if (window.innerWidth <= 768 && webSidebar) {
                    webSidebar.classList.remove("open");
                    if (sidebarBackdrop) sidebarBackdrop.classList.remove("show");
                }
            });

            item.addEventListener("contextmenu", (e) => {
                e.preventDefault();
                addNewTab(script.title.replace(/\s+/g, "_") + ".lua", script.code);
                openContextMenu(e.clientX, e.clientY, currentTabId);
            });

            vaultContainer.appendChild(item);
        });
    }

    function beautifyLuau(code) {
        if (!code || !code.trim()) return "";
        const lines = code.split(/\r?\n/);
        let indentLevel = 0;
        const indentStr = "    ";
        const result = [];

        const blockOpenRegex = /\b(function\b|then\b|do\b|repeat\b|\{)/;
        const blockCloseRegex = /^\s*(end\b|until\b|else\b|elseif\b|\}|\))/;
        const blockMidRegex = /^\s*(else\b|elseif\b)/;

        for (let rawLine of lines) {
            let line = rawLine.trim();
            if (!line) {
                result.push("");
                continue;
            }

            if (blockCloseRegex.test(line) && !blockMidRegex.test(line)) {
                indentLevel = Math.max(0, indentLevel - 1);
            } else if (blockMidRegex.test(line)) {
                indentLevel = Math.max(0, indentLevel - 1);
            }

            result.push(indentStr.repeat(indentLevel) + line);

            if (blockOpenRegex.test(line) || blockMidRegex.test(line)) {
                indentLevel++;
            }
        }
        return result.join("\n");
    }

    function minifyLuau(code) {
        if (!code || !code.trim()) return "";
        return code
            .split(/\r?\n/)
            .map(l => l.trim())
            .filter(l => l && !l.startsWith("--"))
            .join(" ");
    }

    function registerMonacoThemes() {
        if (!window.monaco) return;

        monaco.editor.defineTheme("NovaXTheme", {
            base: "vs-dark",
            inherit: true,
            rules: [
                { token: "comment", foreground: "64748b", fontStyle: "italic" },
                { token: "keyword", foreground: "38bdf8", fontStyle: "bold" },
                { token: "string", foreground: "34d399" },
                { token: "number", foreground: "fbbf24" },
                { token: "identifier", foreground: "f8fafc" },
                { token: "delimiter", foreground: "94a3b8" }
            ],
            colors: {
                "editor.background": "#030712",
                "editor.foreground": "#f8fafc",
                "editorLineNumber.foreground": "#334155",
                "editorLineNumber.activeForeground": "#38bdf8",
                "editorCursor.foreground": "#38bdf8",
                "editor.selectionBackground": "#1e3a8a66",
                "editor.inactiveSelectionBackground": "#1e3a8a33"
            }
        });

        monaco.editor.defineTheme("NovaXBlack", {
            base: "vs-dark",
            inherit: true,
            rules: [
                { token: "comment", foreground: "737373", fontStyle: "italic" },
                { token: "keyword", foreground: "38bdf8", fontStyle: "bold" },
                { token: "string", foreground: "4ade80" },
                { token: "number", foreground: "fbbf24" },
                { token: "identifier", foreground: "ffffff" }
            ],
            colors: {
                "editor.background": "#000000",
                "editor.foreground": "#ffffff",
                "editorLineNumber.foreground": "#404040",
                "editorLineNumber.activeForeground": "#ffffff",
                "editorCursor.foreground": "#ffffff",
                "editor.selectionBackground": "#26262688"
            }
        });

        monaco.editor.defineTheme("NovaXPurple", {
            base: "vs-dark",
            inherit: true,
            rules: [
                { token: "comment", foreground: "9333ea", fontStyle: "italic" },
                { token: "keyword", foreground: "c084fc", fontStyle: "bold" },
                { token: "string", foreground: "e879f9" },
                { token: "number", foreground: "fbbf24" },
                { token: "identifier", foreground: "faf5ff" }
            ],
            colors: {
                "editor.background": "#07020f",
                "editor.foreground": "#faf5ff",
                "editorLineNumber.foreground": "#581c87",
                "editorLineNumber.activeForeground": "#c084fc",
                "editorCursor.foreground": "#e879f9",
                "editor.selectionBackground": "#581c8766"
            }
        });

        monaco.editor.defineTheme("NovaXOcean", {
            base: "vs-dark",
            inherit: true,
            rules: [
                { token: "comment", foreground: "0d9488", fontStyle: "italic" },
                { token: "keyword", foreground: "38bdf8", fontStyle: "bold" },
                { token: "string", foreground: "2dd4bf" },
                { token: "number", foreground: "fbbf24" },
                { token: "identifier", foreground: "f0fdfa" }
            ],
            colors: {
                "editor.background": "#020f1a",
                "editor.foreground": "#f0fdfa",
                "editorLineNumber.foreground": "#134e4a",
                "editorLineNumber.activeForeground": "#2dd4bf",
                "editorCursor.foreground": "#2dd4bf",
                "editor.selectionBackground": "#0f766e66"
            }
        });
    }

    function initMonaco() {
        if (window.require) {
            window.require.config({ paths: { vs: "https://cdnjs.cloudflare.com/ajax/libs/monaco-editor/0.45.0/min/vs" } });
            window.require(["vs/editor/editor.main"], function () {
                const host = document.getElementById("monacoHost");
                if (!host) return;

                registerMonacoThemes();

                const initialTab = tabs.find(t => t.id === currentTabId) || tabs[0];
                const monacoThemeMap = {
                    blue: "NovaXTheme",
                    black: "NovaXBlack",
                    purple: "NovaXPurple",
                    ocean: "NovaXOcean"
                };

                editorInstance = monaco.editor.create(host, {
                    value: initialTab.code,
                    language: "lua",
                    theme: monacoThemeMap[currentTheme] || "NovaXTheme",
                    fontSize: 13,
                    fontFamily: "'JetBrains Mono', Consolas, 'Courier New', monospace",
                    minimap: { enabled: true },
                    scrollBeyondLastLine: false,
                    automaticLayout: true,
                    tabSize: 4,
                    lineNumbers: "on",
                    renderWhitespace: "selection",
                    smoothScrolling: true,
                    cursorBlinking: "smooth"
                });

                editorInstance.onDidChangeModelContent(() => {
                    const currentTab = tabs.find(t => t.id === currentTabId);
                    if (currentTab) {
                        currentTab.code = editorInstance.getValue();
                        saveTabsToStorage(false);
                    }
                    updateStats();
                });

                editorInstance.onDidChangeCursorPosition((e) => {
                    const statusLineCol = document.getElementById("statusLineCol");
                    if (statusLineCol) {
                        statusLineCol.textContent = `Ln ${e.position.lineNumber}, Col ${e.position.column}`;
                    }
                });

                updateStats();
            });
        } else {
            if (fallbackTextarea) {
                fallbackTextarea.style.display = "block";
                fallbackTextarea.value = (tabs.find(t => t.id === currentTabId) || tabs[0]).code;
                fallbackTextarea.addEventListener("input", () => {
                    const currentTab = tabs.find(t => t.id === currentTabId);
                    if (currentTab) {
                        currentTab.code = fallbackTextarea.value;
                        saveTabsToStorage(false);
                    }
                    updateStats();
                });
            }
        }
    }

    function initActions() {
        const btnSendApp = document.getElementById("btnSendApp");
        const btnSendAppHeader = document.getElementById("btnSendAppHeader");
        const handleSendApp = () => {
            const code = getEditorCode();
            if (!code.trim()) {
                showToast("Editor is empty!", "fa-triangle-exclamation");
                return;
            }
            const protocolUrl = `novax://execute?code=${encodeURIComponent(code)}`;
            window.location.href = protocolUrl;
            showToast(translations[currentLang]?.toast_sent || "Sent to NovaX Desktop App!", "fa-rocket");
        };

        if (btnSendApp) btnSendApp.addEventListener("click", handleSendApp);
        if (btnSendAppHeader) btnSendAppHeader.addEventListener("click", handleSendApp);

        const btnSaveTab = document.getElementById("btnSaveTab");
        if (btnSaveTab) {
            btnSaveTab.addEventListener("click", () => saveTabsToStorage(true));
        }

        const btnCopy = document.getElementById("btnCopy");
        if (btnCopy) {
            btnCopy.addEventListener("click", () => {
                const code = getEditorCode();
                navigator.clipboard.writeText(code);
                showToast(translations[currentLang]?.toast_copied || "Code copied to clipboard!", "fa-copy");
            });
        }

        const btnExport = document.getElementById("btnExport");
        if (btnExport) {
            btnExport.addEventListener("click", () => {
                const currentTab = tabs.find(t => t.id === currentTabId) || { title: "script.lua" };
                const blob = new Blob([getEditorCode()], { type: "text/plain;charset=utf-8" });
                const a = document.createElement("a");
                a.href = URL.createObjectURL(blob);
                a.download = currentTab.title.endsWith(".lua") ? currentTab.title : currentTab.title + ".lua";
                a.click();
                showToast(translations[currentLang]?.toast_exported || "Script exported successfully!", "fa-download");
            });
        }

        const fileInput = document.getElementById("fileInput");
        const btnImport = document.getElementById("btnImport");
        if (btnImport && fileInput) {
            btnImport.addEventListener("click", () => fileInput.click());
            fileInput.addEventListener("change", (e) => {
                const file = e.target.files[0];
                if (!file) return;
                const reader = new FileReader();
                reader.onload = (ev) => {
                    addNewTab(file.name, ev.target.result);
                    showToast(`Imported ${file.name}!`, "fa-folder-open");
                };
                reader.readAsText(file);
                fileInput.value = "";
            });
        }

        const btnFormat = document.getElementById("btnFormat");
        if (btnFormat) {
            btnFormat.addEventListener("click", () => {
                const raw = getEditorCode();
                const formatted = beautifyLuau(raw);
                setEditorCode(formatted);
                saveTabsToStorage();
                showToast(translations[currentLang]?.toast_formatted || "Luau code formatted!", "fa-wand-magic-sparkles");
            });
        }

        const btnMinify = document.getElementById("btnMinify");
        if (btnMinify) {
            btnMinify.addEventListener("click", () => {
                const raw = getEditorCode();
                const minified = minifyLuau(raw);
                setEditorCode(minified);
                saveTabsToStorage();
                showToast("Script minified into single line!", "fa-compress");
            });
        }

        const btnClear = document.getElementById("btnClear");
        if (btnClear) {
            btnClear.addEventListener("click", () => {
                setEditorCode("-- Workspace Cleared\n");
                saveTabsToStorage();
                showToast(translations[currentLang]?.toast_cleared || "Workspace cleared!", "fa-broom");
            });
        }

        const btnAddTab = document.getElementById("btnAddTab");
        if (btnAddTab) {
            btnAddTab.addEventListener("click", () => addNewTab("Script_" + (tabs.length + 1) + ".lua"));
        }

        const btnNewFile = document.getElementById("btnNewFile");
        if (btnNewFile) {
            btnNewFile.addEventListener("click", () => addNewTab("Script_" + (tabs.length + 1) + ".lua"));
        }

        const btnToggleSidebar = document.getElementById("btnToggleSidebar");
        const webSidebar = document.getElementById("webSidebar");
        const sidebarBackdrop = document.getElementById("sidebarBackdrop");
        if (btnToggleSidebar && webSidebar) {
            btnToggleSidebar.addEventListener("click", () => {
                if (window.innerWidth <= 768) {
                    webSidebar.classList.toggle("open");
                    if (sidebarBackdrop) {
                        sidebarBackdrop.classList.toggle("show", webSidebar.classList.contains("open"));
                    }
                } else {
                    webSidebar.classList.toggle("collapsed");
                }
            });
        }

        if (sidebarBackdrop && webSidebar) {
            sidebarBackdrop.addEventListener("click", () => {
                webSidebar.classList.remove("open");
                sidebarBackdrop.classList.remove("show");
            });
        }

        const btnSnippets = document.getElementById("btnSnippets");
        const snippetsDropdown = document.getElementById("snippetsDropdown");
        if (btnSnippets && snippetsDropdown) {
            btnSnippets.addEventListener("click", (e) => {
                e.stopPropagation();
                snippetsDropdown.classList.toggle("show");
            });
            document.addEventListener("click", () => snippetsDropdown.classList.remove("show"));

            document.querySelectorAll(".snippet-opt").forEach(opt => {
                opt.addEventListener("click", () => {
                    const snippetKey = opt.getAttribute("data-snippet");
                    insertSnippet(snippetKey);
                    snippetsDropdown.classList.remove("show");
                });
            });
        }

        const searchInput = document.getElementById("searchVaultInput");
        if (searchInput) {
            searchInput.addEventListener("input", (e) => {
                const query = e.target.value.toLowerCase();
                document.querySelectorAll(".script-item").forEach(item => {
                    const title = item.querySelector(".script-name")?.textContent.toLowerCase() || "";
                    item.style.display = title.includes(query) ? "flex" : "none";
                });
            });
        }
        const btnHelp = document.getElementById("btnHelp");
        const helpModal = document.getElementById("helpModal");
        const btnCloseHelp = document.getElementById("btnCloseHelp");

        if (btnHelp && helpModal) {
            btnHelp.addEventListener("click", () => helpModal.classList.add("show"));
        }
        if (btnCloseHelp && helpModal) {
            btnCloseHelp.addEventListener("click", () => helpModal.classList.remove("show"));
        }
        if (helpModal) {
            helpModal.addEventListener("click", (e) => {
                if (e.target === helpModal) helpModal.classList.remove("show");
            });
        }

        document.addEventListener("keydown", (e) => {
            if (e.key === "Escape") {
                helpModal?.classList.remove("show");
                document.getElementById("renameModal")?.classList.remove("show");
                document.getElementById("tabContextMenu")?.classList.remove("show");
            }

            if ((e.ctrlKey || e.metaKey) && e.key === "Enter") {
                e.preventDefault();
                document.getElementById("btnSendApp")?.click();
            } else if ((e.ctrlKey || e.metaKey) && e.shiftKey && e.key.toLowerCase() === "s") {
                e.preventDefault();
                document.getElementById("btnExport")?.click();
            } else if ((e.ctrlKey || e.metaKey) && !e.shiftKey && e.key.toLowerCase() === "s") {
                e.preventDefault();
                saveTabsToStorage(true);
            }
        });

        document.querySelectorAll(".tpl-btn").forEach(btn => {
            btn.addEventListener("click", () => {
                const tplKey = btn.getAttribute("data-tpl");
                insertTemplate(tplKey);
                if (helpModal) helpModal.classList.remove("show");
            });
        });

        document.querySelectorAll(".touch-key").forEach(keyBtn => {
            keyBtn.addEventListener("click", () => {
                const text = keyBtn.getAttribute("data-insert");
                if (!text) return;
                if (editorInstance) {
                    const pos = editorInstance.getPosition();
                    editorInstance.executeEdits("", [{
                        range: new monaco.Range(pos.lineNumber, pos.column, pos.lineNumber, pos.column),
                        text: text
                    }]);
                    editorInstance.focus();
                } else if (fallbackTextarea) {
                    const start = fallbackTextarea.selectionStart;
                    const end = fallbackTextarea.selectionEnd;
                    const val = fallbackTextarea.value;
                    fallbackTextarea.value = val.substring(0, start) + text + val.substring(end);
                    fallbackTextarea.selectionStart = fallbackTextarea.selectionEnd = start + text.length;
                    fallbackTextarea.focus();
                }
            });
        });
    }

    function insertTemplate(tpl) {
        let title = "Template.lua";
        let code = "";
        switch (tpl) {
            case "base":
                title = "RobloxBase.lua";
                code = `-- NovaX Base Script Template\nlocal Players = game:GetService("Players")\nlocal LocalPlayer = Players.LocalPlayer\nlocal Character = LocalPlayer.Character or LocalPlayer.CharacterAdded:Wait()\nlocal Humanoid = Character:WaitForChild("Humanoid")\n\nprint("[NovaX] Template Initialized for " .. LocalPlayer.Name)\n`;
                break;
            case "rayfield":
                title = "RayfieldUI.lua";
                code = `-- Rayfield Interface Suite Template\nlocal Rayfield = loadstring(game:HttpGet('https://sirius.menu/rayfield'))()\n\nlocal Window = Rayfield:CreateWindow({\n   Name = "NovaX Hub",\n   LoadingTitle = "NovaX Interface",\n   LoadingSubtitle = "by NovaX Team",\n   ConfigurationSaving = { Enabled = true, FolderName = "NovaXConfig", FileName = "Config" }\n})\n\nlocal MainTab = Window:CreateTab("Main", 4483362458)\nMainTab:CreateButton({\n   Name = "Test Notification",\n   Callback = function()\n       Rayfield:Notify({ Title = "NovaX", Content = "Button Clicked!", Duration = 3 })\n   end,\n})\n`;
                break;
            case "orion":
                title = "OrionLibrary.lua";
                code = `-- Orion Library UI Template\nlocal OrionLib = loadstring(game:HttpGet(('https://raw.githubusercontent.com/shlexware/Orion/main/source')))()\nlocal Window = OrionLib:MakeWindow({Name = "NovaX Hub", HidePremium = false, SaveConfig = true, ConfigFolder = "NovaX"})\n\nlocal Tab = Window:MakeTab({Name = "Main", Icon = "rbxassetid://4483345998", PremiumOnly = false})\nTab:AddButton({Name = "Print Hello", Callback = function() print("Hello from NovaX!") end})\nOrionLib:Init()\n`;
                break;
            case "antiafk":
                title = "AntiAFK.lua";
                code = `-- Anti-AFK (20 min Timeout Bypass)\nlocal vu = game:GetService("VirtualUser")\ngame:GetService("Players").LocalPlayer.Idled:Connect(function()\n    vu:Button2Down(Vector2.new(0,0), workspace.CurrentCamera.CFrame)\n    task.wait(1)\n    vu:Button2Up(Vector2.new(0,0), workspace.CurrentCamera.CFrame)\n    print("[NovaX] Anti-AFK loop executed!")\nend)\n`;
                break;
        }

        addNewTab(title, code);
        showToast(`Loaded ${title} template!`, "fa-wand-magic-sparkles");
    }

    function insertSnippet(key) {
        let code = "";
        switch (key) {
            case "antiafk":
                code = `\n-- Anti-AFK (20 min Timeout Bypass)\nlocal vu = game:GetService("VirtualUser")\ngame:GetService("Players").LocalPlayer.Idled:Connect(function()\n    vu:Button2Down(Vector2.new(0,0), workspace.CurrentCamera.CFrame)\n    task.wait(1)\n    vu:Button2Up(Vector2.new(0,0), workspace.CurrentCamera.CFrame)\n    print("[NovaX] Anti-AFK triggered!")\nend)\n`;
                break;
            case "serverhop":
                code = `\n-- Server Hop / Rejoin\nlocal ts = game:GetService("TeleportService")\nlocal p = game:GetService("Players").LocalPlayer\nlocal HttpService = game:GetService("HttpService")\nlocal servers = HttpService:JSONDecode(game:HttpGet("https://games.roblox.com/v1/games/" .. game.PlaceId .. "/servers/Public?sortOrder=Asc&limit=100"))\nfor _, s in ipairs(servers.data) do\n    if s.playing < s.maxPlayers and s.id ~= game.JobId then\n        ts:TeleportToPlaceInstance(game.PlaceId, s.id, p)\n        break\n    end\nend\n`;
                break;
            case "infjump":
                code = `\n-- Infinite Jump & 50 Speed\nlocal uis = game:GetService("UserInputService")\nlocal lp = game:GetService("Players").LocalPlayer\nuis.JumpRequest:Connect(function()\n    if lp.Character and lp.Character:FindFirstChildOfClass("Humanoid") then\n        lp.Character:FindFirstChildOfClass("Humanoid"):ChangeState("Jumping")\n    end\nend)\npcall(function() lp.Character:FindFirstChildOfClass("Humanoid").WalkSpeed = 50 end)\n`;
                break;
            case "esp":
                code = `\n-- Highlight Player ESP\nlocal players = game:GetService("Players")\nlocal function applyEsp(p)\n    if p == players.LocalPlayer then return end\n    p.CharacterAdded:Connect(function(c)\n        local h = Instance.new("Highlight")\n        h.FillColor = Color3.fromRGB(56, 189, 248)\n        h.Parent = c\n    end)\n    if p.Character then\n        local h = Instance.new("Highlight")\n        h.FillColor = Color3.fromRGB(56, 189, 248)\n        h.Parent = p.Character\n    end\nend\nfor _, p in ipairs(players:GetPlayers()) do applyEsp(p) end\nplayers.PlayerAdded:Connect(applyEsp)\n`;
                break;
            case "loadstring":
                code = `\nloadstring(game:HttpGet("https://raw.githubusercontent.com/user/repo/main/script.lua"))()\n`;
                break;
        }

        if (editorInstance) {
            const position = editorInstance.getPosition();
            editorInstance.executeEdits("", [{
                range: new monaco.Range(position.lineNumber, position.column, position.lineNumber, position.column),
                text: code
            }]);
            editorInstance.focus();
        } else if (fallbackTextarea) {
            fallbackTextarea.value += code;
        }
        showToast("Snippet inserted!", "fa-bolt");
    }

    function checkUrlParams() {
        try {
            const urlParams = new URLSearchParams(window.location.search);
            const scriptIdx = urlParams.get("script");
            const loadUrl = urlParams.get("url") || urlParams.get("load");
            const rawCode = urlParams.get("code");
            const titleParam = urlParams.get("title");

            if (scriptIdx !== null && popularVault[parseInt(scriptIdx)]) {
                const s = popularVault[parseInt(scriptIdx)];
                addNewTab(s.title.replace(/\s+/g, "_") + ".lua", s.code);
            } else if (loadUrl) {
                const tabTitle = titleParam || "RemoteScript.lua";
                addNewTab(tabTitle, `-- Loading ${loadUrl}...\nloadstring(game:HttpGet("${loadUrl}"))()`);
            } else if (rawCode) {
                addNewTab(titleParam || "Imported.lua", decodeURIComponent(rawCode));
            }
        } catch (e) { }
    }

    renderTabs();
    renderVault();
    initLanguageDropdown();
    applyLanguage(currentLang);
    initThemeDropdown();
    applyTheme(currentTheme);
    initContextMenu();
    initRenameModal();
    initActions();
    initMonaco();

    // ============================================
    // LUAU OBFUSCATOR & MINIFIER ENGINE
    // ============================================
    const btnObfuscator = document.getElementById('btnObfuscator');
    const obfuscatorModal = document.getElementById('obfuscatorModal');
    const btnCloseObfuscator = document.getElementById('btnCloseObfuscator');
    const obfSourceText = document.getElementById('obfSourceText');
    const obfResultText = document.getElementById('obfResultText');
    const btnRunObfuscate = document.getElementById('btnRunObfuscate');
    const btnLoadCurrentTab = document.getElementById('btnLoadCurrentTab');
    const btnCopyObfuscated = document.getElementById('btnCopyObfuscated');
    const btnApplyToEditor = document.getElementById('btnApplyToEditor');
    const srcSizeBadge = document.getElementById('srcSizeBadge');
    const outSizeBadge = document.getElementById('outSizeBadge');

    function formatBytes(bytes) {
        if (bytes === 0) return '0 B';
        if (bytes < 1024) return bytes + ' B';
        return (bytes / 1024).toFixed(1) + ' KB';
    }

    function minifyLuau(code) {
        if (!code) return '';
        // 1. Remove multi-line comments --[[ ... ]]
        let out = code.replace(/--\[\[[\s\S]*?\]\]/g, '');
        // 2. Remove single line comments
        out = out.replace(/--[^\r\n]*/g, '');
        // 3. Clean up multiple spaces and empty lines
        out = out.split('\n')
            .map(line => line.trim())
            .filter(line => line.length > 0)
            .join('\n');
        return out;
    }

        
    function hexObfuscateLuau(code) {
        if (!code) return '';
        const minified = minifyLuau(code);
        const randId = () => '_0x' + Math.random().toString(16).substr(2, 6);
        const varChar = randId();
        const varStr = randId();
        const varFn = randId();
        const byteArr = [];
        for (let i = 0; i < minified.length; i++) {
            byteArr.push(minified.charCodeAt(i));
        }
        const chunked = [];
        for (let i = 0; i < byteArr.length; i += 25) {
            chunked.push(byteArr.slice(i, i + 25).join(', '));
        }
        const header = "--[[ NovaX V2.4.0 Protected Script | Hex-Byte Encryption ]]--\n";
        const payload = "local " + varChar + " = string.char;\n" +
            "local " + varStr + " = {\n    " + chunked.join(',\n    ') + "\n};\n" +
            "local " + varFn + " = \"\";\n" +
            "for _, b in ipairs(" + varStr + ") do " + varFn + " = " + varFn + " .. " + varChar + "(b) end;\n" +
            "local exec = loadstring or load;\n" +
            "if exec then exec(" + varFn + ")() else error(\"NovaX Engine Required\") end;";
        return header + payload;
    }

    function vmWrapperLuau(code) {
        if (!code) return '';
        const minified = minifyLuau(code);
        const randId = () => '_0x' + Math.random().toString(16).substr(2, 6);
        const vKey = Math.floor(Math.random() * 200) + 20;
        const vTable = randId();
        const vKeyName = randId();
        const vOut = randId();
        const xorBytes = [];
        for (let i = 0; i < minified.length; i++) {
            xorBytes.push(minified.charCodeAt(i) ^ vKey);
        }
        const chunked = [];
        for (let i = 0; i < xorBytes.length; i += 25) {
            chunked.push(xorBytes.slice(i, i + 25).join(', '));
        }
        const header = "--[[ NovaX V2.4.0 VM Wrapper | Anti-Tamper Virtual Closure ]]--\n";
        const payload = "local " + vKeyName + " = " + vKey + ";\n" +
            "local " + vTable + " = { " + chunked.join(', ') + " };\n" +
            "local " + vOut + " = {};\n" +
            "for i = 1, #" + vTable + " do\n" +
            "    local b = bit32 and bit32.bxor(" + vTable + "[i], " + vKeyName + ") or (" + vTable + "[i] ~ " + vKeyName + ");\n" +
            "    table.insert(" + vOut + ", string.char(b));\n" +
            "end;\n" +
            "local _run = loadstring or load;\n" +
            "if _run then _run(table.concat(" + vOut + "))() end;";
        return header + payload;
    }


    function runObfuscation() {
        const src = obfSourceText.value;
        if (!src || !src.trim()) {
            showToast("Please enter or load a Luau script first!", "fa-triangle-exclamation");
            return;
        }

        const selectedMode = document.querySelector('input[name="obfMode"]:checked')?.value || 'minify';
        let result = '';

        if (selectedMode === 'minify') {
            result = minifyLuau(src);
        } else if (selectedMode === 'hex') {
            result = hexObfuscateLuau(src);
        } else if (selectedMode === 'wrapper') {
            result = vmWrapperLuau(src);
        }

        obfResultText.value = result;
        srcSizeBadge.textContent = formatBytes(new Blob([src]).size);
        outSizeBadge.textContent = formatBytes(new Blob([result]).size);
        showToast("Script processed successfully!", "fa-wand-magic-sparkles");
    }

    if (btnObfuscator && obfuscatorModal) {
        btnObfuscator.addEventListener('click', () => {
            obfuscatorModal.style.display = 'flex';
            // Auto load current editor tab if available
            const currentTab = tabs.find(t => t.id === currentTabId);
            if (currentTab && (!obfSourceText.value || !obfSourceText.value.trim())) {
                obfSourceText.value = getEditorCode();
                srcSizeBadge.textContent = formatBytes(new Blob([obfSourceText.value]).size);
            }
        });

        btnCloseObfuscator.addEventListener('click', () => {
            obfuscatorModal.style.display = 'none';
        });

        obfuscatorModal.addEventListener('click', (e) => {
            if (e.target === obfuscatorModal) obfuscatorModal.style.display = 'none';
        });
    }

    if (btnRunObfuscate) {
        btnRunObfuscate.addEventListener('click', runObfuscation);
    }

    if (btnLoadCurrentTab) {
        btnLoadCurrentTab.addEventListener('click', () => {
            const currentTab = tabs.find(t => t.id === currentTabId);
            if (currentTab) {
                obfSourceText.value = getEditorCode();
                srcSizeBadge.textContent = formatBytes(new Blob([obfSourceText.value]).size);
                showToast("Active tab loaded into source!", "fa-file-import");
            }
        });
    }

    if (btnCopyObfuscated) {
        btnCopyObfuscated.addEventListener('click', () => {
            if (!obfResultText.value) {
                showToast("No processed code to copy!", "fa-triangle-exclamation");
                return;
            }
            navigator.clipboard.writeText(obfResultText.value);
            showToast("Obfuscated script copied to clipboard!", "fa-copy");
        });
    }

    if (btnApplyToEditor) {
        btnApplyToEditor.addEventListener('click', () => {
            if (!obfResultText.value) {
                showToast("Please process a script first!", "fa-triangle-exclamation");
                return;
            }
            const currentTab = tabs.find(t => t.id === currentTabId);
            if (currentTab) {
                setEditorCode(obfResultText.value);
                saveTabsToStorage();
                obfuscatorModal.style.display = 'none';
                showToast("Applied to active editor tab!", "fa-circle-check");
            }
        });
    }

    // Radio card active state toggle
    document.querySelectorAll('input[name="obfMode"]').forEach(radio => {
        radio.addEventListener('change', (e) => {
            document.querySelectorAll('.obf-mode-card').forEach(c => {
                c.style.borderColor = 'var(--border)';
            });
            e.target.closest('.obf-mode-card').style.borderColor = 'var(--cyan)';
        });
    });

});



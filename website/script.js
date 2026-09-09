document.addEventListener('DOMContentLoaded', () => {
    const mouseLight = document.getElementById('mouseLight');
    if (mouseLight) {
        window.addEventListener('mousemove', (e) => {
            mouseLight.style.left = `${e.clientX}px`;
            mouseLight.style.top = `${e.clientY}px`;
        });
    }

    const toastContainer = document.getElementById('toastContainer');

    function showToast(message, icon = 'fa-circle-check') {
        if (!toastContainer) return;
        const toast = document.createElement('div');
        toast.className = 'toast';
        toast.innerHTML = `<i class="fa-solid ${icon} text-accent"></i> <span>${message}</span>`;
        toastContainer.appendChild(toast);

        setTimeout(() => {
            toast.remove();
        }, 3000);
    }

    const translations = {
        en: {
            nav_home: "Home",
            nav_webstudio: "Web Studio",
            btn_webstudio: "NovaX Web Studio",
            nav_features: "Features",
            nav_scripthub: "Script Hub",
            nav_tools: "Tools",
            nav_docs: "Docs & UNC",
            nav_compare: "Why NovaX",
            nav_faq: "FAQ",
            nav_contributors: "Team",
            changelog_tag: "WHAT'S NEW",
            changelog_title: "NovaX V2.4.0 Official Changelog",
            changelog_desc: "Discover the newest features, performance enhancements, and engine optimizations in version 2.4.0.",
            cl_v240_title: "NovaX Release v2.4.0",
            cl_v240_badge: "STABLE",
            cl_v240_subtitle: "Build 2026.09 • Quality & Usability Update",
            cl_v240_status: "CURRENT",
            cl_v240_feat_1_title: "Dynamic Themes \u0026 Stationary Hover",
            cl_v240_feat_1_desc: "Hover borders follow the active accent, including Custom Hex and theme changes. Editor toolbar buttons stay in place without lift or an external glow layer.",
            cl_v240_feat_2_title: "Bootstrapper \u0026 Reliable Updates",
            cl_v240_feat_2_desc: "Refined Bootstrapper install/update UI and integrity handling, including same-version hash updates without repeated update loops.",
            cl_v240_feat_3_title: "User Data \u0026 Welcome Experience",
            cl_v240_feat_3_desc: "Updates preserve tabs, scripts, settings and workspace data. The first-run Welcome experience follows the active theme and retains its completion state.",
            cl_v240_feat_4_title: "Console \u0026 Interface Polish",
            cl_v240_feat_4_desc: "Console filters, search and bounded history are complemented by Dashboard/Settings spacing, responsive toolbar sizing and corrected language labels with vector flags.",
            cl_v240_feat_5_title: "Pairing \u0026 Session Security",
            cl_v240_feat_5_desc: "Pairing and session security fixes preserve production authorization and download integrity checks.",
            cl_v240_feat_6_title: "Script Hub API Improvements",
            cl_v240_feat_6_desc: "A separate API provider improves search reliability and performance with request cancellation, duplicate suppression, a short bounded cache, safer response handling and reliable pagination.",
            cl_v230_title: "NovaX Release v2.3.0",
            cl_v230_badge: "PREVIOUS",
            cl_v230_subtitle: "Build 2026.09 • Velocity & Editor Release",
            cl_feat_1_title: "Velocity API Migration & Improved Compatibility",
            cl_feat_1_desc: "Migrated NovaX from the legacy API to the new Velocity provider. Injection reliability and script execution stability are significantly improved.",
            cl_feat_2_title: "Script Compatibility & 99% UNC / 98% sUNC",
            cl_feat_2_desc: "Updated compatibility rating to 99% UNC and 98% sUNC. Improved provider state handling and script execution success rate across supported games.",
            cl_feat_3_title: "Provider Integration & General Stability",
            cl_feat_3_desc: "Improved Velocity API integration, session lifecycle management, and general injection reliability. General stability improvements across the injection pipeline.",
            cl_feat_4_title: "NovaX Web Studio Multi-Stage Obfuscator",
            cl_feat_4_desc: "Advanced multi-round XOR byte-array encryption and anti-tamper wrapper for custom Luau scripts.",
            cl_feat_5_title: "Attach Notifications & Emergency Kill Roblox",
            cl_feat_5_desc: "Customize in-game attach notifications, toggle execution SFX, and terminate stuck Roblox clients instantly.",
            cl_v221_title: "NovaX Release v2.2.1",
            cl_v221_subtitle: "Maintenance Release",
            cl_v221_feat_1_title: "General Stability Improvements",
            cl_v221_feat_1_desc: "Improved overall application stability and reliability.",
            cl_v221_feat_2_title: "Editor & Interface Improvements",
            cl_v221_feat_2_desc: "Improved editor behavior and general UI consistency.",
            cl_v221_feat_3_title: "Settings Reliability",
            cl_v221_feat_3_desc: "Improved settings loading and persistence across application sessions.",
            cl_v221_feat_4_title: "Roblox Detection Improvements",
            cl_v221_feat_4_desc: "Improved Roblox process detection and status synchronization.",
            cl_v221_feat_5_title: "Minor Bug Fixes",
            cl_v221_feat_5_desc: "Fixed various minor issues reported in the previous release.",
            hero_status: "Roblox: Operational & Undetected • UNC 99% • sUNC 98% • Level 8",
            hero_title_1: "Run Your Roblox Scripts.",
            hero_title_2: "Fast, Clean & Crash-Free.",
            hero_desc: "Say goodbye to laggy injectors, broken syntax, and endless ad-links. NovaX V2.4.0 gives you a smooth, VS Code-like experience with 99% UNC / 98% sUNC support and a built-in Script Hub.",
            btn_download: "Get NovaX V2.4.0 Free",
            btn_discord: "Join our Discord",
            micro_safe: "100% Clean & Safe",
            micro_instant: "Instant Attachment",
            mockup_status: "Connected to Roblox",
            sidebar_nav: "NAVIGATION",
            mockup_editor: "Editor",
            mockup_settings: "Settings",
            sidebar_status: "ENGINE STATUS",
            btn_execute: "Execute",
            btn_clear: "Clear",
            btn_attached: "Attached",
            stat_unc: "UNC Compatibility",
            stat_unc_sub: "Runs complex scripts without errors",
            stat_latency: "Injection Speed",
            stat_latency_sub: "Instant memory hook with zero lag",
            stat_scripts: "Preloaded Scripts",
            stat_scripts_sub: "Blox Fruits, Rivals, Fisch & more",
            stat_free: "Free & Open Access",
            stat_free_sub: "No paywalls or hidden catches",
            features_tag: "DESIGNED FOR PLAYERS",
            features_title: "Everything You Need in One Clean App",
            features_desc: "Built by scripters who got tired of buggy software. We focused on making NovaX fast, reliable, and a joy to use.",
            feat_1_title: "Monaco Editor (Just like VS Code)",
            feat_1_desc: "Enjoy full Luau syntax highlighting, smart function autocompletion, code folding, and multi-tabs so you never lose your scripts.",
            feat_2_title: "Built-In Script Hub & Search",
            feat_2_desc: "Search thousands of verified scripts online via ScriptBlox. Keyless scripts are clearly labeled so you know before you start.",
            feat_3_title: "Speaks Your Language",
            feat_3_desc: "Switch seamlessly between English, Spanish, and Brazilian Portuguese in real time without needing to restart the app.",
            feat_4_title: "FPS Unlocker & Auto-Connect",
            feat_4_desc: "Break past the standard 60 FPS cap for ultra-smooth gameplay, with automatic attachment the moment Roblox opens.",
            feat_5_title: "8 Gorgeous Custom Themes",
            feat_5_desc: "Match your setup with Electric Blue NovaX, Pure OLED Black (high contrast), Cyberpunk Neon Purple, or Deep Midnight Ocean.",
            feat_6_title: "Works with Standard & Bloxstrap",
            feat_6_desc: "Universal player detection recognizes your active Roblox username across the official client and Bloxstrap automatically.",
            hub_tag: "COMMUNITY FAVORITES",
            hub_title: "Popular Scripts Ready to Run",
            hub_desc: "Click \"Load in Preview\" on any script below to see it live inside the NovaX simulator above!",
            btn_load_preview: "Load in Preview",
            tools_tag: "FREE WEB TOOLS",
            tools_title: "Luau Developer & Player Utilities",
            tools_desc: "Format messy scripts, minify payloads, and generate 1-click loadstrings instantly in your browser.",
            tool_beautifier_title: "Luau Beautifier & Formatter",
            tool_beautifier_sub: "Fix indentation, clean syntax, or compress your Luau scripts in real time.",
            btn_format_code: "Format Code",
            btn_minify_code: "Minify",
            btn_copy: "Copy",
            tool_loadstring_title: "Loadstring Generator",
            tool_loadstring_sub: "Convert raw GitHub / Pastebin URLs into executable 1-line loadstrings.",
            tool_url_label: "Raw Script URL (GitHub / Pastebin):",
            tool_mode_label: "Execution Method:",
            tool_output_label: "Generated Output:",
            btn_generate: "Generate",
            btn_open_in_novax: "Open in NovaX",
            docs_tag: "ARCHITECTURE & API",
            docs_title: "How NovaX Works & 99% UNC Reference",
            docs_desc: "Explore NovaX's lightweight multi-process design, robust sandbox, and comprehensive Luau API cheat sheet.",
            arch_1_title: "Safe Memory Bridge",
            arch_1_desc: "NovaX connects via low-latency memory pipelines, executing Luau bytecode without hooking system files or modifying core OS binaries.",
            arch_2_title: "Monaco Luau Runtime",
            arch_2_desc: "Powered by the exact same engine as VS Code, delivering intelligent IntelliSense autocompletion, real-time syntax checking, and zero typing delay.",
            arch_3_title: "99% UNC Compatibility",
            arch_3_desc: "Fully supports high-level Luau abstractions including Metatable Hooking, Drawing Vector Library, Closure Creation, and File System IO.",
            unc_status_title: "90.4% Unified Naming Convention (UNC) Tested",
            compare_tag: "CLEAR COMPARISON",
            compare_title: "Why Players are Switching to NovaX V2.4.0",
            compare_desc: "See how NovaX stacks up against common alternatives.",
            table_feature: "Feature / Quality",
            table_others: "Other Free Tools",
            faq_tag: "HAVE QUESTIONS?",
            faq_title: "Frequently Asked Questions",
            faq_desc: "Clear, honest answers to what you need to know.",
            faq_1_q: "Is NovaX V2.4.0 really 100% free?",
            faq_1_a: "Yes, absolutely. NovaX V2.4.0 is completely free with all features unlocked — including the Monaco editor, 99% UNC capability, FPS unlocker, and Script Hub.",
            faq_2_q: "Why does Windows Defender or Antivirus flag NovaX?",
            faq_2_a: "Because executors inject script code into the game process's memory to run Luau scripts, antivirus software automatically flags any injector tool generically as 'GameHack' or 'Injector'. This is a common false positive. Simply add the NovaX folder to your antivirus exclusions.",
            faq_3_q: "Does NovaX work with Bloxstrap and Windows 10/11?",
            faq_3_a: "Yes! NovaX was built to support standard Roblox and Bloxstrap seamlessly. It detects your game and profile automatically.",
            faq_4_q: "How do I change the language in NovaX?",
            faq_4_a: "Inside the NovaX app, go to the Settings tab and pick your language (English, Spanish, or Brazilian Portuguese). All buttons, status labels, and descriptions change immediately!",
            cta_title: "Ready to Experience Smoother Scripting?",
            cta_desc: "Download NovaX V2.4.0 now and jump into your favorite games with zero hassle.",
            team_tag: "DEVELOPMENT",
            team_title: "Meet the Team Behind NovaX",
            team_desc: "Passionate developers and designers building the best tools for the community.",
            role_founder: "Founder & Lead Developer",
            role_team: "Design & Interface",
            role_community: "Support & Testing",
            footer_copyright: "© 2026 NovaX V2. Built with precision for Roblox enthusiasts worldwide."
        },
        es: {
            nav_home: "Inicio",
            nav_webstudio: "Web Studio",
            btn_webstudio: "NovaX Web Studio",
            nav_features: "Funciones",
            nav_scripthub: "Script Hub",
            nav_tools: "Herramientas",
            nav_docs: "Docs y UNC",
            nav_compare: "¿Por qué NovaX?",
            nav_faq: "Preguntas",
            nav_contributors: "Equipo",
            changelog_tag: "NOVEDADES",
            changelog_title: "Registro de Cambios Oficial NovaX V2.4.0",
            changelog_desc: "Descubre las novedades, mejoras de rendimiento y optimizaciones de la versión 2.4.0.",
            cl_v240_title: "Actualización NovaX v2.4.0",
            cl_v240_badge: "ESTABLE",
            cl_v240_subtitle: "Compilación 2026.09 • Actualización de Calidad y Usabilidad",
            cl_v240_status: "ACTUAL",
            cl_v240_feat_1_title: "Temas Dinámicos y Botones Estables",
            cl_v240_feat_1_desc: "Los bordes siguen el acento activo, incluido Custom Hex y los cambios de tema. Los botones del Editor permanecen inmóviles, sin elevación ni brillo externo.",
            cl_v240_feat_2_title: "Bootstrapper y Actualizaciones Fiables",
            cl_v240_feat_2_desc: "Mejoras en la interfaz de instalación y actualización y en la integridad, incluidas actualizaciones por hash de la misma versión sin bucles repetidos.",
            cl_v240_feat_3_title: "Datos de Usuario y Bienvenida",
            cl_v240_feat_3_desc: "Las actualizaciones conservan pestañas, scripts, ajustes y workspace. La bienvenida sigue el tema activo y conserva su estado de finalización.",
            cl_v240_feat_4_title: "Consola y Mejoras Visuales",
            cl_v240_feat_4_desc: "Filtros, búsqueda e historial limitado, junto con mejores espacios en Inicio/Ajustes, barra adaptable y textos de idioma corregidos con banderas vectoriales.",
            cl_v240_feat_5_title: "Vinculación y Seguridad de Sesiones",
            cl_v240_feat_5_desc: "Correcciones de vinculación y sesiones que conservan la autorización de producción y las verificaciones de integridad de descarga.",
            cl_v240_feat_6_title: "Mejoras de la API del Script Hub",
            cl_v240_feat_6_desc: "Un proveedor de API independiente mejora la fiabilidad y el rendimiento de las búsquedas con cancelación de solicitudes, supresión de duplicados, caché breve y limitada, manejo seguro de respuestas y paginación fiable.",
            cl_v230_title: "Actualización NovaX v2.3.0",
            cl_v230_badge: "ANTERIOR",
            cl_v230_subtitle: "Compilación 2026.09 • Lanzamiento de Funciones y Correcciones",
            cl_feat_1_title: "Migración a Velocity API (Level 8 • 99% UNC • 98% sUNC)",
            cl_feat_1_desc: "Migrado al motor de ejecución Velocity con 99% UNC, 98% sUNC, Level 8, elevación de Administrador e inyección estable.",
            cl_feat_2_title: "Detección de Errores Luau en Tiempo Real",
            cl_feat_2_desc: "Validador AST que resalta errores de sintaxis, cadenas sin cerrar y bloques incompletos con marcadores rojos.",
            cl_feat_3_title: "8 Temas Integrados y Color de Acento Hex",
            cl_feat_3_desc: "4 nuevos temas dinámicos (Emerald, Crimson, Amber, Sakura) más selector personalizado de color hexadecimal.",
            cl_feat_4_title: "Ofuscador Multi-Etapa de NovaX Web Studio",
            cl_feat_4_desc: "Cifrado XOR multinivel y contenedor anti-manipulación para proteger tus scripts Luau.",
            cl_feat_5_title: "Notificaciones de Inyección y Cerrar Roblox",
            cl_feat_5_desc: "Personaliza notificaciones dentro del juego, sonido SFX de ejecución y cierre forzado de emergencia.",
            cl_v221_title: "NovaX Release v2.2.1",
            cl_v221_subtitle: "Lanzamiento de Mantenimiento",
            cl_v221_feat_1_title: "Mejoras Generales de Estabilidad",
            cl_v221_feat_1_desc: "Mejorada la estabilidad y fiabilidad general de la aplicación.",
            cl_v221_feat_2_title: "Mejoras de Editor e Interfaz",
            cl_v221_feat_2_desc: "Comportamiento del editor mejorado y mayor consistencia en la interfaz de usuario.",
            cl_v221_feat_3_title: "Fiabilidad de Ajustes",
            cl_v221_feat_3_desc: "Mejorada la carga y persistencia de ajustes entre sesiones de la aplicación.",
            cl_v221_feat_4_title: "Mejoras en Detección de Roblox",
            cl_v221_feat_4_desc: "Detección de procesos de Roblox y sincronización de estado optimizadas.",
            cl_v221_feat_5_title: "Correcciones Menores",
            cl_v221_feat_5_desc: "Corregidos varios problemas menores reportados en la versión anterior.",
            hero_status: "Roblox: Operativo y No Detectado • UNC 99% • sUNC 98% • Level 8",
            hero_title_1: "Ejecuta tus Scripts de Roblox.",
            hero_title_2: "Rápido, Limpio y Sin Caídas.",
            hero_desc: "Olvídate de los ejecutores lentos, errores de sintaxis y anuncios molestos. NovaX V2.4.0 te ofrece una experiencia fluida tipo VS Code con 99% UNC y Script Hub integrado.",
            btn_download: "Descargar NovaX V2.4.0 Gratis",
            btn_discord: "Únete a nuestro Discord",
            micro_safe: "100% Seguro y Limpio",
            micro_instant: "Inyección Inmediata",
            mockup_status: "Conectado a Roblox",
            sidebar_nav: "NAVEGACIÓN",
            mockup_editor: "Editor",
            mockup_settings: "Ajustes",
            sidebar_status: "ESTADO MOTOR",
            btn_execute: "Ejecutar",
            btn_clear: "Limpiar",
            btn_attached: "Inyectado",
            stat_unc: "Compatibilidad UNC",
            stat_unc_sub: "Corre scripts avanzados sin errores",
            stat_latency: "Velocidad de Inyección",
            stat_latency_sub: "Conexión instantánea a la memoria",
            stat_scripts: "Scripts Integrados",
            stat_scripts_sub: "Blox Fruits, Rivals, Fisch y más",
            stat_free: "Gratis y Abierto",
            stat_free_sub: "Sin muros de pago ni trampas",
            features_tag: "HECHO PARA JUGADORES",
            features_title: "Todo lo que necesitas en una sola app",
            features_desc: "Creado por scripters cansados de programas com bugs. Nos enfocamos en hacer NovaX rápido, seguro y un placer de usar.",
            feat_1_title: "Editor Monaco (Igual que VS Code)",
            feat_1_desc: "Resaltado de sintaxis Luau, autocompletado inteligente de funciones, plegado de código y multi-pestañas para no perder tu trabajo.",
            feat_2_title: "Script Hub Integrado con Búsqueda",
            feat_2_desc: "Busca miles de scripts verificados en ScriptBlox. Los scripts Keyless vienen marcados claramente para ahorrarte tiempo.",
            feat_3_title: "En tu Idioma",
            feat_3_desc: "Cambia al instante entre Español, Inglés y Portugués Brasileño en tiempo real sin tener que reiniciar la app.",
            feat_4_title: "Desbloqueador de FPS y Auto-Conexión",
            feat_4_desc: "Supera el límite de 60 FPS para una fluidez total, con conexión automática al abrir Roblox.",
            feat_5_title: "4 Temas Visuales Elegantes",
            feat_5_desc: "Elige tu estilo: NovaX Azul Eléctrico, Negro OLED puro (alto contraste), Púrpura Neón Cyberpunk o Medianoche Océano.",
            feat_6_title: "Compatible con Roblox y Bloxstrap",
            feat_6_desc: "Reconoce automáticamente tu usuario activo ya sea en el cliente oficial o en Bloxstrap.",
            hub_tag: "FAVORITOS DE LA COMUNIDAD",
            hub_title: "Scripts Populares Listos para Usar",
            hub_desc: "Haz clic en \"Cargar en Vista Previa\" en cualquier script para probarlo en el simulador de arriba.",
            btn_load_preview: "Cargar en Vista Previa",
            tools_tag: "HERRAMIENTAS WEB GRATIS",
            tools_title: "Utilidades para Desarrolladores Luau",
            tools_desc: "Formatea scripts desordenados, comprime código y genera loadstrings en 1 clic directamente en tu navegador.",
            tool_beautifier_title: "Formateador y Embellecedor Luau",
            tool_beautifier_sub: "Arregla indentación y limpia la sintaxis de tus scripts al instante.",
            btn_format_code: "Formatear Código",
            btn_minify_code: "Comprimir",
            btn_copy: "Copiar",
            tool_loadstring_title: "Generador de Loadstring",
            tool_loadstring_sub: "Convierte enlaces raw de GitHub en loadstrings ejecutables de 1 línea.",
            tool_url_label: "URL Raw del Script (GitHub / Pastebin):",
            tool_mode_label: "Modo de Ejecución:",
            tool_output_label: "Resultado Generado:",
            btn_generate: "Generar",
            btn_open_in_novax: "Abrir en NovaX",
            docs_tag: "ARQUITECTURA Y API",
            docs_title: "Cómo Funciona NovaX y Referencia 99% UNC",
            docs_desc: "Explora la arquitectura segura y la lista completa de funciones Luau soportadas.",
            arch_1_title: "Puente de Memoria Seguro",
            arch_1_desc: "Conexión de baja latencia que ejecuta bytecode Luau sin alterar archivos del sistema.",
            arch_2_title: "Motor Monaco Luau",
            arch_2_desc: "Mismo motor que VS Code con autocompletado inteligente y máxima velocidad.",
            arch_3_title: "Compatibilidad UNC 99% • sUNC 98% • Level 8",
            arch_3_desc: "Soporte completo de Metatables, librería Drawing, Closures y sistema de archivos.",
            unc_status_title: "90.4% Unified Naming Convention (UNC) Verificado",
            compare_tag: "COMPARATIVA DIRECTA",
            compare_title: "Por qué los Jugadores Eligen NovaX V2.4.0",
            compare_desc: "Descubre la diferencia frente a las herramientas comunes del mercado.",
            table_feature: "Característica / Calidad",
            table_others: "Otras Herramientas Gratuitas",
            faq_tag: "¿TIENES DUDAS?",
            faq_title: "Preguntas Frecuentes",
            faq_desc: "Respuestas claras y directas a lo que necesitas saber.",
            faq_1_q: "¿NovaX V2.4.0 es 100% gratuito?",
            faq_1_a: "Sí, totalmente. NovaX V2.4.0 es 100% gratuito con todas las funciones desbloqueadas: Monaco Luau, 99% UNC, FPS Unlocker y Script Hub.",
            faq_2_q: "¿Por qué el antivirus detecta los ejecutores?",
            faq_2_a: "Como los ejecutores inyectan código en la memoria del juego para correr scripts Luau, los antivirus marcan genéricamente a cualquier inyector como 'GameHack'. Es un falso positivo común. Solo añade la carpeta de NovaX a las exclusiones.",
            faq_3_q: "¿Funciona con Bloxstrap e Windows 10/11?",
            faq_3_a: "¡Sí! NovaX fue diseñado para soportar Roblox estándar y Bloxstrap sin configuraciones adicionales.",
            faq_4_q: "¿Cómo cambio el idioma en NovaX?",
            faq_4_a: "Entra a la pestaña de Ajustes dentro de NovaX y elige tu idioma (Español, Inglés o Portugués). Toda la interfaz cambia de inmediato.",
            cta_title: "¿Listo para una experiencia de scripting más fluida?",
            cta_desc: "Descarga NovaX V2.4.0 ahora y disfruta de tus juegos favoritos sin complicaciones.",
            team_tag: "DESARROLLO",
            team_title: "El Equipo DetrÃ¡s de NovaX",
            team_desc: "Desarrolladores y diseÃ±adores apasionados por crear las mejores herramientas para la comunidad.",
            role_founder: "Fundador y Desarrollador Principal",
            role_team: "DiseÃ±o e Interfaz",
            role_community: "Soporte y Pruebas",
            footer_copyright: "© 2026 NovaX V2. Creado con dedicación para los entusiastas de Roblox en todo el mundo."
        },
        pt: {
            nav_home: "Início",
            nav_webstudio: "Web Studio",
            btn_webstudio: "NovaX Web Studio",
            nav_features: "Recursos",
            nav_scripthub: "Script Hub",
            nav_tools: "Ferramentas",
            nav_docs: "Docs e UNC",
            nav_compare: "Por Que o NovaX?",
            nav_faq: "Dúvidas",
            nav_contributors: "Equipe",
            changelog_tag: "NOVIDADES",
            changelog_title: "Registro Oficial de Atualizações NovaX V2.4.0",
            changelog_desc: "Conheça os novos recursos, melhorias de velocidade e otimizações do motor na versão 2.4.0.",
            cl_v240_title: "Atualização NovaX v2.4.0",
            cl_v240_badge: "ESTÁVEL",
            cl_v240_subtitle: "Build 2026.09 • Atualização de Qualidade e Usabilidade",
            cl_v240_status: "ATUAL",
            cl_v240_feat_1_title: "Temas Dinâmicos e Hover sem Movimento",
            cl_v240_feat_1_desc: "As bordas acompanham o destaque ativo, incluindo Custom Hex e trocas de tema. Os botões do Editor ficam imóveis, sem elevação ou brilho externo.",
            cl_v240_feat_2_title: "Bootstrapper e Atualizações Confiáveis",
            cl_v240_feat_2_desc: "Melhorias na interface de instalação/atualização e na integridade, incluindo atualização por hash na mesma versão sem ciclos repetidos.",
            cl_v240_feat_3_title: "Dados do Usuário e Boas-Vindas",
            cl_v240_feat_3_desc: "As atualizações preservam abas, scripts, configurações e workspace. As boas-vindas acompanham o tema ativo e mantêm o estado de conclusão.",
            cl_v240_feat_4_title: "Console e Refinamento Visual",
            cl_v240_feat_4_desc: "Filtros, busca e histórico limitado, além de melhores espaços no Início/Configurações, barra adaptável e textos de idioma corrigidos com bandeiras vetoriais.",
            cl_v240_feat_5_title: "Pareamento e Segurança de Sessões",
            cl_v240_feat_5_desc: "Correções de pareamento e sessões preservam a autorização de produção e as verificações de integridade dos downloads.",
            cl_v240_feat_6_title: "Melhorias na API do Script Hub",
            cl_v240_feat_6_desc: "Um provedor de API separado melhora a confiabilidade e o desempenho das buscas com cancelamento de requisições, supressão de duplicatas, cache curto e limitado, tratamento seguro de respostas e paginação confiável.",
            cl_v230_title: "Atualização NovaX v2.3.0",
            cl_v230_badge: "ANTERIOR",
            cl_v230_subtitle: "Build 2026.09 • Lançamento de Recursos e Correções",
            cl_feat_1_title: "Migração para Velocity API (Level 8 • 99% UNC • 98% sUNC)",
            cl_feat_1_desc: "Migrado para o motor Velocity com 99% UNC, 98% sUNC, Level 8, elevação de Administrador e injeção estável sem travamentos.",
            cl_feat_2_title: "Detecção de Erros Luau em Tempo Real no Monaco",
            cl_feat_2_desc: "Validador AST que identifica erros de sintaxe, strings não fechadas e blocos incompletos com marcadores vermelhos.",
            cl_feat_3_title: "8 Temas Nativos & Cor de Destaque Hex Customizada",
            cl_feat_3_desc: "4 novos temas (Emerald, Crimson, Amber, Sakura) e seletor para definir qualquer cor Hexadecimal no visual.",
            cl_feat_4_title: "Ofuscador Multi-Camadas no NovaX Web Studio",
            cl_feat_4_desc: "Criptografia XOR em múltiplos rounds e empacotamento com proteção contra engenharia reversa.",
            cl_feat_5_title: "Notificações de Injeção Customizadas & Kill Client",
            cl_feat_5_desc: "Personalize avisos dentro do jogo, efeitos sonoros (SFX) e encerramento instantâneo de processos travados.",
            cl_v221_title: "NovaX Release v2.2.1",
            cl_v221_subtitle: "Lançamento de Manutenção",
            cl_v221_feat_1_title: "Melhorias Gerais de Estabilidade",
            cl_v221_feat_1_desc: "Melhorada a estabilidade geral e confiabilidade do aplicativo.",
            cl_v221_feat_2_title: "Melhorias no Editor e Interface",
            cl_v221_feat_2_desc: "Comportamento do editor aprimorado e maior consistência visual na interface.",
            cl_v221_feat_3_title: "Confiabilidade das Configurações",
            cl_v221_feat_3_desc: "Carregamento e persistência de configurações aperfeiçoados entre sessões.",
            cl_v221_feat_4_title: "Melhorias na Detecção do Roblox",
            cl_v221_feat_4_desc: "Detecção aprimorada de processos do Roblox e sincronização de status em tempo real.",
            cl_v221_feat_5_title: "Correções de Bugs Menores",
            cl_v221_feat_5_desc: "Corregidos diversos problemas menores reportados na versão anterior.",
            hero_status: "Roblox: Operacional & Não Detectado • UNC 99% • sUNC 98% • Level 8",
            hero_title_1: "Execute seus Scripts no Roblox.",
            hero_title_2: "Rápido, Leve e Sem Travamentos.",
            hero_desc: "Diga adeus a executores pesados, erros de sintaxe e anúncios infinitos. O NovaX V2.4.0 traz uma experiência leve e fluida igual ao VS Code com 99% UNC e Script Hub integrado.",
            btn_download: "Baixar NovaX V2.4.0 Grátis",
            btn_discord: "Entrar no Discord",
            micro_safe: "100% Limpo & Seguro",
            micro_instant: "Injeção Instantânea",
            mockup_status: "Conectado ao Roblox",
            sidebar_nav: "NAVEGAÇÃO",
            mockup_editor: "Editor",
            mockup_settings: "Configurações",
            sidebar_status: "STATUS DO MOTOR",
            btn_execute: "Executar",
            btn_clear: "Limpar",
            btn_attached: "Injetado",
            stat_unc: "Compatibilidade UNC",
            stat_unc_sub: "Roda scripts complexos sem erros",
            stat_latency: "Velocidade de Injeção",
            stat_latency_sub: "Conexão instantânea com a memória",
            stat_scripts: "Scripts Integrados",
            stat_scripts_sub: "Blox Fruits, Rivals, Fisch e mais",
            stat_free: "Gratuito & Livre",
            stat_free_sub: "Sem pegadinhas ou cobranças",
            features_tag: "FEITO DE JOGADOR PARA JOGADOR",
            features_title: "Tudo o que Você Precisa em um App Limpo",
            features_desc: "Criado por quem joga e programa scripts. Focamos no que realmente importa: velocidade, estabilidade e uma interface gostosa de usar.",
            feat_1_title: "Editor Monaco (Igual ao VS Code)",
            feat_1_desc: "Syntax highlighting completo para Luau, autocompletion inteligente de funções, dobras de código e abas que salvam sozinhas.",
            feat_2_title: "Script Hub Integrado com Busca",
            feat_2_desc: "Pesquise milhares de scripts verificados no ScriptBlox. Scripts Keyless vêm destacados para você não perder tempo com encurtadores.",
            feat_3_title: "No Seu Idioma Nativo",
            feat_3_desc: "Alterne facilmente entre Português do Brasil, Inglês e Espanhol em tempo real sem precisar reiniciar o app.",
            feat_4_title: "FPS Unlocker & Auto-Conexão",
            feat_4_desc: "Quebre o limite padrão de 60 FPS para máxima fluidez, com injeção automática no instante em que o Roblox abre.",
            feat_5_title: "4 Temas Visuais Incríveis",
            feat_5_desc: "Escolha o que mais combina com seu estilo: NovaX Azul Elétrico, Preto OLED puro (alto contraste), Roxo Neon Cyberpunk ou Midnight Oceano.",
            feat_6_title: "Compatível com Roblox Normal & Bloxstrap",
            feat_6_desc: "Detecta automaticamente seu nome de usuário ativo, seja no client oficial do Roblox ou no Bloxstrap.",
            hub_tag: "PREFERIDOS DA COMUNIDADE",
            hub_title: "Scripts Populares Prontos Para Rodar",
            hub_desc: "Clique em \"Carregar no Preview\" em qualquer script abaixo para vê-lo ao vivo no simulador lá em cima!",
            btn_load_preview: "Carregar no Preview",
            tools_tag: "FERRAMENTAS WEB GRÁTIS",
            tools_title: "Utilitários para Desenvolvedores Luau",
            tools_desc: "Formate códigos desorganizados, comprima scripts e crie loadstrings em 1 clique direto no navegador.",
            tool_beautifier_title: "Formatador & Beautifier Luau",
            tool_beautifier_sub: "Ajuste indentação e limpe a sintaxe dos seus scripts em tempo real.",
            btn_format_code: "Formatar Código",
            btn_minify_code: "Minificar",
            btn_copy: "Copiar",
            tool_loadstring_title: "Gerador de Loadstring",
            tool_loadstring_sub: "Transforme links raw do GitHub em comandos executáveis de 1 linha.",
            tool_url_label: "URL Raw do Script (GitHub / Pastebin):",
            tool_mode_label: "Método de Execução:",
            tool_output_label: "Resultado Gerado:",
            btn_generate: "Gerar",
            btn_open_in_novax: "Abrir no NovaX",
            docs_tag: "ARQUITETURA & API",
            docs_title: "Como o NovaX Funciona & Matriz UNC 99% • sUNC 98% • Level 8",
            docs_desc: "Conheça a arquitetura segura do NovaX e o guia rápido com as principais funções globais Luau.",
            arch_1_title: "Ponte de Memória Segura",
            arch_1_desc: "Execução de bytecode Luau com latência zero e total isolamento sem alterar arquivos do sistema.",
            arch_2_title: "Engine Monaco Luau",
            arch_2_desc: "O mesmo motor do VS Code com autocompletar inteligente e performance instantânea.",
            arch_3_title: "Compatibilidade UNC 99% • sUNC 98% • Level 8",
            arch_3_desc: "Suporte completo a Metatables, biblioteca Drawing, Closures e manipulação de arquivos.",
            unc_status_title: "90.4% Unified Naming Convention (UNC) Testado",
            compare_tag: "COMPARAÇÃO DIRETA",
            compare_title: "Por Que os Jogadores Preferem o NovaX V2.4.0?",
            compare_desc: "Veja a diferença prática em relação aos executores comuns da internet.",
            table_feature: "Recurso / Diferencial",
            table_others: "Outras Ferramentas Gratuitas",
            faq_tag: "TIRE SUAS DÚVIDAS",
            faq_title: "Perguntas Frequentes",
            faq_desc: "Respostas diretas e honestas para você começar sem medo.",
            faq_1_q: "O NovaX V2.4.0 é realmente 100% grátis?",
            faq_1_a: "Sim, com certeza. O NovaX V2.4.0 é totalmente gratuito com todos os recursos liberados: Monaco Luau, 99% UNC, FPS Unlocker e Script Hub.",
            faq_2_q: "Por que o antivírus acusa executores?",
            faq_2_a: "Como executores injetam código dinâmico na memória do jogo para rodar scripts Luau, os antivírus marcam qualquer injetor genericamente como 'GameHack'. Trata-se de um falso positivo comum. Basta adicionar a pasta do NovaX nas exclusões.",
            faq_3_q: "Funciona com Bloxstrap e Windows 10/11?",
            faq_3_a: "Sim! O NovaX foi projetado para funcionar perfeitamente com o Roblox padrão e Bloxstrap sem precisar configurar nada.",
            faq_4_q: "Como mudar o idioma no NovaX?",
            faq_4_a: "Dentro do NovaX, vá na aba Configurações e escolha seu idioma (Português, Inglês ou Espanhol). Toda a tela se adapta no mesmo segundo!",
            cta_title: "Pronto Para Jogar com Mais Fluidez?",
            cta_desc: "Baixe o NovaX V2.4.0 agora e entre nos seus jogos favoritos sem dor de cabeça.",
            team_tag: "DESENVOLVIMENTO",
            team_title: "Conheça Quem Cria o NovaX",
            team_desc: "Desenvolvedores e designers apaixonados por criar as melhores ferramentas para a comunidade.",
            role_founder: "Fundador & Desenvolvedor Principal",
            role_team: "Design & Interface",
            role_community: "Suporte & Testes",
            footer_copyright: "© 2026 NovaX V2. Construído com carinho para os amantes de Roblox no Brasil e no mundo."
        }
    };

    const langBtn = document.getElementById('langBtn');
    const langMenu = document.getElementById('langMenu');
    const currentLangIcon = document.getElementById('currentLangIcon');
    const currentLangText = document.getElementById('currentLangText');
    const langItems = document.querySelectorAll('.lang-item');

    let currentLang = 'en';

    function setLanguage(lang) {
        if (!translations[lang]) return;
        currentLang = lang;

        if (currentLangText) currentLangText.textContent = lang.toUpperCase();

        document.querySelectorAll('[data-i18n]').forEach(el => {
            const key = el.getAttribute('data-i18n');
            if (translations[lang][key]) {
                el.textContent = translations[lang][key];
            }
        });

        langItems.forEach(item => {
            if (item.getAttribute('data-lang') === lang) {
                item.classList.add('active');
            } else {
                item.classList.remove('active');
            }
        });
    }

    if (langBtn && langMenu) {
        langBtn.addEventListener('click', (e) => {
            e.stopPropagation();
            langMenu.classList.toggle('show');
        });

        document.addEventListener('click', () => {
            langMenu.classList.remove('show');
        });

        langItems.forEach(item => {
            item.addEventListener('click', () => {
                const lang = item.getAttribute('data-lang');
                setLanguage(lang);
                langMenu.classList.remove('show');
                showToast(`Language set to ${lang === 'pt' ? 'Português' : lang === 'es' ? 'Español' : 'English'}!`);
            });
        });
    }

    const counters = document.querySelectorAll('.counter');
    let hasAnimated = false;

    function animateCounters() {
        counters.forEach(counter => {
            const target = +counter.getAttribute('data-target');
            const duration = 1400;
            const step = target / (duration / 20);
            let count = 0;

            const timer = setInterval(() => {
                count += step;
                if (count >= target) {
                    counter.textContent = target;
                    clearInterval(timer);
                } else {
                    counter.textContent = Math.floor(count);
                }
            }, 20);
        });
    }

    const revealElements = document.querySelectorAll('.reveal');
    const revealObserver = new IntersectionObserver((entries, observer) => {
        entries.forEach(entry => {
            if (entry.isIntersecting) {
                entry.target.classList.add('active');

                if (entry.target.closest('.stats-section') && !hasAnimated) {
                    hasAnimated = true;
                    animateCounters();
                }
            }
        });
    }, { threshold: 0.05, rootMargin: '0px 0px 50px 0px' });

    revealElements.forEach(el => {
        revealObserver.observe(el);
        const rect = el.getBoundingClientRect();
        if (rect.top < window.innerHeight + 100) {
            el.classList.add('active');
        }
    });

    const faqItems = document.querySelectorAll('.faq-item');
    faqItems.forEach(item => {
        const question = item.querySelector('.faq-question');
        if (!question) return;
        question.addEventListener('click', (e) => {
            e.stopPropagation();
            const isOpen = item.classList.contains('open') || item.classList.contains('active');
            faqItems.forEach(i => {
                i.classList.remove('open');
                i.classList.remove('active');
            });
            if (!isOpen) {
                item.classList.add('open');
                item.classList.add('active');
            }
        });
    });

    const backTop = document.getElementById('backTop');
    if (backTop) {
        window.addEventListener('scroll', () => {
            if (window.scrollY > 400) {
                backTop.classList.add('show');
            } else {
                backTop.classList.remove('show');
            }
        });

        backTop.addEventListener('click', () => {
            window.scrollTo({ top: 0, behavior: 'smooth' });
        });
    }

    const mobileToggle = document.getElementById('mobileToggle');
    const navMenu = document.getElementById('navMenu');
    if (mobileToggle && navMenu) {
        mobileToggle.addEventListener('click', () => {
            navMenu.classList.toggle('open');
            const icon = mobileToggle.querySelector('i');
            if (navMenu.classList.contains('open')) {
                icon.classList.replace('fa-bars', 'fa-xmark');
            } else {
                icon.classList.replace('fa-xmark', 'fa-bars');
            }
        });

        navMenu.querySelectorAll('.nav-link').forEach(link => {
            link.addEventListener('click', () => {
                navMenu.classList.remove('open');
                mobileToggle.querySelector('i').classList.replace('fa-xmark', 'fa-bars');
            });
        });
    }

    const navLinks = document.querySelectorAll('.nav-link');
    const sections = [
        document.getElementById('home'),
        document.getElementById('features'),
        document.getElementById('scripthub'),
        document.getElementById('tools'),
        document.getElementById('docs'),
        document.getElementById('compare'),
        document.getElementById('faq'),
        document.getElementById('changelog'),
        document.getElementById('contributors')
    ].filter(Boolean);

    function updateScrollSpy() {
        const scrollY = window.pageYOffset || document.documentElement.scrollTop;
        const windowHeight = window.innerHeight;
        const documentHeight = document.documentElement.scrollHeight;
        const navThreshold = 110;

        if (scrollY + windowHeight >= documentHeight - 50) {
            navLinks.forEach(l => l.classList.remove('active'));
            const lastLink = document.querySelector('.nav-link[href="#contributors"]');
            if (lastLink) lastLink.classList.add('active');
            return;
        }

        if (scrollY < 120) {
            navLinks.forEach(l => l.classList.remove('active'));
            const homeLink = document.querySelector('.nav-link[href="#home"]');
            if (homeLink) homeLink.classList.add('active');
            return;
        }

        let currentSectionId = '';
        for (let i = sections.length - 1; i >= 0; i--) {
            const section = sections[i];
            const rect = section.getBoundingClientRect();
            if (rect.top <= navThreshold) {
                currentSectionId = section.getAttribute('id');
                break;
            }
        }

        if (!currentSectionId && sections.length > 0) {
            currentSectionId = sections[0].getAttribute('id');
        }

        navLinks.forEach(link => {
            link.classList.remove('active');
            if (link.getAttribute('href') === `#${currentSectionId}`) {
                link.classList.add('active');
            }
        });
    }

    window.addEventListener('scroll', updateScrollSpy, { passive: true });
    window.addEventListener('resize', updateScrollSpy, { passive: true });
    updateScrollSpy();

    navLinks.forEach(link => {
        link.addEventListener('click', (e) => {
            const targetId = link.getAttribute('href');
            if (targetId && targetId.startsWith('#')) {
                e.preventDefault();
                const targetElem = document.querySelector(targetId);
                if (targetElem) {
                    const headerOffset = 75;
                    const elementPosition = targetElem.getBoundingClientRect().top;
                    const offsetPosition = elementPosition + window.pageYOffset - headerOffset;

                    window.scrollTo({
                        top: offsetPosition,
                        behavior: 'smooth'
                    });

                    if (history.pushState) {
                        history.pushState(null, null, targetId);
                    } else {
                        location.hash = targetId;
                    }

                    navLinks.forEach(l => l.classList.remove('active'));
                    link.classList.add('active');
                }
            }
        });
    });

    const demoCodeArea = document.getElementById('demoCodeArea');
    const demoTabs = document.querySelectorAll('.mockup-tab');
    const btnDemoExec = document.getElementById('btnDemoExec');
    const btnDemoClear = document.getElementById('btnDemoClear');
    const btnDemoCopy = document.getElementById('btnDemoCopy');
    const demoAddTab = document.getElementById('demoAddTab');

    const tabScripts = {
        main: [
            "-- NovaX V2.4.0 — Ultra-Fast Luau Execution Engine",
            "local Players = game:GetService(\"Players\")",
            "local LocalPlayer = Players.LocalPlayer",
            "",
            "-- 99% UNC / 98% sUNC support for drawing, filesystem and hooks",
            "loadstring(game:HttpGet(\"https://raw.githubusercontent.com/EdgeIY/infiniteyield/master/source\"))()",
            "print(\"[NovaX] Executed flawlessly on \" .. LocalPlayer.Name)"
        ],
        autofarm: [
            "-- Redz Hub Blox Fruits AutoFarm",
            "getgenv().AutoFarmLevel = true",
            "getgenv().FastAttack = true",
            "getgenv().AutoSeaEvents = true",
            "",
            "loadstring(game:HttpGet(\"https://raw.githubusercontent.com/realredz/BloxFruits/main/Source.lua\"))()",
            "print(\"[NovaX] Blox Fruits AutoFarm Activated!\")"
        ],
        esp: [
            "-- Universal Box & Tracer ESP (Drawing API)",
            "local Drawing = Drawing or getgenv().Drawing",
            "local Camera = workspace.CurrentCamera",
            "",
            "print(\"[NovaX] Universal ESP drawing pipeline ready.\")",
            "loadstring(game:HttpGet(\"https://raw.githubusercontent.com/ic3w0lf22/Unnamed-ESP/master/Source.lua\"))()"
        ]
    };

    function formatCodeLine(line) {
        if (line.trim().startsWith('--')) {
            return `<span class="c-comm">${escapeHtml(line)}</span>`;
        }

        const parts = line.split(/("(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])*')/g);
        return parts.map((part, i) => {
            if (i % 2 === 1) {
                return `<span class="c-str">${escapeHtml(part)}</span>`;
            }
            let code = escapeHtml(part);
            code = code.replace(/\b(local|function|end|if|then|else|return|true|false|nil|and|or|not)\b/g, '<span class="c-kw">$1</span>');
            code = code.replace(/([a-zA-Z0-9_]+)(?=:)/g, '<span class="c-var">$1</span>');
            code = code.replace(/(:[a-zA-Z0-9_]+|\bprint\b|\bloadstring\b|\bgame:HttpGet\b|\bgetgenv\b)/g, '<span class="c-func">$1</span>');
            return code;
        }).join('');
    }

    function renderMockupCode(lines) {
        if (!demoCodeArea) return;
        let html = '';
        lines.forEach((l, idx) => {
            const formatted = formatCodeLine(l);
            html += `<div class="line"><span class="ln">${idx + 1}</span>${formatted}</div>`;
        });
        demoCodeArea.innerHTML = html;
    }

    demoTabs.forEach(tab => {
        tab.addEventListener('click', () => {
            demoTabs.forEach(t => t.classList.remove('active'));
            tab.classList.add('active');
            const key = tab.getAttribute('data-demo-tab');
            if (tabScripts[key]) {
                renderMockupCode(tabScripts[key]);
                const tabTitle = tab.innerText.trim();
                showToast(`Opened ${tabTitle}`, 'fa-file-code');
            }
        });
    });

    if (btnDemoExec) {
        btnDemoExec.addEventListener('click', () => {
            showToast("[NovaX] Script executed successfully in Roblox!", "fa-rocket");
        });
    }

    if (btnDemoClear) {
        btnDemoClear.addEventListener('click', () => {
            renderMockupCode(["-- Editor Cleared", "print(\"Hello from NovaX V2.4.0!\")"]);
            showToast("Editor workspace cleared!", "fa-broom");
        });
    }

    if (btnDemoCopy) {
        btnDemoCopy.addEventListener('click', () => {
            showToast("Code copied to clipboard!", "fa-copy");
        });
    }

    if (demoAddTab) {
        demoAddTab.addEventListener('click', () => {
            showToast("New Tab created: Script.lua", "fa-plus");
        });
    }

    const demoVaultButtons = document.querySelectorAll('.script-run-demo');
    const vaultScripts = [
        [
            "-- Infinite Yield FE Admin",
            "loadstring(game:HttpGet('https://raw.githubusercontent.com/EdgeIY/infiniteyield/master/source'))()",
            "print('[NovaX] Infinite Yield FE Loaded Successfully!')"
        ],
        [
            "-- Redz Hub Blox Fruits",
            "loadstring(game:HttpGet('https://raw.githubusercontent.com/realredz/BloxFruits/main/Source.lua'))()",
            "print('[NovaX] Blox Fruits AutoFarm Enabled!')"
        ],
        [
            "-- Rivals Sheeshable Hub",
            "loadstring(game:HttpGet('https://raw.githubusercontent.com/Sheeshable/Rivals/main/hub.lua'))()",
            "print('[NovaX] Rivals Aimbot & ESP Attached!')"
        ],
        [
            "-- Fisch Speed Hub X",
            "loadstring(game:HttpGet('https://raw.githubusercontent.com/AhmadV99/SpeedHubX/main/Fisch.lua'))()",
            "print('[NovaX] Fisch Auto-Catching Active!')"
        ],
        [
            "-- Dex Explorer V4",
            "loadstring(game:HttpGet('https://raw.githubusercontent.com/infyiff/backup/main/dex.lua'))()",
            "print('[NovaX] Dex V4 Explorer Opened!')"
        ],
        [
            "-- Blade Ball Auto-Parry Hub",
            "loadstring(game:HttpGet('https://raw.githubusercontent.com/FFJ1/Roblox-Exploits/main/BladeBall.lua'))()",
            "print('[NovaX] Blade Ball Curve Parry Active!')"
        ]
    ];

    demoVaultButtons.forEach(btn => {
        btn.addEventListener('click', () => {
            const id = parseInt(btn.getAttribute('data-script-id'), 10);
            if (vaultScripts[id]) {
                renderMockupCode(vaultScripts[id]);
                showToast("Script loaded into NovaX preview!", "fa-bolt");

                const preview = document.getElementById('windowPreview');
                if (preview) {
                    preview.scrollIntoView({ behavior: 'smooth', block: 'center' });
                }
            }
        });
    });

    const toolLuauInput = document.getElementById('toolLuauInput');
    const btnBeautifyLuau = document.getElementById('btnBeautifyLuau');
    const btnMinifyLuau = document.getElementById('btnMinifyLuau');
    const btnClearLuau = document.getElementById('btnClearLuau');
    const btnCopyLuauFormatted = document.getElementById('btnCopyLuauFormatted');
    const toolLuauStatus = document.getElementById('toolLuauStatus');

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

    if (btnBeautifyLuau && toolLuauInput) {
        btnBeautifyLuau.addEventListener('click', () => {
            const raw = toolLuauInput.value;
            if (!raw.trim()) {
                showToast("Please paste some Luau code first!", "fa-triangle-exclamation");
                return;
            }
            const formatted = beautifyLuau(raw);
            toolLuauInput.value = formatted;
            if (toolLuauStatus) toolLuauStatus.innerHTML = `<i class="fa-solid fa-circle-check text-emerald"></i> Beautified ${formatted.split('\n').length} lines with clean 4-space indentation!`;
            showToast("Luau code beautified successfully!", "fa-wand-magic-sparkles");
        });
    }

    if (btnMinifyLuau && toolLuauInput) {
        btnMinifyLuau.addEventListener('click', () => {
            const raw = toolLuauInput.value;
            if (!raw.trim()) {
                showToast("Please paste some Luau code first!", "fa-triangle-exclamation");
                return;
            }
            const minified = minifyLuau(raw);
            toolLuauInput.value = minified;
            if (toolLuauStatus) toolLuauStatus.innerHTML = `<i class="fa-solid fa-compress text-cyan"></i> Compressed into single line (${minified.length} chars)`;
            showToast("Luau script minified successfully!", "fa-compress");
        });
    }

    if (btnClearLuau && toolLuauInput) {
        btnClearLuau.addEventListener('click', () => {
            toolLuauInput.value = "";
            if (toolLuauStatus) toolLuauStatus.innerHTML = '<i class="fa-solid fa-circle-check text-emerald"></i> Ready to format';
            showToast("Cleared tools input!", "fa-trash-can");
        });
    }

    if (btnCopyLuauFormatted && toolLuauInput) {
        btnCopyLuauFormatted.addEventListener('click', () => {
            if (!toolLuauInput.value.trim()) {
                showToast("Nothing to copy!", "fa-triangle-exclamation");
                return;
            }
            navigator.clipboard.writeText(toolLuauInput.value);
            showToast("Formatted Luau copied to clipboard!", "fa-copy");
        });
    }

    const toolLoadstringUrl = document.getElementById('toolLoadstringUrl');
    const toolLoadstringOutput = document.getElementById('toolLoadstringOutput');
    const btnGenerateLoadstring = document.getElementById('btnGenerateLoadstring');
    const btnCopyLoadstring = document.getElementById('btnCopyLoadstring');
    const btnOpenLoadstringNovax = document.getElementById('btnOpenLoadstringNovax');

    function updateLoadstring() {
        if (!toolLoadstringUrl || !toolLoadstringOutput) return;
        const url = toolLoadstringUrl.value.trim() || "https://raw.githubusercontent.com/user/repo/main/script.lua";
        const mode = document.querySelector('input[name="lsMode"]:checked')?.value || 'httpget';

        let res = "";
        if (mode === 'pcall') {
            res = `pcall(function() loadstring(game:HttpGet("${url}"))() end)`;
        } else {
            res = `loadstring(game:HttpGet("${url}"))()`;
        }

        toolLoadstringOutput.textContent = res;

        if (btnOpenLoadstringNovax) {
            btnOpenLoadstringNovax.href = `novax://execute?code=${encodeURIComponent(res)}`;
        }
    }

    if (btnGenerateLoadstring) {
        btnGenerateLoadstring.addEventListener('click', () => {
            updateLoadstring();
            showToast("Loadstring generated!", "fa-bolt");
        });
    }

    if (toolLoadstringUrl) {
        toolLoadstringUrl.addEventListener('input', updateLoadstring);
    }

    document.querySelectorAll('input[name="lsMode"]').forEach(r => {
        r.addEventListener('change', updateLoadstring);
    });

    if (btnCopyLoadstring && toolLoadstringOutput) {
        btnCopyLoadstring.addEventListener('click', () => {
            navigator.clipboard.writeText(toolLoadstringOutput.textContent);
            showToast("Loadstring copied to clipboard!", "fa-copy");
        });
    }

    updateLoadstring();

    function escapeHtml(text) {
        return text
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#039;");
    }

    function setupAntiBypassHandshake() {
        function generateHandshakeHash(timestamp, salt) {
            let str = timestamp + "_novax_" + salt + "_secure_v21";
            let hash = 0;
            for (let i = 0; i < str.length; i++) {
                hash = ((hash << 5) - hash) + str.charCodeAt(i);
                hash |= 0;
            }
            return Math.abs(hash).toString(36);
        }

        const downloadBtns = document.querySelectorAll('a[href*="linkvertise.com"], a[href*="download.html"]');
        downloadBtns.forEach(btn => {
            btn.addEventListener('click', () => {
                const now = Date.now();
                const hash = generateHandshakeHash(now, "lv");
                sessionStorage.setItem("novax_handshake_ts", now.toString());
                sessionStorage.setItem("novax_handshake_hash", hash);
            });
        });
    }
    setupAntiBypassHandshake();
});

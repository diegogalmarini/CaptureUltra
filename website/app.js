// ============================================================
// CaptureUltra website config (captureultra.com)
// - Web3Forms key & Stripe tip link are active below.
// - GA4 property "captureultra.com" (account CaptureUltra) is active below.
// ============================================================
const SITE_CONFIG = {
  VERSION: "1.1.3",
  GITHUB_REPO: "diegogalmarini/CaptureUltra",
  DOWNLOAD_EXE_URL: "https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v1.1.3.exe",
  DOWNLOAD_ZIP_URL: "https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v1.1.3-Windows-x64.zip",
  DOWNLOAD_MAC_URL: "https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v1.1.3-macOS-Universal.zip",
  DOWNLOAD_LINUX_DEB_URL: "https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v1.1.3-Linux-x64.deb",
  DOWNLOAD_LINUX_TAR_URL: "https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v1.1.3-Linux-x64.tar.gz",
  RELEASES_URL: "https://github.com/diegogalmarini/CaptureUltra/releases",
  SHA256_URL: "https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/SHA256SUMS.txt",
  CONTACT_EMAIL: "info@captureultra.com",
  WEB3FORMS_ACCESS_KEY: "c529810a-5bdf-49b1-8f4f-929cba9e440d",
  STRIPE_SUPPORT_URL: "https://buy.stripe.com/00weVffhHaHC5IU50J3Je00",
  GA4_MEASUREMENT_ID: "G-RDVX1P9TNQ"
};

const CHANGELOG_ENTRIES = [
  {
    version: "v1.1.3",
    date: "2026-12-08",
    en: [
      "macOS fix: flipped all 12 vector toolbar and action icons right-side up (Select, Pencil, Arrow, Text T, Undo, Copy, Save) matching AppKit flipped NSButton coordinates.",
      "Added pixel-orientation regression self-test for macOS icons."
    ],
    es: [
      "Corrección en macOS: enderezados los 12 iconos vectoriales de herramientas y acciones (Seleccionar, Lápiz, Flecha, Texto T, Deshacer, Copiar y Guardar).",
      "Añadida verificación automática por píxeles en las pruebas de macOS."
    ]
  },
  {
    version: "v1.1.2",
    date: "2026-12-08",
    en: [
      "Versioned download filenames across Windows, macOS, and Linux (CaptureUltra-v1.1.2-*).",
      "Visible app version inside the tray/menu bar, on captureultra.com, and in the download modal.",
      "Built-in release notes viewer here and automatic changelog publishing on GitHub Releases."
    ],
    es: [
      "Archivos de descarga con número de versión en Windows, macOS y Linux (CaptureUltra-v1.1.2-*).",
      "Versión visible dentro de la app (bandeja de Windows y barra superior de macOS), en captureultra.com y en el aviso de descarga.",
      "Historial de cambios visible desde la web y publicado automáticamente en cada release de GitHub."
    ]
  },
  {
    version: "v1.1.1",
    date: "2026-12-08",
    en: [
      "macOS fix: bright frosted Liquid Glass floating bars (.popover + .aqua + warm frost backdrop) so bottom orange icons stay sharp.",
      "macOS fix: corrected top-down vertical toolbar order (Select at top, Undo at bottom) and light-mode OCR window.",
      "Documented one-line Terminal launch helper (xattr -cr) in LEEME-macOS.txt."
    ],
    es: [
      "Corrección en macOS: barras flotantes con fondo Liquid Glass claro real para ver nítidos los iconos naranjas inferiores.",
      "Corrección en macOS: orden vertical correcto de la barra derecha (Seleccionar arriba, Deshacer abajo) y ventana OCR clara.",
      "Comando rápido de apertura (xattr -cr) añadido a LEEME-macOS.txt."
    ]
  },
  {
    version: "v1.1.0",
    date: "2026-12-07",
    en: [
      "Native multi-platform launch for Windows 10/11 (241 KB C#), macOS 12+ Universal (Swift + Apple Vision OCR), and Linux x64 X11/Wayland (GTK3 + Tesseract)."
    ],
    es: [
      "Lanzamiento nativo para los tres sistemas: Windows 10/11 (241 KB C#), macOS 12+ Universal (Swift + Apple Vision OCR) y Linux x64 X11/Wayland (GTK3 + Tesseract)."
    ]
  },
  {
    version: "v1.0.3",
    date: "2026-12-07",
    en: [
      "Unified OCR, Copy, and Save action icons in crisp CaptureUltra orange over Liquid Glass."
    ],
    es: [
      "Iconos principales de acción (OCR, Copiar y Guardar) unificados en naranja CaptureUltra sobre Liquid Glass."
    ]
  },
  {
    version: "v1.0.2",
    date: "2026-12-07",
    en: [
      "Select/Move tool (V) to drag, resize, edit text on double-click, or delete any drawn annotation.",
      "Right-click OCR sub-region mode (Shift+O), 2x local OCR upscaling, and HiDPI copy-selection transcription window."
    ],
    es: [
      "Herramienta Mover/Seleccionar (V) para mover, redimensionar, editar texto con doble clic o borrar dibujos.",
      "Subzona OCR con clic derecho (Shift+O), escalado 2x en OCR local y ventana HiDPI con botón dinámico Copiar selección."
    ]
  },
  {
    version: "v1.0.0",
    date: "2026-12-07",
    en: [
      "First native Windows release (241 KB C#): global PrintScreen shortcut, Gaussian & pixelate privacy blur, offline Windows OCR, and live scroll-wheel stroke sizing."
    ],
    es: [
      "Primera versión nativa para Windows (241 KB C#): atajo global Imp Pant, difuminado gaussiano y pixelado en local, OCR offline y rueda de ratón para grosor en vivo."
    ]
  }
];

const FEATURE_TABS = {
  en: [
    {
      title: "Zero bloat, instant cold start",
      body: "Compiled directly against native OS APIs on each platform. No Electron runtime, no embedded browser, and no background updater consuming memory.",
      b1: "Single 241 KB Windows binary (~15x smaller than typical screenshot suites)",
      b2: "Global PrintScreen / Cmd+Shift+6 hotkey + double-click for full screen",
      b3: "Multi-monitor HiDPI crisp scaling built in",
      metric: "241 KB Win · 1.58 MB Mac · 157 KB Linux",
      metricCap: "Native cold start with zero external runtime dependencies.",
      shortcuts: ["Imp Pant", "Ctrl+Shift+4", "Cmd+Shift+6"]
    },
    {
      title: "Offline OCR with sub-region selection",
      body: "Press O over any capture (or right-click the OCR icon for a sub-region) to extract editable text locally using your OS OCR engine.",
      b1: "100% local via Windows.Media.Ocr, Apple Vision, or Tesseract",
      b2: "Auto-detects installed languages and copies text straight to clipboard",
      b3: "Copy only highlighted text (Copy selection) or save as .txt",
      metric: "0 ms cloud · 2x local upscaling",
      metricCap: "All text recognition executes locally on CPU/GPU without network calls.",
      shortcuts: ["O", "Shift+O", "Right-click OCR"]
    },
    {
      title: "Redact private data before you share",
      body: "Hide tokens, client emails, and passwords in one drag with multi-pass Gaussian blur or clean block pixelation.",
      b1: "Smooth Gaussian blur and crisp block pixelation rendered locally",
      b2: "Right-click the Blur button anytime to switch between Gauss and Pixel",
      b3: "Scroll the mouse wheel to resize blur strength dynamically (8 to 36 px)",
      metric: "Gaussian blur + Pixelate",
      metricCap: "Rendered permanently into the exported PNG so nothing leaks underneath.",
      shortcuts: ["B", "Wheel: 8-36 px", "Right-click Blur"]
    },
    {
      title: "Movable annotations & Liquid Glass bars",
      body: "Minimal floating L-bars stay outside your capture frame while letting you draw, move, resize, edit text inline, and export in seconds.",
      b1: "Select/Move (V) drags, resizes, edits text on double-click, or deletes shapes",
      b2: "Pencil (P), Line (L), Arrow (A, Shift 45°), Rect (R), Text (T), Undo",
      b3: "Roll mouse wheel to preview exact stroke circle before copying PNG",
      metric: "2-24 px live wheel sizing",
      metricCap: "Instant clipboard copy or PNG save with non-intrusive floating controls.",
      shortcuts: ["V", "P / L / A / R / T", "Ctrl+C", "Ctrl+S"]
    }
  ],
  es: [
    {
      title: "Cero peso extra, arranque al instante",
      body: "Compilada directo contra las API nativas de cada sistema. Sin Electron, sin navegador oculto ni procesos consumiendo memoria.",
      b1: "Un solo ejecutable de 241 KB en Windows (~15x más ligero que apps comunes)",
      b2: "Atajo global Imp Pant / Cmd+Shift+6 y doble clic para pantalla completa",
      b3: "Soporte multi-monitor y escalado HiDPI nítido",
      metric: "241 KB Win · 1.58 MB Mac · 157 KB Linux",
      metricCap: "Arranque en frío nativo sin dependencias pesadas en los tres sistemas.",
      shortcuts: ["Imp Pant", "Ctrl+Shift+4", "Cmd+Shift+6"]
    },
    {
      title: "OCR local sin conexión y por subzona",
      body: "Pulsa O sobre tu captura (o clic derecho en OCR para marcar solo una parte) para extraer texto editable con el motor OCR de tu sistema.",
      b1: "100% local con Windows.Media.Ocr, Apple Vision o Tesseract",
      b2: "Detecta idiomas instalados y copia directo al portapapeles",
      b3: "Permite copiar solo la selección marcada o guardar el resultado en .txt",
      metric: "0 ms nube · escalado 2x local",
      metricCap: "Todo el reconocimiento ocurre en tu ordenador sin enviar nada a servidores.",
      shortcuts: ["O", "Shift+O", "Clic derecho OCR"]
    },
    {
      title: "Oculta datos privados antes de compartir",
      body: "Tapa tokens, correos o contraseñas de un solo trazo usando difuminado gaussiano multipasada o pixelado por bloques.",
      b1: "Difuminado gaussiano suave y pixelado limpio renderizados en local",
      b2: "Clic derecho en la herramienta para alternar Gaussiano / Pixelado",
      b3: "Ajusta la intensidad al vuelo con la rueda del ratón (8 a 36 px)",
      metric: "Gaussiano + Pixelado",
      metricCap: "Aplicado de forma permanente al PNG final sin capas ocultas.",
      shortcuts: ["B", "Rueda: 8-36 px", "Clic derecho B"]
    },
    {
      title: "Anotaciones móviles y barras Liquid Glass",
      body: "Barras flotantes minimalistas que quedan fuera del recorte y permiten dibujar, mover, redimensionar, editar texto y exportar en segundos.",
      b1: "Mover/Seleccionar (V) arrastra, redimensiona, edita con doble clic o borra",
      b2: "Lápiz (P), Línea (L), Flecha (A, Shift 45°), Rectángulo (R), Texto (T), Deshacer",
      b3: "Gira la rueda para ver el grosor exacto en el cursor antes de copiar",
      metric: "Grosor 2-24 px con rueda",
      metricCap: "Copia instantánea PNG al portapapeles o guardado rápido en disco.",
      shortcuts: ["V", "P / L / A / R / T", "Ctrl+C", "Ctrl+S"]
    }
  ]
};

const I18N = {
  en: {
    page_title: "CaptureUltra — Free Local Screenshot, Blur & Offline OCR for Windows, macOS & Linux",
    skip_link: "Skip to content",
    nav_features: "Features",
    nav_compare: "Compare",
    nav_suggest: "Suggestions",
    nav_faq: "FAQ",
    nav_support: "Support",
    nav_download: "Download",
    hero_title: "I couldn't find the perfect screenshot tool, so I built it.",
    hero_lead:
      "Capture any screen area, blur private data, move annotations, or extract text locally with offline OCR across Windows, macOS, and Linux.",
    hero_pill_meta: "Windows 10/11 · 241 KB native + Installer ZIP",
    btn_download_win: "Download for Windows",
    link_github: "Source on GitHub",
    toggle_light: "Light",
    toggle_dark: "Dark",
    feat_h: "Everything you use on PrintScreen, under a quarter of a megabyte.",
    feat_sub: "Four focused workflows engineered natively per platform so the overlay opens the instant you press the shortcut.",
    tab0_name: "241 KB Native Speed",
    tab1_name: "Offline Local OCR",
    tab2_name: "Privacy Blur",
    tab3_name: "Liquid Glass & Wheel",
    spec_kicker: "Active workflow",
    cmp_h: "Built for clarity, how CaptureUltra compares.",
    cmp_metric: "Feature",
    cmp_col_cloud: "Cloud or ad-supported apps",
    cmp_col_heavy: "Heavy suites (80 to 200 MB)",
    cmp_col_os: "Basic OS snipping",
    cmp_size: "App footprint",
    cmp_cloud: "100% Local (zero cloud or ads)",
    cmp_ocr: "Built-in offline OCR",
    cmp_blur: "Quick privacy blur / pixelate",
    cmp_oss: "Open Source (MIT)",
    cmp_cu_size: "241 KB",
    cmp_cloud_size: "3 to 15 MB",
    cmp_heavy_size: "80 to 200 MB",
    cmp_sn_size: "System app",
    yes: "Yes",
    no: "No",
    sug_h: "Built in the open, tell me what to ship next.",
    story_title: "Why I created CaptureUltra",
    story_meta: "MIT License, zero ads, 100% local",
    story_body:
      "I wanted a screenshot app that opens the instant you hit PrintScreen, blurs secrets cleanly, copies text offline via OCR, and never uploads anything to the cloud. Nothing combined all of that without bloat or ads, so I built it from scratch.",
    roadmap_label: "On the roadmap next",
    rm_3: "Numbered steps (1-2-3)",
    rm_4: "Delayed timer capture",
    rm_signed: "Signed installers (macOS & Windows)",
    sug_form_title: "Send a suggestion",
    sug_form_sub: "Takes 10 seconds. Sent straight to CaptureUltra inbox.",
    sug_type_label: "Topic",
    sug_t_idea: "New feature idea",
    sug_t_bug: "Report a bug",
    sug_t_platform: "macOS / Linux request",
    sug_t_other: "Other",
    sug_email_label: "Your email (optional)",
    sug_email_ph: "Only if you want a reply",
    sug_msg_label: "Your suggestion",
    sug_msg_ph: "Example: I would love numbered step stamps (1, 2, 3) or a 3-second timer...",
    sug_submit: "Send suggestion",
    sug_sending: "Sending...",
    sug_direct: "Or email info@captureultra.com",
    sug_empty: "Please write your suggestion first.",
    sug_ok: "Thanks. Your suggestion has been sent to the CaptureUltra inbox.",
    sug_ok_mail: "Opening your email app addressed to info@captureultra.com.",
    sug_err: "Could not send right now. Please email info@captureultra.com directly.",
    support_heading: "Keep CaptureUltra free and independent",
    support_body:
      "No ads, no tracking inside the app, and no subscriptions. If CaptureUltra saves you time every day, you can buy the creator a coffee with Stripe.",
    support_btn_ready: "Support the creator",
    support_btn_soon: "Stripe link coming soon",
    support_note_ready: "One-time Stripe tip (card, Apple Pay, Google Pay)",
    support_note_soon: "One-time tip via Stripe",
    faq_h: "Quick answers and security transparency.",
    q1_t: "What is the lightest local screenshot tool with offline OCR for Windows?",
    q1_b:
      "CaptureUltra is a free, open-source native app for Windows (a single 241 KB executable), macOS and Linux, with offline local OCR, Gaussian privacy blur, movable annotations and a global capture shortcut without cloud uploads.",
    q2_t: "Does CaptureUltra upload my screenshots or use telemetry?",
    q2_b:
      "Never. Everything in the desktop app runs strictly offline on your computer: clipboard PNG copies, saved files, blurring, and local OCR across Windows, macOS, and Linux. Only this website uses basic privacy-friendly page analytics.",
    q3_t: "Why might Windows SmartScreen ask once on first run?",
    q3_b:
      "SmartScreen prompts on any new unsigned open-source EXE until download reputation builds. You can verify SHA256SUMS.txt on GitHub or compile it yourself in 3 seconds with native-csharp/build.ps1.",
    q4_t: "Does CaptureUltra work on macOS and Linux?",
    q4_b:
      "Yes. Native free open-source builds are available for Windows 10/11 (C#), macOS 12+ Universal Intel and Apple Silicon (Swift + Apple Vision OCR), and Linux X11/Wayland (.deb / .tar.gz + Tesseract OCR).",
    footer_by: "Built by",
    footer_rest: "MIT License · captureultra.com",
    modal_title: "Downloading CaptureUltra for Windows",
    modal_intro: "Your download should start now. Additional packages and checksums:",
    modal_s1: "Unzip the folder and double-click Instalar-CaptureUltra.cmd (adds Start Menu + auto-start), or run CaptureUltra.exe directly.",
    modal_s2: "If Windows SmartScreen appears on an early unsigned build, click 'More info' -> 'Run anyway', or verify SHA256SUMS.txt on GitHub.",
    modal_s3: "Press PrintScreen anytime. Drag an area, draw or blur, press O for OCR or Ctrl+C to copy.",
    modal_exe: "Standalone portable .exe",
    modal_releases: "All releases",
    modal_sha: "Check SHA-256",
    modal_close: "Close",
    link_changelog: "What's new",
    cl_title: "Release notes",
    cl_sub: "What changed in each version across Windows, macOS, and Linux:",
    cl_github_all: "View all on GitHub"
  },
  es: {
    page_title: "CaptureUltra — Capturas locales, difuminado y OCR offline para Windows, macOS y Linux",
    skip_link: "Saltar al contenido",
    nav_features: "Funciones",
    nav_compare: "Comparativa",
    nav_suggest: "Sugerencias",
    nav_faq: "Preguntas",
    nav_support: "Apoyar",
    nav_download: "Descargar",
    hero_title: "No encontraba el capturador perfecto, así que lo creé.",
    hero_lead:
      "Captura cualquier zona, difumina datos privados, mueve anotaciones o extrae texto en local con OCR sin conexión en Windows, macOS y Linux.",
    hero_pill_meta: "Windows 10/11 · 241 KB nativo + ZIP instalador",
    btn_download_win: "Descargar para Windows",
    link_github: "Código en GitHub",
    toggle_light: "Claro",
    toggle_dark: "Oscuro",
    feat_h: "Todo lo que usas al pulsar Imp Pant, en menos de un cuarto de megabyte.",
    feat_sub: "Cuatro flujos nativos pensados para abrir al instante en cuanto pulsas el atajo en Windows, macOS o Linux.",
    tab0_name: "241 KB nativos",
    tab1_name: "OCR local offline",
    tab2_name: "Difuminado privado",
    tab3_name: "Liquid Glass y rueda",
    spec_kicker: "Flujo activo",
    cmp_h: "Pensado para ser ligero, cómo compara CaptureUltra.",
    cmp_metric: "Característica",
    cmp_col_cloud: "Apps en la nube o con anuncios",
    cmp_col_heavy: "Suites pesadas (80 a 200 MB)",
    cmp_col_os: "Recortes básicos del sistema",
    cmp_size: "Tamaño de la app",
    cmp_cloud: "100% local (sin nube ni anuncios)",
    cmp_ocr: "OCR local sin internet",
    cmp_blur: "Difuminado / pixelado rápido",
    cmp_oss: "Código abierto (MIT)",
    cmp_cu_size: "241 KB",
    cmp_cloud_size: "3 a 15 MB",
    cmp_heavy_size: "80 a 200 MB",
    cmp_sn_size: "App del sistema",
    yes: "Sí",
    no: "No",
    sug_h: "Construido en abierto, dime qué añadimos después.",
    story_title: "Por qué creé CaptureUltra",
    story_meta: "Licencia MIT, cero anuncios, 100% local",
    story_body:
      "Buscaba un capturador que abriese al instante al pulsar Imp Pant, difuminase secretos con un trazo, copiase texto offline con OCR y no subiese nada a internet. Como nada reunía todo eso sin peso ni anuncios, decidí crearlo desde cero.",
    roadmap_label: "Próximo en la hoja de ruta",
    rm_3: "Pasos numerados (1-2-3)",
    rm_4: "Captura con temporizador",
    rm_signed: "Instaladores firmados (macOS y Windows)",
    sug_form_title: "Enviar sugerencia",
    sug_form_sub: "Lleva 10 segundos. Llega directo al buzón de CaptureUltra.",
    sug_type_label: "Tema",
    sug_t_idea: "Nueva idea o mejora",
    sug_t_bug: "Reportar un fallo",
    sug_t_platform: "Petición macOS / Linux",
    sug_t_other: "Otro",
    sug_email_label: "Tu email (opcional)",
    sug_email_ph: "Solo si quieres que te responda",
    sug_msg_label: "Tu sugerencia",
    sug_msg_ph: "Ejemplo: Me vendría genial añadir sellos numerados (1, 2, 3) o temporizador de 3 s...",
    sug_submit: "Enviar sugerencia",
    sug_sending: "Enviando...",
    sug_direct: "O escribe a info@captureultra.com",
    sug_empty: "Escribe primero tu sugerencia.",
    sug_ok: "Gracias. Tu sugerencia ya llegó al buzón de CaptureUltra.",
    sug_ok_mail: "Abriendo tu correo dirigido a info@captureultra.com.",
    sug_err: "No se pudo enviar ahora mismo. Escribe directo a info@captureultra.com.",
    support_heading: "Ayuda a mantener CaptureUltra gratis e independiente",
    support_body:
      "Sin anuncios, sin rastreo dentro de la app ni suscripciones. Si CaptureUltra te ahorra tiempo cada día, puedes invitar a un café al creador por Stripe.",
    support_btn_ready: "Apoyar al creador",
    support_btn_soon: "Enlace de Stripe pronto",
    support_note_ready: "Aporte único con Stripe (tarjeta, Apple Pay, Google Pay)",
    support_note_soon: "Aporte único vía Stripe",
    faq_h: "Respuestas rápidas y transparencia total.",
    q1_t: "¿Cuál es el capturador local más ligero con OCR offline para Windows?",
    q1_b:
      "CaptureUltra es una app nativa, gratuita y de código abierto para Windows (un único ejecutable de 241 KB), macOS y Linux, con OCR local, difuminado gaussiano, anotaciones que se pueden mover y atajo global, sin subir capturas a la nube.",
    q2_t: "¿Sube mis capturas o envía telemetría desde la app?",
    q2_b:
      "Nunca. Toda la aplicación funciona estrictamente en tu ordenador en Windows, macOS y Linux: copia PNG, guardado, difuminado y OCR local. Solo esta web usa analítica básica anónima de visitas.",
    q3_t: "¿Por qué Windows SmartScreen puede avisar la primera vez?",
    q3_b:
      "Al ser software libre nuevo sin firma comercial anual, SmartScreen pide confirmación hasta ganar reputación. Puedes comprobar SHA256SUMS.txt en GitHub o compilarlo en 3 segundos con native-csharp/build.ps1.",
    q4_t: "¿Funciona también en macOS y Linux?",
    q4_b:
      "Sí. Tienes versiones nativas, ligeras y de código abierto (MIT) para Windows 10/11 (C#), macOS 12+ Universal para Intel y Apple Silicon (Swift + Apple Vision OCR) y Linux X11/Wayland (.deb / .tar.gz + Tesseract OCR).",
    footer_by: "Creado por",
    footer_rest: "Licencia MIT · captureultra.com",
    modal_title: "Descargando CaptureUltra para Windows",
    modal_intro: "La descarga del ZIP comenzará ahora. También puedes bajar otro paquete o comprobar el SHA-256:",
    modal_s1: "Descomprime el ZIP y haz doble clic en Instalar-CaptureUltra.cmd (Menú Inicio + arranque automático), o ejecuta CaptureUltra.exe directo.",
    modal_s2: "Si sale aviso de SmartScreen en la versión sin firma comercial, pulsa 'Más información' -> 'Ejecutar de todas formas' o revisa SHA256SUMS.txt.",
    modal_s3: "Pulsa Imp Pant en cualquier pantalla. Arrastra, dibuja o difumina, y pulsa O (OCR) o Ctrl+C (copiar).",
    modal_exe: "Descargar .exe portable",
    modal_releases: "Ver releases",
    modal_sha: "Ver SHA-256",
    modal_close: "Cerrar",
    link_changelog: "Novedades",
    cl_title: "Historial de versiones",
    cl_sub: "Qué mejora en cada versión de Windows, macOS y Linux:",
    cl_github_all: "Ver todo en GitHub"
  }
};

let activeFeatureTab = 0;

function initGA4() {
  const id = (SITE_CONFIG.GA4_MEASUREMENT_ID || "").trim();
  if (!id || window.__cuGaLoaded) return;
  window.__cuGaLoaded = true;
  window.dataLayer = window.dataLayer || [];
  window.gtag = function () { window.dataLayer.push(arguments); };
  window.gtag("js", new Date());
  window.gtag("config", id, { anonymize_ip: true });
  const script = document.createElement("script");
  script.async = true;
  script.src = "https://www.googletagmanager.com/gtag/js?id=" + encodeURIComponent(id);
  document.head.appendChild(script);
}

function trackEvent(eventName, params) {
  if (typeof window.gtag === "function") {
    window.gtag("event", eventName, params || {});
  }
}

function currentLang() {
  const saved = localStorage.getItem("captureultra_lang");
  if (saved === "es" || saved === "en") return saved;
  return (navigator.language || "en").toLowerCase().startsWith("es") ? "es" : "en";
}

function renderFeatureTab(lang, idx) {
  const list = FEATURE_TABS[lang] || FEATURE_TABS.en;
  const item = list[idx] || list[0];
  activeFeatureTab = idx;
  document.querySelectorAll(".tab-btn").forEach(function (btn) {
    const isThis = Number(btn.getAttribute("data-tab")) === idx;
    btn.classList.toggle("is-active", isThis);
    btn.setAttribute("aria-selected", isThis ? "true" : "false");
  });
  const setTxt = function (id, val) {
    const el = document.getElementById(id);
    if (el) el.textContent = val;
  };
  setTxt("tab-title", item.title);
  setTxt("tab-body", item.body);
  setTxt("tab-b1", item.b1);
  setTxt("tab-b2", item.b2);
  setTxt("tab-b3", item.b3);
  setTxt("tab-metric", item.metric);
  setTxt("tab-metric-cap", item.metricCap);

  const kbdRow = document.getElementById("tab-shortcut");
  if (kbdRow) {
    kbdRow.innerHTML = "";
    const keys = Array.isArray(item.shortcuts) ? item.shortcuts : [item.shortcut || ""];
    keys.filter(Boolean).forEach(function (label) {
      const kbd = document.createElement("kbd");
      kbd.textContent = label;
      kbdRow.appendChild(kbd);
    });
  }
}

function applyLang(lang) {
  const dict = I18N[lang] || I18N.en;
  document.documentElement.lang = lang;
  document.title = dict.page_title;
  document.querySelectorAll("[data-i18n]").forEach(function (el) {
    const key = el.getAttribute("data-i18n");
    if (dict[key]) el.textContent = dict[key];
  });
  document.querySelectorAll("[data-i18n-placeholder]").forEach(function (el) {
    const key = el.getAttribute("data-i18n-placeholder");
    if (dict[key]) el.setAttribute("placeholder", dict[key]);
  });
  const toggleBtn = document.getElementById("lang-toggle");
  if (toggleBtn) {
    toggleBtn.textContent = lang === "es" ? "EN / ES" : "ES / EN";
  }
  renderFeatureTab(lang, activeFeatureTab);
  configureSupportLinks(dict);
  renderChangelogList(lang);
}

function applyVersionLabels(ver) {
  const clean = String(ver || SITE_CONFIG.VERSION || "1.1.3").replace(/^v/i, "");
  SITE_CONFIG.VERSION = clean;
  document.querySelectorAll("[data-version-label]").forEach(function (el) {
    el.textContent = "v" + clean;
  });
}

function renderChangelogList(lang) {
  const listEl = document.getElementById("changelog-list");
  if (!listEl) return;
  const active = lang === "es" ? "es" : "en";
  listEl.innerHTML = "";
  CHANGELOG_ENTRIES.forEach(function (entry) {
    const card = document.createElement("div");
    card.className = "changelog-entry";
    const row = document.createElement("div");
    row.className = "changelog-ver-row";
    const verEl = document.createElement("span");
    verEl.className = "changelog-ver";
    verEl.textContent = entry.version;
    const dateEl = document.createElement("span");
    dateEl.className = "changelog-date";
    dateEl.textContent = entry.date;
    row.appendChild(verEl);
    row.appendChild(dateEl);
    const ul = document.createElement("ul");
    ul.className = "changelog-items";
    (entry[active] || entry.en).forEach(function (line) {
      const li = document.createElement("li");
      li.textContent = line;
      ul.appendChild(li);
    });
    card.appendChild(row);
    card.appendChild(ul);
    listEl.appendChild(card);
  });
}

function openChangelogModal() {
  renderChangelogList(currentLang());
  const modal = document.getElementById("changelog-modal");
  if (modal) modal.classList.add("is-open");
  trackEvent("open_changelog", { version: SITE_CONFIG.VERSION });
}

function closeChangelogModal() {
  const modal = document.getElementById("changelog-modal");
  if (modal) modal.classList.remove("is-open");
}

function configureSupportLinks(dict) {
  const hasStripe = typeof SITE_CONFIG.STRIPE_SUPPORT_URL === "string" && SITE_CONFIG.STRIPE_SUPPORT_URL.trim().length > 0;
  const noteEl = document.getElementById("support-note");
  document.querySelectorAll("[data-support-btn]").forEach(function (btn) {
    const isShort = btn.hasAttribute("data-support-short") || btn.id === "nav-support-btn";
    if (hasStripe) {
      btn.setAttribute("href", SITE_CONFIG.STRIPE_SUPPORT_URL);
      btn.setAttribute("target", "_blank");
      btn.setAttribute("rel", "noopener");
      btn.textContent = isShort ? dict.nav_support : dict.support_btn_ready;
    } else {
      btn.setAttribute("href", "#support");
      btn.removeAttribute("target");
      btn.textContent = isShort ? dict.nav_support : dict.support_btn_soon;
    }
  });
  if (noteEl) {
    noteEl.textContent = hasStripe ? dict.support_note_ready : dict.support_note_soon;
  }
}

function setPreviewTheme(theme) {
  const img = document.getElementById("preview-img");
  const btnLight = document.getElementById("btn-light");
  const btnDark = document.getElementById("btn-dark");
  if (!img || !btnLight || !btnDark) return;
  if (theme === "dark") {
    img.src = "assets/preview-dark.png?v=8";
    btnDark.classList.add("is-active");
    btnLight.classList.remove("is-active");
  } else {
    img.src = "assets/preview-light.png?v=8";
    btnLight.classList.add("is-active");
    btnDark.classList.remove("is-active");
  }
  trackEvent("preview_theme_switch", { theme: theme });
}

function detectVisitorOs() {
  const ua = (navigator.userAgent || "").toLowerCase();
  const plat = (navigator.platform || "").toLowerCase();
  if (ua.indexOf("mac") >= 0 || plat.indexOf("mac") >= 0) {
    if (ua.indexOf("iphone") === -1 && ua.indexOf("ipad") === -1) return "mac";
  }
  if (ua.indexOf("linux") >= 0 && ua.indexOf("android") === -1) return "linux";
  return "win";
}

function getOsUrl(osKey) {
  if (osKey === "mac") return SITE_CONFIG.DOWNLOAD_MAC_URL;
  if (osKey === "linux") return SITE_CONFIG.DOWNLOAD_LINUX_DEB_URL;
  if (osKey === "linux-tar") return SITE_CONFIG.DOWNLOAD_LINUX_TAR_URL;
  return SITE_CONFIG.DOWNLOAD_ZIP_URL;
}

function applyOsCopy(lang, osKey) {
  window.__cuSelectedOs = osKey;
  const metaEl = document.getElementById("hero-pill-meta");
  const dlLabel = document.getElementById("hero-dl-label");
  const altEl = document.getElementById("hero-alt-link");
  if (metaEl && dlLabel) {
    if (osKey === "mac") {
      metaEl.textContent = "macOS 12+ · Universal Intel & Apple Silicon (1.58 MB)";
      dlLabel.textContent = lang === "es" ? "Descargar para macOS" : "Download for macOS";
      if (altEl) {
        altEl.textContent = lang === "es" ? "Apple Vision OCR offline (guía de apertura)" : "Offline Apple Vision OCR (install guide)";
        altEl.href = SITE_CONFIG.RELEASES_URL;
      }
    } else if (osKey === "linux") {
      metaEl.textContent = lang === "es"
        ? "Linux x64 (X11 / Wayland) · 157 KB .deb nativo"
        : "Linux x64 (X11 / Wayland) · 157 KB native .deb";
      dlLabel.textContent = lang === "es" ? "Descargar .deb para Linux" : "Download .deb for Linux";
      if (altEl) {
        altEl.textContent = lang === "es" ? "También portable .tar.gz (161 KB)" : "Also portable .tar.gz (161 KB)";
        altEl.href = SITE_CONFIG.DOWNLOAD_LINUX_TAR_URL;
      }
    } else {
      metaEl.textContent = lang === "es"
        ? "Windows 10/11 · 241 KB nativo + ZIP instalador"
        : "Windows 10/11 · 241 KB native + Installer ZIP";
      dlLabel.textContent = lang === "es" ? "Descargar para Windows" : "Download for Windows";
      if (altEl) {
        altEl.textContent = lang === "es" ? ".exe portable (241 KB)" : "Portable .exe (241 KB)";
        altEl.href = SITE_CONFIG.DOWNLOAD_EXE_URL;
      }
    }
  }
  document.querySelectorAll("[data-download-auto]").forEach(function (el) {
    el.href = getOsUrl(osKey);
  });
  document.querySelectorAll("[data-os-tab]").forEach(function (tab) {
    const isSel = tab.getAttribute("data-os-tab") === osKey;
    tab.classList.toggle("is-active", isSel);
    tab.setAttribute("aria-selected", isSel ? "true" : "false");
  });
}

function openDownloadModal(osKey) {
  const lang = currentLang();
  const key = osKey || detectVisitorOs();
  const titleEl = document.getElementById("modal-title-text");
  const introEl = document.getElementById("modal-intro-text");
  const s1 = document.getElementById("modal-step-1");
  const s2 = document.getElementById("modal-step-2");
  const s3 = document.getElementById("modal-step-3");
  if (key === "mac") {
    if (titleEl) titleEl.textContent = lang === "es" ? "Descargando CaptureUltra para macOS" : "Downloading CaptureUltra for macOS";
    if (introEl) introEl.textContent = lang === "es"
      ? "App Universal (Intel Mac + Apple Silicon) con Apple Vision OCR offline:"
      : "Universal App (Intel Mac + Apple Silicon) with offline Apple Vision OCR:";
    if (s1) s1.textContent = lang === "es"
      ? "Descomprime el ZIP y arrastra CaptureUltra.app a tu carpeta Aplicaciones."
      : "Unzip and drag CaptureUltra.app into your Applications folder.";
    if (s2) s2.textContent = lang === "es"
      ? "Al ser software abierto sin firma anual de Apple (99 $/año), ejecuta en Terminal: xattr -cr /Applications/CaptureUltra.app && open /Applications/CaptureUltra.app (o ve a Ajustes -> Privacidad y seguridad -> 'Abrir igualmente') y activa Grabación de pantalla."
      : "Since it's unsigned OSS (no $99/yr Apple fee), run in Terminal: xattr -cr /Applications/CaptureUltra.app && open /Applications/CaptureUltra.app (or Settings -> Privacy & Security -> 'Open Anyway') and allow Screen Recording.";
    if (s3) s3.textContent = lang === "es"
      ? "Pulsa Cmd + Shift + 6 (o el pulpo en la barra superior). V mueve dibujos; O ejecuta OCR."
      : "Press Cmd + Shift + 6 (or the octopus in your menu bar). V moves drawings; O runs OCR.";
  } else if (key === "linux" || key === "linux-tar") {
    if (titleEl) titleEl.textContent = lang === "es" ? "Descargando CaptureUltra para Linux" : "Downloading CaptureUltra for Linux";
    if (introEl) introEl.textContent = lang === "es"
      ? "Binario nativo en C/GTK3 para X11 y Wayland con difuminado y Tesseract OCR:"
      : "Native C/GTK3 binary for X11 & Wayland with Gaussian blur and Tesseract OCR:";
    if (s1) s1.textContent = lang === "es"
      ? "En Ubuntu/Debian ejecuta sudo apt install ./CaptureUltra-v" + SITE_CONFIG.VERSION + "-Linux-x64.deb (o descomprime el .tar.gz y ejecuta ./Instalar-CaptureUltra.sh)."
      : "On Ubuntu/Debian run sudo apt install ./CaptureUltra-v" + SITE_CONFIG.VERSION + "-Linux-x64.deb (or unpack .tar.gz and run ./Instalar-CaptureUltra.sh).";
    if (s2) s2.textContent = lang === "es"
      ? "En Wayland instala grim si no lo tienes; para OCR offline instala tesseract-ocr tesseract-ocr-spa."
      : "On Wayland install grim if needed; for offline OCR install tesseract-ocr tesseract-ocr-eng.";
    if (s3) s3.textContent = lang === "es"
      ? "Asigna ImprPant al comando captureultra en Ajustes de teclado del sistema."
      : "Bind PrintScreen to captureultra in your desktop keyboard shortcuts.";
  } else {
    const dict = I18N[lang] || I18N.en;
    if (titleEl) titleEl.textContent = dict.modal_title;
    if (introEl) introEl.textContent = dict.modal_intro;
    if (s1) s1.textContent = dict.modal_s1;
    if (s2) s2.textContent = dict.modal_s2;
    if (s3) s3.textContent = dict.modal_s3;
  }
  const modal = document.getElementById("download-modal");
  if (modal) modal.classList.add("is-open");
}

function closeDownloadModal() {
  const modal = document.getElementById("download-modal");
  if (modal) modal.classList.remove("is-open");
}

function setFormStatus(msg, isError) {
  const box = document.getElementById("sug-status");
  if (!box) return;
  box.textContent = msg;
  box.className = "form-status is-visible " + (isError ? "is-err" : "is-ok");
}

async function handleSuggestionSubmit(ev, getLang) {
  ev.preventDefault();
  const dict = I18N[getLang()] || I18N.en;
  const form = ev.currentTarget;
  const bot = form.querySelector('input[name="botcheck"]');
  if (bot && bot.checked) return;

  const typeSelect = document.getElementById("sug-type");
  const emailInput = document.getElementById("sug-email");
  const msgInput = document.getElementById("sug-msg");
  const submitBtn = document.getElementById("sug-submit");

  const typeLabel = typeSelect && typeSelect.options[typeSelect.selectedIndex]
    ? typeSelect.options[typeSelect.selectedIndex].text
    : "Suggestion";
  const replyEmail = emailInput ? emailInput.value.trim() : "";
  const message = msgInput ? msgInput.value.trim() : "";

  if (!message) {
    setFormStatus(dict.sug_empty, true);
    if (msgInput) msgInput.focus();
    return;
  }

  const key = (SITE_CONFIG.WEB3FORMS_ACCESS_KEY || "").trim();
  if (!key) {
    const subject = encodeURIComponent("[CaptureUltra] " + typeLabel);
    const bodyLines = [
      "Category: " + typeLabel,
      replyEmail ? ("Reply-To: " + replyEmail) : "",
      "",
      message,
      "",
      "- Sent from captureultra.com"
    ].filter(Boolean);
    const body = encodeURIComponent(bodyLines.join("\n"));
    window.location.href = "mailto:" + SITE_CONFIG.CONTACT_EMAIL + "?subject=" + subject + "&body=" + body;
    setFormStatus(dict.sug_ok_mail, false);
    return;
  }

  const prevText = submitBtn ? submitBtn.textContent : "";
  if (submitBtn) {
    submitBtn.disabled = true;
    submitBtn.textContent = dict.sug_sending;
  }
  try {
    const payload = {
      access_key: key,
      subject: "[CaptureUltra] " + typeLabel,
      from_name: "CaptureUltra Website",
      topic: typeLabel,
      message: message,
      source: window.location.href
    };
    if (replyEmail) {
      payload.email = replyEmail;
      payload.replyto = replyEmail;
    }
    const res = await fetch("https://api.web3forms.com/submit", {
      method: "POST",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify(payload)
    });
    const data = await res.json();
    if (res.ok && data && data.success) {
      form.reset();
      setFormStatus(dict.sug_ok, false);
      trackEvent("suggestion_submit", { topic: typeLabel });
    } else {
      setFormStatus(dict.sug_err, true);
    }
  } catch (e) {
    setFormStatus(dict.sug_err, true);
  } finally {
    if (submitBtn) {
      submitBtn.disabled = false;
      submitBtn.textContent = prevText;
    }
  }
}

async function hydrateLatestRelease() {
  try {
    const res = await fetch("https://api.github.com/repos/" + SITE_CONFIG.GITHUB_REPO + "/releases/latest", {
      headers: { Accept: "application/vnd.github+json" }
    });
    if (!res.ok) return;
    const data = await res.json();
    if (data && data.tag_name) {
      applyVersionLabels(data.tag_name);
    }
    const assets = Array.isArray(data.assets) ? data.assets : [];
    const exeAsset = assets.find(function (a) { return a.name && a.name.toLowerCase().endsWith(".exe"); });
    const winZipAsset = assets.find(function (a) { return a.name && a.name.toLowerCase().indexOf("windows") >= 0 && a.name.toLowerCase().endsWith(".zip"); });
    const macAsset = assets.find(function (a) { return a.name && a.name.toLowerCase().indexOf("macos") >= 0 && a.name.toLowerCase().endsWith(".zip"); });
    const debAsset = assets.find(function (a) { return a.name && a.name.toLowerCase().endsWith(".deb"); });
    const tarAsset = assets.find(function (a) { return a.name && a.name.toLowerCase().endsWith(".tar.gz"); });
    if (winZipAsset && winZipAsset.browser_download_url) SITE_CONFIG.DOWNLOAD_ZIP_URL = winZipAsset.browser_download_url;
    if (exeAsset && exeAsset.browser_download_url) SITE_CONFIG.DOWNLOAD_EXE_URL = exeAsset.browser_download_url;
    if (macAsset && macAsset.browser_download_url) SITE_CONFIG.DOWNLOAD_MAC_URL = macAsset.browser_download_url;
    if (debAsset && debAsset.browser_download_url) SITE_CONFIG.DOWNLOAD_LINUX_DEB_URL = debAsset.browser_download_url;
    if (tarAsset && tarAsset.browser_download_url) SITE_CONFIG.DOWNLOAD_LINUX_TAR_URL = tarAsset.browser_download_url;

    const exeLink = document.getElementById("modal-exe-link");
    const macLink = document.getElementById("modal-mac-link");
    const linLink = document.getElementById("modal-linux-link");
    if (exeLink) exeLink.href = SITE_CONFIG.DOWNLOAD_EXE_URL;
    if (macLink) macLink.href = SITE_CONFIG.DOWNLOAD_MAC_URL;
    if (linLink) linLink.href = SITE_CONFIG.DOWNLOAD_LINUX_DEB_URL;
    applyOsCopy(currentLang(), window.__cuSelectedOs || detectVisitorOs());
  } catch (e) {
    // Silent fallback
  }
}

document.addEventListener("DOMContentLoaded", function () {
  initGA4();
  let activeLang = currentLang();
  let selectedOs = detectVisitorOs();
  applyLang(activeLang);
  applyVersionLabels(SITE_CONFIG.VERSION);
  applyOsCopy(activeLang, selectedOs);

  const langBtn = document.getElementById("lang-toggle");
  if (langBtn) {
    langBtn.addEventListener("click", function () {
      activeLang = activeLang === "es" ? "en" : "es";
      localStorage.setItem("captureultra_lang", activeLang);
      applyLang(activeLang);
      applyOsCopy(activeLang, selectedOs);
      trackEvent("lang_switch", { lang: activeLang });
    });
  }

  document.querySelectorAll("[data-os-tab]").forEach(function (tab) {
    tab.addEventListener("click", function () {
      selectedOs = tab.getAttribute("data-os-tab") || "win";
      applyOsCopy(activeLang, selectedOs);
      trackEvent("os_tab_switch", { platform: selectedOs });
    });
  });

  document.querySelectorAll(".tab-btn").forEach(function (btn) {
    btn.addEventListener("click", function () {
      const idx = Number(btn.getAttribute("data-tab")) || 0;
      renderFeatureTab(activeLang, idx);
      trackEvent("feature_tab_click", { tab_index: idx });
    });
  });

  const btnLight = document.getElementById("btn-light");
  const btnDark = document.getElementById("btn-dark");
  if (btnLight) btnLight.addEventListener("click", function () { setPreviewTheme("light"); });
  if (btnDark) btnDark.addEventListener("click", function () { setPreviewTheme("dark"); });

  document.querySelectorAll("[data-download-zip]").forEach(function (el) {
    el.href = getOsUrl(selectedOs);
    el.addEventListener("click", function () {
      trackEvent("download_zip", { platform: selectedOs });
      openDownloadModal(selectedOs);
    });
  });

  const altLink = document.getElementById("hero-alt-link");
  if (altLink) {
    altLink.addEventListener("click", function (ev) {
      if (selectedOs === "mac") {
        ev.preventDefault();
        openDownloadModal("mac");
      } else if (selectedOs === "linux") {
        openDownloadModal("linux-tar");
      }
    });
  }

  const exeLink = document.getElementById("modal-exe-link");
  if (exeLink) {
    exeLink.href = SITE_CONFIG.DOWNLOAD_EXE_URL;
    exeLink.addEventListener("click", function () {
      trackEvent("download_exe", { platform: "windows_x64" });
    });
  }

  document.querySelectorAll("[data-support-btn]").forEach(function (btn) {
    btn.addEventListener("click", function () {
      trackEvent("support_stripe_click", { location: btn.id || "page" });
    });
  });

  const shaLink = document.getElementById("modal-sha-link");
  if (shaLink) shaLink.href = SITE_CONFIG.SHA256_URL;
  document.querySelectorAll("[data-github-link]").forEach(function (el) {
    el.href = "https://github.com/" + SITE_CONFIG.GITHUB_REPO;
  });

  const sugForm = document.getElementById("suggest-form");
  if (sugForm) {
    sugForm.addEventListener("submit", function (ev) {
      handleSuggestionSubmit(ev, function () { return activeLang; });
    });
  }

  const closeBtn = document.getElementById("modal-close-btn");
  const closeFooter = document.getElementById("modal-close-footer");
  const backdrop = document.getElementById("download-modal");
  if (closeBtn) closeBtn.addEventListener("click", closeDownloadModal);
  if (closeFooter) closeFooter.addEventListener("click", closeDownloadModal);
  if (backdrop) {
    backdrop.addEventListener("click", function (ev) {
      if (ev.target === backdrop) closeDownloadModal();
    });
  }

  const clCloseBtn = document.getElementById("changelog-close-btn");
  const clCloseFooter = document.getElementById("changelog-close-footer");
  const clBackdrop = document.getElementById("changelog-modal");
  if (clCloseBtn) clCloseBtn.addEventListener("click", closeChangelogModal);
  if (clCloseFooter) clCloseFooter.addEventListener("click", closeChangelogModal);
  if (clBackdrop) {
    clBackdrop.addEventListener("click", function (ev) {
      if (ev.target === clBackdrop) closeChangelogModal();
    });
  }
  document.querySelectorAll("[data-open-changelog]").forEach(function (btn) {
    btn.addEventListener("click", openChangelogModal);
  });

  const menuToggle = document.getElementById("menu-toggle");
  const mobileNav = document.getElementById("mobile-nav");
  const closeMobileMenu = function () {
    if (!menuToggle || !mobileNav) return;
    menuToggle.classList.remove("is-open");
    menuToggle.setAttribute("aria-expanded", "false");
    mobileNav.classList.remove("is-open");
    mobileNav.hidden = true;
  };
  if (menuToggle && mobileNav) {
    menuToggle.addEventListener("click", function () {
      const opening = !mobileNav.classList.contains("is-open");
      menuToggle.classList.toggle("is-open", opening);
      menuToggle.setAttribute("aria-expanded", opening ? "true" : "false");
      mobileNav.classList.toggle("is-open", opening);
      mobileNav.hidden = !opening;
    });
    mobileNav.querySelectorAll("a").forEach(function (link) {
      link.addEventListener("click", closeMobileMenu);
    });
    document.addEventListener("click", function (ev) {
      const topbar = document.querySelector(".topbar");
      if (topbar && !topbar.contains(ev.target)) {
        closeMobileMenu();
      }
    });
    window.addEventListener("resize", function () {
      if (window.innerWidth > 900) closeMobileMenu();
    });
  }

  document.addEventListener("keydown", function (ev) {
    if (ev.key === "Escape") {
      closeDownloadModal();
      closeChangelogModal();
      closeMobileMenu();
    }
  });

  hydrateLatestRelease();
});

// ============================================================
// CaptureUltra website config (captureultra.com)
// - Web3Forms key & Stripe tip link are active below.
// - Paste your GA4 Measurement ID ("G-XXXXXXXXXX") into GA4_MEASUREMENT_ID.
// ============================================================
const SITE_CONFIG = {
  GITHUB_REPO: "diegogalmarini/CaptureUltra",
  DOWNLOAD_EXE_URL: "https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra.exe",
  DOWNLOAD_ZIP_URL: "https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-Windows-x64.zip",
  RELEASES_URL: "https://github.com/diegogalmarini/CaptureUltra/releases",
  SHA256_URL: "https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/SHA256SUMS.txt",
  CONTACT_EMAIL: "info@captureultra.com",
  WEB3FORMS_ACCESS_KEY: "c529810a-5bdf-49b1-8f4f-929cba9e440d",
  STRIPE_SUPPORT_URL: "https://buy.stripe.com/00weVffhHaHC5IU50J3Je00",
  GA4_MEASUREMENT_ID: ""
};

const FEATURE_TABS = {
  en: [
    {
      title: "Zero bloat, instant cold start",
      body: "Compiled directly with native Windows GDI+ and WinRT APIs. No Electron runtime, no web browser engine, no background updater eating RAM.",
      b1: "Single 227 KB executable (~15× smaller than typical screenshot apps)",
      b2: "Global PrintScreen hook + double-click for full screen",
      b3: "Multi-monitor HiDPI crisp scaling built in",
      metric: "227 KB",
      metricCap: "Total executable footprint on disk",
      shortcut: "PrintScreen / Ctrl+Shift+4"
    },
    {
      title: "Offline OCR with auto language detection",
      body: "Press O over any selected capture to extract clean editable text using Windows' built-in local OCR engine, automatically copied to your clipboard.",
      b1: "Runs 100% locally via Windows.Media.Ocr (zero cloud calls)",
      b2: "Auto-detects Spanish, English, and installed Windows languages",
      b3: "Switch OCR language, re-run, or save .txt with one click",
      metric: "0 ms cloud",
      metricCap: "Offline WinRT text recognition",
      shortcut: "Press O on selection"
    },
    {
      title: "Redact private data before you share",
      body: "Hide tokens, client emails, and passwords in one drag with smooth Gaussian blur or block pixelation.",
      b1: "Real multi-pass LockBits Gaussian blur & clean block pixelate",
      b2: "Right-click Blur tool to switch modes anytime",
      b3: "Scroll wheel dynamically resizes blur strength (8–36 px)",
      metric: "Gauss + Pixel",
      metricCap: "Two instant privacy modes",
      shortcut: "Press B · Right-click to toggle"
    },
    {
      title: "Restrained Liquid Glass tools & wheel sizing",
      body: "Minimal L-shaped floating bars stay out of your screenshot while giving fast keyboard & mouse access to every essential tool.",
      b1: "Pencil (P), Line (L), Arrow (A, Shift 45°), Rect (R), Text (T), Undo (Ctrl+Z)",
      b2: "Roll mouse wheel to preview exact stroke width circle at cursor",
      b3: "Instant PNG copy to clipboard (Ctrl+C) or quick save (Ctrl+S)",
      metric: "2–24 px",
      metricCap: "Live wheel stroke width control",
      shortcut: "Mouse wheel · Ctrl+C / Ctrl+S"
    }
  ],
  es: [
    {
      title: "Cero peso extra, arranque al instante",
      body: "Compilada en C# nativo directo contra GDI+ y WinRT de Windows. Sin Electron, sin navegador oculto ni procesos consumiendo memoria.",
      b1: "Un solo ejecutable de 227 KB (~15× más ligero que capturadores comunes)",
      b2: "Atajo global en Imp Pant + doble clic para pantalla completa",
      b3: "Soporte multi-monitor y escalado HiDPI nítido",
      metric: "227 KB",
      metricCap: "Tamaño total en disco",
      shortcut: "Imp Pant / Ctrl+Shift+4"
    },
    {
      title: "OCR local sin conexión y autodetección",
      body: "Pulsa O sobre cualquier área seleccionada para extraer texto editable con el motor OCR nativo de Windows, copiado automático al portapapeles.",
      b1: "100% local con Windows.Media.Ocr (sin enviar imágenes a internet)",
      b2: "Detecta automáticamente español, inglés y los idiomas instalados",
      b3: "Permite cambiar idioma, re-transcribir o guardar en .txt",
      metric: "0 ms nube",
      metricCap: "Reconocimiento de texto offline",
      shortcut: "Pulsa O sobre la selección"
    },
    {
      title: "Oculta datos privados antes de compartir",
      body: "Tapa tokens, correos o contraseñas con un solo trazo usando difuminado gaussiano real o pixelado por bloques.",
      b1: "Difuminado gaussiano suave multipasada y pixelado limpio",
      b2: "Clic derecho en la herramienta para alternar Gaussiano / Pixelado",
      b3: "Ajusta el radio con la rueda del ratón (8–36 px)",
      metric: "Gauss + Pixel",
      metricCap: "Dos modos de privacidad inmediatos",
      shortcut: "Pulsa B · Clic derecho alterna"
    },
    {
      title: "Barras Liquid Glass y grosor con la rueda",
      body: "Barras flotantes minimalistas en L que no estorban la captura y ponen todas las herramientas a un atajo de distancia.",
      b1: "Lápiz (P), Línea (L), Flecha (A, Shift 45°), Rectángulo (R), Texto (T), Deshacer (Ctrl+Z)",
      b2: "Gira la rueda del ratón para ver el círculo exacto de grosor en el cursor",
      b3: "Copia PNG instantánea (Ctrl+C) o guardado en carpeta (Ctrl+S)",
      metric: "2–24 px",
      metricCap: "Control continuo de grosor con la rueda",
      shortcut: "Rueda del ratón · Ctrl+C / Ctrl+S"
    }
  ]
};

const I18N = {
  en: {
    page_title: "CaptureUltra — 227 KB Local Windows Screenshot & Offline OCR Tool",
    nav_features: "Features",
    nav_compare: "Compare",
    nav_suggest: "Suggestions",
    nav_faq: "FAQ",
    nav_support: "Support",
    nav_download: "Download",
    hero_badge: "Windows 10/11 · 227 KB Native EXE · 100% Local · MIT",
    hero_title_1: "I couldn't find the perfect screenshot tool,",
    hero_title_accent: "so I built it.",
    hero_lead:
      "Press PrintScreen, select any region, annotate with Liquid Glass tools, blur sensitive data, or transcribe text offline via local OCR. Zero ads, zero cloud uploads.",
    hero_pill_meta: "Windows 10/11 · ~230 KB ZIP (Installer + Portable EXE)",
    btn_download_win: "Download ZIP free →",
    link_github: "Source on GitHub",
    os_roadmap: "macOS & Linux (free OSS) next on roadmap",
    toggle_light: "Light",
    toggle_dark: "Dark",
    preview_caption: "Apple Liquid Glass floating bars · Scroll-wheel brush circle · Offline blur & OCR",
    feat_h_1: "Everything you use on PrintScreen,",
    feat_h_2: "under a quarter of a megabyte.",
    feat_sub: "Four focused workflows engineered natively in C# so the overlay opens the instant you press the key.",
    tab0_name: "227 KB Native Speed",
    tab1_name: "Offline Local OCR (O)",
    tab2_name: "Privacy Blur (B)",
    tab3_name: "Liquid Glass & Wheel",
    cmp_h_1: "Built for clarity,",
    cmp_h_2: "how CaptureUltra compares.",
    cmp_metric: "Feature",
    cmp_col_cloud: "Cloud / Ad-Supported Apps",
    cmp_col_heavy: "Heavy Suites (80–200 MB)",
    cmp_col_os: "Basic OS Snipping",
    cmp_size: "App size",
    cmp_cloud: "100% Local (zero cloud/ads)",
    cmp_ocr: "Built-in offline OCR",
    cmp_blur: "Quick privacy blur / pixelate",
    cmp_oss: "Open Source (MIT)",
    cmp_cu_size: "227 KB",
    cmp_cloud_size: "3–15 MB",
    cmp_heavy_size: "80–200 MB",
    cmp_sn_size: "System app",
    yes: "Yes",
    no: "No",
    sug_h_1: "Built in the open,",
    sug_h_2: "tell me what to ship next.",
    story_title: "Why I created CaptureUltra",
    story_body:
      "I wanted a screenshot app that opens the instant you hit PrintScreen, fits under 250 KB, blurs secrets cleanly, copies text offline via OCR, and never uploads anything to the cloud. Nothing combined all of that without bloat or ads, so I built it from scratch.",
    roadmap_label: "On the roadmap next",
    rm_1: "macOS native (Swift + Vision OCR)",
    rm_2: "Linux native (X11/Wayland)",
    rm_3: "Numbered steps (1-2-3)",
    rm_4: "Delayed timer capture",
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
    sug_ok: "Thanks! Your suggestion has been sent to the CaptureUltra inbox.",
    sug_ok_mail: "Opening your email app addressed to info@captureultra.com.",
    sug_err: "Could not send right now. Please email info@captureultra.com directly.",
    support_heading: "Keep CaptureUltra free and independent",
    support_body:
      "No ads, no tracking inside the app, and no subscriptions. If CaptureUltra saves you time every day, you can buy the creator a coffee with Stripe.",
    support_btn_ready: "Support the creator",
    support_btn_soon: "Stripe link coming soon",
    support_note_ready: "One-time Stripe tip (card, Apple Pay, Google Pay)",
    support_note_soon: "One-time tip via Stripe",
    faq_h_1: "Quick answers &",
    faq_h_2: "security transparency.",
    q1_t: "What is the lightest local screenshot tool with offline OCR for Windows?",
    q1_b:
      "CaptureUltra compiles to a single 227 KB native Windows executable and includes offline local OCR with automatic language detection, Gaussian privacy blur, and global PrintScreen support without cloud uploads.",
    q2_t: "Does CaptureUltra upload my screenshots or use telemetry?",
    q2_b:
      "Never. Everything in the Windows app runs strictly on your PC: clipboard PNG copies, saved files, blurring, and Windows local OCR. Only this website uses basic privacy-friendly page analytics.",
    q3_t: "Why might Windows SmartScreen ask once on first run?",
    q3_b:
      "SmartScreen prompts on any new unsigned open-source EXE until download reputation builds. You can verify SHA256SUMS.txt on GitHub or compile it yourself in 3 seconds with native-csharp/build.ps1.",
    q4_t: "Are macOS and Linux versions planned?",
    q4_b:
      "Yes — both as free, lightweight open-source native builds (Swift + Vision OCR on macOS; X11/Wayland + Tesseract on Linux).",
    footer_note: "Built by Diego Galmarini · MIT License · captureultra.com",
    modal_title: "Downloading CaptureUltra for Windows",
    modal_intro: "Your ~230 KB ZIP (Instalar-CaptureUltra.cmd + portable CaptureUltra.exe) should start downloading now. You can also grab the standalone EXE or verify SHA-256:",
    modal_s1: "Unzip the folder and double-click Instalar-CaptureUltra.cmd (adds Start Menu + auto-start), or run CaptureUltra.exe directly.",
    modal_s2: "If Windows SmartScreen appears on an early unsigned build, click 'More info' → 'Run anyway', or verify SHA256SUMS.txt on GitHub.",
    modal_s3: "Press PrintScreen anytime. Drag an area, draw/blur, press O for OCR or Ctrl+C to copy.",
    modal_exe: "Standalone portable .exe",
    modal_releases: "All releases",
    modal_sha: "Check SHA-256",
    modal_close: "Close"
  },
  es: {
    page_title: "CaptureUltra — Capturas locales y OCR offline en 227 KB",
    nav_features: "Funciones",
    nav_compare: "Comparativa",
    nav_suggest: "Sugerencias",
    nav_faq: "Preguntas",
    nav_support: "Apoyar",
    nav_download: "Descargar",
    hero_badge: "Windows 10/11 · EXE nativo de 227 KB · 100% local · MIT",
    hero_title_1: "No encontraba el capturador perfecto,",
    hero_title_accent: "así que lo creé.",
    hero_lead:
      "Pulsa Imp Pant, selecciona cualquier zona, anota con barras Liquid Glass, difumina datos privados o transcribe texto offline con OCR local. Cero anuncios, cero subidas a la nube.",
    hero_pill_meta: "Windows 10/11 · ZIP de ~230 KB (Instalador + EXE portable)",
    btn_download_win: "Descargar ZIP gratis →",
    link_github: "Código en GitHub",
    os_roadmap: "macOS y Linux (open-source gratis) próximamente",
    toggle_light: "Claro",
    toggle_dark: "Oscuro",
    preview_caption: "Barras Apple Liquid Glass · Círculo de grosor con la rueda · Difuminado y OCR offline",
    feat_h_1: "Todo lo que usas al pulsar Imp Pant,",
    feat_h_2: "en menos de un cuarto de megabyte.",
    feat_sub: "Cuatro flujos directos programados en C# nativo para abrir al instante en cuanto pulsas la tecla.",
    tab0_name: "227 KB nativos",
    tab1_name: "OCR local offline (O)",
    tab2_name: "Difuminado privado (B)",
    tab3_name: "Liquid Glass y rueda",
    cmp_h_1: "Pensado para ser ligero,",
    cmp_h_2: "cómo compara CaptureUltra.",
    cmp_metric: "Característica",
    cmp_col_cloud: "Apps en la nube / con anuncios",
    cmp_col_heavy: "Suites pesadas (80–200 MB)",
    cmp_col_os: "Recortes básicos del sistema",
    cmp_size: "Tamaño de la app",
    cmp_cloud: "100% local (sin nube ni anuncios)",
    cmp_ocr: "OCR local sin internet",
    cmp_blur: "Difuminado / pixelado rápido",
    cmp_oss: "Código abierto (MIT)",
    cmp_cu_size: "227 KB",
    cmp_cloud_size: "3–15 MB",
    cmp_heavy_size: "80–200 MB",
    cmp_sn_size: "App del sistema",
    yes: "Sí",
    no: "No",
    sug_h_1: "Construido en abierto,",
    sug_h_2: "dime qué añadimos después.",
    story_title: "Por qué creé CaptureUltra",
    story_body:
      "Buscaba un capturador que abriese al instante al pulsar Imp Pant, pesase menos de 250 KB, difuminase secretos con un trazo, copiase texto offline con OCR y no subiese nada a internet. Como nada reunía todo eso sin peso ni anuncios, decidí crearlo.",
    roadmap_label: "Próximo en la hoja de ruta",
    rm_1: "macOS nativo (Swift + Vision OCR)",
    rm_2: "Linux nativo (X11/Wayland)",
    rm_3: "Pasos numerados (1-2-3)",
    rm_4: "Captura con temporizador",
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
    sug_ok: "¡Gracias! Tu sugerencia ya llegó al buzón de CaptureUltra.",
    sug_ok_mail: "Abriendo tu correo dirigido a info@captureultra.com.",
    sug_err: "No se pudo enviar ahora mismo. Escribe directo a info@captureultra.com.",
    support_heading: "Ayuda a mantener CaptureUltra gratis e independiente",
    support_body:
      "Sin anuncios, sin rastreo dentro de la app ni suscripciones. Si CaptureUltra te ahorra tiempo cada día, puedes invitar a un café al creador por Stripe.",
    support_btn_ready: "Apoyar al creador",
    support_btn_soon: "Enlace de Stripe pronto",
    support_note_ready: "Aporte único con Stripe (tarjeta, Apple Pay, Google Pay)",
    support_note_soon: "Aporte único vía Stripe",
    faq_h_1: "Respuestas rápidas y",
    faq_h_2: "transparencia total.",
    q1_t: "¿Cuál es el capturador local más ligero con OCR offline para Windows?",
    q1_b:
      "CaptureUltra se compila en un único ejecutable nativo de 227 KB para Windows 10 y 11, con OCR local automático, difuminado gaussiano y atajo global en Imp Pant sin subir capturas a la nube.",
    q2_t: "¿Sube mis capturas o envía telemetría desde la app?",
    q2_b:
      "Nunca. Toda la aplicación de Windows funciona estrictamente en tu PC: copia PNG, guardado, difuminado y OCR local. Solo esta web usa analítica básica anónima de visitas.",
    q3_t: "¿Por qué Windows SmartScreen puede avisar la primera vez?",
    q3_b:
      "Al ser software libre nuevo sin firma comercial anual, SmartScreen pide confirmación hasta ganar reputación. Puedes comprobar SHA256SUMS.txt en GitHub o compilarlo en 3 segundos con native-csharp/build.ps1.",
    q4_t: "¿Habrá versión gratuita para macOS y Linux?",
    q4_b:
      "Sí, ambas como aplicaciones nativas ligeras y gratuitas de código abierto (Swift + Vision OCR en macOS; X11/Wayland + Tesseract en Linux).",
    footer_note: "Creado por Diego Galmarini · Licencia MIT · captureultra.com",
    modal_title: "Descargando CaptureUltra para Windows",
    modal_intro: "La descarga del ZIP de ~230 KB (Instalar-CaptureUltra.cmd + CaptureUltra.exe portable) comenzará ahora. También puedes bajar el .exe suelto o comprobar el SHA-256:",
    modal_s1: "Descomprime el ZIP y haz doble clic en Instalar-CaptureUltra.cmd (Menú Inicio + arranque automático), o ejecuta CaptureUltra.exe directo.",
    modal_s2: "Si sale aviso de SmartScreen en la primera versión sin firma comercial, pulsa 'Más información' → 'Ejecutar de todas formas' o revisa SHA256SUMS.txt.",
    modal_s3: "Pulsa Imp Pant en cualquier pantalla. Arrastra, dibuja o difumina, y pulsa O (OCR) o Ctrl+C (copiar).",
    modal_exe: "Descargar .exe portable",
    modal_releases: "Ver releases",
    modal_sha: "Ver SHA-256",
    modal_close: "Cerrar"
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
  setTxt("tab-shortcut", item.shortcut);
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
    img.src = "assets/preview-dark.png?v=6";
    btnDark.classList.add("is-active");
    btnLight.classList.remove("is-active");
  } else {
    img.src = "assets/preview-light.png?v=6";
    btnLight.classList.add("is-active");
    btnDark.classList.remove("is-active");
  }
  trackEvent("preview_theme_switch", { theme: theme });
}

function openDownloadModal() {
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
      "— Sent from captureultra.com"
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
    const assets = Array.isArray(data.assets) ? data.assets : [];
    const exeAsset = assets.find(function (a) { return a.name && a.name.toLowerCase().endsWith(".exe"); });
    const zipAsset = assets.find(function (a) { return a.name && a.name.toLowerCase().endsWith(".zip"); });
    if (zipAsset && zipAsset.browser_download_url) {
      document.querySelectorAll("[data-download-zip]").forEach(function (a) {
        a.href = zipAsset.browser_download_url;
      });
    }
    if (exeAsset && exeAsset.browser_download_url) {
      const exeLink = document.getElementById("modal-exe-link");
      if (exeLink) exeLink.href = exeAsset.browser_download_url;
    }
  } catch (e) {
    // Silent fallback
  }
}

document.addEventListener("DOMContentLoaded", function () {
  initGA4();
  let activeLang = currentLang();
  applyLang(activeLang);

  const langBtn = document.getElementById("lang-toggle");
  if (langBtn) {
    langBtn.addEventListener("click", function () {
      activeLang = activeLang === "es" ? "en" : "es";
      localStorage.setItem("captureultra_lang", activeLang);
      applyLang(activeLang);
      trackEvent("lang_switch", { lang: activeLang });
    });
  }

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
    el.href = SITE_CONFIG.DOWNLOAD_ZIP_URL;
    el.addEventListener("click", function () {
      trackEvent("download_zip", { platform: "windows_x64" });
      openDownloadModal();
    });
  });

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
      closeMobileMenu();
    }
  });

  hydrateLatestRelease();
});

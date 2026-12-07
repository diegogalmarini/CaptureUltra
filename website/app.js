// ============================================================
// CaptureUltra website config (captureultra.com)
// 1. Create GitHub repo: https://github.com/diegogalmarini/captureultra
// 2. When your Stripe Payment Link is ready, paste it into STRIPE_SUPPORT_URL below:
//    Example: "https://buy.stripe.com/xxxxxxxxxxxx"
// ============================================================
const SITE_CONFIG = {
  GITHUB_REPO: "diegogalmarini/captureultra",
  DOWNLOAD_EXE_URL: "https://github.com/diegogalmarini/captureultra/releases/latest/download/CaptureUltra.exe",
  DOWNLOAD_ZIP_URL: "https://github.com/diegogalmarini/captureultra/releases/latest/download/CaptureUltra-Windows-x64.zip",
  RELEASES_URL: "https://github.com/diegogalmarini/captureultra/releases",
  SHA256_URL: "https://github.com/diegogalmarini/captureultra/releases/latest/download/SHA256SUMS.txt",
  STRIPE_SUPPORT_URL: ""
};

const I18N = {
  en: {
    page_title: "CaptureUltra — ~230 KB Fast Local Screenshots & OCR",
    nav_features: "Features",
    nav_compare: "Compare",
    nav_faq: "FAQ",
    nav_support: "Support ♥",
    hero_badge: "~230 KB Native Windows App · 100% Local · No Cloud",
    hero_title_1: "Screenshots as fast as LightShot,",
    hero_title_accent: "without the bloat.",
    hero_lead:
      "Press PrintScreen, select any area, annotate with Liquid Glass tools, blur sensitive data, or transcribe text locally with built-in OCR. One ~230 KB executable. Zero ads, zero tracking, zero cloud uploads.",
    btn_download_win: "Download for Windows (Free)",
    btn_github: "View on GitHub",
    meta_size: "~230 KB single EXE",
    meta_ocr: "Built-in local OCR",
    meta_oss: "MIT Open Source",
    os_win: "Windows 10 / 11 (x64) · Ready",
    os_mac: "macOS (Swift) · Free OSS soon",
    os_linux: "Linux (X11/Wayland) · Free OSS soon",
    toggle_light: "Light",
    toggle_dark: "Dark",
    preview_caption: "Liquid Glass floating bars + scroll-wheel stroke width circle + local blur.",
    feat_heading: "Everything you need on PrintScreen, nothing you don't.",
    feat_sub: "Built in native Windows C# so it starts instantly and uses almost zero RAM or disk.",
    f1_title: "~230 KB Native Footprint",
    f1_body: "15× smaller than LightShot (~3.5 MB). No Electron, no web browser engine, no background updater bloat.",
    f2_title: "Local OCR Transcription (O)",
    f2_body: "Extract text from any region with Windows' local OCR engine and auto language detection. Auto-copied to your clipboard.",
    f3_title: "Privacy Blur & Pixelate (B)",
    f3_body: "Hide tokens, emails, and passwords in one drag using smooth Gaussian blur or block pixelation.",
    f4_title: "Apple Liquid Glass Bars",
    f4_body: "Clean translucent L-shaped floating bars with Pencil (P), Line (L), Arrow (A), Rect (R), Text (T), and Undo (Ctrl+Z).",
    f5_title: "Scroll Wheel Brush Sizing",
    f5_body: "Roll your mouse wheel while annotating to resize stroke or blur diameter live with a clean cursor circle.",
    f6_title: "Global PrintScreen Hook",
    f6_body: "Replaces Windows' default capture key cleanly, plus optional secondary shortcut (Ctrl+Shift+4) and instant PNG copy.",
    cmp_heading: "How CaptureUltra compares",
    cmp_sub: "Focused speed like LightShot, strict local privacy, and under a quarter of a megabyte.",
    cmp_metric: "Feature",
    cmp_size: "App size",
    cmp_cloud: "100% Local (no cloud/ads)",
    cmp_ocr: "Built-in offline OCR",
    cmp_blur: "Quick privacy blur / pixelate",
    cmp_oss: "Open Source (MIT)",
    cmp_cu_size: "~230 KB",
    cmp_ls_size: "~3.5 MB",
    cmp_sx_size: "~90 MB",
    cmp_sn_size: "System app",
    yes: "Yes",
    no: "No",
    support_heading: "Keep CaptureUltra 100% free & ad-free",
    support_body:
      "CaptureUltra has no ads, no tracking, and no paid subscriptions. If it saves you time every day, you can buy the creator a coffee with Stripe.",
    support_btn_ready: "Support the creator ♥",
    support_btn_soon: "Stripe link coming soon ♥",
    support_note_soon: "Tip jar will open via Stripe Payment Link · Or star us on GitHub for free!",
    support_note_ready: "One-time Stripe tip (card, Apple Pay, Google Pay)",
    faq_heading: "Quick answers & security transparency",
    faq_sub: "Open-source from day one so you can inspect every line before running it.",
    q1_t: "Why might Windows SmartScreen ask once on first run?",
    q1_b:
      "SmartScreen warns on any new unsigned open-source EXE until enough downloads build reputation (EV/commercial code signing costs hundreds per year). You can inspect the full C# source on GitHub, check SHA-256, or build it yourself in 3 seconds with native-csharp/build.ps1.",
    q2_t: "Does CaptureUltra upload my screenshots anywhere?",
    q2_b: "Never. Everything happens strictly on your PC — clipboard PNGs, saved files, blurring, and Windows local OCR.",
    q3_t: "Does the PrintScreen key work automatically?",
    q3_b: "Yes. Run CaptureUltra once (or use the installer in the ZIP to add it to Start Menu and Windows Startup) and press PrintScreen anytime.",
    q4_t: "Are macOS and Linux versions planned?",
    q4_b: "Yes — both as free, lightweight open-source native builds once Windows reaches v1.0.",
    footer_note: "Built by Diego Galmarini · MIT License · captureultra.com",
    modal_title: "Downloading CaptureUltra for Windows",
    modal_intro: "Your ~230 KB download should start automatically. If GitHub Release v1.0 isn't published yet, grab the latest release or ZIP installer below:",
    modal_s1: "Run CaptureUltra.exe (or unzip & run Instalar-CaptureUltra.cmd to add Start Menu + auto-start).",
    modal_s2: "If Windows SmartScreen appears on an early unsigned build, click 'More info' → 'Run anyway', or verify the SHA-256 on GitHub.",
    modal_s3: "Press PrintScreen anytime. Drag an area, draw/blur, press O for OCR or Ctrl+C to copy.",
    modal_zip: "Download Full ZIP (with Installer)",
    modal_sha: "Check SHA-256",
    modal_close: "Close"
  },
  es: {
    page_title: "CaptureUltra — Capturas locales y OCR en ~230 KB",
    nav_features: "Funciones",
    nav_compare: "Comparativa",
    nav_faq: "Preguntas",
    nav_support: "Apoyar ♥",
    hero_badge: "App nativa Windows (~230 KB) · 100% local · Sin nube",
    hero_title_1: "Capturas tan rápidas como LightShot,",
    hero_title_accent: "sin peso ni anuncios.",
    hero_lead:
      "Pulsa Imp Pant, selecciona cualquier zona, anota con barras Liquid Glass, difumina datos privados o transcribe texto en local con OCR integrado. Un solo ejecutable de ~230 KB. Cero publicidad, cero rastreo, cero subidas a internet.",
    btn_download_win: "Descargar para Windows (Gratis)",
    btn_github: "Ver en GitHub",
    meta_size: "Un solo EXE de ~230 KB",
    meta_ocr: "OCR local integrado",
    meta_oss: "Código abierto MIT",
    os_win: "Windows 10 / 11 (x64) · Disponible",
    os_mac: "macOS (Swift) · Gratis próximamente",
    os_linux: "Linux (X11/Wayland) · Gratis próximamente",
    toggle_light: "Claro",
    toggle_dark: "Oscuro",
    preview_caption: "Barras flotantes Apple Liquid Glass + círculo de grosor con la rueda + difuminado local.",
    feat_heading: "Todo lo que usas al pulsar Imp Pant, nada que sobre.",
    feat_sub: "Compilada de forma nativa en C# para Windows: arranca al instante y no consume memoria.",
    f1_title: "Solo ~230 KB reales",
    f1_body: "15 veces más ligera que LightShot (~3,5 MB). Sin Electron, sin navegador oculto ni procesos pesados.",
    f2_title: "Transcripción OCR local (O)",
    f2_body: "Extrae el texto de cualquier captura con el motor OCR local de Windows y autodetección de idioma. Copia directa al portapapeles.",
    f3_title: "Difuminado y Pixelado (B)",
    f3_body: "Oculta contraseñas, tokens o correos privados en un segundo con difuminado gaussiano real o pixelado por bloques.",
    f4_title: "Estilo Apple Liquid Glass",
    f4_body: "Barras minimalistas translúcidas con Lápiz (P), Línea (L), Flecha (A), Rectángulo (R), Texto (T) y Deshacer (Ctrl+Z).",
    f5_title: "Grosor con la rueda del ratón",
    f5_body: "Gira la rueda mientras anotas para cambiar el grosor o radio de difuminado con vista previa circular exacta en el cursor.",
    f6_title: "Tecla Imp Pant global",
    f6_body: "Captura al instante con Imp Pant o con un atajo secundario (Ctrl+Shift+4) y copia PNG directo al portapapeles.",
    cmp_heading: "CaptureUltra frente a otras opciones",
    cmp_sub: "La inmediatez clásica de LightShot combinada con privacidad local real y un tamaño mínimo.",
    cmp_metric: "Característica",
    cmp_size: "Tamaño de la app",
    cmp_cloud: "100% local (sin nube/anuncios)",
    cmp_ocr: "OCR local sin internet",
    cmp_blur: "Difuminado / pixelado rápido",
    cmp_oss: "Código abierto (MIT)",
    cmp_cu_size: "~230 KB",
    cmp_ls_size: "~3,5 MB",
    cmp_sx_size: "~90 MB",
    cmp_sn_size: "App del sistema",
    yes: "Sí",
    no: "No",
    support_heading: "Ayuda a mantener CaptureUltra 100% gratis",
    support_body:
      "CaptureUltra no tiene anuncios, ni suscripciones, ni vende tus datos. Si te ahorra tiempo cada día, puedes invitar a un café al creador por Stripe.",
    support_btn_ready: "Apoyar al creador ♥",
    support_btn_soon: "Enlace de Stripe pronto ♥",
    support_note_soon: "El enlace de Stripe Payment Link se activará aquí · ¡También puedes darnos estrella en GitHub!",
    support_note_ready: "Aporte único con Stripe (tarjeta, Apple Pay, Google Pay)",
    faq_heading: "Preguntas rápidas y transparencia",
    faq_sub: "Código abierto desde el primer día para que puedas revisar o compilar tú mismo el ejecutable.",
    q1_t: "¿Por qué Windows SmartScreen puede avisar la primera vez?",
    q1_b:
      "Al ser software libre nuevo sin certificado comercial anual de pago, SmartScreen pide confirmación hasta ganar descargas. Puedes revisar el código completo en GitHub, verificar el SHA-256 o compilarlo en 3 segundos con native-csharp/build.ps1.",
    q2_t: "¿Sube mis capturas a algún servidor?",
    q2_b: "Nunca. Todo ocurre en tu PC: copia al portapapeles, guardado PNG, difuminado y OCR local.",
    q3_t: "¿Funciona con la tecla Imp Pant automáticamente?",
    q3_b: "Sí. Ábrelo una vez (o ejecuta el instalador del ZIP para añadirlo al Menú Inicio e inicio con Windows) y pulsa Imp Pant en cualquier momento.",
    q4_t: "¿Habrá versión gratuita para macOS y Linux?",
    q4_b: "Sí, ambas como apps nativas ligeras y gratuitas de código abierto en cuanto estabilicemos Windows v1.0.",
    footer_note: "Creado por Diego Galmarini · Licencia MIT · captureultra.com",
    modal_title: "Descargando CaptureUltra para Windows",
    modal_intro: "La descarga de ~230 KB comenzará automáticamente. También puedes bajar el ZIP con el instalador rápido o ver las versiones en GitHub:",
    modal_s1: "Ejecuta CaptureUltra.exe (o descomprime el ZIP y abre Instalar-CaptureUltra.cmd para dejarlo en Menú Inicio).",
    modal_s2: "Si sale aviso de SmartScreen en la primera versión sin firma comercial, pulsa 'Más información' → 'Ejecutar de todas formas' o revisa el SHA-256.",
    modal_s3: "Pulsa Imp Pant en cualquier pantalla. Arrastra, dibuja o difumina, y pulsa O (OCR) o Ctrl+C (copiar).",
    modal_zip: "Descargar ZIP con instalador",
    modal_sha: "Ver SHA-256",
    modal_close: "Cerrar"
  }
};

function currentLang() {
  const saved = localStorage.getItem("captureultra_lang");
  if (saved === "es" || saved === "en") return saved;
  return (navigator.language || "en").toLowerCase().startsWith("es") ? "es" : "en";
}

function applyLang(lang) {
  const dict = I18N[lang] || I18N.en;
  document.documentElement.lang = lang;
  document.title = dict.page_title;
  document.querySelectorAll("[data-i18n]").forEach(function (el) {
    const key = el.getAttribute("data-i18n");
    if (dict[key]) el.textContent = dict[key];
  });
  const toggleBtn = document.getElementById("lang-toggle");
  if (toggleBtn) {
    toggleBtn.textContent = lang === "es" ? "EN / ES" : "ES / EN";
  }
  configureSupportLinks(dict);
}

function configureSupportLinks(dict) {
  const hasStripe = typeof SITE_CONFIG.STRIPE_SUPPORT_URL === "string" && SITE_CONFIG.STRIPE_SUPPORT_URL.trim().length > 0;
  const noteEl = document.getElementById("support-note");
  document.querySelectorAll("[data-support-btn]").forEach(function (btn) {
    if (hasStripe) {
      btn.setAttribute("href", SITE_CONFIG.STRIPE_SUPPORT_URL);
      btn.setAttribute("target", "_blank");
      btn.setAttribute("rel", "noopener");
      btn.textContent = dict.support_btn_ready;
    } else {
      btn.setAttribute("href", "#support");
      btn.removeAttribute("target");
      btn.textContent = btn.id === "nav-support-btn" ? dict.nav_support : dict.support_btn_soon;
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
    img.src = "assets/preview-dark.png";
    btnDark.classList.add("is-active");
    btnLight.classList.remove("is-active");
  } else {
    img.src = "assets/preview-light.png";
    btnLight.classList.add("is-active");
    btnDark.classList.remove("is-active");
  }
}

function openDownloadModal() {
  const modal = document.getElementById("download-modal");
  if (modal) modal.classList.add("is-open");
}

function closeDownloadModal() {
  const modal = document.getElementById("download-modal");
  if (modal) modal.classList.remove("is-open");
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
    if (exeAsset && exeAsset.browser_download_url) {
      document.querySelectorAll("[data-download-exe]").forEach(function (a) {
        a.href = exeAsset.browser_download_url;
      });
    }
    if (zipAsset && zipAsset.browser_download_url) {
      const z = document.getElementById("modal-zip-link");
      if (z) z.href = zipAsset.browser_download_url;
    }
  } catch (e) {
    // Silent fallback when repo or release is not public yet
  }
}

document.addEventListener("DOMContentLoaded", function () {
  let activeLang = currentLang();
  applyLang(activeLang);

  const langBtn = document.getElementById("lang-toggle");
  if (langBtn) {
    langBtn.addEventListener("click", function () {
      activeLang = activeLang === "es" ? "en" : "es";
      localStorage.setItem("captureultra_lang", activeLang);
      applyLang(activeLang);
    });
  }

  const btnLight = document.getElementById("btn-light");
  const btnDark = document.getElementById("btn-dark");
  if (btnLight) btnLight.addEventListener("click", function () { setPreviewTheme("light"); });
  if (btnDark) btnDark.addEventListener("click", function () { setPreviewTheme("dark"); });

  document.querySelectorAll("[data-download-exe]").forEach(function (el) {
    el.href = SITE_CONFIG.DOWNLOAD_EXE_URL;
    el.addEventListener("click", function () {
      openDownloadModal();
    });
  });

  const zipLink = document.getElementById("modal-zip-link");
  if (zipLink) zipLink.href = SITE_CONFIG.DOWNLOAD_ZIP_URL;
  const shaLink = document.getElementById("modal-sha-link");
  if (shaLink) shaLink.href = SITE_CONFIG.SHA256_URL;
  document.querySelectorAll("[data-github-link]").forEach(function (el) {
    el.href = "https://github.com/" + SITE_CONFIG.GITHUB_REPO;
  });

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
  document.addEventListener("keydown", function (ev) {
    if (ev.key === "Escape") closeDownloadModal();
  });

  hydrateLatestRelease();
});

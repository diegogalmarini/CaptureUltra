// ============================================================
// CaptureUltra website runtime (captureultra.com)
// Reads localized copy from /i18n-runtime.js (window.CU_I18N)
// ============================================================
const CU_VER = (typeof window !== "undefined" && window.CU_VERSION) ? window.CU_VERSION : "1.3.0";

const SITE_CONFIG = {
  VERSION: CU_VER,
  GITHUB_REPO: "diegogalmarini/CaptureUltra",
  DOWNLOAD_EXE_URL: "https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v" + CU_VER + ".exe",
  DOWNLOAD_ZIP_URL: "https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v" + CU_VER + "-Windows-x64.zip",
  DOWNLOAD_MAC_URL: "https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v" + CU_VER + "-macOS-Universal.zip",
  DOWNLOAD_LINUX_DEB_URL: "https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v" + CU_VER + "-Linux-x64.deb",
  DOWNLOAD_LINUX_TAR_URL: "https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v" + CU_VER + "-Linux-x64.tar.gz",
  RELEASES_URL: "https://github.com/diegogalmarini/CaptureUltra/releases",
  SHA256_URL: "https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/SHA256SUMS.txt",
  CONTACT_EMAIL: "info@captureultra.com",
  WEB3FORMS_ACCESS_KEY: "c529810a-5bdf-49b1-8f4f-929cba9e440d",
  STRIPE_SUPPORT_URL: "https://buy.stripe.com/00weVffhHaHC5IU50J3Je00",
  GA4_MEASUREMENT_ID: "G-RDVX1P9TNQ"
};

const CHANGELOG_META = [
  { version: "v1.3.0", date: "2026-12-18" },
  { version: "v1.2.0", date: "2026-12-08" },
  { version: "v1.1.3", date: "2026-12-08" },
  { version: "v1.1.2", date: "2026-12-08" },
  { version: "v1.1.1", date: "2026-12-08" },
  { version: "v1.1.0", date: "2026-12-07" },
  { version: "v1.0.3", date: "2026-12-07" },
  { version: "v1.0.2", date: "2026-12-07" },
  { version: "v1.0.0", date: "2026-12-07" }
];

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

function getAllDicts() {
  return (typeof window !== "undefined" && window.CU_I18N) ? window.CU_I18N : {};
}

function currentLang() {
  const dicts = getAllDicts();
  const docLang = (document.documentElement.lang || "en").toLowerCase().slice(0, 2);
  if (dicts[docLang]) return docLang;
  return dicts.en ? "en" : Object.keys(dicts)[0] || "en";
}

function currentDict() {
  const dicts = getAllDicts();
  return dicts[currentLang()] || dicts.en || {};
}

function resolveVars(str) {
  return String(str || "").replace(/__VER__/g, SITE_CONFIG.VERSION);
}

function renderFeatureTab(idx) {
  const dict = currentDict();
  const list = Array.isArray(dict.tabs) ? dict.tabs : [];
  const item = list[idx] || list[0];
  if (!item) return;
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

function applyVersionLabels(ver) {
  const clean = String(ver || SITE_CONFIG.VERSION || "1.3.0").replace(/^v/i, "");
  SITE_CONFIG.VERSION = clean;
  document.querySelectorAll("[data-version-label]").forEach(function (el) {
    el.textContent = "v" + clean;
  });
}

function renderChangelogList() {
  const listEl = document.getElementById("changelog-list");
  if (!listEl) return;
  const dict = currentDict();
  const enDict = getAllDicts().en || dict;
  const map = dict.changelog || {};
  const fallbackMap = enDict.changelog || {};
  listEl.innerHTML = "";
  CHANGELOG_META.forEach(function (meta) {
    const lines = map[meta.version] || fallbackMap[meta.version] || [];
    if (!lines.length) return;
    const card = document.createElement("div");
    card.className = "changelog-entry";
    const row = document.createElement("div");
    row.className = "changelog-ver-row";
    const verEl = document.createElement("span");
    verEl.className = "changelog-ver";
    verEl.textContent = meta.version;
    const dateEl = document.createElement("span");
    dateEl.className = "changelog-date";
    dateEl.textContent = meta.date;
    row.appendChild(verEl);
    row.appendChild(dateEl);
    const ul = document.createElement("ul");
    ul.className = "changelog-items";
    lines.forEach(function (line) {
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
  renderChangelogList();
  const modal = document.getElementById("changelog-modal");
  if (modal) modal.classList.add("is-open");
  trackEvent("open_changelog", { version: SITE_CONFIG.VERSION, lang: currentLang() });
}

function closeChangelogModal() {
  const modal = document.getElementById("changelog-modal");
  if (modal) modal.classList.remove("is-open");
}

function configureSupportLinks() {
  const dict = currentDict();
  const hasStripe = typeof SITE_CONFIG.STRIPE_SUPPORT_URL === "string" && SITE_CONFIG.STRIPE_SUPPORT_URL.trim().length > 0;
  const noteEl = document.getElementById("support-note");
  document.querySelectorAll("[data-support-btn]").forEach(function (btn) {
    const isShort = btn.hasAttribute("data-support-short") || btn.id === "nav-support-btn";
    if (hasStripe) {
      btn.setAttribute("href", SITE_CONFIG.STRIPE_SUPPORT_URL);
      btn.setAttribute("target", "_blank");
      btn.setAttribute("rel", "noopener");
      btn.textContent = isShort ? (dict.nav_support || "Support") : (dict.support_btn_ready || "Support");
    } else {
      btn.setAttribute("href", "#support");
      btn.removeAttribute("target");
      btn.textContent = isShort ? (dict.nav_support || "Support") : (dict.support_btn_soon || "Support");
    }
  });
  if (noteEl && dict.support_note_ready) {
    noteEl.textContent = hasStripe ? dict.support_note_ready : dict.support_note_soon;
  }
}

function setPreviewTheme(theme) {
  const img = document.getElementById("preview-img");
  const btnLight = document.getElementById("btn-light");
  const btnDark = document.getElementById("btn-dark");
  if (!img || !btnLight || !btnDark) return;
  if (theme === "dark") {
    img.src = "/assets/preview-dark.png?v=8";
    btnDark.classList.add("is-active");
    btnLight.classList.remove("is-active");
  } else {
    img.src = "/assets/preview-light.png?v=8";
    btnLight.classList.add("is-active");
    btnDark.classList.remove("is-active");
  }
  trackEvent("preview_theme_switch", { theme: theme, lang: currentLang() });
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

function applyOsCopy(osKey) {
  window.__cuSelectedOs = osKey;
  const dict = currentDict();
  const metaEl = document.getElementById("hero-pill-meta");
  const dlBtn = document.getElementById("hero-dl-btn");
  const altEl = document.getElementById("hero-alt-link");
  if (metaEl && dlBtn) {
    if (osKey === "mac") {
      metaEl.textContent = dict.hero_pill_mac;
      dlBtn.textContent = dict.hero_dl_mac;
      if (altEl) {
        altEl.textContent = dict.hero_alt_mac;
        altEl.href = SITE_CONFIG.RELEASES_URL;
      }
    } else if (osKey === "linux") {
      metaEl.textContent = dict.hero_pill_linux;
      dlBtn.textContent = dict.hero_dl_linux;
      if (altEl) {
        altEl.textContent = dict.hero_alt_linux;
        altEl.href = SITE_CONFIG.DOWNLOAD_LINUX_TAR_URL;
      }
    } else {
      metaEl.textContent = dict.hero_pill_win;
      dlBtn.textContent = dict.hero_dl_win;
      if (altEl) {
        altEl.textContent = dict.hero_alt_win;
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
  const dict = currentDict();
  const key = osKey || detectVisitorOs();
  const titleEl = document.getElementById("modal-title-text");
  const introEl = document.getElementById("modal-intro-text");
  const s1 = document.getElementById("modal-step-1");
  const s2 = document.getElementById("modal-step-2");
  const s3 = document.getElementById("modal-step-3");

  const suffix = key === "mac" ? "_mac" : ((key === "linux" || key === "linux-tar") ? "_linux" : "_win");
  if (titleEl) titleEl.textContent = resolveVars(dict["modal_title" + suffix]);
  if (introEl) introEl.textContent = resolveVars(dict["modal_intro" + suffix]);
  if (s1) s1.textContent = resolveVars(dict["modal_s1" + suffix]);
  if (s2) s2.textContent = resolveVars(dict["modal_s2" + suffix]);
  if (s3) s3.textContent = resolveVars(dict["modal_s3" + suffix]);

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

async function handleSuggestionSubmit(ev) {
  ev.preventDefault();
  const dict = currentDict();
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
    setFormStatus(dict.sug_empty || "Please write your suggestion first.", true);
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
      "- Sent from captureultra.com (" + currentLang() + ")"
    ].filter(Boolean);
    const body = encodeURIComponent(bodyLines.join("\n"));
    window.location.href = "mailto:" + SITE_CONFIG.CONTACT_EMAIL + "?subject=" + subject + "&body=" + body;
    setFormStatus(dict.sug_ok_mail || "Opening email app...", false);
    return;
  }

  const prevText = submitBtn ? submitBtn.textContent : "";
  if (submitBtn) {
    submitBtn.disabled = true;
    submitBtn.textContent = dict.sug_sending || "Sending...";
  }
  try {
    const payload = {
      access_key: key,
      subject: "[CaptureUltra] " + typeLabel,
      from_name: "CaptureUltra Website",
      topic: typeLabel,
      language: currentLang(),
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
      setFormStatus(dict.sug_ok || "Thanks! Sent.", false);
      trackEvent("suggestion_submit", { topic: typeLabel, lang: currentLang() });
    } else {
      setFormStatus(dict.sug_err || "Could not send right now.", true);
    }
  } catch (e) {
    setFormStatus(dict.sug_err || "Could not send right now.", true);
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
    applyOsCopy(window.__cuSelectedOs || detectVisitorOs());
  } catch (e) {
    // Silent fallback
  }
}

document.addEventListener("DOMContentLoaded", function () {
  initGA4();
  let selectedOs = detectVisitorOs();
  applyVersionLabels(SITE_CONFIG.VERSION);
  configureSupportLinks();
  renderFeatureTab(0);
  renderChangelogList();
  applyOsCopy(selectedOs);

  const langBtn = document.getElementById("lang-toggle");
  const langDropdown = document.getElementById("lang-dropdown");
  const closeLangMenu = function () {
    if (!langBtn || !langDropdown) return;
    langBtn.setAttribute("aria-expanded", "false");
    langDropdown.classList.remove("is-open");
    langDropdown.hidden = true;
  };
  if (langBtn && langDropdown) {
    langBtn.addEventListener("click", function (ev) {
      ev.stopPropagation();
      const opening = !langDropdown.classList.contains("is-open");
      langBtn.setAttribute("aria-expanded", opening ? "true" : "false");
      langDropdown.classList.toggle("is-open", opening);
      langDropdown.hidden = !opening;
    });
    document.addEventListener("click", function (ev) {
      if (!langDropdown.contains(ev.target) && ev.target !== langBtn) {
        closeLangMenu();
      }
    });
  }
  document.querySelectorAll("[data-lang-choice]").forEach(function (link) {
    link.addEventListener("click", function () {
      const targetLang = link.getAttribute("data-lang-choice") || "en";
      localStorage.setItem("captureultra_lang", targetLang);
      trackEvent("lang_switch", { lang: targetLang, from: currentLang() });
    });
  });

  document.querySelectorAll("[data-os-tab]").forEach(function (tab) {
    tab.addEventListener("click", function () {
      selectedOs = tab.getAttribute("data-os-tab") || "win";
      applyOsCopy(selectedOs);
      trackEvent("os_tab_switch", { platform: selectedOs, lang: currentLang() });
    });
  });

  document.querySelectorAll(".tab-btn").forEach(function (btn) {
    btn.addEventListener("click", function () {
      const idx = Number(btn.getAttribute("data-tab")) || 0;
      renderFeatureTab(idx);
      trackEvent("feature_tab_click", { tab_index: idx, lang: currentLang() });
    });
  });

  const btnLight = document.getElementById("btn-light");
  const btnDark = document.getElementById("btn-dark");
  if (btnLight) btnLight.addEventListener("click", function () { setPreviewTheme("light"); });
  if (btnDark) btnDark.addEventListener("click", function () { setPreviewTheme("dark"); });

  document.querySelectorAll("[data-download-zip]").forEach(function (el) {
    el.href = getOsUrl(selectedOs);
    el.addEventListener("click", function () {
      trackEvent("download_zip", { platform: selectedOs, lang: currentLang() });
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
      trackEvent("download_exe", { platform: "windows_x64", lang: currentLang() });
    });
  }

  document.querySelectorAll("[data-support-btn]").forEach(function (btn) {
    btn.addEventListener("click", function () {
      trackEvent("support_stripe_click", { location: btn.id || "page", lang: currentLang() });
    });
  });

  const shaLink = document.getElementById("modal-sha-link");
  if (shaLink) shaLink.href = SITE_CONFIG.SHA256_URL;
  document.querySelectorAll("[data-github-link]").forEach(function (el) {
    el.href = "https://github.com/" + SITE_CONFIG.GITHUB_REPO;
  });

  const sugForm = document.getElementById("suggest-form");
  if (sugForm) {
    sugForm.addEventListener("submit", handleSuggestionSubmit);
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
      closeLangMenu();
      closeDownloadModal();
      closeChangelogModal();
      closeMobileMenu();
    }
  });

  hydrateLatestRelease();
});

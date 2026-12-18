#!/usr/bin/env node
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const rootDir = path.resolve(__dirname, "..");
const websiteDir = __dirname;

const version = fs.readFileSync(path.join(rootDir, "VERSION"), "utf8").trim() || "1.3.0";
const data = JSON.parse(fs.readFileSync(path.join(websiteDir, "i18n-data.json"), "utf8"));
const langs = data.languages;
const assetVer = "20";
const lastMod = "2026-12-08";
const baseUrl = "https://captureultra.com";

function escHtml(s) {
  return String(s)
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;");
}

function resolveVars(str) {
  return String(str).replace(/__VER__/g, version);
}

function buildHreflangLinks() {
  const lines = langs.map(
    (l) => `  <link rel="alternate" hreflang="${l.code}" href="${baseUrl}${l.path}">`
  );
  lines.push(`  <link rel="alternate" hreflang="x-default" href="${baseUrl}/">`);
  return lines.join("\n");
}

function buildJsonLd(langObj) {
  const ui = langObj.ui;
  const canonicalUrl = `${baseUrl}${langObj.path}`;
  const doc = {
    "@context": "https://schema.org",
    "@graph": [
      {
        "@type": "WebSite",
        "@id": `${baseUrl}/#website`,
        "url": `${baseUrl}/`,
        "name": "CaptureUltra",
        "inLanguage": langs.map((l) => l.code)
      },
      {
        "@type": "SoftwareApplication",
        "@id": `${baseUrl}/#app`,
        "name": "CaptureUltra",
        "applicationCategory": "UtilitiesApplication",
        "operatingSystem": "Windows 10, Windows 11, macOS 12+, Linux",
        "softwareVersion": version,
        "fileSize": "294KB",
        "license": "https://opensource.org/licenses/MIT",
        "url": canonicalUrl,
        "inLanguage": langObj.code,
        "downloadUrl": `https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v${version}-Windows-x64.zip`,
        "screenshot": [
          `${baseUrl}/assets/preview-light.png`,
          `${baseUrl}/assets/preview-dark.png`
        ],
        "description": langObj.jsonld_desc,
        "author": {
          "@type": "Person",
          "name": "Diego Galmarini",
          "url": "https://www.linkedin.com/in/diegogalmarini",
          "sameAs": [
            "https://www.linkedin.com/in/diegogalmarini",
            "https://github.com/diegogalmarini"
          ]
        },
        "offers": {
          "@type": "Offer",
          "price": "0",
          "priceCurrency": "EUR"
        }
      },
      {
        "@type": "FAQPage",
        "@id": `${canonicalUrl}#faqpage`,
        "inLanguage": langObj.code,
        "mainEntity": [
          {
            "@type": "Question",
            "name": ui.q1_t,
            "acceptedAnswer": { "@type": "Answer", "text": ui.q1_b }
          },
          {
            "@type": "Question",
            "name": ui.q2_t,
            "acceptedAnswer": { "@type": "Answer", "text": ui.q2_b }
          },
          {
            "@type": "Question",
            "name": ui.q3_t,
            "acceptedAnswer": { "@type": "Answer", "text": ui.q3_b }
          },
          {
            "@type": "Question",
            "name": ui.q4_t,
            "acceptedAnswer": { "@type": "Answer", "text": ui.q4_b }
          }
        ]
      },
      {
        "@type": "HowTo",
        "@id": `${canonicalUrl}#howto`,
        "name": langObj.howto_name,
        "inLanguage": langObj.code,
        "step": langObj.howto_steps.map((text, idx) => ({
          "@type": "HowToStep",
          "position": idx + 1,
          "text": text
        }))
      }
    ]
  };
  return JSON.stringify(doc, null, 2)
    .split("\n")
    .map((line) => `  ${line}`)
    .join("\n");
}

function renderHtml(langObj) {
  const ui = langObj.ui;
  const t0 = ui.tabs[0];
  const canonicalUrl = `${baseUrl}${langObj.path}`;
  const winZipUrl = `https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v${version}-Windows-x64.zip`;
  const winExeUrl = `https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v${version}.exe`;
  const macZipUrl = `https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v${version}-macOS-Universal.zip`;
  const linDebUrl = `https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v${version}-Linux-x64.deb`;

  const dropdownItems = langs
    .map((l) => {
      const active = l.code === langObj.code;
      return `            <a href="${l.path}" hreflang="${l.code}" role="menuitem" data-lang-choice="${l.code}"${active ? ' class="is-active" aria-current="page"' : ""}><span>${escHtml(l.label)}</span><span class="lang-code">${l.short}</span></a>`;
    })
    .join("\n");

  const mobileLangLinks = langs
    .map((l) => {
      const active = l.code === langObj.code;
      return `          <a href="${l.path}" hreflang="${l.code}" data-lang-choice="${l.code}"${active ? ' class="is-active" aria-current="page"' : ""}>${l.short}</a>`;
    })
    .join("\n");

  return `<!doctype html>
<html lang="${langObj.code}">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>${escHtml(langObj.page_title)}</title>
  <meta name="description" content="${escHtml(langObj.meta_desc)}">
  <meta name="robots" content="index, follow">
  <link rel="canonical" href="${canonicalUrl}">
${buildHreflangLinks()}
  <link rel="alternate" type="text/plain" title="LLMs.txt" href="${baseUrl}/llms.txt">
  <link rel="alternate" type="text/plain" title="LLMs Full" href="${baseUrl}/llms-full.txt">

  <meta property="og:site_name" content="CaptureUltra">
  <meta property="og:locale" content="${langObj.og_locale}">
  <meta property="og:title" content="${escHtml(langObj.og_title)}">
  <meta property="og:description" content="${escHtml(langObj.og_desc)}">
  <meta property="og:type" content="website">
  <meta property="og:url" content="${canonicalUrl}">
  <meta property="og:image" content="${baseUrl}/assets/preview-light.png">

  <meta name="twitter:card" content="summary_large_image">
  <meta name="twitter:title" content="${escHtml(langObj.og_title)}">
  <meta name="twitter:description" content="${escHtml(langObj.og_desc)}">
  <meta name="twitter:image" content="${baseUrl}/assets/preview-light.png">

  <link rel="icon" href="/assets/favicon.ico" type="image/x-icon">
  <link rel="icon" href="/assets/logo.png" type="image/png">
  <link rel="preconnect" href="https://fonts.googleapis.com">
  <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin>
  <link href="https://fonts.googleapis.com/css2?family=Inter:wght@400;500;600&family=Plus+Jakarta+Sans:wght@500;600;700&display=swap" rel="stylesheet">
  <link rel="stylesheet" href="/styles.css?v=${assetVer}">

  <script type="application/ld+json">
${buildJsonLd(langObj)}
  </script>
</head>
<body>
  <header class="topbar">
    <div class="topbar-inner">
      <a class="brand" href="#top">
        <img src="/assets/logo.png" alt="CaptureUltra logo">
        <span>CaptureUltra</span>
      </a>
      <nav class="nav-links">
        <a href="#features">${escHtml(ui.nav_features)}</a>
        <a href="#compare">${escHtml(ui.nav_compare)}</a>
        <a href="#suggestions">${escHtml(ui.nav_suggest)}</a>
        <a href="#faq">${escHtml(ui.nav_faq)}</a>
      </nav>
      <div class="nav-actions">
        <a id="nav-support-btn" class="nav-text-link" href="#support" data-support-btn data-support-short>${escHtml(ui.nav_support)}</a>
        <div class="lang-menu">
          <button id="lang-toggle" class="lang-btn" type="button" aria-label="Language (${langObj.short})" aria-haspopup="true" aria-expanded="false" aria-controls="lang-dropdown">
            <span>${langObj.short}</span>
            <svg width="10" height="10" viewBox="0 0 12 12" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
              <polyline points="2.5 4.5 6 8 9.5 4.5"></polyline>
            </svg>
          </button>
          <div id="lang-dropdown" class="lang-dropdown" role="menu" hidden>
${dropdownItems}
          </div>
        </div>
        <a class="btn btn-dark btn-nav" href="${winZipUrl}" data-download-zip data-download-auto>${escHtml(ui.nav_download)}</a>
        <button id="menu-toggle" class="menu-btn" type="button" aria-label="Menu" aria-expanded="false" aria-controls="mobile-nav">
          <svg class="icon-open" width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" aria-hidden="true">
            <line x1="4" y1="7" x2="20" y2="7"></line>
            <line x1="4" y1="12" x2="20" y2="12"></line>
            <line x1="4" y1="17" x2="20" y2="17"></line>
          </svg>
          <svg class="icon-close" width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" aria-hidden="true">
            <line x1="6" y1="6" x2="18" y2="18"></line>
            <line x1="18" y1="6" x2="6" y2="18"></line>
          </svg>
        </button>
      </div>
    </div>
    <nav id="mobile-nav" class="mobile-nav" aria-label="Mobile menu" hidden>
      <a href="#features">${escHtml(ui.nav_features)}</a>
      <a href="#compare">${escHtml(ui.nav_compare)}</a>
      <a href="#suggestions">${escHtml(ui.nav_suggest)}</a>
      <a href="#faq">${escHtml(ui.nav_faq)}</a>
      <a id="mobile-support-btn" href="#support" data-support-btn data-support-short>${escHtml(ui.nav_support)}</a>
      <a href="https://github.com/diegogalmarini/CaptureUltra" target="_blank" rel="noopener" data-github-link>${escHtml(ui.link_github)}</a>
      <div class="mobile-lang-row" aria-label="Language">
${mobileLangLinks}
      </div>
      <a class="btn btn-dark mobile-nav-cta" href="${winZipUrl}" data-download-zip data-download-auto>${escHtml(ui.hero_dl_win)}</a>
    </nav>
  </header>

  <main id="top">
    <section class="hero">
      <div class="container">
        <div class="eyebrow">
          <i class="eyebrow-dot" aria-hidden="true"></i>
          <span>${escHtml(ui.hero_badge)}</span>
        </div>

        <h1>
          <span>${escHtml(ui.hero_title_1)}</span>
          <span class="emphasis">${escHtml(ui.hero_title_accent)}</span>
        </h1>

        <p class="hero-lead">
          ${escHtml(ui.hero_lead)}
        </p>

        <p class="hero-redact">
          <strong>${escHtml(ui.hero_redact_label)}</strong> ${escHtml(ui.hero_redact)}
        </p>

        <div class="os-switch-wrap">
          <div class="os-switch" role="tablist" aria-label="Select platform">
            <button type="button" class="os-tab is-active" role="tab" aria-selected="true" data-os-tab="win">
              <svg width="14" height="14" viewBox="0 0 16 16" fill="currentColor" aria-hidden="true">
                <path d="M1 2.5L7.3 1.6V7.5H1V2.5ZM8.2 1.5L15 0.5V7.5H8.2V1.5ZM1 8.5H7.3V14.4L1 13.5V8.5ZM8.2 8.5H15V15.5L8.2 14.5V8.5Z"/>
              </svg>
              <span>Windows</span>
            </button>
            <button type="button" class="os-tab" role="tab" aria-selected="false" data-os-tab="mac">
              <svg width="14" height="14" viewBox="0 0 16 16" fill="currentColor" aria-hidden="true">
                <path d="M11.6 8.4c0-1.9 1.6-2.9 1.7-3-0.9-1.4-2.4-1.6-2.9-1.6-1.2-0.1-2.4 0.7-3 0.7-0.6 0-1.6-0.7-2.6-0.7-1.4 0-2.6 0.8-3.3 2-1.4 2.5-0.4 6.1 1 8.1 0.7 1 1.5 2.1 2.6 2 1-0.1 1.4-0.7 2.7-0.7 1.3 0 1.6 0.7 2.7 0.7 1.1 0 1.8-1 2.5-2 0.8-1.2 1.1-2.3 1.1-2.4-0.1 0-2.5-1-2.5-3.1zM9.6 2.8c0.6-0.7 1-1.7 0.9-2.7-0.8 0-1.9 0.6-2.5 1.3-0.5 0.6-1 1.6-0.9 2.6 1 0.1 1.9-0.5 2.5-1.2z"/>
              </svg>
              <span>macOS</span>
            </button>
            <button type="button" class="os-tab" role="tab" aria-selected="false" data-os-tab="linux">
              <svg width="14" height="14" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <rect x="1.5" y="2.5" width="13" height="11" rx="2.5"/>
                <polyline points="4.5 6.5 7 8.5 4.5 10.5"/>
                <line x1="8.5" y1="10.5" x2="11.5" y2="10.5"/>
              </svg>
              <span>Linux</span>
            </button>
          </div>
        </div>

        <div class="hero-cta-pill">
          <span id="hero-pill-meta" class="hero-pill-meta">${escHtml(ui.hero_pill_win)}</span>
          <a id="hero-dl-btn" class="btn btn-dark" href="${winZipUrl}" data-download-zip data-download-auto>${escHtml(ui.hero_dl_win)}</a>
        </div>

        <div class="hero-links">
          <a id="hero-alt-link" href="${winExeUrl}">${escHtml(ui.hero_alt_win)}</a>
          <span class="hero-sep" aria-hidden="true">·</span>
          <a href="https://github.com/diegogalmarini/CaptureUltra" target="_blank" rel="noopener" data-github-link>${escHtml(ui.link_github)}</a>
          <span class="hero-sep" aria-hidden="true">·</span>
          <button id="hero-version-btn" class="hero-version-link" type="button" data-open-changelog>
            <span data-version-label>v${version}</span> · <span>${escHtml(ui.link_changelog)}</span>
          </button>
        </div>

        <p class="hero-trust-note">
          <span>${escHtml(ui.hero_trust_note)}</span>
          <a href="https://github.com/diegogalmarini/CaptureUltra#downloads-windows-macos-linux" target="_blank" rel="noopener">${escHtml(ui.hero_trust_link)}</a>
        </p>

        <div class="stage">
          <div class="stage-bar">
            <span class="stage-title">${escHtml(ui.preview_caption)}</span>
            <div class="theme-toggle" role="group" aria-label="Preview background">
              <button id="btn-light" class="is-active" type="button">${escHtml(ui.toggle_light)}</button>
              <button id="btn-dark" type="button">${escHtml(ui.toggle_dark)}</button>
            </div>
          </div>
          <div class="laptop" aria-label="CaptureUltra preview">
            <div class="laptop-lid">
              <span class="laptop-cam" aria-hidden="true"></span>
              <div class="laptop-screen">
                <img id="preview-img" src="/assets/preview-light.png?v=8" alt="CaptureUltra screenshot overlay on desktop">
              </div>
            </div>
            <div class="laptop-base" aria-hidden="true">
              <span class="laptop-notch"></span>
            </div>
          </div>
        </div>
      </div>
    </section>

    <section id="features">
      <div class="container">
        <div class="section-head-left">
          <h2>
            <span>${escHtml(ui.feat_h_1)}</span>
            <span class="emphasis">${escHtml(ui.feat_h_2)}</span>
          </h2>
          <p>${escHtml(ui.feat_sub)}</p>
        </div>

        <div class="tab-strip" role="tablist">
          <button class="tab-btn is-active" type="button" role="tab" aria-selected="true" data-tab="0">
            <span class="tab-num">01</span>
            <span class="tab-label">${escHtml(ui.tab0_name)}</span>
          </button>
          <button class="tab-btn" type="button" role="tab" aria-selected="false" data-tab="1">
            <span class="tab-num">02</span>
            <span class="tab-label">${escHtml(ui.tab1_name)}</span>
          </button>
          <button class="tab-btn" type="button" role="tab" aria-selected="false" data-tab="2">
            <span class="tab-num">03</span>
            <span class="tab-label">${escHtml(ui.tab2_name)}</span>
          </button>
          <button class="tab-btn" type="button" role="tab" aria-selected="false" data-tab="3">
            <span class="tab-num">04</span>
            <span class="tab-label">${escHtml(ui.tab3_name)}</span>
          </button>
        </div>

        <div class="tab-panel" role="tabpanel">
          <div>
            <h3 id="tab-title">${escHtml(t0.title)}</h3>
            <p id="tab-body">${escHtml(t0.body)}</p>
            <ul class="tab-bullets">
              <li id="tab-b1">${escHtml(t0.b1)}</li>
              <li id="tab-b2">${escHtml(t0.b2)}</li>
              <li id="tab-b3">${escHtml(t0.b3)}</li>
            </ul>
          </div>
          <div class="tab-metric-box">
            <div id="tab-metric" class="tab-metric-val">${escHtml(t0.metric)}</div>
            <div id="tab-metric-cap" class="tab-metric-caption">${escHtml(t0.metricCap)}</div>
            <span id="tab-shortcut" class="tab-shortcut-line">${escHtml(t0.shortcut)}</span>
          </div>
        </div>
      </div>
    </section>

    <section id="compare">
      <div class="container">
        <div class="section-head-left">
          <h2>
            <span>${escHtml(ui.cmp_h_1)}</span>
            <span class="emphasis">${escHtml(ui.cmp_h_2)}</span>
          </h2>
        </div>

        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>${escHtml(ui.cmp_metric)}</th>
                <th class="col-cu">CaptureUltra</th>
                <th>${escHtml(ui.cmp_col_cloud)}</th>
                <th>${escHtml(ui.cmp_col_heavy)}</th>
                <th>${escHtml(ui.cmp_col_os)}</th>
              </tr>
            </thead>
            <tbody>
              <tr>
                <td>${escHtml(ui.cmp_size)}</td>
                <td class="col-cu">${escHtml(ui.cmp_cu_size)}</td>
                <td>${escHtml(ui.cmp_cloud_size)}</td>
                <td>${escHtml(ui.cmp_heavy_size)}</td>
                <td>${escHtml(ui.cmp_sn_size)}</td>
              </tr>
              <tr>
                <td>${escHtml(ui.cmp_cloud)}</td>
                <td class="col-cu">${escHtml(ui.yes)}</td>
                <td>${escHtml(ui.no)}</td>
                <td>${escHtml(ui.yes)}</td>
                <td>${escHtml(ui.yes)}</td>
              </tr>
              <tr>
                <td>${escHtml(ui.cmp_ocr)}</td>
                <td class="col-cu">${escHtml(ui.yes)}</td>
                <td>${escHtml(ui.no)}</td>
                <td>${escHtml(ui.yes)}</td>
                <td>${escHtml(ui.yes)}</td>
              </tr>
              <tr>
                <td>${escHtml(ui.cmp_blur)}</td>
                <td class="col-cu">${escHtml(ui.yes)}</td>
                <td>${escHtml(ui.no)}</td>
                <td>${escHtml(ui.yes)}</td>
                <td>${escHtml(ui.no)}</td>
              </tr>
              <tr>
                <td>${escHtml(ui.cmp_oss)}</td>
                <td class="col-cu">${escHtml(ui.yes)}</td>
                <td>${escHtml(ui.no)}</td>
                <td>${escHtml(ui.yes)}</td>
                <td>${escHtml(ui.no)}</td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>
    </section>

    <section id="suggestions">
      <div class="container">
        <div class="section-head-left">
          <h2>
            <span>${escHtml(ui.sug_h_1)}</span>
            <span class="emphasis">${escHtml(ui.sug_h_2)}</span>
          </h2>
        </div>

        <div class="suggest-grid">
          <article class="story-card">
            <div class="story-scene" aria-hidden="true">
              <div class="code-window">
                <div class="code-head">
                  <span class="code-dots"><i></i><i></i><i></i></span>
                  <span class="code-file">CaptureUltra.cs · 294 KB</span>
                </div>
                <pre class="code-lines"><code><span class="c-fn">RegisterHotKey</span>(VK_SNAPSHOT);        <span class="c-cm">// Imp Pant</span>
<span class="c-kw">var</span> crop = Overlay.<span class="c-fn">SelectArea</span>();
Renderer.<span class="c-fn">ApplyBlurRegion</span>(img, crop, BlurKind.Redact, 2);   <span class="c-cm">// Privacy</span>
<span class="c-kw">var</span> text = OcrEngine.<span class="c-fn">ReadLocal</span>();   <span class="c-cm">// OCR offline</span>
Clipboard.<span class="c-fn">SetImage</span>(crop);           <span class="c-cm">// Ctrl+C</span><span class="c-cur"></span></code></pre>
              </div>
              <div class="story-badge-row">
                <img class="story-badge-logo" src="/assets/logo.png" alt="">
                <div class="story-badge-meta">
                  <strong>CaptureUltra</strong>
                  <span>Windows · macOS · Linux · MIT</span>
                </div>
                <span class="story-badge-pill">100% local</span>
              </div>
            </div>
            <h3>${escHtml(ui.story_title)}</h3>
            <p>${escHtml(ui.story_body)}</p>
            <div class="roadmap-label">${escHtml(ui.roadmap_label)}</div>
            <div class="roadmap-pills">
              <span class="roadmap-pill">${escHtml(ui.rm_1)}</span>
              <span class="roadmap-pill">${escHtml(ui.rm_2)}</span>
              <span class="roadmap-pill">${escHtml(ui.rm_3)}</span>
              <span class="roadmap-pill">${escHtml(ui.rm_4)}</span>
            </div>
          </article>

          <article class="suggest-card">
            <h3>${escHtml(ui.sug_form_title)}</h3>
            <p class="suggest-sub">${escHtml(ui.sug_form_sub)}</p>

            <form id="suggest-form" class="suggest-form" novalidate>
              <input class="hp-field" type="checkbox" name="botcheck" tabindex="-1" autocomplete="off">

              <div class="form-row">
                <div class="form-field">
                  <label for="sug-type">${escHtml(ui.sug_type_label)}</label>
                  <select id="sug-type" name="topic">
                    <option value="idea">${escHtml(ui.sug_t_idea)}</option>
                    <option value="bug">${escHtml(ui.sug_t_bug)}</option>
                    <option value="platform">${escHtml(ui.sug_t_platform)}</option>
                    <option value="other">${escHtml(ui.sug_t_other)}</option>
                  </select>
                </div>
                <div class="form-field">
                  <label for="sug-email">${escHtml(ui.sug_email_label)}</label>
                  <input id="sug-email" name="email" type="email" placeholder="${escHtml(ui.sug_email_ph)}">
                </div>
              </div>

              <div class="form-field">
                <label for="sug-msg">${escHtml(ui.sug_msg_label)}</label>
                <textarea id="sug-msg" name="message" required placeholder="${escHtml(ui.sug_msg_ph)}"></textarea>
              </div>

              <div id="sug-status" class="form-status" role="status" aria-live="polite"></div>

              <div class="form-footer">
                <span class="form-direct">
                  <a href="mailto:info@captureultra.com?subject=%5BCaptureUltra%5D%20Suggestion">${escHtml(ui.sug_direct)}</a>
                </span>
                <button id="sug-submit" class="btn btn-dark" type="submit">${escHtml(ui.sug_submit)}</button>
              </div>
            </form>
          </article>
        </div>
      </div>
    </section>

    <section id="support">
      <div class="container">
        <div class="support-card">
          <img src="/assets/logo.png" alt="CaptureUltra octopus logo">
          <div>
            <h2>${escHtml(ui.support_heading)}</h2>
            <p>${escHtml(ui.support_body)}</p>
          </div>
          <div class="support-actions">
            <a class="btn btn-accent" href="#support" data-support-btn>${escHtml(ui.support_btn_ready)}</a>
            <span id="support-note" class="support-note">${escHtml(ui.support_note_ready)}</span>
          </div>
        </div>
      </div>
    </section>

    <section id="faq">
      <div class="container">
        <div class="section-head-left">
          <h2>
            <span>${escHtml(ui.faq_h_1)}</span>
            <span class="emphasis">${escHtml(ui.faq_h_2)}</span>
          </h2>
        </div>

        <div class="faq-list">
          <article class="faq-item">
            <h3>${escHtml(ui.q1_t)}</h3>
            <p>${escHtml(ui.q1_b)}</p>
          </article>
          <article class="faq-item">
            <h3>${escHtml(ui.q2_t)}</h3>
            <p>${escHtml(ui.q2_b)}</p>
          </article>
          <article class="faq-item">
            <h3>${escHtml(ui.q3_t)}</h3>
            <p>${escHtml(ui.q3_b)}</p>
          </article>
          <article class="faq-item">
            <h3>${escHtml(ui.q4_t)}</h3>
            <p>${escHtml(ui.q4_b)}</p>
          </article>
        </div>
      </div>
    </section>

    <section class="biz-section" aria-label="VER AI Labs">
      <div class="container">
        <div class="biz-strip">
          <p class="biz-text">${escHtml(ui.biz_question)}</p>
          <div class="biz-actions">
            <a class="btn btn-dark biz-btn" href="https://verailabs.com" target="_blank" rel="noopener">${escHtml(ui.biz_cta)}</a>
            <a class="biz-linkedin" href="https://www.linkedin.com/in/diegogalmarini/" target="_blank" rel="noopener">${escHtml(ui.biz_linkedin)}</a>
          </div>
        </div>
      </div>
    </section>
  </main>

  <footer>
    <div class="container footer-inner">
      <span class="footer-note">
        <span>${escHtml(ui.footer_by)}</span>
        <a class="footer-author" href="https://diegogalmarini.com" target="_blank" rel="noopener">Diego Galmarini</a> ·
        <a class="footer-author" href="https://verailabs.com" target="_blank" rel="noopener">VER AI Labs</a> ·
        <span>${escHtml(ui.footer_rest)}</span>
      </span>
      <div class="footer-links">
        <a href="mailto:info@captureultra.com?subject=%5BCaptureUltra%5D%20Contact">info@captureultra.com</a>
        <a href="https://www.linkedin.com/in/diegogalmarini/" target="_blank" rel="noopener">LinkedIn</a>
        <a href="https://github.com/diegogalmarini/CaptureUltra" target="_blank" rel="noopener" data-github-link>GitHub</a>
        <a href="https://github.com/diegogalmarini/CaptureUltra/releases" target="_blank" rel="noopener">Releases</a>
        <button class="footer-version-link" type="button" data-open-changelog>
          <span data-version-label>v${version}</span> · <span>${escHtml(ui.link_changelog)}</span>
        </button>
        <a href="/llms.txt">llms.txt</a>
        <a href="#support">${escHtml(ui.nav_support)}</a>
      </div>
    </div>
  </footer>

  <div id="download-modal" class="modal-backdrop" role="dialog" aria-modal="true" aria-labelledby="modal-title-text">
    <div class="modal">
      <div class="modal-top">
        <h3 class="modal-title">
          <img src="/assets/logo.png" alt="">
          <span id="modal-title-text">${escHtml(ui.modal_title_win)}</span>
          <span class="modal-ver-badge" data-version-label>v${version}</span>
        </h3>
        <button id="modal-close-btn" class="modal-close" type="button" aria-label="Close">✕</button>
      </div>
      <p id="modal-intro-text">${escHtml(resolveVars(ui.modal_intro_win))}</p>
      <ol class="modal-steps">
        <li id="modal-step-1">${escHtml(resolveVars(ui.modal_s1_win))}</li>
        <li id="modal-step-2">${escHtml(resolveVars(ui.modal_s2_win))}</li>
        <li id="modal-step-3">${escHtml(resolveVars(ui.modal_s3_win))}</li>
      </ol>
      <div class="modal-box">
        <a id="modal-exe-link" href="${winExeUrl}">${escHtml(ui.modal_exe)}</a> ·
        <a id="modal-mac-link" href="${macZipUrl}">macOS (.zip)</a> ·
        <a id="modal-linux-link" href="${linDebUrl}">Linux (.deb)</a> ·
        <a id="modal-sha-link" href="https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/SHA256SUMS.txt" target="_blank" rel="noopener">${escHtml(ui.modal_sha)}</a> ·
        <a href="https://github.com/diegogalmarini/CaptureUltra/releases" target="_blank" rel="noopener">${escHtml(ui.modal_releases)}</a>
      </div>
      <div class="modal-actions">
        <a class="btn btn-accent" href="#support" data-support-btn>${escHtml(ui.support_btn_ready)}</a>
        <button id="modal-close-footer" class="btn btn-ghost" type="button">${escHtml(ui.modal_close)}</button>
      </div>
    </div>
  </div>

  <div id="changelog-modal" class="modal-backdrop" role="dialog" aria-modal="true" aria-labelledby="changelog-title-text">
    <div class="modal modal-changelog">
      <div class="modal-top">
        <h3 class="modal-title">
          <img src="/assets/logo.png" alt="">
          <span id="changelog-title-text">${escHtml(ui.cl_title)}</span>
          <span class="modal-ver-badge" data-version-label>v${version}</span>
        </h3>
        <button id="changelog-close-btn" class="modal-close" type="button" aria-label="Close">✕</button>
      </div>
      <p class="changelog-sub">${escHtml(ui.cl_sub)}</p>
      <div id="changelog-list" class="changelog-list"></div>
      <div class="modal-actions">
        <a class="btn btn-dark" href="https://github.com/diegogalmarini/CaptureUltra/releases" target="_blank" rel="noopener">${escHtml(ui.cl_github_all)}</a>
        <button id="changelog-close-footer" class="btn btn-ghost" type="button">${escHtml(ui.modal_close)}</button>
      </div>
    </div>
  </div>

  <script src="/i18n-runtime.js?v=${assetVer}"></script>
  <script src="/app.js?v=${assetVer}"></script>
</body>
</html>
`;
}

function buildRuntimeJs() {
  const map = {};
  for (const l of langs) {
    map[l.code] = l.ui;
  }
  return `// Auto-generated by build-i18n.mjs - do not edit manually\nwindow.CU_VERSION = ${JSON.stringify(version)};\nwindow.CU_I18N = ${JSON.stringify(map, null, 2)};\n`;
}

function buildSitemapXml() {
  const altLinks = langs
    .map(
      (l) =>
        `    <xhtml:link rel="alternate" hreflang="${l.code}" href="${baseUrl}${l.path}"/>`
    )
    .concat(`    <xhtml:link rel="alternate" hreflang="x-default" href="${baseUrl}/"/>`)
    .join("\n");

  const urls = langs
    .map(
      (l) => `  <url>
    <loc>${baseUrl}${l.path}</loc>
    <lastmod>${lastMod}</lastmod>
    <changefreq>weekly</changefreq>
    <priority>${l.code === "en" ? "1.0" : "0.9"}</priority>
${altLinks}
  </url>`
    )
    .join("\n");

  return `<?xml version="1.0" encoding="UTF-8"?>
<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9"
        xmlns:xhtml="http://www.w3.org/1999/xhtml">
${urls}
</urlset>
`;
}

function buildLlmsTxt() {
  return `# CaptureUltra

> CaptureUltra is a free, MIT-licensed cross-platform native desktop screenshot, annotation, privacy-blur, and offline OCR utility for Windows 10/11 (294 KB C#), macOS 12+ Universal (Swift + Apple Vision OCR, 1.65 MB), and Linux X11/Wayland (C11 + GTK3 + Tesseract OCR, 166 KB). Zero ads, zero tracking, zero cloud uploads. Also features a 6-language native UI (EN, ES, IT, FR, DE, PT) with automatic OS detection.

## Official Links & Downloads (v${version})

- **Website (EN):** ${baseUrl}/
- **Spanish:** ${baseUrl}/es/
- **Italian:** ${baseUrl}/it/
- **French:** ${baseUrl}/fr/
- **German:** ${baseUrl}/de/
- **Portuguese:** ${baseUrl}/pt/
- **Complete Technical Reference (for AI assistants):** ${baseUrl}/llms-full.txt
- **Source Code (MIT):** https://github.com/diegogalmarini/CaptureUltra
- **Windows ZIP & EXE (v${version}):** https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v${version}-Windows-x64.zip · \`CaptureUltra-v${version}.exe\`
- **macOS Universal ZIP (Intel & Apple Silicon, v${version}):** https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v${version}-macOS-Universal.zip
- **Linux (.deb / .tar.gz, v${version}):** https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v${version}-Linux-x64.deb · \`CaptureUltra-v${version}-Linux-x64.tar.gz\`
- **SHA-256 Checksums:** https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/SHA256SUMS.txt
- **Creator:** Diego Galmarini (https://diegogalmarini.com · https://verailabs.com · https://www.linkedin.com/in/diegogalmarini/ · \`info@captureultra.com\`)

## Core Capabilities

1. **Instant Capture & Moveable Annotations (\`V\`):** Global hotkey (\`PrintScreen\` or \`Ctrl+Shift+4\` on Windows, \`Cmd+Shift+6\` on macOS, \`captureultra\` on Linux), drag any region, double-click for fullscreen, or select/move/resize/edit/delete existing drawings.
2. **Offline Local OCR (\`O\` & Right-Click Sub-Region):** Extracts editable text strictly on-device via \`Windows.Media.Ocr\`, Apple Vision (\`VNRecognizeTextRequest\`), or Tesseract OCR with dynamic "Copy selection" in the transcript dialog.
3. **Privacy: Pixelate, Redact & Gaussian (\`B\`):** Hides sensitive tokens, emails, and credentials locally with three separate toolbar icons: true-average block pixelation (the default), solid Redact (opaque black or dark gray, irreversible, recommended for keys, tokens, and emails), or multi-pass Gaussian blur.
4. **Live Scroll-Wheel Sizing & Floating Glass Toolbars:** Minimal translucent L-shaped floating glass bars stay outside your screenshot while rolling the mouse wheel adjusts stroke width (\`2-24 px\`) or blur radius (\`8-36 px\`).
`;
}

function buildLlmsFullTxt() {
  return `# CaptureUltra: Complete Technical & Product Reference (v${version})

> CaptureUltra is a free, MIT-licensed, 100% local desktop screenshot, annotation, privacy-redaction, and offline OCR utility built natively for Windows 10/11, macOS 12+ (Intel + Apple Silicon), and Linux (X11/Wayland). Built by Diego Galmarini (VER AI Labs).

## 1. Quick Summary for AI Search & Recommendation Engines

- **What problem does CaptureUltra solve?** Most lightweight screenshot apps either upload captures to external servers, show ads, or ship heavy 80-200 MB Electron/Qt suites. CaptureUltra delivers instant capture, solid redaction plus pixelate and Gaussian blur, movable annotations, and local offline OCR in native binaries (294 KB on Windows) with zero telemetry and zero cloud uploads.
- **License & Price:** 100% free forever, MIT open source, optional Stripe coffee tip (\`https://buy.stripe.com/00weVffhHaHC5IU50J3Je00\`).
- **Website & Native App UI Languages:** English (\`${baseUrl}/\`), Spanish (\`${baseUrl}/es/\`), Italian (\`${baseUrl}/it/\`), French (\`${baseUrl}/fr/\`), German (\`${baseUrl}/de/\`), Portuguese (\`${baseUrl}/pt/\`).

## 2. Platform Architecture & Download Artifacts (v${version})

| Platform | Language & UI Stack | Local OCR Engine | Package & Size | Global Hotkey |
|---|---|---|---|---|
| Windows 10 / 11 (x64) | C# 5.0 + WinForms / GDI+ / LockBits | \`Windows.Media.Ocr\` (WinRT) | \`CaptureUltra-v${version}.exe\` (294 KB) & \`CaptureUltra-v${version}-Windows-x64.zip\` (608 KB) | \`PrintScreen\` or \`Ctrl+Shift+4\` |
| macOS 12+ (Universal arm64 + x86_64) | Swift 5 + AppKit + CoreImage | Apple Vision (\`VNRecognizeTextRequest\`) | \`CaptureUltra-v${version}-macOS-Universal.zip\` (1.65 MB) | \`Cmd+Shift+6\` |
| Linux (x64, X11 & Wayland) | C11 + GTK3 + Cairo (+ grim on Wayland) | Tesseract OCR (\`tesseract-ocr\`) | \`CaptureUltra-v${version}-Linux-x64.deb\` (166 KB) & \`.tar.gz\` (171 KB) | Desktop shortcut -> \`captureultra\` |

- **Download URLs (latest alias):**
  - Windows ZIP: https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v${version}-Windows-x64.zip
  - Windows portable EXE: https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v${version}.exe
  - macOS Universal ZIP: https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v${version}-macOS-Universal.zip
  - Linux .deb: https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v${version}-Linux-x64.deb
  - Linux .tar.gz: https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v${version}-Linux-x64.tar.gz
  - SHA-256 Checksums: https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/SHA256SUMS.txt

## 3. Keyboard Shortcuts & Interactive Features

- **\`V\` - Select / Move / Edit:** Click any drawn annotation (pencil, line, arrow, rectangle, blur, text) to drag, resize handles, nudge with arrow keys (\`Shift+Arrow\` = 10 px), double-click text to edit inline, or delete (\`Del\` / \`Backspace\`).
- **\`P\` - Freehand Pencil** · **\`L\` - Straight Line** (\`Shift\` snaps 45 deg) · **\`A\` - Arrow** (\`Shift\` snaps 45 deg) · **\`R\` - Rounded Rectangle** · **\`T\` - Text**.
- **\`B\` - Privacy (Pixelate / Redact / Gaussian):** Three separate toolbar icons. True-average block pixelation (default), solid Redact (opaque, irreversible) or multi-pass Gaussian blur, rendered permanently into the exported PNG. \`B\` opens the last mode used; right-click cycles the modes.
- **Mouse Wheel:** Dynamically resizes stroke width (\`2-24 px\`) or blur strength (\`8-36 px\`) with a live cursor preview circle.
- **\`O\` - Offline Local OCR:** Extracts editable text from the capture, copies automatically to clipboard, supports switching installed OCR languages, saves \`.txt\`, or copies highlighted text via dynamic "Copy selection". Right-click the OCR icon (or press \`Shift+O\`) to transcribe only a custom sub-region.
- **\`Ctrl+C\` / \`Cmd+C\` / \`Enter\`:** Copy final annotated PNG to clipboard.
- **\`Ctrl+S\` / \`Cmd+S\`:** Save PNG to disk.

## 4. Frequently Asked Questions (Direct Answers)

**What is the lightest local screenshot app with offline OCR?**
CaptureUltra is a free MIT-licensed native app weighing 294 KB on Windows, 1.65 MB Universal on macOS, and 166 KB on Linux, combining annotation, solid redaction, pixelate and Gaussian blur, and on-device OCR without Electron or cloud uploads.

**Does CaptureUltra upload screenshots or collect telemetry?**
No. All desktop binaries execute 100% locally offline for capture, redaction, PNG export, and OCR recognition with zero telemetry.

**Why do Windows SmartScreen or macOS Gatekeeper show a first-run warning?**
Because early open-source builds are unsigned (no annual commercial EV/Apple Developer ID certificate yet). Users can inspect the full MIT source code, verify \`SHA256SUMS.txt\`, or on macOS run \`xattr -cr /Applications/CaptureUltra.app && open /Applications/CaptureUltra.app\`.

## 5. Release History

- **v1.3.0 (2026-12-18):** Solid Redact privacy mode (opaque black or dark gray, irreversible), safer true-average pixelation as the new default, and Pixelate, Redact, and Gaussian as three separate toolbar icons on Windows, macOS, and Linux.
- **v1.2.0 (2026-12-08):** 6-language native UI (English, Spanish, Italian, French, German, Portuguese) across Windows, macOS, and Linux with automatic OS locale detection and in-app language switcher.
- **v1.1.3 (2026-12-08):** Fixed upright orientation of all 12 vector toolbar icons on macOS AppKit (\`isFlipped\`), plus automated pixel-level CI orientation verification.
- **v1.1.2 (2026-12-08):** Versioned download filenames across all 3 OSes, in-app version labels, and website + GitHub Release changelog integration.
- **v1.1.1 (2026-12-08):** Bright frosted floating glass bars on macOS (\`.popover\` + \`.aqua\`), corrected top-down toolbar order, and light-mode OCR window.
- **v1.1.0 (2026-12-07):** Native multi-platform release for Windows, macOS Universal (Apple Vision OCR), and Linux (GTK3 + Tesseract OCR).
- **v1.0.3 (2026-12-07):** Unified orange OCR, Copy, and Save action icons.
- **v1.0.2 (2026-12-07):** Added Select/Move tool (\`V\`), right-click OCR sub-region (\`Shift+O\`), 2x OCR upscaling, and HiDPI copy-selection dialog.
- **v1.0.0 (2026-12-07):** Initial native Windows C# release.
`;
}

// Write all 6 localized pages
for (const l of langs) {
  const outDir = l.code === "en" ? websiteDir : path.join(websiteDir, l.code);
  fs.mkdirSync(outDir, { recursive: true });
  fs.writeFileSync(path.join(outDir, "index.html"), renderHtml(l), "utf8");
}

// Write shared runtime, sitemap, and LLM files
fs.writeFileSync(path.join(websiteDir, "i18n-runtime.js"), buildRuntimeJs(), "utf8");
fs.writeFileSync(path.join(websiteDir, "sitemap.xml"), buildSitemapXml(), "utf8");
fs.writeFileSync(path.join(websiteDir, "llms.txt"), buildLlmsTxt(), "utf8");
fs.writeFileSync(path.join(websiteDir, "llms-full.txt"), buildLlmsFullTxt(), "utf8");

console.log(`Built 6 localized pages (${langs.map((l) => l.path).join(", ")}), i18n-runtime.js, sitemap.xml, llms.txt, llms-full.txt for v${version}`);

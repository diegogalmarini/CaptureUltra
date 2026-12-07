import os
from PIL import Image, ImageDraw, ImageFont


ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
LOGO_PATH = os.path.join(ROOT, "assets", "capturultra.png")
SAMPLES_DIR = os.path.join(ROOT, "samples")


def load_font(name, size):
    candidates = [
        os.path.join(r"C:\Windows\Fonts", name),
        os.path.join(r"C:\Windows\Fonts", "segoeui.ttf"),
        os.path.join(r"C:\Windows\Fonts", "arial.ttf"),
    ]
    for path in candidates:
        if os.path.exists(path):
            try:
                return ImageFont.truetype(path, size)
            except Exception:
                pass
    return ImageFont.load_default()


def draw_chrome_header(d, w, f_reg, f_bold, dark=False):
    top_bg = "#202124" if dark else "#dfe3e8"
    tab_bg = "#2b2d31" if dark else "#ffffff"
    bar_bg = "#2b2d31" if dark else "#ffffff"
    url_bg = "#18191c" if dark else "#f1f3f4"
    ink = "#f1f5f9" if dark else "#1f2937"
    muted = "#94a3b8" if dark else "#6b7280"
    border = "#374151" if dark else "#e5e7eb"

    d.rectangle([0, 0, w, 40], fill=top_bg)

    # Window controls (top right)
    d.line([w - 102, 20, w - 90, 20], fill=muted, width=1)
    d.rectangle([w - 66, 14, w - 55, 25], outline=muted, width=1)
    d.line([w - 30, 14, w - 20, 24], fill=muted, width=2)
    d.line([w - 20, 14, w - 30, 24], fill=muted, width=2)

    # Active tab
    d.rounded_rectangle([14, 8, 252, 46], radius=9, fill=tab_bg)
    d.ellipse([26, 19, 36, 29], fill="#f25c05")
    d.text((44, 16), "Acme Cloud · Facturación" if not dark else "Acme Dev · Webhooks", font=f_bold, fill=ink)

    # Second tab
    d.ellipse([268, 20, 276, 28], fill="#3b82f6")
    d.text((284, 16), "CaptureUltra", font=f_reg, fill=muted)

    # Toolbar + URL omnibox
    d.rectangle([0, 40, w, 84], fill=bar_bg)
    d.text((20, 52), "<   >   @", font=f_bold, fill=muted)
    d.rounded_rectangle([108, 47, w - 132, 77], radius=15, fill=url_bg)
    d.ellipse([122, 58, 130, 66], fill="#10b981")
    url_txt = "app.acme-studio.io/console/webhooks" if dark else "app.acme-studio.io/billing/overview"
    d.text((138, 53), url_txt, font=f_reg, fill=ink)

    for i, col in enumerate(["#22c55e", "#f59e0b", "#38bdf8"]):
        cx = w - 110 + i * 20
        d.ellipse([cx - 5, 57, cx + 5, 67], fill=col)
    d.ellipse([w - 46, 50, w - 22, 74], fill="#f25c05")
    d.text((w - 41, 55), "DG", font=f_bold, fill="#ffffff")

    d.line([0, 84, w, 84], fill=border, width=1)


def draw_win11_taskbar(im, d, w, h, f_reg, f_bold, f_small, dark=False):
    tb_h = 44
    y0 = h - tb_h
    bg = (18, 22, 32, 248) if dark else (243, 246, 250, 248)
    border = "#273043" if dark else "#d1d5db"
    ink = "#f8fafc" if dark else "#18181b"
    muted = "#94a3b8" if dark else "#52525b"

    d.rectangle([0, y0, w, h], fill=bg)
    d.line([0, y0, w, y0], fill=border, width=1)

    # Weather widget left
    d.ellipse([16, y0 + 13, 32, y0 + 29], fill="#f59e0b")
    d.text((40, y0 + 7), "18°C", font=f_bold, fill=ink)
    d.text((40, y0 + 23), "Soleado", font=f_small, fill=muted)

    # Centered Win11 Start + Search + Pinned Icons
    start_x = w // 2 - 155
    for r in range(2):
        for c in range(2):
            x1 = start_x + c * 9
            y1 = y0 + 13 + r * 9
            d.rounded_rectangle([x1, y1, x1 + 7, y1 + 7], radius=1, fill="#0ea5e9")

    search_bg = "#293244" if dark else "#ffffff"
    d.rounded_rectangle([start_x + 28, y0 + 9, start_x + 166, y0 + 35], radius=13, fill=search_bg, outline=border, width=1)
    d.text((start_x + 44, y0 + 14), "Buscar", font=f_small, fill=muted)

    app_colors = ["#f59e0b", "#22c55e", "#2563eb", "#334155", "#f25c05"]
    for idx, col in enumerate(app_colors):
        ix = start_x + 178 + idx * 30
        d.rounded_rectangle([ix, y0 + 11, ix + 22, y0 + 33], radius=5, fill=col)
        if idx == 0:
            d.rounded_rectangle([ix + 3, y0 + 17, ix + 19, y0 + 28], radius=2, fill="#fde68a")
        elif idx == 1:
            d.ellipse([ix + 5, y0 + 16, ix + 17, y0 + 28], fill="#ef4444")
            d.ellipse([ix + 8, y0 + 19, ix + 14, y0 + 25], fill="#ffffff")

    # Right System Tray with real Octopus logo
    if os.path.exists(LOGO_PATH):
        logo = Image.open(LOGO_PATH).convert("RGBA").resize((20, 20), Image.Resampling.LANCZOS)
        im.alpha_composite(logo, (w - 148, y0 + 12))

    d.text((w - 118, y0 + 14), "ESP", font=f_small, fill=ink)
    d.text((w - 82, y0 + 7), "16:45", font=f_small, fill=ink)
    d.text((w - 88, y0 + 23), "07/12/2026", font=f_small, fill=muted)


def draw_dashboard(dark=False):
    w, h = 1280, 760
    im = Image.new("RGBA", (w, h), "#0f172a" if dark else "#f8fafc")
    d = ImageDraw.Draw(im)

    f_small = load_font("segoeui.ttf", 11)
    f_reg = load_font("segoeui.ttf", 13)
    f_bold = load_font("segoeuib.ttf", 13)
    f_h1 = load_font("segoeuib.ttf", 22)
    f_kpi = load_font("segoeuib.ttf", 28)
    f_mono = load_font("consolab.ttf", 13)

    sidebar_bg = "#111827" if dark else "#ffffff"
    card_bg = "#1e293b" if dark else "#ffffff"
    soft_bg = "#0f172a" if dark else "#f1f5f9"
    border = "#334155" if dark else "#e2e8f0"
    ink = "#f8fafc" if dark else "#0f172a"
    muted = "#94a3b8" if dark else "#64748b"

    draw_chrome_header(d, w, f_reg, f_bold, dark=dark)

    # Sidebar
    d.rectangle([0, 85, 224, h - 44], fill=sidebar_bg)
    d.line([224, 85, 224, h - 44], fill=border, width=1)
    d.text((24, 108), "Acme Studio", font=load_font("segoeuib.ttf", 16), fill=ink)

    nav_items = [
        ("Resumen", False),
        ("Clientes", False),
        ("Facturación" if not dark else "Webhooks y API", True),
        ("Claves API", False),
        ("Equipo", False),
        ("Configuración", False),
    ]
    for i, (label, active) in enumerate(nav_items):
        ny = 152 + i * 42
        if active:
            d.rounded_rectangle([14, ny, 210, ny + 34], radius=9, fill="#312e81" if dark else "#fff7ed")
            d.text((28, ny + 8), label, font=f_bold, fill="#c7d2fe" if dark else "#c2410c")
        else:
            d.text((28, ny + 8), label, font=f_reg, fill=muted)

    # Header
    cx = 260
    cw = w - cx - 36
    title = "Facturación y credenciales de entorno" if not dark else "Configuración de Webhooks y Producción"
    d.text((cx, 108), title, font=f_h1, fill=ink)
    d.text((cx, 140), "Actualizado en tiempo real · Entorno europeo (EUR)", font=f_reg, fill=muted)

    d.rounded_rectangle([w - 230, 114, w - 36, 152], radius=9, fill="#2563eb" if dark else "#0284c7")
    d.text((w - 202, 124), "Exportar informe" if not dark else "Activar Endpoint", font=f_bold, fill="#ffffff")

    # 3 KPI cards
    kpis = [
        ("Ingresos del mes", "€48.920", "+18,4% vs mes anterior", "#10b981"),
        ("Suscripciones activas", "1.284", "99,2% renovación", "#3b82f6"),
        ("Latencia API", "42 ms", "Región Madrid / París", "#f25c05"),
    ]
    kw = int((cw - 32) / 3)
    for i, (kt, kv, ks, kcol) in enumerate(kpis):
        kx = cx + i * (kw + 16)
        ky = 180
        d.rounded_rectangle([kx, ky, kx + kw, ky + 112], radius=12, fill=card_bg, outline=border, width=1)
        d.text((kx + 18, ky + 14), kt, font=f_reg, fill=muted)
        d.text((kx + 18, ky + 38), kv, font=f_kpi, fill=ink)
        d.text((kx + 18, ky + 80), ks, font=f_small, fill=kcol)

    # Lower 2 cards
    left_w = 450
    right_x = cx + left_w + 20
    right_w = cw - left_w - 20
    card_y = 312
    card_h = 372

    # Left Analytics Card
    d.rounded_rectangle([cx, card_y, cx + left_w, card_y + card_h], radius=14, fill=card_bg, outline=border, width=1)
    d.text((cx + 20, card_y + 18), "Evolución semanal de capturas", font=load_font("segoeuib.ttf", 15), fill=ink)
    bars = [42, 68, 54, 88, 76, 112, 134, 120, 158, 174]
    for i, bh in enumerate(bars):
        bx = cx + 28 + i * 39
        by = card_y + 314 - bh
        col = "#f25c05" if i >= 8 else ("#334155" if dark else "#cbd5e1")
        d.rounded_rectangle([bx, by, bx + 22, card_y + 314], radius=5, fill=col)

    # Right Credentials Card
    d.rounded_rectangle([right_x, card_y, right_x + right_w, card_y + card_h], radius=14, fill=card_bg, outline=border, width=1)
    d.text((right_x + 22, card_y + 18), "Acceso privado y clave de producción", font=load_font("segoeuib.ttf", 15), fill=ink)
    d.text((right_x + 22, card_y + 46), "Difumina estos datos antes de compartir la captura:", font=f_reg, fill=muted)

    d.rounded_rectangle([right_x + 22, card_y + 82, right_x + right_w - 22, card_y + 214], radius=10, fill=soft_bg, outline=border, width=1)
    secrets = [
        ("Clave secreta:", "sk_live_9841a77f_ACME_PRIVADA"),
        ("Cuenta IBAN:", "ES91 2100 0418 4502 0005 1332"),
        ("Correo dueño:", "diego.privado@acme-studio.io"),
    ]
    for i, (lbl, val) in enumerate(secrets):
        sy = card_y + 98 + i * 38
        d.text((right_x + 36, sy), lbl, font=f_bold, fill=muted)
        d.text((right_x + 150, sy), val, font=f_mono, fill=ink)

    d.rounded_rectangle([right_x + 22, card_y + 236, right_x + 222, card_y + 276], radius=10, fill="#0284c7")
    d.text((right_x + 42, card_y + 247), "Confirmar y rotar clave", font=f_bold, fill="#ffffff")
    d.text((right_x + 22, card_y + 294), "Pulsa O para transcribir texto o Ctrl+C para copiar PNG.", font=f_small, fill=muted)

    draw_win11_taskbar(im, d, w, h, f_reg, f_bold, f_small, dark=dark)
    return im.convert("RGB")


def main():
    light_out = os.path.join(SAMPLES_DIR, "desktop_light_real.png")
    dark_out = os.path.join(SAMPLES_DIR, "desktop_dark_real.png")
    draw_dashboard(dark=False).save(light_out, "PNG")
    draw_dashboard(dark=True).save(dark_out, "PNG")
    print("Saved:", light_out, dark_out)


if __name__ == "__main__":
    main()

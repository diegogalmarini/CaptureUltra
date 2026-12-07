"""Motor local de reconocimiento óptico de caracteres (OCR) con autodetección de idioma."""

from __future__ import annotations

import asyncio
import base64
import json
import re
import subprocess
import tempfile
from dataclasses import dataclass
from pathlib import Path
from typing import Any

from PIL import Image, ImageOps, ImageStat

POWERSHELL_5 = r"C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe"

_PS_LANGS_SCRIPT = r"""
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$null = [Windows.Media.Ocr.OcrEngine, Windows.Foundation, ContentType=WindowsRuntime]
$langs = [Windows.Media.Ocr.OcrEngine]::AvailableRecognizerLanguages
foreach ($l in $langs) {
    Write-Output ("{0}`t{1}" -f $l.LanguageTag, $l.DisplayName)
}
"""

_PS_OCR_JSON_SCRIPT = r"""
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$null = [Windows.Storage.StorageFile, Windows.Storage, ContentType=WindowsRuntime]
$null = [Windows.Storage.FileAccessMode, Windows.Storage, ContentType=WindowsRuntime]
$null = [Windows.Graphics.Imaging.BitmapDecoder, Windows.Graphics.Imaging, ContentType=WindowsRuntime]
$null = [Windows.Media.Ocr.OcrEngine, Windows.Foundation, ContentType=WindowsRuntime]
$null = [Windows.Globalization.Language, Windows.Foundation, ContentType=WindowsRuntime]

$asTaskGeneric = ([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {
    $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'
})[0]

function Await-WinRT($WinRtTask, $ResultType) {
    $netTask = $asTaskGeneric.MakeGenericMethod($ResultType).Invoke($null, @($WinRtTask))
    $netTask.Wait(-1) | Out-Null
    return $netTask.Result
}

$file = Await-WinRT ([Windows.Storage.StorageFile]::GetFileFromPathAsync($ImagePath)) ([Windows.Storage.StorageFile])
$stream = Await-WinRT ($file.OpenAsync([Windows.Storage.FileAccessMode]::Read)) ([Windows.Storage.Streams.IRandomAccessStream])
$decoder = Await-WinRT ([Windows.Graphics.Imaging.BitmapDecoder]::CreateAsync($stream)) ([Windows.Graphics.Imaging.BitmapDecoder])
$bitmap = Await-WinRT ($decoder.GetSoftwareBitmapAsync()) ([Windows.Graphics.Imaging.SoftwareBitmap])

$items = @()
if ($LangTag -eq 'auto') {
    $langs = [Windows.Media.Ocr.OcrEngine]::AvailableRecognizerLanguages
    foreach ($l in $langs) {
        $engine = [Windows.Media.Ocr.OcrEngine]::TryCreateFromLanguage($l)
        if ($engine) {
            $ocrResult = Await-WinRT ($engine.RecognizeAsync($bitmap)) ([Windows.Media.Ocr.OcrResult])
            $lines = @()
            foreach ($line in $ocrResult.Lines) { $lines += $line.Text }
            $items += @{
                tag = [string]$l.LanguageTag
                name = [string]$l.DisplayName
                text = ($lines -join "`n")
            }
        }
    }
} else {
    $engine = $null
    $usedTag = $LangTag
    $usedName = $LangTag
    if ($LangTag) {
        try {
            $lang = New-Object Windows.Globalization.Language($LangTag)
            if ([Windows.Media.Ocr.OcrEngine]::IsLanguageSupported($lang)) {
                $engine = [Windows.Media.Ocr.OcrEngine]::TryCreateFromLanguage($lang)
                $usedTag = [string]$lang.LanguageTag
                $usedName = [string]$lang.DisplayName
            }
        } catch {}
    }
    if (-not $engine) {
        $engine = [Windows.Media.Ocr.OcrEngine]::TryCreateFromUserProfileLanguages()
        if ($engine) {
            $usedTag = [string]$engine.RecognizerLanguage.LanguageTag
            $usedName = [string]$engine.RecognizerLanguage.DisplayName
        }
    }
    if (-not $engine) {
        throw "No hay ningun motor OCR disponible en Windows."
    }
    $ocrResult = Await-WinRT ($engine.RecognizeAsync($bitmap)) ([Windows.Media.Ocr.OcrResult])
    $lines = @()
    foreach ($line in $ocrResult.Lines) { $lines += $line.Text }
    $items += @{
        tag = $usedTag
        name = $usedName
        text = ($lines -join "`n")
    }
}

$stream.Dispose()
$payload = @{ items = @($items) }
$payload | ConvertTo-Json -Depth 4 -Compress
"""

_STOPWORDS: dict[str, set[str]] = {
    "es": {
        "el", "la", "los", "las", "un", "una", "unos", "unas", "de", "del", "al", "y", "e", "o", "u",
        "en", "con", "por", "para", "sin", "sobre", "entre", "que", "como", "se", "su", "sus", "tu", "tus",
        "mi", "mis", "es", "son", "fue", "no", "si", "sí", "más", "pero", "este", "esta", "estos", "estas",
        "revisa", "cuenta", "correo", "archivo", "configuración", "local", "factura", "facturación",
        "guardar", "guarda", "privado", "privada", "datos", "teléfono", "móvil", "automática", "activar",
        "dirección", "pulsa", "aquí", "captura", "texto", "clave", "personal", "idioma", "copiar",
    },
    "en": {
        "the", "and", "for", "with", "your", "you", "to", "of", "in", "on", "at", "by", "from", "or", "as",
        "is", "are", "was", "were", "be", "this", "that", "these", "those", "it", "its", "an", "not", "can",
        "will", "please", "review", "click", "save", "update", "account", "settings", "billing", "email",
        "phone", "password", "file", "local", "auto", "automatic", "button", "error", "warning", "privacy",
    },
    "fr": {
        "le", "la", "les", "un", "une", "des", "de", "du", "et", "ou", "en", "pour", "avec", "sur", "dans",
        "est", "sont", "vous", "votre", "ce", "cette", "paramètres", "compte", "enregistrer", "fichier",
    },
    "pt": {
        "o", "a", "os", "as", "um", "uma", "de", "do", "da", "dos", "das", "em", "no", "na", "para", "com",
        "por", "que", "seu", "sua", "configurações", "conta", "salvar", "arquivo", "privacidade",
    },
    "de": {
        "der", "die", "das", "ein", "eine", "und", "oder", "für", "mit", "auf", "in", "von", "zu", "ist",
        "sind", "sie", "ihr", "konto", "einstellungen", "speichern", "datei",
    },
    "it": {
        "il", "lo", "la", "i", "gli", "le", "un", "una", "di", "del", "della", "e", "o", "in", "con", "per",
        "che", "è", "sono", "tuo", "tua", "impostazioni", "salva", "file",
    },
}

_DIACRITICS: dict[str, set[str]] = {
    "es": set("áéíóúüñ¿¡ÁÉÍÓÚÜÑ"),
    "fr": set("àâäæçéèêëîïôœùûüÿÀÂÄÆÇÉÈÊËÎÏÔŒÙÛÜŸ"),
    "pt": set("áâãàçéêíóôõúÁÂÃÀÇÉÊÍÓÔÕÚ"),
    "de": set("äöüßÄÖÜ"),
    "it": set("àèéìíîòóùúÀÈÉÌÍÎÒÓÙÚ"),
}


@dataclass(frozen=True)
class OcrResult:
    """Resultado completo de transcripción OCR incluyendo el idioma identificado."""

    text: str
    language_tag: str
    language_name: str
    auto_detected: bool


def _run_ps_utf8(script: str, timeout: float = 25.0) -> str:
    encoded = base64.b64encode(script.encode("utf-16-le")).decode("ascii")
    cmd = [
        POWERSHELL_5,
        "-NoProfile",
        "-NonInteractive",
        "-ExecutionPolicy",
        "Bypass",
        "-EncodedCommand",
        encoded,
    ]
    creation_flags = getattr(subprocess, "CREATE_NO_WINDOW", 0)
    proc = subprocess.run(
        cmd,
        capture_output=True,
        text=True,
        encoding="utf-8",
        errors="replace",
        timeout=timeout,
        creationflags=creation_flags,
    )
    if proc.returncode != 0:
        err = (proc.stderr or proc.stdout or "").strip()
        raise RuntimeError(f"Error en Windows OCR: {err}")
    return proc.stdout


def get_available_ocr_languages() -> list[tuple[str, str]]:
    """Devuelve [(language_tag, display_name)] de los idiomas OCR instalados en Windows."""
    try:
        import winrt.windows.media.ocr as winrt_ocr  # type: ignore[import-not-found]

        langs = list(winrt_ocr.OcrEngine.available_recognizer_languages)
        result = [(str(l.language_tag), str(l.display_name)) for l in langs]
        if result:
            return result
    except Exception:
        pass

    try:
        out = _run_ps_utf8(_PS_LANGS_SCRIPT, timeout=10.0)
        langs_ps: list[tuple[str, str]] = []
        for line in out.splitlines():
            line = line.strip()
            if not line or "\t" not in line:
                continue
            tag, name = line.split("\t", 1)
            langs_ps.append((tag.strip(), name.strip()))
        if langs_ps:
            return langs_ps
    except Exception:
        pass

    return [("es-ES", "Español (España)"), ("en-US", "Inglés (Estados Unidos)")]


def preprocess_for_ocr(image: Image.Image) -> Image.Image:
    """Normaliza la imagen a RGB y amplía 2x capturas pequeñas para mejorar precisión."""
    rgb = image.convert("RGB")
    if rgb.width < 500 or rgb.height < 250:
        rgb = rgb.resize((rgb.width * 2, rgb.height * 2), resample=Image.Resampling.LANCZOS)
    return rgb


def _count_cjk_chars(text: str) -> int:
    return sum(
        1
        for ch in text
        if ("\u4e00" <= ch <= "\u9fff") or ("\u3040" <= ch <= "\u30ff") or ("\uac00" <= ch <= "\ud7af")
    )


def _score_candidate(tag: str, text: str) -> float:
    clean = text.strip()
    if not clean:
        return -1.0

    base = tag.split("-", 1)[0].lower()
    cjk_count = _count_cjk_chars(clean)
    latin_words = re.findall(r"[A-Za-zÁÉÍÓÚÜÑáéíóúüñÀ-ÿ]+", clean)
    digits = sum(1 for ch in clean if ch.isdigit())

    score = 0.0
    if base in ("zh", "ja", "ko"):
        # Motores CJK: premiar solo si realmente hay escritura CJK predominante
        if cjk_count >= 2:
            score += cjk_count * 4.0
        else:
            # Si es texto latino, preferir motores latinos
            score += len(latin_words) * 0.25 + digits * 0.05
        return score

    # Motores de alfabeto latino
    score += len(latin_words) * 0.6 + digits * 0.1
    words_low = [w.lower() for w in latin_words]

    # Coincidencia fuerte de vocabulario/stop-words del idioma del motor
    own_stops = _STOPWORDS.get(base, set())
    own_hits = sum(1 for w in words_low if w in own_stops)
    score += own_hits * 6.0

    # Penalización leve si aparecen palabras claramente de otro idioma latino distinto al del motor
    for other_lang, other_stops in _STOPWORDS.items():
        if other_lang != base:
            other_hits = sum(1 for w in words_low if w in other_stops)
            score -= other_hits * 2.5

    # Diacríticos nativos conservados por el motor correspondiente (ej. á é í ó ú ñ en es-ES)
    diac_set = _DIACRITICS.get(base, set())
    if diac_set:
        diac_hits = sum(1 for ch in clean if ch in diac_set)
        score += diac_hits * 4.5

    # Penalizar si el texto no contiene letras reconocibles de su escritura
    if cjk_count > len(latin_words) * 2 and cjk_count >= 4:
        score -= cjk_count * 2.0

    return score


def _select_best_ocr_candidate(candidates: list[dict[str, str]]) -> OcrResult:
    if not candidates:
        return OcrResult(text="", language_tag="es-ES", language_name="Español (España)", auto_detected=True)

    best_item = candidates[0]
    best_score = float("-inf")

    for item in candidates:
        tag = item.get("tag", "")
        text = (item.get("text") or "").strip()
        sc = _score_candidate(tag, text)
        if sc > best_score:
            best_score = sc
            best_item = item

    return OcrResult(
        text=(best_item.get("text") or "").strip(),
        language_tag=best_item.get("tag", "es-ES"),
        language_name=best_item.get("name", best_item.get("tag", "es-ES")),
        auto_detected=True,
    )


def _recognize_with_winrt_python(image: Image.Image, language_tag: str) -> list[dict[str, str]] | None:
    try:
        import winrt.windows.globalization as winrt_glob  # type: ignore[import-not-found]
        import winrt.windows.graphics.imaging as winrt_img  # type: ignore[import-not-found]
        import winrt.windows.media.ocr as winrt_ocr  # type: ignore[import-not-found]
        import winrt.windows.storage.streams as winrt_streams  # type: ignore[import-not-found]
    except Exception:
        return None

    async def _run() -> list[dict[str, str]]:
        rgba = image.convert("RGBA")
        r, g, b, a = rgba.split()
        bgra = Image.merge("RGBA", (b, g, r, a))
        raw = bgra.tobytes()

        writer = winrt_streams.DataWriter()
        writer.write_bytes(raw)
        buf = writer.detach_buffer()

        bitmap = winrt_img.SoftwareBitmap.create_copy_from_buffer(
            buf,
            winrt_img.BitmapPixelFormat.BGRA8,
            rgba.width,
            rgba.height,
            winrt_img.BitmapAlphaMode.PREMULTIPLIED,
        )

        items: list[dict[str, str]] = []
        if language_tag == "auto":
            for lang in winrt_ocr.OcrEngine.available_recognizer_languages:
                engine = winrt_ocr.OcrEngine.try_create_from_language(lang)
                if engine is not None:
                    res = await engine.recognize_async(bitmap)
                    items.append(
                        {
                            "tag": str(lang.language_tag),
                            "name": str(lang.display_name),
                            "text": "\n".join(line.text for line in res.lines).strip(),
                        }
                    )
        else:
            engine: Any = None
            used_tag = language_tag
            used_name = language_tag
            if language_tag:
                lang = winrt_glob.Language(language_tag)
                if winrt_ocr.OcrEngine.is_language_supported(lang):
                    engine = winrt_ocr.OcrEngine.try_create_from_language(lang)
                    used_tag = str(lang.language_tag)
                    used_name = str(lang.display_name)
            if engine is None:
                engine = winrt_ocr.OcrEngine.try_create_from_user_profile_languages()
                if engine is not None:
                    used_tag = str(engine.recognizer_language.language_tag)
                    used_name = str(engine.recognizer_language.display_name)
            if engine is None:
                raise RuntimeError("No hay ningún motor OCR disponible en Windows.")
            res = await engine.recognize_async(bitmap)
            items.append(
                {
                    "tag": used_tag,
                    "name": used_name,
                    "text": "\n".join(line.text for line in res.lines).strip(),
                }
            )
        return items

    return asyncio.run(_run())


def _recognize_with_powershell(image: Image.Image, language_tag: str) -> list[dict[str, str]]:
    tmp_path: Path | None = None
    try:
        with tempfile.NamedTemporaryFile(prefix="capturultra_ocr_", suffix=".png", delete=False) as tf:
            tmp_path = Path(tf.name)
        image.save(tmp_path, format="PNG")

        escaped_path = str(tmp_path).replace("'", "''")
        escaped_lang = (language_tag or "auto").replace("'", "''")
        runner = (
            f"$ImagePath = '{escaped_path}'\n"
            f"$LangTag = '{escaped_lang}'\n"
            + _PS_OCR_JSON_SCRIPT
        )
        out = _run_ps_utf8(runner, timeout=25.0).strip()
        if not out:
            return []
        data = json.loads(out)
        raw_items = data.get("items", []) if isinstance(data, dict) else []
        return [
            {
                "tag": str(it.get("tag", "")),
                "name": str(it.get("name", "")),
                "text": str(it.get("text", "")).strip(),
            }
            for it in raw_items
            if isinstance(it, dict)
        ]
    finally:
        if tmp_path is not None:
            try:
                tmp_path.unlink(missing_ok=True)
            except OSError:
                pass


def _recognize_candidates(image: Image.Image, language_tag: str) -> OcrResult:
    items = _recognize_with_winrt_python(image, language_tag)
    if items is None:
        items = _recognize_with_powershell(image, language_tag)

    if language_tag == "auto":
        return _select_best_ocr_candidate(items)

    if not items:
        return OcrResult(text="", language_tag=language_tag, language_name=language_tag, auto_detected=False)

    first = items[0]
    return OcrResult(
        text=(first.get("text") or "").strip(),
        language_tag=first.get("tag") or language_tag,
        language_name=first.get("name") or language_tag,
        auto_detected=False,
    )


def transcribe_image_with_language(image: Image.Image, language_tag: str = "auto") -> OcrResult:
    """Transcribe una imagen PIL en local e identifica automáticamente su idioma si language_tag=='auto'."""
    prepared = preprocess_for_ocr(image)
    result = _recognize_candidates(prepared, language_tag)

    # En temas oscuros (texto claro sobre fondo oscuro), probar invertido si salió vacío o muy corto
    mean_luma = ImageStat.Stat(prepared.convert("L")).mean[0]
    if mean_luma < 95.0 and len(result.text.strip()) < 8:
        inverted = ImageOps.invert(prepared)
        alt_result = _recognize_candidates(inverted, language_tag)
        if len(alt_result.text.strip()) > len(result.text.strip()):
            return alt_result

    return result


def transcribe_image(image: Image.Image, language_tag: str = "auto") -> str:
    """Devuelve el texto transcrito de una imagen PIL 100% en local."""
    return transcribe_image_with_language(image, language_tag=language_tag).text

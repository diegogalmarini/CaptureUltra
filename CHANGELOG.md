# Changelog

Todos los cambios relevantes de CaptureUltra quedan documentados aqui, con el mismo historial disponible en GitHub Releases y en captureultra.com.

## [v1.3.0] - 2026-12-18

- Nuevo modo de privacidad **Redact** (tapado solido) en Windows, macOS, Linux y la version Python: rellena el area con un color opaco (negro por defecto, gris oscuro opcional) sin transparencia ni mezcla con los pixeles originales, por lo que no se puede revertir ni adivinar. Recomendado para claves, tokens y correos.
- Los tres modos de privacidad (Pixelado, Tapado y Gauss) tienen ahora cada uno su propio icono en la barra de herramientas, con su descripcion en los 6 idiomas. `B` abre el ultimo modo usado y el clic derecho sigue rotando Gauss -> Pixel -> Redact.
- Pixelado mas seguro: cada bloque es la media real de sus pixeles (sin reescalado bilineal ni muestreo) y el bloque nunca es menor que un tercio del alto del rectangulo, para que una linea de texto no quede legible.
- El modo por defecto pasa a ser el pixelado. Se respeta la eleccion del usuario: las configuraciones con pixelado guardado se mantienen; las de la v1.2.0 con el gaussiano por defecto pasan a pixelado.
- Linux: la captura en Wayland ya no escribe la pantalla completa en un archivo fijo de `/tmp` (grim la entrega en memoria y el resto de herramientas usan una carpeta privada que se borra siempre) y el OCR envia la imagen a Tesseract por la entrada estandar.
- macOS: el PNG exportado ya no incluye un bloque EXIF.
- Linux: la vista previa del difuminado se actualiza mientras se arrastra el rectangulo.
- Pruebas automaticas nuevas en los 3 sistemas y en Python: todos los pixeles tapados son del color solido, cada bloque pixelado es uniforme, el PNG exportado esta aplanado y sin metadatos de texto, EXIF ni fecha, y el OCR no recupera el texto tapado.

## [v1.2.0] - 2026-12-08

- Interfaz nativa en 6 idiomas (Ingles, Espanol, Italiano, Frances, Aleman y Portugues) en Windows, macOS y Linux con deteccion automatica del sistema operativo e ingles por defecto para otros idiomas.
- Selector manual de idioma integrado en Ajustes de Windows y en la barra de menu de macOS.
- Etiquetas de teclas localizadas segun idioma en Windows (PrtSc / Imp Pant / Stamp / Impr. ecran / Druck) y pruebas automaticas multiidioma en los 3 sistemas.

## [v1.1.3] - 2026-12-08

- Correccion en macOS: enderezados verticalmente los 12 iconos vectoriales de herramientas y acciones (Seleccionar, Lapiz, Flecha, Texto T, Deshacer, Copiar y Guardar), compensando las coordenadas invertidas de `NSButton` en AppKit.
- Prueba automatica por pixeles en CI para validar la orientacion vertical de los iconos en macOS.

## [v1.1.2] - 2026-12-08

- Archivos de descarga con numero de version en Windows, macOS y Linux (`CaptureUltra-v1.1.2-*`).
- Version visible dentro de las apps (menu de bandeja en Windows y barra superior en macOS), en la web (debajo del boton de descarga y en el pie de pagina) y en la ventana de descarga.
- Historial de novedades visible desde la propia web (`captureultra.com`) y adjunto automaticamente en cada release de GitHub.

## [v1.1.1] - 2026-12-08

- Correccion en macOS: barras flotantes con fondo Liquid Glass claro real (`.popover` + apariencia `.aqua` y respaldo luminoso) para mantener el contraste de los iconos inferiores.
- Correccion en macOS: orden vertical correcto de la barra de herramientas (Seleccionar arriba, Deshacer abajo) y ventana de OCR fijada en modo claro legible.
- Comando directo de desbloqueo `xattr -cr` documentado en `LEEME-macOS.txt`.

## [v1.1.0] - 2026-12-07

- Lanzamiento multiplataforma nativo para los tres sistemas operativos: Windows 10/11 (241 KB C#), macOS 12+ Universal para Intel y Apple Silicon (Swift + Apple Vision OCR) y Linux x64 X11/Wayland (C11 + GTK3 + Tesseract OCR).
- Selector de plataforma en captureultra.com con deteccion automatica del sistema operativo.

## [v1.0.3] - 2026-12-07

- Iconos principales de accion (OCR, Copiar y Guardar) unificados en naranja CaptureUltra con mayor claridad sobre el fondo Liquid Glass.

## [v1.0.2] - 2026-12-07

- Herramienta Mover/Seleccionar (`V`) para arrastrar, redimensionar, editar texto con doble clic o borrar cualquier anotacion ya trazada.
- Subzona OCR rapida con clic derecho sobre el icono de OCR (`Shift+O`), escalado 2x con margen en el motor local y ajuste HiDPI en la ventana de transcripcion con opcion dinamica de copiar solo la seleccion.

## [v1.0.0] - 2026-12-07

- Primera version publica nativa en Windows (~241 KB, C#): atajo global `Imp Pant` / `Ctrl+Shift+4`, difuminado gaussiano y pixelado en local, OCR offline con Windows.Media.Ocr y rueda del raton para ajustar el grosor en vivo.

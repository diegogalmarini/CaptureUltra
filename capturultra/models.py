"""Modelos de datos para áreas de recorte y anotaciones en coordenadas físicas de imagen."""

from __future__ import annotations

from dataclasses import dataclass, field
from typing import Literal, Union


@dataclass
class Rect:
    """Rectángulo en coordenadas de píxeles físicos."""

    x: float
    y: float
    w: float
    h: float

    def normalized(self) -> Rect:
        """Devuelve una copia con ancho y alto no negativos."""
        x, y, w, h = self.x, self.y, self.w, self.h
        if w < 0:
            x += w
            w = -w
        if h < 0:
            y += h
            h = -h
        return Rect(x, y, w, h)

    def clamped(self, max_w: float, max_h: float) -> Rect:
        """Recorta el rectángulo a los límites [0, max_w] x [0, max_h]."""
        r = self.normalized()
        x1 = max(0.0, min(r.x, max_w))
        y1 = max(0.0, min(r.y, max_h))
        x2 = max(0.0, min(r.x + r.w, max_w))
        y2 = max(0.0, min(r.y + r.h, max_h))
        return Rect(x1, y1, max(0.0, x2 - x1), max(0.0, y2 - y1))

    def to_int_tuple(self) -> tuple[int, int, int, int]:
        """Devuelve (left, top, right, bottom) enteros redondeados."""
        r = self.normalized()
        left = int(round(r.x))
        top = int(round(r.y))
        right = int(round(r.x + r.w))
        bottom = int(round(r.y + r.h))
        return (left, top, right, bottom)

    @property
    def right(self) -> float:
        return self.x + self.w

    @property
    def bottom(self) -> float:
        return self.y + self.h

    def is_valid(self, min_size: float = 2.0) -> bool:
        r = self.normalized()
        return r.w >= min_size and r.h >= min_size


@dataclass
class BlurAnnotation:
    """Área rectangular difuminada, pixelada o tapada para ocultar datos privados.

    "redact" rellena el área con un color sólido opaco: no queda ningún píxel
    original y no se puede revertir.
    """

    rect: Rect
    mode: Literal["gaussian", "pixelate", "redact"] = "pixelate"
    strength: int = 2  # 1 (S), 2 (M), 3 (L)
    redact_color: str = "#000000"


@dataclass
class ArrowAnnotation:
    """Flecha direccional desde (x1, y1) hacia (x2, y2)."""

    x1: float
    y1: float
    x2: float
    y2: float
    color: str = "#FF3B30"
    stroke_width: int = 4


@dataclass
class RectAnnotation:
    """Rectángulo resaltado sin relleno."""

    rect: Rect
    color: str = "#FF3B30"
    stroke_width: int = 4


@dataclass
class FreehandAnnotation:
    """Trazo libre compuesto por puntos (x, y)."""

    points: list[tuple[float, float]] = field(default_factory=list)
    color: str = "#FF3B30"
    stroke_width: int = 4


@dataclass
class TextAnnotation:
    """Etiqueta de texto sobre la captura."""

    x: float
    y: float
    text: str
    color: str = "#FF3B30"
    font_size: int = 20


Annotation = Union[
    BlurAnnotation,
    ArrowAnnotation,
    RectAnnotation,
    FreehandAnnotation,
    TextAnnotation,
]

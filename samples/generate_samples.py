#!/usr/bin/env python3
"""Генерация sample-изображений для golden-тестов.

Скрипт не участвует в сборке; он нужен, чтобы samples можно было воспроизвести.
Требует Pillow: python3 -m pip install pillow
"""

from __future__ import annotations

import math
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent


def two_colors() -> None:
    image = Image.new("RGB", (8, 6), (220, 30, 30))
    draw = ImageDraw.Draw(image)
    draw.rectangle((4, 0, 7, 5), fill=(30, 60, 220))
    image.save(ROOT / "two-colors.png", optimize=True)


def checker() -> None:
    image = Image.new("RGB", (32, 32), (0, 0, 0))
    draw = ImageDraw.Draw(image)
    for y in range(0, 32, 8):
        for x in range(0, 32, 8):
            if (x // 8 + y // 8) % 2 == 0:
                draw.rectangle((x, y, x + 7, y + 7), fill=(255, 255, 255))
    image.save(ROOT / "checker.png", optimize=True)


def gradient() -> None:
    width, height = 96, 64
    image = Image.new("RGB", (width, height))
    pixels = image.load()
    for y in range(height):
        for x in range(width):
            r = round(255 * x / (width - 1))
            g = round(255 * y / (height - 1))
            b = round(127 + 100 * math.sin((x + y) / 13.0))
            pixels[x, y] = (r, g, max(0, min(255, b)))
    image.save(ROOT / "gradient.png", optimize=True)


def parrot() -> None:
    width, height = 128, 96
    image = Image.new("RGB", (width, height))
    pixels = image.load()
    for y in range(height):
        for x in range(width):
            # мягкое небо
            t = y / (height - 1)
            pixels[x, y] = (
                round(120 + 80 * t),
                round(190 + 40 * t),
                round(235 - 30 * t),
            )

    draw = ImageDraw.Draw(image)
    # ветка
    draw.rectangle((0, 72, 127, 80), fill=(105, 65, 35))
    draw.rectangle((0, 80, 127, 95), fill=(70, 42, 25))
    # тело
    draw.ellipse((34, 28, 96, 88), fill=(40, 165, 65))
    draw.ellipse((50, 40, 92, 84), fill=(60, 190, 80))
    # крыло
    draw.ellipse((62, 42, 96, 78), fill=(20, 120, 55))
    draw.arc((64, 44, 94, 76), 250, 70, fill=(150, 220, 120), width=2)
    # голова
    draw.ellipse((30, 10, 72, 52), fill=(225, 55, 45))
    draw.ellipse((34, 14, 60, 40), fill=(245, 90, 60))
    # клюв
    draw.polygon(((30, 28), (10, 34), (30, 42)), fill=(250, 190, 40))
    draw.polygon(((30, 34), (14, 37), (30, 41)), fill=(230, 150, 25))
    # глаз
    draw.ellipse((46, 22, 58, 34), fill=(255, 255, 255))
    draw.ellipse((50, 26, 56, 32), fill=(20, 20, 20))
    # лапы
    draw.rectangle((55, 84, 63, 95), fill=(230, 170, 50))
    draw.rectangle((72, 84, 80, 95), fill=(230, 170, 50))
    image.save(ROOT / "parrot.png", optimize=True)


def transparent() -> None:
    width, height = 24, 24
    image = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    pixels = image.load()
    for y in range(height):
        for x in range(width):
            # шахматка с разной альфой + цветной круг
            if (x // 6 + y // 6) % 2 == 0:
                pixels[x, y] = (255, 0, 0, 0)
            else:
                pixels[x, y] = (0, 128, 255, 96)
    draw = ImageDraw.Draw(image)
    draw.ellipse((4, 4, 20, 20), fill=(255, 220, 40, 255))
    draw.ellipse((9, 9, 15, 15), fill=(200, 30, 30, 160))
    image.save(ROOT / "transparent.png", optimize=True)


def main() -> None:
    two_colors()
    checker()
    gradient()
    parrot()
    transparent()
    print(f"samples written to {ROOT}")


if __name__ == "__main__":
    main()

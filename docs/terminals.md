# Терминалы и detection

Sixel не имеет стандартного handshake. Терминал либо умеет его, либо нет;
приложение может только распознать известные маркеры окружения и предупредить
пользователя. Детектор в `Sixel.Core/Detection` не делает выводов о
«безопасности» — он возвращает `SupportsSixel`, вид терминала и предупреждения.

## 1. Матрица терминалов

| Терминал | Маркер | Sixel? | Особенности |
| --- | --- | --- | --- |
| **Windows Terminal** | `WT_SESSION` | ✅ с WT 1.22+ | ConPTY-пасsthrough, практический лимит ~1000×1000, reflow портит картинку |
| **VS Code** | `TERM_PROGRAM=vscode` | ✅ Linux, ⚠️ Windows | нужны настройки xterm.js, лимит ~800×800 |
| **Kitty** | `KITTY_WINDOW_ID`, `TERM=*kitty*` | ❌ | Kitty Graphics Protocol (`ESC _ G`), не Sixel |
| **WezTerm** | `TERM_PROGRAM=WezTerm` | ✅ | не целевой, но работает |
| **iTerm2** | `TERM_PROGRAM=iTerm.app` | ✅ | macOS, не целевой |

Целевые среды проекта — только WT 1.22+ и VS Code на Linux. Остальные
поддерживаются «как получится» и не должны ломать detection.

## 2. Порядок detection

1. `TERM_PROGRAM=vscode` → VS Code. Этот маркер проверяется раньше `WT_SESSION`:
   в VS Code на Windows переменная родительского WT может наследоваться.
2. `KITTY_WINDOW_ID` или `TERM` содержит `kitty` → Kitty, `SupportsSixel=false`.
3. `WT_SESSION` → Windows Terminal, поддержка есть.
4. `TERM_PROGRAM=WezTerm` → WezTerm.
5. `TERM_PROGRAM=iTerm.app` → iTerm2.
6. `TERM` содержит `sixel` → неизвестный, но поддерживающий терминал
   (эвристика для нестандартных сборок).
7. Иначе — `SupportsSixel=false`.

Пустые значения переменных игнорируются.

## 3. Windows Terminal

- `WT_SESSION` выставляется во всех сеансах WT, включая вложенные оболочки.
- Sixel появился в **1.22** (август 2024). Определить версию по окружению
  нельзя, поэтому detection доверяет маркеру.
- ConPTY прозрачен, но вложенный ConPTY (например, VS Code на Windows,
  запущенный из WT) может испортить поток. Детектор предупреждает, если видит
  одновременно `TERM_PROGRAM=vscode` и `WT_SESSION`.
- Практический предел — около 1000×1000 px. `sixel-wt` не уменьшает картинку
  автоматически; при превышении печатает предупреждение в stderr. С `--strict`
  возвращает exit code 4.
- Reflow окна терминала может «размазать» уже нарисованную картинку. Это
  ограничение WT, а не энкодера.

## 4. VS Code (Linux)

Встроенный терминал — xterm.js + image addon. Обязательные настройки:

```json
{
  "terminal.integrated.enableImages": true,
  "terminal.integrated.gpuAcceleration": "auto"
}
```

`gpuAcceleration: "off"` отключает рендеринг изображений. `"auto"` или `"on"`
подходят. Проверить настройки из CLI невозможно, поэтому `sixel-vscode detect`
и `render` печатают подсказку в stderr.

xterm.js плохо переносит большие картинки, поэтому `sixel-vscode` по умолчанию
уменьшает изображение до 800×800 с сохранением пропорций (Lanczos3). Флаг
`--no-downscale` отключает это. Явные `--width`/`--height` задают максимум и
тоже не увеличивают маленькие картинки.

VS Code на Windows определяется как поддерживающий, но с предупреждением:
ConPTY-цепочка может не донести Sixel. Это не целевая среда.

## 5. Kitty и другие

- Kitty **не поддерживает Sixel**. В Kitty нельзя запускать `render` в stdout:
  увидите мусор. Используйте `-o out.six`, `--force` только осознанно.
- WezTerm и iTerm2 поддерживают Sixel, но не являются целевыми: поведение,
  размеры и шрифты могут отличаться, тесты на них не опираются.
- Другие терминалы: если `TERM` содержит `sixel`, CLI доверяет этому; иначе
  возвращает exit code 2 и предлагает `--force` или `-o`.

## 6. Вывод и exit codes

| Код | Значение |
| --- | --- |
| 0 | успех |
| 1 | ошибка IO/аргументов |
| 2 | терминал не поддерживает Sixel |
| 3 | некорректное изображение |
| 4 | картинка слишком большая при `--strict` |

В режиме `render` в stdout попадает только Sixel-поток. Предупреждения,
прогресс и сообщения об уменьшении — в stderr. При `-o <file>` detection не
блокирует работу: файл можно создать в Kitty и декодировать libsixel'ом.

## 7. Ручная матрица

| Среда | Что проверить |
| --- | --- |
| Windows Terminal 1.22+, Windows 11 | `sixel-wt detect`, `render`; reflow, лимит 1000×1000 |
| VS Code Linux (Ubuntu/EndeavourOS) | `sixel-vscode detect`, `render`; enableImages и gpuAcceleration |
| WezTerm Linux | `render -o`, при желании stdout |
| Kitty | только `detect` (должен быть exit 2) и `render -o` |

Скриншоты ручных проверок складываются в `docs/screenshots/` при изменении
поведения. Автоматизировать сравнение пикселей не нужно: golden-байты потока
надёжнее.

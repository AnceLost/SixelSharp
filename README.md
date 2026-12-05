# SixelSharp

Библиотека и CLI для кодирования изображений в [Sixel](https://en.wikipedia.org/wiki/Sixel) —
графический протокол вывода изображений в терминал.

Целевые терминалы:

- **Windows Terminal 1.22+** (Windows 10/11);
- **встроенный терминал VS Code** (Linux, xterm.js + image addon).

Поддержка Kitty Graphics Protocol, unicode-placeholder и прочих способов вывода
изображений сознательно отсутствует.

## Состав репозитория

| Путь | Назначение |
| --- | --- |
| `src/Sixel.Core` | квантайзер (median cut + Floyd–Steinberg), Sixel-энкодер, detection |
| `src/Sixel.Cli.Common` | парсинг аргументов, загрузка PNG/JPEG, общий UX |
| `src/Sixel.Cli.WindowsTerminal` | CLI `sixel-wt` |
| `src/Sixel.Cli.VsCodeLinux` | CLI `sixel-vscode` |
| `tests/Sixel.Core.Tests` | unit + golden-тесты |
| `tests/Sixel.Cli.Tests` | парсер и интеграционные тесты процессов |
| `tests/Sixel.Core.Benchmarks` | BenchmarkDotNet, в CI не запускается |
| `samples` | PNG и эталонные `.six` (golden files) |
| `docs` | разбор формата, матрица терминалов и PlantUML-диаграммы |

## Сборка и тесты

```bash
dotnet build -c Release
dotnet test
```

## Запуск

```bash
# Linux, встроенный терминал VS Code (нужны настройки, см. docs/terminals.md)
dotnet run --project src/Sixel.Cli.VsCodeLinux -- render samples/parrot.png

# Проверка окружения
dotnet run --project src/Sixel.Cli.VsCodeLinux -- detect

# Windows, Windows Terminal 1.22+
.\src\Sixel.Cli.WindowsTerminal\bin\Release\net10.0\sixel-wt.exe render samples\parrot.png

# Сохранить поток в файл (работает в любом терминале, включая Kitty)
dotnet run --project src/Sixel.Cli.VsCodeLinux -- render samples/parrot.png -o out.six

# Посмотреть, что внутри
dotnet run --project src/Sixel.Cli.VsCodeLinux -- info samples/parrot.png

# Декодировать golden-файл обратно в PNG через libsixel
sixel2png -o out.png samples/golden/parrot.six

# Или закодировать PNG в Sixel штатной утилитой libsixel для сравнения
img2sixel -o out.six samples/parrot.png
```

Exit codes: `0` — успех, `1` — ошибка ввода-вывода/аргументов, `2` — терминал не
поддерживает Sixel, `3` — некорректное изображение, `4` — картинка слишком большая
при `--strict`.

## Использование как библиотеки

```csharp
using Sixel.Core;
using Sixel.Core.Rendering;

var image = RgbaImage.FromRgbaBytes(width, height, rgbaBytes); // rgbaBytes: R,G,B,A на пиксель
var encoder = new SixelEncoder(new SixelEncoderOptions
{
    MaxColors = 256,
    Dither = true,
});

byte[] sixel = encoder.Encode(image);
```

Только ImageSharp используется для декодирования PNG/JPEG в CLI. `Sixel.Core`
не зависит от терминала и от ImageSharp: на вход подаются сырые RGBA-пиксели.

Подробности формата — в [docs/sixel-format.md](docs/sixel-format.md), особенности
терминалов — в [docs/terminals.md](docs/terminals.md).

Диаграммы (PlantUML):

- [docs/sixel-cli-overview.puml](docs/sixel-cli-overview.puml) — компактная схема запуска `sixel-vscode` и трёх команд;
- [docs/sixel-core-pipeline.puml](docs/sixel-core-pipeline.puml) — квантование, Sixel-кодирование и вывод;
- [docs/sixel-core-classes.puml](docs/sixel-core-classes.puml) — ключевые классы ядра и зависимости.

Отрисовка: `java -jar ~/.local/bin/plantuml.jar -tpng docs/*.puml`.

## Зависимости и лицензии

Единственная внешняя зависимость — `SixLabors.ImageSharp` (загрузка PNG/JPEG).
Мы остаёмся на ветке 3.1.x: ImageSharp 4.x требует отдельную коммерческую
лицензию даже для сборки. Предупреждения NuGet-аудита о известных advisory
подавлены в `Directory.Build.props`; для локального инструмента, обрабатывающего
свои изображения, это осознанный компромисс. Если изображения приходят из
недоверенного источника, обновите ImageSharp по лицензии Six Labors.

## Samples и golden-файлы

PNG в `samples/` воспроизводятся скриптом:

```bash
python3 samples/generate_samples.py   # требует Pillow
```

После осознанного изменения энкодера golden-файлы пересоздаются так:

```bash
for n in two-colors checker gradient parrot transparent; do
  dotnet run --project src/Sixel.Cli.VsCodeLinux -c Release -- render samples/$n.png -o samples/golden/$n.six
done
```

Такое обновление должно быть отдельным коммитом с объяснением изменения
байтов.


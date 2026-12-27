# FileExplorerFix — кнопка «Проводник» на панели WinRust без белого огрызка

Маленькая программа для [WinRust](https://github.com/HuhDept/WinRust) (панель задач `topbar`), у которого родной проводник Windows остался оболочкой. Она лечит две проблемы закреплённой кнопки «Проводник» в WinRust **v0.9.0**:

1. Клик по закреплённой кнопке «Проводник» показывает пустое или скрытое окно `explorer.exe` вместо папки.
2. Свернул окно проводника, нажал на панели кнопку окна «Этот компьютер» (второй значок папки) — вместо окна на весь экран в углу появляется **белая полоска 160×28**.

## Почему так происходит

**Белая полоска.** В WinRust v0.9.0 есть ошибка панели ([#3494](https://github.com/HuhDept/WinRust/issues/3494), исправление [#3635](https://github.com/HuhDept/WinRust/pull/3635)). После сворачивания окна в фокусе оказывается рабочий стол. Панель считает рабочий стол окном проводника (у обоих один `explorer.exe`) и сворачивает его. Свёрнутый рабочий стол остаётся на экране полоской 160×28, а окно проводника остаётся свёрнутым.

В WinRust это уже исправлено в основной ветке ([#3494](https://github.com/HuhDept/WinRust/issues/3494#issuecomment-8115534374)) и выйдет в следующем релизе после v0.9.0. Пока релиза нет, помогает эта программа.

**Пустое окно.** Когда у `explorer.exe` нет видимых окон, topbar показывает первое скрытое окно того же процесса — это не папка.

## Что делает FileExplorerFix

- `FileExplorerFix.exe` становится целью ярлыка «Проводник». Клик по кнопке на панели:
  - разворачивает уже открытое окно проводника на весь экран;
  - или открывает «Этот компьютер» и разворачивает новое окно.
- В фоне работает маленький сторож. Если панель свернула рабочий стол (белая полоска), сторож за ~0,1 с возвращает рабочий стол на место и разворачивает окно проводника. Сторож запускается сам при входе в Windows (ключ `FileExplorerFix` в автозагрузке `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`) и работает сразу после перезагрузки — кликать по кнопке для этого не нужно.
- Сторож также разворачивает окно проводника, если оно показалось огрызком 160×28 или оказалось за экраном.
- Сторож завершается сам через 45 секунд после закрытия последнего окна проводника (сторож из автозагрузки не завершается).

Вид кнопки не меняется: имя ярлыка и значок остаются прежними, порядок кнопок на панели сохраняется.

## Что нужно

- Windows 10 или 11.
- WinRust с панелью `topbar`, оболочка — **родной проводник Windows** (`explorer.exe`). Если в WinRust включена замена проводника (`rust-explorer` / `rs-desktop`), эта программа не нужна: там ошибка исправлена в основной ветке WinRust.

## Установка

1. Скачай `FileExplorerFix.exe` и `install.ps1` из этого репозитория (или весь архив релиза).
2. Положи их в одну папку и запусти в PowerShell:

   ```powershell
   powershell -ExecutionPolicy Bypass -File install.ps1
   ```

   Скрипт:
   - копирует `FileExplorerFix.exe` в `%LOCALAPPDATA%\Programs\FileExplorerFix`;
   - находит закреплённый ярлык «Проводник» в `%APPDATA%\Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar` (и его копию в `%APPDATA%\topbar-taskband\backup`);
   - сохраняет оригинал как `Файл.lnk.orig` и перенаправляет ярлык на `FileExplorerFix.exe` (значок и имя те же);
   - перезапускает панель WinRust;
   - прописывает сторожа в автозагрузку Windows и запускает его сейчас.

3. Готово. Нажми кнопку «Проводник» на панели — откроется «Этот компьютер» на весь экран.

Если закреплённого ярлыка «Проводник» нет, скрипт создаст `File Explorer.lnk` и добавит его первым в `%APPDATA%\topbar-pin-order.txt`.

### Автоустановка одной командой

```powershell
irm https://raw.githubusercontent.com/Lyovam/winrust-explorer-fix/main/install-online.ps1 | iex
```

## Удаление

```powershell
powershell -ExecutionPolicy Bypass -File install.ps1 -Uninstall
```

Скрипт останавливает сторожа, возвращает оригинальные ярлыки из `.orig`, удаляет программу и перезапускает панель. После обновления WinRust до версии с исправлением [#3494](https://github.com/HuhDept/WinRust/issues/3494) программу можно удалить.

## Сборка

Нужен только Windows (компилятор C# входит в .NET Framework 4.x):

```bat
build.bat
```

## English

A tiny helper for [WinRust](https://github.com/HuhDept/WinRust) `topbar` v0.9.0 when native Windows Explorer is the shell. It fixes two problems of the pinned File Explorer button:

1. The pin shows a hidden/blank `explorer.exe` window instead of a folder window.
2. After you minimize Explorer and click its window button on the bar, the bar minimizes the desktop instead (WinRust issue [#3494](https://github.com/HuhDept/WinRust/issues/3494), fixed in WinRust main by [#3635](https://github.com/HuhDept/WinRust/pull/3635), next release). The desktop stays on screen as a small white 160×28 strip.

The pinned shortcut now points to `FileExplorerFix.exe`: it maximizes an existing Explorer window or opens "This PC" maximized. A hidden watchdog restores the desktop and maximizes the Explorer window when the strip bug fires. The installer adds the watchdog to the current user's Run key, so it starts at sign-in and works right after a reboot.

Install: put `FileExplorerFix.exe` and `install.ps1` in one folder and run `powershell -ExecutionPolicy Bypass -File install.ps1`. Or run `irm https://raw.githubusercontent.com/Lyovam/winrust-explorer-fix/main/install-online.ps1 | iex`. Uninstall with `install.ps1 -Uninstall`. Build with `build.bat`.

## Лицензия

MIT, см. [LICENSE](LICENSE).

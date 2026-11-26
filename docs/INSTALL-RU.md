# Установка и первый запуск

## Что обнаружено на 26.11.2026

- Visual Studio Community 2022 17.14.41: `C:\Program Files\Microsoft Visual Studio\2022\Community`.
- Git: `C:\Program Files\Git\cmd\git.exe`.
- .NET SDK: 9.0.318 и 10.0.401.
- Unity Hub / Editor не обнаружены в проверенных каталогах и записях установки.
- `vswhere` не подтвердил workload ManagedGame, компонент Unity и C++ x86/x64.
- Каталоги MSVC и стандартного Windows 10 SDK не найдены.

Поиск существующих проектов: `ProjectVersion.txt` не найден в профиле пользователя,
Program Files, Program Files (x86), C:\Games, C:\AITEMP и доступном OneDrive.
Недоступные папки не просматривались. Если у вас есть проект в другом месте, сообщите путь:
мы используем его после проверки, а не создаём вторую копию игры.

## 1. Установить Unity Hub

1. Открыть https://unity.com/download.
2. Скачать Unity Hub для Windows и установить.
3. Запустить Hub и войти в свой Unity ID.
4. В разделе лицензий настроить доступную для вашего аккаунта лицензию.
   Условия использования проверять в Hub; платные подписки здесь не оформляются.

## 2. Установить точную версию Editor

1. Открыть https://unity.com/releases/editor/whats-new/6000.3.29f1.
2. Выбрать установку через Hub. Нужна **6000.3.29f1**, ветка **6.3 LTS**.
3. Если кнопки нет, открыть архив Unity из Hub и найти этот же номер.
4. Для первой сборки нужен Windows Standalone Player. Поддержка Mono для Windows
   обычно входит в Windows Editor; её наличие дополнительно проверит сборка.
5. Windows Build Support (IL2CPP) можно установить дополнительно для будущей сборки IL2CPP.
6. Дождаться полного завершения загрузки и установки.

Не устанавливайте другую ветку вместо указанной, не сообщив об этом.
Скрипт проекта намеренно проверяет точный номер Editor.

## 3. Донастроить Visual Studio

1. Открыть «Visual Studio Installer» через меню Пуск.
2. У Visual Studio Community 2022 нажать «Изменить».
3. Выбрать «Разработка игр с помощью Unity» / Game development with Unity.
4. Проверить наличие Visual Studio Tools for Unity.
5. Если планируется IL2CPP: добавить MSVC C++ x64/x86 и Windows SDK 10.0.19041.0 или новее.
6. Применить изменения и дождаться окончания.

Повторно устанавливать всю Visual Studio не нужно.

## 4. Открыть подготовленный проект

1. Unity Hub → Projects → Add → Add project from disk.
2. Выбрать папку **FROOOFast**, содержащую Assets, Packages, ProjectSettings.
3. Открыть её версией 6000.3.29f1.
4. Дождаться Package Manager и компиляции. При первом запуске нужен доступ к реестру пакетов Unity.
5. После успешной компиляции автоматически выполняется ProjectBootstrap.Prepare:
   создаётся URP asset и renderer, назначаются материалы и стартовая сцена для сборки.
6. В Project открыть Assets → FROOOFast → Scenes → Startup.
7. Нажать Play. Ожидаются зелёная поверхность, белый куб, заголовок FROOOFast и кнопка Exit.
8. Нажать Exit. В редакторе это останавливает Play Mode.

Если автоматическая настройка не выполнилась, открыть меню
FROOOFast → 01 Prepare startup project. Затем 02 Validate startup scene.
Ошибка Console требует исправления, а не пропуска шага.

## 5. Собрать Windows x64

В редакторе:

1. File → Build Profiles → выбрать или добавить Windows.
2. Выбрать Intel/AMD 64-bit, переключить активную платформу на Windows.
3. Меню FROOOFast → 03 Build startup Windows x64.
4. При успехе появится Builds/Windows-x64/FROOOFast.exe и файлы рядом.

Или закрыть проект в редакторе и из PowerShell в папке FROOOFast выполнить:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Build-Windows.ps1
```

Bypass относится только к этому процессу PowerShell, настройки системы не изменяются.
Если Editor установлен в другом месте:

```powershell
.\tools\Build-Windows.ps1 -UnityEditor 'D:\ActualUnityPath\Editor\Unity.exe'
```

Сборка использует Mono и Development только для задачи 01. Команда не устанавливает программы,
не активирует лицензию и не запускает готовый Player вместо вас.
Не включайте -nographics в проверку игрового окна.

## 6. Проверить готовое приложение

1. Открыть Builds/Windows-x64/FROOOFast.exe двойным щелчком.
2. Убедиться, что окно действительно отображает стартовую сцену без розовых материалов.
3. Нажать Exit и убедиться, что процесс завершился.
4. Дополнительно выполнить:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Test-Player.ps1
```

Откроется настоящее окно примерно на 3 секунды. Скрипт фиксирует появление окна,
кадры, URP, код выхода и JSON-отчёт. Это технический smoke check, не проверка красоты графики.
Отчёты находятся в BuildReports, лог сборки — Logs/build-windows.log.

Затем сообщите: «Unity установлена, проект открыт» и передайте ошибки Console, если есть.
После этого можно продолжить фактическую компиляцию и проверку задачи 01.
Папку Builds нужно передавать целиком, не один exe.

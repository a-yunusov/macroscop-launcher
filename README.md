# Macroscop Launcher

Минималистичный лаунчер [Macroscop Client](https://macroscop.com) с автоматическим подключением к доступному серверу из списка.

![Platform](https://img.shields.io/badge/platform-Windows%20%7C%20Linux-blue)
![.NET](https://img.shields.io/badge/.NET-10-purple)
![Avalonia](https://img.shields.io/badge/Avalonia-12.2-green)

## Что делает

1. Проверяет TCP-доступность серверов Macroscop по порядку приоритета.
2. Запускает клиент с параметрами первого ответившего сервера.
3. Уходит в трей, не висит в панели задач.

Если ни один сервер не отвечает — показывает ошибку и предлагает повторить.

## Возможности

- **Приоритет серверов** — порядок в списке = порядок проверки.
- **Настраиваемый таймаут** TCP-проверки (по умолчанию 1500 мс).
- **Единые креды** для всех серверов (логин/пароль).
- **Обработка запущенного клиента** — спрашивает, закрыть ли существующий процесс, или закрывает молча.
- **Трей** с меню: Открыть / Подключиться / Настройки / Выход.
- **Поддержка Linux**: нативный flatpak-клиент и Windows-версия под Wine.
- **Конфиг** в JSON, лог ошибок в `%LOCALAPPDATA%\Programs\MacroscopLauncher\` (Win) или `~/.local/share/MacroscopLauncher/` (Linux).

## Скриншоты

### Главное окно

<img width="400" height="236" alt="image" src="https://github.com/user-attachments/assets/6c6f61b1-1447-4494-9fa7-789de607da48" />


### Окно настроек

<img width="450" height="550" alt="image" src="https://github.com/user-attachments/assets/0b49b118-cb3a-4de1-8a2a-bffb781aa02c" />

## Конфигурация

Файл `config.json` хранится в:
* **Windows:** `%LOCALAPPDATA%\Programs\MacroscopLauncher\config.json`
* **Linux:** `~/.local/share/MacroscopLauncher/config.json`

## Логирование

Записываются только ошибки в файл `errors.log` (находится в той же папке, что и конфиг).  
**Ротация:** 1 МБ × 2 файла.

## Сборка

**Windows (x64):**
```bash
dotnet publish MacroscopLauncher/MacroscopLauncher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish/win
```

**Linux (x64):**
```bash
dotnet publish MacroscopLauncher/MacroscopLauncher.csproj -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish/linux
```

## Структура

```text
MacroscopLauncher/
├─ MacroscopLauncher.csproj
├─ Program.cs
├─ SingleInstance.cs
├─ Models.cs
├─ Services/
│  ├─ Storage.cs          # Пути, конфиг, лог
│  ├─ ServerProbe.cs      # TCP-проверка
│  └─ ClientLauncher.cs   # Запуск клиента (Win/Wine/flatpak)
├─ ViewModels/
│  ├─ MainViewModel.cs
│  └─ SettingsViewModel.cs
└─ Views/
   ├─ MainWindow.axaml
   ├─ SettingsWindow.axaml
   └─ ConfirmWindow.axaml
```


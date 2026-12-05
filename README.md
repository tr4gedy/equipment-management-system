# Organization IT Equipment Management System

Веб-приложение для учёта компьютерного оборудования организации. Серверная часть — ASP.NET Core Web API на .NET 9, данные хранятся в PostgreSQL через Entity Framework Core/Npgsql. Клиент — отдельный HTML/JavaScript-фронтенд без отдельной сборки Node.js. Автоматизированные проверки реализованы на xUnit.

## Содержание

- [Возможности](#возможности)
- [Архитектура](#архитектура)
- [Модель данных](#модель-данных)
- [API](#api)
- [Требования](#требования)
- [Настройка и запуск](#настройка-и-запуск)
- [Сборка и тесты](#сборка-и-тесты)
- [Документы этапов](#документы-этапов)
- [Ограничения](#ограничения)

## Возможности

- Реестр компьютеров, комплектующих и периферийного оборудования.
- Фильтрация оборудования по категории и статусу.
- Создание, просмотр, редактирование и удаление помещений, сотрудников и оборудования.
- Регистрация осмотров, ремонтов, замен комплектующих и перемещений.
- История обслуживания выбранного устройства.
- Проверка уникальности инвентарных и серийных номеров, а также email сотрудников.
- Защита от удаления помещения или сотрудника, пока к нему привязано оборудование.
- `ProblemDetails` для API-ошибок и заголовок `X-Correlation-Id` для корреляции запросов.

Категории оборудования: `Computer`, `Component`, `Peripheral`. Статусы: `Available`, `InUse`, `InMaintenance`, `Decommissioned`. Виды обслуживания: `Inspection`, `Repair`, `ComponentSwap`, `Relocation`.

## Архитектура

```text
Браузер (frontend/index.html + app.js + config.js)
                       │ HTTP/JSON, CORS
                       ▼
ASP.NET Core API (EquipmentController, /api/v1)
              ┌────────┴────────┐
              ▼                 ▼
       Modules.Assets   Modules.Maintenance
              └────────┬────────┘
                       ▼
          EquipmentDbContext / EF Core
                       ▼
                  PostgreSQL
```

Основные части решения:

- `src/EquipmentTracker.Api/Domain/` — доменные сущности и перечисления.
- `src/EquipmentTracker.Api/Contracts/` — DTO, интерфейсы сервисов и формат результатов операций.
- `src/EquipmentTracker.Api/Data/EquipmentDbContext.cs` — контекст EF Core и конфигурация таблиц, индексов и связей.
- `src/EquipmentTracker.Api/Modules/Assets/AssetRegistryService.cs` — справочники и реестр оборудования.
- `src/EquipmentTracker.Api/Modules/Maintenance/MaintenanceService.cs` — обслуживание и история перемещений.
- `src/EquipmentTracker.Api/Controllers/EquipmentController.cs` — HTTP API.
- `frontend/index.html` — разметка веб-интерфейса.
- `frontend/app.js` — логика интерфейса и вызовы REST API.
- `frontend/config.js` — базовый URL API для отдельного фронтенда.
- `tests/EquipmentTracker.Tests/AssetRegistryUnitTests.cs` и `AssetCrudTests.cs` — модульные тесты.
- `tests/EquipmentTracker.Tests/EquipmentPostgreSqlIntegrationTests.cs` — интеграционный тест PostgreSQL.
- `docs/` — отчёты этапов курсового проектирования.

## Модель данных

| Таблица | Назначение |
|---|---|
| `locations` | Здания, помещения и описание |
| `employees` | Ответственные сотрудники; email имеет уникальный индекс |
| `equipment_assets` | Инвентарные сведения, категория, статус, характеристики `jsonb`, ссылки на помещение и сотрудника |
| `maintenance_records` | История обслуживания, стоимость, исполнитель и сведения о перемещении |

В PostgreSQL заданы уникальные индексы для инвентарного номера, серийного номера и email. Удаление помещения/сотрудника с привязанными активами отклоняется с `409 Conflict`. Удаление актива каскадно удаляет записи его истории.

## API

Базовый путь: `/api/v1`.

| Метод | Endpoint | Назначение |
|---|---|---|
| `GET`, `POST` | `/api/v1/locations` | Список помещений, создание помещения |
| `PUT`, `DELETE` | `/api/v1/locations/{id}` | Изменение и удаление помещения |
| `GET`, `POST` | `/api/v1/employees` | Список сотрудников, создание сотрудника |
| `PUT`, `DELETE` | `/api/v1/employees/{id}` | Изменение и удаление сотрудника |
| `GET` | `/api/v1/assets?category=&status=` | Реестр с необязательными фильтрами |
| `POST` | `/api/v1/assets` | Регистрация оборудования |
| `GET`, `PUT`, `DELETE` | `/api/v1/assets/{id}` | Карточка, изменение и удаление оборудования |
| `POST`, `GET` | `/api/v1/assets/{id}/maintenance` | Запись обслуживания и просмотр истории |
| `GET` | `/health` | Проверка доступности API |

Категории, статусы и типы в JSON передаются числовыми значениями enum. Для большинства POST-операций при успехе возвращается `201 Created`; DELETE возвращает `204 No Content`. Ошибки оформляются как `application/problem+json`.

## Требования

- .NET SDK 9.
- Docker Desktop или Docker Engine с Docker Compose для PostgreSQL и интеграционных тестов.
- Python 3, если фронтенд запускается отдельным статическим сервером.

## Настройка и запуск

### 1. Создать локальный `.env`

Из корня репозитория:

```powershell
Copy-Item .env.example .env
```

Откройте `.env` и задайте `POSTGRES_PASSWORD` и такой же пароль в `ConnectionStrings__Postgres`. Файл `.env` исключён из Git. Не помещайте реальные секреты в исходники или Docker-образ.

В текущем `.env.example` API слушает `http://localhost:5080`; PostgreSQL публикуется на `localhost:5433`, поскольку порт стандартного PostgreSQL может быть занят локальной службой.

### 2. Запустить PostgreSQL

Из корня проекта, где находится `.env`:

```powershell
docker compose up --pull always -d
docker compose ps
```

Compose ожидает `.env` и использует `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD`, `POSTGRES_PORT`. Данные PostgreSQL сохраняются в именованном volume `pgdata`.

### 3. Запустить API

В отдельном терминале из корня проекта:

```powershell
dotnet run --project src/EquipmentTracker.Api
```

Приложение загружает `.env` из корня репозитория, создаёт схему при старте через EF Core `EnsureCreatedAsync` и слушает URL из `ASPNETCORE_URLS`. При стандартном `.env.example` API доступен по адресу:

- API: `http://localhost:5080`
- Проверка: `http://localhost:5080/health`

В `Program.cs` включена раздача файлов из `frontend/`, поэтому интерфейс также доступен по `http://localhost:5080/`.

### 4. Запустить фронтенд отдельно (необязательно)

В отдельном терминале из корня проекта:

```powershell
python -m http.server 5500 --directory frontend
```

Откройте `http://localhost:5500`. API URL задаётся в `frontend/config.js` (`http://localhost:5080/api/v1`). CORS разрешён для перечисленных в конфигурации локальных frontend origins.

## Сборка и тесты

Из корня проекта:

```powershell
dotnet restore EquipmentTracker.slnx
dotnet build EquipmentTracker.slnx --configuration Release
dotnet test EquipmentTracker.slnx --configuration Release
```

Интеграционный тест поднимает PostgreSQL через Testcontainers и требует работающий Docker daemon. Unit-тесты используют EF Core InMemory.

### Текущее состояние схемы

Схема создаётся методом `EnsureCreatedAsync` при запуске приложения. EF Core migration-файлы в репозитории пока не добавлены; команды `dotnet ef migrations add` и `dotnet ef database update` не являются текущим подтверждённым процессом обновления схемы.

## Документы этапов

Отчёты по курсовому проектированию находятся в `docs/`:

- `docs/Курсовое_проектирование_01_Разработка_перечня_артефактов_и_протоколов_проекта.md`
- `docs/Курсовое_проектирование_02_Настройка_работы_системы_контроля_версий_типы_импортируемых_файлов_пути_.md`
- `docs/Курсовое_проектирование_03_Разработка_и_интеграция_модулей_проекта_в_режиме_командной_работы.md`
- `docs/Курсовое_проектирование_04_Отладка_отдельных_модулей_программного_проекта.md`
- `docs/Курсовое_проектирование_05_Инспекция_кода_модулей_проекта.md`

GitHub Actions workflow проверяют соответствующие этапы и расположены в `.github/workflows/`:

- `.github/workflows/stage-1-artifacts-and-protocols.yml`
- `.github/workflows/stage-2-version-control.yml`
- `.github/workflows/stage-3-module-integration.yml`
- `.github/workflows/stage-4-module-debugging.yml`
- `.github/workflows/stage-5-code-inspection.yml`.

## Ограничения

- Аутентификация и авторизация пользователей не реализованы. Не выставляйте API в недоверенную сеть без дополнительной защиты.
- Идемпотентные ключи для повторных POST-запросов не реализованы.
- Текущая автоматическая инициализация использует `EnsureCreatedAsync`; для эволюции production-схемы нужны EF Core migrations.
- `.env.example` содержит только примерные локальные параметры. Перед запуском задайте собственный пароль, не публикуя `.env`.

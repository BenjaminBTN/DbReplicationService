# DbReplicationService

Сервис Windows (.NET 8 Worker Service) для репликации данных из **MSSQL** в **PostgreSQL**.

## Архитектура

```
src/
├── DbReplicationService.Domain              # Сущности и интерфейсы
│   ├── Entities/MetornetStatistics.cs        # Модель данных
│   └── Repositories/
│       ├── ISourceMetornetStatisticsRepository.cs
│       ├── ITargetMetornetStatisticsRepository.cs
│       └── IUnitOfWork.cs
├── DbReplicationService.DataAccess.MSSQL     # Чтение из MSSQL
│   ├── Data/MssqlConnectionFactory.cs
│   └── Repositories/SourceMetornetStatisticsRepository.cs
├── DbReplicationService.DataAccess.PostgreSQL # Запись в PostgreSQL
│   ├── Data/PostgresConnectionFactory.cs
│   ├── Data/UnitOfWork.cs
│   └── Repositories/TargetMetornetStatisticsRepository.cs
└── DbReplicationService.Worker              # Background Service
    ├── Program.cs                            # Точка входа
    ├── Worker.cs                             # Логика репликации
    ├── appsettings.json
    └── appsettings.schema.json

tests/
└── DbReplicationService.Tests               # xUnit + Moq
    └── WorkerTests.cs                        # 16 тестов
```

## Принцип работы

1. **Worker** запускается как `BackgroundService` и работает в бесконечном цикле.
2. При старте:
   - Проверяет/создаёт целевую таблицу в PostgreSQL (`EnsureTableExistsAsync`).
   - Определяет начальный `REC_NO`:
     - Если в target есть записи — продолжает с последнего `REC_NO`.
     - Если target пуст — берёт `MAX(REC_NO)` из source (не реплицирует всю историю).
3. В каждом цикле:
   - Читает записи из source (`SELECT ... WHERE REC_NO > @lastRecNo ORDER BY REC_NO`).
   - Вставляет новые записи в target в рамках одной транзакции (`INSERT ... ON CONFLICT (REC_NO) DO NOTHING`).
   - Фиксирует транзакцию; при ошибке пауза до следующей попытки.
4. **Recovery mode**: при сбое цикла репликации `BatchSizeLimit` временно ограничивает размер батча до успешной обработки, после чего лимит снимается.

## Конфигурация (`appsettings.json`)

| Путь | Тип | По умолч. | Описание |
|------|-----|-----------|----------|
| `ConnectionStrings:MssqlTestDb` | string | — | Строка подключения к MSSQL (source) |
| `ConnectionStrings:PostgresTestDb` | string | — | Строка подключения к PostgreSQL (target) |
| `Replication:PollingIntervalMs` | int | 5000 | Пауза между циклами, мс |
| `Replication:BatchSizeLimit` | int | 0 | Лимит записей за батч (0 — без лимита) |
| `Serilog:MaxLogFileCount` | int | 30 | Количество хранимых файлов логов |

## Модель данных (`MetornetStatistics`)

| Поле | Тип | Описание |
|------|-----|----------|
| `RecNo` | int | Первичный ключ, порядковый номер записи |
| `Name` | string? | Название |
| `Address` | int? | Адрес |
| `Pax` | int? | Количество пассажиров |
| `Alarms` | int? | Количество тревог |
| `TimeOfEvent` | DateTime? | Время события |
| `StatusCode` | int? | Код статуса |
| `RndAlarms` | int? | Случайные тревоги |
| `MetorId` | int? | Идентификатор метеора |

## Установка как Windows Service

```powershell
dotnet publish src/DbReplicationService.Worker -c Release -o publish -r win-x64 --self-contained true
sc.exe create DbReplicationService binPath="C:\путь\к\publish\DbReplicationService.Worker.exe" start=auto
sc.exe start DbReplicationService
```

## Логи: 

`%ProgramData%\DbReplicationService\logs\log-{date}.log`

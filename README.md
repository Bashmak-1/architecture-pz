# Архітектура програмного забезпечення: практичні роботи 1-9

Наскрізний проєкт «Замовлення» (ASP.NET Core, net9.0, EF Core + SQLite). Кожна папка містить стан коду після відповідної роботи.

| Папка | Практичне заняття | Перевірок |
|---|---|---|
| [pz1](pz1) | Чиста архітектура та Domain-Driven Design | 16 |
| [pz2](pz2) | Event-Driven Design | 19 |
| [pz3](pz3) | Принципи SOLID | 23 |
| [pz4](pz4) | Dependency Injection | 29 |
| [pz5](pz5) | Repository Pattern та Unit of Work | 33 |
| [pz6](pz6) | Мапінг об'єктів та розмежування моделей даних | 39 |
| [pz7](pz7) | Архітектурні стилі та компроміси в розподілених системах (аналіз, без коду) | - |
| [pz8](pz8) | Валідація даних та бізнес-правил | 57 |
| [pz9](pz9) | Кешування (Memcached) | 65 |

## Запуск

Команди виконуються всередині папки потрібної роботи:

```bash
dotnet build
dotnet run --project tests/ArchPZ.Checks                          # автоматичні перевірки
dotnet run --project src/ArchPZ.WebApi --urls http://localhost:5080
```

Для `pz9` потрібен Memcached, інакше перевірки кешу пропускаються з повідомленням `SKIP`:

```bash
docker run -d --name archpz-memcached -p 11211:11211 memcached:1.6-alpine
```

Або API разом із Memcached: `docker compose up -d --build` у папці `pz9` (API на `http://localhost:18080`).

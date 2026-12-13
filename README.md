# TaskApi

HTTP API для списка задач на ASP.NET Core. Данные хранятся в SQLite
через Entity Framework Core.

## Требования

- .NET 10 SDK

## Первый запуск

Из корня репозитория выполни в PowerShell:

```powershell
dotnet restore .\TaskApi.sln
cd .\TaskItem
dotnet tool restore
dotnet ef database update
dotnet run --no-launch-profile -- --urls http://localhost:5056
```

Миграция создаст файл `TaskItem/tasks.db`. После первого запуска открой
http://localhost:5056/tasks. Для чистой базы ожидается `200 OK` и `[]`.

## Маршруты

| Метод | Адрес | Действие |
|---|---|---|
| GET | `/tasks` | Список всех задач |
| GET | `/tasks?isCompleted=false` | Только незавершённые задачи |
| GET | `/tasks?isCompleted=true` | Только завершённые задачи |
| GET | `/tasks/{id}` | Получить задачу по ID |
| POST | `/tasks` | Создать задачу. Пример JSON: `{"title":"Изучить EF Core"}` |
| PATCH | `/tasks/{id}/complete` | Отметить задачу выполненной |
| DELETE | `/tasks/{id}` | Удалить задачу |

Успешный `POST` возвращает `201 Created` и адрес новой задачи в заголовке
`Location`. Поле `description` необязательно.

## Тесты

Из корня репозитория:

```powershell
dotnet test .\TaskApi.Tests\TaskApi.Tests.csproj
```

Интеграционные тесты используют отдельную SQLite в памяти.
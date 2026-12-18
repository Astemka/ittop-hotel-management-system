# Ittop Hotel Management System

Веб-приложение для управления небольшим отелем: номерной фонд, бронирования, сезонные цены, услуги и инвентарь.

## Стек технологий

- **Backend:** ASP.NET Core MVC (.NET 8)
- **ORM:** Entity Framework Core (Code-First)
- **БД:** SQL Server LocalDB
- **Аутентификация:** ASP.NET Core Identity (Cookie-based)
- **Frontend:** Bootstrap 5, Razor Views

## Документация

- [Бизнес-требования (ТЗ от клиента)](docs/requirements.md)
- [Техническое ТЗ](docs/technical-spec.md)
- [Архитектура и модель данных](docs/architecture.md)

## Быстрый старт

```bash
# Клонировать репозиторий
git clone https://github.com/<your-username>/ittop-hotel-management-system.git
cd ittop-hotel-management-system

# Восстановить пакеты
dotnet restore

# Применить миграции (LocalDB должен быть установлен)
dotnet ef database update

# Запустить
dotnet run

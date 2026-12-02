# Sneget Project Management System

Внутреннее имя: **Sneget Project Management System**  
UI: **«Менеджер задач»** (UI будет переделываться отдельно)

## Стек

- ASP.NET Core 9 / EF Core / PostgreSQL
- React + Vite + TypeScript (`pm-web`) — временный каркас
- Docker Compose: `api`, `web`, `postgres`, volume артефактов

## Быстрый старт

```bash
copy .env.example .env
# заполните JWT_SIGNING_KEY, POSTGRES_PASSWORD, ADMIN_PASSWORD в .env
docker compose up --build
```

Секреты живут только в `.env` (файл в git не попадает). В `appsettings.json` секретов нет.

Сервисы слушаются на всех сетевых интерфейсах (`0.0.0.0`), не только на localhost.

**С этого ПК:**
- Web: http://localhost:3020  
- API: http://localhost:5100/api/health  
- Postgres: `localhost:5453` (учётка/пароль — из `.env`)

**Из локальной сети (другие ПК):**  
`http://<IP-этой-машины>:3020`  
Узнать IP: `ipconfig` (IPv4) или `Get-NetIPAddress -AddressFamily IPv4`.  
Пример: `http://192.168.1.10:3020`

При первом запуске на Windows откройте входящие порты 3020 и 5100 в брандмауэре (см. `scripts/open-lan-firewall.ps1`).

После первичной инициализации остаётся только локальная учётная запись **admin**.  
Остальные пользователи должны входить через LDAP/OIDC после настройки интеграции.

## Phase A (backend) — статус

| Этап | Содержание | Статус |
|------|------------|--------|
| 1 | Skeleton + Compose | ✅ |
| 2 | Домен + миграции + seed | ✅ |
| 3 | JWT + VisibilityPolicy C + тесты | ✅ |
| 4 | Tasks CRUD/workflow/claim/Done(Url)/subtasks | ✅ |
| 5–6 | Specialist/Head UI | ✅ |
| 7 | Dual-approve transfer + timeline | ✅ |
| 8 | PM projects invite/join | ✅ |
| 9 | Comments + notifications | ✅ |
| 10 | Director/department/project reports | ✅ |
| 11 | Admin memberships/roles/policies | ✅ |
| 12 | Приёмка E2E | частично (smoke-скрипты) |

### UI (этапы 5–6)

http://localhost:3020

- **Specialist**: Мой день / Очередь / Мои заявки + переключатель отдела + заявка
- **Head**: Входящие / Доска / Перенаправления / Команда / Проекты / Отчёт

Smoke: `scripts/smoke-tasks.ps1`, `smoke-transfer.ps1`, `smoke-projects.ps1`

## Документация

- **[Handoff / продолжение работы](CONTINUATION.md)** ← читать в новом чате
- [Архитектура](docs/pm_system_architecture.md)
- [Продукт](docs/product.md)

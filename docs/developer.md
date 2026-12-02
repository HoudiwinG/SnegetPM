# Руководство разработчика

Внутреннее имя: **Sneget Project Management System**. UI: **«Менеджер задач»**.

## Стек

| Слой | Технологии |
|------|------------|
| API | ASP.NET Core 9, Minimal APIs, JWT Bearer |
| Domain / App | Clean Architecture: Domain → Application → Infrastructure → Api |
| БД | PostgreSQL 16, EF Core 9 + Npgsql |
| Auth | Local password, LDAP (`System.DirectoryServices.Protocols`), OIDC exchange |
| Reports | ClosedXML (xlsx), QuestPDF (pdf) |
| Web | React 19, TypeScript, Vite 8, React Router 7 |
| Deploy | Docker Compose (postgres / api / web) |

Solution: `src/Sneget.Pms.sln`.

## Структура репозитория

```
src/
  Pm.Domain/          # entities, enums, PermissionKeys
  Pm.Application/     # contracts, TaskWorkflow, VisibilityPolicy, WorkCalendar
  Pm.Infrastructure/  # EF, services, auth, jobs, storage
  Pm.Api/             # Program.cs, Endpoints/, EnvFileLoader
  Pm.Tests/
pm-web/               # SPA
docs/                 # эта документация
scripts/              # DemoSeed, SeedPmDirector, LDAP proxy
docker-compose.yml
.env.example
```

## Локальный запуск

### Docker (основной путь)

1. Скопировать `.env.example` → `.env`, заполнить обязательные переменные.
2. `docker compose up -d --build`
3. UI: http://localhost:3020 · API: http://localhost:5100 · Postgres host: `localhost:5453`

Обязательные секреты: `POSTGRES_PASSWORD`, `JWT_SIGNING_KEY` (≥32 символа), `ADMIN_PASSWORD`, строка БД для локального `dotnet run`.

После правок фронта нужен **rebuild web** (`docker compose up -d --build web`) — порт 3020 отдаёт собранный nginx, не Vite HMR.

### Dev без Docker web

- API: `dotnet run --project src/Pm.Api` (порт 5100)
- Web: `cd pm-web && npm run dev` (порт 5193, proxy `/api` → 5100)

### Seed / демо-данные

| Источник | Что делает |
|----------|------------|
| API startup (`SeedData`) | Создаёт `admin`, SystemPolicy, RBAC; чистит лишние локальные учётки (кроме `admin` и `demo.*`) |
| `scripts/DemoSeed` | Отделы + `demo.*` сотрудники/начальники, пароль `Demo123!` |
| `scripts/SeedPmDirector` | `demo.pm` (ProjectManager), `demo.director` (Director) |
| `scripts/seed-project-xyz.sql` | Демо-проект «Разработка XYZ» + задачи для Ганта |

**Создание локальных пользователей через Admin API отключено** — только LDAP/OIDC (+ защищённый `admin` и демо-скрипты).

## Архитектура слоёв

```
Pm.Api  →  Pm.Infrastructure  →  Pm.Application  →  Pm.Domain
```

- **Domain** — сущности без инфраструктуры.
- **Application** — интерфейсы сервисов, DTO, матрица переходов `TaskWorkflow`, `IVisibilityPolicy`.
- **Infrastructure** — реализации (`TaskService`, `ProjectService`, `AuthService`, EF).
- **Api** — маршруты в `Program.cs` и `Endpoints/*.cs`.

Миграции: `Pm.Infrastructure/Persistence/Migrations/`. При старте API: migrate + seed.

## Роли и доступ

### SystemRole (операционные)

`Specialist`, `DepartmentHead`, `ProjectManager`, `Director`, `Admin`.

- Specialist / Head — **scoped** к отделу (`ScopeDepartmentId`).
- PM / Director / Admin — глобальные.

### AccessRole + permissions

Каталог `PermissionKeys`. Seed `RbacSeed` связывает built-in роли с правами. Админ может менять матрицу в UI. JWT **не** содержит permissions — они резолвятся при запросе (`PermissionResolver` → `VisibilityActor`).

### Visibility (кратко)

| Роль | Видит |
|------|--------|
| Specialist (вариант C) | Свои задачи + неназначенный Backlog/Rejected своего отдела |
| Head | Полная доска отдела |
| PM | Задачи с `ProjectId`, управление проектами |
| Director | Проекты/план/отчёты; заявки в отдел; **не** операционная доска без доп. ролей |
| Admin | Всё |

Мутация задачи: Admin, Head отдела, исполнитель, либо PM если задача проектная.

## Жизненный цикл задачи

Статусы: `Backlog → Doing | Blocked | TransferPending | Review → Done` · `Rejected` (для заявок).

| Создание | API | Source / WorkType |
|----------|-----|-------------------|
| Начальник (операционка) | `POST /api/tasks/` без projectId | HeadCreated / Operational |
| PM / Head (проект) | `POST /api/tasks/` + projectId | ProjectPlanning / Project |
| Заявка в отдел | `POST /api/tasks/department-request` | DepartmentRequest / Operational |
| Подзадача | `POST /api/tasks/{id}/subtasks` | наследует родителя; depth ≤ 5 |

Ключевые действия: claim, assign, reject (только заявки), transition, close (+ Effect + артефакт), transfer (dual-approve при смене отдела).

Сроки по умолчанию (`WorkCalendar`): P1 +4ч, P2 +1д, P3 +3д, P4 +30д. WIP-лимит: policy `SpecialistWipLimit` (по умолчанию 25).

## Основные группы API

| Группа | Префикс / файлы |
|--------|-----------------|
| Auth / me | `/api/auth/*`, `/api/me`, `/api/me/my-day`, `/api/me/requests` |
| Departments | `/api/departments`, `.../board`, `.../members` |
| Tasks | `/api/tasks/*` — `TaskEndpoints`, artifacts, comments, timeline, transfer |
| Transfers | `/api/transfers/queue` + approve/reject |
| Projects | `/api/projects/*` — invite/join, plan, files |
| Notifications | `/api/notifications` |
| Reports | `/api/reports/*` |
| Admin | `/api/admin/*` |

Health: `/api/health`, `/live`, `/ready`.

## Frontend (`pm-web`)

- Точка входа: `src/App.tsx` + `AuthContext` (токен `sneget_pms_token`, отдел `sneget_pms_dept`).
- Layouts: `AppShell` (specialist/head/admin), `PmLayout` (pm/director).
- Общие: `TaskDrawer`, `TaskCard`, `TopBar`, `NotificationsBell`.
- Стили: один файл `app-ui.css` (без UI-kit).
- События: `pms:open-create-task`, `pms:tasks-changed`.

Маршруты по ролям — см. [users.md](./users.md).

## Инфраструктурные детали

- Артефакты: локальный FS (`ArtifactStorage`), max ~20 МБ; job retention 6м → archive → delete (~30м).
- Ручной запуск retention: `POST /api/admin/jobs/retention/run`.
- LDAP/SMTP: env и/или Admin → Интеграции (хранилище в БД).
- Audit: события логина, impersonate, админ-действия.

## Тесты

`src/Pm.Tests` — workflow и visibility. Запуск: `dotnet test src/Pm.Tests`.

## Конвенции при разработке

1. Не ломать visibility Specialist C и dual-approve transfer.
2. Не упрощать multi-dept membership до одного `user.departmentId`.
3. Секреты — только `.env` / env vars, не в compose/appsettings в git.
4. Новые права — через `PermissionKeys` + seed/admin UI, не только хардкод роли в endpoint (по возможности выравнивать оба слоя).
5. После UI-правок в Docker — rebuild `web`.

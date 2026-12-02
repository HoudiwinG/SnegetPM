# Handoff / Continuation — SnegetPM

**Дата снимка:** 2026-08-05  
**Meta:** `GET /api/meta` → `phase: C`, `stage: 26`  
**Транскрипт чата:** `agent-transcripts/57a56d1c-6cb4-47de-956c-b42b4fa330b1`  
**Репозиторий:** `C:\SnegetPM` (на момент снимка **не** git-repo; история только в файлах + этом handoff)

Цель файла: продолжить работу в новом чате без потери контекста.

---

## 1. Что это

Внутренняя **Sneget Project Management System**, UI «Менеджер задач».

Стек: ASP.NET Core 9 + EF Core + PostgreSQL + React/Vite/TS (`pm-web`) + Docker Compose.

Запуск:

```bash
docker compose up --build
```

- Web: http://localhost:3020  
- API: http://localhost:5100  
- Postgres: `localhost:5453` / `pms` / `pms` / `sneget_pms`

Seed-пароль всех демо-пользователей: **`change-me`**  
Логины: `admin`, `director`, `pm`, `head.it`, `head.kipia`, `spec.dual`, `spec.it`, `spec.kipia`, `requester`

---

## 2. Статус по фазам

| Фаза | Содержание | Статус |
|------|------------|--------|
| **A** | Домен, JWT, visibility C, tasks, transfers, projects, comments, reports, admin seed | ✅ |
| **B** | Артефакты upload/download, invite/join UI, subtasks, RAG/watched, WIP, export xlsx/pdf, retention | ✅ |
| **C** | OIDC foundation, SMTP notifier, SLA dashboard, audit, health live/ready, rate limit login | ✅ (база) |
| **C+** | LDAP auth, Admin UI (tasks/users/depts), RBAC access-roles + permissions | ✅ сделано в последних сессиях |

Smoke-скрипты: `scripts/smoke-*.ps1`, оркестратор `smoke-phase-b.ps1` (допускает phase B|C).

---

## 3. Архитектура (коротко)

```
src/
  Pm.Api/              endpoints, Program.cs, Dockerfile (+ libldap)
  Pm.Application/      contracts, VisibilityPolicy, PermissionKeys usage
  Pm.Domain/           entities, enums, PermissionKeys catalog
  Pm.Infrastructure/   EF, services, Auth (JWT/LDAP/OIDC), Jobs, Seed/RbacSeed
  Pm.Tests/            visibility unit tests
pm-web/                React UI
docker-compose.yml
data/artifacts/        volume mount
```

**Visibility:** Specialist на доске — **вариант C** (свои + unassigned Backlog/Rejected).  
**Admin** обходит видимость. Director — в основном отчёты, не доски.

Миграции EF (`Pm.Infrastructure/Persistence/Migrations/`):

1. `20260804105616_InitialCreate`
2. `20260804130845_AddAuditEvents`
3. `20260805114305_AddAccessRolesAndPermissions` ← RBAC таблицы

Старт: `DbInitializer.MigrateAndSeedAsync` → migrate → `SeedData` → всегда `RbacSeed.EnsureAsync`.

---

## 4. Последние крупные изменения (то, с чего продолжать)

### 4.1 LDAP (`Ldap__*`)

- `Pm.Infrastructure/Auth/LdapOptions.cs`, `LdapCredentialValidator.cs`
- `AuthService.LoginAsync`: при `Ldap.Enabled` — service bind → search `sAMAccountName` → user bind → JWT; auto-provision локального User
- Bind пробует кандидатов: `user`, `user@domain`, `NETBIOS\user` из SearchBase
- Docker: пакеты `libldap-2.5-0`, `libsasl2-2` в `Pm.Api/Dockerfile`
- Compose: LDAP включён на `dc.example.local:389`, SearchBase `ou=users,dc=example,dc=local`, bind `svc-pms-bind` (пароль в `docker-compose.yml`)
- **Сеть:** из контейнера `api` до DC:389 **доступен без прокси**
- **Проблема:** service bind проходит на части кандидатов, но `sAMAccountName=svc-pms-bind` **не найден** в SearchBase → логин `svc-pms-bind` даёт 401. Учётка похоже только service-account; нужен реальный user из OU или другой SearchBase
- Локальный login (`admin`/`change-me`) при LDAP fail **fallback** на DEV-hash

### 4.2 Admin UI (`/admin`)

Роуты: `/admin` (задачи), `/admin/users`, `/admin/roles`, `/admin/departments`  
Guard: `RequireAuth role="admin"`, `HomeRedirect` → Admin первым.

Вкладки:

1. **Задачи** — `GET /api/admin/tasks` (фильтры отдел/user/даты/статус)
2. **Пользователи** — CRUD-ish: memberships, legacy SystemRole, **Access-роли**, impersonate, isActive
3. **Роли** — создание AccessRole, чекбоксы PermissionKeys, edit system roles’ permissions
4. **Отделы** — create/update/deactivate, members, attach users

Impersonation: `POST /api/admin/users/{id}/impersonate`, admin token в `sessionStorage`, баннер «Вернуться в Admin».

### 4.3 RBAC (Access roles)

Сущности: `AccessRole`, `PermissionDefinition`, `AccessRolePermission`, `UserAccessRole`  
Каталог ключей: `Pm.Domain/Auth/PermissionKeys.cs`  
Сид: `Pm.Infrastructure/Persistence/RbacSeed.cs`  
Резолвер: `IPermissionResolver` / `PermissionResolver` → global + by-department  
`VisibilityActor` — class с `HasPermission` / `IsAdmin` / Head|Specialist через permissions  
`CurrentUserDto.Permissions` отдаётся в login/me  

Системные роли (IsSystem): `ADMIN`, `DIRECTOR`, `PROJECT_MANAGER`, `DEPARTMENT_HEAD`, `SPECIALIST`  
Defaults permissions сидятся **только если у роли 0 прав** (чтобы правки админа не затирались).

Назначение AccessRole с `BuiltInSystemRole` **зеркалит** legacy `UserRoleAssignment` (старые if’ы в сервисах живы).

API:

- `GET/POST /api/admin/access-roles`, `GET/PUT/DELETE /api/admin/access-roles/{id}`
- `GET /api/admin/permissions`
- `POST/DELETE /api/admin/access-role-assignments`
- `GET /api/admin/users/{id}/access-roles`

---

## 5. Auth / роли — как устроено сейчас (dual track)

| Механизм | Назначение |
|----------|------------|
| `SystemRole` enum + `UserRoleAssignment` | Legacy gates в TaskService/Transfer/… |
| `AccessRole` + permissions | Админ UI, тонкая настройка, `/me.permissions` |
| OIDC | `OidcAuthService`, DevBypass кнопка на Login; Authority пустой |
| LDAP | парольный login через AD |
| JWT | `JwtTokenService`, claims role_scope |

Frontend flags (`AuthContext`): `isAdmin`, `isPm`, `isHead`, `isSpecialist`, `isImpersonating`.

---

## 6. Ключевые пути файлов

| Область | Пути |
|---------|------|
| Admin API | `src/Pm.Api/Endpoints/ReportAndAdminEndpoints.cs` |
| Tasks API | `src/Pm.Api/Endpoints/TaskEndpoints.cs`, ArtifactEndpoints |
| Auth | `src/Pm.Infrastructure/Auth/*` |
| Visibility | `src/Pm.Application/Visibility/VisibilityPolicy.cs` |
| Seed | `SeedData.cs`, `RbacSeed.cs` |
| Admin UI | `pm-web/src/pages/admin/*` |
| Guards/Shell | `pages/guards.tsx`, `components/AppShell.tsx`, `auth/AuthContext.tsx` |
| Compose | `docker-compose.yml` |

---

## 7. Открытые хвосты / следующий приоритет

1. **LDAP production-ready**
   - Подтвердить OU / реальный `samAccountName` для теста входа
   - Вынести пароль bind из compose в secrets / env file
   - Опционально LDAPS 636
   - Не логировать bindUser в warning’ах в проде (сейчас есть debug-логи кандидатов)

2. **RBAC → сервисы**
   - Сейчас permissions влияют на Visibility/Admin/флаги UI; большинство mutate-гейтов всё ещё на `SystemRole`
   - Следующий шаг: `IPermissionResolver` / `actor.HasPermission(...)` в TaskService, TransferService, ProjectService

3. **Admin polish**
   - Политики / audit UI в админке (API есть)
   - Создание локальных пользователей без LDAP
   - Не дублировать legacy SystemRole UI vs Access-роли (упростить UX)

4. **OIDC реальный IdP** — Authority/ClientId/Audience ещё пустые

5. **SMTP** — выключен; `UserNotifier` готов

6. **Git** — инициализировать репозиторий и закоммитить handoff + код (сейчас нет `.git`)

7. **Прокси** — не понадобился; если появится egress-policy — HTTP(S)_PROXY в compose для api

---

## 8. Быстрые проверки после поднятия

```powershell
# meta
Invoke-RestMethod http://localhost:5100/api/meta

# admin login + roles
$r = Invoke-RestMethod -Method Post http://localhost:5100/api/auth/login `
  -ContentType application/json -Body '{"login":"admin","password":"change-me"}'
$h = @{ Authorization = "Bearer $($r.accessToken)" }
Invoke-RestMethod http://localhost:5100/api/admin/access-roles -Headers $h
Invoke-RestMethod http://localhost:5100/api/admin/departments -Headers $h

# unit tests
dotnet test src/Pm.Tests/Pm.Tests.csproj -c Release
```

UI: http://localhost:3020/login → `admin` → `/admin/roles`.

---

## 9. Промпт для нового чата (скопировать)

```
Продолжаем SnegetPM (C:\SnegetPM). Читай CONTINUATION.md — это handoff.
Стек: ASP.NET Core 9 + EF + Postgres + React (pm-web), Docker Compose.
Сейчас phase C / stage 26. Сделаны: Phase A/B/C база, LDAP (частично — svc-pms-bind не в SearchBase),
Admin UI (tasks/users/roles/departments), RBAC AccessRole+permissions.
Следующее по приоритету: [укажи задачу].
Не коммить без явной просьбы. Seed admin/change-me.
```

---

## 10. Заметки по секретам

В `docker-compose.yml` лежат LDAP bind credentials — **не коммитить в публичный remote** без ротации. Для продолжения локально они уже в compose.

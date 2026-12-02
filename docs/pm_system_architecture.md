---
name: PM System Architecture
overview: Sneget PMS (UI «Менеджер задач») — полная архитектура с кросс-отделами, dual-approve transfer, файлами на сервере; для нейронки roadmap Phase A→B→C.
todos:
  - id: refine-full-product
    content: Продолжить уточнение полного продукта с заказчиком
    status: completed
  - id: stage0-prompt
    content: Финальный system prompt + roadmap Phase A/B/C для нейронки
    status: completed
  - id: implement-phased
    content: Реализация по фазам после выхода из Plan mode
    status: pending
isProject: false
---

# Архитектура PM-системы — полный продукт + план поставки для ИИ

**Для нейронки (готовый файл инструкций):** [sneget-pms-ai-delivery-checklist.md](./sneget-pms-ai-delivery-checklist.md)

## Как читаем документ

- **С заказчиком** фиксируем **готовый продукт** (всё ниже — целевое состояние).
- **Для нейронки** в конце — **Phase A → B → C**: сначала вертикальный срез, затем полный контур, затем enterprise-готовность. Доменная модель сразу под полный продукт (без ломки схемы на полпути).

## Зафиксированные решения (целевой продукт)

- **Стек:** ASP.NET Core Web API + React (Vite + TypeScript) + PostgreSQL + EF Core; Docker Compose; SQL Server — смена провайдера EF при необходимости.
- **Auth:** JWT на разработку; на деплое — **AD/OIDC обязательно**; email-уведомления — подключаемый канал (SMTP).
- **Артефакты — гибрид:** URL и/или файл на сервере; **≤ 20 МБ**, формат **любой**; хранение 6 мес → архив 2 года → удаление.
- **SLA:** P1–P3 по таблице; P4 ≤ 30 календ. дней; рабочие часы **пн–пт 08:00–16:30**; Done вне окна → пометка **«Выполнено сверхурочно»**.
- **Мульти-роли и мульти-отделы:** совмещение ролей и работы в нескольких подразделениях; Visibility Specialist — вариант C.
- **Комментарии + уведомления** (in-app → затем email/мессенджер).
- **Перенаправление:** аппрув **и источника, и принимающего** Head; при отказе — комментарий; полная **ветка истории** задачи (откуда / кто / почему перевод).
- **Подзадачи:** глубина **больше 2** (дерево произвольной вложенности с лимитом политики, по умолчанию до 5).
- **Постановка задач:** Head/PM создают; заявка в отдел от сотрудника → backlog; Specialist берёт (C). Отдельной роли «только заказчик» **нет**.
- **Бренд:** продукт `Sneget Project Management System`; в UI пользователю — только **«Менеджер задач»**.
- **Director:** только отчёты, без досок и без создания заявок.

## Цель продукта

Исход вместо занятости: задача → артефакт → эффект. Специалисты/начальники — в области отдела; PM — кросс-отдельные проекты; руководство — прозрачная отчётность о работе отделов и проектов.

## Области видимости

```mermaid
flowchart LR
  subgraph dep1 [Подразделение_1]
    Op1[Операционные]
    P1[Задачи_проекта_N]
  end
  subgraph dep2 [Подразделение_2]
    Op2[Операционные]
    P2[Задачи_проекта_N]
  end
  Head1[Начальник_1]
  Head2[Начальник_2]
  PM[PM]
  Dir[Руководство]
  Op1 --> Head1
  P1 --> Head1
  Op2 --> Head2
  P2 --> Head2
  P1 --> PM
  P2 --> PM
  Head1 -->|"отчет_отдела"| Dir
  Head2 -->|"отчет_отдела"| Dir
  PM -->|"отчет_проектов"| Dir
```




| Что                               | Specialist                                                  | DepartmentHead                                        | PM                      | Director     |
| --------------------------------- | ----------------------------------------------------------- | ----------------------------------------------------- | ----------------------- | ------------ |
| Операционные в отделах совмещения | свои + неназначенный backlog отдела (C); чужие Doing скрыты | все в отделах с ролью Head                            | нет                     | только отчёт |
| Проектные в отделах совмещения    | свои                                                        | все своего отдела в проекте                           | весь проект             | только отчёт |
| Отделы без членства/роли          | нет                                                         | нет                                                   | только проектный контур | нет          |
| Переключение контекста отдела     | да, по всем отделам совмещения                              | да, по отделам с ролью Head (и Specialist, если есть) | проекты                 | отчёты       |


**Важно:** у пользователя **нет** единственного `departmentId`. Есть членства и роли с привязкой к отделу (см. ниже).

## Совмещение: несколько отделов у одного человека (зафиксировано)

Пример: сотрудник IT (сисАдмин) + совмещение инженера КИПиА/электрика в другом отделе → видит задачи обоих контуров работы и может **открыть** и IT, и КИПиА.

```mermaid
flowchart LR
  User[Пользователь]
  User --> IT[Членство_IT_Specialist]
  User --> KIP[Членство_KIPIA_Specialist]
  IT --> TasksIT[Задачи_IT]
  KIP --> TasksKIP[Задачи_КИПиА]
  User --> Switcher[Переключатель_контекста_отдела]
  Switcher --> IT
  Switcher --> KIP
```



### Модель прав

- `**UserDepartment**`: userId, departmentId, isPrimary (для подписи/оргструктуры), active.
- `**UserRoleAssignment**`: role + `**scopeDepartmentId` (nullable)**:
  - `Specialist` / `DepartmentHead` → **обязателен** `scopeDepartmentId` (роль действует только в этом отделе).
  - `ProjectManager` / `Director` / `Admin` → `scopeDepartmentId = null` (на весь завод).
- Один человек: несколько строк Specialist с разными отделами; или Head в одном + Specialist в другом.
- Admin при выдаче роли указывает отдел (для Specialist/Head), основание и срок.

### Видимость и UI (Specialist на доске отдела — вариант C)

- **My Day:** все задачи, где `assigneeId = текущий пользователь`, по **всем** отделам совмещения (метка отдела).
- **Контекст отдела** (переключатель IT | КИПиА | …): на доске Specialist видит:
  - **свои** задачи этого отдела (любой статус);
  - **неназначенный backlog** этого отдела (`assigneeId == null`, статусы вроде Backlog) — можно взять в работу;
  - **чужие** Doing / Review / Done — **не видит** (детали и карточки коллег скрыты).
- DepartmentHead в отделе (роль Head со scope) — **вся** доска этого отдела.
- Нельзя открыть отдел без активного членства/`UserRoleAssignment` с этим scope.
- Transfer «внутри отдела» = тот же `departmentId` задачи; «в другой отдел» — через Head источника.

### JWT / сессия

- Claims: `userId`, `roles[]` с scope (например `Specialist:deptId`, `DepartmentHead:deptId`, `ProjectManager`), список `departmentIds`.
- VisibilityPolicy проверяет scope, а не одно поле user.departmentId.

## Кто и как ставит задачи (модель постановки)

Раньше в плане были учёт и видимость, но не было **входящего потока**. В продукте задачи появляются так:

```mermaid
flowchart TB
  HeadCreates[Начальник_создаёт]
  Requester[Заявка_в_отдел_от_заказчика]
  PmCreates[PM_задачи_проекта]
  Backlog[Backlog_отдела_неназначенный]
  Assigned[Назначено_специалисту]
  HeadCreates --> Backlog
  HeadCreates --> Assigned
  Requester --> Backlog
  PmCreates --> Backlog
  PmCreates --> Assigned
  Backlog -->|"Head_назначает_или_Specialist_берёт_C"| Assigned
```



### Операционные задачи


| Кто                | Действие                                                                                                                                                                                                        |
| ------------------ | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **DepartmentHead** | Создаёт задачу в своём отделе: сразу **назначает** специалисту или кладёт в **неназначенный backlog**                                                                                                           |
| **Заказчик**       | Форма «Заявка в отдел»: целевой отдел, суть, приоритет, срок → задача в **backlog** отдела (`requesterUserId` сохранён). Заказчик — любой аутентифицированный пользователь **не** с единственной ролью Director |
| **Specialist**     | **Не** ставит задачи отделу. Может **взять** из backlog (вариант C). Создание «личной» задачи себе — выключено по умолчанию (флаг политики Admin)                                                               |
| **Head**           | Разбирает backlog: назначить / уточнить / отклонить заявку с комментарием → уведомление заказчику                                                                                                               |


### Проектные задачи


| Кто                          | Действие                                                                                                                          |
| ---------------------------- | --------------------------------------------------------------------------------------------------------------------------------- |
| **PM**                       | Создаёт задачу проекта с `departmentId` ∈ Active участников; назначает сотрудника отдела или оставляет в backlog отдела в проекте |
| **DepartmentHead** участника | Создаёт задачи **своего** отдела внутри проекта и назначает своих                                                                 |
| **Specialist**               | Только **подзадачи** к своей родительской (если политика разрешает); корневые проектные — нет                                     |


### Прочие источники

- **Transfer approve** → у целевого assignee или в backlog целевого отдела.
- Обязательные поля создания: title, purpose, doneCriteria (шаблон допустим), workType, priority, departmentId; projectId для проектных; assignee опционален.
- Уведомления: назначение → assignee; новая заявка → Heads отдела; отклонение заявки → заказчик.

### Сущность заявки

`Task` с `source = HeadCreated | DepartmentRequest | ProjectPlanning | Transfer` и опциональным `requesterUserId`. Отдельная таблица `ServiceRequest` не обязательна, если заявка сразу становится Task в Backlog; при отклонении — статус `Rejected` + reviewComment (до первой работы).


| Роль                         | Права                                                                                             |
| ---------------------------- | ------------------------------------------------------------------------------------------------- |
| Specialist (scope=отдел)     | My Day; доска C; взять из backlog; Done; transfer; комментарии; подзадачи к своим                 |
| DepartmentHead (scope=отдел) | **создание/назначение** задач отдела; вся доска; очередь transfer и заявок; join к проекту; отчёт |
| ProjectManager (global)      | **создание проекта и задач проекта**; состав отделов; дерево/timeline; комментарии; отчёт         |
| Director (global)            | только отчёты (без создания заявок/задач)                                                         |
| Admin (global)               | пользователи, отделы, членства/роли, политики (вкл. «личные задачи»), квоты                       |


Совмещение «руководитель + специалист» и «специалист + специалист в другом отделе» — оба штатных сценария.

### Мульти-роли

`UserRoleAssignment`: role, **scopeDepartmentId**, basis, grantedAt, grantedBy, validFrom, validTo, revokedAt.  
Параллельно `UserDepartment` для оргчленства. JWT = активные назначения с scope.

### Комментарии и уведомления

`TaskComment` + createdAt → `Notification` assignee (in-app). `needsManagementDecision` → блок в отчёте Director. Каналы email/Telegram — Phase C.

### Перенаправление

```mermaid
sequenceDiagram
  participant Spec as Specialist
  participant Sys as System
  participant Src as Head_source
  participant Tgt as Head_target
  participant Dest as Target_assignee
  Spec->>Sys: TransferRequest_reason
  Sys->>Src: Notify_pending_source
  alt Source_rejects
    Src->>Sys: Reject_comment
    Sys->>Spec: Notify
  else Source_approves
    Src->>Sys: Approve
    Sys->>Tgt: Notify_pending_target
    alt Target_rejects
      Tgt->>Sys: Reject_comment
      Sys->>Spec: Notify
      Sys->>Src: Notify
    else Target_approves
      Tgt->>Sys: Approve
      Sys->>Sys: Move_dept_assignee_append_history
      Sys->>Dest: Notify
    end
  end
```



- Статусы заявки: `PendingSource` → `PendingTarget` → `Approved` | `Rejected`.
- Пока не Approved: задача в `TransferPending`.
- Отказ на **любом** шаге: обязателен `reviewComment`; задача возвращается инициатору/исходному состоянию.
- Внутри отдела: достаточно аппрува Head этого отдела (один шаг; target = source).
- В другой отдел: **два** аппрува (источник + принимающий).
- Проектные: `projectId` сохраняется; целевой отдел должен быть Active в проекте (иначе ошибка или параллельный join).

### История / ветка задачи (обязательно в UI)

На карточке задачи — хронологическая лента `WorkEvent` / transfer-сегменты:

- создание (кто, откуда source);
- назначения и смена исполнителей;
- каждый transfer: fromDept → toDept, инициатор, reason, решение source Head (+ comment), решение target Head (+ comment), timestamps;
- комментарии, Done (эффект + артефакты).

Пользователь с видимостью задачи видит **полную ветку**, что происходило с таском.

### Кросс-отдельные проекты

```mermaid
flowchart TB
  PM[PM] -->|создаёт| Proj[Project]
  PM -->|приглашает отдел| Inv[ProjectDepartment_Invited]
  Head[DepartmentHead] -->|принять или запросить join| Act[ProjectDepartment_Active]
  Act --> Tasks[Tasks_departmentId_plus_projectId]
  Proj --> Tasks
```



- `ProjectDepartment`: projectId, departmentId, status (Invited|Active|Left), joinedAt, requestedByUserId.
- Создаёт только PM.
- Состав: PM приглашает → Head accept/reject **или** Head запрашивает join → PM approve/reject.
- Задачи проекта только с `departmentId` ∈ Active участников.

### Артефакты (гибрид)

- `Artifact.kind`: `Url` | `File`.
- Файлы: **хранение на сервере** — Docker volume / каталог `./data/artifacts` на хосте API.
- **Лимит загрузки: 20 МБ.** Больше — только как **URL-ссылка** (на шару/диск/портал).
- Meta: fileName, contentType, size, storageKey, uploadedBy, uploadedAt.
- Done: ≥1 Url или File + Effect + doneCriteria.
- Download только при наличии видимости на задачу.
- **Формат файлов не ограничиваем** (любое расширение); ограничение только по размеру **≤ 20 МБ**. Whitelist расширений **нет**.

### Жизненный цикл файлов (зафиксировано)

| Этап | Срок | Действие |
|------|------|----------|
| Активное хранение | до **6 месяцев** с `uploadedAt` | Файл доступен в карточке задачи как обычно |
| Архив | следующие **2 года** | Файл переносится в archive-хранилище (тот же сервер, каталог `./data/artifacts-archive` или холодный том); в UI — пометка «в архиве», скачивание по запросу медленнее/через явную кнопку |
| Удаление | после архива (итого ~2.5 года с загрузки) | Физическое удаление файла; в метаданных артефакта — `Deleted` / «файл удалён по политике хранения», URL-артефакты не трогаем |

Фоновая job (ежедневно): перевод active→archive по возрасту 6 мес.; archive→delete по возрасту архива 2 года. Бэкапы учитывают оба каталога, пока файлы не удалены политикой.

## Доменная модель (целевая)

```mermaid
erDiagram
  Department ||--o{ UserDepartment : members
  User ||--o{ UserDepartment : belongs
  User ||--o{ UserRoleAssignment : has
  User ||--o{ Notification : receives
  User ||--o{ Task : assigned
  Project ||--o{ ProjectDepartment : members
  Department ||--o{ ProjectDepartment : participates
  Portfolio ||--o{ Project : groups
  Project ||--o{ Task : contains
  Task ||--o{ Task : parent_of
  Task ||--o{ WorkEvent : history
  Task ||--o{ Artifact : proves
  Task ||--o| Effect : delivers
  Task ||--o{ TaskComment : discussed
  Task ||--o{ TaskTransferRequest : transfers

  UserDepartment {
    uuid userId
    uuid departmentId
    bool isPrimary
  }
  UserRoleAssignment {
    uuid id
    enum role
    uuid scopeDepartmentId
    string basis
    datetime validFrom
    datetime validTo
  }
  Project {
    uuid id
    string title
    uuid createdByUserId
    enum ragStatus
    bool isWatched
  }
  ProjectDepartment {
    uuid projectId
    uuid departmentId
    enum status
  }
  Task {
    uuid id
    uuid departmentId
    uuid projectId
    uuid parentTaskId
    enum status
  }
  Artifact {
    uuid id
    enum kind
    string url
    string storageKey
  }
  TaskTransferRequest {
    uuid id
    enum status
    string reason
    string reviewComment
  }
```



**Status:** Backlog → Doing → Blocked → TransferPending → Review → Done (плюс `Rejected` для отклонённых заявок до старта работ).  
**Подзадачи:** дерево с `parentTaskId`; глубина **> 2** разрешена; системный лимит по умолчанию **5** уровней (настраивается Admin). Родитель Done только если все потомки Done (или политика «можно закрыть с открытыми детьми» = выкл).  
**Нет** поля `User.departmentId` — только `UserDepartment` + scoped roles.  
**Продукт:** внутреннее имя `Sneget Project Management System`; отображаемое имя в шапке UI — **«Менеджер задач»**.

## Архитектура приложения

```mermaid
flowchart TB
  subgraph client [React]
    MyDay[MyDay]
    DeptBoard[DeptBoard]
    Transfers[TransferQueue]
    Projects[PmProjects]
    Artifacts[ArtifactUpload]
    Reports[Reports]
    AdminUI[Admin]
  end
  subgraph api [ASP.NET_Core]
    APIs[API]
    Vis[VisibilityPolicy]
    Domain[Domain]
    Files[FileStorage]
    Ef[EF_Core]
  end
  Db[(PostgreSQL)]
  Store[(ArtifactStore)]
  client --> APIs
  APIs --> Vis
  APIs --> Domain
  APIs --> Files
  Domain --> Ef
  Ef --> Db
  Files --> Store
```



### Ключевые API (продукт)

- Auth, users, **memberhips** (`UserDepartment`), admin roles (**scopeDepartmentId** + basis + срок)
- Departments, projects CRUD (PM), project-department invite/join/accept
- Tasks: create (Head/PM), **department-request** (заказчик → backlog), claim-from-backlog (Specialist), assign (Head), subtasks, transition, close
- `GET /me/departments` — отделы совмещения для переключателя
- `POST /artifacts/upload`, `POST /tasks/{id}/artifacts`
- Comments, notifications
- Transfer: `PendingSource` / `PendingTarget`; approve/reject source и target; reject + comment
- `GET /tasks/{id}/timeline` — полная ветка истории
- Reports: department / projects / director
- Director: только reports
- UI title: «Менеджер задач» (не полное Sneget-имя в хедере)

### Экраны продукта

#### Specialist — не одна куча

Верх: **переключатель отдела** (IT | КИПиА | …) + колокольчик + «Создать заявку в отдел».


| Вкладка            | Содержимое                                                                                                                |
| ------------------ | ------------------------------------------------------------------------------------------------------------------------- |
| **Мой день**       | Только **мои** задачи (Doing / Blocked / TransferPending / Review). Действия: Done, перенаправить, комментарий, артефакты |
| **Очередь отдела** | В выбранном отделе: **неназначенный backlog** — «Взять в работу». Чужие Doing **не** видны (вариант C)                    |
| **Мои заявки**     | Исходящие заявки, которые я отправил в отделы: статус (backlog / назначена / отклонена)                                   |


Карточка задачи — детали, файлы/URL, комментарии, **полная ветка истории** (transfer-цепочка).

#### DepartmentHead — заявки отдельно от доски

Верх: контекст отдела (если Head в нескольких — переключатель) + колокольчик + «Создать задачу».


| Вкладка             | Содержимое                                                                                |
| ------------------- | ----------------------------------------------------------------------------------------- |
| **Входящие заявки** | Inbox от заказчиков: назначить / уточнить / отклонить. Счётчик «ждут разбора»             |
| **Доска отдела**    | Канбан всех задач отдела; фильтры: операционка/проект, исполнитель, проект, приоритет     |
| **Перенаправления** | Очередь: жду моего аппрува как **источника** / как **принимающего**; reject + комментарий |
| **Команда**         | Специалисты и загрузка (для назначения)                                                   |
| **Проекты**         | Участие отдела в проектах (join/accept)                                                   |
| **Отчёт**           | Сводка по отделу за период                                                                |


```mermaid
flowchart LR
  subgraph specUI [Specialist]
    S1[Мой_день]
    S2[Очередь_backlog]
    S3[Мои_заявки]
  end
  subgraph headUI [DepartmentHead]
    H1[Входящие_заявки]
    H2[Доска]
    H3[Перенаправления]
  end
```



Принцип: **разбор входящего** и **исполнение** — разные вкладки; на доске — колонки статусов, не плоский список всего.

1. Login + меню ролей + переключатель отдела; бренд UI **«Менеджер задач»**
2. Specialist / Head — как выше
3. PM: проекты, задачи по отделам, дерево (глубина до лимита), timeline, комментарии, отчёт
4. Director: только отчёты
5. Admin: членства, роли, политики, квоты файлов на сервере

## Нефункциональные требования продукта

- Один завод, много отделов, порядка 50–200 пользователей (запас по модели).
- Тесты VisibilityPolicy и ролей со сроком — обязательны.
- Аудит WorkEvent; бэкап Postgres + артефактов.
- UI на русском.
- Файлы: HTTPS, авторизация на download по видимости задачи.

## Структура репозитория

```
/src/Pm.Domain|Application|Infrastructure|Api
/pm-web
/docker-compose.yml  # api, web, postgres, volume для ./data/artifacts
# Полное имя репозитория/решения: Sneget.Pms / Sneget Project Management System
# UI productName: «Менеджер задач»
/docs/product.md
/docs/ai-delivery-checklist.md
/README.md
```

---

## Roadmap для нейронки: Phase A → B → C

Передавать ИИ **по одному этапу**. Домен сразу целевой (ProjectDepartment, Artifact.kind), даже если UI фичи появятся позже. Не упрощать схему «на потом переделаем».

### Этап 0 — System prompt (всегда)

```text
Продукт: заводская PM-система видимости умственного труда.
Стек: ASP.NET Core 8+, EF Core, PostgreSQL, React Vite TS, Docker Compose.
Домен ЦЕЛЕВОЙ: Sneget PMS (UI: «Менеджер задач»), кросс-отдельные проекты,
артефакты Url|File на серверном volume (max 20MB; retention 6m/2y/delete), мульти-роли+UserDepartment+variant C,
постановка Head/PM + заявка в отдел, dual-approve transfer + полная timeline,
подзадачи depth<=5, комментарии+notifications, Director только отчёты.
Сейчас реализуй ТОЛЬКО этап {N} фазы {A|B|C}. Не добавляй чужие фичи.
Язык UI: русский. После кода: что сделано, как проверить, что вне этапа.
```

### Phase A — Вертикальный срез (работает сценарий конца-в-конец)

Цель: один счастливый путь на целевой модели данных.

1. Skeleton + Compose (api, web, postgres, **volume artifacts**); UI title «Менеджер задач»
2. Домен + миграции + seed (2 отдела; IT+КИПиА Specialist; кросс-проект; роли со scope)
3. Auth JWT + scoped roles + UserDepartment + VisibilityPolicy (вариант C; тесты)
4. Tasks CRUD + workflow + Done (Url) + создание Head/PM + заявка в отдел + claim backlog; подзадачи depth до лимита
5. Specialist UI: Мой день / Очередь / Мои заявки + переключатель отдела
6. Head UI: Входящие / Доска / Перенаправления (source+target) + создание задачи
7. Transfer dual-approve + `GET timeline` полная ветка на карточке
8. PM: проект + invite/join + задачи по отделам + дерево
9. Comments + notifications
10. Director reports (два потока) без досок
11. Admin: членства + роли + квоты файлов
12. Приёмка Phase A: заявка→назначение→работа; совмещение; dual transfer с историей; кросс-проект; UI «Менеджер задач»

### Phase B — Полный продуктовый контур

13. Upload файлов на сервер (**≤20 МБ**) + download ACL + Done с File; >20 МБ — отказ и подсказка «приложите ссылку»
14. Полный UI join/invite; полировка дерева подзадач
15. RAG, watched, фильтры, WIP, прогресс % потомков
16. Экспорт отчётов Excel/PDF
17. Job retention: **6 мес → архив, +2 года → удаление**; бэкап postgres+artifacts+archive
18. Приёмка Phase B

### Phase C — Внедрение / деплой на предприятии

19. **AD/OIDC** — обязательно на стадии деплоя (замена/дополнение локального JWT-логина)
20. **Email-уведомления** — возможность подключить SMTP: те же события, что in-app (комментарий, назначение, transfer, заявка). In-app остаётся базовым каналом
21. SLA-дашборд (% в срок); учёт/отчёт по **сверхурочным** закрытиям
22. Аудит, DR, мониторинг; job retention файлов уже с Phase B
23. Нагрузка/безопасность
24. Приёмка пилота

### Что такое SLA в этом продукте

**SLA** — согласованный срок реакции или закрытия заявки/задачи. В отчётах: % в срок, просрочки, среднее время.

### Предлагаемые SLA по умолчанию (для утверждения)

Счёт рабочих суток: **пн–пт 08:00–16:30** (настраивается Admin). Часы ниже — **календарные**, если не сказано «раб.»

**Сверхурочное закрытие:** если `completedAt` (Done) попадает **вне** рабочего окна (после 16:30 в будни, в выходные, в праздники) — на карточке и в отчётах пометка **«Выполнено сверхурочно»** (`completedOvertime = true`). Закрытие в 16:32 или 17:00 → сверхурочно. Внутри 08:00–16:30 в будний день — обычное закрытие.

#### По приоритету (операционные задачи и заявки в отдел)

| Приоритет | Когда ставить | Взять в работу / назначить | Закрыть или эскалировать |
|-----------|---------------|----------------------------|---------------------------|
| **P1** | Авария, простой линии/безопасности, нет критичного сервиса | **30 мин** | **4 ч** (или эскалация Head + Director) |
| **P2** | Сильно мешает работе смены, но не полный стоп | **2 раб. ч** | **1 раб. день** |
| **P3** | Обычная заявка, плановая поддержка | **1 раб. день** (разбор/назначение) | **3 раб. дня** |
| **P4** | Улучшение, низкий приоритет, «когда будет время» | **3 раб. дня** | **30 дней** (календарных) |

Заявка заказчика в backlog без приоритета при создании → по умолчанию **P3**; Head может поднять/опустить при назначении.

#### Отдельные контуры

| Процесс | Норматив | Кто отвечает |
|---------|----------|--------------|
| Разбор **входящей заявки** Head (назначить/отклонить) | P1: 30 мин; иначе **1 раб. день** | DepartmentHead |
| **Transfer** — решение Head источника | **4 раб. ч** | Head источника |
| **Transfer** — решение Head принимающего | **4 раб. ч** после аппрува источника | Head целевого |
| **Проектная** задача | Срок = `dueAt` с карточки (ставит PM/Head); SLA «по приоритету» — вторичный сигнал | PM + Head отдела |
| Эскалация `needsManagementDecision` | Ответ Director/уполномоченного: **2 раб. дня** | Director |

#### Как считается «в срок» в отчётах

- **Назначение/взятие:** от `createdAt` (или поступления в backlog отдела) до первого `assigneeId` или claim.
- **Закрытие:** до перехода в `Done` (или `Rejected` для заявки — тоже «закрыто в срок», если уложились в норматив разбора).
- Просрочка красится в доске Head и в отчёте Director (% P1/P2 в срок отдельно от P3/P4).

В Phase A: поле `dueAt` считается из приоритета при создании (можно править вручную). Полноценный SLA-дашборд — Phase C.

### Шаблон промпта на этап

```text
Фаза {A|B|C}, этап {N}: [текст этапа]
Целевая модель уже в коде/плане — не ломай ProjectDepartment, dual-transfer, Artifact.kind, UserDepartment.
Критерии: [из чеклиста]. Стек и инварианты — из этапа 0.
UI product name: «Менеджер задач» (Sneget PMS — только в docs/репо).
Файлы: max 20MB, любой формат; retention 6m/2y/delete.
Рабочие часы 08:00-16:30; Done вне окна = «Выполнено сверхурочно».
Деплой: AD/OIDC обязателен; email-уведомления — опциональное подключение SMTP.
```

---

## Статус уточнений с заказчиком

| Вопрос | Решение |
|--------|---------|
| Хранилище файлов | На сервере (volume) |
| Лимит файла | **20 МБ**; больше — только URL |
| Retention файлов | **6 мес** актив → **2 года** архив → удаление |
| Transfer аппрув | Источник и принимающий; полная ветка истории |
| Глубина подзадач | До 5 уровней |
| Название | Sneget PMS; UI — «Менеджер задач» |
| Роль «только заказчик» | Нет |
| Visibility Specialist | Вариант C |
| SLA | Утверждено (P4 ≤ 30 календ. дней) |
| Рабочие часы | **пн–пт 08:00–16:30**; Done вне окна → **«Выполнено сверхурочно»** |
| Форматы файлов | **Без ограничений** (только ≤20 МБ) |
| AD | **Обязательно** на деплое (Phase C) |
| Email | **Возможность подключить** уведомления (SMTP), не вместо in-app |

**Блокирующих вопросов по продукту больше нет.**

Мелочи с дефолтом:
| Тема | Дефолт |
|------|--------|
| Timeline при видимости карточки | полная ветка |
| UI-kit | Ant Design или MUI — на выбор реализатора |
| Telegram | не в базовой поставке (email — опционально) |
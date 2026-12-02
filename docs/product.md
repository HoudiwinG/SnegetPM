# Sneget Project Management System

Внутреннее имя: **Sneget Project Management System**  
Имя в UI: **«Менеджер задач»**

## Цель

Заводская система видимости умственного труда: **задача → артефакт → эффект**.  
Специалисты и начальники работают в контуре отделов; PM ведёт кросс-отдельные проекты и план; Director — наблюдение, графики и заявки в отделы (без обхода начальников).

## Стек

ASP.NET Core 9 + EF Core + PostgreSQL + React (Vite + TypeScript) + Docker Compose.

## Документация

- [Для разработчиков](./developer.md)
- [Для администраторов](./admin.md)
- [Для пользователей](./users.md)

## Инварианты домена (не упрощать без продуктового решения)

- Мульти-роли и `UserDepartment` (без единственного `user.departmentId`)
- Visibility Specialist — вариант C (свои + свободный бэклог)
- Dual-approve transfer + полная timeline
- Артефакты `Url | File`, max 20 МБ, retention 6м → архив → удаление
- Подзадачи depth ≤ 5
- Director не создаёт операционные задачи напрямую; заявки — через разбор Head
- PM создаёт задачи отделам только как **проектные** (активное участие отдела в проекте)

## Поставка

См. [pm_system_architecture.md](./pm_system_architecture.md) (исторический roadmap Phase A→C). Текущее состояние продукта отражено в developer/admin/users.

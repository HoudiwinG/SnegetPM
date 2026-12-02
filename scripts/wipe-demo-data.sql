-- Wipe demo operational data; keep admin, users, departments, roles, policies.
BEGIN;

UPDATE notifications SET "RelatedTaskId" = NULL WHERE "RelatedTaskId" IS NOT NULL;
DELETE FROM notifications;
DELETE FROM artifacts;
DELETE FROM effects;
DELETE FROM task_comments;
DELETE FROM work_events;
DELETE FROM task_transfer_requests;

UPDATE tasks SET "ParentTaskId" = NULL WHERE "ParentTaskId" IS NOT NULL;
DELETE FROM tasks;

DELETE FROM project_files;
DELETE FROM project_departments;
DELETE FROM projects;
DELETE FROM portfolios;

DELETE FROM audit_events;

COMMIT;

SELECT 'tasks' AS entity, count(*)::int AS n FROM tasks
UNION ALL SELECT 'projects', count(*)::int FROM projects
UNION ALL SELECT 'notifications', count(*)::int FROM notifications
UNION ALL SELECT 'artifacts', count(*)::int FROM artifacts
UNION ALL SELECT 'task_comments', count(*)::int FROM task_comments
UNION ALL SELECT 'transfers', count(*)::int FROM task_transfer_requests
UNION ALL SELECT 'users', count(*)::int FROM users
UNION ALL SELECT 'departments', count(*)::int FROM departments
UNION ALL SELECT 'admin', count(*)::int FROM users WHERE "Login" = 'admin';

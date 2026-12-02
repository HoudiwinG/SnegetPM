-- Демо-проект «Разработка XYZ» с работами ОГТ и ПДО (для графика Ганта).
-- Идемпотентно: повторный запуск обновляет те же записи.

BEGIN;

WITH ids AS (
  SELECT
    '22222222-2222-2222-2222-222222222201'::uuid AS project_id,
    '22222222-2222-2222-2222-222222222211'::uuid AS wbs_ogt,
    '22222222-2222-2222-2222-222222222212'::uuid AS wbs_pdo,
    '22222222-2222-2222-2222-222222222213'::uuid AS wbs_ktd,
    '11111111-1111-1111-1111-111111111101'::uuid AS admin_id,
    (SELECT "Id" FROM departments WHERE "Code" = 'OGT') AS ogt_id,
    (SELECT "Id" FROM departments WHERE "Code" = 'PDO') AS pdo_id,
    (SELECT "Id" FROM users WHERE "Login" = 'demo.user03') AS ogt_head,
    (SELECT "Id" FROM users WHERE "Login" = 'demo.user22') AS pdo_head
)
INSERT INTO projects (
  "Id", "Title", "Description", "CreatedByUserId", "PortfolioId",
  "RagStatus", "IsWatched", "CreatedAt", "IsActive", "DueAt", "StartAt"
)
SELECT
  project_id,
  'Разработка XYZ',
  'Демонстрационный проект: технологическая подготовка и планирование производства изделия XYZ. Отделы ОГТ и ПДО.',
  admin_id,
  NULL,
  'Amber',
  true,
  TIMESTAMPTZ '2026-07-06 08:00:00+00',
  true,
  TIMESTAMPTZ '2026-09-04 15:00:00+00',
  TIMESTAMPTZ '2026-07-06 00:00:00+00'
FROM ids
ON CONFLICT ("Id") DO UPDATE SET
  "Title" = EXCLUDED."Title",
  "Description" = EXCLUDED."Description",
  "StartAt" = EXCLUDED."StartAt",
  "DueAt" = EXCLUDED."DueAt",
  "RagStatus" = EXCLUDED."RagStatus",
  "IsActive" = true,
  "IsWatched" = true;

WITH ids AS (
  SELECT
    '22222222-2222-2222-2222-222222222201'::uuid AS project_id,
    (SELECT "Id" FROM departments WHERE "Code" = 'OGT') AS ogt_id,
    (SELECT "Id" FROM departments WHERE "Code" = 'PDO') AS pdo_id,
    '11111111-1111-1111-1111-111111111101'::uuid AS admin_id
)
INSERT INTO project_departments ("ProjectId", "DepartmentId", "Status", "JoinedAt", "RequestedByUserId")
SELECT project_id, ogt_id, 'Active', TIMESTAMPTZ '2026-07-06 08:30:00+00', admin_id FROM ids
UNION ALL
SELECT project_id, pdo_id, 'Active', TIMESTAMPTZ '2026-07-06 08:30:00+00', admin_id FROM ids
ON CONFLICT ("ProjectId", "DepartmentId") DO UPDATE SET
  "Status" = 'Active',
  "JoinedAt" = EXCLUDED."JoinedAt";

-- Пакеты WBS (корни Ганта)
WITH ids AS (
  SELECT
    '22222222-2222-2222-2222-222222222201'::uuid AS project_id,
    '22222222-2222-2222-2222-222222222211'::uuid AS wbs_ogt,
    '22222222-2222-2222-2222-222222222212'::uuid AS wbs_pdo,
    '22222222-2222-2222-2222-222222222213'::uuid AS wbs_ktd,
    '11111111-1111-1111-1111-111111111101'::uuid AS admin_id,
    (SELECT "Id" FROM departments WHERE "Code" = 'OGT') AS ogt_id,
    (SELECT "Id" FROM departments WHERE "Code" = 'PDO') AS pdo_id,
    (SELECT "Id" FROM users WHERE "Login" = 'demo.user03') AS ogt_head,
    (SELECT "Id" FROM users WHERE "Login" = 'demo.user22') AS pdo_head
)
INSERT INTO tasks (
  "Id", "Title", "Purpose", "DoneCriteria", "WorkType", "Priority", "Status", "Source",
  "DepartmentId", "ProjectId", "ParentTaskId", "AssigneeId", "RequesterUserId", "CreatedByUserId",
  "CreatedAt", "DueAt", "CompletedAt", "CompletedOvertime", "NeedsManagementDecision", "ReviewComment"
)
SELECT wbs_ogt, 'Технологическая подготовка XYZ',
  'Разработка и корректировка ТП/ТД по изделию XYZ.',
  'Комплект ТД согласован, замечания закрыты.',
  'Project', 'P2', 'Doing', 'ProjectPlanning',
  ogt_id, project_id, NULL::uuid, ogt_head, admin_id, admin_id,
  TIMESTAMPTZ '2026-07-06 08:00:00+00', TIMESTAMPTZ '2026-08-28 15:00:00+00', NULL::timestamptz, false, false, NULL::varchar
FROM ids
UNION ALL
SELECT wbs_pdo, 'Планирование производства XYZ',
  'Цеховые планы, дефицит и заявки на комплектацию XYZ.',
  'Планы участков согласованы, дефицит закрыт или эскалирован.',
  'Project', 'P2', 'Doing', 'ProjectPlanning',
  pdo_id, project_id, NULL::uuid, pdo_head, admin_id, admin_id,
  TIMESTAMPTZ '2026-07-13 08:00:00+00', TIMESTAMPTZ '2026-08-21 15:00:00+00', NULL::timestamptz, false, false, NULL::varchar
FROM ids
UNION ALL
SELECT wbs_ktd, 'КТД и нормирование XYZ',
  'Конструкторско-технологическая документация и нормы.',
  'КТД проведено, нормы внесены.',
  'Project', 'P3', 'Review', 'ProjectPlanning',
  ogt_id, project_id, NULL::uuid, ogt_head, admin_id, admin_id,
  TIMESTAMPTZ '2026-07-20 08:00:00+00', TIMESTAMPTZ '2026-09-04 15:00:00+00', NULL::timestamptz, false, false, NULL::varchar
FROM ids
ON CONFLICT ("Id") DO UPDATE SET
  "Title" = EXCLUDED."Title",
  "ProjectId" = EXCLUDED."ProjectId",
  "ParentTaskId" = EXCLUDED."ParentTaskId",
  "WorkType" = EXCLUDED."WorkType",
  "Source" = EXCLUDED."Source",
  "Status" = EXCLUDED."Status",
  "CreatedAt" = EXCLUDED."CreatedAt",
  "DueAt" = EXCLUDED."DueAt",
  "CompletedAt" = EXCLUDED."CompletedAt";

-- Привязка существующих работ ОГТ
UPDATE tasks t SET
  "ProjectId" = '22222222-2222-2222-2222-222222222201'::uuid,
  "ParentTaskId" = '22222222-2222-2222-2222-222222222211'::uuid,
  "WorkType" = 'Project',
  "Source" = 'ProjectPlanning',
  "CreatedAt" = v.created_at,
  "DueAt" = v.due_at,
  "CompletedAt" = v.completed_at
FROM (VALUES
  ('d0463ea6-58dc-405d-8844-9f02f7a9c8c0'::uuid, TIMESTAMPTZ '2026-07-06 09:00:00+00', TIMESTAMPTZ '2026-07-17 15:00:00+00', NULL::timestamptz),
  ('7fd21942-347e-45ac-b2e1-459e3e10b3b8'::uuid, TIMESTAMPTZ '2026-07-07 09:00:00+00', TIMESTAMPTZ '2026-07-18 15:00:00+00', TIMESTAMPTZ '2026-07-16 14:00:00+00'),
  ('26d9fc76-b6e2-418a-9f71-8c1c12449c4a'::uuid, TIMESTAMPTZ '2026-07-08 09:00:00+00', TIMESTAMPTZ '2026-08-01 15:00:00+00', NULL),
  ('dbd48de6-34c3-445d-b17e-8f773954115d'::uuid, TIMESTAMPTZ '2026-07-10 09:00:00+00', TIMESTAMPTZ '2026-08-07 15:00:00+00', NULL),
  ('3df428a8-48f0-4dfe-9ea4-0a7ad92513b8'::uuid, TIMESTAMPTZ '2026-07-14 09:00:00+00', TIMESTAMPTZ '2026-07-31 15:00:00+00', NULL),
  ('4b9dea19-71f6-4aab-8357-79c9b934a47a'::uuid, TIMESTAMPTZ '2026-07-15 09:00:00+00', TIMESTAMPTZ '2026-07-25 15:00:00+00', TIMESTAMPTZ '2026-07-24 14:00:00+00'),
  ('865ad719-f6a5-4c44-95b4-9405dac8a1e9'::uuid, TIMESTAMPTZ '2026-07-21 09:00:00+00', TIMESTAMPTZ '2026-08-08 15:00:00+00', TIMESTAMPTZ '2026-08-05 14:00:00+00'),
  ('13cec3d2-cfef-44d9-b054-def7586d0c4f'::uuid, TIMESTAMPTZ '2026-07-28 09:00:00+00', TIMESTAMPTZ '2026-08-15 15:00:00+00', NULL),
  ('a3d63496-4985-4e6f-bd99-3eec13a17f90'::uuid, TIMESTAMPTZ '2026-08-04 09:00:00+00', TIMESTAMPTZ '2026-08-22 15:00:00+00', NULL),
  ('a591d571-a061-4d7a-a997-77d5e8fd304d'::uuid, TIMESTAMPTZ '2026-08-11 09:00:00+00', TIMESTAMPTZ '2026-08-28 15:00:00+00', NULL)
) AS v(id, created_at, due_at, completed_at)
WHERE t."Id" = v.id;

UPDATE tasks t SET
  "ProjectId" = '22222222-2222-2222-2222-222222222201'::uuid,
  "ParentTaskId" = '22222222-2222-2222-2222-222222222213'::uuid,
  "WorkType" = 'Project',
  "Source" = 'ProjectPlanning',
  "CreatedAt" = v.created_at,
  "DueAt" = v.due_at,
  "CompletedAt" = v.completed_at
FROM (VALUES
  ('5c50866a-e21c-4cd0-8606-7dc22b8e761f'::uuid, TIMESTAMPTZ '2026-07-20 09:00:00+00', TIMESTAMPTZ '2026-08-08 15:00:00+00', NULL::timestamptz),
  ('d2bce533-cfc9-458d-b4a8-8885e340405c'::uuid, TIMESTAMPTZ '2026-07-22 09:00:00+00', TIMESTAMPTZ '2026-08-14 15:00:00+00', NULL),
  ('cfe27bfa-8f7c-40a5-84db-e7e0f9c13977'::uuid, TIMESTAMPTZ '2026-07-24 09:00:00+00', TIMESTAMPTZ '2026-08-05 15:00:00+00', TIMESTAMPTZ '2026-08-04 14:00:00+00'),
  ('de74da07-cae0-4440-854e-3bd8027eb196'::uuid, TIMESTAMPTZ '2026-08-03 09:00:00+00', TIMESTAMPTZ '2026-08-28 15:00:00+00', NULL),
  ('2e6d5d23-a49f-4ad0-980e-9c4b22d40664'::uuid, TIMESTAMPTZ '2026-08-06 09:00:00+00', TIMESTAMPTZ '2026-08-16 15:00:00+00', TIMESTAMPTZ '2026-08-15 14:00:00+00'),
  ('a4a08843-d93d-4891-a177-d19163e4bb37'::uuid, TIMESTAMPTZ '2026-08-10 09:00:00+00', TIMESTAMPTZ '2026-09-04 15:00:00+00', NULL)
) AS v(id, created_at, due_at, completed_at)
WHERE t."Id" = v.id;

-- Все работы ПДО
UPDATE tasks t SET
  "ProjectId" = '22222222-2222-2222-2222-222222222201'::uuid,
  "ParentTaskId" = '22222222-2222-2222-2222-222222222212'::uuid,
  "WorkType" = 'Project',
  "Source" = 'ProjectPlanning',
  "CreatedAt" = v.created_at,
  "DueAt" = v.due_at,
  "CompletedAt" = v.completed_at
FROM (VALUES
  ('c332c7c5-e8b9-4dfc-941d-1d145acb8019'::uuid, TIMESTAMPTZ '2026-07-13 09:00:00+00', TIMESTAMPTZ '2026-07-24 15:00:00+00', TIMESTAMPTZ '2026-07-23 14:00:00+00'),
  ('ec92a5ec-4afb-42cf-af41-51775f7ef709'::uuid, TIMESTAMPTZ '2026-07-14 09:00:00+00', TIMESTAMPTZ '2026-07-28 15:00:00+00', NULL::timestamptz),
  ('bc2b0790-4b61-4c28-8d2f-8576187f61c8'::uuid, TIMESTAMPTZ '2026-07-15 09:00:00+00', TIMESTAMPTZ '2026-07-31 15:00:00+00', NULL),
  ('603b6a24-2ea3-4bb9-9291-2b9bc21ac56b'::uuid, TIMESTAMPTZ '2026-07-16 09:00:00+00', TIMESTAMPTZ '2026-08-01 15:00:00+00', TIMESTAMPTZ '2026-07-30 14:00:00+00'),
  ('98e987f8-7d42-4112-826e-d4d6e2939589'::uuid, TIMESTAMPTZ '2026-07-20 09:00:00+00', TIMESTAMPTZ '2026-08-05 15:00:00+00', TIMESTAMPTZ '2026-08-04 14:00:00+00'),
  ('8c00aec7-2a99-4ab3-a807-fa2ec0d61a9b'::uuid, TIMESTAMPTZ '2026-07-27 09:00:00+00', TIMESTAMPTZ '2026-08-12 15:00:00+00', NULL),
  ('fee3dc0d-fab6-44e7-9b75-99412e0740a0'::uuid, TIMESTAMPTZ '2026-07-29 09:00:00+00', TIMESTAMPTZ '2026-08-14 15:00:00+00', NULL),
  ('a6613d41-5892-4aa0-8a99-b6744246b405'::uuid, TIMESTAMPTZ '2026-08-03 09:00:00+00', TIMESTAMPTZ '2026-08-18 15:00:00+00', NULL),
  ('31e29d5e-b74d-45b9-8e91-28fac54c4b86'::uuid, TIMESTAMPTZ '2026-08-05 09:00:00+00', TIMESTAMPTZ '2026-08-20 15:00:00+00', NULL),
  ('652f9c42-008c-4641-b7a7-0ab22128b6ad'::uuid, TIMESTAMPTZ '2026-08-10 09:00:00+00', TIMESTAMPTZ '2026-08-21 15:00:00+00', NULL),
  ('b56dd6ad-e51a-44e9-8c32-ec58937ee3d1'::uuid, TIMESTAMPTZ '2026-08-17 09:00:00+00', TIMESTAMPTZ '2026-08-21 15:00:00+00', NULL)
) AS v(id, created_at, due_at, completed_at)
WHERE t."Id" = v.id;

COMMIT;

SELECT p."Title", p."StartAt", p."DueAt", p."RagStatus",
       (SELECT count(*) FROM project_departments pd WHERE pd."ProjectId"=p."Id") AS depts,
       (SELECT count(*) FROM tasks t WHERE t."ProjectId"=p."Id") AS tasks
FROM projects p WHERE p."Id"='22222222-2222-2222-2222-222222222201';

SELECT t."Title", t."Status", d."Code", t."ParentTaskId" IS NULL AS is_root,
       t."CreatedAt"::date AS start, COALESCE(t."CompletedAt", t."DueAt")::date AS finish
FROM tasks t
JOIN departments d ON d."Id"=t."DepartmentId"
WHERE t."ProjectId"='22222222-2222-2222-2222-222222222201'
ORDER BY t."ParentTaskId" NULLS FIRST, t."CreatedAt";

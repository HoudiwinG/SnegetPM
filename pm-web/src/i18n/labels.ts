/** Русские подписи для enum/строк API, отображаемых в UI. */

const TASK_STATUS: Record<string, string> = {
  Backlog: 'Бэклог',
  Doing: 'В работе',
  Blocked: 'Заблокирована',
  TransferPending: 'Ожидает перевода',
  Review: 'На проверке',
  Done: 'Готово',
  Rejected: 'Отклонена',
}

const TRANSFER_STATUS: Record<string, string> = {
  PendingSource: 'Ожидает источника',
  PendingTarget: 'Ожидает принимающего',
  Approved: 'Одобрено',
  Rejected: 'Отклонено',
}

const PROJECT_DEPT_STATUS: Record<string, string> = {
  Invited: 'Приглашён',
  Active: 'Участник',
  Left: 'Вышел',
}

const PENDING_KIND: Record<string, string> = {
  Invite: 'Приглашение',
  JoinRequest: 'Запрос на вступление',
}

const RAG: Record<string, string> = {
  Green: 'Зелёный',
  Amber: 'Жёлтый',
  Red: 'Красный',
}

const ROLE: Record<string, string> = {
  Specialist: 'Специалист',
  DepartmentHead: 'Начальник отдела',
  ProjectManager: 'Руководитель проекта',
  Director: 'Директор',
  Admin: 'Администратор',
}

const TASK_SOURCE: Record<string, string> = {
  HeadCreated: 'Создано начальником',
  DepartmentRequest: 'Заявка в отдел',
  ProjectPlanning: 'Планирование проекта',
  Transfer: 'Перевод',
}

const WORK_TYPE: Record<string, string> = {
  Operational: 'Операционка',
  Project: 'Проект',
}

const EVENT_TYPE: Record<string, string> = {
  Created: 'Создана',
  Assigned: 'Назначена',
  Claimed: 'Взята в работу',
  StatusChanged: 'Смена статуса',
  Done: 'Закрыта',
  Rejected: 'Отклонена',
  Comment: 'Комментарий',
  TransferRequested: 'Запрос перевода',
  TransferSourceApproved: 'Одобрено источником',
  TransferApproved: 'Перевод одобрен',
  TransferSourceRejected: 'Отклонено источником',
  TransferTargetRejected: 'Отклонено принимающим',
  TransferSegment: 'Перевод',
  ArtifactUploaded: 'Файл приложен',
  ArtifactUrlAttached: 'Ссылка приложена',
}

function mapLabel(dict: Record<string, string>, value?: string | null, fallback?: string): string {
  if (!value) return fallback ?? '—'
  return dict[value] ?? fallback ?? value
}

export function taskStatusLabel(value?: string | null): string {
  return mapLabel(TASK_STATUS, value)
}

export function transferStatusLabel(value?: string | null): string {
  return mapLabel(TRANSFER_STATUS, value)
}

export function projectDeptStatusLabel(value?: string | null): string {
  return mapLabel(PROJECT_DEPT_STATUS, value)
}

export function pendingKindLabel(value?: string | null): string {
  return mapLabel(PENDING_KIND, value)
}

export function ragLabel(value?: string | null): string {
  return mapLabel(RAG, value)
}

export function roleLabel(value?: string | null): string {
  return mapLabel(ROLE, value)
}

export function rolesLabel(roles: string[]): string {
  return roles.map((r) => roleLabel(r)).join(', ')
}

export function taskSourceLabel(value?: string | null): string {
  return mapLabel(TASK_SOURCE, value)
}

export function workTypeLabel(value?: string | null): string {
  return mapLabel(WORK_TYPE, value)
}

export function eventTypeLabel(value?: string | null): string {
  return mapLabel(EVENT_TYPE, value)
}

export const TASK_STATUS_OPTIONS = Object.keys(TASK_STATUS)
export const ROLE_OPTIONS = Object.keys(ROLE) as Array<keyof typeof ROLE>
export const BOARD_COLUMNS = ['Backlog', 'Doing', 'Blocked', 'TransferPending', 'Review', 'Done'] as const
export const RAG_OPTIONS = Object.keys(RAG)

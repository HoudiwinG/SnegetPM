export type RoleScope = {
  role: string
  scopeDepartmentId: string | null
  scopeDepartmentCode: string | null
}

export type CurrentUser = {
  id: string
  login: string
  displayName: string
  email: string
  departmentCodes: string[]
  departmentIds: string[]
  roles: RoleScope[]
  permissions?: string[]
}

export type LoginResponse = {
  accessToken: string
  expiresAtUtc: string
  user: CurrentUser
}

export type DeptRef = { id: string; code: string }

export type BoardTask = {
  id: string
  title: string
  purpose?: string
  status: string
  priority: string
  source?: string
  workType?: string
  assignee: string | null
  assigneeDisplayName?: string | null
  assigneeId?: string | null
  requesterUserId?: string | null
  projectId?: string | null
  parentTaskId?: string | null
  dueAt?: string | null
  createdAt?: string
  completedOvertime?: boolean
  departmentCode?: string | null
  hasArtifacts?: boolean
  hasComments?: boolean
}

export type TaskDto = {
  id: string
  title: string
  purpose: string
  doneCriteria: string
  status: string
  priority: string
  workType: string
  source: string
  departmentId: string
  departmentCode?: string | null
  projectId?: string | null
  parentTaskId?: string | null
  assigneeId?: string | null
  assigneeLogin?: string | null
  requesterUserId?: string | null
  createdAt: string
  dueAt?: string | null
  completedAt?: string | null
  completedOvertime: boolean
  reviewComment?: string | null
  depth: number
  descendantDonePercent?: number | null
  artifacts: {
    id: string
    kind: string
    url?: string | null
    fileName?: string | null
    storageState: string
    sizeBytes?: number | null
    contentType?: string | null
  }[]
  effect?: { id: string; summary: string; recordedAt: string } | null
  canMutate: boolean
  canAssign: boolean
  canClose: boolean
  canTransfer: boolean
  canComment: boolean
  canClaim: boolean
  canReject: boolean
  canAddSubtask: boolean
}

export type TransferDto = {
  id: string
  taskId: string
  status: string
  fromDepartmentId: string
  fromDepartmentCode?: string | null
  toDepartmentId: string
  toDepartmentCode?: string | null
  initiatorUserId: string
  initiatorLogin?: string | null
  targetAssigneeId?: string | null
  reason: string
  sourceReviewComment?: string | null
  targetReviewComment?: string | null
  createdAt: string
}

export type NotificationDto = {
  id: string
  title: string
  body: string
  link?: string | null
  isRead: boolean
  createdAt: string
  relatedTaskId?: string | null
  actorUserId?: string | null
  actorDisplayName?: string | null
  actorLogin?: string | null
  sourceKind?: string | null
}

export type MemberDto = {
  userId: string
  login: string
  displayName: string
  isPrimary: boolean
  roles: string[]
  openTasks: number
  wipLimit?: number
}

export type ProjectDto = {
  id: string
  title: string
  description?: string | null
  ragStatus: string
  isWatched: boolean
  createdByUserId: string
  createdAt: string
  startAt?: string | null
  dueAt?: string | null
  departments: {
    departmentId: string
    code: string
    status: string
    joinedAt?: string | null
    requestedByUserId?: string | null
    pendingKind?: string | null
  }[]
  files: {
    id: string
    fileName: string
    sizeBytes: number
    contentType?: string | null
    uploadedAt: string
  }[]
}


export type DepartmentReport = {
  departmentId: string
  code: string
  total: number
  backlog: number
  doing: number
  done: number
  rejected: number
  overdue: number
  completedOvertime: number
  donePercent: number
}

export type TimelineItem = {
  occurredAt: string
  type: string
  summary: string
  actorLogin?: string | null
  details?: unknown
}

export type CommentDto = {
  id: string
  taskId: string
  authorUserId: string
  authorLogin: string
  body: string
  createdAt: string
}

namespace Pm.Domain.Enums;

public enum SystemRole
{
    Specialist = 0,
    DepartmentHead = 1,
    ProjectManager = 2,
    Director = 3,
    Admin = 4
}

public enum WorkTaskStatus
{
    Backlog = 0,
    Doing = 1,
    Blocked = 2,
    TransferPending = 3,
    Review = 4,
    Done = 5,
    Rejected = 6
}

public enum TaskSource
{
    HeadCreated = 0,
    DepartmentRequest = 1,
    ProjectPlanning = 2,
    Transfer = 3
}

public enum TaskPriority
{
    P1 = 1,
    P2 = 2,
    P3 = 3,
    P4 = 4
}

public enum WorkType
{
    Operational = 0,
    Project = 1
}

public enum ArtifactKind
{
    Url = 0,
    File = 1
}

public enum ArtifactStorageState
{
    Active = 0,
    Archived = 1,
    Deleted = 2
}

public enum ProjectDepartmentStatus
{
    Invited = 0,
    Active = 1,
    Left = 2
}

public enum TransferRequestStatus
{
    PendingSource = 0,
    PendingTarget = 1,
    Approved = 2,
    Rejected = 3
}

public enum RagStatus
{
    Green = 0,
    Amber = 1,
    Red = 2
}

public enum TaskDependencyType
{
    FinishToStart = 0,
    StartToStart = 1
}

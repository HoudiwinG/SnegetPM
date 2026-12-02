namespace Pm.Domain.Auth;

/// <summary>Ключи прав доступа. Каталог сидируется в БД; значения стабильны.</summary>
public static class PermissionKeys
{
    public const string AccessAdminUi = "AccessAdminUi";
    public const string ManageUsers = "ManageUsers";
    public const string ManageDepartments = "ManageDepartments";
    public const string ManageRoles = "ManageRoles";
    public const string ManageMemberships = "ManageMemberships";
    public const string Impersonate = "Impersonate";
    public const string ViewAudit = "ViewAudit";
    public const string ManagePolicies = "ManagePolicies";
    public const string RunJobs = "RunJobs";
    public const string ViewAllTasks = "ViewAllTasks";

    public const string OpenDepartmentBoard = "OpenDepartmentBoard";
    public const string ViewDepartmentBoardFull = "ViewDepartmentBoardFull";
    public const string ViewSpecialistBoard = "ViewSpecialistBoard";
    public const string CreateOperationalTasks = "CreateOperationalTasks";
    public const string AssignTasks = "AssignTasks";
    public const string ClaimFromBacklog = "ClaimFromBacklog";
    public const string ApproveTransfers = "ApproveTransfers";
    public const string MutateTasks = "MutateTasks";

    public const string ManageProjects = "ManageProjects";
    public const string ViewAllProjects = "ViewAllProjects";
    public const string JoinProjects = "JoinProjects";

    public const string ViewDepartmentReports = "ViewDepartmentReports";
    public const string ViewOrgReports = "ViewOrgReports";

    public static IReadOnlyList<(string Key, string Group, string Name, string Description)> Catalog { get; } =
    [
        (AccessAdminUi, "Admin", "Панель администратора", "Доступ к UI /admin"),
        (ManageUsers, "Admin", "Управление пользователями", "Просмотр/редактирование пользователей"),
        (ManageDepartments, "Admin", "Управление отделами", "CRUD отделов"),
        (ManageRoles, "Admin", "Управление ролями", "Создание ролей и правка прав"),
        (ManageMemberships, "Admin", "Членство в отделах", "Подключение пользователей к отделам"),
        (Impersonate, "Admin", "Вход под пользователем", "Impersonation"),
        (ViewAudit, "Admin", "Аудит", "Просмотр журнала аудита"),
        (ManagePolicies, "Admin", "Системные политики", "WIP, глубина и др."),
        (RunJobs, "Admin", "Служебные задания", "Retention и др."),
        (ViewAllTasks, "Admin", "Все задачи", "Список задач всех отделов"),

        (OpenDepartmentBoard, "Отдел", "Открывать доску отдела", "Доступ к доске (в scope отдела)"),
        (ViewDepartmentBoardFull, "Отдел", "Полная доска отдела", "Видеть все задачи отдела (как Head)"),
        (ViewSpecialistBoard, "Отдел", "Доска специалиста", "Вариант C: свои + backlog"),
        (CreateOperationalTasks, "Отдел", "Создавать задачи", "Операционные задачи отдела"),
        (AssignTasks, "Отдел", "Назначать задачи", "Назначение исполнителей"),
        (ClaimFromBacklog, "Отдел", "Брать из backlog", "Самостоятельный claim"),
        (ApproveTransfers, "Отдел", "Перенаправления", "Approve/reject transfer"),
        (MutateTasks, "Отдел", "Изменять задачи", "Статусы, закрытие, артефакты"),

        (ManageProjects, "Проекты", "Управление проектами", "CRUD проектов, invite/join"),
        (ViewAllProjects, "Проекты", "Все проекты", "Видимость всех проектов"),
        (JoinProjects, "Проекты", "Участие в проектах", "Запрос join / leave"),

        (ViewDepartmentReports, "Отчёты", "Отчёты отдела", "Department / SLA отдела"),
        (ViewOrgReports, "Отчёты", "Орг. отчёты", "Director / org SLA"),
    ];
}

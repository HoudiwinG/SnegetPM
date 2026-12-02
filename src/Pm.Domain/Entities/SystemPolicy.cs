namespace Pm.Domain.Entities;

using Pm.Domain.Common;

/// <summary>Системные политики (лимит глубины подзадач, личные задачи, квоты).</summary>
public class SystemPolicy : Entity
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Description { get; set; }
}

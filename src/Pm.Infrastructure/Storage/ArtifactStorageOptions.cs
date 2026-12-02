namespace Pm.Infrastructure.Storage;

public class ArtifactStorageOptions
{
    public const string SectionName = "ArtifactStorage";

    /// <summary>Активное хранилище файлов (volume /data/artifacts).</summary>
    public string RootPath { get; set; } = "./data/artifacts";

    /// <summary>Архив после 6 месяцев (volume /data/artifacts-archive).</summary>
    public string ArchivePath { get; set; } = "./data/artifacts-archive";

    /// <summary>Лимит загрузки в байтах (по умолчанию 20 МБ).</summary>
    public long MaxUploadBytes { get; set; } = 20 * 1024 * 1024;
}

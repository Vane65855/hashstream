using System.ComponentModel.DataAnnotations;

namespace HashStream.Persistence;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    [Required(AllowEmptyStrings = false)]
    public string ConnectionString { get; init; } = string.Empty;

    [Required(AllowEmptyStrings = false)]
    public string MigrationsConnectionString { get; init; } = string.Empty;
}

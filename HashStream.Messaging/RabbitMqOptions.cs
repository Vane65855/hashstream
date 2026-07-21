using System.ComponentModel.DataAnnotations;

namespace HashStream.Messaging;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    [Required(AllowEmptyStrings = false)]
    public string Host { get; init; } = "localhost";

    [Range(1, 65535)]
    public int Port { get; init; } = 5672;

    [Required(AllowEmptyStrings = false)]
    public string User { get; init; } = string.Empty;

    [Required(AllowEmptyStrings = false)]
    public string Password { get; init; } = string.Empty;

    [Required(AllowEmptyStrings = false)]
    public string VirtualHost { get; init; } = "/";
}

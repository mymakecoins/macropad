namespace MacroPad.Infrastructure.Persistence;

public sealed class ConfigurationEntity
{
    public Guid Id { get; set; }
    public long Version { get; set; }
    public int PageCount { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public List<PageEntity> Pages { get; set; } = [];
}

public sealed class PageEntity
{
    public Guid Id { get; set; }
    public Guid ConfigurationId { get; set; }
    public int Position { get; set; }
    public ConfigurationEntity Configuration { get; set; } = null!;
    public List<ButtonEntity> Buttons { get; set; } = [];
}

public sealed class ButtonEntity
{
    public Guid Id { get; set; }
    public Guid PageId { get; set; }
    public int Position { get; set; }
    public PageEntity Page { get; set; } = null!;
    public List<ActionEntity> Actions { get; set; } = [];
}

public sealed class ActionEntity
{
    public Guid Id { get; set; }
    public Guid ButtonId { get; set; }
    public int Position { get; set; }
    public string Type { get; set; } = string.Empty;
    public ButtonEntity Button { get; set; } = null!;
}

public sealed class ExecutionEntity
{
    public Guid Id { get; set; }
    public Guid DeviceId { get; set; }
    public Guid RequestId { get; set; }
    public Guid MacroId { get; set; }
    public int Status { get; set; }
    public DateTimeOffset AcceptedAt { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public string? ErrorCode { get; set; }
    public long? DurationTicks { get; set; }
    public ConfigurationEntity Macro { get; set; } = null!;
}

public sealed class DeviceEntity
{
    public Guid Id { get; set; }
    public string TokenHash { get; set; } = string.Empty;
}

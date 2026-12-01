using System.ComponentModel.DataAnnotations;

namespace TaskManager.Api.Configuration;

/// <summary>Identifies the regional stamp this instance runs in (ADR-0003).</summary>
internal sealed class StampOptions
{
    public const string SectionName = "Stamp";

    [Required(AllowEmptyStrings = false)]
    public string Region { get; set; } = string.Empty;
}

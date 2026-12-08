using System.ComponentModel.DataAnnotations;

namespace SupportPilot.Api.Search;

public sealed record SearchRequest(
    [property: Required, StringLength(1000)] string Query,
    [property: Range(1, 50)] int? TopK,
    [property: Range(-1.0, 1.0)] double? MinScore = null);

using System.ComponentModel.DataAnnotations;

namespace SupportPilot.Api.Tools;

public sealed record TestOrderStatusRequest([property: Required, StringLength(32)] string OrderNumber);

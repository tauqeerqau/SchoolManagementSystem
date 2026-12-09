using System.ComponentModel.DataAnnotations;

namespace SchoolManagement.Api.AI;

public sealed class AiChatRequest
{
    [Required]
    [StringLength(2000, MinimumLength = 1)]
    public string Question { get; set; } = string.Empty;
}

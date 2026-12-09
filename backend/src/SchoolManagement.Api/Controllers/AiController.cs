using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SchoolManagement.Api.AI;
using SchoolManagement.Application.AI;

namespace SchoolManagement.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/ai")]
[Authorize(Roles = "Admin,Teacher")]
public sealed class AiController(IAiChatService aiChatService) : ControllerBase
{
    [HttpPost("chat")]
    [EnableRateLimiting("AiChatPolicy")]
    [ProducesResponseType<AiChatResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AiChatResponse>> Chat(
        AiChatRequest request,
        CancellationToken cancellationToken)
    {
        var answer = await aiChatService.GetAnswerAsync(request.Question, cancellationToken);
        return Ok(new AiChatResponse(answer));
    }
}

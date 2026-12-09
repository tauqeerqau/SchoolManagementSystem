using Microsoft.Extensions.AI;
using Google.GenAI;
using SchoolManagement.Application.AI;

namespace SchoolManagement.Infrastructure.AI;

public sealed class GeminiChatService(IChatClient chatClient) : IAiChatService
{
    public async Task<string> GetAnswerAsync(
        string question,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await chatClient.GetResponseAsync(
                [new ChatMessage(ChatRole.User, question)],
                cancellationToken: cancellationToken);

            return response.Text;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException exception)
        {
            throw new AiProviderUnavailableException(exception);
        }
        catch (Exception exception) when (
            exception is ClientError
            or ServerError
            or HttpRequestException)
        {
            throw new AiProviderUnavailableException(exception);
        }
    }
}

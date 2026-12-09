namespace SchoolManagement.Application.AI;

public interface IAiChatService
{
    Task<string> GetAnswerAsync(string question, CancellationToken cancellationToken);
}

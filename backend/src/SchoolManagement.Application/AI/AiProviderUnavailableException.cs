namespace SchoolManagement.Application.AI;

public sealed class AiProviderUnavailableException : Exception
{
    public AiProviderUnavailableException(Exception innerException)
        : base("The AI provider could not complete the request.", innerException)
    {
    }
}

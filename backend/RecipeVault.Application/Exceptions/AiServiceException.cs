namespace RecipeVault.Application.Exceptions;

/// <summary>
/// Thrown when the AI provider is unavailable or returns a reply that can't be used.
/// </summary>
public class AiServiceException : Exception
{
    public AiServiceException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

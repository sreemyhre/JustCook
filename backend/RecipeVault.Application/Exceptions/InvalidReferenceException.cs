namespace RecipeVault.Application.Exceptions;

/// <summary>
/// Thrown when a request refers to a record that doesn't exist or belongs to another user.
/// The message is returned to the client, so it must not reveal which of the two applies.
/// </summary>
public class InvalidReferenceException : Exception
{
    public InvalidReferenceException(string message) : base(message)
    {
    }
}

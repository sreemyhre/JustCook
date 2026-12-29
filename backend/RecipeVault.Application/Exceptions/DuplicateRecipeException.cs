namespace RecipeVault.Application.Exceptions;

/// <summary>
/// Thrown when a meal plan contains the same recipe more than once.
/// The message is returned to the client.
/// </summary>
public class DuplicateRecipeException : Exception
{
    public DuplicateRecipeException() : base("A recipe can only be planned once per week.")
    {
    }
}

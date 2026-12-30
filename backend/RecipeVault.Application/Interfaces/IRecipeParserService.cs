using RecipeVault.Application.DTOs;
using RecipeVault.Application.Exceptions;

namespace RecipeVault.Application.Interfaces;

public interface IRecipeParserService
{
    /// <summary>
    /// Extracts recipe fields from free text. Returns null when the text contains no recipe.
    /// </summary>
    /// <exception cref="AiServiceException">The AI provider failed or returned an unusable reply.</exception>
    Task<ParsedRecipeDto?> ParseAsync(string text, CancellationToken cancellationToken = default);
}

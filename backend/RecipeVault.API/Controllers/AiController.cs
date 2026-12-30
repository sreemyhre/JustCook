using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RecipeVault.Application.DTOs;
using RecipeVault.Application.Exceptions;
using RecipeVault.Application.Interfaces;

namespace RecipeVault.API.Controllers;

/// <summary>
/// AI features. Every action here is rate limited in Program.cs because each call costs money.
/// </summary>
[ApiController]
[Route("api/ai")]
[Authorize]
public class AiController : ControllerBase
{
    private readonly IRecipeParserService _recipeParser;
    private readonly ILogger<AiController> _logger;

    public AiController(IRecipeParserService recipeParser, ILogger<AiController> logger)
    {
        _recipeParser = recipeParser;
        _logger = logger;
    }

    /// <summary>
    /// Reads recipe fields from pasted text so the user can review them. Nothing is saved.
    /// </summary>
    [HttpPost("parse-recipe")]
    public async Task<ActionResult<ParsedRecipeDto>> ParseRecipe(
        ParseRecipeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var recipe = await _recipeParser.ParseAsync(request.Text, cancellationToken);
            if (recipe == null) return UnprocessableEntity("No recipe was found in that text.");
            return Ok(recipe);
        }
        catch (AiServiceException ex)
        {
            _logger.LogError(ex, "Recipe import failed");
            return StatusCode(StatusCodes.Status503ServiceUnavailable, "Recipe import is unavailable right now.");
        }
    }
}

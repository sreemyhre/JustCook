namespace RecipeVault.Application.DTOs;

/// <summary>
/// Recipe fields read from pasted text. Used to pre-fill the recipe form; never saved directly.
/// </summary>
public class ParsedRecipeDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int ServingSize { get; set; }
    public int PrepTimeMinutes { get; set; }
    public int CookTimeMinutes { get; set; }
    public string? Instructions { get; set; }
    public List<CreateIngredientDto> Ingredients { get; set; } = new();
}

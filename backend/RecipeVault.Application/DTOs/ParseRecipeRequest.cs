using System.ComponentModel.DataAnnotations;

namespace RecipeVault.Application.DTOs;

public class ParseRecipeRequest
{
    // The length cap also limits what one AI call can cost.
    [Required]
    [StringLength(10_000)]
    public string Text { get; set; } = string.Empty;
}

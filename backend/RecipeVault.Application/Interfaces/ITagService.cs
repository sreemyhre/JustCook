using RecipeVault.Application.DTOs;

namespace RecipeVault.Application.Interfaces;

public interface ITagService
{
    Task<TagDto> CreateTagAsync(CreateTagDto dto);
    Task<TagDto?> GetByIdAsync(int id, int userId);
    Task<IEnumerable<TagDto>> GetAllByUserIdAsync(int userId);
    Task<TagDto?> UpdateTagAsync(int id, int userId, UpdateTagDto dto);
    Task<bool> DeleteTagAsync(int id, int userId);
    /// <returns>
    /// True if added, false if already assigned, null if the user doesn't own both the tag and the recipe.
    /// </returns>
    Task<bool?> AddTagToRecipeAsync(int recipeId, int tagId, int userId);
    Task<bool> RemoveTagFromRecipeAsync(int recipeId, int tagId, int userId);
    Task<IEnumerable<RecipeDto>> GetRecipesByTagAsync(int tagId, int userId);
}

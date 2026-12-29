using Microsoft.EntityFrameworkCore;
using RecipeVault.Core.Entities;
using RecipeVault.Infrastructure.Data;
using RecipeVault.Infrastructure.Repositories;
using Xunit;

namespace RecipeVault.Tests;

public class OwnershipRepositoryTests
{
    // User 1 owns IDs 1 and 2; user 2 owns ID 3; ID 999 doesn't exist.
    public static TheoryData<int[], bool> OwnershipCases => new()
    {
        { [1, 2], true },
        { [1, 1], true },
        { [], true },
        { [3], false },
        { [1, 3], false },
        { [1, 999], false }
    };

    private static async Task<AppDbContext> CreateSeededContextAsync()
    {
        var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

        foreach (var (id, userId) in new[] { (1, 1), (2, 1), (3, 2) })
        {
            context.Recipes.Add(new Recipe { Id = id, UserId = userId, Name = $"Recipe {id}" });
            context.Tags.Add(new Tag { Id = id, UserId = userId, Name = $"Tag {id}" });
        }

        await context.SaveChangesAsync();
        return context;
    }

    [Theory]
    [MemberData(nameof(OwnershipCases))]
    public async Task RecipeRepository_AllOwnedByUserAsync(int[] ids, bool expected)
    {
        using var context = await CreateSeededContextAsync();

        Assert.Equal(expected, await new RecipeRepository(context).AllOwnedByUserAsync(ids, 1));
    }

    [Theory]
    [MemberData(nameof(OwnershipCases))]
    public async Task TagRepository_AllOwnedByUserAsync(int[] ids, bool expected)
    {
        using var context = await CreateSeededContextAsync();

        Assert.Equal(expected, await new TagRepository(context).AllOwnedByUserAsync(ids, 1));
    }

    [Fact]
    public async Task GetRecipesByTagIdAsync_ShouldExcludeOtherUsersRecipes()
    {
        using var context = await CreateSeededContextAsync();
        context.RecipeTags.AddRange(
            new RecipeTag { RecipeId = 1, TagId = 1 },
            new RecipeTag { RecipeId = 3, TagId = 1 });
        await context.SaveChangesAsync();

        var recipes = await new TagRepository(context).GetRecipesByTagIdAsync(1, 1);

        Assert.Equal(1, Assert.Single(recipes).Id);
    }
}

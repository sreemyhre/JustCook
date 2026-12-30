using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RecipeVault.API.Controllers;
using RecipeVault.Application.DTOs;
using RecipeVault.Application.Exceptions;
using RecipeVault.Application.Interfaces;
using Xunit;

namespace RecipeVault.Tests;

public class AiControllerTests
{
    private readonly Mock<IRecipeParserService> _mockParser = new();
    private readonly AiController _controller;

    public AiControllerTests()
    {
        _controller = new AiController(_mockParser.Object, NullLogger<AiController>.Instance);
    }

    [Fact]
    public async Task ParseRecipe_ShouldReturnOk_WhenRecipeIsFound()
    {
        var recipe = new ParsedRecipeDto { Name = "Pancakes" };
        _mockParser.Setup(p => p.ParseAsync("some text", It.IsAny<CancellationToken>())).ReturnsAsync(recipe);

        var result = await Parse();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(recipe, ok.Value);
    }

    [Fact]
    public async Task ParseRecipe_ShouldReturnUnprocessableEntity_WhenNoRecipeIsFound()
    {
        _mockParser.Setup(p => p.ParseAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ParsedRecipeDto?)null);

        var result = await Parse();

        Assert.IsType<UnprocessableEntityObjectResult>(result.Result);
    }

    [Fact]
    public async Task ParseRecipe_ShouldReturnServiceUnavailable_WithoutLeakingDetails_WhenAiFails()
    {
        _mockParser.Setup(p => p.ParseAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new AiServiceException("internal detail"));

        var result = await Parse();

        var error = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(503, error.StatusCode);
        Assert.DoesNotContain("internal detail", error.Value!.ToString());
    }

    private Task<ActionResult<ParsedRecipeDto>> Parse() =>
        _controller.ParseRecipe(new ParseRecipeRequest { Text = "some text" }, CancellationToken.None);
}

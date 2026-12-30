using System.Net;
using System.Text;
using System.Text.Json;
using Anthropic;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using RecipeVault.Application.DTOs;
using RecipeVault.Application.Exceptions;
using RecipeVault.Infrastructure.Services;
using Xunit;

namespace RecipeVault.Tests;

/// <summary>
/// Uses a fake HTTP handler, so these tests never call the real API or cost anything.
/// </summary>
public class ClaudeRecipeParserServiceTests
{
    private const string PancakesJson = """
        {"name":"Pancakes","description":"Fluffy.","servingSize":4,"prepTimeMinutes":10,"cookTimeMinutes":15,
         "instructions":"Mix.\nFry.","ingredients":[{"name":"Flour","quantity":1.5,"unit":"cup","isStaple":false}]}
        """;

    [Fact]
    public async Task ParseAsync_ShouldReturnRecipe_WhenReplyIsComplete()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, Reply(PancakesJson, "end_turn"));

        var result = await CreateService(handler).ParseAsync("my pancakes");

        Assert.NotNull(result);
        Assert.Equal("Pancakes", result.Name);
        Assert.Equal(4, result.ServingSize);
        Assert.Equal(15, result.CookTimeMinutes);
        var ingredient = Assert.Single(result.Ingredients);
        Assert.Equal(1.5m, ingredient.Quantity);
        Assert.Equal("cup", ingredient.Unit);
    }

    [Fact]
    public async Task ParseAsync_ShouldSendTextOnlyInUserMessage_WithCostLimits()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, Reply(PancakesJson, "end_turn"));

        await CreateService(handler).ParseAsync("my pancakes");

        using var body = JsonDocument.Parse(handler.RequestBody!);
        var root = body.RootElement;
        Assert.Equal("claude-haiku-5-5", root.GetProperty("model").GetString());
        Assert.Equal(4096, root.GetProperty("max_tokens").GetInt32());
        Assert.Equal("low", root.GetProperty("output_config").GetProperty("effort").GetString());
        Assert.Equal("json_schema", root.GetProperty("output_config").GetProperty("format").GetProperty("type").GetString());
        Assert.DoesNotContain("my pancakes", root.GetProperty("system").GetRawText());
        Assert.Contains("my pancakes", root.GetProperty("messages").GetRawText());
    }

    [Theory]
    [InlineData("max_tokens")]
    [InlineData("refusal")]
    public async Task ParseAsync_ShouldThrow_WhenReplyIsIncomplete(string stopReason)
    {
        var handler = new FakeHandler(HttpStatusCode.OK, Reply(PancakesJson, stopReason));

        await Assert.ThrowsAsync<AiServiceException>(() => CreateService(handler).ParseAsync("text"));
    }

    [Fact]
    public async Task ParseAsync_ShouldThrow_WhenReplyIsNotValidJson()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, Reply("{\"name\":", "end_turn"));

        await Assert.ThrowsAsync<AiServiceException>(() => CreateService(handler).ParseAsync("text"));
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task ParseAsync_ShouldThrow_WhenApiReturnsError(HttpStatusCode status)
    {
        var handler = new FakeHandler(status, """{"type":"error","error":{"type":"api_error","message":"failed"}}""");

        await Assert.ThrowsAsync<AiServiceException>(() => CreateService(handler).ParseAsync("text"));

        Assert.Equal(1, handler.CallCount);
    }

    [Fact]
    public void Clean_ShouldTrimTextToDatabaseLimits()
    {
        var recipe = ValidRecipe();
        recipe.Name = $"  {new string('n', 300)}  ";
        recipe.Description = new string('d', 1200);
        recipe.Ingredients[0].Name = new string('i', 300);
        recipe.Ingredients[0].Unit = new string('u', 80);

        var result = ClaudeRecipeParserService.Clean(recipe);

        Assert.NotNull(result);
        Assert.Equal(255, result.Name.Length);
        Assert.Equal(1000, result.Description!.Length);
        Assert.Equal(255, result.Ingredients[0].Name.Length);
        Assert.Equal(50, result.Ingredients[0].Unit!.Length);
    }

    [Fact]
    public void Clean_ShouldRaiseNumbersToFormMinimums()
    {
        var recipe = ValidRecipe();
        recipe.ServingSize = 0;
        recipe.PrepTimeMinutes = -5;
        recipe.CookTimeMinutes = -1;
        recipe.Ingredients[0].Quantity = -2;

        var result = ClaudeRecipeParserService.Clean(recipe);

        Assert.NotNull(result);
        Assert.Equal(1, result.ServingSize);
        Assert.Equal(0, result.PrepTimeMinutes);
        Assert.Equal(0, result.CookTimeMinutes);
        Assert.Equal(0, result.Ingredients[0].Quantity);
    }

    [Fact]
    public void Clean_ShouldReturnNull_WhenNameIsBlank()
    {
        var recipe = ValidRecipe();
        recipe.Name = "  ";

        Assert.Null(ClaudeRecipeParserService.Clean(recipe));
    }

    [Fact]
    public void Clean_ShouldReturnNull_WhenNoIngredientHasAName()
    {
        var recipe = ValidRecipe();
        recipe.Ingredients[0].Name = "";

        Assert.Null(ClaudeRecipeParserService.Clean(recipe));
    }

    private static ParsedRecipeDto ValidRecipe() => new()
    {
        Name = "Pancakes",
        ServingSize = 4,
        Ingredients = [new CreateIngredientDto { Name = "Flour", Quantity = 1, Unit = "cup" }]
    };

    private static ClaudeRecipeParserService CreateService(FakeHandler handler)
    {
        var client = new AnthropicClient
        {
            ApiKey = "test-key",
            HttpClient = new HttpClient(handler),
            MaxRetries = 0
        };
        return new ClaudeRecipeParserService(
            client,
            new ConfigurationBuilder().Build(),
            NullLogger<ClaudeRecipeParserService>.Instance);
    }

    private static string Reply(string text, string stopReason) => JsonSerializer.Serialize(new
    {
        id = "msg_test",
        type = "message",
        role = "assistant",
        model = "claude-haiku-5-5",
        content = new[] { new { type = "text", text } },
        stop_reason = stopReason,
        usage = new { input_tokens = 10, output_tokens = 20 }
    });

    private sealed class FakeHandler(HttpStatusCode status, string responseBody) : HttpMessageHandler
    {
        public int CallCount { get; private set; }
        public string? RequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CallCount++;
            RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status)
            {
                Content = new StringContent(responseBody, Encoding.UTF8, "application/json")
            };
        }
    }
}

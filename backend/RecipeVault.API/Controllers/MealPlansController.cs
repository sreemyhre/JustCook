using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RecipeVault.Application.DTOs;
using RecipeVault.Application.Exceptions;
using RecipeVault.Application.Interfaces;

namespace RecipeVault.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MealPlansController : ControllerBase
{
    private readonly IMealPlanService _mealPlanService;

    public MealPlansController(IMealPlanService mealPlanService)
    {
        _mealPlanService = mealPlanService;
    }

    private int GetUserId()
    {
        var sub = User.FindFirst("sub")?.Value
            ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(sub, out var id) ? id : 0;
    }

    [HttpPost]
    public async Task<ActionResult<MealPlanDto>> CreateMealPlan(CreateMealPlanDto dto)
    {
        dto.UserId = GetUserId();
        try
        {
            var plan = await _mealPlanService.CreateMealPlanAsync(dto);
            return CreatedAtAction(nameof(GetMealPlan), new { id = plan.Id }, plan);
        }
        catch (Exception ex) when (ex is InvalidReferenceException or DuplicateRecipeException)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<MealPlanDto>> GetMealPlan(int id)
    {
        var plan = await _mealPlanService.GetByIdAsync(id, GetUserId());
        if (plan == null) return NotFound();
        return Ok(plan);
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<MealPlanDto>>> GetAllMealPlans()
    {
        var plans = await _mealPlanService.GetAllByUserIdAsync(GetUserId());
        return Ok(plans);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<MealPlanDto>> UpdateMealPlan(int id, CreateMealPlanDto dto)
    {
        try
        {
            var plan = await _mealPlanService.UpdateMealPlanAsync(id, GetUserId(), dto);
            if (plan == null) return NotFound();
            return Ok(plan);
        }
        catch (Exception ex) when (ex is InvalidReferenceException or DuplicateRecipeException)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteMealPlan(int id)
    {
        var deleted = await _mealPlanService.DeleteMealPlanAsync(id, GetUserId());
        if (!deleted) return NotFound();
        return NoContent();
    }

    [HttpPost("generate")]
    public async Task<ActionResult<MealPlanDto>> GenerateMealPlan(GenerateMealPlanDto dto)
    {
        dto.UserId = GetUserId();
        var plan = await _mealPlanService.GenerateMealPlanAsync(dto);
        return CreatedAtAction(nameof(GetMealPlan), new { id = plan.Id }, plan);
    }

    [HttpPost("preview")]
    public async Task<ActionResult<MealPlanDto>> PreviewMealPlan(GenerateMealPlanDto dto)
    {
        dto.UserId = GetUserId();
        var plan = await _mealPlanService.PreviewMealPlanAsync(dto);
        return Ok(plan);
    }
}

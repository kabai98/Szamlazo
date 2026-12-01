using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Szamlazo.Application.Dtos;
using Szamlazo.Application.Services;
using Szamlazo.Application.Settings;

namespace Szamlazo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/settings")]
public sealed class AccountSettingsController(AccountSettingsService settings) : ControllerBase
{
    private string AccountId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType<AccountSettingsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public Task<AccountSettingsDto> GetAsync(CancellationToken token) => settings.GetAsync(AccountId, token);

    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> SaveAsync(AccountSettingsInput input, CancellationToken token)
    {
        try
        {
            await settings.SaveAsync(AccountId, input, token);
            return NoContent();
        }
        catch (LedgerRequestException problem)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest,
                title: "A beállítások nem menthetők.", detail: problem.Message);
        }
    }
}

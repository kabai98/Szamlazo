using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Szamlazo.Application.Dtos;
using Szamlazo.Application.Households;

namespace Szamlazo.Api.Controllers;

[ApiController, Authorize, Route("api/households")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class HouseholdsController(HouseholdService households) : ControllerBase
{
    private string AccountId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    [HttpGet]
    public Task<HouseholdPageDto> List(CancellationToken token, int page = 1, int pageSize = 20) => households.ListAsync(AccountId, page, pageSize, token);
    [HttpGet("{id:guid}")]
    public Task<HouseholdDetailsDto> Get(Guid id, CancellationToken token) => households.GetAsync(AccountId, id, token);
    [HttpPost]
    public async Task<IActionResult> Create(HouseholdNameInput input, CancellationToken token)
    {
        var id = await households.CreateAsync(AccountId, input, token);
        return CreatedAtAction(nameof(Get), new { id }, new { id });
    }
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Rename(Guid id, HouseholdNameInput input, CancellationToken token)
    { await households.RenameAsync(AccountId, id, input, token); return NoContent(); }
    [HttpPost("{id:guid}/invitations")]
    public async Task<ActionResult<CreatedInvitationDto>> Invite(Guid id, HouseholdRoleInput input, CancellationToken token)
    {
        Response.Headers.CacheControl = "no-store";
        return await households.InviteAsync(AccountId, id, input, token);
    }
    [HttpPost("invitations/accept")]
    public async Task<IActionResult> Accept(AcceptInvitationInput input, CancellationToken token)
    { var id = await households.AcceptAsync(AccountId, input, token); return Ok(new { id }); }
    [HttpDelete("{id:guid}/invitations/{invitationId:guid}")]
    public async Task<IActionResult> Revoke(Guid id, Guid invitationId, CancellationToken token)
    { await households.RevokeAsync(AccountId, id, invitationId, token); return NoContent(); }
    [HttpPut("{id:guid}/members/{memberId}")]
    public async Task<IActionResult> Role(Guid id, string memberId, HouseholdRoleInput input, CancellationToken token)
    { await households.ChangeRoleAsync(AccountId, id, memberId, input, token); return NoContent(); }
    [HttpDelete("{id:guid}/members/{memberId}")]
    public async Task<IActionResult> RemoveMember(Guid id, string memberId, CancellationToken token)
    { await households.RemoveMemberAsync(AccountId, id, memberId, token); return NoContent(); }
}

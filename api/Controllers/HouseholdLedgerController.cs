using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Szamlazo.Application.Dtos;
using Szamlazo.Application.Households;

namespace Szamlazo.Api.Controllers;

[ApiController, Authorize, Route("api/households/{householdId:guid}")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class HouseholdLedgerController(HouseholdLedgerService ledger) : ControllerBase
{
    private string AccountId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    [HttpGet("dashboard")]
    public Task<DashboardDto> Dashboard(Guid householdId, string? month, CancellationToken token) => ledger.DashboardAsync(AccountId, householdId, month, token);
    [HttpPost("expenses")]
    public async Task<IActionResult> Create(Guid householdId, List<ExpenseInput?> input, CancellationToken token)
    { await ledger.SaveAsync(AccountId, householdId, input, token); return NoContent(); }
    [HttpPut("expenses/{expenseId:guid}")]
    public async Task<IActionResult> Update(Guid householdId, Guid expenseId, ExpenseInput input, CancellationToken token)
    { await ledger.UpdateAsync(AccountId, householdId, expenseId, input, token); return NoContent(); }
    [HttpDelete("expenses/{expenseId:guid}")]
    public async Task<IActionResult> Delete(Guid householdId, Guid expenseId, CancellationToken token)
    { await ledger.DeleteAsync(AccountId, householdId, expenseId, token); return NoContent(); }
    [HttpPut("budget")]
    public async Task<IActionResult> Budget(Guid householdId, BudgetInput input, CancellationToken token)
    { await ledger.BudgetAsync(AccountId, householdId, input, token); return NoContent(); }
}

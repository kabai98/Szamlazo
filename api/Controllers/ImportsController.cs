using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Szamlazo.Api.Dtos;
using Szamlazo.Application.Contracts;
using Szamlazo.Application.Dtos;
using System.Security.Claims;
using Szamlazo.Application.Importing;

namespace Szamlazo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/import")]
public sealed class ImportsController(ImportService imports) : ControllerBase
{
    public const int MaxBytes = 12 * 1024 * 1024;

    [HttpPost]
    [EnableRateLimiting("import")]
    public async Task<ActionResult<ImportPreview>> Preview(CancellationToken token)
    {
        if (!Request.HasFormContentType)
            return BadRequest(new ErrorDto("Válassz egy feltölthető fájlt."));

        try
        {
            var form = await Request.ReadFormAsync(token);
            var file = form.Files.GetFile("file");
            if (file is null || form.Files.Count != 1 || file.Length is <= 0 or > MaxBytes)
                return BadRequest(new ErrorDto("Egy legfeljebb 12 MB-os fájlt tölthetsz fel."));

            await using var content = file.OpenReadStream();
            Response.Headers.CacheControl = "no-store";
            return await imports.PreviewAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!, file.FileName, content, token);
        }
        catch (InvalidDataException ex)
        {
            return BadRequest(new ErrorDto(ex.Message));
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            return BadRequest(new ErrorDto("A feldolgozás túl sokáig tartott. Próbálj kisebb vagy élesebb fájlt feltölteni."));
        }
    }

    [HttpDelete("{id:guid}/original")]
    public async Task<IActionResult> DiscardOriginal(Guid id, CancellationToken token)
    {
        await imports.DiscardAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!, id, token);
        return NoContent();
    }
}

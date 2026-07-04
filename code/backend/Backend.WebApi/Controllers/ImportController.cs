using Backend.BusinessLogic.Importing;
using Backend.WebApi.Filters;
using Microsoft.AspNetCore.Mvc;

namespace Backend.WebApi.Controllers;

// Admin-only. Seeds/reconciles the catalog from an MVD Factura export.
// Use dryRun=true first to review the outcome before committing.
[ApiController]
[Route("api/import/products")]
[ServiceFilter(typeof(AdminAuthFilter))]
public class ImportController(IProductImporter importer) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ImportResult>> Import(
        IFormFile file,
        [FromQuery] string format = "csv",
        [FromQuery] bool dryRun = true)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest("No import file was provided.");
        }

        await using var stream = file.OpenReadStream();
        var result = await importer.ImportAsync(format, stream, dryRun);
        return Ok(result);
    }
}

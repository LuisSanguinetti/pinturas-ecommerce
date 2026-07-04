namespace Backend.BusinessLogic.Importing;

public interface IProductImporter
{
    // Imports products from `content` using the parser registered for `format`.
    // Idempotent: matches existing products on Code, inserting new ones and updating
    // changed invoicing fields (never duplicating). When dryRun is true, nothing is
    // persisted but the would-be outcomes are still reported.
    Task<ImportResult> ImportAsync(string format, Stream content, bool dryRun);
}

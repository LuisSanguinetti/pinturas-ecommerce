using Backend.DataAccess.Repositories;
using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Importing;

// Orchestrates a re-runnable, idempotent seed/reconcile import. Only touches
// invoicing-grade fields (name, price, IVA/IMESI); never overwrites admin-authored
// e-commerce data (category, brand, variants, description, image, stock). Matches on
// product Code. See the product importer notes in code/backend/README.md.
public class ProductImporter(
    IEnumerable<IProductImportParser> parsers,
    IRepository<Product> products) : IProductImporter
{
    // Generous ceiling for a paint catalog; guards memory against runaway files.
    private const int MaxRows = 20_000;

    public async Task<ImportResult> ImportAsync(string format, Stream content, bool dryRun)
    {
        var parser = parsers.FirstOrDefault(p => p.Format.Equals(format, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException($"No importer is registered for format '{format}'.");

        var records = await parser.ParseAsync(content);
        if (records.Count > MaxRows)
        {
            throw new ArgumentException($"Import file has {records.Count} rows — the maximum is {MaxRows}.");
        }

        var duplicateCode = records
            .GroupBy(r => r.Code, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(g => g.Count() > 1);
        if (duplicateCode is not null)
        {
            throw new ArgumentException($"Import file contains duplicate product code '{duplicateCode.Key}'.");
        }

        var outcomes = new List<ImportLineOutcome>();
        var inserted = 0;
        var updated = 0;
        var unchanged = 0;

        // One query for the whole file instead of one per row.
        var codes = records.Select(r => r.Code).ToList();
        var existingByCode = (await products.FindAsync(p => codes.Contains(p.Code)))
            .ToDictionary(p => p.Code);

        foreach (var record in records)
        {
            var existing = existingByCode.GetValueOrDefault(record.Code);

            if (existing is null)
            {
                var product = new Product
                {
                    Id = Guid.NewGuid(),
                    Code = record.Code,
                    Name = record.Name,
                    BasePrice = record.UnitPrice,
                    IvaRate = record.IvaRate,
                    ImesiRate = record.ImesiRate,
                    // Category/Brand/Description/Image/Variants are intentionally left
                    // unset — those are authored later in the admin panel.
                };

                if (!dryRun)
                {
                    await products.AddAsync(product);
                }

                inserted++;
                outcomes.Add(new ImportLineOutcome(record.Code, ImportAction.Insert));
            }
            else if (HasChanges(existing, record))
            {
                existing.Name = record.Name;
                existing.BasePrice = record.UnitPrice;
                existing.IvaRate = record.IvaRate;
                existing.ImesiRate = record.ImesiRate;

                if (!dryRun)
                {
                    products.Update(existing);
                }

                updated++;
                outcomes.Add(new ImportLineOutcome(record.Code, ImportAction.Update));
            }
            else
            {
                unchanged++;
                outcomes.Add(new ImportLineOutcome(record.Code, ImportAction.Unchanged));
            }
        }

        if (!dryRun)
        {
            await products.SaveChangesAsync();
        }

        return new ImportResult(dryRun, records.Count, inserted, updated, unchanged, outcomes);
    }

    private static bool HasChanges(Product existing, ProductImportRecord record)
        => existing.Name != record.Name
            || existing.BasePrice != record.UnitPrice
            || existing.IvaRate != record.IvaRate
            || existing.ImesiRate != record.ImesiRate;
}

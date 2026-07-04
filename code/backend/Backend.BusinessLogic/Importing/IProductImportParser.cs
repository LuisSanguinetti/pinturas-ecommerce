namespace Backend.BusinessLogic.Importing;

// One implementation per export format (CSV, XLSX, XML, ...). New formats are added
// as swappable implementations behind this interface — the importer resolves the
// right parser by `Format` at runtime, so no format is hardcoded into the importer.
public interface IProductImportParser
{
    // Case-insensitive format key, e.g. "csv". Matched against the caller's request.
    string Format { get; }

    // Parses the raw export stream into invoicing-grade records. Should throw on a
    // malformed file so a dry-run surfaces the problem before anything is committed.
    Task<IReadOnlyList<ProductImportRecord>> ParseAsync(Stream content);
}

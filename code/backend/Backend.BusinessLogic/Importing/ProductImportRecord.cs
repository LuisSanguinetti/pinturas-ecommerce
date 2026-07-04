namespace Backend.BusinessLogic.Importing;

// One row from an MVD Factura export. INVOICING-GRADE FIELDS ONLY — the importer
// must never carry e-commerce data (category, brand, variants, description, images,
// stock, SEO), which is authored in the admin panel. `Code` is the join key.
public record ProductImportRecord(
    string Code,
    string Name,
    decimal UnitPrice,
    decimal IvaRate,
    decimal ImesiRate);

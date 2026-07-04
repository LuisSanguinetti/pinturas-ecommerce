using System.Globalization;

namespace Backend.BusinessLogic.Importing;

// First concrete parser. ⚠️ The real MVD Factura export format is UNCONFIRMED
// (see code/backend/README.md) — this assumes a simple header row:
//   code,name,unitPrice,ivaRate,imesiRate
// Adjust the column mapping once a real sample export is provided by Montevideo COMM.
public class CsvProductImportParser : IProductImportParser
{
    public string Format => "csv";

    public async Task<IReadOnlyList<ProductImportRecord>> ParseAsync(Stream content)
    {
        var records = new List<ProductImportRecord>();
        using var reader = new StreamReader(content);

        var headerLine = await reader.ReadLineAsync();
        if (headerLine is null)
        {
            return records;
        }

        var headers = SplitLine(headerLine);
        var idx = MapColumns(headers);

        var lineNumber = 1;
        while (await reader.ReadLineAsync() is { } line)
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var fields = SplitLine(line);

            var code = Get(fields, idx.Code, lineNumber, "code");
            var name = Get(fields, idx.Name, lineNumber, "name");
            var unitPrice = ParseDecimal(Get(fields, idx.UnitPrice, lineNumber, "unitPrice"), lineNumber, "unitPrice");
            var ivaRate = ParseDecimal(Get(fields, idx.IvaRate, lineNumber, "ivaRate"), lineNumber, "ivaRate");
            var imesiRate = ParseDecimal(Get(fields, idx.ImesiRate, lineNumber, "imesiRate"), lineNumber, "imesiRate");

            records.Add(new ProductImportRecord(code, name, unitPrice, ivaRate, imesiRate));
        }

        return records;
    }

    private static string[] SplitLine(string line) => line.Split(',').Select(f => f.Trim()).ToArray();

    private static (int Code, int Name, int UnitPrice, int IvaRate, int ImesiRate) MapColumns(string[] headers)
    {
        int Find(string name)
        {
            var i = Array.FindIndex(headers, h => h.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (i < 0)
            {
                throw new ArgumentException($"Import file is missing required column '{name}'.");
            }

            return i;
        }

        return (Find("code"), Find("name"), Find("unitPrice"), Find("ivaRate"), Find("imesiRate"));
    }

    private static string Get(string[] fields, int index, int lineNumber, string column)
    {
        if (index >= fields.Length || string.IsNullOrWhiteSpace(fields[index]))
        {
            throw new ArgumentException($"Line {lineNumber}: missing value for '{column}'.");
        }

        return fields[index];
    }

    private static decimal ParseDecimal(string value, int lineNumber, string column)
    {
        if (!decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var result))
        {
            throw new ArgumentException($"Line {lineNumber}: '{column}' value '{value}' is not a valid number.");
        }

        return result;
    }
}

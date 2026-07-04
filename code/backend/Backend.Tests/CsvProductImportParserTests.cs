using System.Text;
using Backend.BusinessLogic.Importing;

namespace Backend.Tests;

public class CsvProductImportParserTests
{
    private static Stream Csv(string body) => new MemoryStream(Encoding.UTF8.GetBytes(body));

    private const string Header = "code,name,unitPrice,ivaRate,imesiRate\n";

    [Fact]
    public async Task Parse_ValidRows_ReturnsRecords()
    {
        var parser = new CsvProductImportParser();
        var records = await parser.ParseAsync(Csv(Header + "ABC,Latex,150.5,0.22,0\n"));

        var record = Assert.Single(records);
        Assert.Equal("ABC", record.Code);
        Assert.Equal(150.5m, record.UnitPrice);
    }

    [Fact]
    public async Task Parse_MissingColumn_Throws()
    {
        var parser = new CsvProductImportParser();
        // No 'imesiRate' column.
        await Assert.ThrowsAsync<ArgumentException>(
            () => parser.ParseAsync(Csv("code,name,unitPrice,ivaRate\nABC,Latex,150,0.22\n")));
    }

    [Fact]
    public async Task Parse_MalformedNumber_Throws()
    {
        var parser = new CsvProductImportParser();
        await Assert.ThrowsAsync<ArgumentException>(
            () => parser.ParseAsync(Csv(Header + "ABC,Latex,notanumber,0.22,0\n")));
    }

    [Fact]
    public async Task Parse_SkipsBlankLines()
    {
        var parser = new CsvProductImportParser();
        var records = await parser.ParseAsync(Csv(Header + "ABC,Latex,150,0.22,0\n\n\nDEF,Enamel,200,0.22,0\n"));
        Assert.Equal(2, records.Count);
    }
}

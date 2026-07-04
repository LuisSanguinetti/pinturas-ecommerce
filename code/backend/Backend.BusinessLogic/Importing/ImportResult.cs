namespace Backend.BusinessLogic.Importing;

public enum ImportAction
{
    Insert,
    Update,
    Unchanged,
}

public record ImportLineOutcome(string Code, ImportAction Action, string? Detail = null);

// Summary returned by the importer. In dry-run mode nothing is persisted but the
// same outcomes are reported, so the operator can review before committing.
public record ImportResult(
    bool DryRun,
    int TotalRows,
    int Inserted,
    int Updated,
    int Unchanged,
    IReadOnlyList<ImportLineOutcome> Outcomes);

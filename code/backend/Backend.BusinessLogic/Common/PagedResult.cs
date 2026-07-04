namespace Backend.BusinessLogic.Common;

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);

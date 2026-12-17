namespace GroupSwitch.Api.Dto
{
	public record PagedResponse<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);
}

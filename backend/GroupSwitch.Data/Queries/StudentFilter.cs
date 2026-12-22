using System.Collections.Generic;

namespace GroupSwitch.Data.Queries
{
	public record StudentFilter(
		string? Search,
		IReadOnlyList<int>? StudyBlockIds,
		int? VirtualCategoryId,
		bool? IsAssigned
	);
}
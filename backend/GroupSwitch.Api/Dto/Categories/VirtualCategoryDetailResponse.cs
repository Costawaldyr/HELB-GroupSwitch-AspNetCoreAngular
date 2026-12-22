using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Queries;

namespace GroupSwitch.Api.Dto.Categories
{
	public record VirtualCategoryDetailResponse(int Id, string Code, string Name, int StudentCount)
	{
		public static VirtualCategoryDetailResponse FromSummary(VirtualCategorySummary summary)
		{
			return new VirtualCategoryDetailResponse(summary.Category.Id, summary.Category.Code, summary.Category.Name, summary.StudentCount);
		}

		public static VirtualCategoryDetailResponse FromEntity(VirtualCategory category, int studentCount)
		{
			return new VirtualCategoryDetailResponse(category.Id, category.Code, category.Name, studentCount);
		}
	}
}

using GroupSwitch.Data.Queries;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace GroupSwitch.Api.Dto.Students
{
	public class StudentListQuery
	{
		public const int SearchMaxLength = 100;
		public const int MaximumStudyBlockIds = 20;
		public const int MinimumPageSize = 1;

		[MaxLength(SearchMaxLength)]
		public string? Search { get; set; }

		[MaxLength(MaximumStudyBlockIds)]
		public List<int>? StudyBlockIds { get; set; }

		public int? VirtualCategoryId { get; set; }

		public bool? IsAssigned { get; set; }

		[Range(PageRequest.FirstPageNumber, int.MaxValue)]
		public int Page { get; set; } = PageRequest.FirstPageNumber;

		[Range(MinimumPageSize, PageRequest.MaxSize)]
		public int PageSize { get; set; } = PageRequest.DefaultSize;

		public StudentFilter ToFilter()
		{
			return new StudentFilter(Search, StudyBlockIds, VirtualCategoryId, IsAssigned);
		}

		public PageRequest ToPageRequest()
		{
			return new PageRequest(Page, PageSize);
		}
	}
}
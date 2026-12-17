using GroupSwitch.Data.Queries;
using System.ComponentModel.DataAnnotations;

namespace GroupSwitch.Api.Dto.student
{
	public class StudentListQuery
	{
		public const int SearchMaxLength = 100;

		[MaxLength(SearchMaxLength)]
		public string? Search { get; set; }

		public int? StudyBlockId { get; set; }

		public int? VirtualCategoryId { get; set; }

		public bool? IsAssigned { get; set; }

		[Range(PageRequest.FirstPageNumber, int.MaxValue)]
		public int Page { get; set; } = PageRequest.FirstPageNumber;

		[Range(1, PageRequest.MaxSize)]
		public int PageSize { get; set; } = PageRequest.DefaultSize;

		public StudentFilter ToFilter()
		{
			return new StudentFilter(Search, StudyBlockId, VirtualCategoryId, IsAssigned);
		}

		public PageRequest ToPageRequest()
		{
			return new PageRequest(Page, PageSize);
		}
	}
}

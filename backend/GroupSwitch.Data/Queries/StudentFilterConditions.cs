using GroupSwitch.Data.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

namespace GroupSwitch.Data.Queries
{
	public static class StudentFilterConditions
	{
		public static IEnumerable<Expression<Func<Student, bool>>> From(StudentFilter filter)
		{
			if (!string.IsNullOrWhiteSpace(filter.Search))
			{
				string searchTerm = filter.Search.Trim();
				yield return student => student.StudentNumber.Contains(searchTerm)
					|| student.User!.FirstName.Contains(searchTerm)
					|| student.User!.LastName.Contains(searchTerm)
					|| student.User!.Email.Contains(searchTerm);
			}

			if (filter.StudyBlockIds is { Count: > 0 })
			{
				// List<T>.Contains, not the array/Span-based Enumerable.Contains: the latter crashes
				// EF Core's expression interpreter on .NET 9+ (TypeLoadException on ReadOnlySpan<int>).
				List<int> studyBlockIds = filter.StudyBlockIds.ToList();
				yield return student => student.Assignments.Any(assignment => studyBlockIds.Contains(assignment.StudyBlockId));
			}

			if (filter.VirtualCategoryId is int virtualCategoryId)
			{
				yield return student => student.VirtualCategories.Any(category => category.Id == virtualCategoryId);
			}

			if (filter.IsAssigned is bool isAssigned)
			{
				yield return student => student.Assignments.Any() == isAssigned;
			}
		}
	}
}
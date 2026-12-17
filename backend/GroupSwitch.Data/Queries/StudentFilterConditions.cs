using GroupSwitch.Data.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Data.Queries
{
    public static class StudentFilterConditions
    {
        public static IEnumerable<Expression<Func<Student, bool>>> From(StudentFilter filter)
        {
            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                var searchTerm = filter.SearchTerm.Trim();
                yield return student => student.StudentNumber.Contains(searchTerm)
                            || student.User!.FirstName.Contains(searchTerm)
                            || student.User!.LastName.Contains(searchTerm)
                            || student.User!.Email.Contains(searchTerm);
            }

            if (filter.StudyBlockId is int studyBlockId)
            {
                yield return student => student.Assignments.Any(assignment => assignment.StudyBlockId == studyBlockId);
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

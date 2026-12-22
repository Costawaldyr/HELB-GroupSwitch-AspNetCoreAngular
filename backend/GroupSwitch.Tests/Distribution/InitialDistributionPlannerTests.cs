using GroupSwitch.Business.Distribution.Models;
using GroupSwitch.Business.Distribution.Rules;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace GroupSwitch.Tests.Distribution
{
	public class InitialDistributionPlannerTests
	{
		private static List<DistributionStudent> Students(int count, string? category = null, int firstId = 1)
		{
			return Enumerable.Range(firstId, count)
				.Select(id => new DistributionStudent(id, "Student " + id, category is null ? new List<string>() : new List<string> { category }))
				.ToList();
		}

		[Fact]
		public void Plan_Should_NeverExceedGroupCapacity()
		{
			List<DistributionGroup> groups = new()
			{
				new DistributionGroup(1, "G1", 3, 1),
				new DistributionGroup(2, "G2", 2, 0)
			};

			var result = InitialDistributionPlanner.Plan(Students(10), groups, seed: 7);

			Assert.Equal(4, result.Placements.Count);
			Assert.Equal(6, result.Unplaced.Count);
			Assert.Equal(2, result.Placements.Count(placement => placement.GroupId == 1));
			Assert.Equal(2, result.Placements.Count(placement => placement.GroupId == 2));
			Assert.All(result.Unplaced, student => Assert.Equal(InitialDistributionPlanner.NoCapacityReason, student.Reason));
		}

		[Fact]
		public void Plan_Should_SkipGroupsWithoutCapacity()
		{
			List<DistributionGroup> groups = new()
			{
				new DistributionGroup(1, "G1", null, 0),
				new DistributionGroup(2, "G2", 5, 0)
			};

			var result = InitialDistributionPlanner.Plan(Students(3), groups, seed: 1);

			Assert.All(result.Placements, placement => Assert.Equal(2, placement.GroupId));
		}

		[Fact]
		public void Plan_Should_SpreadACategoryEvenlyOverGroups()
		{
			List<DistributionGroup> groups = new()
			{
				new DistributionGroup(1, "G1", 10, 0),
				new DistributionGroup(2, "G2", 10, 0)
			};
			List<DistributionStudent> students = Students(6, "ERASMUS");

			var result = InitialDistributionPlanner.Plan(students, groups, seed: 3);

			Assert.Equal(3, result.Placements.Count(placement => placement.GroupId == 1));
			Assert.Equal(3, result.Placements.Count(placement => placement.GroupId == 2));
		}

		[Fact]
		public void Plan_Should_BeDeterministic_ForTheSameSeed()
		{
			List<DistributionGroup> groups = new()
			{
				new DistributionGroup(1, "G1", 10, 0),
				new DistributionGroup(2, "G2", 10, 0),
				new DistributionGroup(3, "G3", 10, 0)
			};
			List<DistributionStudent> students = Students(12).Concat(Students(5, "ERASMUS", 100)).ToList();

			var first = InitialDistributionPlanner.Plan(students, groups, seed: 42);
			var second = InitialDistributionPlanner.Plan(students, groups, seed: 42);

			Assert.Equal(first.Placements, second.Placements);
		}

		[Fact]
		public void Plan_Should_PlaceEveryStudentOnce()
		{
			List<DistributionGroup> groups = new()
			{
				new DistributionGroup(1, "G1", 20, 0),
				new DistributionGroup(2, "G2", 20, 0)
			};
			List<DistributionStudent> students = Students(15);

			var result = InitialDistributionPlanner.Plan(students, groups, seed: 9);

			Assert.Equal(15, result.Placements.Select(placement => placement.StudentId).Distinct().Count());
			Assert.Empty(result.Unplaced);
		}
	}
}

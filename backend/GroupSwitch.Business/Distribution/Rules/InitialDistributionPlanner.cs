using GroupSwitch.Business.Distribution.Models;

namespace GroupSwitch.Business.Distribution.Rules
{
	// First distribution of students into the groups of one block (specification 3.1).
	// Deterministic for a given seed: the same students, groups and seed always give the same plan, which makes it testable.
	//
	// Rules:
	//  - a group never receives more students than its remaining capacity (a group without capacity is not used);
	//  - students of a virtual category are spread evenly over the groups (category buckets are dealt one by one
	//    to the group that holds the fewest students of that category);
	//  - students without category are placed afterwards, in a seeded random order, in the least filled group.
	public static class InitialDistributionPlanner
	{
		public const string NoCapacityReason = "No group with a free place.";

		public static (IReadOnlyList<PlannedPlacement> Placements, IReadOnlyList<UnplacedStudent> Unplaced, IReadOnlyList<GroupLoad> Loads) Plan(
			IReadOnlyList<DistributionStudent> students,
			IReadOnlyList<DistributionGroup> groups,
			int seed)
		{
			Random random = new(seed);
			List<GroupState> states = groups
				.Where(group => group.Capacity is not null)
				.OrderBy(group => group.GroupId)
				.Select(group => new GroupState(group))
				.ToList();

			List<PlannedPlacement> placements = new();
			List<UnplacedStudent> unplaced = new();

			foreach (IReadOnlyList<DistributionStudent> bucket in OrderedBuckets(students, random))
			{
				foreach (DistributionStudent student in bucket)
				{
					string? category = CategoryOf(student);
					GroupState? target = ChooseGroup(states, category);

					if (target is null)
					{
						unplaced.Add(new UnplacedStudent(student.StudentId, student.Name, NoCapacityReason));
						continue;
					}

					target.Add(category);
					placements.Add(new PlannedPlacement(student.StudentId, student.Name, target.Group.GroupId, target.Group.Name, category));
				}
			}

			IReadOnlyList<GroupLoad> loads = groups
				.OrderBy(group => group.Name, StringComparer.OrdinalIgnoreCase)
				.Select(group => new GroupLoad(group.GroupId, group.Name, group.Capacity, group.AssignedCount, states.FirstOrDefault(state => state.Group.GroupId == group.GroupId)?.Added ?? 0))
				.ToList();

			return (placements, unplaced, loads);
		}

		// Categories with most students first, then the students without category; each bucket is shuffled with the seed.
		private static List<IReadOnlyList<DistributionStudent>> OrderedBuckets(IReadOnlyList<DistributionStudent> students, Random random)
		{
			IEnumerable<IGrouping<string, DistributionStudent>> buckets = students
				.GroupBy(student => CategoryOf(student) ?? string.Empty)
				.OrderBy(bucket => bucket.Key.Length == 0 ? 1 : 0)
				.ThenByDescending(bucket => bucket.Count())
				.ThenBy(bucket => bucket.Key, StringComparer.Ordinal);

			return buckets
				.Select(bucket => Shuffle(bucket.OrderBy(student => student.StudentId).ToList(), random))
				.ToList();
		}

		// The first category in alphabetical order stands for the student when balancing.
		private static string? CategoryOf(DistributionStudent student)
		{
			return student.CategoryCodes.OrderBy(code => code, StringComparer.Ordinal).FirstOrDefault();
		}

		private static IReadOnlyList<DistributionStudent> Shuffle(List<DistributionStudent> items, Random random)
		{
			for (int index = items.Count - 1; index > 0; index--)
			{
				int swapIndex = random.Next(index + 1);
				(items[index], items[swapIndex]) = (items[swapIndex], items[index]);
			}

			return items;
		}

		private static GroupState? ChooseGroup(List<GroupState> states, string? category)
		{
			return states
				.Where(state => state.RemainingCapacity > 0)
				.OrderBy(state => category is null ? 0 : state.CountOf(category))
				.ThenBy(state => state.FillRatio)
				.ThenBy(state => state.Group.GroupId)
				.FirstOrDefault();
		}

		private sealed class GroupState
		{
			private readonly Dictionary<string, int> addedByCategory = new();

			public GroupState(DistributionGroup group)
			{
				Group = group;
			}

			public DistributionGroup Group { get; }
			public int Added { get; private set; }
			public int RemainingCapacity => Math.Max(0, Group.Capacity!.Value - Group.AssignedCount - Added);
			public double FillRatio => (Group.AssignedCount + Added) / (double)Math.Max(1, Group.Capacity!.Value);

			public int CountOf(string category) => addedByCategory.GetValueOrDefault(category);

			public void Add(string? category)
			{
				Added++;

				if (category is not null)
				{
					addedByCategory[category] = CountOf(category) + 1;
				}
			}
		}
	}
}

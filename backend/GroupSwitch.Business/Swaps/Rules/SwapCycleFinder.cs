using GroupSwitch.Data.Entities;

namespace GroupSwitch.Business.Swaps.Rules
{
	// Finds closed cycles of pending requests inside one block: A wants B's group, B wants C's group, C wants A's group.
	// Each request is used by at most one cycle, so the proposals returned never share a request.
	public static class SwapCycleFinder
	{
		public const int MinimumCycleLength = 3;
		public const int MaximumCycleLength = 6;

		public static IReadOnlyList<IReadOnlyList<ChangeRequest>> FindCycles(IEnumerable<ChangeRequest> pendingRequests)
		{
			List<IReadOnlyList<ChangeRequest>> cycles = new();

			IEnumerable<IGrouping<int, ChangeRequest>> requestsByBlock = pendingRequests
				.GroupBy(request => request.Assignment!.StudyBlockId);

			foreach (IGrouping<int, ChangeRequest> blockRequests in requestsByBlock)
			{
				cycles.AddRange(FindCyclesInBlock(blockRequests.OrderBy(request => request.Id).ToList()));
			}

			return cycles;
		}

		// Shorter cycles first: a direct swap is simpler for the coordinator to validate than a long chain.
		private static List<IReadOnlyList<ChangeRequest>> FindCyclesInBlock(List<ChangeRequest> requests)
		{
			List<IReadOnlyList<ChangeRequest>> cycles = new();
			HashSet<int> usedRequestIds = new();

			for (int length = MinimumCycleLength; length <= MaximumCycleLength; length++)
			{
				foreach (ChangeRequest firstRequest in requests)
				{
					if (usedRequestIds.Contains(firstRequest.Id))
					{
						continue;
					}

					List<ChangeRequest> path = new() { firstRequest };

					if (TryCompleteCycle(path, length, requests, usedRequestIds))
					{
						cycles.Add(path);
						usedRequestIds.UnionWith(path.Select(request => request.Id));
					}
				}
			}

			return cycles;
		}

		// The cycle starts with its smallest request id, so the same cycle is not found once per starting point.
		private static bool TryCompleteCycle(List<ChangeRequest> path, int length, List<ChangeRequest> requests, HashSet<int> usedRequestIds)
		{
			ChangeRequest first = path[0];
			ChangeRequest last = path[^1];

			if (path.Count == length)
			{
				return last.ToGroupId == first.FromGroupId;
			}

			IEnumerable<ChangeRequest> candidates = requests.Where(request =>
				request.Id > first.Id
				&& !usedRequestIds.Contains(request.Id)
				&& request.FromGroupId == last.ToGroupId
				&& path.All(step => step.Id != request.Id && step.StudentId != request.StudentId));

			foreach (ChangeRequest candidate in candidates)
			{
				path.Add(candidate);

				if (TryCompleteCycle(path, length, requests, usedRequestIds))
				{
					return true;
				}

				path.RemoveAt(path.Count - 1);
			}

			return false;
		}

		// True when each request leads to the group the next one leaves, and the last one leads back to the first.
		public static bool IsClosedCycle(IReadOnlyCollection<ChangeRequest> requests)
		{
			if (requests.Count < MinimumCycleLength)
			{
				return false;
			}

			List<ChangeRequest> remaining = requests.ToList();
			ChangeRequest first = remaining[0];
			ChangeRequest current = first;
			remaining.RemoveAt(0);

			while (remaining.Count > 0)
			{
				ChangeRequest? next = remaining.FirstOrDefault(request => request.FromGroupId == current.ToGroupId);

				if (next is null)
				{
					return false;
				}

				remaining.Remove(next);
				current = next;
			}

			return current.ToGroupId == first.FromGroupId;
		}
	}
}

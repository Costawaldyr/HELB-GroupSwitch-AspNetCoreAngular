using GroupSwitch.Business.Common.Exceptions;

namespace GroupSwitch.Business.Common.Guards
{
	public readonly record struct UniqueCheck(string FieldName, string Value, Func<string, CancellationToken, Task<bool>> ExistsAsync);

	public static class UniqueValueGuard
	{
		public static async Task EnsureAllAreFreeAsync(IEnumerable<UniqueCheck> checks, CancellationToken cancellationToken)
		{
			foreach (UniqueCheck check in checks)
			{
				bool isAlreadyUsed = await check.ExistsAsync(check.Value, cancellationToken);
				if (isAlreadyUsed)
				{
					throw new DuplicateValueException(check.FieldName, check.Value);
				}
			}
		}
	}
}
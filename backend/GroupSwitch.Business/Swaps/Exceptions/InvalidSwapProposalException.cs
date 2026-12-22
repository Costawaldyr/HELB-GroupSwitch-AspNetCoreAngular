namespace GroupSwitch.Business.Swaps.Exceptions
{
	// The submitted requests do not form a valid swap (not a closed cycle, several blocks, duplicates...).
	public class InvalidSwapProposalException : Exception
	{
		public InvalidSwapProposalException(string reason) : base($"Invalid swap proposal: {reason}")
		{
		}
	}
}

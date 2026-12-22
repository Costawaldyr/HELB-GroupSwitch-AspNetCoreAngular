using GroupSwitch.Business.Swaps.Models;

namespace GroupSwitch.Api.Dto.Swaps
{
	public record SwapStepResponse(
		int ChangeRequestId,
		int StudentId,
		string StudentName,
		int FromGroupId,
		string FromGroupName,
		int ToGroupId,
		string ToGroupName);

	public record SwapProposalResponse(int StudyBlockId, string StudyBlockName, IReadOnlyList<SwapStepResponse> Steps)
	{
		public static SwapProposalResponse FromModel(SwapProposal proposal)
		{
			return new SwapProposalResponse(
				proposal.StudyBlockId,
				proposal.StudyBlockName,
				proposal.Steps
					.Select(step => new SwapStepResponse(
						step.ChangeRequestId,
						step.StudentId,
						step.StudentName,
						step.FromGroupId,
						step.FromGroupName,
						step.ToGroupId,
						step.ToGroupName))
					.ToList());
		}
	}
}

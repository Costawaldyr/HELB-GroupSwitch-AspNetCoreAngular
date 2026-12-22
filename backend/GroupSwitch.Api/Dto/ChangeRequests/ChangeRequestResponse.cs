using GroupSwitch.Data.Entities;

namespace GroupSwitch.Api.Dto.ChangeRequests
{
	public record ChangeRequestResponse(
		int Id,
		int StudentId,
		int StudyBlockId,
		int FromGroupId,
		int ToGroupId,
		string Reason,
		string Status,
		DateTime CreatedAtUtc
	){
		public static ChangeRequestResponse FromEntity(ChangeRequest changeRequest)
		{
			return new ChangeRequestResponse(
				changeRequest.Id,
				changeRequest.StudentId,
				changeRequest.Assignment.StudyBlockId,
				changeRequest.FromGroupId,
				changeRequest.ToGroupId,
				changeRequest.Reason,
				changeRequest.Status.ToString(),
				changeRequest.CreatedAtUtc
			);
		}
	}
}

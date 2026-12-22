using GroupSwitch.Data.Entities;

namespace GroupSwitch.Api.Dto.Groups
{
	public record StudyBlockResponse(int Id, string Name)
	{
		public static StudyBlockResponse FromEntity(StudyBlock studyBlock)
		{
			return new StudyBlockResponse(studyBlock.Id, studyBlock.Name);
		}
	}
}

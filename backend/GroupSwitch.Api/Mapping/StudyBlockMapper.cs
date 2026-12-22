using GroupSwitch.Business.Users.Models;
using GroupSwitch.Data.Entities;
using System.Collections.Generic;
using System.Linq;
using GroupSwitch.Api.Dto.Groups;
using GroupSwitch.Business.Groups.Models;

namespace GroupSwitch.Api.Mapping
{
	public class StudyBlockMapper
	{
		public NewStudyBlock ToNewStudyBlock(StudyBlockRequest request)
		{
			return new NewStudyBlock(request.Name);
		}

		public StudyBlockResponse ToResponse(StudyBlock studyBlock)
		{
			return StudyBlockResponse.FromEntity(studyBlock);
		}

		public IReadOnlyList<StudyBlockResponse> ToResponses(IEnumerable<StudyBlock> studyBlocks)
		{
			return studyBlocks.Select(ToResponse).ToList();
		}
	}
}
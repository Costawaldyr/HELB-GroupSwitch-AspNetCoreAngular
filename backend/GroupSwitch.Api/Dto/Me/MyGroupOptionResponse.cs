using GroupSwitch.Data.Entities;

namespace GroupSwitch.Api.Dto.Me
{
	public record MyGroupOptionResponse(int Id, string Name, int? Capacity)
	{
		public static MyGroupOptionResponse FromEntity(StudentGroup group)
		{
			return new MyGroupOptionResponse(group.Id, group.Name, group.Capacity);
		}
	}
}

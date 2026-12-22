namespace GroupSwitch.Business.Categories.Exceptions
{
	public class VirtualCategoryInUseException : Exception
	{
		public VirtualCategoryInUseException(int id, int studentCount) : base($"Virtual category {id} is still used by {studentCount} student(s) and cannot be deleted.")
		{
		}
	}
}

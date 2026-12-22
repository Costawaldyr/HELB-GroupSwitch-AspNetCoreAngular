namespace GroupSwitch.Business.Categories.Exceptions
{
	public class VirtualCategoryNotFoundException : Exception
	{
		public VirtualCategoryNotFoundException(int id) : base($"Virtual category '{id}' was not found.")
		{
		}
	}
}

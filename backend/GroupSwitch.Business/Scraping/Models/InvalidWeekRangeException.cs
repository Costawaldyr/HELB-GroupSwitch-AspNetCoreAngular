namespace GroupSwitch.Business.Scraping.Models
{
    public class InvalidWeekRangeException : Exception
    {
        private const string MessageFormat = "Weeks must satisfy {0} <= firstWeek <= lastWeek <= {1}.";

        public InvalidWeekRangeException(int firstAllowedWeek, int lastAllowedWeek)
            : base(string.Format(MessageFormat, firstAllowedWeek, lastAllowedWeek))
        {
        }
    }
}

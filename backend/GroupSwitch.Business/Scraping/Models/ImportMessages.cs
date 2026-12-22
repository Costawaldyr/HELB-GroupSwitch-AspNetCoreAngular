namespace GroupSwitch.Business.Scraping.Models
{
    public static class ImportMessages
    {
        public const string Started = "Import started";
        public const string GroupSavedFormat = "{0}: {1} sessions, {2} weeks";
        public const string WeekRejectedFormat = "{0}, week {1} not saved ({2}): {3}";
        public const string FinishedFormat = "Import finished ({0}): {1} groups, {2} sessions, {3} weeks saved, {4} weeks rejected";
        public const string Cancelled = "Import cancelled on request.";
        public const string Shutdown = "Import interrupted: the application is shutting down.";
        public const string Interrupted = "Import interrupted: the application restarted during the import.";
        public const string TooManyFailedGroupsFormat = "Import stopped: {0} groups in a row without any retrieved week (site unavailable or page in an unexpected state).";
        public const string UnexpectedFailureFormat = "Import stopped on an unexpected error: {0}";
        public const string MissingScope = "The import does not specify an academic year or weeks.";
    }
}

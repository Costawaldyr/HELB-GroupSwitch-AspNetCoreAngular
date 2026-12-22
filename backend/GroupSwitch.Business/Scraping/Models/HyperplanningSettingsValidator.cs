using GroupSwitch.Data.Entities;
using Microsoft.Extensions.Options;

namespace GroupSwitch.Business.Scraping.Models
{
    public class HyperplanningSettingsValidator : IValidateOptions<HyperplanningSettings>
    {
        public const int LastPossibleWeek = 55;
        public const int MaxParallelPages = 6;

        private const string ParallelPagesFormat = "Hyperplanning:ParallelPages must be between 1 and {0}.";

        private const string PageUrlMessage = "Hyperplanning:PageUrl must be an absolute https address.";
        private const string AcademicYearFormat = "Hyperplanning:AcademicYear is required and at most {0} characters long.";
        private const string FirstMondayMessage = "Hyperplanning:FirstMonday must be a Monday.";
        private const string WeekRangeFormat = "Hyperplanning:FirstWeek et LastWeek doivent respecter 1 <= FirstWeek <= LastWeek <= {0}.";
        private const string TimeoutMessage = "Hyperplanning:TimeoutMs must be greater than 0.";
        private const string DelayMessage = "Hyperplanning:DelayBetweenRequestsMs cannot be negative.";

        public ValidateOptionsResult Validate(string? name, HyperplanningSettings settings)
        {
            var errors = ErrorsOf(settings).ToList();

            return errors.Any() ? ValidateOptionsResult.Fail(errors) : ValidateOptionsResult.Success;
        }

        private IEnumerable<string> ErrorsOf(HyperplanningSettings settings)
        {
            if (!Uri.TryCreate(settings.PageUrl, UriKind.Absolute, out var pageUri) || pageUri.Scheme != Uri.UriSchemeHttps)
            {
                yield return PageUrlMessage;
            }

            if (string.IsNullOrWhiteSpace(settings.AcademicYear) || settings.AcademicYear.Length > ScheduleCoverage.AcademicYearMaxLength)
            {
                yield return string.Format(AcademicYearFormat, ScheduleCoverage.AcademicYearMaxLength);
            }

            if (settings.FirstMonday.DayOfWeek != DayOfWeek.Monday)
            {
                yield return FirstMondayMessage;
            }

            if (settings.FirstWeek < 1 || settings.LastWeek < settings.FirstWeek || settings.LastWeek > LastPossibleWeek)
            {
                yield return string.Format(WeekRangeFormat, LastPossibleWeek);
            }

            if (settings.TimeoutMs <= 0)
            {
                yield return TimeoutMessage;
            }

            if (settings.DelayBetweenRequestsMs < 0)
            {
                yield return DelayMessage;
            }

            if (settings.ParallelPages < 1 || settings.ParallelPages > MaxParallelPages)
            {
                yield return string.Format(ParallelPagesFormat, MaxParallelPages);
            }
        }
    }
}

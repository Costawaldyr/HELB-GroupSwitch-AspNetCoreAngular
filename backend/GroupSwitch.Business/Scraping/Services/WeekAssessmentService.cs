using System.Text.Json;
using GroupSwitch.Business.Scraping.Conversion;
using GroupSwitch.Business.Scraping.Interfaces;
using GroupSwitch.Business.Scraping.Models;
using GroupSwitch.Business.Scraping.Parsing;
using GroupSwitch.Data.Entities;

namespace GroupSwitch.Business.Scraping.Services
{
    public class WeekAssessmentService : IWeekAssessmentService
    {
        private const string UnknownFailureMessage = "Retrieval failed without a stated reason.";
        private const string NotAScheduleMessage = "The response is not a readable timetable.";
        private const string RequestMismatchMessage = "The request is not about this group and week.";
        private const string OtherWeekFormat = "The response contains classes of week {0} instead of week {1}.";
        private const string OutsideTheGridMessage = "A class falls outside the time grid (invalid position or duration).";
        private const string MissingSubjectMessage = "A class has no subject.";
        private const string FieldTooLongFormat = "Field {0} is too long: {1} characters (maximum {2}).";
        private const string CompleteFormat = "{0} sessions";
        private const string CompleteEmptyMessage = "Verified empty week: no class, no cancellation.";

        private readonly ResponseClassifier _classifier = new();
        private readonly ScheduleRequestParser _requestParser = new();
        private readonly IWeekScheduleParser _parser;
        private readonly ISessionBuilder _sessionBuilder;

        public WeekAssessmentService(IWeekScheduleParser parser, ISessionBuilder sessionBuilder)
        {
            _parser = parser;
            _sessionBuilder = sessionBuilder;
        }

        public WeekAssessment Assess(WeekRetrieval retrieval)
        {
            if (!retrieval.IsSuccessful)
            {
                return Rejected(retrieval, WeekResponseStatus.RetrievalFailed, retrieval.FailureReason ?? UnknownFailureMessage);
            }

            if (retrieval.Json is null || !_classifier.IsSchedule(retrieval.Json))
            {
                return Rejected(retrieval, WeekResponseStatus.Invalid, NotAScheduleMessage);
            }

            List<ParsedSession> parsedSessions;

            try
            {
                parsedSessions = _parser.Parse(retrieval.Json).ToList();
            }
            catch (Exception exception) when (exception is HyperplanningFormatException or JsonException)
            {
                return Rejected(retrieval, WeekResponseStatus.Invalid, exception.Message);
            }

            if (!IsRequestOfThisWeek(retrieval))
            {
                return Rejected(retrieval, WeekResponseStatus.Uncorrelated, RequestMismatchMessage);
            }

            var otherWeekSession = parsedSessions.FirstOrDefault(session => session.Week != retrieval.RequestedWeek);

            if (otherWeekSession is not null)
            {
                var message = string.Format(OtherWeekFormat, otherWeekSession.Week, retrieval.RequestedWeek);

                return Rejected(retrieval, WeekResponseStatus.Uncorrelated, message);
            }

            if (parsedSessions.Any(IsOutsideTheGrid))
            {
                return Rejected(retrieval, WeekResponseStatus.Invalid, OutsideTheGridMessage);
            }

            if (parsedSessions.Any(session => string.IsNullOrWhiteSpace(session.Title)))
            {
                return Rejected(retrieval, WeekResponseStatus.Invalid, MissingSubjectMessage);
            }

            var tooLongField = parsedSessions.Select(TooLongFieldOf).FirstOrDefault(diagnostic => diagnostic is not null);

            if (tooLongField is not null)
            {
                return Rejected(retrieval, WeekResponseStatus.Invalid, tooLongField);
            }

            if (!parsedSessions.Any())
            {
                return new WeekAssessment(retrieval.GroupName, retrieval.RequestedWeek, WeekResponseStatus.CompleteEmpty, new List<ScheduledSession>(), CompleteEmptyMessage);
            }

            var sessions = _sessionBuilder.Build(parsedSessions, week => week == retrieval.RequestedWeek).ToList();

            return new WeekAssessment(retrieval.GroupName, retrieval.RequestedWeek, WeekResponseStatus.Complete, sessions, string.Format(CompleteFormat, sessions.Count));
        }

        private bool IsRequestOfThisWeek(WeekRetrieval retrieval)
        {
            if (retrieval.RequestBody is null)
            {
                return true;
            }

            var request = _requestParser.Parse(retrieval.RequestBody);

            return request is not null
                && request.GroupName == retrieval.GroupName
                && request.Week == retrieval.RequestedWeek;
        }

        private bool IsOutsideTheGrid(ParsedSession session)
        {
            var weekSlotCount = SessionTimeCalculator.DaysPerWeek * SessionTimeCalculator.SlotsPerDay;
            var slotInDay = session.Position % SessionTimeCalculator.SlotsPerDay;

            return session.Position < 0
                || session.Position >= weekSlotCount
                || session.DurationInSlots <= 0
                || slotInDay + session.DurationInSlots > SessionTimeCalculator.SlotsPerDay;
        }

        private string? TooLongFieldOf(ParsedSession session)
        {
            var fields = new[]
            {
                (Name: nameof(ParsedSession.Title), Length: session.Title.Length, MaxLength: Activity.TitleMaxLength),
                (Name: nameof(ParsedSession.Teacher), Length: session.Teacher.Length, MaxLength: ScheduledSession.TeacherMaxLength),
                (Name: nameof(ParsedSession.Room), Length: session.Room.Length, MaxLength: ScheduledSession.RoomMaxLength),
                (Name: nameof(ParsedSession.Remark), Length: session.Remark.Length, MaxLength: ScheduledSession.RemarkMaxLength)
            };

            foreach (var field in fields)
            {
                if (field.Length > field.MaxLength)
                {
                    return string.Format(FieldTooLongFormat, field.Name, field.Length, field.MaxLength);
                }
            }

            return null;
        }

        private WeekAssessment Rejected(WeekRetrieval retrieval, WeekResponseStatus status, string diagnostic)
        {
            return new WeekAssessment(retrieval.GroupName, retrieval.RequestedWeek, status, new List<ScheduledSession>(), diagnostic);
        }
    }
}

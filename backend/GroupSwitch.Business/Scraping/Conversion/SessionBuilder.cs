using GroupSwitch.Business.Scraping.Interfaces;
using GroupSwitch.Business.Scraping.Models;
using GroupSwitch.Data.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Scraping.Conversion
{
    public class SessionBuilder : ISessionBuilder
    {
        private readonly SessionTimeCalculator _calculator;

        public SessionBuilder(SessionTimeCalculator calculator)
        {
            _calculator = calculator;
        }

        public IEnumerable<ScheduledSession> Build(IEnumerable<ParsedSession> parsedSessions, Func<int, bool> isWeekWanted)
        {
            var wantedSessions = parsedSessions.Where(parsed => isWeekWanted(parsed.Week));

            foreach (var parsed in wantedSessions)
            {
                foreach (var session in ToScheduledSessions(parsed))
                {
                    yield return session;
                }
            }
        }

        // A course given to sub-groups "1" and "2" becomes two sessions; a course without sub-group stays one session of the promotion.
        private IEnumerable<ScheduledSession> ToScheduledSessions(ParsedSession parsed)
        {
            if (parsed.SubGroupNames.Count == 0)
            {
                yield return ToScheduledSession(parsed, null);
                yield break;
            }

            foreach (var subGroupName in parsed.SubGroupNames)
            {
                yield return ToScheduledSession(parsed, new StudentGroup { Name = subGroupName });
            }
        }

        private ScheduledSession ToScheduledSession(ParsedSession parsed, StudentGroup? subGroup)
        {
            var start = _calculator.StartOf(parsed.Week, parsed.Position);

            return new ScheduledSession
            {
                WeekNumber = parsed.Week,
                Start = start,
                End = _calculator.EndOf(start, parsed.DurationInSlots),
                Room = parsed.Room,
                Teacher = parsed.Teacher,
                Remark = parsed.Remark,
                IsCancelled = parsed.IsCancelled,
                Activity = new Activity { Title = parsed.Title },
                StudentGroup = subGroup
            };
        }
    }
}

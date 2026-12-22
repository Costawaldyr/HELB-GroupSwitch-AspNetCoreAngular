namespace GroupSwitch.Api.Dto.Schedules
{
    public record WeekScheduleDto(
        int Week,
        string Coverage,
        DateTime? LastVerifiedAtUtc,
        IEnumerable<SessionDto> Sessions
    );
}

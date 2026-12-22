namespace GroupSwitch.Api.Dto.Schedules
{
    public record ScheduleDto(
        string GroupName,
        string AcademicYear,
        IEnumerable<WeekScheduleDto> Weeks
    );
}

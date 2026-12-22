namespace GroupSwitch.Api.Dto.Imports
{
    public record ImportLogDto(
        DateTime Moment, 
        string Level, 
        string Message
    );
}

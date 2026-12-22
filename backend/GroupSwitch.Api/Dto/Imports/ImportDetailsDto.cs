namespace GroupSwitch.Api.Dto.Imports
{
    public record ImportDetailsDto(
        ImportRunDto Run, 
        IEnumerable<ImportLogDto> Log
    );

}

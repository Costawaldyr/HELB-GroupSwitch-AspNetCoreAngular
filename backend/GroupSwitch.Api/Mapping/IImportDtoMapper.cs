using GroupSwitch.Data.Entities;
using GroupSwitch.Api.Dto.Imports;

namespace GroupSwitch.Api.Mapping
{
    public interface IImportDtoMapper
    {
        ImportRunDto ToDto(ImportRun run);
        ImportDetailsDto ToDetailsDto(ImportRun run);
    }
}
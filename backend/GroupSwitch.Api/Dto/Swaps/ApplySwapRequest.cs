using System.ComponentModel.DataAnnotations;

namespace GroupSwitch.Api.Dto.Swaps
{
	public record ApplySwapRequest([Required, MinLength(2), MaxLength(20)] List<int> ChangeRequestIds);
}

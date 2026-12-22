using GroupSwitch.Api.Dto.Settings;
using GroupSwitch.Api.Security;
using GroupSwitch.Business.AI.Exceptions;
using GroupSwitch.Business.AI.Interfaces;
using GroupSwitch.Business.AI.Settings.Interfaces;
using GroupSwitch.Business.AI.Settings.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace GroupSwitch.Api.Controllers;

// AI provider, model and API key. Admin only; the key can be written but never read back.
[ApiController]
[Route("api/settings/ai")]
[Authorize(Policy = Policies.AdminOnly)]
public class AiSettingsController : ControllerBase
{
	// Harmless text with no personal data, only used to check that the provider answers.
	private const string ConnectionTestText = "I would like to change group because I work on Wednesday afternoon.";

	private readonly IAiSettingsService _settingsService;
	private readonly IRequestAnalyzer _requestAnalyzer;

	public AiSettingsController(IAiSettingsService settingsService, IRequestAnalyzer requestAnalyzer)
	{
		_settingsService = settingsService;
		_requestAnalyzer = requestAnalyzer;
	}

	[HttpGet]
	[ProducesResponseType(StatusCodes.Status200OK)]
	public async Task<ActionResult<AiSettingsResponse>> Get(CancellationToken cancellationToken)
	{
		return Ok(AiSettingsResponse.FromModel(await _settingsService.GetAsync(cancellationToken)));
	}

	[HttpPut]
	[ProducesResponseType(StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	public async Task<ActionResult<AiSettingsResponse>> Update([FromBody] UpdateAiSettingsRequest request, CancellationToken cancellationToken)
	{
		EffectiveAiSettings settings = await _settingsService.UpdateAsync(request.Provider, request.Model, request.ApiKey, cancellationToken);

		return Ok(AiSettingsResponse.FromModel(settings));
	}

	// Forgets the saved provider, model and key: configuration values apply again.
	[HttpDelete]
	[ProducesResponseType(StatusCodes.Status200OK)]
	public async Task<ActionResult<AiSettingsResponse>> Reset(CancellationToken cancellationToken)
	{
		return Ok(AiSettingsResponse.FromModel(await _settingsService.ResetAsync(cancellationToken)));
	}

	// A failing provider is an expected answer here (success = false), not a server error.
	[HttpPost("test")]
	[ProducesResponseType(StatusCodes.Status200OK)]
	public async Task<ActionResult<AiConnectionTestResponse>> TestConnection(CancellationToken cancellationToken)
	{
		EffectiveAiSettings settings = await _settingsService.GetAsync(cancellationToken);
		Stopwatch stopwatch = Stopwatch.StartNew();

		try
		{
			await _requestAnalyzer.AnalyzeAsync(ConnectionTestText, cancellationToken);

			return Ok(new AiConnectionTestResponse(true, "The provider answered correctly.", settings.Provider.ToString(), settings.Model, stopwatch.ElapsedMilliseconds));
		}
		catch (AiAnalysisUnavailableException exception)
		{
			return Ok(new AiConnectionTestResponse(false, exception.Message, settings.Provider.ToString(), settings.Model, stopwatch.ElapsedMilliseconds));
		}
	}
}

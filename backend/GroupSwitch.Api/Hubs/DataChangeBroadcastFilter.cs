using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.SignalR;

namespace GroupSwitch.Api.Hubs
{
	// Tells every connected client that data changed after a successful write (POST/PUT/PATCH/DELETE).
	// The payload is only the controller name: clients reload through the REST API, which enforces authorization.
	public class DataChangeBroadcastFilter : IAsyncActionFilter
	{
		// These controllers never change data that other screens display.
		private static readonly HashSet<string> IgnoredControllers = new(StringComparer.OrdinalIgnoreCase)
		{
			"Auth",
			"RequestAnalysis",
			"RequestTimetable",
			"AiSettings"
		};

		private static readonly HashSet<string> ReadingMethods = new(StringComparer.OrdinalIgnoreCase)
		{
			HttpMethods.Get,
			HttpMethods.Head,
			HttpMethods.Options
		};

		private readonly IHubContext<NotificationsHub> _hubContext;
		private readonly ILogger<DataChangeBroadcastFilter> _logger;

		public DataChangeBroadcastFilter(IHubContext<NotificationsHub> hubContext, ILogger<DataChangeBroadcastFilter> logger)
		{
			_hubContext = hubContext;
			_logger = logger;
		}

		public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
		{
			ActionExecutedContext executed = await next();

			string method = context.HttpContext.Request.Method;
			string? controller = context.RouteData.Values["controller"]?.ToString();
			// The response status is not written yet at this stage: read it from the action result.
			int statusCode = (executed.Result as IStatusCodeActionResult)?.StatusCode ?? StatusCodes.Status200OK;
			bool succeeded = executed.Exception is null || executed.ExceptionHandled;
			bool isWrite = !ReadingMethods.Contains(method);

			if (!succeeded || !isWrite || controller is null || IgnoredControllers.Contains(controller) || statusCode is < 200 or >= 300)
			{
				return;
			}

			try
			{
				await _hubContext.Clients.All.SendAsync(NotificationsHub.DataChangedEvent, controller, context.HttpContext.RequestAborted);
			}
			catch (Exception exception) when (exception is not OperationCanceledException)
			{
				// A notification failure must never turn a committed change into an error response.
				_logger.LogWarning(exception, "Could not broadcast the data change of {Controller}.", controller);
			}
		}
	}
}

using GroupSwitch.Api.Hubs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace GroupSwitch.Tests.Api
{
	public class DataChangeBroadcastFilterTests
	{
		[Fact]
		public async Task Should_BroadcastControllerName_When_WriteSucceeds()
		{
			RecordingHubContext hub = new();

			await RunFilterAsync(hub, HttpMethods.Post, "Students", new OkObjectResult("done"));

			Assert.Equal(new[] { "Students" }, hub.SentEntities);
		}

		[Fact]
		public async Task Should_NotBroadcast_When_RequestOnlyReads()
		{
			RecordingHubContext hub = new();

			await RunFilterAsync(hub, HttpMethods.Get, "Students", new OkObjectResult("done"));

			Assert.Empty(hub.SentEntities);
		}

		[Fact]
		public async Task Should_NotBroadcast_When_WriteIsRejected()
		{
			RecordingHubContext hub = new();

			await RunFilterAsync(hub, HttpMethods.Put, "Students", new BadRequestObjectResult("invalid"));

			Assert.Empty(hub.SentEntities);
		}

		[Fact]
		public async Task Should_NotBroadcast_When_ControllerNeverChangesDisplayedData()
		{
			RecordingHubContext hub = new();

			await RunFilterAsync(hub, HttpMethods.Post, "Auth", new OkObjectResult("token"));

			Assert.Empty(hub.SentEntities);
		}

		[Fact]
		public async Task Should_NotFail_When_BroadcastThrows()
		{
			RecordingHubContext hub = new() { ThrowOnSend = true };

			Exception? thrown = await Record.ExceptionAsync(
				() => RunFilterAsync(hub, HttpMethods.Delete, "Categories", new NoContentResult()));

			Assert.Null(thrown);
		}

		private static async Task RunFilterAsync(RecordingHubContext hub, string method, string controller, IActionResult result)
		{
			DefaultHttpContext httpContext = new();
			httpContext.Request.Method = method;
			RouteData routeData = new();
			routeData.Values["controller"] = controller;
			ActionContext actionContext = new(httpContext, routeData, new ActionDescriptor());

			ActionExecutingContext executing = new(actionContext, new List<IFilterMetadata>(), new Dictionary<string, object?>(), new object());
			ActionExecutedContext executed = new(actionContext, new List<IFilterMetadata>(), new object()) { Result = result };

			DataChangeBroadcastFilter filter = new(hub, NullLogger<DataChangeBroadcastFilter>.Instance);
			await filter.OnActionExecutionAsync(executing, () => Task.FromResult(executed));
		}

		private sealed class RecordingHubContext : IHubContext<NotificationsHub>, IHubClients, IClientProxy
		{
			public List<string> SentEntities { get; } = new();
			public bool ThrowOnSend { get; init; }

			public IHubClients Clients => this;
			public IGroupManager Groups => throw new NotSupportedException();

			public IClientProxy All => this;
			public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => this;
			public IClientProxy Client(string connectionId) => this;
			public IClientProxy Clients_(IReadOnlyList<string> connectionIds) => this;
			public IClientProxy Group(string groupName) => this;
			public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => this;
			public IClientProxy Groups_(IReadOnlyList<string> groupNames) => this;
			public IClientProxy User(string userId) => this;
			public IClientProxy Users(IReadOnlyList<string> userIds) => this;
			IClientProxy IHubClients<IClientProxy>.Clients(IReadOnlyList<string> connectionIds) => this;
			IClientProxy IHubClients<IClientProxy>.Groups(IReadOnlyList<string> groupNames) => this;

			public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default)
			{
				if (ThrowOnSend)
				{
					throw new InvalidOperationException("hub unavailable");
				}

				SentEntities.Add((string)args[0]!);
				return Task.CompletedTask;
			}
		}
	}
}

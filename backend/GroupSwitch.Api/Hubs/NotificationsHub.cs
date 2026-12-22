using GroupSwitch.Api.Security;
using GroupSwitch.Business.Users.Interfaces;
using GroupSwitch.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;
using System.Text.RegularExpressions;

namespace GroupSwitch.Api.Hubs
{
	// The hub only tells clients that something changed. Clients reload data through the normal REST API.
	[Authorize]
	public class NotificationsHub : Hub
	{
		public const string RequestsChangedEvent = "requestsChanged";
		public const string DataChangedEvent = "dataChanged";
		public const string AdminsGroup = "admins";

		private readonly IStudentService _studentService;

		public NotificationsHub(IStudentService studentService)
		{
			_studentService = studentService;
		}

		public static string StudentGroup(int studentId) => $"student-{studentId}";

		public override async Task OnConnectedAsync()
		{
			if (Context.User?.IsInRole(Roles.Admin) == true)
			{
				await Groups.AddToGroupAsync(Context.ConnectionId, AdminsGroup);
			}
			else if (Context.User?.IsInRole(Roles.Student) == true)
			{
				string? userIdClaim = Context.User.FindFirstValue(ClaimTypes.NameIdentifier);
				if (Guid.TryParse(userIdClaim, out Guid userId))
				{
					Student? student = await _studentService.GetByUserIdAsync(userId, Context.ConnectionAborted);
					if (student is not null)
					{
						await Groups.AddToGroupAsync(Context.ConnectionId, StudentGroup(student.Id));
					}
				}
			}

			await base.OnConnectedAsync();
		}
	}
}

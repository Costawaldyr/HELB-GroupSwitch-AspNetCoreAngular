using GroupSwitch.Api.ErrorHandling;
using GroupSwitch.Api.Extensions;
using GroupSwitch.Business.Distribution.Interfaces;
using GroupSwitch.Business.Distribution.Services;
using GroupSwitch.Business.Swaps.Interfaces;
using GroupSwitch.Business.Swaps.Services;
using GroupSwitch.Business.Timetable.Interfaces;
using GroupSwitch.Business.Timetable.Services;
using GroupSwitch.Api.Hubs;
using GroupSwitch.Api.Mapping;
using GroupSwitch.Api.Security;
using GroupSwitch.Api.Workers;
using GroupSwitch.Business.Assignments.Interfaces;
using GroupSwitch.Business.Assignments.Services;
using GroupSwitch.Business.Auth.Interfaces;
using GroupSwitch.Business.Auth.Services;
using GroupSwitch.Business.FileManager.Interfaces;
using GroupSwitch.Business.FileManager.Pdf;
using GroupSwitch.Business.FileManager.Services;
using GroupSwitch.Business.Groups.Interfaces;
using GroupSwitch.Business.Groups.Services;
using GroupSwitch.Business.Requests.Interfaces;
using GroupSwitch.Business.Requests.Services;
using GroupSwitch.Business.Scraping.Conversion;
using GroupSwitch.Business.Scraping.Interfaces;
using GroupSwitch.Business.Scraping.Models;
using GroupSwitch.Business.Scraping.Parsing;
using GroupSwitch.Business.Scraping.Retrieval;
using GroupSwitch.Business.Scraping.Services;
using GroupSwitch.Business.Users.Interfaces;
using GroupSwitch.Business.Users.Services;
using GroupSwitch.Data;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Repositories;
using GroupSwitch.Data.Repositories.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Net.Http.Headers;
using Microsoft.OpenApi.Models;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

// Create the WebApplication builder to configure services and middleware
var builder = WebApplication.CreateBuilder(args);

// Retrieve JWT settings from configuration and validate they exist
var jwtSettings = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()
    ?? throw new InvalidOperationException($"Configuration section '{JwtSettings.SectionName}' is missing.");

jwtSettings.Validate();

// Retrieve allowed CORS origins from configuration
var allowedOrigins = builder.Configuration.GetSection($"{CorsSettings.SectionName}:AllowedOrigins").Get<string[]>() ?? [];

// Constants for login rate limiting configuration
const int LoginPermitLimit = 5;
const int NoQueue = 0;
const string UnknownClientAddress = "unknown";
var loginWindow = TimeSpan.FromMinutes(1);

// ============================================
// REGISTER DATABASE SERVICES
// ============================================

// Configure the Entity Framework Core database context with SQL Server
builder.Services.AddDbContext<GroupSwitchDbContext>(
    options => options.UseSqlServer(builder.Configuration[DatabaseSettings.ConnectionStringKey]));

// ============================================
// REGISTER DATA LAYER SERVICES (Repositories)
// ============================================

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<IStudentRepository, StudentRepository>();
builder.Services.AddScoped<IStudyBlockRepository, StudyBlockRepository>();
builder.Services.AddScoped<IStudentGroupRepository, StudentGroupRepository>();
builder.Services.AddScoped<IVirtualCategoryRepository, VirtualCategoryRepository>();
builder.Services.AddScoped<IAssignmentRepository, AssignmentRepository>();
builder.Services.AddScoped<IChangeRequestRepository, ChangeRequestRepository>();


// ============================================
// REGISTER BUSINESS LAYER SERVICES
// ============================================

// Authentication and user management services
builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IStudentService, StudentService>();
builder.Services.AddScoped<IStudyBlockService, StudyBlockService>();
builder.Services.AddScoped<IStudentGroupService, StudentGroupService>();
builder.Services.AddScoped<IAssignmentService,AssignmentService>();
builder.Services.AddScoped<IChangeRequestService, ChangeRequestService>();
builder.Services.AddScoped<ISwapService, SwapService>();
builder.Services.AddScoped<IDistributionService, DistributionService>();
builder.Services.AddScoped<ITimetableCheckService, TimetableCheckService>();
builder.Services.AddScoped<GroupSwitch.Business.Requests.Interfaces.ISolutionSearchService, GroupSwitch.Business.Requests.Services.SolutionSearchService>();
builder.Services.AddScoped<GroupSwitch.Business.Categories.Interfaces.IVirtualCategoryService, GroupSwitch.Business.Categories.Services.VirtualCategoryService>();
builder.Services.AddScoped<IFileManagerService, FileManagerService>();

// Scraping services for Hyperplanning data import
builder.Services.Configure<HyperplanningSettings>(builder.Configuration.GetSection(HyperplanningSettings.SectionName));
builder.Services.AddScoped<IScheduleRepository, ScheduleRepository>();
builder.Services.AddScoped<IImportRunRepository, ImportRunRepository>();
builder.Services.AddScoped<IHyperplanningScraper, PlaywrightHyperplanningScraper>();
builder.Services.AddScoped<IImportLogService, ImportLogService>();
builder.Services.AddScoped<IHyperplanningImportService, HyperplanningImportService>();
builder.Services.AddScoped<IScheduleQueryService, ScheduleQueryService>();

// AI analysis of change-request reasons (administrators only): provider chosen by Ai:Mode, see Extensions/AiServiceCollectionExtensions.cs
builder.Services.AddRequestAnalysis(builder.Configuration);

// ============================================
// REGISTER SINGLETON SERVICES
// ============================================

// JWT token generation and validation settings
builder.Services.AddSingleton(jwtSettings);
builder.Services.AddSingleton<JwtTokenGenerator>();

// Hyperplanning configuration - calculate first Monday of academic year
builder.Services.AddSingleton(provider =>
	new SessionTimeCalculator(provider.GetRequiredService<IOptions<HyperplanningSettings>>().Value.FirstMonday));

// Scraping dependencies - parsing and processing utilities
builder.Services.AddSingleton<ISessionBuilder, SessionBuilder>();
builder.Services.AddSingleton<IGroupListParser, GroupListParser>();
builder.Services.AddSingleton<IWeekScheduleParser, WeekScheduleParser>();
builder.Services.AddSingleton<IWeekAssessmentService, WeekAssessmentService>();
builder.Services.AddSingleton<IImportQueueService, ImportQueueService>();
builder.Services.AddSingleton<IValidateOptions<HyperplanningSettings>, HyperplanningSettingsValidator>();

// API data transfer object mappers
builder.Services.AddSingleton<IImportDtoMapper, ImportDtoMapper>();
builder.Services.AddSingleton<ScheduleDtoMapper>();
builder.Services.AddSingleton<StudentMapper>();
builder.Services.AddSingleton<StudyBlockMapper>();
builder.Services.AddSingleton<StudentGroupMapper>();
builder.Services.AddSingleton<AssignmentMapper>();


builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<StudentPdfWriter>();


// ============================================
// REGISTER BACKGROUND SERVICES (Hosted Services)
// ============================================

builder.Services.AddHostedService<HyperplanningImportWorker>();
builder.Services.AddSignalR();

// ============================================
// CONFIGURE CONTROLLERS AND API DOCUMENTATION
// ============================================

// Add controllers with JSON serialization options for enum handling
builder.Services.AddControllers(options => options.Filters.Add<GroupSwitch.Api.Hubs.DataChangeBroadcastFilter>())
		.AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Add Swagger/OpenAPI documentation support
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Configure Bearer JWT security definition for Swagger UI
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Name = "Authorization",
        Description = "Bearer Authentication with JWT Token",
        Type = SecuritySchemeType.Http
    });

    // Add security requirement for all API endpoints
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Id = "Bearer",
                    Type = ReferenceType.SecurityScheme
                }
            },
            new List<string>()
        }
    });
});

// ============================================
// CONFIGURE AUTHENTICATION AND AUTHORIZATION
// ============================================

// Configure JWT Bearer authentication scheme
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    // Set token validation parameters
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings.Issuer,
        ValidAudience = jwtSettings.Audience,
        IssuerSigningKey = jwtSettings.CreateSigningKey(),
        ClockSkew = TimeSpan.Zero
    };

	options.Events = new JwtBearerEvents
	{
		// Browsers cannot set the Authorization header on a WebSocket: SignalR sends the token in the query string.
		OnMessageReceived = context =>
		{
			string? accessToken = context.Request.Query["access_token"];
			if (!string.IsNullOrEmpty(accessToken) && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
			{
				context.Token = accessToken;
			}

			return Task.CompletedTask;
		}
	};
});

// Configure authorization policies for role-based access control
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    options.AddPolicy(Policies.AdminOnly, policy => policy.RequireRole(Roles.Admin));
    options.AddPolicy(Policies.StudentOnly, policy => policy.RequireRole(Roles.Student));
    options.AddPolicy(Policies.AdminOrStudent, policy => policy.RequireRole(Roles.Admin, Roles.Student));
});

// ============================================
// CONFIGURE RATE LIMITING
// ============================================

// Configure rate limiting for login endpoint to prevent brute force attacks
builder.Services.AddRateLimiter(options =>
{
	options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

	options.AddPolicy(Policies.Login, httpContext =>
		RateLimitPartition.GetFixedWindowLimiter(httpContext.Connection.RemoteIpAddress?.ToString() ?? UnknownClientAddress,
			_ => new FixedWindowRateLimiterOptions
			{
				PermitLimit = LoginPermitLimit,
				Window = loginWindow,
				QueueLimit = NoQueue
			}));
});

// ============================================
// CONFIGURE EXCEPTION HANDLING
// ============================================

// Register custom exception handler for business exceptions
builder.Services.AddExceptionHandler<BusinessExceptionHandler>();
builder.Services.AddProblemDetails();

// ============================================
// CONFIGURE CORS (Cross-Origin Resource Sharing)
// ============================================

// Configure CORS policy for frontend communication
builder.Services.AddCors(options =>
{
	options.AddPolicy(CorsSettings.FrontendPolicyName, policy => policy.WithOrigins(allowedOrigins)
		.WithMethods(HttpMethods.Get, HttpMethods.Post, HttpMethods.Put, HttpMethods.Delete)
		.WithHeaders(HeaderNames.ContentType, HeaderNames.Authorization, "x-signalr-user-agent", "X-Requested-With")
		.AllowCredentials());
});

// ============================================
// BUILD APPLICATION AND CONFIGURE MIDDLEWARE
// ============================================

var app = builder.Build();

// ============================================
// SEED ADMIN USER IF CONFIGURED
// ============================================

// Initialize admin user if configuration is provided
var adminSeedSettings = builder.Configuration.GetSection(AdminSeedSettings.SectionName).Get<AdminSeedSettings>();

if (adminSeedSettings is not null)
{
    adminSeedSettings.Validate();
    await AdminSeeder.SeedAsync(app.Services, adminSeedSettings, CancellationToken.None);
}

// ============================================
// CONFIGURE HTTP REQUEST PIPELINE
// ============================================

// Add Swagger UI in development environment
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Add basic security headers to every response
app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Append("X-Frame-Options", "DENY");
    await next();
});

// Add middleware components in proper order
app.UseHttpsRedirection();
app.UseCors(CorsSettings.FrontendPolicyName);
app.UseExceptionHandler();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Map controller routes
app.MapControllers();

app.MapHub<NotificationsHub>("/hubs/notifications");

// Start the application
app.Run();

public partial class Program
{
}

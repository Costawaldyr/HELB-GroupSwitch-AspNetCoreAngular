using GroupSwitch.Api.ErrorHandling;
using GroupSwitch.Api.Mapping;
using GroupSwitch.Api.Security;
using GroupSwitch.Api.Workers;
using GroupSwitch.Business.Auth.Interfaces;
using GroupSwitch.Business.Auth.Services;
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

// ============================================
// REGISTER BUSINESS LAYER SERVICES
// ============================================

// Authentication and user management services
builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IStudentService, StudentService>();
builder.Services.AddScoped<IStudyBlockService, StudyBlockService>();
builder.Services.AddScoped<IStudentGroupService, StudentGroupService>();

// Scraping services for Hyperplanning data import
builder.Services.Configure<HyperplanningSettings>(builder.Configuration.GetSection(HyperplanningSettings.SectionName));
builder.Services.AddScoped<IScheduleRepository, ScheduleRepository>();
builder.Services.AddScoped<IImportRunRepository, ImportRunRepository>();
builder.Services.AddScoped<IHyperplanningScraper, PlaywrightHyperplanningScraper>();
builder.Services.AddScoped<IImportLogService, ImportLogService>();
builder.Services.AddScoped<IHyperplanningImportService, HyperplanningImportService>();
builder.Services.AddScoped<IScheduleQueryService, ScheduleQueryService>();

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

// ============================================
// REGISTER BACKGROUND SERVICES (Hosted Services)
// ============================================

builder.Services.AddHostedService<HyperplanningImportWorker>();

// ============================================
// CONFIGURE CONTROLLERS AND API DOCUMENTATION
// ============================================

// Add controllers with JSON serialization options for enum handling
builder.Services.AddControllers()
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
	options.AddPolicy(CorsSettings.FrontendPolicyName, policy =>
		policy.WithOrigins(allowedOrigins)
			.WithMethods(HttpMethods.Get, HttpMethods.Post, HttpMethods.Put, HttpMethods.Delete)
			.WithHeaders(HeaderNames.ContentType, HeaderNames.Authorization));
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

// Add middleware components in proper order
app.UseHttpsRedirection();
app.UseCors(CorsSettings.FrontendPolicyName);
app.UseExceptionHandler();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Map controller routes
app.MapControllers();

// Start the application
app.Run();

public partial class Program
{
}

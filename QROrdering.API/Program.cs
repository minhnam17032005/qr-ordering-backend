
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using Hangfire;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using QROrdering.API.Hubs;
using QROrdering.API.Middleware;
using QROrdering.Application.Authentication;
using QROrdering.Application.Authentication.Interfaces;
using QROrdering.Application.Authorization;
using QROrdering.Application.Authorization.Interfaces;
using QROrdering.Application.Common.Configurations;
using QROrdering.Application.Common.Interfaces;
using QROrdering.Application.History.OrderArchiving.Interfaces;
using QROrdering.Application.History.OrderHistories;
using QROrdering.Application.History.OrderHistories.Interfaces;
using QROrdering.Application.Membership;
using QROrdering.Application.Membership.Interfaces;
using QROrdering.Application.Ordering.CustomerSessions;
using QROrdering.Application.Ordering.CustomerSessions.Interfaces;
using QROrdering.Application.Ordering.Orders;
using QROrdering.Application.Ordering.Orders.Interfaces;
using QROrdering.Application.Ordering.Payments;
using QROrdering.Application.Ordering.Payments.Interfaces;
using QROrdering.Application.Platform.Authentication;
using QROrdering.Application.Platform.Authentication.Interfaces;
using QROrdering.Application.Platform.Registrations;
using QROrdering.Application.Platform.Registrations.Interfaces;
using QROrdering.Application.Platform.Restaurants;
using QROrdering.Application.Platform.Restaurants.Interfaces;
using QROrdering.Application.Platform.Users;
using QROrdering.Application.Platform.Users.Interfaces;
using QROrdering.Application.RestaurantManagement.Categories;
using QROrdering.Application.RestaurantManagement.Categories.Interfaces;
using QROrdering.Application.RestaurantManagement.Products;
using QROrdering.Application.RestaurantManagement.Products.Interfaces;
using QROrdering.Application.RestaurantManagement.Restaurants;
using QROrdering.Application.RestaurantManagement.Restaurants.Interfaces;
using QROrdering.Application.RestaurantManagement.Statistics;
using QROrdering.Application.RestaurantManagement.Statistics.Interfaces;
using QROrdering.Application.RestaurantManagement.Tables;
using QROrdering.Application.RestaurantManagement.Tables.Interfaces;
using QROrdering.Domain.Entities.Authorization.Default;
using QROrdering.Domain.Entities.Identity;
using QROrdering.Domain.Entities.Platform;
using QROrdering.Infrastructure.Authentication;
using QROrdering.Infrastructure.Authorization;
using QROrdering.Infrastructure.BackgroundJobs;
using QROrdering.Infrastructure.Configurations;
using QROrdering.Infrastructure.Email;
using QROrdering.Infrastructure.History.OrderArchiving;
using QROrdering.Infrastructure.History.OrderHistories;
using QROrdering.Infrastructure.Membership;
using QROrdering.Infrastructure.Notification;
using QROrdering.Infrastructure.Ordering.CustomerSessions;
using QROrdering.Infrastructure.Ordering.Orders;
using QROrdering.Infrastructure.Ordering.Payments;
using QROrdering.Infrastructure.Persistence;
using QROrdering.Infrastructure.Platform.Authentication;
using QROrdering.Infrastructure.Platform.Registrations;
using QROrdering.Infrastructure.Platform.Restaurants;
using QROrdering.Infrastructure.Platform.Users;
using QROrdering.Infrastructure.Redis;
using QROrdering.Infrastructure.RestaurantManagement.Categories;
using QROrdering.Infrastructure.RestaurantManagement.Products;
using QROrdering.Infrastructure.RestaurantManagement.Restaurants;
using QROrdering.Infrastructure.RestaurantManagement.Statistics;
using QROrdering.Infrastructure.RestaurantManagement.Tables;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// =========================
// Configuration
// =========================

builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection("Jwt"));

builder.Services.Configure<CacheSettings>(
    builder.Configuration.GetSection("CacheSettings"));

builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("EmailSettings"));

builder.Services.Configure<OtpSettings>(
    builder.Configuration.GetSection("OtpSettings"));

builder.Services.Configure<AppSettings>(
    builder.Configuration.GetSection("AppSettings"));

var jwtSettings = builder.Configuration
    .GetSection("Jwt")
    .Get<JwtSettings>()
    ?? throw new InvalidOperationException(
        "Jwt configuration is missing.");

builder.Services.Configure<OrderHistoryArchiveSettings>(
    builder.Configuration.GetSection(
        OrderHistoryArchiveSettings.SectionName));

// =========================
// DbContext
// =========================

var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Database connection string is missing.");

builder.Services.AddDbContext<QROrderingDbContext>(options =>
    options.UseSqlServer(connectionString));

// =========================
// Redis
// =========================

builder.Services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect(
        builder.Configuration["Redis:ConnectionString"]
        ?? throw new InvalidOperationException(
            "Redis configuration is missing.")));

builder.Services.AddMemoryCache();

// =========================
// Hangfire Configuration
// =========================

var archiveSettings = builder.Configuration
    .GetSection(OrderHistoryArchiveSettings.SectionName)
    .Get<OrderHistoryArchiveSettings>()
    ?? throw new InvalidOperationException(
        "OrderHistoryArchive configuration is missing.");

if (archiveSettings.RetentionDays <= 0)
{
    throw new InvalidOperationException(
        "OrderHistoryArchive RetentionDays must be greater than 0.");
}

if (archiveSettings.BatchSize <= 0)
{
    throw new InvalidOperationException(
        "OrderHistoryArchive BatchSize must be greater than 0.");
}

if (string.IsNullOrWhiteSpace(archiveSettings.CronExpression))
{
    throw new InvalidOperationException(
        "OrderHistoryArchive CronExpression is missing.");
}

if (string.IsNullOrWhiteSpace(archiveSettings.TimeZone))
{
    throw new InvalidOperationException(
        "OrderHistoryArchive TimeZone is missing.");
}

builder.Services.AddHangfire(configuration =>
{
    configuration
        .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
        .UseSimpleAssemblyNameTypeSerializer()
        .UseRecommendedSerializerSettings()
        .UseSqlServerStorage(connectionString);
});

if (archiveSettings.Enabled)
{
    builder.Services.AddHangfireServer();
}

// =========================
// Repository Registration
// =========================

builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUserSessionRepository, UserSessionRepository>();

builder.Services.AddScoped<IPlatformAdminRepository, PlatformAdminRepository>();
builder.Services.AddScoped<IPlatformAdminSessionRepository, PlatformAdminSessionRepository>();
builder.Services.AddScoped<IPlatformRestaurantRepository, PlatformRestaurantRepository>();
builder.Services.AddScoped<IPlatformUserRepository, PlatformUserRepository>();
builder.Services.AddScoped<IPlatformServiceRegistrationRepository, PlatformServiceRegistrationRepository>();

builder.Services.AddScoped<ICustomerSessionRepository, CustomerSessionRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();

builder.Services.AddScoped<IStatisticsRepository, StatisticsRepository>();
builder.Services.AddScoped<IRestaurantRepository, RestaurantRepository>();
builder.Services.AddScoped<IOrderHistoryRepository, OrderHistoryRepository>();
builder.Services.AddScoped<IOrderArchiveRepository, OrderArchiveRepository>();

// Authorization
builder.Services.AddScoped<IRoleRepository, RoleRepository>();
builder.Services.AddScoped<IRoleDefinitionRepository, RoleDefinitionRepository>();

// Membership
builder.Services.AddScoped<IRestaurantMemberRepository, RestaurantMemberRepository>();
builder.Services.AddScoped<IMemberRoleRepository, MemberRoleRepository>();

// Restaurant Management
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IRestaurantTableRepository, RestaurantTableRepository>();

// =========================
// Application Services
// =========================

builder.Services.AddScoped<IPasswordService, PasswordService>();
builder.Services.AddScoped<IHashService, HashService>();

builder.Services.AddSingleton<IRedisService, RedisService>();
builder.Services.AddScoped<ISessionCacheService, SessionCacheService>();

builder.Services.AddScoped<IPlatformAdminAuthService, PlatformAdminAuthService>();
builder.Services.AddScoped<IPlatformAdminSessionCacheService, PlatformAdminSessionCacheService>();

builder.Services.AddScoped<IPlatformRestaurantService, PlatformRestaurantService>();
builder.Services.AddScoped<IPlatformUserService, PlatformUserService>();
builder.Services.AddScoped<IPlatformServiceRegistrationService, PlatformServiceRegistrationService>();
builder.Services.AddScoped<IRestaurantRoleProvisioningService,RestaurantRoleProvisioningService>();

builder.Services.AddScoped<IRestaurantMembershipService, RestaurantMembershipService>();
builder.Services.AddScoped<IRestaurantRegistrationService,RestaurantRegistrationService>();

builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IProductService, ProductService>();

builder.Services.AddScoped<ICustomerSessionService, CustomerSessionService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();

builder.Services.AddScoped<IRestaurantTableService, RestaurantTableService>();
builder.Services.AddScoped<IStatisticsService, StatisticsService>();
builder.Services.AddScoped<IRestaurantService, RestaurantService>();
builder.Services.AddScoped<IOrderHistoryService, OrderHistoryService>();
builder.Services.AddScoped<IOrderArchiveService, OrderArchiveService>();

builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IOtpService, OtpService>();

builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IJwtBlacklistService, JwtBlacklistService>();

builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddScoped<JwtAuthEvents>();

// =========================
// Background Jobs
// =========================

//builder.Services.AddTransient<OrderHistoryArchiveJob>();

// =========================
// Notification
// =========================

builder.Services.AddScoped<INotificationRecipientRepository, NotificationRecipientRepository>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<INotificationSender, SignalRNotificationSender>();

// SignalR
builder.Services.AddSignalR();
builder.Services.AddSingleton<IUserIdProvider, CustomUserIdProvider>();

// =========================
// Current User / Request Info
// =========================

builder.Services.AddHttpContextAccessor();

builder.Services.AddScoped<ICurrentUserService,CurrentUserService>();

builder.Services.AddScoped<IRequestInfoService,RequestInfoService>();

// =========================
// JWT Authentication
// =========================

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,

                ValidIssuer = jwtSettings.Issuer,
                ValidAudience = jwtSettings.Audience,

                IssuerSigningKey =
                    new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(
                            jwtSettings.Key)),

                RoleClaimType = ClaimTypes.Role,
                NameClaimType = "username"
            };

        // Giữ nguyên custom claims:
        // userId, username, sid, user_type...
        options.MapInboundClaims = false;

        // JwtAuthEvents được resolve bởi DI
        options.EventsType = typeof(JwtAuthEvents);
    });

// =========================
// Authorization
// =========================

builder.Services.AddAuthorization();

// =========================
// Controllers
// =========================

builder.Services.AddControllers();

// =========================
// Swagger / OpenAPI
// =========================

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "QROrdering API",
        Version = "v1",
        Description = "QR Ordering SaaS API"
    });

    // JWT Access Token
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,

        Description =
            "JWT Access Token\n\n" +
            "Format: Bearer {your_access_token}\n\n" +
            "Refresh Token is saved by HttpOnly Cookie."
    });

    // Áp dụng JWT Security cho Swagger operations
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });

    // Tránh duplicate schema name
    c.CustomSchemaIds(type => type.FullName);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseHangfireDashboard("/hangfire");
}

/*using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider
        .GetRequiredService<QROrderingDbContext>();

    var passwordService = scope.ServiceProvider
        .GetRequiredService<IPasswordService>();

    // Seed PlatformAdmin
    if (!context.PlatformAdmins.Any(x => x.Username == "admin"))
    {
        var platformAdmin = new PlatformAdmin
        {
            Id = Guid.NewGuid(),
            FullName = "Platform Admin",
            Username = "admin",
            Email = "admin@qrordering.com",
            PasswordHash = passwordService.Hash("12345678"),
            PhoneNumber = "0343721920",
            AvatarUrl = null,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };

        context.PlatformAdmins.Add(platformAdmin);
    }

    // Seed User
    if (!context.Users.Any(x => x.Username == "nam"))
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = "nam",
            Username = "nam",
            Email = "namcoder2005@gmail.com",
            PasswordHash = passwordService.Hash("12345678"),
            PhoneNumber = "0343721920",
            AvatarUrl = null,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };

        context.Users.Add(user);
    }

    context.SaveChanges();
}*/

/*// =========================
// Seed Role Definitions
// =========================

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider
        .GetRequiredService<QROrderingDbContext>();

    var defaultRoles = new List<RoleDefinition>
    {
        new()
        {
            Id = Guid.NewGuid(),
            Code = "ADMIN",
            Name = "Admin",
            Description = "Administrator with full restaurant management permissions.",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        },
        new()
        {
            Id = Guid.NewGuid(),
            Code = "MANAGER",
            Name = "Manager",
            Description = "Manages restaurant operations and staff.",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        },
        new()
        {
            Id = Guid.NewGuid(),
            Code = "STAFF",
            Name = "Staff",
            Description = "Handles daily restaurant operations.",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        }
    };

    var existingCodes = await context.RoleDefinitions
        .Select(x => x.Code)
        .ToListAsync();

    var rolesToAdd = defaultRoles
        .Where(role => !existingCodes.Contains(role.Code))
        .ToList();

    if (rolesToAdd.Count > 0)
    {
        await context.RoleDefinitions.AddRangeAsync(rolesToAdd);
        await context.SaveChangesAsync();
    }
}*/

// =========================
// Hangfire - Recurring Jobs
// =========================
if (archiveSettings.Enabled)
{
    var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
        archiveSettings.TimeZone);

    RecurringJob.AddOrUpdate<OrderHistoryArchiveJob>(
        "order-history-archive",
        job => job.ExecuteAsync(),
        archiveSettings.CronExpression,
        new RecurringJobOptions
        {
            TimeZone = timeZone
        });

    app.Logger.LogInformation(
        "Order History Archive recurring job registered. Cron: {CronExpression}",
        archiveSettings.CronExpression);
}
else
{
    app.Logger.LogWarning(
        "Order History Archive is disabled. Recurring job was not registered.");
}

// =========================
// Global Exception Middleware
// =========================

app.UseMiddleware<GlobalExceptionMiddleware>();

// =========================
// Response Time Middleware
// =========================

app.UseMiddleware<ResponseTimeMiddleware>();

// =========================
// Swagger
// =========================

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI(c =>
    {
        // Giữ JWT khi refresh Swagger
        c.ConfigObject.PersistAuthorization = true;

        c.DocumentTitle = "QROrdering API Docs";
    });
}

// =========================
// HTTPS
// =========================

app.UseHttpsRedirection();

app.UseAuthentication();

app.UseMiddleware<SessionValidationMiddleware>();

app.UseAuthorization();

app.MapControllers();
/* //Nếu muốn API chỉ chấp nhận Enum dạng chuỗi, không chấp nhận giá trị số như 1, hãy dùng:
   builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter(
                namingPolicy: null,
                allowIntegerValues: false));
    });*/

app.MapHub<NotificationHub>("/hubs/notifications");

// =========================
// Run Application
// =========================

app.Run();

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Pm.Application.Auth;
using Pm.Application.Integrations;
using Pm.Application.Notifications;
using Pm.Infrastructure.Auth;
using Pm.Infrastructure.Integrations;
using Pm.Infrastructure.Notifications;
using Pm.Infrastructure.Persistence;
using Pm.Infrastructure.Storage;
using System.Text;

namespace Pm.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ArtifactStorageOptions>(configuration.GetSection(ArtifactStorageOptions.SectionName));
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<OidcOptions>(configuration.GetSection(OidcOptions.SectionName));
        services.Configure<LdapOptions>(configuration.GetSection(LdapOptions.SectionName));
        services.Configure<SmtpOptions>(configuration.GetSection(SmtpOptions.SectionName));

        var connectionString = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "ConnectionStrings:Default must be set via environment (.env / Compose / user-secrets).");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserAccessor, HttpCurrentUserAccessor>();
        services.AddScoped<IntegrationSettingsService>();
        services.AddScoped<IIntegrationSettingsService>(sp => sp.GetRequiredService<IntegrationSettingsService>());
        services.AddScoped<IRuntimeIntegrationOptions>(sp => sp.GetRequiredService<IntegrationSettingsService>());
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IOidcAuthService, OidcAuthService>();
        services.AddScoped<LdapCredentialValidator>();
        services.AddScoped<IPermissionResolver, PermissionResolver>();
        services.AddScoped<Pm.Application.Tasks.ITaskService, Pm.Infrastructure.Tasks.TaskService>();
        services.AddScoped<Pm.Application.Transfers.ITransferService, Pm.Infrastructure.Transfers.TransferService>();
        services.AddScoped<Pm.Application.Transfers.ITimelineService, Pm.Infrastructure.Transfers.TimelineService>();
        services.AddScoped<Pm.Application.Projects.IProjectService, Pm.Infrastructure.Projects.ProjectService>();
        services.AddScoped<Pm.Application.Comments.ICommentService, Pm.Infrastructure.Comments.CommentService>();
        services.AddScoped<Pm.Application.Comments.INotificationService, Pm.Infrastructure.Comments.NotificationService>();
        services.AddScoped<IUserNotifier, UserNotifier>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<Pm.Application.Reports.IReportService, Pm.Infrastructure.Reports.ReportService>();
        services.AddScoped<Pm.Application.Reports.IReportExportService, Pm.Infrastructure.Reports.ReportExportService>();
        services.AddScoped<Pm.Application.Reports.ISlaReportService, Pm.Infrastructure.Reports.SlaReportService>();
        services.AddScoped<Pm.Application.Reports.IResourceLoadService, Pm.Infrastructure.Reports.ResourceLoadService>();
        services.AddScoped<Pm.Application.Projects.IProjectTemplateService, Pm.Infrastructure.Projects.ProjectTemplateService>();
        services.AddScoped<Pm.Application.Search.ISearchService, Pm.Infrastructure.Search.SearchService>();
        services.AddScoped<Pm.Application.Webhooks.IWebhookAdminService, Pm.Infrastructure.Webhooks.WebhookAdminService>();
        services.AddSingleton<Pm.Application.Webhooks.IWebhookDispatcher, Pm.Infrastructure.Webhooks.WebhookDispatcher>();
        services.AddHttpClient("webhooks", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(10);
        });
        services.AddScoped<Pm.Application.Audit.IAuditService, Pm.Infrastructure.Audit.AuditService>();
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddScoped<Pm.Application.Artifacts.IArtifactService, Pm.Infrastructure.Artifacts.ArtifactService>();
        services.AddSingleton<Pm.Infrastructure.Jobs.ArtifactRetentionService>();
        services.AddHostedService(sp => sp.GetRequiredService<Pm.Infrastructure.Jobs.ArtifactRetentionService>());
        services.AddSingleton<IJwtTokenService, JwtTokenService>();

        var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
        if (string.IsNullOrWhiteSpace(jwt.Key))
            jwt.Key = Environment.GetEnvironmentVariable("Jwt__Key")
                      ?? Environment.GetEnvironmentVariable("JWT_SIGNING_KEY")
                      ?? string.Empty;
        if (string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32)
            throw new InvalidOperationException(
                "Jwt:Key / JWT_SIGNING_KEY must be configured via .env / Compose / user-secrets and contain at least 32 characters.");
        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                    ClockSkew = TimeSpan.FromMinutes(1)
                };
            });

        services.AddAuthorization();

        return services;
    }
}

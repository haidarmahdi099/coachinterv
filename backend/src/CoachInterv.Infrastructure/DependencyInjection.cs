
using CoachInterv.Application.Features.Identity.Common;
using CoachInterv.Application.Interfaces.CandidateProfile;
using CoachInterv.Application.Interfaces.Discovery;
using CoachInterv.Application.Interfaces.Evaluation;
using CoachInterv.Application.Interfaces.Identity;
using CoachInterv.Application.Interfaces.Interviews;
using CoachInterv.Application.Interfaces.Sessions;
using CoachInterv.Application.Interfaces.Voice;
using CoachInterv.Infrastructure.AgentCommunication;
using CoachInterv.Infrastructure.Authentication;
using CoachInterv.Infrastructure.CandidateProfile;
using CoachInterv.Infrastructure.Discovery;
using CoachInterv.Infrastructure.Email;
using CoachInterv.Infrastructure.Evaluation;
using CoachInterv.Infrastructure.Identity;
using CoachInterv.Infrastructure.Interviews;
using CoachInterv.Infrastructure.LiveKit;
using CoachInterv.Infrastructure.Persistence;
using CoachInterv.Infrastructure.Sessions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
namespace CoachInterv.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services,
                                                       IConfiguration configuration)
    {
        var host = GetRequiredConfiguration(configuration, "POSTGRES_HOST");
        var portValue = GetRequiredConfiguration(configuration, "POSTGRES_PORT");
        var database = GetRequiredConfiguration(configuration, "POSTGRES_DATABASE");
        var username = GetRequiredConfiguration(configuration, "POSTGRES_USER");
        var password = GetRequiredConfiguration(configuration, "POSTGRES_PASSWORD");

        if (!int.TryParse(portValue, out var port))
        {
            throw new InvalidOperationException("POSTGRES_PORT must be a valid number.");
        }

        var connectionStringBuilder =
            new NpgsqlConnectionStringBuilder
            {
                Host = host,
                Port = port,
                Database = database,
                Username = username,
                Password = password
            };

        services.AddDbContext<CoachIntervDbContext>(
            options => { options.UseNpgsql(connectionStringBuilder.ConnectionString); });
        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequiredLength = PasswordPolicy.MinimumLength;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredUniqueChars = 1;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<CoachIntervDbContext>();

        services.Configure<BrevoOptions>(options =>
        {
            options.ApiKey = GetRequiredConfiguration(configuration, "BREVO_API_KEY");

            options.SenderEmail = GetRequiredConfiguration(configuration, "BREVO_SENDER_EMAIL");

            options.SenderName = configuration["BREVO_SENDER_NAME"] ?? "CoachInterv";
        });

        services.AddHttpClient<IEmailService, BrevoEmailService>((serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<BrevoOptions>>().Value;

            client.BaseAddress = new Uri("https://api.brevo.com/v3/");

            client.DefaultRequestHeaders.Add("api-key", options.ApiKey);

            client.DefaultRequestHeaders.Add("accept", "application/json");
        });
        services.AddScoped<IEmailVerificationService, EmailVerificationService>();

        services.AddScoped<IRegistrationService, RegistrationService>();
        services.AddScoped<IEmailConfirmationService, EmailConfirmationService>();
        services.AddScoped<ITokenService, JwtTokenService>();

        var jwtSecret = GetRequiredConfiguration(configuration, "JWT_SECRET");

        var jwtIssuer = GetRequiredConfiguration(configuration, "JWT_ISSUER");

        var jwtAudience = GetRequiredConfiguration(configuration, "JWT_AUDIENCE");

        var jwtKey = Convert.FromBase64String(jwtSecret);

        if (jwtKey.Length < 32)
        {
            throw new InvalidOperationException("JWT secret must contain at least 32 bytes.");
        }

        services
            .AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;

                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtIssuer,

                    ValidateAudience = true,
                    ValidAudience = jwtAudience,

                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(jwtKey),

                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };

                options.MapInboundClaims = false;
            })
            .AddScheme<AuthenticationSchemeOptions, AgentApiKeyAuthenticationHandler>(
                AgentApiKeyAuthenticationHandler.SchemeName,
                _ => { })
             .AddScheme<
    AuthenticationSchemeOptions,
    VoiceWorkerApiKeyAuthenticationHandler>(
    VoiceWorkerApiKeyAuthenticationHandler.SchemeName,
    _ => { });

        services.AddAuthorization();
        services.AddScoped<ILoginService, LoginService>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        services.AddScoped<ILogoutService, LogoutService>();
        services.AddScoped<IForgotPasswordService, ForgotPasswordService>();
        services.AddScoped<IResetPasswordService, ResetPasswordService>();
        services.AddScoped<IResendVerificationCodeService, ResendVerificationCodeService>();
        services.AddScoped<IResendPasswordResetCodeService, ResendPasswordResetCodeService>();
        services.AddScoped<IGetCandidateProfileService, GetCandidateProfileService>();
        services.AddScoped<IUpdateCandidateProfileService, UpdateCandidateProfileService>();
        services.AddScoped<ICreateDiscoverySessionService, CreateDiscoverySessionService>();
        services.AddScoped<IGetDiscoverySessionService, GetDiscoverySessionService>();
        services.AddScoped<IStartDiscoverySessionService, StartDiscoverySessionService>();
        services.AddScoped<ICompleteDiscoverySessionService, CompleteDiscoverySessionService>();
        services.AddScoped<ICancelDiscoverySessionService, CancelDiscoverySessionService>();
        services.AddScoped<IGetDiscoveryHistoryService, GetDiscoveryHistoryService>();
        services.AddScoped<IAddDiscoveryMessageService, AddDiscoveryMessageService>();
        services.AddScoped<IGetDiscoveryMessagesService, GetDiscoveryMessagesService>();
        services
            .AddScoped<IAddAssistantDiscoveryMessageService, AddAssistantDiscoveryMessageService>();

        services.Configure<AgentOptions>(
            options => { options.ApiKey = configuration["AGENT_API_KEY"] ?? string.Empty; });

        services.Configure<DiscoveryAgentOptions>(options =>
        {
            options.BaseUrl = configuration["DISCOVERY_AGENT_BASE_URL"] ?? string.Empty;
        });
        services.Configure<VoiceWorkerOptions>(
    options =>
    {
        options.ApiKey =
            configuration["VOICE_WORKER_API_KEY"] ?? string.Empty;
    });

        services.AddHttpClient<IDiscoveryAgentClient, DiscoveryAgentClient>(
            (serviceProvider, httpClient) =>
            {
                var options =
                    serviceProvider.GetRequiredService<IOptions<DiscoveryAgentOptions>>().Value;

                httpClient.BaseAddress = new Uri(options.BaseUrl);
                httpClient.Timeout = TimeSpan.FromSeconds(120);
            });

        services.AddHttpClient<IInterviewPlanAgentClient, InterviewPlanAgentClient>(
    (serviceProvider, httpClient) =>
    {
        var options =
            serviceProvider.GetRequiredService<IOptions<DiscoveryAgentOptions>>().Value;

        httpClient.BaseAddress = new Uri(options.BaseUrl);
        httpClient.Timeout = TimeSpan.FromSeconds(120);
    });

        services.AddHttpClient<IInterviewAgentClient, InterviewAgentClient>(
        (serviceProvider, httpClient) =>
        {
            var options =
                serviceProvider.GetRequiredService<IOptions<DiscoveryAgentOptions>>().Value;

            httpClient.BaseAddress = new Uri(options.BaseUrl);
            httpClient.Timeout = TimeSpan.FromSeconds(120);
        });


        services.AddHttpClient<
    IInterviewEvaluationAgentClient,
    InterviewEvaluationAgentClient>(
    (serviceProvider, httpClient) =>
    {
        var options =
            serviceProvider
                .GetRequiredService<IOptions<DiscoveryAgentOptions>>()
                .Value;

        httpClient.BaseAddress = new Uri(options.BaseUrl);
        httpClient.Timeout = TimeSpan.FromSeconds(120);
    });

        services.AddScoped<ISendDiscoveryMessageService, SendDiscoveryMessageService>();

        services.AddScoped<IConfirmCandidateProfileService, ConfirmCandidateProfileService>();

        services.AddScoped<IGenerateInterviewPlanService, GenerateInterviewPlanService>();

        services.AddScoped<IGetInterviewPlanService, GetInterviewPlanService>();

        services.AddScoped<
            IGetInterviewPlanHistoryService,
            GetInterviewPlanHistoryService>();
        services.AddScoped<
    ICreateInterviewSessionService,
    CreateInterviewSessionService>();

        services.AddScoped<
            IStartInterviewSessionService,
            StartInterviewSessionService>();

        services.AddScoped<
IGetInterviewSessionService,
GetInterviewSessionService>();

        services.AddScoped<
            ICompleteInterviewSessionService,
            CompleteInterviewSessionService>();

        services.AddScoped<
            ICancelInterviewSessionService,
            CancelInterviewSessionService>();

        services.AddScoped<
            IGetInterviewMessagesService,
            GetInterviewMessagesService>();

        services.AddScoped<
            IAddInterviewMessageService,
            AddInterviewMessageService>();

        services.AddScoped<
            IAddAssistantInterviewMessageService,
            AddAssistantInterviewMessageService>();

        services.AddScoped<
            IGetInterviewSessionHistoryService,
            GetInterviewSessionHistoryService>();

        services.AddScoped<
    ISendInterviewMessageService,
    SendInterviewMessageService>();
        if (configuration.GetValue("ENABLE_BACKGROUND_SERVICES", true))
        {
            services.AddHostedService<
                InterviewSessionExpirationBackgroundService>();
            services.AddHostedService<
                DiscoverySessionExpirationBackgroundService>();
        }

        services.AddScoped<
    IGenerateInterviewEvaluationService,
    GenerateInterviewEvaluationService>();

        services.Configure<LiveKitOptions>(options =>
        {
            options.Url = GetRequiredConfiguration(configuration, "LIVEKIT_URL");

            options.ApiKey = GetRequiredConfiguration(configuration, "LIVEKIT_API_KEY");

            options.ApiSecret = GetRequiredConfiguration(configuration, "LIVEKIT_API_SECRET");
        });

        services.AddScoped<
    IStartVoiceInterviewSessionService,
    StartVoiceInterviewSessionService>();
        services.AddScoped<
        IGenerateVoiceTokenService,
        GenerateVoiceTokenService>();
        services.AddScoped<
    IPersistDiscoveryVoiceMessageService,
    PersistDiscoveryVoiceMessageService>();
        services.AddScoped<
        IPersistInterviewVoiceMessageService,
        PersistInterviewVoiceMessageService>();
        services.AddScoped<
            IGetInterviewVoiceContextService,
            GetInterviewVoiceContextService>();
        services.AddScoped<
            ICompleteInterviewVoiceSessionService,
            CompleteInterviewVoiceSessionService>();

        services.AddScoped<
    IStartVoiceDiscoverySessionService,
    StartVoiceDiscoverySessionService>();
        services.AddSingleton<
        ILiveKitTokenGenerator,
        LiveKitTokenGenerator>();

        services.AddScoped<
    IGenerateVoiceDiscoveryTokenService,
    GenerateVoiceDiscoveryTokenService>();
        services.AddScoped<
        IUpdateDiscoveryVoiceProgressService,
        UpdateDiscoveryVoiceProgressService>();








        return services;
    }

    private static string GetRequiredConfiguration(IConfiguration configuration, string key)
    {
        var value = configuration[key];

        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                $"Missing configuration value: {key}. Check your .env file.");
        }

        return value;
    }
}

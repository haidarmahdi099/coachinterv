
using DotNetEnv;
using System.Threading.RateLimiting;
using CoachInterv.Infrastructure;

var envFilePath = FindEnvFile();

if (envFilePath is not null)
{
    Env.Load(envFilePath);
}

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "CoachInterv API";
        document.Info.Description =
            "API for CoachInterv interview coaching and account workflows.";

        return Task.CompletedTask;
    });
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "application/json";

        await context.HttpContext.Response.WriteAsJsonAsync(
            new
            {
                message = "Too many requests. Please try again later."
            },
            cancellationToken);
    };

    options.GlobalLimiter =
    PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var path = context.Request.Path.Value;

        string? policyGroup = path switch
        {
            "/api/auth/resend-verification-code" => "verification",
            "/api/auth/forgot-password" => "password-reset",
            "/api/auth/resend-password-reset-code" => "password-reset",
            _ => null
        };

        if (policyGroup == null)
        {
            return RateLimitPartition.GetNoLimiter("unlimited");
        }

        var ip = context.Connection.RemoteIpAddress?.ToString()
                 ?? "unknown";

        var partitionKey = $"{ip}:{policyGroup}";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 3,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

static string? FindEnvFile()
{
    var startingPaths = new[]
    {
        Directory.GetCurrentDirectory(),
        AppContext.BaseDirectory
    };

    foreach (var startingPath in startingPaths)
    {
        var directory = new DirectoryInfo(startingPath);

        while (directory is not null)
        {
            var envPath = Path.Combine(directory.FullName, ".env");

            if (File.Exists(envPath))
            {
                return envPath;
            }

            directory = directory.Parent;
        }
    }

    return null;
}

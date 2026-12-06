using Harness.Application.Agents.Improver;
using Harness.Application.Delivery.AI;
using Harness.Application.Delivery.AI.Primary;
using Harness.Application.Delivery.AI.DeveloperProxy;
using Harness.Application.Workspace.PickFolder;
using Harness.Application.Delivery;
using Harness.Application.Workspace;
using Harness.Application.Workspace.DiscoverRepositories;
using Harness.Infrastructure.Workspace;
using Harness.Application.Runtime;
using Harness.Application.Runtime.CheckRuntime;
using Harness.Infrastructure.Ai;
using FluentValidation;
using Harness.Application;
using Harness.Application.Projects.ListProjects;
using Harness.Infrastructure.Persistence;
using Harness.Web;
using Mediator;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
builder.Services.AddScoped<ExecutionService>();
builder.Services.AddScoped<PrimaryAgent>();
builder.Services.AddScoped<PlanRevision>();
builder.Services.AddScoped<ProxyAgent>();
builder.Services.AddScoped<RequestRunner>();
builder.Services.AddHostedService<RequestWorker>();
builder.Services.AddScoped<ImproverService>();
builder.Services.AddSingleton<ImproverActivity>();
builder.Services.AddHostedService<AgentWorker>();
builder.Services.AddSingleton<IAgentToolPreferences, LocalAgentToolPreferences>();
builder.Services.AddSingleton<IAgentTools, CopilotAgentTools>();
builder.Services.AddSingleton<ICloudTasks, CloudTasks>();
builder.Services.AddSingleton<ToolApprovals>();
builder.Services.AddSingleton<ActiveTurns>();
builder.Services.AddSingleton<IFolderPicker, FolderPicker>();
var clientRoot = builder.Configuration["Harness:ClientRoot"] ??
    Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "..", "..", "client"));
builder.Services.AddSingleton<Harness.Application.Delivery.BrowserAction.IBrowserHost>(_ => new BrowserHost(clientRoot));
builder.Services.AddSingleton<IScreenshotStore>(new ScreenshotStore(clientRoot));
builder.Services.AddOptions<DeliveryWorkerOptions>()
    .BindConfiguration(DeliveryWorkerOptions.Section)
    .Validate(x => x.TickSeconds is >= 1 and <= 60 && x.PollSeconds is >= 15 and <= 3600,
        "Set a worker tick between 1 and 60 seconds and a cloud poll interval between 15 and 3600 seconds.")
    .ValidateOnStart();
builder.Services.AddHostedService<DeliveryWorker>();
builder.Services.AddSingleton<ICopilotLogin, CopilotLogin>();
builder.Services.AddSingleton<IAgentSessions, AgentSessions>();
builder.Services.AddExceptionHandler<WorkspaceErrors>();
var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
var roots = builder.Configuration["Harness:Roots"]?.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
    ?? LocalWorkspace.RepositoryRoots(home);
builder.Services.AddSingleton<ILocalWorkspace>(new LocalWorkspace(roots));
builder.Services.AddSingleton<IRuntimeProbe, CopilotRuntimeProbe>();
builder.Services.AddExceptionHandler<ValidationErrors>();
builder.Services.AddValidatorsFromAssemblyContaining<ListProjectsValidator>();
builder.Services.AddMediator(o =>
{
    o.ServiceLifetime = ServiceLifetime.Scoped;
    o.PipelineBehaviors = [typeof(ValidationBehavior<,>)];
});
builder.Services.AddPersistence(builder.Configuration.GetConnectionString("Harness")
    ?? throw new InvalidOperationException("Set ConnectionStrings__Harness. See docs/README.md."));

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.Use(async (context, next) =>
{
    var site = context.Request.Headers["Sec-Fetch-Site"].ToString();
    if (context.Request.Path.StartsWithSegments("/api") && site is "cross-site" or "same-site")
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }
    await next();
});
app.UseDefaultFiles();
app.UseStaticFiles();
await app.Services.MigrateAsync();
app.MapGet("/health", () => Results.Ok());
app.MapProjects();
app.MapDelivery();
app.MapAgents();
app.MapPost("/api/folder", (PickFolderCommand message, IMediator mediator, CancellationToken ct) =>
    mediator.Send(message, ct));
app.MapGet("/api/repositories", async (string? folder, bool? github, IMediator mediator, CancellationToken ct) =>
    Results.Ok(await mediator.Send(new DiscoverRepositoriesQuery(folder, github == true), ct)));
app.MapPost("/api/runtime/{runtime}/check", async (string runtime, IMediator mediator, CancellationToken ct) =>
    await mediator.Send(new CheckRuntimeQuery(runtime), ct)
        ? Results.Ok(new { available = true })
        : Results.Problem(statusCode: 503, title: "Runtime unavailable or busy."));
app.Run();

public partial class Program;

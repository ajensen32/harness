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
await app.Services.MigrateAsync();
app.MapGet("/health", () => Results.Ok());
app.MapProjects();
app.MapPost("/api/runtime/{runtime}/check", async (string runtime, IMediator mediator, CancellationToken ct) =>
    await mediator.Send(new CheckRuntimeQuery(runtime), ct)
        ? Results.Ok(new { available = true })
        : Results.Problem(statusCode: 503, title: "Runtime unavailable or busy."));
app.Run();

public partial class Program;

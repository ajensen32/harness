using FluentValidation;
using Harness.Application;
using Harness.Application.Projects.ListProjects;
using Harness.Infrastructure.Persistence;
using Harness.Web;
using Mediator;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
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
app.Run();

public partial class Program;

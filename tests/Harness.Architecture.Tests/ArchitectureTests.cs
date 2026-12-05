using System.Xml.Linq;
using FluentValidation;
using Harness.Application.Projects;
using Mediator;

namespace Harness.Architecture.Tests;

public class ArchitectureTests
{
    private static readonly string Root = FindRoot();

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "Harness.slnx"))) return dir.FullName;
        throw new InvalidOperationException("Run architecture tests from a Harness checkout.");
    }

    [Fact]
    public void ReferencesPointInwardAndEachLayerHasTests()
    {
        Dictionary<string, string[]> allowed = new()
        {
            ["Domain"] = [],
            ["Application"] = ["Domain"],
            ["Infrastructure.Persistence"] = ["Application"],
            ["Infrastructure.Ai"] = ["Application"],
            ["Infrastructure.Workspace"] = ["Application"],
            ["Web"] = ["Application", "Infrastructure.Persistence", "Infrastructure.Ai", "Infrastructure.Workspace"]
        };
        var solution = XDocument.Load(Path.Combine(Root, "Harness.slnx")).Descendants("Project")
            .Select(e => (string)e.Attribute("Path")!).ToHashSet();
        var projects = Directory.GetFiles(Path.Combine(Root, "src"), "*.csproj", SearchOption.AllDirectories);
        Assert.Equal(allowed.Count, projects.Length);
        foreach (var path in projects)
        {
            var name = Path.GetFileNameWithoutExtension(path);
            var layer = name["Harness.".Length..];
            Assert.Contains($"src/{name}/{name}.csproj", solution);
            Assert.Contains($"tests/{name}.Tests/{name}.Tests.csproj", solution);
            var project = XDocument.Load(path);
            var references = project.Descendants("ProjectReference")
                .Select(x => Path.GetFileNameWithoutExtension(x.Attribute("Include")!.Value.Replace('\\', '/')));
            Assert.Equal(allowed[layer].Select(n => $"Harness.{n}").Order(), references.Order());
            var packages = project.Descendants("PackageReference").Select(x => x.Attribute("Include")!.Value);
            if (layer == "Domain") Assert.Empty(packages);
            if (layer != "Infrastructure.Ai") Assert.DoesNotContain("Microsoft.Copilot.SDK", packages);
            if (layer != "Infrastructure.Persistence")
                Assert.DoesNotContain(packages, p => p.StartsWith("Npgsql") ||
                    p.StartsWith("Microsoft.EntityFrameworkCore") && !(layer == "Web" && p == "Microsoft.EntityFrameworkCore.Design"));
        }
    }

    [Fact]
    public void EveryOperationHasOneHandlerAndValidatorInItsArea()
    {
        var types = typeof(IProjectStore).Assembly.GetTypes();
        var messages = types.Where(t => t.IsClass && !t.IsAbstract && typeof(IMessage).IsAssignableFrom(t)).ToList();
        Assert.NotEmpty(messages);
        foreach (var message in messages)
        {
            var parts = message.Namespace!.Split('.');
            Assert.Equal(4, parts.Length);
            var operation = parts[3];
            var folder = Path.Combine(Root, "src", "Harness.Application", parts[2], operation);
            var suffix = message.Name.EndsWith("Command") ? "Command" : "Query";
            Assert.Equal(operation + suffix, message.Name);
            var handler = Assert.Single(types, t => t.GetInterfaces().Any(i =>
                i.IsGenericType && (i.GetGenericTypeDefinition() == typeof(ICommandHandler<,>) ||
                i.GetGenericTypeDefinition() == typeof(IQueryHandler<,>)) && i.GenericTypeArguments[0] == message));
            var validator = Assert.Single(types, t => typeof(IValidator<>).MakeGenericType(message).IsAssignableFrom(t));
            Assert.Equal(message.Name + "Handler", handler.Name);
            Assert.Equal(operation + "Validator", validator.Name);
            foreach (var type in new[] { message, handler, validator })
            {
                Assert.Equal(message.Namespace, type.Namespace);
                Assert.True(File.Exists(Path.Combine(folder, type.Name + ".cs")), type.FullName);
            }
        }
    }
}

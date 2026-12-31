using System.Reflection;
using System.Xml.Linq;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnitV3;
using Shouldly;
using Xunit;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Bot.Core.Tests;

public class ArchitectureTests
{
    // The compiler drops unused references from the assembly, so the project file is the only
    // place where a forbidden reference is visible before someone starts using it.
    [Fact]
    public void Core_project_file_references_nothing()
    {
        var project = XDocument.Load(Path.Combine(FindRepositoryRoot(), "src", "Bot.Core", "Bot.Core.csproj"));

        var references = project.Descendants()
            .Where(e => e.Name.LocalName is "ProjectReference" or "PackageReference" or "FrameworkReference" or "Reference")
            .Select(e => (string?)e.Attribute("Include"));

        references.ShouldBeEmpty();
    }

    // HTTP and database types ship with .NET, so they need no reference: only their use can be checked.
    [Fact]
    public void Core_code_does_not_use_Discord_HTTP_or_a_database()
    {
        var core = new ArchLoader().LoadAssemblies(Assembly.Load("Bot.Core")).Build();

        Types().Should()
            .NotDependOnAnyTypesThat()
            .HaveFullNameMatching(@"^(Discord|System\.Net|System\.Data|Microsoft\.Data|Microsoft\.EntityFrameworkCore)\.")
            .WithoutRequiringPositiveResults()
            .Check(core);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Bot.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Bot.slnx not found above the test directory.");
    }
}

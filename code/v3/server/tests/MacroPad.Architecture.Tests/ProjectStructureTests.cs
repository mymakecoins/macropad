using System.Reflection;
using FluentAssertions;

namespace MacroPad.Architecture.Tests;

public sealed class ProjectStructureTests
{
    [Fact]
    public void Production_projects_are_present()
    {
        var names = new[]
        {
            Assembly.Load("MacroPad.Domain").GetName().Name,
            Assembly.Load("MacroPad.Application").GetName().Name,
            Assembly.Load("MacroPad.Infrastructure").GetName().Name,
            Assembly.Load("MacroPad.Api").GetName().Name
        };

        names.Should().BeEquivalentTo(
            "MacroPad.Domain", "MacroPad.Application",
            "MacroPad.Infrastructure", "MacroPad.Api");
    }
}

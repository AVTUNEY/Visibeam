namespace Visibeam.Architecture.Tests;

public sealed class DependencyRulesTests
{
    private static readonly IReadOnlyList<ProjectFile> _projects = ProjectFile.AllUnder(RepositoryLayout.Src);

    [Fact]
    public void EverySourceProject_IsListedInTheDependencyRules() =>
        Assert.Empty(_projects.Where(static project => !AllowedDependencies.IsKnown(project.Name)).Select(static project => project.Name));

    [Fact]
    public void ProjectReferences_FollowTheAllowedDirection()
    {
        var violations = _projects.SelectMany(static project => project.References
            .Where(reference => !AllowedDependencies.Allows(project.Name, reference))
            .Select(reference => $"{project.Name} -> {reference}"));

        Assert.Empty(violations);
    }

    [Fact]
    public void Libraries_DoNotDependOnAspNetCore()
    {
        var violations = _projects
            .Where(static project => AllowedDependencies.WithoutAspNetCore.Contains(project.Name) && project.UsesAspNetCore)
            .Select(static project => project.Name);

        Assert.Empty(violations);
    }
}

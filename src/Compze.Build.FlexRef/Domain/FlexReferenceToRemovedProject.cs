using System.Text.RegularExpressions;
using System.Xml.Linq;
using Compze.Build.FlexRef.SystemCE;

namespace Compze.Build.FlexRef.Domain;

/// <summary>
/// A flex reference in a .csproj whose project has left the repository, as when the project moves to a repository of its
/// own: its ProjectReference names a project file that does not exist, and the sync manages no flex reference with its
/// property. Left as it is, it would resolve to that ProjectReference in every solution, since Directory.Build.props no
/// longer sets the property that switched it to its PackageReference. The sync replaces it with that PackageReference,
/// whose version comes from the PackageReference itself or else from central package management.
/// </summary>
partial class FlexReferenceToRemovedProject
{
    readonly CSProj _consumer;
    readonly XElement _projectReferenceItemGroup;
    readonly XElement? _packageReferenceItemGroup;
    readonly XElement? _packageReference;

    public string PropertyName { get; }

    /// <summary>The ProjectReference's Include, as the .csproj gives it.</summary>
    public string RemovedProjectPath { get; }

    public string? PackageId => _packageReference?.Attribute("Include")?.Value;

    /// <summary>Why the sync cannot replace this flex reference with a PackageReference, or null when it can.</summary>
    public string? WhyItCannotBeReplaced { get; }

    FlexReferenceToRemovedProject(CSProj consumer, string propertyName, string removedProjectPath, XElement projectReferenceItemGroup, XElement? packageReferenceItemGroup)
    {
        _consumer = consumer;
        PropertyName = propertyName;
        RemovedProjectPath = removedProjectPath;
        _projectReferenceItemGroup = projectReferenceItemGroup;
        _packageReferenceItemGroup = packageReferenceItemGroup;
        _packageReference = packageReferenceItemGroup?.Elements().ToList() is [{ Name.LocalName: "PackageReference" } packageReference]
                                ? packageReference
                                : null;

        WhyItCannotBeReplaced = string.IsNullOrEmpty(PackageId)
                                    ? "it has no PackageReference to replace it with"
                                    : !NamesAVersion(_packageReference!) && !consumer.CentrallyManagedPackageIds.Contains(PackageId)
                                        ? $"its PackageReference to {PackageId} names no version, and central package management gives none"
                                        : null;
    }

    public string Description =>
        $"{_consumer.CsprojFile.FullName}: the flex reference on {PropertyName} has a ProjectReference to {RemovedProjectPath}, which does not exist"
        + (WhyItCannotBeReplaced == null ? "" : $", and {WhyItCannotBeReplaced}");

    /// <summary>
    /// Makes the flex reference's PackageReference unconditional, where it stands, and removes its ProjectReference and
    /// the comment that marked it as a flex reference.
    /// </summary>
    public void ReplaceWithItsPackageReference()
    {
        if(WhyItCannotBeReplaced != null)
            throw new InvalidOperationException($"{Description}.");

        if(_packageReferenceItemGroup!.PreviousNode is XComment comment && comment.Value == CSProj.FlexReferenceComment(PackageId!))
            comment.Remove();

        _packageReferenceItemGroup.Attribute("Condition")!.Remove();
        _projectReferenceItemGroup.Remove();
    }

    internal static List<FlexReferenceToRemovedProject> FindIn(XDocument document, CSProj consumer)
    {
        var managedPropertyNames = consumer.Workspace.FlexReferencedProjects
                                           .Select(flexReferencedProject => flexReferencedProject.PropertyName)
                                           .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var flexReferenceItemGroups = document.Root!.Elements("ItemGroup")
                                              .Select(itemGroup => (ItemGroup: itemGroup, Condition: FlexReferenceCondition().Match(itemGroup.Attribute("Condition")?.Value ?? "")))
                                              .Where(itemGroup => itemGroup.Condition.Success)
                                              .Select(itemGroup => (itemGroup.ItemGroup,
                                                                    PropertyName: itemGroup.Condition.Groups["property"].Value,
                                                                    UsesPackageReference: itemGroup.Condition.Groups["operator"].Value == "=="))
                                              .ToList();

        var result = new List<FlexReferenceToRemovedProject>();

        foreach(var (projectReferenceItemGroup, propertyName, _) in flexReferenceItemGroups.Where(itemGroup => !itemGroup.UsesPackageReference))
        {
            if(managedPropertyNames.Contains(propertyName))
                continue;

            if(projectReferenceItemGroup.Elements().ToList() is not [{ Name.LocalName: "ProjectReference" } projectReference])
                continue;

            var removedProjectPath = projectReference.Attribute("Include")?.Value;
            if(string.IsNullOrEmpty(removedProjectPath) || ProjectFileExists(consumer, removedProjectPath))
                continue;

            var packageReferenceItemGroup = flexReferenceItemGroups
                                           .Where(itemGroup => itemGroup.UsesPackageReference && itemGroup.PropertyName.EqualsIgnoreCase(propertyName))
                                           .Select(itemGroup => itemGroup.ItemGroup)
                                           .FirstOrDefault();

            result.Add(new FlexReferenceToRemovedProject(consumer, propertyName, removedProjectPath, projectReferenceItemGroup, packageReferenceItemGroup));
        }

        return result;
    }

    static bool ProjectFileExists(CSProj consumer, string projectPath) =>
        File.Exists(Path.GetFullPath(Path.Combine(consumer.CsprojFile.DirectoryName!, projectPath.Replace('\\', Path.DirectorySeparatorChar))));

    static bool NamesAVersion(XElement packageReference) =>
        new[] { "Version", "VersionOverride" }.Any(name => !string.IsNullOrEmpty(packageReference.Attribute(name)?.Value)
                                                         || !string.IsNullOrEmpty(packageReference.Element(name)?.Value));

    /// <summary>The Condition of either ItemGroup of a flex reference, as the sync writes it.</summary>
    [GeneratedRegex(@"^\s*'\$\((?<property>UsePackageReference_\w+)\)'\s*(?<operator>==|!=)\s*'true'\s*$")]
    private static partial Regex FlexReferenceCondition();
}

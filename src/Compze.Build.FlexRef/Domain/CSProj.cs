using System.Xml.Linq;
using Compze.Build.FlexRef.MicrosoftCE.BuildCE.EvaluationCE;
using Compze.Build.FlexRef.SystemCE;
using Microsoft.Build.Construction;
using Microsoft.Build.Evaluation;

namespace Compze.Build.FlexRef.Domain;

internal record ProjectReferenceEntry(string IncludePath, string ResolvedFileName);

internal record PackageReferenceEntry(string PackageName, string Version);

internal partial class CSProj
{
    public FileInfo CsprojFile { get; }
    public string? PackageId { get; }
    public bool IsPackable { get; }
    public List<ProjectReferenceEntry> ProjectReferences { get; }
    public List<PackageReferenceEntry> PackageReferences { get; }

    /// <summary>The package IDs whose version central package management gives this project: none when it doesn't use it.</summary>
    public IReadOnlySet<string> CentrallyManagedPackageIds { get; }

    /// <summary>
    /// The UsePackageReference_ properties that a file of this project's defines, under any condition: the .csproj or any
    /// file it imports. Those the sync rewrites in Directory.Build.props are left out: once it is done, that file defines
    /// only the properties of the flex references it manages.
    /// </summary>
    public IReadOnlySet<string> UsePackageReferencePropertiesDefinedOutsideTheSync { get; }

    private CSProj(FileInfo csprojFile, ProjectCollection projectCollection, FlexRefWorkspace workspace)
    {
        Workspace = workspace;
        CsprojFile = csprojFile;

        var msbuildProject = new Project(csprojFile.FullName, null, null, projectCollection);

        var explicitPackageId = msbuildProject.GetNonEmptyPropertyOrNull("PackageId");
        var isPackableValue = msbuildProject.GetNonEmptyPropertyOrNull("IsPackable");
        var isExplicitlyNotPackable = isPackableValue.EqualsIgnoreCase("false");
        var isExplicitlyPackable = isPackableValue.EqualsIgnoreCase("true");
        IsPackable = !isExplicitlyNotPackable && (explicitPackageId != null || isExplicitlyPackable);

        PackageId = explicitPackageId
                    ?? (IsPackable ? Path.GetFileNameWithoutExtension(csprojFile.Name) : null);

        ProjectReferences = msbuildProject.GetItems("ProjectReference")
            .Select(item => item.EvaluatedInclude)
            .Where(includePath => !string.IsNullOrEmpty(includePath))
            .Select(includePath => new ProjectReferenceEntry(includePath, Path.GetFileName(includePath)))
            .ToList();

        PackageReferences = msbuildProject.GetItems("PackageReference")
            .Select(item => (Name: item.EvaluatedInclude, Version: item.GetMetadataValue("Version")))
            .Where(pair => !string.IsNullOrEmpty(pair.Name))
            .Select(pair => new PackageReferenceEntry(pair.Name, pair.Version))
            .ToList();

        CentrallyManagedPackageIds = msbuildProject.GetPropertyValue("ManagePackageVersionsCentrally").EqualsIgnoreCase("true")
                                         ? msbuildProject.GetItems("PackageVersion")
                                                         .Select(item => item.EvaluatedInclude)
                                                         .ToHashSet(StringComparer.OrdinalIgnoreCase)
                                         : new HashSet<string>();

        UsePackageReferencePropertiesDefinedOutsideTheSync = msbuildProject.Imports
                                                                           .Select(import => import.ImportedProject)
                                                                           .Prepend(msbuildProject.Xml)
                                                                           .SelectMany(projectFile => projectFile.AllChildren.OfType<ProjectPropertyElement>())
                                                                           .Where(property => property.Name.StartsWith(DomainConstants.UsePackageReferencePropertyPrefix, StringComparison.Ordinal))
                                                                           .Where(property => !workspace.DirectoryBuildPropsFile.IsRewrittenBySync(property))
                                                                           .Select(property => property.Name)
                                                                           .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>The comment the sync writes before each flex reference.</summary>
    internal static string FlexReferenceComment(string packageId) => $" {packageId} — flex reference ";

    internal List<FlexReferenceToRemovedProject> LoadFlexReferencesToRemovedProjects() =>
        FlexReferenceToRemovedProject.FindIn(XDocument.Load(CsprojFile.FullName), this);

    internal static List<CSProj> ScanDirectory(FlexRefWorkspace workspace)
    {
        using var projectCollection = new ProjectCollection();
        return workspace
            .EnumerateScannableFiles(DomainConstants.CsprojSearchPattern)
            .Select(csprojFile => new CSProj(csprojFile, projectCollection, workspace))
            .ToList();
    }

    internal static List<FlexReferencedProject> ResolveFlexReferencedProjects(FlexRefWorkspace workspace)
    {
        return FlexReferenceResolver.Resolve(workspace);
    }

    internal FlexRefWorkspace Workspace { get; }

    public List<FlexReferencedProject> FlexReferencedProjects
    {
        get
        {
            var result = new List<FlexReferencedProject>();

            foreach (var flexReferencedProject in Workspace.FlexReferencedProjects)
            {
                if (CsprojFile.FullName.EqualsIgnoreCase(flexReferencedProject.CsprojFile.FullName))
                    continue;

                var hasMatchingProjectReference = ProjectReferences
                    .Any(reference =>
                        reference.ResolvedFileName.EqualsIgnoreCase(flexReferencedProject.CsprojFile.Name));

                var hasMatchingPackageReference = PackageReferences
                    .Any(reference => reference.PackageName.EqualsIgnoreCase(flexReferencedProject.PackageId));

                if (hasMatchingProjectReference || hasMatchingPackageReference)
                    result.Add(flexReferencedProject);
            }

            return result.OrderBy(flexReferencedProject => flexReferencedProject.PackageId,
                StringComparer.OrdinalIgnoreCase).ToList();
        }
    }
}
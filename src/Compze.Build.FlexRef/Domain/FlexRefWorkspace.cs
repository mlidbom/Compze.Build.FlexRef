using Compze.Build.FlexRef.Domain.Exceptions;
using Compze.Build.FlexRef.SystemCE.IOCE;

namespace Compze.Build.FlexRef.Domain;

class FlexRefWorkspace
{
   public DirectoryInfo RootDirectory { get; }
   internal IReadOnlyList<CSProj> AllProjects { get; private set; } = [];
   internal IReadOnlyList<FlexReferencedProject> FlexReferencedProjects { get; private set; } = [];

   /// <summary>The UsePackageReference_ properties of the <see cref="FlexReferencedProjects"/>: the flex references the sync manages.</summary>
   internal IReadOnlySet<string> FlexReferencePropertyNames { get; private set; } = new HashSet<string>();

   internal FlexRefConfigurationFile ConfigurationFile { get; }
   internal DirectoryBuildPropsFile DirectoryBuildPropsFile { get; }

   public FlexRefWorkspace(DirectoryInfo rootDirectory)
   {
      if(!rootDirectory.Exists)
         throw new RootDirectoryNotFoundException(rootDirectory);

      RootDirectory = rootDirectory;
      ConfigurationFile = new FlexRefConfigurationFile(this);
      DirectoryBuildPropsFile = new DirectoryBuildPropsFile(this);
   }

   /// <summary>
   /// Every file matching <paramref name="searchPattern"/> anywhere under <see cref="RootDirectory"/> that
   /// scanning should consider — build output and tooling folders skipped, NCrunch temp files skipped, and
   /// any directory the config lists via <see cref="FlexRefConfigurationFile.ExcludedDirectoryPaths"/> left
   /// out. Both the project scan and the solution scan share this one definition of what is in scope.
   /// </summary>
   internal IEnumerable<FileInfo> EnumerateScannableFiles(string searchPattern)
   {
      var excludedDirectories = ConfigurationFile.ExcludedDirectoryPaths
                                                 .Select(relativePath => new ExcludedDirectory(RootDirectory, relativePath))
                                                 .ToList();

      return RootDirectory
            .EnumerateFiles(searchPattern, SearchOption.AllDirectories)
            .Where(file => !DomainConstants.DirectoriesToSkip.Any(file.HasDirectoryInPath))
            .Where(file => !DomainConstants.FilenamePrefixesToSkip.Any(prefix => file.Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            .Where(file => !excludedDirectories.Any(excludedDirectory => excludedDirectory.Contains(file)));
   }

   void LoadConfiguration()
   {
      if(!ConfigurationFile.Exists())
         throw new ConfigurationNotFoundException(RootDirectory);

      ConfigurationFile.Load();
   }

   void ScanProjects() => AllProjects = CSProj.ScanDirectory(this);

   void ResolveFlexReferencedProjects()
   {
      FlexReferencedProjects = CSProj.ResolveFlexReferencedProjects(this);
      FlexReferencePropertyNames = FlexReferencedProjects.Select(flexReferencedProject => flexReferencedProject.PropertyName)
                                                         .ToHashSet(StringComparer.OrdinalIgnoreCase);
   }

   /// <summary>
   /// Before the sync writes anything: a flex reference whose project has left the repository is replaced with its
   /// PackageReference, which needs one, with a version. Without, the sync would leave it resolving to a project that no
   /// longer exists, so it refuses, naming each.
   /// </summary>
   void RefuseFlexReferencesToRemovedProjectsThatCannotBeReplaced()
   {
      var flexReferencesThatCannotBeReplaced = AllProjects
                                              .SelectMany(project => project.LoadFlexReferencesToRemovedProjects())
                                              .Where(flexReferenceToRemovedProject => flexReferenceToRemovedProject.WhyItCannotBeReplaced != null)
                                              .ToList();

      if(flexReferencesThatCannotBeReplaced.Count > 0)
         throw new FlexReferencesToRemovedProjectsCannotBeReplacedException(flexReferencesThatCannotBeReplaced);
   }

   public void Init()
   {
      ScanProjects();

      if(ConfigurationFile.Exists())
         throw new ConfigurationAlreadyExistsException(RootDirectory);

      ConfigurationFile.CreateDefault();
      FlexRefPropsFile.Write(this);
   }

   public void Sync()
   {
      LoadConfiguration();
      ScanProjects();
      ResolveFlexReferencedProjects();
      RefuseFlexReferencesToRemovedProjectsThatCannotBeReplaced();

      FlexRefPropsFile.Write(this);
      DirectoryBuildPropsFile.UpdateOrCreate();
      CSProj.UpdateAll(this);

      foreach(var solution in SlnxSolution.FindAndParseAllSolutions(this))
         solution.UpdateNCrunchFile();
   }
}

using Compze.Utilities.Testing.Must;
using Xunit;

namespace Compze.Build.FlexRef.Specifications.Scenarios.Sync.DeadPackageHalves;

/// <summary>
/// A package half that may still apply is not dead, though its project half is gone: the sync removes only one whose
/// property nothing defines.
/// </summary>
public abstract class When_sync_finds_a_package_half_without_its_project_half : ScenarioWorkspace
{
   readonly string _everyFileBeforeTheSync;
   readonly string _printed;

   When_sync_finds_a_package_half_without_its_project_half(string scenarioName) : base(scenarioName)
   {
      _everyFileBeforeTheSync = EveryFile();
      _printed = Sync();
   }

   /// <summary>
   /// The scenario lone-package-half-whose-property-another-file-defines: build/PinnedPackages.props, imported by
   /// Directory.Build.props, sets UsePackageReference_MyLib_Legacy, so MyApp's package half on it applies. MyApp also has a
   /// flex reference to MyLib, so the sync rewrites its flex references.
   /// </summary>
   public class whose_property_another_file_defines() : When_sync_finds_a_package_half_without_its_project_half("lone-package-half-whose-property-another-file-defines")
   {
      [Fact] public void it_changes_no_file() => EveryFile().Must().Be(_everyFileBeforeTheSync);
      [Fact] public void it_prints_no_removal() => _printed.Must().NotContain("Removed");
   }

   /// <summary>
   /// The scenario lone-package-half-whose-property-the-sync-manages: MyApp's package half is on UsePackageReference_MyLib,
   /// which the sync defines in Directory.Build.props, and MyApp has no other flex reference.
   /// </summary>
   public class whose_property_the_sync_manages_in_a_csproj_without_other_flex_references() : When_sync_finds_a_package_half_without_its_project_half("lone-package-half-whose-property-the-sync-manages")
   {
      [Fact] public void it_changes_no_file() => EveryFile().Must().Be(_everyFileBeforeTheSync);
      [Fact] public void it_prints_no_removal() => _printed.Must().NotContain("Removed");
   }
}

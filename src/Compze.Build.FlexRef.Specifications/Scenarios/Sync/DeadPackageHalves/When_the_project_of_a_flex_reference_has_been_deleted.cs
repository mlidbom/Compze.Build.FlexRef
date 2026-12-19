using Compze.Utilities.Testing.Must;
using Xunit;

namespace Compze.Build.FlexRef.Specifications.Scenarios.Sync.DeadPackageHalves;

/// <summary>
/// The scenario package-half-left-by-a-deleted-project: MyLib.Legacy has been deleted, and with it the project half of
/// each flex reference to it, but not the package half. MyApp keeps a flex reference to MyLib, MyTool none. Nothing defines
/// UsePackageReference_MyLib_Legacy once the sync has dropped it from Directory.Build.props, so the package halves never
/// apply.
/// </summary>
public abstract class When_the_project_of_a_flex_reference_has_been_deleted() : ScenarioWorkspace("package-half-left-by-a-deleted-project")
{
   const string MyApp = "src/MyApp/MyApp.csproj";
   const string MyTool = "src/MyTool/MyTool.csproj";
   const string TheRemoval = "    Removed the leftover PackageReference half of the flex reference on UsePackageReference_MyLib_Legacy: nothing defines that property any more";

   public class a_sync : When_the_project_of_a_flex_reference_has_been_deleted
   {
      readonly string _printed;
      public a_sync() => _printed = Sync();

      [Fact] public void removes_the_package_halves() => (TheFile(MyApp) + TheFile(MyTool)).Must().NotContain("UsePackageReference_MyLib_Legacy");
      [Fact] public void removes_their_comments() => (TheFile(MyApp) + TheFile(MyTool)).Must().NotContain("MyLib.Legacy — flex reference");
      [Fact] public void leaves_MyApp_as_the_scenario_expects() => TheFile(MyApp).Must().Be(TheExpectedFile(MyApp));
      [Fact] public void leaves_MyTool_as_the_scenario_expects() => TheFile(MyTool).Must().Be(TheExpectedFile(MyTool));
      [Fact] public void prints_the_removal_under_MyApp() => _printed.Must().Contain($"  Updated: {PathInTheWorkspace(MyApp)} (1 flex reference(s)){Environment.NewLine}{TheRemoval}{Environment.NewLine}");
      [Fact] public void prints_the_removal_under_MyTool() => _printed.Must().Contain($"  Updated: {PathInTheWorkspace(MyTool)} (0 flex reference(s)){Environment.NewLine}{TheRemoval}{Environment.NewLine}");
   }

   public class a_second_sync : When_the_project_of_a_flex_reference_has_been_deleted
   {
      readonly string _everyFileAfterTheFirstSync;
      readonly string _printedByTheSecondSync;

      public a_second_sync()
      {
         Sync();
         _everyFileAfterTheFirstSync = EveryFile();
         _printedByTheSecondSync = Sync();
      }

      [Fact] public void changes_no_file() => EveryFile().Must().Be(_everyFileAfterTheFirstSync);
      [Fact] public void prints_MyApp_unchanged() => _printedByTheSecondSync.Must().Contain($"  Unchanged: {PathInTheWorkspace(MyApp)}{Environment.NewLine}");
      [Fact] public void prints_no_removal() => _printedByTheSecondSync.Must().NotContain("Removed");
   }
}

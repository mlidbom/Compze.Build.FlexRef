using Compze.Utilities.Testing.Must;
using Xunit;

namespace Compze.Build.FlexRef.Specifications.Scenarios.Sync.DeadPackageHalves;

/// <summary>
/// The scenario package-half-left-by-a-renamed-project: MyLib.Legacy has been renamed MyLib.Modern, and the paths to it
/// rewritten, so the project half of MyApp's flex reference on UsePackageReference_MyLib_Legacy holds a ProjectReference to
/// MyLib.Modern. The sync takes that ProjectReference out, drops the emptied ItemGroup, and writes a flex reference to
/// MyLib.Modern: the package half on UsePackageReference_MyLib_Legacy is all that is left of the old one, and nothing
/// defines that property once the sync has dropped it from Directory.Build.props.
/// </summary>
public abstract class When_the_project_of_a_flex_reference_has_been_renamed() : ScenarioWorkspace("package-half-left-by-a-renamed-project")
{
   const string MyApp = "src/MyApp/MyApp.csproj";
   const string TheRemoval = "    Removed the leftover PackageReference half of the flex reference on UsePackageReference_MyLib_Legacy: nothing defines that property any more";

   public class a_sync : When_the_project_of_a_flex_reference_has_been_renamed
   {
      readonly string _printed;
      public a_sync() => _printed = Sync();

      [Fact] public void removes_the_package_half() => TheFile(MyApp).Must().NotContain("UsePackageReference_MyLib_Legacy");
      [Fact] public void removes_its_comment() => TheFile(MyApp).Must().NotContain("MyLib.Legacy — flex reference");
      [Fact] public void leaves_MyApp_as_the_scenario_expects() => TheFile(MyApp).Must().Be(TheExpectedFile(MyApp));
      [Fact] public void prints_the_removal_under_MyApp() => _printed.Must().Contain($"  Updated: {PathInTheWorkspace(MyApp)} (2 flex reference(s)){Environment.NewLine}{TheRemoval}{Environment.NewLine}");
   }

   public class a_second_sync : When_the_project_of_a_flex_reference_has_been_renamed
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

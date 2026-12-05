# FlexRef Specification Scenarios

## Init Scenarios

| # | Scenario | Status | Description |
|---|----------|--------|-------------|
| 1 | `single-packable-project-with-one-consumer` | **Done** | One packable library (MyLib), one non-packable app (MyApp) that references it, one .slnx. Verifies generated FlexRef.config.xml (with AutoDiscover + commented explicit list) and build/FlexRef.props. |
| 2 | `multiple-packable-projects` | **Done** | Two packable libraries (MyLib, MyUtils) where MyUtils references MyLib, plus a non-packable app. Verifies all packable projects appear in the generated config's comment block. |
| 3 | `no-packable-projects` | **Done** | Workspace with only non-packable projects. Verifies Init still succeeds, creates config with AutoDiscover and no commented packages, and writes FlexRef.props. |
| 4 | `already-initialized` | **Done** | Workspace where FlexRef.config.xml already exists. Verifies `workspace.Init()` throws `ConfigurationAlreadyExistsException`. |

## Sync Scenarios

| # | Scenario | Status | Description |
|---|----------|--------|-------------|
| 1 | `single-packable-project-with-one-consumer` | **Done** | One packable library, one consuming app, one .slnx, AutoDiscover config. Verifies: Directory.Build.props created with import + UsePackageReference property, MyApp.csproj updated with flex reference pair, build/FlexRef.props written, .v3.ncrunchsolution created (no absent packages since all projects are in the solution). |
| 2 | `multiple-solutions-with-absent-packages` | **Done** | Two .slnx files: Full.slnx containing all projects, AppOnly.slnx with only the app. Verifies AppOnly's NCrunch file gets `UsePackageReference_MyLib = true`, while Full's NCrunch file has empty Settings. |
| 3 | `autodiscover-with-exclusions` | **Done** | Config uses `<AutoDiscover>` with `<Exclude Name="MyLib" />`. Two packable libraries (MyLib, MyUtils). Verifies MyLib is NOT treated as a flex reference — MyApp.csproj keeps its plain ProjectReference to MyLib, gets flex ref only for MyUtils. |
| 4 | `explicit-package-list` | **Done** | Config uses explicit `<Package Name="MyUtils" />` instead of AutoDiscover. Despite MyLib also being packable, only MyUtils becomes a flex reference. |
| 5 | `existing-directory-build-props-with-custom-content` | **Done** | start-state has a Directory.Build.props with a pre-existing PropertyGroup (EnableSourceControlManagerQueries). Verifies Sync preserves the custom content while adding FlexRef import and UsePackageReference properties. |
| 6 | `sync-is-idempotent` | **Done** | start-state is an already-synced workspace (identical to expected-state). Running Sync again produces no changes. Verifies the tool is safe to re-run. |
| 7 | `existing-ncrunch-file-with-custom-settings` | **Done** | start-state has a .v3.ncrunchsolution with custom settings (AllowParallelTestExecution, EnableRDI, etc.) and the solution is missing MyLib. Verifies Sync preserves those settings while adding CustomBuildProperties for the absent package. |
| 8 | `multiple-packable-projects-with-transitive-references` | **Done** | Two packable libraries (MyLib, MyUtils) where MyUtils references MyLib, plus an app referencing MyUtils. Verifies each .csproj gets the correct flex reference pairs and Directory.Build.props has properties for all flex-referenced packages. |
| 9 | `not-initialized` | **Done** | Workspace with no FlexRef.config.xml. Verifies `workspace.Sync()` throws `ConfigurationNotFoundException`. |
| 10 | `line-endings` | **Done** | `When_sync_finds_files_that_differ_only_in_line_endings`: an already-synced workspace with every file converted to CRLF, and to LF. Verifies Sync leaves every file alone, bytes and timestamp, and still rewrites a build/FlexRef.props whose text really differs. |
| 11 | `flex-reference-to-removed-project` | **Done** | A synced workspace from which MyLib.Extensions has left: MyApp flex-references MyLib and MyLib.Extensions, MyTool only MyLib.Extensions, at a version of its own. Verifies Sync replaces each flex reference to MyLib.Extensions with its PackageReference, version kept, where it stood, and drops its property from Directory.Build.props and the NCrunch file. |
| 12 | `flex-reference-to-removed-project-with-central-package-management` | **Done** | As 11, with central package management giving MyLib.Extensions' version and the flex reference's PackageReference naming none. Verifies Sync replaces it with a PackageReference that names no version either. |
| 13 | `removed-project` | **Done** | `When_sync_finds_a_flex_reference_to_a_removed_project_that_it_cannot_replace`: a flex reference to a removed project without a PackageReference, and one whose PackageReference names no version that central package management doesn't give either. Verifies Sync throws, naming the .csproj, the flex reference's property, the missing project and why, and changes no file. |
| 14 | `excluded-package-whose-property-name-extends-another` | **Done** | An earlier sync wrote MyApp's flex references to MyLib and MyLib.Extensions; then the config excluded MyLib.Extensions. Its property, UsePackageReference_MyLib_Extensions, extends MyLib's. Verifies Sync leaves MyLib.Extensions' flex reference alone while it rewrites MyLib's: it removed both of MyLib.Extensions' ItemGroups, whose Conditions contain MyLib's property name, and MyApp lost the reference. |
| 15 | `final-newline` | **Done** | `When_sync_finds_files_with_and_without_a_final_newline`: an already-synced workspace with every file ending in a newline, and with none, each with CRLF and with LF. Verifies Sync leaves every file alone, bytes and timestamp, and that a .csproj it does change keeps its final newline. The expected states of the scenarios above keep the final newline their start states' .csproj files have. |

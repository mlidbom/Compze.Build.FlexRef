# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/).

## [Unreleased]

## [0.8.9] - 2026-12-19

### Fixed
- `flexref sync` removes what a deleted or renamed project leaves of a flex reference to it: the package half, the
  ItemGroup on `'$(UsePackageReference_<package>)' == 'true'`, when the ItemGroup on `!= 'true'` beside it is gone and
  nothing defines the property any more: neither sync, which manages no flex reference with it, nor any other file.
  Such a half never applies. Sync removes it with the comment that marks it, and prints
  `Removed the leftover PackageReference half of the flex reference on <property>: nothing defines that property any more`
  for it. It left such halves alone, and made one itself where a project was renamed: it took the renamed project's
  ProjectReference out of the old flex reference, and wrote a new flex reference beside the old one's package half.

## [0.8.8] - 2026-12-11

### Fixed
- `flexref sync` keeps the indentation of a file it changes: that of the line of the root element's first child, such as
  three spaces, two or a tab. It indented every file it wrote with two spaces, so where another tool writes the same
  `.csproj` with another indentation, as Compze's scripts write theirs with three, the two rewrote every line of the file
  back and forth. A file the sync creates is indented with two spaces, as before.

## [0.8.7] - 2026-12-11

### Fixed
- `flexref sync` keeps the line endings of a file it changes. It wrote the XML it generates with the newline of the
  platform it runs on, so on Windows a `.csproj` it changed came out with CRLF in a checkout of LF files, and a tool that
  then wrote part of the file with LF left it mixed.

## [0.8.6] - 2026-12-05

### Fixed
- `flexref sync` keeps a file's final newline, or its lack of one, as it finds it. It stripped the final newline of
  every `.csproj`, `Directory.Build.props` and `.v3.ncrunchsolution` file it wrote, and added one to a
  `build/FlexRef.props` that had none. Where another tool writes the same file with the other ending, such as a
  release script that rewrites a `.csproj` with a final newline, each sync rewrote the file only for that, and the two
  undid each other.

## [0.8.5] - 2026-12-05

### Fixed
- `flexref sync` leaves alone a flex reference it doesn't manage, such as one to a package excluded from AutoDiscover,
  when its property's name extends that of a flex reference it does manage, as `UsePackageReference_Acme_Core_Extensions`
  extends `UsePackageReference_Acme_Core`. It removed both of that flex reference's ItemGroups, whose Conditions
  contain the managed property's name, so the project lost the reference.

## [0.8.4] - 2026-12-05

### Fixed
- `flexref sync` replaces a flex reference whose project has left the repository, as when the project moves to a
  repository of its own, with the flex reference's PackageReference, made unconditional where the flex reference
  stood, and prints `Now a PackageReference to <package>: its project, <path>, no longer exists` for it. It kept the
  flex reference while dropping its `UsePackageReference_` property from `Directory.Build.props`, so the reference
  resolved to the deleted project in every solution. Such a flex reference is one whose ProjectReference names a
  project file that does not exist, and whose property no project in the repository defines any more. The
  PackageReference keeps its version, or, naming none, takes it from central package management.
- Where sync can't do that, because the flex reference has no PackageReference, or one that names no version that
  central package management gives either, it changes no file, names each such flex reference with its `.csproj`,
  its property and the missing project, and exits with 1.

## [0.8.3] - 2026-12-04

### Fixed
- The package's author is `Lidbom Solutions AB`, as on the other Compze packages. It was `MagnusLidbom`.

## [0.8.2] - 2026-12-01

### Fixed
- `flexref sync` leaves a file alone, its timestamp included, when the file already holds the text sync would
  write, ignoring line endings, and prints `Unchanged: <path>` for it. It rewrote every file it manages, and
  `build/FlexRef.props` with the LF line endings of the copy embedded in the tool: in a checkout with CRLF line
  endings, such as git makes with `core.autocrlf` on, `git status` then reported `build/FlexRef.props` modified
  after every sync while `git diff` showed nothing. The same holds for `Directory.Build.props`, the `.csproj` files
  and the `.v3.ncrunchsolution` files, which sync writes with the platform's line endings. A file whose text really
  differs is rewritten as before.

## [0.8.1] - 2026-11-17

### Fixed
- The tool starts on the newest .NET runtime installed (`RollForward=LatestMajor`, was `Major`). With `Major` it
  started on the .NET 10 runtime whenever one was installed, and in a repository whose `global.json` pins a newer
  SDK it failed with `No instances of MSBuild could be detected`, since MSBuildLocator only accepts an SDK whose
  runtime is not newer than the running process. Consumers no longer need to set `DOTNET_ROLL_FORWARD` around it.

## [0.8.0] - 2026-07-16

### Added
- `<ExcludeDirectory Path="..." />` config element. Directories listed this way are skipped by both the
  project and solution scans. This lets a repository point FlexRef away from a location that duplicates
  projects already present elsewhere in the tree — most commonly a directory junction or symbolic link that
  resolves back inside the repository (for example a docs website that junctions documented projects in for
  co-located docs). Without it, each such project is discovered twice: FlexRef injects a spurious
  `ProjectReference` into every consumer and rewrites the duplicated project's references relative to the
  second location. Genuine symbolic links and junctions in directories that are not excluded remain fully
  scannable.

## [0.7.0] - 2026-05-29

### Changed
- Migrated the CLI tool to .NET 10 (from .NET 8) and updated `Microsoft.Build` to 18.x. Running the
  tool now requires the **.NET 10 SDK** instead of the .NET 8 SDK. This fixes
  `InvalidOperationException: No instances of MSBuild could be detected` on machines that have the
  .NET 10 SDK but no .NET 8 SDK. `RollForward=Major` is enabled so the tool keeps working on machines
  that only have a newer-major SDK installed. The framework a project targets is unaffected — FlexRef
  still operates on solutions whose projects target any framework.

## [0.6.2] - 2026-03-05

### Fixed
- Documented NCrunch limitation

## [0.6.1] - 2026-03-01

### Fixed
- Added package icon
- Readme updates

## [0.6.0] - 2026-02-28

### Changed
- Fix intermittent problem caused by NCrunch temporary csproj files

## [0.5.0-alpha.1] - 2026-02-22

### Changed
- Refactored into a dotnet tool that makes everything automatic

## [0.2.0-alpha.3] - 2026-02-21

### Changed
- Renamed to Compze.Build.FlexRef

## [0.2.0-alpha.2] - 2026-02-21

### Added
- Updates to readme and internal structure updates.

## [0.2.0-alpha.1] - 2026-02-21

### Added
- Initial public release
- Solution-aware `.slnx` parsing — auto-detects which projects are in the current solution
- Conditional `PackageReference` / `ProjectReference` switching based on solution membership
- NCrunch compatibility via `CustomBuildProperties` flags
- CLI / CI override support via `/p:` properties or environment variables
- Example workspace with `Acme.Full.slnx` and `Acme.AppOnly.slnx` demonstrating both modes
- NuGet content package distributing the `.props` file
- GitHub Actions CI and publish workflows

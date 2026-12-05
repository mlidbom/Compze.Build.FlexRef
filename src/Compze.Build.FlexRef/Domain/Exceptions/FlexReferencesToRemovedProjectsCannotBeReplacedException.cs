namespace Compze.Build.FlexRef.Domain.Exceptions;

class FlexReferencesToRemovedProjectsCannotBeReplacedException(IReadOnlyList<FlexReferenceToRemovedProject> flexReferencesToRemovedProjects)
    : Exception(string.Join(Environment.NewLine,
                            flexReferencesToRemovedProjects.Select(flexReferenceToRemovedProject => $"{flexReferenceToRemovedProject.Description}.")))
{
    public IReadOnlyList<FlexReferenceToRemovedProject> FlexReferencesToRemovedProjects { get; } = flexReferencesToRemovedProjects;
}

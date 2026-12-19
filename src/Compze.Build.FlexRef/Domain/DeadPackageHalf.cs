using System.Xml.Linq;
using Compze.Build.FlexRef.SystemCE;

namespace Compze.Build.FlexRef.Domain;

/// <summary>
/// The package half of a flex reference left behind in a .csproj when the flex reference's project is deleted or renamed:
/// its project half is gone, the sync manages no flex reference with its property, and no file defines that property. It
/// never applies, so the sync removes it, with the comment that marks it as a flex reference. A flex reference the sync
/// doesn't manage but keeps, such as one to a package excluded from AutoDiscover, has both halves, and is no such thing.
/// </summary>
class DeadPackageHalf
{
    readonly XElement _itemGroup;

    public string PropertyName { get; }

    DeadPackageHalf(XElement itemGroup, string propertyName)
    {
        _itemGroup = itemGroup;
        PropertyName = propertyName;
    }

    public string RemovalReport => $"Removed the leftover PackageReference half of the flex reference on {PropertyName}: nothing defines that property any more";

    public void Remove()
    {
        if(_itemGroup.PreviousNode is XComment comment
        && _itemGroup.Elements("PackageReference").Any(packageReference => comment.Value == CSProj.FlexReferenceComment(packageReference.Attribute("Include")?.Value ?? "")))
            comment.Remove();

        _itemGroup.Remove();
    }

    internal static List<DeadPackageHalf> FindIn(XElement projectElement, CSProj consumer)
    {
        var flexReferenceItemGroups = FlexReferenceItemGroup.FindIn(projectElement);

        return flexReferenceItemGroups
              .Where(itemGroup => itemGroup.IsPackageHalf)
              .Where(itemGroup => !consumer.Workspace.FlexReferencePropertyNames.Contains(itemGroup.PropertyName))
              .Where(itemGroup => !consumer.UsePackageReferencePropertiesDefinedOutsideTheSync.Contains(itemGroup.PropertyName))
              .Where(itemGroup => !flexReferenceItemGroups.Any(projectHalf => !projectHalf.IsPackageHalf && projectHalf.PropertyName.EqualsIgnoreCase(itemGroup.PropertyName)))
              .Select(itemGroup => new DeadPackageHalf(itemGroup.ItemGroup, itemGroup.PropertyName))
              .ToList();
    }
}

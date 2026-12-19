using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Compze.Build.FlexRef.Domain;

/// <summary>
/// Either ItemGroup of a flex reference in a .csproj, told by its Condition, as the sync writes it: its package half,
/// on <c>'$(UsePackageReference_X)' == 'true'</c>, holds its PackageReference, and its project half, on
/// <c>!= 'true'</c>, its ProjectReference.
/// </summary>
partial record FlexReferenceItemGroup(XElement ItemGroup, string PropertyName, bool IsPackageHalf)
{
    internal static List<FlexReferenceItemGroup> FindIn(XElement projectElement) =>
        projectElement.Elements("ItemGroup")
                      .Select(itemGroup => (ItemGroup: itemGroup, Condition: FlexReferenceCondition().Match(itemGroup.Attribute("Condition")?.Value ?? "")))
                      .Where(itemGroup => itemGroup.Condition.Success)
                      .Select(itemGroup => new FlexReferenceItemGroup(itemGroup.ItemGroup,
                                                                      itemGroup.Condition.Groups["property"].Value,
                                                                      IsPackageHalf: itemGroup.Condition.Groups["operator"].Value == "=="))
                      .ToList();

    [GeneratedRegex(@"^\s*'\$\((?<property>UsePackageReference_\w+)\)'\s*(?<operator>==|!=)\s*'true'\s*$")]
    private static partial Regex FlexReferenceCondition();
}

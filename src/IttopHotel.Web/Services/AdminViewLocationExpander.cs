using Microsoft.AspNetCore.Mvc.Razor;

namespace IttopHotel.Web.Services;

public sealed class AdminViewLocationExpander : IViewLocationExpander
{
    public IEnumerable<string> ExpandViewLocations(ViewLocationExpanderContext context, IEnumerable<string> viewLocations)
    {
        string? controller = context.ControllerName;
        if (!string.IsNullOrEmpty(controller)
            && controller.StartsWith("Admin", StringComparison.Ordinal)
            && controller.Length > "Admin".Length)
        {
            string shortName = controller["Admin".Length..];
            yield return $"/Views/Admin/{shortName}/{{0}}.cshtml";
        }

        foreach (string location in viewLocations)
        {
            yield return location;
        }
    }

    public void PopulateValues(ViewLocationExpanderContext context)
    {
    }
}

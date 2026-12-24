using Microsoft.AspNetCore.Mvc.Rendering;

namespace Frontend.Shared.TagHelpers;

internal static class FieldIds
{
    public static string ErrorFor(string fullFieldName) =>
        $"{TagBuilder.CreateSanitizedId(fullFieldName, "_")}-error";
}

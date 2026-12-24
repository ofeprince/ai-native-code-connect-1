using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Frontend.Shared.TagHelpers;

/// <summary>
/// Completes the built-in input tag helper with what assistive technology needs:
/// whether the field is required, whether it is invalid, which message explains
/// the error and where the focus should go after a rejected submit.
/// </summary>
[HtmlTargetElement("input", Attributes = ForAttributeName)]
[HtmlTargetElement("textarea", Attributes = ForAttributeName)]
public sealed class AccessibleInputTagHelper : TagHelper
{
    private const string ForAttributeName = "asp-for";
    private static readonly object FocusClaimedKey = new();

    [HtmlAttributeName(ForAttributeName)]
    public ModelExpression For { get; set; } = default!;

    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext ViewContext { get; set; } = default!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        // A checkbox bound to a bool is always "required" by the model binder, not by the user.
        if (For.Metadata.ModelType == typeof(bool))
        {
            return;
        }

        if (For.Metadata.ValidatorMetadata.OfType<RequiredAttribute>().Any())
        {
            output.Attributes.SetAttribute("required", "required");
        }

        var name = ViewContext.ViewData.TemplateInfo.GetFullHtmlFieldName(For.Name);
        if (!ViewContext.ModelState.TryGetValue(name, out var entry) || entry.Errors.Count == 0)
        {
            return;
        }

        var describedBy = output.Attributes["aria-describedby"]?.Value?.ToString();
        var errorId = FieldIds.ErrorFor(name);

        output.Attributes.SetAttribute("aria-invalid", "true");
        output.Attributes.SetAttribute(
            "aria-describedby",
            string.IsNullOrEmpty(describedBy) ? errorId : $"{describedBy} {errorId}");

        if (ViewContext.HttpContext.Items.TryAdd(FocusClaimedKey, true))
        {
            output.Attributes.SetAttribute("autofocus", "autofocus");
        }
    }
}

using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Frontend.Shared.TagHelpers;

/// <summary>Gives each validation message the id its input points to.</summary>
[HtmlTargetElement("span", Attributes = ForAttributeName)]
public sealed class ValidationMessageIdTagHelper : TagHelper
{
    private const string ForAttributeName = "asp-validation-for";

    [HtmlAttributeName(ForAttributeName)]
    public ModelExpression For { get; set; } = default!;

    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext ViewContext { get; set; } = default!;

    public override void Process(TagHelperContext context, TagHelperOutput output) =>
        output.Attributes.SetAttribute(
            "id",
            FieldIds.ErrorFor(ViewContext.ViewData.TemplateInfo.GetFullHtmlFieldName(For.Name)));
}

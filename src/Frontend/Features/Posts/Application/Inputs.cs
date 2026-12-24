using System.ComponentModel.DataAnnotations;

namespace Frontend.Features.Posts.Application;

public sealed class PublishInput : IValidatableObject
{
    public const long MaxImageBytes = 5 * 1024 * 1024;
    private const int MaxTags = 5;
    private const int MaxTagLength = 30;

    [Required(ErrorMessage = "Informe o nome do projeto.")]
    [StringLength(100, ErrorMessage = "Use no máximo 100 caracteres.")]
    [Display(Name = "Nome do projeto")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a descrição.")]
    [StringLength(1000, ErrorMessage = "Use no máximo 1000 caracteres.")]
    [Display(Name = "Descrição")]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Tags")]
    public string? Tags { get; set; }

    [Display(Name = "Imagem do projeto")]
    public IFormFile? Image { get; set; }

    public IReadOnlyList<string> TagList() =>
        [.. (Tags ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var tags = TagList();
        if (tags.Count > MaxTags || tags.Any(tag => tag.Length > MaxTagLength))
        {
            yield return new ValidationResult(
                $"Informe até {MaxTags} tags com no máximo {MaxTagLength} caracteres cada.", [nameof(Tags)]);
        }

        if (Image is { Length: > MaxImageBytes })
        {
            yield return new ValidationResult("A imagem deve ter no máximo 5 MB.", [nameof(Image)]);
        }
    }
}

public sealed class CommentInput
{
    [Required(ErrorMessage = "Escreva o comentário.")]
    [StringLength(500, ErrorMessage = "Use no máximo 500 caracteres.")]
    [Display(Name = "Seu comentário")]
    public string Body { get; set; } = string.Empty;
}

using System.ComponentModel.DataAnnotations;
using Backend.Features.Posts.Application;
using Backend.Features.Posts.Domain;

namespace Backend.Features.Posts.Presentation;

/// <summary>Filtros da listagem de posts.</summary>
public sealed class ListPostsRequest
{
    /// <summary>Texto procurado no título, na descrição e nas tags.</summary>
    [StringLength(100)]
    public string? Search { get; init; }

    /// <summary>Tags que o post precisa ter, todas elas.</summary>
    [MaxLength(10)]
    public string[] Tags { get; init; } = [];

    /// <summary><c>recent</c> (padrão) ou <c>popular</c> (mais curtidos).</summary>
    public PostSort Sort { get; init; } = PostSort.Recent;

    /// <summary>Página, a partir de 1.</summary>
    [Range(1, 100_000)]
    public int Page { get; init; } = 1;

    /// <summary>Posts por página.</summary>
    [Range(1, 50)]
    public int PageSize { get; init; } = 10;
}

/// <summary>Dados de um novo post, em <c>multipart/form-data</c>.</summary>
public sealed class PublishPostRequest : IValidatableObject
{
    /// <summary>Nome do projeto.</summary>
    [Required]
    [StringLength(Post.MaxTitleLength)]
    public string Title { get; init; } = string.Empty;

    /// <summary>Descrição do projeto.</summary>
    [Required]
    [StringLength(Post.MaxDescriptionLength)]
    public string Description { get; init; } = string.Empty;

    /// <summary>Até 5 tags, com no máximo 30 caracteres cada.</summary>
    public string[] Tags { get; init; } = [];

    /// <summary>Imagem opcional em JPEG, PNG ou WebP, com até 5 MB.</summary>
    public IFormFile? Image { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var tags = Post.NormalizeTags(Tags.OfType<string>());
        if (tags.Count > Post.MaxTags || tags.Any(tag => tag.Length > Post.MaxTagLength))
        {
            yield return new ValidationResult(
                $"Informe até {Post.MaxTags} tags com no máximo {Post.MaxTagLength} caracteres.", [nameof(Tags)]);
        }
    }
}

/// <summary>Novo comentário.</summary>
public sealed class CreateCommentRequest
{
    /// <summary>Texto do comentário.</summary>
    /// <example>Muito bom!</example>
    [Required]
    [StringLength(Comment.MaxBodyLength)]
    public string Body { get; init; } = string.Empty;
}

/// <summary>Um post.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Title">Nome do projeto.</param>
/// <param name="Description">Descrição.</param>
/// <param name="Tags">Tags.</param>
/// <param name="AuthorName">Nome de quem publicou.</param>
/// <param name="CreatedAt">Data da publicação.</param>
/// <param name="Likes">Total de curtidas.</param>
/// <param name="Comments">Total de comentários.</param>
/// <param name="LikedByMe">Se o usuário do token curtiu; <c>false</c> sem token.</param>
/// <param name="ThumbnailVersion">Versão da imagem; nulo quando o post não tem imagem.</param>
public sealed record PostResponse(
    Guid Id,
    string Title,
    string Description,
    IReadOnlyList<string> Tags,
    string AuthorName,
    DateTimeOffset CreatedAt,
    int Likes,
    int Comments,
    bool LikedByMe,
    string? ThumbnailVersion)
{
    public static PostResponse From(PostSummary summary) => new(
        summary.Post.Id,
        summary.Post.Title,
        summary.Post.Description,
        summary.Post.Tags,
        summary.Post.AuthorName,
        summary.Post.CreatedAt,
        summary.Likes,
        summary.Comments,
        summary.LikedByMe,
        summary.ThumbnailVersion);
}

/// <summary>Uma página de posts.</summary>
/// <param name="Items">Posts da página.</param>
/// <param name="Total">Total de posts que atendem aos filtros.</param>
/// <param name="Page">Página atual.</param>
/// <param name="PageSize">Posts por página.</param>
public sealed record PostPageResponse(IReadOnlyList<PostResponse> Items, int Total, int Page, int PageSize);

/// <summary>Um comentário.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="AuthorName">Nome de quem comentou.</param>
/// <param name="Body">Texto.</param>
/// <param name="CreatedAt">Data do comentário.</param>
public sealed record CommentResponse(Guid Id, string AuthorName, string Body, DateTimeOffset CreatedAt)
{
    public static CommentResponse From(Comment comment) =>
        new(comment.Id, comment.AuthorName, comment.Body, comment.CreatedAt);
}

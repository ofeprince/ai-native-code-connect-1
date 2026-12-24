using Backend.Features.Posts.Application;
using Backend.Features.Posts.Domain;
using Dapper;
using Npgsql;

namespace Backend.Features.Posts.Infrastructure;

public sealed class PostgresPostRepository(PostsDatabase database) : IPostRepository
{
    private const string SelectSummary =
        """
        SELECT p.id AS Id, p.title AS Title, p.description AS Description, p.tags AS Tags,
               p.author_id AS AuthorId, p.author_name AS AuthorName, p.created_at AS CreatedAt,
               (SELECT count(*) FROM posts.likes l WHERE l.post_id = p.id)::int AS Likes,
               (SELECT count(*) FROM posts.comments c WHERE c.post_id = p.id)::int AS Comments,
               EXISTS (SELECT 1 FROM posts.likes l WHERE l.post_id = p.id AND l.user_id = @viewerId) AS LikedByMe,
               (SELECT t.hash FROM posts.thumbnails t WHERE t.post_id = p.id ORDER BY t.width DESC LIMIT 1)
                   AS ThumbnailVersion
        FROM posts.posts p
        """;

    private const string Filter =
        """
        WHERE (@search::text IS NULL
               OR p.title ILIKE @search
               OR p.description ILIKE @search
               OR EXISTS (SELECT 1 FROM unnest(p.tags) tag WHERE tag ILIKE @search))
          AND p.tag_keys @> @tagKeys
        """;

    public async Task<PostPage> SearchAsync(PostQuery query, Guid? viewerId, CancellationToken cancellationToken)
    {
        var order = query.Sort == PostSort.Popular ? "Likes DESC, CreatedAt DESC" : "CreatedAt DESC";
        var parameters = new
        {
            viewerId,
            search = query.Search is null ? null : $"%{Escape(query.Search)}%",
            tagKeys = TagKeys(query.Tags),
            limit = query.PageSize,
            offset = (long)(query.Page - 1) * query.PageSize,
        };

        await using var connection = await database.OpenAsync(cancellationToken);
        using var results = await connection.QueryMultipleAsync(new CommandDefinition(
            $"""
            SELECT count(*)::int FROM posts.posts p {Filter};
            {SelectSummary} {Filter} ORDER BY {order}, Id LIMIT @limit OFFSET @offset;
            """,
            parameters,
            cancellationToken: cancellationToken));
        var total = await results.ReadSingleAsync<int>();
        var rows = await results.ReadAsync<SummaryRow>();

        return new PostPage([.. rows.Select(row => row.ToSummary())], total);
    }

    public async Task<PostSummary?> FindAsync(Guid id, Guid? viewerId, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<SummaryRow>(new CommandDefinition(
            $"{SelectSummary} WHERE p.id = @id", new { id, viewerId }, cancellationToken: cancellationToken));

        return row?.ToSummary();
    }

    public async Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken);

        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            "SELECT EXISTS (SELECT 1 FROM posts.posts WHERE id = @id)",
            new { id },
            cancellationToken: cancellationToken));
    }

    public async Task AddAsync(Post post, IReadOnlyList<Thumbnail> thumbnails, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var inserted = await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO posts.posts (id, title, description, tags, tag_keys, author_id, author_name, created_at)
            VALUES (@Id, @Title, @Description, @tags, @tagKeys, @AuthorId, @AuthorName, @createdAt)
            ON CONFLICT (id) DO NOTHING
            """,
            new
            {
                post.Id,
                post.Title,
                post.Description,
                tags = post.Tags.ToArray(),
                tagKeys = TagKeys(post.Tags),
                post.AuthorId,
                post.AuthorName,
                createdAt = post.CreatedAt.ToUniversalTime(),
            },
            transaction,
            cancellationToken: cancellationToken));

        if (inserted > 0)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "INSERT INTO posts.thumbnails (post_id, width, content, hash) VALUES (@postId, @Width, @Content, @Hash)",
                thumbnails.Select(thumbnail => new { postId = post.Id, thumbnail.Width, thumbnail.Content, thumbnail.Hash }),
                transaction,
                cancellationToken: cancellationToken));
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<Thumbnail?> FindThumbnailAsync(Guid postId, int width, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<ThumbnailRow>(new CommandDefinition(
            "SELECT width AS Width, content AS Content, hash AS Hash FROM posts.thumbnails " +
            "WHERE post_id = @postId AND width = @width",
            new { postId, width },
            cancellationToken: cancellationToken));

        return row is null ? null : new Thumbnail(row.Width, row.Content, row.Hash);
    }

    public async Task<bool> SetLikeAsync(Guid postId, Guid userId, bool liked, CancellationToken cancellationToken)
    {
        if (!await ExistsAsync(postId, cancellationToken))
        {
            return false;
        }

        await using var connection = await database.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(
            liked
                ? "INSERT INTO posts.likes (post_id, user_id) VALUES (@postId, @userId) ON CONFLICT DO NOTHING"
                : "DELETE FROM posts.likes WHERE post_id = @postId AND user_id = @userId",
            new { postId, userId },
            cancellationToken: cancellationToken));

        return true;
    }

    public async Task<bool> TryAddCommentAsync(Comment comment, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken);

        try
        {
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO posts.comments (id, post_id, author_id, author_name, body, created_at)
                VALUES (@Id, @PostId, @AuthorId, @AuthorName, @Body, @createdAt)
                """,
                new
                {
                    comment.Id,
                    comment.PostId,
                    comment.AuthorId,
                    comment.AuthorName,
                    comment.Body,
                    createdAt = comment.CreatedAt.ToUniversalTime(),
                },
                cancellationToken: cancellationToken));
            return true;
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            return false;
        }
    }

    public async Task<IReadOnlyList<Comment>> ListCommentsAsync(Guid postId, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken);
        var rows = await connection.QueryAsync<CommentRow>(new CommandDefinition(
            """
            SELECT id AS Id, post_id AS PostId, author_id AS AuthorId, author_name AS AuthorName,
                   body AS Body, created_at AS CreatedAt
            FROM posts.comments WHERE post_id = @postId ORDER BY created_at, id
            """,
            new { postId },
            cancellationToken: cancellationToken));

        return [.. rows.Select(row => new Comment(
            row.Id, row.PostId, row.AuthorId, row.AuthorName, row.Body, Utc(row.CreatedAt)))];
    }

    public async Task<IReadOnlyList<string>> ListTagsAsync(int limit, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken);
        var tags = await connection.QueryAsync<string>(new CommandDefinition(
            """
            SELECT min(tag) FROM posts.posts, unnest(tags) tag
            GROUP BY lower(tag) ORDER BY count(*) DESC, lower(tag) LIMIT @limit
            """,
            new { limit },
            cancellationToken: cancellationToken));

        return [.. tags];
    }

    private static string[] TagKeys(IEnumerable<string> tags) => [.. tags.Select(tag => tag.ToLowerInvariant())];

    /// <summary>The search text is matched literally, not as a LIKE pattern.</summary>
    private static string Escape(string text) =>
        text.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");

    private static DateTimeOffset Utc(DateTime value) => new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private sealed class SummaryRow
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string[] Tags { get; set; } = [];
        public Guid AuthorId { get; set; }
        public string AuthorName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public int Likes { get; set; }
        public int Comments { get; set; }
        public bool LikedByMe { get; set; }
        public string? ThumbnailVersion { get; set; }

        public PostSummary ToSummary() => new(
            new Post(Id, Title, Description, Tags, AuthorId, AuthorName, Utc(CreatedAt)),
            Likes,
            Comments,
            LikedByMe,
            ThumbnailVersion);
    }

    private sealed class ThumbnailRow
    {
        public int Width { get; set; }
        public byte[] Content { get; set; } = [];
        public string Hash { get; set; } = string.Empty;
    }

    private sealed class CommentRow
    {
        public Guid Id { get; set; }
        public Guid PostId { get; set; }
        public Guid AuthorId { get; set; }
        public string AuthorName { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}

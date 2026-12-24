using Backend.Shared.Postgres;

namespace Backend.Features.Posts.Infrastructure;

/// <summary>PostgreSQL database of the Posts domain. Its tables live in the <c>posts</c> schema.</summary>
public sealed class PostsDatabase(string connectionString) : PostgresDatabase(connectionString)
{
    protected override string Schema => "posts";

    public override string HealthSql => "SELECT EXISTS (SELECT 1 FROM posts.posts)";

    // Images live in their own table, so listing posts never reads them. WebP does not compress again,
    // so EXTERNAL storage skips the useless attempt. author_id has no foreign key: users belong to Auth.
    protected override string CreateSchemaSql =>
        """
        CREATE SCHEMA IF NOT EXISTS posts;

        CREATE TABLE IF NOT EXISTS posts.posts (
            id uuid PRIMARY KEY,
            title text NOT NULL,
            description text NOT NULL,
            tags text[] NOT NULL,
            tag_keys text[] NOT NULL,
            author_id uuid NOT NULL,
            author_name text NOT NULL,
            created_at timestamptz NOT NULL
        );
        CREATE INDEX IF NOT EXISTS posts_created_at ON posts.posts (created_at DESC);
        CREATE INDEX IF NOT EXISTS posts_tag_keys ON posts.posts USING gin (tag_keys);

        CREATE TABLE IF NOT EXISTS posts.thumbnails (
            post_id uuid NOT NULL REFERENCES posts.posts ON DELETE CASCADE,
            width integer NOT NULL,
            content bytea NOT NULL,
            hash text NOT NULL,
            PRIMARY KEY (post_id, width)
        );
        ALTER TABLE posts.thumbnails ALTER COLUMN content SET STORAGE EXTERNAL;

        CREATE TABLE IF NOT EXISTS posts.likes (
            post_id uuid NOT NULL REFERENCES posts.posts ON DELETE CASCADE,
            user_id uuid NOT NULL,
            PRIMARY KEY (post_id, user_id)
        );

        CREATE TABLE IF NOT EXISTS posts.comments (
            id uuid PRIMARY KEY,
            post_id uuid NOT NULL REFERENCES posts.posts ON DELETE CASCADE,
            author_id uuid NOT NULL,
            author_name text NOT NULL,
            body text NOT NULL,
            created_at timestamptz NOT NULL
        );
        CREATE INDEX IF NOT EXISTS comments_post ON posts.comments (post_id, created_at);
        """;
}

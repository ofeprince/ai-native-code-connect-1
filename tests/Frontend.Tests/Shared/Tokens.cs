using System.Buffers.Text;
using System.Text;

namespace Frontend.Tests;

internal static class Tokens
{
    /// <summary>An unsigned token with the claims the frontend reads; it never validates the signature.</summary>
    public static string For(string name)
    {
        var payload = Base64Url.EncodeToString(Encoding.UTF8.GetBytes(
            $$"""{"sub":"3fa85f64-5717-4562-b3fc-2c963f66afa6","name":"{{name}}"}"""));

        return $"header.{payload}.signature";
    }
}

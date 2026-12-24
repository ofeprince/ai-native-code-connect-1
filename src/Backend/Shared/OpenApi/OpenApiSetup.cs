using System.Reflection;
using Microsoft.OpenApi;

namespace Backend.Shared.OpenApi;

public static class OpenApiSetup
{
    public const string BearerScheme = "Bearer";

    private const string Version = "v1";
    private const string Title = "AI Native Code Connect API";

    private const string Description =
        """
        API REST de cadastro, login, posts e monitoramento.

        **Como autenticar**

        1. Crie uma conta em `POST /api/users`.
        2. Faça login em `POST /api/sessions` e copie o `accessToken`.
        3. Clique em **Authorize** e cole o token (sem a palavra `Bearer`).

        Os endpoints com cadeado exigem o token. Erros seguem o formato `ProblemDetails` (RFC 9457).
        """;

    public static IServiceCollection AddApiDocumentation(this IServiceCollection services) =>
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc(Version, new OpenApiInfo
            {
                Title = Title,
                Version = Version,
                Description = Description,
            });
            options.IncludeXmlComments(
                Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml"),
                includeControllerXmlComments: true);
            options.AddSecurityDefinition(BearerScheme, new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Token retornado por POST /api/sessions.",
            });
            options.OperationFilter<AuthorizeOperationFilter>();
        });

    public static WebApplication UseApiDocumentation(this WebApplication app)
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint($"/swagger/{Version}/swagger.json", $"{Title} {Version}");
            options.DocumentTitle = Title;
        });

        return app;
    }
}

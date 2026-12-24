using System.Security.Cryptography;
using System.Text;
using Backend.Features.Posts.Application;
using Backend.Features.Posts.Domain;

namespace Backend.Features.Posts.Infrastructure;

/// <summary>
/// Creates sample posts when <c>Posts:Seed</c> is true. Ids are derived from the titles, so running it
/// again adds nothing. It creates no user accounts: the authors are fictitious names on the posts.
/// </summary>
public sealed class PostsSeeder(
    IPostRepository posts,
    IThumbnailProcessor processor,
    IConfiguration configuration,
    TimeProvider timeProvider) : IHostedService
{
    private static readonly string[] Authors = ["Julio", "Márcia", "Gabriel Luz", "Marcela Lins"];

    private static readonly string[] Remarks =
    [
        "Achei muito bom seu código, parabéns!",
        "Quanto tempo você levou para finalizar esse projeto?",
        "Espero chegar um dia nesse nível! Muito bom!",
    ];

    // Image 0 means no thumbnail, to show the placeholder.
    private static readonly (string Title, string Description, string[] Tags, int Image, int Likes, int Comments)[] Samples =
    [
        ("Kit de componentes para login", "Telas de autenticação com formulários, avaliações e calendário em tons pastel.", ["React", "Front-end"], 1, 3, 3),
        ("Dashboard escuro com upload", "Cartões de envio de arquivos, notificações e indicadores para painéis administrativos.", ["Front-end", "CSS"], 2, 4, 2),
        ("Botões circulares para jogos", "Conjunto de botões com ícones de configuração, áudio e confirmação.", ["Design", "Figma"], 3, 1, 1),
        ("App de agendamento para barbearia", "Protótipo mobile com escolha de serviço, horário e promoções.", ["Mobile", "Figma"], 4, 2, 2),
        ("Controles deslizantes acessíveis", "Sliders operáveis pelo teclado, com rótulos e valores anunciados por leitores de tela.", ["React", "Acessibilidade"], 5, 4, 3),
        ("Biblioteca de elementos em roxo", "Botões, barras de progresso, calendário e menus em um mesmo padrão visual.", ["CSS", "Design"], 6, 2, 0),
        ("API de pagamentos em .NET", "Serviço REST com idempotência, autenticação e documentação OpenAPI.", ["C#", "Back-end"], 0, 3, 1),
        ("Guia de acessibilidade para formulários", "Como associar rótulos, dicas e mensagens de erro a cada campo.", ["Acessibilidade", "Front-end"], 0, 4, 2),
        ("Fila de tarefas com PostgreSQL", "Processamento em segundo plano usando SKIP LOCKED, sem serviços extras.", ["Back-end", "PostgreSQL"], 0, 0, 0),
        ("Tema claro e escuro só com CSS", "Variáveis, prefers-color-scheme e contraste conferido nos dois temas.", ["CSS", "Acessibilidade"], 2, 1, 0),
        ("Calculadora de gorjetas em React", "Um exercício de estado e validação de entradas numéricas.", ["React"], 1, 0, 1),
        ("Pipeline de testes com containers", "Cada teste recebe um banco novo e descartável.", ["Back-end", "Testes"], 0, 2, 0),
    ];

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!configuration.GetValue<bool>("Posts:Seed"))
        {
            return;
        }

        var newest = timeProvider.GetUtcNow();
        for (var index = 0; index < Samples.Length; index++)
        {
            var sample = Samples[index];
            var author = Authors[index % Authors.Length];
            var createdAt = newest.AddHours(-(index * 7) - 1);
            var post = new Post(
                StableId(sample.Title), sample.Title, sample.Description, sample.Tags,
                StableId(author), author, createdAt);

            if (await posts.ExistsAsync(post.Id, cancellationToken))
            {
                continue;
            }

            await posts.AddAsync(post, Thumbnails(sample.Image), cancellationToken);
            for (var like = 0; like < sample.Likes; like++)
            {
                await posts.SetLikeAsync(post.Id, StableId(Authors[like]), true, cancellationToken);
            }

            for (var number = 0; number < sample.Comments; number++)
            {
                var commenter = Authors[(index + number + 1) % Authors.Length];
                await posts.TryAddCommentAsync(
                    new Comment(
                        StableId($"{sample.Title}#{number}"), post.Id, StableId(commenter), commenter,
                        Remarks[number % Remarks.Length], createdAt.AddMinutes(number + 1)),
                    cancellationToken);
            }
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private IReadOnlyList<Thumbnail> Thumbnails(int image)
    {
        if (image == 0)
        {
            return [];
        }

        using var resource = typeof(PostsSeeder).Assembly.GetManifestResourceStream($"PostsSeed.seed-{image}.webp")
            ?? throw new InvalidOperationException($"Missing seed image {image}.");
        using var bytes = new MemoryStream();
        resource.CopyTo(bytes);

        return processor.Process(bytes.ToArray()) ?? [];
    }

    private static Guid StableId(string text) => new(SHA256.HashData(Encoding.UTF8.GetBytes(text)).AsSpan(0, 16));
}

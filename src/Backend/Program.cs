using Backend.Features.Auth;
using Backend.Features.Health;
using Backend.Features.Posts;
using Backend.Shared.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddApiDocumentation();
builder.Services.AddAuthFeature();
builder.Services.AddPostsFeature();
builder.Services.AddHealthFeature();

var app = builder.Build();

app.UseExceptionHandler();
// Gives bodyless errors, such as the 401 and 403 of authorization, a ProblemDetails body.
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseApiDocumentation();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

using Frontend.Features.Auth;
using Frontend.Features.Posts;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages(options => options.RootDirectory = "/Features");
builder.Services.AddAuthFeature();
builder.Services.AddPostsFeature();

var app = builder.Build();

app.MapStaticAssets();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages().WithStaticAssets();

app.Run();

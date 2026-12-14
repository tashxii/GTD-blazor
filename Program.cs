using System.Globalization;
using GTD.Components;
using GTD.Components.Layout;
using GTD.Data;
using GTD.Projects;
using GTD.Reviews;
using GTD.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var japanese = CultureInfo.GetCultureInfo("ja-JP");
CultureInfo.DefaultThreadCurrentCulture = japanese;
CultureInfo.DefaultThreadCurrentUICulture = japanese;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddAntDesign();

// 既定の保存先は OneDrive の同期対象外。環境変数 DataDirectory などで変更できる。
var dataDirectory = builder.Configuration["DataDirectory"]
    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GTD");
builder.Services.AddDbContextFactory<GtdDbContext>(options =>
    options.UseSqlite($"Data Source={Path.Combine(dataDirectory, "gtd.db")}"));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<TaskService>();
builder.Services.AddSingleton<ProjectService>();
builder.Services.AddSingleton<ReviewService>();

var app = builder.Build();

Directory.CreateDirectory(dataDirectory);
using (var db = app.Services.GetRequiredService<IDbContextFactory<GtdDbContext>>().CreateDbContext())
{
    db.Database.Migrate();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();

// 記録欄の送信先。回線(SignalR)が切れていても記録できるよう、通常のフォーム送信で受ける。
app.MapPost("/capture", async (
    [FromForm] string? title, [FromForm] string returnUrl, HttpContext context, TaskService tasks) =>
{
    if (!string.IsNullOrWhiteSpace(title))
    {
        await tasks.CaptureAsync(title);
        context.Response.Cookies.Append(CaptureForm.CapturedCookie, "1", new() { HttpOnly = true, SameSite = SameSiteMode.Lax });
    }

    return Results.LocalRedirect(returnUrl);
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

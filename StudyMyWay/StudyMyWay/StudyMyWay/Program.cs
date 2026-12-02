using StudyMyWay.Components;
using MongoDB.Driver;
using StudyMyWay.Components.Pages.Service;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddCircuitOptions(o => o.DetailedErrors = true)
    .AddInteractiveWebAssemblyComponents();

// MongoDB: connection string and database name live in appsettings.json
var mongoConnection = builder.Configuration.GetConnectionString("MongoDb") ?? "mongodb://localhost:27017";
var mongoDatabaseName = builder.Configuration["MongoDb:Database"] ?? "studymyway";

builder.Services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoConnection));
builder.Services.AddSingleton(sp => sp.GetRequiredService<IMongoClient>().GetDatabase(mongoDatabaseName));

builder.Services.AddScoped<BrowserService>();
builder.Services.AddScoped<ProgressTrackerService>();
builder.Services.AddScoped<StudyRoomService>();
builder.Services.AddScoped<NoteService>();
builder.Services.AddScoped<TimerService>();
builder.Services.AddScoped<TimerAlertService>();
builder.Services.AddScoped<RoomFileService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(StudyMyWay.Client._Imports).Assembly);

// Open or download a study room file (bytes stored in MongoDB GridFS).
// PDFs and .txt open in the browser; Word files (and ?download=true) download.
app.MapGet("/files/{id}", async (string id, bool? download, RoomFileService files, HttpContext http) =>
{
    var file = await files.GetAsync(id);
    if (file is null) return Results.NotFound();

    Stream content;
    try
    {
        content = await files.OpenContentAsync(file);
    }
    catch (MongoDB.Driver.GridFS.GridFSFileNotFoundException)
    {
        return Results.NotFound();
    }

    var disposition = new Microsoft.Net.Http.Headers.ContentDispositionHeaderValue(
        file.OpensInBrowser && download != true ? "inline" : "attachment");
    disposition.SetHttpFileName(file.DownloadName);
    http.Response.Headers.ContentDisposition = disposition.ToString();
    http.Response.Headers.XContentTypeOptions = "nosniff";

    return Results.Stream(content, file.ContentType);
});

app.Run();

using StudyMyWay.Components;
using MongoDB.Driver;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Identity;
using StudyMyWay.Components.Model;
using StudyMyWay.Components.Pages.Service;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddCircuitOptions(o => o.DetailedErrors = builder.Environment.IsDevelopment())   // full error details only on your computer
    .AddInteractiveWebAssemblyComponents();

// MongoDB: connection string and database name live in appsettings.json
var mongoConnection = builder.Configuration.GetConnectionString("MongoDb") ?? "mongodb://localhost:27017";
var mongoDatabaseName = builder.Configuration["MongoDb:Database"] ?? "studymyway";

builder.Services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoConnection));
builder.Services.AddSingleton(sp => sp.GetRequiredService<IMongoClient>().GetDatabase(mongoDatabaseName));

// ---------- Keys that encrypt the login cookie and form tokens ----------
// ASP.NET keeps these on disk by default. Many hosts wipe the disk on every redeploy, which would
// log everyone out, so they're kept in the "DataProtectionKeys" collection instead. See MongoXmlRepository.cs.
builder.Services.AddDataProtection().SetApplicationName("StudyMyWay");
builder.Services.AddSingleton<IConfigureOptions<KeyManagementOptions>>(sp =>
    new ConfigureOptions<KeyManagementOptions>(options =>
        options.XmlRepository = new MongoXmlRepository(sp.GetRequiredService<IMongoDatabase>())));

// ---------- Hosting behind a proxy ----------
// Hosts like Render, Railway and Fly.io handle HTTPS themselves and pass requests on as plain HTTP.
// These headers tell the app the visitor really used HTTPS, so it doesn't redirect in a loop.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();   // the host's proxy address isn't known ahead of time
    options.KnownProxies.Clear();
});

// ---------- Accounts: ASP.NET Core Identity, with users stored in MongoDB ----------
// Identity hashes passwords and handles the login cookie; MongoUserStore saves users
// in the "Users" collection. Every service below only shows the logged-in user's data.
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CurrentUser>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/loginAcc";          // where pages that need a login send you
    options.AccessDeniedPath = "/loginAcc";
    options.ExpireTimeSpan = TimeSpan.FromDays(14);
    options.SlidingExpiration = true;
});

builder.Services.AddAuthorization();

builder.Services.AddIdentityCore<AppUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.User.AllowedUserNameCharacters =
            "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._";
        options.Password.RequiredLength = AccountRules.MinPasswordLength;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;
        // A new account must enter the 6-digit code emailed to it before it can log in.
        options.SignIn.RequireConfirmedAccount = true;
        // Use short 6-digit codes (not long links) for confirming emails and resetting passwords.
        options.Tokens.EmailConfirmationTokenProvider = TokenOptions.DefaultEmailProvider;
        options.Tokens.PasswordResetTokenProvider = TokenOptions.DefaultEmailProvider;
    })
    .AddUserStore<MongoUserStore>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

// ---------- Email: confirmation codes, password reset codes, "password changed" notices ----------
// When deployed, emails go through Brevo (Email__BrevoApiKey, Email__FromEmail), because hosts like
// Render block Gmail's SMTP port. On your computer, Gmail login can go in User Secrets
// (Email:SmtpUser, Email:SmtpPassword). With neither, emails are written to the Output window
// instead of being sent. See EmailSender.cs.
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("Email"));
builder.Services.AddHttpClient("Brevo", client => client.Timeout = TimeSpan.FromSeconds(15));

// When deployed, stop right away if email isn't set up. Otherwise new users would never get
// their confirmation code and nobody would know why.
if (!builder.Environment.IsDevelopment())
{
    var emailSettings = builder.Configuration.GetSection("Email").Get<EmailSettings>() ?? new EmailSettings();
    if (!emailSettings.IsConfigured)
        throw new InvalidOperationException(
            "Email isn't set up, so new accounts couldn't be confirmed. " +
            "Set the environment variables Email__BrevoApiKey and Email__FromEmail on your host " +
            "(or Email__SmtpUser and Email__SmtpPassword if your host allows SMTP).");
}
builder.Services.AddSingleton<EmailSender>();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<CodeGuard>();
builder.Services.AddScoped<AccountCodes>();

builder.Services.AddScoped<BrowserService>();
builder.Services.AddScoped<ProgressTrackerService>();
builder.Services.AddScoped<StudyRoomService>();
builder.Services.AddScoped<NoteService>();
builder.Services.AddScoped<TimerService>();
builder.Services.AddScoped<TimerAlertService>();
builder.Services.AddScoped<RoomFileService>();
builder.Services.AddScoped<MusicService>();
builder.Services.AddScoped<DeckService>();

var app = builder.Build();

// Says in the log which way emails go out, so a missing or misspelled setting is easy to spot.
{
    var email = app.Services.GetRequiredService<IOptions<EmailSettings>>().Value;
    var method = email.UsesBrevo ? $"Brevo (from {email.SenderEmail})"
        : email.IsConfigured ? $"SMTP {email.Host}:{email.Port} (from {email.CleanUser})"
        : "not set up: emails are only written to this log";
    app.Logger.LogInformation("Email: {Method}", method);
}

app.UseForwardedHeaders();   // must come before anything that checks HTTPS or the visitor's address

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
app.UseAuthentication();
app.UseAuthorization();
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
}).RequireAuthorization();   // and RoomFileService only finds the logged-in user's own files

// The "Log out" button in MainLayout posts here. The form carries an antiforgery token,
// so another website can't log you out by posting to this address.
app.MapPost("/logout", async (HttpContext http, SignInManager<AppUser> signIn) =>
{
    if (http.Features.Get<IAntiforgeryValidationFeature>() is { IsValid: false })
        return Results.BadRequest();

    await signIn.SignOutAsync();
    return Results.LocalRedirect("~/loginAcc?loggedOut=true");
}).WithMetadata(new RequireAntiforgeryTokenAttribute());

app.Run();

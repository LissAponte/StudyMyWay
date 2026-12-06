# StudyMyWay

StudyMyWay is a study workspace built as a capstone project. Each user organizes their schoolwork into **study rooms** and has notes, files, flashcards, progress trackers, timers and background music in one place.

Built with **ASP.NET Core 8 Blazor** (interactive server + WebAssembly), **MongoDB** and **ASP.NET Core Identity**.

## Features

- **Accounts:** register, log in and log out. A new account is confirmed with a 6-digit code sent by email. Users can reset a forgotten password with an emailed code and get a notice when their password changes. Each user sees only their own data.
- **Study rooms:** group everything for a class or topic in one room.
- **Notes:** write notes inside a room (up to 50 per room), or browse all of them from the notes dashboard.
- **Room files:** upload PDF, Word (.doc/.docx) and .txt files up to 25 MB. They're stored in MongoDB GridFS, and the app checks that each file really is the type it claims to be. PDFs and text files open in the browser; Word files download.
- **Flashcards:** build decks, study them in a session and see your results afterward.
- **Progress trackers:** track assignments and goals with due dates (up to 20 per room).
- **Study timers:** run timers that stay visible while you move between pages and alert you when they finish.
- **Music:** paste a Spotify, Apple Music, Audiomack or YouTube Music link (song, album or playlist) to play music while you study.
- **Languages:** use the 🌐 menu in the top bar to switch between English, Spanish and Brazilian Portuguese. The choice is saved in a cookie, a first visit follows the browser's language, and account emails are sent in the language the user picked.
- **Browser:** the Browser button opens Google in a pop-up window so you can look things up while you study.
- **Dark mode.**
- **Windows desktop app:** StudyMyWay can also run as a desktop app. Its Browser pop-up stays in front of every other window until you close it, and every site loads in it. See [Desktop app (Windows)](#desktop-app-windows).

## Project layout

```
docker-compose.yml          Local MongoDB for development
StudyMyWay/
  Dockerfile                Builds the app into a container image
  StudyMyWay.sln
  StudyMyWay/
    StudyMyWay/             Server project: pages, services, models, Program.cs
      Components/Pages/     Pages, grouped by feature (StudyRooms, Notes, Flashcards...)
      Components/Pages/Service/  Data access and app logic (one service per feature)
      Components/Model/     Data models and app-wide limits (Limits.cs)
      Localization/         Language list and translated sign-in errors
      Resources/            Translations: SharedResource.es.resx and SharedResource.pt-BR.resx
    StudyMyWay.Client/      WebAssembly client project
    StudyMyWay.Desktop/     Windows desktop app (WPF + WebView2) that opens the website
    StudyMyWay.Tests/       MSTest unit tests
    DemoFiles/              Sample files for trying out uploads
```

## Running it locally

**You need:** the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) and [Docker](https://www.docker.com/) (for MongoDB), or a MongoDB server of your own.

1. Start MongoDB from the repository root:

   ```powershell
   docker compose up -d
   ```

   Your data is kept in the `mongo-data` volume when you run `docker compose down`.

2. Run the app:

   ```powershell
   dotnet run --project StudyMyWay/StudyMyWay/StudyMyWay
   ```

   Then open http://localhost:5153. You can also open `StudyMyWay/StudyMyWay.sln` in Visual Studio and press F5.

3. **Email (optional on your computer).** If email isn't set up, confirmation and reset codes are written to the console instead of being sent, so you can still create accounts. To send real email through Gmail, store an [app password](https://support.google.com/accounts/answer/185833) in User Secrets:

   ```powershell
   dotnet user-secrets set "Email:SmtpUser" "you@gmail.com" --project StudyMyWay/StudyMyWay/StudyMyWay
   ```

   ```powershell
   dotnet user-secrets set "Email:SmtpPassword" "your-app-password" --project StudyMyWay/StudyMyWay/StudyMyWay
   ```

## Running the tests

```powershell
dotnet test StudyMyWay/StudyMyWay.sln
```

Or use **Test > Test Explorer** in Visual Studio.

## Desktop app (Windows)

`StudyMyWay.Desktop` is a small Windows app (WPF + WebView2, the Edge browser engine) that shows the StudyMyWay website in its own window. It doesn't contain a copy of the website: it loads the live site, so website updates reach the desktop app as soon as Render deploys them.

What it adds is the **Browser pop-up**. When the site opens a new window, the app opens it as a real window that stays in front of all other windows until its ✕ is clicked. It can be dragged anywhere on screen and resized, and it has Back, Forward and Reload buttons. Because it's a real window, sites like LinkedIn load in it; most sites refuse to be shown inside another web page.

### Download

Get the latest zip from the repository's **Releases** page, extract it, and run `StudyMyWay.Desktop.exe`. The first time, Windows may show "Windows protected your PC" because the app isn't signed; click **More info → Run anyway**. It needs Windows 10 or 11 and an internet connection; .NET is built in.

### Which site it opens

The address is `SiteUrl` in `StudyMyWay.Desktop/desktopsettings.json` (the live Render site). To try it against the website running on your computer, set it to `http://localhost:5153`, or pass an address when starting it: `StudyMyWay.Desktop.exe http://localhost:5153`.

To run both from Visual Studio, right-click the solution → **Configure Startup Projects** → **Multiple startup projects**, and set **StudyMyWay** (launch profile `http` or `https`) and **StudyMyWay.Desktop** to **Start**.

### Building a release

From the `StudyMyWay` folder (next to `StudyMyWay.sln`):

```powershell
dotnet publish StudyMyWay\StudyMyWay.Desktop -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -o publish\StudyMyWay
```

This makes `publish\StudyMyWay` with `StudyMyWay.Desktop.exe` and `desktopsettings.json`. Zip that folder and attach it to a GitHub Release. Don't commit the `publish` folder.

Render never builds the desktop app (the Dockerfile builds only the server and client projects), so it doesn't change how the website deploys. The desktop project only builds on Windows.

## Translations

Pages are written in English, and each piece of visible text is wrapped as `@L["English text"]` (or `SharedResource.Get("English text")` in C# code). The English text is the key: its Spanish and Portuguese versions live in `Resources/SharedResource.es.resx` and `Resources/SharedResource.pt-BR.resx`, which you can edit in Visual Studio. Text with no translation shows in English, so a missing entry never breaks a page.

To add text to a page, wrap it the same way and add the same key, with its translation, to both .resx files.

## Configuration

Settings are read from `appsettings.json`, User Secrets or environment variables. In environment variables, `__` stands for `:` (so `Email:FromEmail` becomes `Email__FromEmail`).

| Setting | What it's for | Default |
|---|---|---|
| `ConnectionStrings__MongoDb` | MongoDB connection string | `mongodb://localhost:27017` |
| `MongoDb__Database` | Database name | `studymyway` |
| `Email__BrevoApiKey` | Brevo API key, used for sending email when deployed | none |
| `Email__FromEmail` | Sender address (must be verified in Brevo) | none |
| `Email__SmtpUser`, `Email__SmtpPassword` | SMTP login, used instead of Brevo if your host allows SMTP | none |
| `Email__Host`, `Email__Port` | SMTP server | `smtp.gmail.com`, `587` |

Outside Development, the app **refuses to start** unless email is set up, so that new users can always receive their confirmation code.

## Deploying

The app is deployed as a Docker container on **Render**, with **MongoDB Atlas** as the database and **Brevo** for email. Brevo is used because Render blocks outgoing SMTP.

1. Create a free MongoDB Atlas cluster and copy its connection string.
2. Create a Brevo account, verify a sender address and create an API key.
3. On Render, create a **Web Service** from this repository using the Docker runtime. Set the root directory to `StudyMyWay` (the folder with the Dockerfile).
4. Add the environment variables `ConnectionStrings__MongoDb`, `Email__BrevoApiKey` and `Email__FromEmail`.

The container listens on port 8080. The login cookie keys are stored in MongoDB, so users stay logged in across redeploys.

To build and run the image yourself:

```powershell
docker build -t studymyway StudyMyWay
```

```powershell
docker run -p 8080:8080 -e ConnectionStrings__MongoDb="<connection string>" -e Email__BrevoApiKey="<key>" -e Email__FromEmail="<sender>" studymyway
```

### Free-tier limits

There's no cap on the number of users, but the free plans have limits:

- **Render:** the app sleeps after about 15 minutes without traffic, and the next visitor waits 30–60 seconds while it starts again. It runs with 512 MB of RAM.
- **MongoDB Atlas (M0):** 512 MB of storage, shared by user data and uploaded files.
- **Brevo:** about 300 emails a day.

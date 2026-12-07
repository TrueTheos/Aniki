<h1 align="center">ANIKI</h1>

<p align="center"><i>Streamline your anime and manga experience, effortlessly and beautifully.</i></p>

<p align="center">
  <a href="https://github.com/TrueTheos/Aniki/releases/latest"><img alt="Installer downloads, all releases" src="https://img.shields.io/github/downloads/TrueTheos/Aniki/Aniki-win-Setup.exe?label=installer%20downloads"></a>
  <a href="https://github.com/TrueTheos/Aniki/releases/latest"><img alt="Portable downloads, all releases" src="https://img.shields.io/github/downloads/TrueTheos/Aniki/Aniki-win-Portable.zip?label=portable%20downloads"></a>
</p>

Aniki is a cross-platform desktop application built with Avalonia UI and .NET for managing, watching and reading your favorite anime and manga. Featuring MyAnimeList and AniList integration and a clean, lightweight design, Aniki helps you keep track of and explore both with ease.

<details open>
  <summary><b>Show preview</b></summary>

![UI Preview](https://i.imgur.com/LwbPosb.png)
![UI Preview](https://i.imgur.com/Xdv1ckr.png)
![Watch page](docs/screenshots/watch-episodes.jpg)
![Manga main page](docs/screenshots/manga-browse.jpg)
![Explore manga by genre](docs/screenshots/manga-explore.jpg)
![Manga reader](docs/screenshots/manga-reader.jpg)

</details>

## Features

- **MyAnimeList/AniList Integration**: OAuth login to fetch and sync your anime and manga lists.
- **Watching Episodes In-App**: Browse, download and watch episodes directly in Aniki.
- **Anime List Management**: View, filter, and search your anime.
- **Automatic Episode Tracking**: automatically detects the anime videos you watch on your computer and synchronizes your progress.
- **Episode Search**: Search for episodes and watch them without leaving the app.
- **Airing Calendar**: See when the anime you follow airs next.
- **Stats**: Overview of your watching statistics.
- **Discord Rich Presence**: Show what you are watching on Discord.
- [Planned] **Notification System**: Be automatically notified whenever a new anime or episode releases.

### Manga

- **Anime/Manga Switch**: One toggle in the sidebar turns the main page, details, library and profile into their manga versions (chapters instead of episodes, Reading / Plan to Read).
- **Manga List Management**: Track status, score and chapters read on MyAnimeList or AniList.
- **Reading In-App**: Read English chapters from [MangaDex](https://mangadex.org) with a page counter, arrow-key page turning and a fullscreen mode. Progress is saved to your list as you go.
- **Official Chapters**: Licensed series whose chapters are published on official sites (like Manga UP!) open in the publisher's own reader, embedded in Aniki.
- **Explore**: Browse manga by genre, tag, format (manga, manhwa, manhua, one-shot, light novel), status and popularity.
- **From Anime to Manga**: Jump from an anime straight to the manga it was adapted from.

## Usage

- Download it from [Releases](https://github.com/TrueTheos/Aniki/releases)

## Self-Hosting

### Prerequisites

- [.NET 10.0 SDK](https://dotnet.microsoft.com/download) or later
- Git

### Clone the Repository

```bash
git clone https://github.com/TrueTheos/Aniki.git
cd Aniki
```

### Setup Client ID

#### MyAnimeList:
1. Go to https://myanimelist.net/apiconfig
2. Create ID
3. Select `App Type` `other`
4. Inside `App Redirect URL` type `http://localhost:8000/callback` (you can later change it)
5. Copy the generated ClientID.
6. Replace `CLIENT_ID` inside `Services/Auth/Providers/MalLoginProvider.cs`

#### Anilist:
1. Go to https://anilist.co/settings/developer
2. Create new client
3. Copy ID
4. Replace `CLIENT_ID` inside `Services/Auth/Providers/AnilistLoginProvider.cs`

### Build and Run

1. Restore dependencies:
   ```bash
   dotnet restore
   ```
2. Build the solution:
   ```bash
   dotnet build
   ```
3. Run the application:
   ```bash
   dotnet run --project Aniki.csproj
   ```
   
## Contributing

Contributions are welcome! Please fork the repository and create a pull request with your improvements.

1. Fork the project.
2. Checkout the `develop` branch:
   ```bash
   git checkout develop
   git pull origin develop
   ```
3. Create your feature branch:
   ```bash
   git checkout -b feature/my-feature
   ```
4. Commit your changes:
   ```bash
   git commit -m "Add some feature"
   ```
5. Push to the branch:
   ```bash
   git push origin feature/my-feature
   ```
6. Open a Pull Request.

## Troubleshooting

If something doesn't work after updating to newer version, it's most likely cache issue. You can wipe cache manually by going into app installation directory. Most likely `C:\Users\[user]\AppData\Local\Aniki`.
Delete folders `tokens`, `cache` and `ImageCache`. Note that `cache` and `ImageCache` are wiped automatically after every update.

## Acknowledgments

- Built with [Avalonia UI](https://avaloniaui.net/).
- Manga chapters via the [MangaDex API](https://api.mangadex.org/docs/); genre and tag browsing via the [AniList API](https://docs.anilist.co/).

## Disclaimer

This project is intended for educational and informational purposes only.

The application does not host, store, or distribute any media content. All content is provided by third-party sources that are not affiliated with this project. The project simply acts as a client interface for publicly accessible resources on the internet.

The developer does not control, own, or take responsibility for any content provided by external services. Availability, legality, and licensing of such content are determined solely by the respective content providers.

Users are responsible for ensuring that their use of this software complies with all applicable local laws and regulations. The developer assumes no liability for misuse of this project.

---

## Copyright & DMCA

If you are a copyright owner or authorized agent and believe that content accessible through this project infringes your rights, please direct your request to the appropriate content hosting provider.

This project does not host any content and therefore cannot remove or modify externally hosted material.

---

## Contact

For questions or concerns regarding this repository, please open an issue on GitHub.


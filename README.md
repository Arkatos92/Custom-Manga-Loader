# Custom Manga Loader

A C# / .NET 6 MelonLoader modification originally developed for Anime Shop Simulator (Unity IL2CPP). It loads user-supplied PNG textures at runtime and generates book-style shop thumbnails. This repository is a source-code portfolio snapshot of version 1.3.2, not an actively maintained release.

## Features

- Case-insensitive texture matching and filename normalization
- Periodic texture discovery with processed-instance tracking
- Runtime cover replacement
- Pixel-based thumbnail generation with bilinear sampling, shading and a book spine
- Temporary Unity texture cleanup

## Build

Requirements: .NET 6 SDK, a compatible local game installation and MelonLoader with generated IL2CPP assemblies. Third-party binaries and game assets are not included. From the repository root in PowerShell:

```powershell
$env:MANGA_GAME_DIR = 'C:\Path\To\Anime Shop Simulator'
dotnet build CustomMangaLoader.sln -c Release
```

Alternatively supply `-p:GameDir="C:\Path\To\Anime Shop Simulator"` to the build command. Use only dependencies you are authorized to access.

## Runtime

With a compatible game and loader, place the built mod DLL in the loader's Mods directory. User PNG files belong in `UserData/CustomManga` relative to the game's working directory. File names are matched against in-game texture names. Use only images you have permission to use.

## Limitations

The thumbnail geometry uses fixed output pixel coordinates and assumes a specific input texture layout (1024-based template). Different game versions, texture dimensions and naming conventions may require changes. The portfolio snapshot has not been compiled or runtime-tested after cleanup; no automated tests are included. .NET 6 is retained for compatibility with the original project.

## Portfolio preparation

Original mod by the repository owner (original in-code author alias retained). AI-assisted cleanup renamed the source file, parameterized dependency paths, added cleanup in a finally block and prepared this documentation. The original texture matching and rendering algorithm are retained.

## License

This project is licensed under the MIT License.

See the LICENSE file for details.

Third-party dependencies remain subject to their respective licenses. This project is not affiliated with the original game developer.

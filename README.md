# Beat Saber Modding Docs (1.40.8+ PC & Quest)

Comprehensive, modern documentation for modding **Beat Saber 1.40.8+** across both **PC (BSIPA, SiraUtil, BSML, Harmony, Zenject)** and **Meta Quest (Scotland2, QPM, bs-cordl, Quest-BSML, CustomTypes, SongCore)**.

Built with [Astro Starlight](https://starlight.astro.build/) + Pagefind full-text search and powered by a repeatable dual-platform API metadata extractor (`tools/ApiExtractor`).

## What's Inside

- **PC & Quest Side-by-Side Guides:** Setup, Zenject/SiraUtil vs. Scotland2 hooks, IL2CPP crash prevention, async/main-thread patterns, and **Unity 6 migration** (PC `1.44.1` & Quest `1.45.3` / NDK r29 / C++23 / `beatsaber-hook 9.4.3` / pure-JNI HTTP).
- **BSML Deep Dive & Complete Tag Reference:** All BSML tags, layout system & sizing pitfalls, FloatingScreens, and reusing native Beat Saber UI (`ServerPlayerListViewController`, `LevelSelectionFlowCoordinator`, `TextSegmentedControl`).
- **Gameplay, Audio & VR Guides:** `BeatmapLevel` / `BeatmapKey` (1.35+ rewrite), `AudioTimeSyncController` sync invariants, notes/sabers/pause control, vanilla `BeatAvatar` instantiation, and VR spectator camera rigs.
- **Mod Integrations:** SongCore / RuntimeSongLoader, BeatSaver API + Zip-Slip-safe ZIP extraction, SiraUtil/Lapiz, Counters+, BetterSongSearch, Score Submission blockers.
- **Testing & Debugging:** Quest logcat/tombstone symbolization (`addr2line`), automated virtual-camera dev harness, and `.zip` / Scotland2 `.qmod` packaging.
- **Auto-Extracted 1.40.8 API Reference:** Curated reference of ~200+ core Beat Saber, BSML, SiraUtil, and SongCore types extracted directly from local Beat Saber 1.40.8 assemblies and Quest `bs-cordl` headers — public signatures, fields, events, properties, and XML docs only (never decompiled game bodies).

## Local Development

```bash
npm install
npm run dev
```

## Regenerating the API Reference (for new Beat Saber versions)

Requires .NET 8/10 SDK and a local Beat Saber installation (plus optional Quest `extern/includes` headers):

```bash
dotnet run --project tools/ApiExtractor/ApiExtractor.csproj -- \
  --bs-dir /path/to/BeatSaber \
  --quest-includes /path/to/quest/extern/includes \
  --out src/content/docs/api
```

## License & Legal Notice

All guides, examples, tooling, and documentation text are MIT-licensed. Auto-extracted API reference pages contain **only public type, method, property, event, and field signatures** alongside community mod XML documentation — no proprietary game source code, decompiled method bodies, or copyrighted game assets are included.

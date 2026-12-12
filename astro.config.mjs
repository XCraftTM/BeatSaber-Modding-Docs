import { defineConfig } from 'astro/config';
import starlight from '@astrojs/starlight';

export default defineConfig({
  site: 'https://xcrafttm.github.io',
  base: '/BeatSaber-Modding-Docs',
  integrations: [
    starlight({
      title: 'Beat Saber Modding Docs',
      tagline: 'PC (BSIPA / SiraUtil / BSML) & Quest (Scotland2 / bs-cordl / Quest-BSML) — Verified for 1.40.8, PC 1.44.1 & Quest 1.45.3',
      description:
        'Practical Beat Saber 1.40.8, PC 1.44.1 (Unity 6) & Quest 1.45.3 (Unity 6.3) modding guides, BSML component & layout reference, mod integrations, and verified dual-platform C# & C++ API documentation.',
      social: [
        {
          icon: 'github',
          label: 'GitHub',
          href: 'https://github.com/XCraftTM/BeatSaber-Modding-Docs',
        },
      ],
      editLink: {
        baseUrl: 'https://github.com/XCraftTM/BeatSaber-Modding-Docs/edit/main/',
      },
      customCss: ['./src/styles/custom.css'],
      head: [
        {
          tag: 'script',
          attrs: {
            type: 'module',
            src: '/BeatSaber-Modding-Docs/mermaid-init.js',
          },
        },
      ],
      tableOfContents: { minHeadingLevel: 2, maxHeadingLevel: 3 },
      sidebar: [
        {
          label: 'Getting Started',
          items: [
            { label: 'Overview & Platform Matrix', slug: 'getting-started/overview' },
            { label: 'PC Mod Setup (BSIPA + SiraUtil)', slug: 'getting-started/pc-setup' },
            { label: 'Quest Mod Setup (Scotland2 + QPM)', slug: 'getting-started/quest-setup' },
            { label: 'Your First Mod Walkthrough', slug: 'getting-started/first-mod-walkthrough' },
            { label: 'Mod Config & Persistence', slug: 'getting-started/config-and-persistence' },
            { label: 'Cross-Platform Architecture', slug: 'getting-started/cross-platform' },
          ],
        },
        {
          label: 'Core Modding & Stability',
          items: [
            { label: 'Zenject & SiraUtil DI', slug: 'core/zenject-sirautil' },
            { label: 'Hooking & Patching', slug: 'core/hooking-patching' },
            { label: 'Quest Custom Types & Coroutines', slug: 'core/quest-custom-types' },
            { label: 'Quest IL2CPP Crash Prevention', slug: 'core/quest-il2cpp-safety' },
            { label: 'Async, Tasks & Main Thread', slug: 'core/async-and-threading' },
            { label: 'Porting to Unity 6 (1.44.1 / 1.45.3)', slug: 'core/unity6-migration' },
          ],
        },
        {
          label: 'BSML & Native UI',
          items: [
            { label: 'BSML Fundamentals (PC & Quest)', slug: 'bsml/fundamentals' },
            { label: 'Layout System & Sizing Pitfalls', slug: 'bsml/layouts-and-pitfalls' },
            { label: 'BSML Tags & Attributes Reference', slug: 'bsml/tags-reference' },
            { label: 'Floating Screens & VR HUDs', slug: 'bsml/floating-screens' },
            { label: 'Reusing Native UI & FlowCoordinators', slug: 'bsml/native-ui-reuse' },
          ],
        },
        {
          label: 'Gameplay, Audio & VR',
          items: [
            { label: 'Song Catalog & Level Launching', slug: 'gameplay/levels-and-launching' },
            { label: 'AudioTimeSyncController & Sync', slug: 'gameplay/audio-and-sync' },
            { label: 'Notes, Sabers, Scoring & Pause', slug: 'gameplay/notes-sabers-pause' },
            { label: 'Multiplayer Avatars & VR Rigs', slug: 'gameplay/avatars-and-vr-rig' },
          ],
        },
        {
          label: 'Mod Integrations',
          items: [
            { label: 'SongCore & RuntimeSongLoader', slug: 'integrations/songcore' },
            { label: 'BeatSaver API & Safe ZIPs', slug: 'integrations/beatsaver' },
            { label: 'SiraUtil, Lapiz & Custom Sabers', slug: 'integrations/sirautil-lapiz' },
            { label: 'Counters+, BSS & Score Submission', slug: 'integrations/ecosystem-mods' },
          ],
        },
        {
          label: 'Testing & Debugging',
          items: [
            { label: 'Exploring Code (ILSpy & bs-cordl)', slug: 'testing/exploring-game-code' },
            { label: 'PC Testing, FPFC & Inspectors', slug: 'testing/pc-testing-and-inspectors' },
            { label: 'Quest Logcat & addr2line', slug: 'testing/quest-debugging' },
            { label: 'Automated Harness & Virtual Cams', slug: 'testing/automated-harness' },
            { label: 'Packaging (.zip & .qmod)', slug: 'testing/packaging' },
          ],
        },
        {
          label: 'API Reference (1.40.8)',
          items: [
            { label: 'API Index & Extraction Pipeline', slug: 'api' },
            {
              label: 'Beat Saber — Flow & UI',
              collapsed: true,
              autogenerate: { directory: 'api/game-ui' },
            },
            {
              label: 'Beat Saber — Levels & Audio',
              collapsed: true,
              autogenerate: { directory: 'api/game-levels' },
            },
            {
              label: 'Beat Saber — Gameplay & VR',
              collapsed: true,
              autogenerate: { directory: 'api/game-gameplay' },
            },
            {
              label: 'Beat Saber — Avatars & Multiplayer',
              collapsed: true,
              autogenerate: { directory: 'api/game-multiplayer' },
            },
            {
              label: 'BSML API (PC & Quest)',
              collapsed: true,
              autogenerate: { directory: 'api/bsml' },
            },
            {
              label: 'SiraUtil API (PC)',
              collapsed: true,
              autogenerate: { directory: 'api/sirautil' },
            },
            {
              label: 'SongCore API (PC & Quest)',
              collapsed: true,
              autogenerate: { directory: 'api/songcore' },
            },
          ],
        },
      ],
    }),
  ],
});

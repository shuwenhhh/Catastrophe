# CATASTROPHE! · Cat Chaos

**Tiny paws. Big trouble.**

![A tuxedo kitten preparing to push a blue mug off a table](Documentation/Media/cover.jpg)

A cozy, mischievous Unity game starring a curious black-and-white kitten. Explore a living room, discover valuable objects, and knock them down while keeping out of your owner's sight.

**[Website](https://catastrophe-cat-chaos-help.dewybass16384.chatgpt.site/) · [Support](https://catastrophe-cat-chaos-help.dewybass16384.chatgpt.site/support/) · [Privacy policy](https://catastrophe-cat-chaos-help.dewybass16384.chatgpt.site/privacy/)**

> 我是一只独自在家的小猫。家里这么多宝贝，不如给主人一个“大惊喜”？寻找宝藏、偷偷捣蛋、躲过巡视——今天又是辛苦的一天呢。

## Play a little, break a lot

- **Find three treasures.** Each new run selects three valuable objects to discover and knock down.
- **Explore vertically.** Jump onto chairs, tables, shelves, and the cat tree with a rigged 3D kitten.
- **Make some mischief.** Push cups, books, plants, and valuables; watch the damage total grow.
- **Stay out of trouble.** Destruction builds noise and attracts the owner. Find a hiding place when she comes to inspect.
- **Finish your treasure hunt.** Complete all three objectives for victory. Being caught ends the run.
- **Come back later.** Pause, resume a valid local save, and revisit completed runs in Game Records.

The presentation combines a warm wooden living room, illustrated menus, soft colors, playful button motion, and cute audio feedback. Cat landings are silent; falling objects share a consistent drop sound.

## A peek inside

| Explore the living room | Find hidden valuables |
| --- | --- |
| ![Kitten exploring the table](Documentation/Media/living-room.jpg) | ![Kitten beside collectible objects on the shelf](Documentation/Media/treasure-hunt.jpg) |
| **Watch for the owner** | **Celebrate a successful hunt** |
| ![Owner inspection in progress](Documentation/Media/owner-inspection.jpg) | ![Treasure hunt victory screen](Documentation/Media/victory.jpg) |

Screenshots show the October 2026 local game build. This documentation update does not synchronize every local gameplay change into the repository.

## Promotional video · My Secret Day

[![Play the promotional video](Documentation/Media/video-poster.jpg)](https://github.com/shuwenhhh/Catastrophe/raw/refs/heads/main/Documentation/Media/secret-day-preview.mp4)

**[Watch or download the 43-second MP4](https://github.com/shuwenhhh/Catastrophe/raw/refs/heads/main/Documentation/Media/secret-day-preview.mp4)**

A kitten's first-person story with Chinese narration, subtitles, music, treasure chimes, and an owner-inspection interlude. This is an animated edit of game artwork and screenshots, not a continuous gameplay recording or a fully animated character film. The repository includes a lightweight 960 × 540 preview.

## Art and asset showcase

| Gold watch | Ruby necklace | Diamond |
| --- | --- | --- |
| ![Gold watch asset preview](Documentation/Media/gold-watch.jpg) | ![Ruby necklace asset preview](Documentation/Media/ruby-necklace.jpg) | ![Diamond asset preview](Documentation/Media/diamond.jpg) |

These images showcase authored/generated assets used in the project's visual development. Runtime content lives under `Assets/`; the compressed images above are documentation previews. See the [media inventory](Documentation/Media/README.md) for provenance and formats.

## Controls

| Action | Touch | Keyboard / mouse |
| --- | --- | --- |
| Move | Left joystick | WASD / arrow keys |
| Jump | Paw + up-arrow button | Space |
| Push / hide | Orange context action button | E |
| Pause / resume | Pause button and menu | Esc / menu |
| Look around | Drag across the view | Hold and drag mouse |
| Camera distance | Two-finger pinch | Mouse wheel |

## Open the Unity project

Requirements: **Unity 6000.6.3f1**, Universal Render Pipeline, Input System, and **Git LFS**. Unity resolves the project packages from `Packages/manifest.json`.

For the current source without downloading all commit history:

```sh
git lfs install
GIT_LFS_SKIP_SMUDGE=1 git clone --depth 1 https://github.com/shuwenhhh/Catastrophe.git
cd Catastrophe
git lfs pull
```

Then open this folder in Unity Hub, open `Assets/LivingRoom.unity`, and press Play. Let the LFS download finish before importing: LFS pointer files are not usable model assets.

Only want the pictures and project overview? Read this page on GitHub, or use the [documentation-only download workflow](Documentation/ASSET_TRANSFER.md) to avoid downloading the Unity assets.

## Project layout

```text
Assets/
  Art/                 Authored meshes, materials, and art
  Editor/              Scene authoring and validation tools
  Models/Tripo/        Imported model assets and prefabs
  Resources/           Runtime-loaded character, UI, and audio
  Scripts/             Movement, physics, treasure, UI, and sound logic
  LivingRoom.unity     Main game scene
Packages/              Unity package dependencies
ProjectSettings/       Unity project configuration
Documentation/Media/   Lightweight screenshots, art, and video preview
Validation/Batches/    Existing editor validation scripts
```

## Downloads and transfer size

Use compressed JPG previews for browsing, Git LFS for large versioned game assets, and release attachments or hosting for future full-resolution media/build packages. The existing scoped LFS rules are preserved. Library caches, build archives, and local QA captures are not required to view the project.

See [faster downloads and asset transfer](Documentation/ASSET_TRANSFER.md) for commands and the distinction between a browsing checkout and a playable Unity checkout.

## Support and privacy

- Customer support: **[jessicayudok@gmail.com](mailto:jessicayudok@gmail.com)**
- [Help and support](https://catastrophe-cat-chaos-help.dewybass16384.chatgpt.site/support/)
- [Privacy policy](https://catastrophe-cat-chaos-help.dewybass16384.chatgpt.site/privacy/)
- The described build is single-player, requires no account, and stores progress and records locally.
- iPhone and iPad are the intended mobile platforms. This README does not claim App Store approval or provide an unverified store download link.

© 2026 Shuwen Wang. This repository does not grant a blanket license to redistribute its artwork, music, fonts, or third-party models. Preserve the applicable asset and font license notices.

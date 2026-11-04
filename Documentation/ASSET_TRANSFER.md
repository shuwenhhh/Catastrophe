# Faster downloads and asset transfer

The local repository audit on 2026-11-03 found about **1.45 GiB of packed Git history**, plus local LFS objects and other Git data. That is a local measurement, not a benchmark of GitHub download speed. A small README edit should not require transferring that entire history again.

## Browse only the overview and media

The quickest option is the GitHub README itself. For a local documentation checkout:

```sh
GIT_LFS_SKIP_SMUDGE=1 git clone --depth 1 --filter=blob:none --sparse https://github.com/shuwenhhh/Catastrophe.git Catastrophe-overview
cd Catastrophe-overview
git sparse-checkout set Documentation
```

This requests the latest commit and only the checked-out documentation blobs. Root files, including README, remain visible in cone-mode sparse checkout. It is **not a playable Unity checkout**. The server must support partial clone; GitHub does.

## Work on the game

```sh
git lfs install
GIT_LFS_SKIP_SMUDGE=1 git clone --depth 1 https://github.com/shuwenhhh/Catastrophe.git
cd Catastrophe
git lfs pull
```

This skips old commit history but still downloads the current game files. For complete history later, run `git fetch --unshallow`. Existing clones can normally update incrementally with `git pull --ff-only`; do not repeatedly ZIP and resend the entire project.

## Choose the right delivery method

| Content | Delivery |
| --- | --- |
| README screenshots and small illustrations | Compressed JPG in `Documentation/Media/` |
| This short promotional preview | Small H.264/AAC MP4 with fast-start playback |
| Large models required by Unity | Existing scoped Git LFS rules; retrieve with `git lfs pull` |
| Future full-quality trailers and screenshot bundles | GitHub Release attachments or a separately hosted download |
| iOS testing builds | TestFlight |
| Unity Library, Temp, Logs, Xcode archives, local QA dumps | Keep local; do not add them for documentation sharing |

Release attachments are a recommendation for future large deliveries; this change does not create a release or claim that original media has been uploaded there. Re-encoding JPEG/video previews does not modify the runtime assets.

Changing SSH to HTTPS alone does not reduce the number of bytes. Partial/shallow clones, small previews, and avoiding binary duplication address the size problem. Rewriting existing Git history could reduce it further, but requires coordinating all collaborators; no history rewrite or force push is part of this update.

Official references: [Git clone options](https://git-scm.com/docs/git-clone), [Git LFS fetch](https://github.com/git-lfs/git-lfs/blob/main/docs/man/git-lfs-fetch.adoc).

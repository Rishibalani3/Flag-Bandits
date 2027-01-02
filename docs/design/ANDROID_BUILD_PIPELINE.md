# Automatic Android build pipeline

Status: **steps 1 to 3 built and tested** (2026-12-31), except copying to a real phone, installing the APK and connecting
with Quick Play. Steps 4 (build by itself) and 5 (signing key): see "Not built or not tested yet". Stage 2 (GitHub) is optional, later.

## Quick guide

### Who does what

**You:**

1. Push your work and merge it into `main` on GitHub.
2. Free up memory: a build needs about 3 GB free. Save your scenes before closing Unity.
3. Plug in the phone and allow USB debugging (only needed for the automatic copy).
4. Run the script (commands below). Nothing starts it for you yet.
5. On the phone, open File Manager, go to Downloads and tap the APK to install it.
6. Put the same APK on every phone in the test.

**The script:** everything in section 3, from getting the code to the copy on the phone and the Windows notification.
You can keep using Unity in your own project while it runs.

### Commands

Run them from the project folder.

Build the newest commit on `main`:

```powershell
.\tools\build-android.ps1
```

Build one specific pushed commit (put your own commit id there):

```powershell
.\tools\build-android.ps1 -Commit 1c37d63
```

Build a pushed branch that is not merged yet (put your own branch name after `origin/`):

```powershell
.\tools\build-android.ps1 -Commit origin/my-branch
```

Keep `origin/` in front. Plain `-Commit main` means the commit the build copy is on now, not the newest one on GitHub.

**Only copy to the phone:** there is no separate option. Run the same command again: if that commit already has an APK,
the script copies it to the phone and does not build. If it has more than one (after `-Force`), the newest is copied.

| Option | What it does |
|---|---|
| `-Commit <id>` | Builds that commit or `origin/<branch>` instead of the newest `main` |
| `-Force` | Builds again even if that commit already has an APK |
| `-MinFreeGB 0` | Skips the memory check. The PC may get very slow |
| `-Keep 5` | How many APKs to keep. It keeps twice as many logs |
| `-Root <folder>` | Uses another folder instead of `C:\UnityBuilds` |

### Where things are

| What | Where |
|---|---|
| Finished APKs | `C:\UnityBuilds\APKs` |
| One log per build, also for failed ones | `C:\UnityBuilds\APKs\logs` |
| Build copy. Never work in it: each build throws away changes there | `C:\UnityBuilds\FlagBandits` |
| The APK while it is being built | `C:\UnityBuilds\output` |
| APKs built by hand in Unity, not by this script | `Builds\` in the working project |

### When something goes wrong

| What you see | What to do |
|---|---|
| `Only X GB of memory is free` | Close Chrome, VS Code or Unity and run it again |
| `BUILD FAILED` with `error CS...` lines | The code does not compile. Fix it, push, merge, run again. The older APKs are still there |
| `BUILD FAILED` without a clear reason | Open the log path shown in the PowerShell window |
| `Another build is already running` | Wait for it to finish |
| `build.lock` is still there after a build | Normal, leave it. The lock is the open file, not the file itself, and Windows frees it when the script ends or crashes |
| `git rev-parse ... failed` | That commit is not pushed, or the id or branch name is wrong |
| `Missing ...PhotonAppSettings.asset` | Set the Photon App ID in Fusion Hub in the working project |
| `phone found, but allow USB debugging` | Unlock the phone, accept the question on its screen, run the command again |
| `no phone connected` | Check the cable, run the command again. The APK is already built |
| `INSTALL_FAILED_USER_RESTRICTED` | HyperOS blocks `adb install`. The script does not use it: tap the APK in File Manager instead |
| The phone refuses an older APK | Android blocks a lower version code. Uninstall the game first |

### Not built or not tested yet

- Step 4, building by itself after a merge (skips docs-only changes): written, **not switched on**. See `docs/launch/AUTO_BUILD_GUIDE.md`.
- Step 5, release signing key: guide in `docs/launch/SIGNING_KEY_GUIDE.md`, no key made yet. APKs use the Android debug key.
- Copying to a real phone: written, not tested.
- Installing a pipeline APK and connecting with Quick Play: not tested.
- Build time with new code: not measured.

## 1. The idea

A build pipeline is a script that does the same build steps every time, without anyone clicking in Unity.

Unity locks a project folder while it works in it. Building in the folder Rishi works in makes everything else wait
about 10 minutes. The pipeline uses a **second copy** of the project only for builds.

| Word | Meaning here |
|---|---|
| Trigger | What starts a build: a command, or later (step 4) a new commit on `main` |
| Build copy | A second clone of the repo that nobody edits |
| Artifact | The finished APK |
| Secret | Something that must not be on GitHub: Photon App ID, signing key |

## 2. Architecture

```mermaid
flowchart LR
  W[Working project] -->|push / merge| G[GitHub main]
  G -->|fetch| B[Build copy]
  S[Photon settings, private] -->|copy| B
  B -->|Unity batch mode| A[Finished APKs]
  A -->|adb push, if plugged in| P[Phone]
  B -->|log + notification| R[Rishi]
```

| Part | Where | Job |
|---|---|---|
| `tools/build-android.ps1` | in the repo | Runs all steps in order and stops at the first error |
| `tools/AndroidBuild.cs` | in the repo, outside `Assets` | Small method Unity runs: scenes, version, output path. The script copies it into the build copy, so the open editor never recompiles for it |
| Build copy | `C:\UnityBuilds\FlagBandits` | Own `Library` folder, so later builds are fast |
| Finished APKs | `C:\UnityBuilds\APKs` | `FlagBandits_<date>_<time>_<commit>.apk` + its log. Keeps the newest 5 |
| Windows Task Scheduler | PC | Runs the script every 10 minutes (step 4, not built) |

## 3. Flow of one build

1. **Lock.** If a build is already running, stop. Two at once would slow the PC and mix files.
2. **Anything new?** `git fetch`, then look for an APK of that commit in the APKs folder. If there is one, copy it to
   the phone and stop, unless `-Force` is used. A commit that only changes `docs/` is still built: skipping those is
   part of step 4.
3. **Memory.** Stop if less than 3 GB is free.
4. **Update** the build copy to exactly that commit (`git reset --hard`, `git clean`, `git lfs pull`). Unity's `Library`
   folder stays. This is safe only because nobody works in that folder. The script refuses a folder it did not create.
5. **Add private files.** Copy `PhotonAppSettings.asset` and its `.meta`, and `AndroidBuild.cs`. They come from the
   working project as it is now, not from the commit being built.
6. **Build** with `unity build --target Android --execute-method ...`, without a Unity window. The scenes are the ones
   enabled in Build Settings in that commit.
7. **Check.** Unity must report success. The APK must exist, be newer than the start time, open as a valid zip and
   contain the Android manifest and the game code.
8. **Deliver.** Rename it, copy it to the phone's Downloads if a phone is connected, delete the oldest APKs and logs.
9. **Report.** Windows notification: "APK ready", or "build failed" with the reason. The log path is only shown in the
   PowerShell window. Release the lock.

There is no notification when the commit was already built or another build is running, only text in the window.

If a build fails, the older APKs stay where they are.

**Going easy on the PC.** Two Unity editors are a lot for 16 GB of memory. The build runs at low priority on half the
processor cores, and refuses to start with less than 3 GB of memory free (`-MinFreeGB` changes that).

**Own temp folder.** The build uses `C:\UnityBuilds\temp`. In the normal temp folder Gradle failed with "Unable to
establish loopback connection" when the script was started from inside the Claude app.

## 4. Version numbers

- Android version code = number of commits in the history of the commit being built. On `main` it always goes up. An
  unmerged branch has its own count, so its APK can have the same or a higher code than one from `main`.
- Version name = `0.1.0 (1c37d63)`, so a tester can say which build they have.
- Photon matchmaking does not use this version (its own `AppVersion` is empty), so different builds can still meet.

## 5. Implementation steps (test after each one)

| Step | Work | Test | Tier |
|---|---|---|---|
| 1 | `AndroidBuild.cs` | Compiles, dry run lists both scenes | FAST |
| 2 | Clone the build copy, write the script, first build | APK installs and Quick Play connects while Unity stays open in the working project | FAST |
| 3 | Naming, versions, phone copy, notification, clean-up | Two builds in a row; pull the cable; break the code on purpose and see "Build failed" | FAST |
| 4 | Scheduled task that builds new commits by itself | Merge a small change and wait; a docs-only change must not build | FAST |
| 5 | Release signing key (before the Play Store) | A new APK updates the old one without uninstalling | STRONG |

## 6. Limits and risks

- Only **pushed** code is built, and without `-Commit` only code on `main`. Uncommitted changes are not in the APK.
- The first build is slow because Unity imports everything. Here the first run took about 27 minutes and then failed in
  Gradle (see "Own temp folder"). The next run reused its work and finished in 3.5 minutes. New code takes longer.
- Pipeline APKs have a higher version code than `Builds/FlagBandits-test.apk` (code 1). Android refuses to install the
  lower one over the higher one, so uninstall first when going back.
- The PC must be on, and it is slower during a build.
- **Every player in a test needs the same APK.** Builds with different network code may not work together.
- **Signing key:** test builds use a debug key. Losing the real key later can stop updates to the published game, so
  keep a backup outside the PC and never commit it.
- Another PC needs its own Photon settings, NDK path (see the 2026-12-29 log) and Unity 6000.3.29f1.

## 7. Stage 2: GitHub Actions (tag-triggered APK releases)

Workflow: [`.github/workflows/android-release.yml`](../../.github/workflows/android-release.yml), assisted by [`tools/CIPhotonSetup.cs`](../../tools/CIPhotonSetup.cs) (copied into `Assets/Editor/CI/` only during the CI job and cleaned up in an `if: always()` step).

**Triggers:**
- Push a version tag matching `v*` (for example `git tag v0.1.0` then `git push origin v0.1.0`) — builds `FlagBandits-<tag>.apk`, uploads a 14-day workflow artifact, and creates a GitHub Release with the `.apk` attached (tags containing `-`, such as `v0.1.0-rc1`, are marked prerelease).
- Manual `workflow_dispatch` (**Actions → Android Release APK → Run workflow**) with optional `release_tag` — builds and uploads the `.apk` as a workflow artifact without publishing a release.

**Key CI configuration (`game-ci/unity-builder@v4`, Unity `6000.3.29f1`):**
- `actions/checkout@v4` uses `fetch-depth: 0` (so `git rev-list --count HEAD` matches local `versionCode`) and `lfs: true` (so `.fbx`, textures, and audio in Git LFS are checked out).
- `containerRegistryImageVersion: 4` is pinned (`unityci/editor:ubuntu-6000.3.29f1-android-4`; the default `3` does not exist for Unity 6.3).
- `androidTargetSdkVersion: AndroidApiLevel35` overrides `ProjectSettings.asset`'s `0` (Auto), preventing `sdkmanager` failures.
- Post-build verification checks that `AndroidManifest.xml` and `lib/arm64-v8a/libil2cpp.so` exist inside the `.apk` (matching `tools/build-android.ps1`).

**Required GitHub Repository Secrets (`Settings → Secrets and variables → Actions`):**
- **Unity Personal (free) activation:** `UNITY_EMAIL`, `UNITY_PASSWORD`, and `UNITY_LICENSE` (`.ulf` manual activation XML). APKs use Unity's debug keystore for GitHub Release sideloading (no Play Store keystore needed).
- **Photon Fusion (`PhotonAppSettings.asset` is gitignored):** `PHOTON_APP_SETTINGS_B64` (base64 of `Assets/Photon/Fusion/Resources/PhotonAppSettings.asset`, optionally with `PHOTON_APP_SETTINGS_META_B64`), or fallback `PHOTON_FUSION_APP_ID` + optional `PHOTON_REGION`.

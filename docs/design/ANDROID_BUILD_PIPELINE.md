# Automatic Android build pipeline

Status: **steps 1 to 3 built and tested** (2026-12-31), except copying to a real phone. Step 4 (build by itself) and
step 5 (signing key) are not built. Stage 2 (GitHub) is optional, later.

## 1. The idea

A build pipeline is a script that does the same build steps every time, without anyone clicking in Unity.

Unity locks a project folder while it works in it. Today the APK is built in the folder Rishi works in, so
everything else waits about 10 minutes. The pipeline uses a **second copy** of the project only for builds.

| Word | Meaning here |
|---|---|
| Trigger | What starts a build: a command, or a new commit on `main` |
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
| Windows Task Scheduler | PC | Runs the script every 10 minutes (step 4 only) |

## 3. Flow of one build

1. **Lock.** If a build is already running, stop. Two at once would slow the PC and mix files.
2. **Anything new?** Compare the newest commit on `main` with the last one built. Same commit, or only files in
   `docs/` changed: stop.
3. **Update** the build copy to exactly that commit (`git fetch`, `git reset --hard`, `git lfs pull`). This is safe
   only because nobody works in that folder. The script refuses to run on the working project.
4. **Add secrets.** Copy `PhotonAppSettings.asset` and its `.meta` from the working project, and `AndroidBuild.cs`.
5. **Build** with `unity build --target Android --execute-method ...` in the background.
6. **Check.** The build must report success and the APK must exist, be newer than the start time and open as a valid zip.
7. **Deliver.** Rename it, copy it to the phone's Downloads if a phone is connected, delete the oldest APKs.
8. **Report.** Windows notification: "APK ready" or "Build failed" with the log path. Release the lock.

If a build fails, the last good APK stays where it is.

**Going easy on the PC.** Two Unity editors are a lot for 16 GB of memory. The build runs at low priority on half the
processor cores, and refuses to start with less than 3 GB of memory free (`-MinFreeGB` changes that).

**Own temp folder.** The build uses `C:\UnityBuilds\temp`. In the normal temp folder Gradle failed with "Unable to
establish loopback connection" when the script was started from inside the Claude app.

## How to use it

```powershell
.\tools\build-android.ps1
```

Run it from the project folder. APKs land in `C:\UnityBuilds\APKs`. Add `-Force` to build the same commit again, or
`-Commit <id>` for one specific commit. If that commit already has an APK, the script only copies it to the phone.

## 4. Version numbers

- Android version code = number of commits on `main`, so it always goes up.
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

- Only **pushed** code is built. Uncommitted changes are not in the APK.
- The first build is slow because Unity imports everything (about 27 minutes here). A repeat with no code changes took
  3.5 minutes; new code takes longer.
- Pipeline APKs have a higher version code than `Builds/FlagBandits-test.apk` (code 1). Android refuses to install the
  lower one over the higher one, so uninstall first when going back.
- The PC must be on, and it is slower during a build.
- **Every player in a test needs the same APK.** Builds with different network code may not work together.
- **Signing key:** test builds use a debug key. Losing the real key later can stop updates to the published game, so
  keep a backup outside the PC and never commit it.
- Another PC needs its own Photon settings, NDK path (see the 2026-12-29 log) and Unity 6000.3.29f1.

## 7. Stage 2: GitHub Actions (later, optional)

`unity ci init --target Android` can write the workflow. Same flow, but on GitHub's computers. It needs:

- A Unity **licence serial** (the generated workflow states that a Personal licence cannot be activated with its service account).
- A Unity service account, the Photon settings and the signing key stored as GitHub secrets.
- `lfs: true` on the checkout step. The generated file leaves it out, and textures and models would be missing.

Worth it when more than one person merges code, or when builds must run while the PC is off.

# Android builds on GitHub

GitHub builds the APK on its own computers when you push a version tag, and publishes it as a download.
Akshay built this on 2027-01-02. The build on your own PC is explained in [ANDROID_BUILD_PIPELINE.md](ANDROID_BUILD_PIPELINE.md).

Status: the first version **ran once and worked** (tag `v0.1.0`, 2027-01-02, 20 minutes). Since then the workflow was
changed: pinned actions, a new cache, an optional fixed test key. **The changed version has never run**, because that
needs a push. See "Safe first run".

## Quick guide

### Who does what

**You or Akshay:**

1. Merge the work into `main` and push it.
2. Start a test build by hand on `main` (optional, but it finds problems early and makes the next build faster).
3. Push a version tag.
4. Wait about 20 minutes.
5. Send the download link of the release to the testers.
6. Every phone in a test needs the same APK.

**GitHub:** everything from getting the code to the finished download page. Your PC can be off.

### Make a version

Run this in the project folder. It puts the tag on the newest `main` on GitHub, whatever branch you are on. Use your own
number instead of `v0.2.0`.

```powershell
git fetch origin
```

```powershell
git tag v0.2.0 origin/main
```

```powershell
git push origin v0.2.0
```

A tag with a `-`, for example `v0.2.0-test1`, is marked as "Pre-release". A tag can be used only once.

### Make a test build without a release

1. Open [the repository](https://github.com/Rishibalani3/Flag-Bandits) and sign in.
2. Click **Actions** at the top, then **Android Release APK** on the left.
3. Click **Run workflow** on the right.
4. Choose the branch. It must already be on GitHub. Leave the tag field empty.
5. Click the green **Run workflow** button.
6. When it is finished, open the run and scroll down to **Artifacts**. The download is a `.zip` with the APK inside.

### Where things are

| What | Where on github.com |
|---|---|
| Running and finished builds, with logs | **Actions** |
| Published APKs, for everyone | [**Releases**](https://github.com/Rishibalani3/Flag-Bandits/releases), on the right of the start page |
| APKs of test builds, 14 days | **Actions** > the run > **Artifacts**. You must be signed in |
| Passwords and keys | **Settings > Secrets and variables > Actions**. You can replace a value, but never read it again |
| Saved Library | **Actions > Caches** |
| The workflow itself | [`.github/workflows/android-release.yml`](../../.github/workflows/android-release.yml) |

### When something goes wrong

Open the failed run, click the job, then the step with the red cross.

| What you see | What to do |
|---|---|
| `Missing UNITY_...` or `Missing Photon...` | A secret is missing. See section 6 |
| `ANDROID_DEBUG_KEYSTORE_B64 is not a base64 text...` | The key secret was copied wrong. Do "Set the fixed test key" again |
| The build step fails with `error CS...` | The code does not compile. Fix it, push, use a new tag |
| `There was an error while trying to activate the Unity license` | Wrong Unity password, or Unity did not accept the licence. Whose account it is: try to sign in at unity.com, then set the three Unity secrets again |
| The build broke after a cache was used | Delete the entries under **Actions > Caches** and run it again. Nothing is lost, it only takes longer |
| `Library is not cached: ...` | Only a warning, the APK is fine. Read which value was found and tell the AI |
| `No ANDROID_DEBUG_KEYSTORE_B64 secret` | Only a warning. This APK cannot be installed over an older one |
| The run failed for no clear reason | **Re-run jobs** at the top right of the run |
| No **Run workflow** button | You are not signed in, or your account may not write to this repository |
| The phone says the app is not installed | The old app has another key or a higher version code. Uninstall it first. This deletes its settings and local progress |
| Wrong tag pushed | Delete the release on its page, then `git push origin --delete v0.2.0` and `git tag -d v0.2.0`. Use a new number |

In the first run GitHub showed two red lines, `Asset file already exists` for two Photon files, and the build still
succeeded. Probably Fusion wants to create its settings before Unity has seen them. Not looked into.

### Set the fixed test key (once, Rishi)

Without it, Unity makes a new key in every GitHub build, and Android refuses to install one over the other. With it,
GitHub's APKs and the APKs from Rishi's PC replace each other. This is the **test key**. The Play Store key is a
different one and never goes here: see [SIGNING_KEY_GUIDE.md](../launch/SIGNING_KEY_GUIDE.md).

Do it on Rishi's PC, because the key there signed all APKs that are on the phones now. Don't send the key or the copied
text to anyone, also not to an AI.

1. Check that it is the right key:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe" -list -v -keystore "$env:USERPROFILE\.android\debug.keystore" -storepass android | Select-String "SHA256:"
```

   The line must start with `77:F2:7F:85` and end with `56:F9:EE`. This number is public, it is in every APK.

2. Copy the key as text. You see nothing, it is only in the clipboard:

```powershell
[Convert]::ToBase64String([IO.File]::ReadAllBytes("$env:USERPROFILE\.android\debug.keystore")) | Set-Clipboard
```

3. On GitHub: **Settings > Secrets and variables > Actions > New repository secret**.
4. Name: `ANDROID_DEBUG_KEYSTORE_B64`. Click into **Secret**, press Ctrl+V, click **Add secret**.
5. Copy some other text, so that the key leaves the clipboard. If you use the clipboard history (Windows key + V), delete it there too.
6. Keep a copy of `debug.keystore` in your password manager. GitHub never shows a secret again.

The phones that have `v0.1.0` must uninstall it once: its key is gone.

### Safe first run of the changed workflow

1. Push the branch with the new workflow (not `main`, no tag). The repository is public, so everyone can see that branch.
2. Do "Make a test build without a release" and choose that branch. Nothing is published this way.
3. Look at the steps: **Check the fixed test key** is green, **Build Android APK** is green, and **Verify and package APK**
   says `Signed with the fixed test key` (only if you set the secret).
4. Install the APK from **Artifacts** on a phone and start Quick Play.
5. Only then merge into `main`. Run it once by hand on `main`. The last two steps now run, and **Actions > Caches** shows
   an entry for `main`.
6. Push a tag. **Restore Unity Library from the cache** should say that a cache was restored.

### Not tested yet

- The whole changed workflow on GitHub.
- Whether Unity accepts the fixed key there. The workflow checks the finished APK and stops if the key is wrong.
- How much time the cache saves.
- Installing a GitHub APK over a local one on a real phone.

Tested on the PC with made-up values: the key step, the APK check, the search for private values, and the file with two
checking tools (actionlint and shellcheck).

## 1. The idea

GitHub can run a list of commands on a fresh computer when something happens in the repository. The list is a file in
the repository. Here it does what you would do by hand: get the code, open Unity, build, check, upload.

The computer is new for every run and is deleted afterwards. So everything that is not in the repository must be brought
along each time: Unity itself, its licence, the Photon settings, the key.

| Word | Meaning |
|---|---|
| Workflow | The file with the list of steps, and what starts it |
| Runner | The computer at GitHub that does the work. It is deleted after the run |
| Action | A finished step that somebody else wrote, for example "get the code" |
| Tag | A fixed name for one commit, for example `v0.2.0`. It starts the build |
| Secret | A hidden value in the settings of the repository. Steps can use it, people cannot read it again |
| Artifact | A file that a run keeps for you, here for 14 days |
| Release | A public download page for one tag |
| Cache | Saved files that make the next run faster. If it is missing, the build is only slower |

## 2. Architecture

```mermaid
flowchart LR
  Y["You: push a tag"] --> G[GitHub repository]
  H["You: Run workflow"] --> G
  G -->|starts| R["Runner, new for each run"]
  S[Secrets] --> R
  C[Library cache of main] -->|read| R
  R -->|only runs on main save it| C
  U[Unity image from GameCI] --> R
  R -->|always| A["Artifact, 14 days"]
  R -->|only for a tag| L[Release with APK]
  L -->|download link| P[Phone]
```

| Part | Where | Job |
|---|---|---|
| `android-release.yml` | `.github/workflows/` | The list of steps |
| `CIPhotonSetup.cs` | `tools/`, outside `Assets` | Runs inside Unity before the build. Puts the Photon App ID in and stops the build if it is empty |
| GameCI unity-builder | [game.ci](https://game.ci/docs/github/builder) | Starts Unity in a container (a closed box with Linux and Unity), signs in, builds, gives the licence back |

## 3. Flow of one build, from the tag to the phone

1. You push the tag `v0.2.0`.
2. GitHub sees that it starts with `v` and starts a new runner.
3. The runner gets the code of exactly that commit and checks that all secrets are there.
4. It makes space, gets the saved Library if there is one, and puts the Photon settings in.
5. Unity starts, signs in, imports the files, builds the APK and gives the licence back.
6. The private files are deleted. The APK is checked.
7. The APK is uploaded: as an artifact, and as a release for a tag.
8. The tester opens the release page on the phone, downloads the APK and taps it. Android asks once to allow installing from this source.

In the first run, step 5 took 17.5 of the 20 minutes.

## 4. Version numbers

- **Version name** = the tag without the `v`, so `v0.2.0` becomes `0.2.0`. A run by hand gets `0.1.0-dev.<commit>`.
- **Version code** = number of commits in the history, the same rule as on the PC. Android only installs the same or a
  higher code. `v0.1.0` has 82. The local test APK of 2027-01-02 (`2cd106b`) has 178, because its branch has more commits.
- Photon does not know this version: see section 8.

## 5. Every step of the workflow file

**The top of the file**

| Part | What it does | Why |
|---|---|---|
| `on: push: tags: 'v*'` | Starts for each pushed tag that begins with `v` | A version is made on purpose, not with every push |
| `on: workflow_dispatch` | Adds the **Run workflow** button | Test builds without a release |
| `permissions: contents: write` | The run may write to this repository | Needed to create the release |
| `concurrency` | Two runs for the same tag or branch wait for each other | They would overwrite each other's result |
| `runs-on: ubuntu-latest` | A Linux computer | Free for public repositories, and GameCI's Android image runs on Linux |
| `timeout-minutes: 60` | Stops after an hour | A stuck build must not run for hours |

**The steps**

| # | Step | What it does | Why |
|---|---|---|---|
| 1 | Checkout repository | Gets the code, all history and the large files (Git LFS) | The history is needed to count commits. Without LFS, models and textures would be missing |
| 2 | Validate secrets and resolve release metadata | Checks that the secrets are not empty. Works out the version and the file name | A missing secret stops the run in seconds, not after 20 minutes |
| 3 | Check the fixed test key | Opens the key from the secret and notes its public fingerprint. Without the secret it only warns | A wrong key is found before the long build |
| 4 | Free disk space on runner | Deletes programs we don't need | The runner has 14 GB promised, and Unity's image alone is almost 9 GB packed |
| 5 | Restore Unity Library from the cache | Gets the imported files of an earlier build on `main` | Importing everything again takes minutes |
| 6 | Inject gitignored Photon Fusion config & CI guard | Writes the Photon settings from the secret and copies `CIPhotonSetup.cs` into the project | Both are not in the normal project, on purpose |
| 7 | Build Android APK | GameCI starts Unity `6000.3.29f1`, signs in, and builds the scenes that are enabled in Build Settings | This is the real work. Image version `4` is fixed because version 3 does not exist for Unity 6.3. Android 35 is fixed because "Auto" breaks GameCI's setup |
| 8 | Clean up temporary secret files | Deletes the Photon settings, the helper and the key. Runs also after a failed build | Later steps must not upload them by accident |
| 9 | Verify and package APK | The APK must exist and contain the manifest and the game code. With the secret set, it must be signed with the fixed key. Then it gets its final name | A broken APK must not reach the testers |
| 10 | Upload APK build artifact | Keeps the APK for 14 days in the run | So you get it from test builds too |
| 11 | Create GitHub Release and attach APK | Only for a tag: makes the download page and lists the changes | The link for the testers |
| 12 | Remove private data from Library before caching | Only on `main`: deletes two folders with finished game data and searches the rest for private values | See "About the cache" |
| 13 | Save Unity Library to the cache | Only on `main`, and only if step 12 found nothing | The next build starts from it |

**About the cache.** GitHub keeps caches apart. A run can read the caches of its own tag or branch, and those of `main`.
The old workflow saved 2.5 GB in the run for `v0.1.0`, and no other tag could ever read it. Now only runs on `main` save
one, and every run can read it. GitHub deletes a cache after 7 days without use. So the good order is: **run it by hand
on `main`, then push the tag.** Without that, everything still works, just slower.

Everyone who can read this repository can also read the caches of `main`. On Rishi's PC the Photon App ID was in two
folders of `Library` (`Bee` and `PlayerDataCache`). The rest was clean; only the downloaded packages were not searched
there. Both folders are deleted before saving. Unity makes them again. The Unity licence and password are not stored in `Library`. Step 12 searches for all of
them every time, and saves nothing if it finds one.

On Rishi's PC, importing took 8 minutes of the first build. That is about what the cache can save. Compiling the code
still happens each time.

**About the pinned actions.** An action can be changed by its owner at any time if you only write `@v4`. These actions
run on the same computer as the Unity password. So the file names one exact commit, and the version behind `#` is only
for people.

## 6. Secrets

Set them under **Settings > Secrets and variables > Actions**. Rishi (owner) and Akshay (collaborator) can both do that.
Never write a value in a chat, a document or a commit.

| Name | What it is for | Who sets it | Needed? |
|---|---|---|---|
| `UNITY_EMAIL` | Sign-in to Unity | The person whose Unity account it is | Yes |
| `UNITY_PASSWORD` | Sign-in to Unity | The same person | Yes |
| `UNITY_LICENSE` | Text of the licence file `Unity_lic.ulf` from that person's PC. GameCI explains [where it is](https://game.ci/docs/github/activation) | The same person | Yes |
| `PHOTON_APP_SETTINGS_B64` | The whole Photon settings file as text | Rishi | One of these two |
| `PHOTON_FUSION_APP_ID` | Only the Photon App ID | Rishi | One of these two |
| `PHOTON_APP_SETTINGS_META_B64` | Unity's small extra file for the settings file | Rishi | No |
| `PHOTON_REGION` | Region, only used with `PHOTON_FUSION_APP_ID`. Without it: `in` | Rishi | No. The game sets its own region in `RoomSettings.asset` |
| `ANDROID_DEBUG_KEYSTORE_B64` | The fixed test key | Rishi, see "Set the fixed test key" | No |

`GITHUB_TOKEN` also appears in the file. GitHub makes it by itself for each run, and it stops working afterwards.

The Photon App ID is not really secret: it is in every APK, and anyone who has the APK can find it. We keep it out of the
code so that it is not copied by accident.

## 7. Limits, costs and risks

**Costs.** Checked on 2027-01-02: [Actions](https://docs.github.com/en/billing/concepts/product-billing/github-actions),
[Git LFS](https://docs.github.com/en/billing/concepts/product-billing/git-lfs).

| | Public (now) | Private (free account) |
|---|---|---|
| Build time | Free | 12 USD per month included, 0.006 USD per minute: at most 2,000 minutes, so 100 builds of 20 minutes |
| Speed | 4 processor cores, 16 GB memory | 2 cores, 8 GB. Slower, so fewer builds. Not tested |
| Kept APKs (artifacts) | Free | 500 MB together, about 11 APKs |
| Cache | 10 GB | 10 GB |
| Git LFS downloads | 10 GiB per month | The same. Each build uses less than 1 MB now |

**Risks**

- **Public repository.** Everyone can see the code, the run logs and the releases. GitHub hides secret values in logs, but
  does not promise it for every form of a value. Strangers cannot start this workflow: it only reacts to tags and the button.
- **Write access is trust.** Everyone who may push can change the workflow and read the secrets with it. Only give write
  access to people you would give the Unity password.
- **The Unity image is not pinned.** It comes from Docker Hub by name, and the Unity password is used inside it. It can be
  pinned too (`customImage` with a `sha256` number), but then each Unity update needs a new number by hand. Not done.
- **Old action versions.** GitHub warned in the first run that the actions were made for Node.js 20, and ran them on
  Node.js 24. It worked. Move to newer versions one day, see section 10.
- **Going private** hides the code, the history and the old licence request file. But testers then need a GitHub account
  with access to open a release. Send them the APK another way.
- **Every player in a test needs the same APK.** See section 8.
- These are test APKs. They cannot go to Google Play.

**The Unity licence request file.** `Unity_v6000.3.29f1.alf` was in the repository since commit `eb5355f`. It is
deleted now and cannot be added again by accident. **It stays visible in the old history and in the tag `v0.1.0`.**

- It holds: computer name, Windows user name, machine ids, Windows version, processor and memory of one PC.
- It does not hold a password, an email address or a licence. Nobody can sign in or use your Unity with it.
- So it is a privacy problem, not an open door. The names could help someone to write a believable fake message.
- You can: leave it, or make the repository private (**Settings > General > Danger Zone > Change visibility**, only Rishi
  as the owner can), which hides it from strangers. Nobody had made a fork (a public copy) on 2027-01-02.
- Removing it from the history is possible, but it changes the ids of all later commits and breaks every copy and
  worktree. GitHub [advises it only for data that cannot be changed](https://docs.github.com/en/authentication/keeping-your-account-and-data-secure/removing-sensitive-data-from-a-repository),
  and old copies can still exist. Not recommended here.
- A `.ulf` file would be worse: it is the licence itself. If one ever gets onto GitHub, sign out in Unity Hub and change the password.

## 8. Open: different versions can meet in Quick Play (proposal, not built)

**The problem.** `v0.1.0` and the newer test APKs use the same Photon App ID, the same region and an empty version name
(`AppVersion`). For Photon they are the same game, so they can land in one Quick Play room. The newer version
sends other data, so things can break there in strange ways.

**What Photon offers.** Photon [keeps players with different version names apart](https://doc.photonengine.com/fusion/current/reference/glossary).
But its page also says that the number of names at the same time is limited, without saying how many. On 2027-01-02 it
refused every new name after about five
(`PROGRESS.md`, Known Problems). So one name per APK or per tag is not possible.

**Proposal: a small network number that changes rarely.**

1. Add a field `networkVersion` to `RoomSettings.asset`, for example `net-2`.
2. `RoomManager` and `NetworkBootstrap` already copy the Photon settings before they connect. There they also set
   `AppVersion` to this value, but only if it is empty, so that the `dev-...` names of the parallel sessions keep working.
3. Raise the number **only** when old and new versions cannot play together: new synced data, network prefabs or messages.
   Not for a new map colour or a bug fix.
4. Show it in the menu next to the version, so that two testers can compare it.

`v0.1.0` has the empty name, so it is separated at once. Test a new number on the day you introduce it. If Photon refuses
it, go back to the old one.

**If Photon still refuses:** use the number as a filter of our own, in the names of the Quick Play rooms and as a session
property. That needs no new Photon name, but more code and tests. Private room codes would need it too.

Until then: uninstall `v0.1.0`, and give everyone in a test the same APK.

## 9. GitHub or your PC?

**The rule: a version for other people comes from GitHub, with a tag. A quick APK for yourself comes from your PC.**

| | GitHub (this guide) | PC ([`build-android.ps1`](ANDROID_BUILD_PIPELINE.md)) |
|---|---|---|
| Starts with | A tag, or the button | A command. Optional by itself for every change on `main`: [AUTO_BUILD_GUIDE.md](../launch/AUTO_BUILD_GUIDE.md), not switched on |
| Time | 20 minutes measured, less with a cache | 3.5 to 12 minutes measured after the first build |
| Your PC | Can be off | Must be on, slower during the build, 3 GB memory free |
| Who can start it | Everyone with write access | Only who has the PC |
| Result | Download link for everyone | File in `C:\UnityBuilds\APKs`, copy to a plugged-in phone |
| File name | `FlagBandits-v0.2.0.apk` | `FlagBandits_<date>_<time>_<commit>.apk` |
| Version name | `0.2.0` | `0.1.0 (1c37d63)` |
| Photon settings | From a secret | From the working project |
| Key | New in every run, or the fixed test key if the secret is set | Debug key of that PC, always the same |
| Old builds | Releases stay until you delete them | The newest 5 |
| If GitHub or the internet is down | Does not work | Works only for commits it already has |

## 10. How do I change it?

Change the file on a branch, push the branch, and start it by hand on that branch. Merge when it worked.

**Example 1: build by itself after every merge into `main`.** This also keeps the cache fresh. Add it under `push:`,
at the same depth as `tags:`:

```yaml
    branches:
      - main
    paths:
      - 'Assets/**'
      - 'Packages/**'
      - 'ProjectSettings/**'
```

`paths` skips changes that only touch documents. It does not apply to tags. Free while the repository is public. No release is made, only an artifact.

**Example 2: a new Unity version.** The workflow reads the version from `ProjectSettings/ProjectVersion.txt`, so you
change nothing for it. But check first that GameCI has an image for that version on
[Docker Hub](https://hub.docker.com/r/unityci/editor/tags): search for `ubuntu-<version>-android-4`. If the last number
is another one, change `containerRegistryImageVersion`.

**Example 3: update a pinned action.** Read its release notes first. Then ask GitHub for the commit of the new version:

```powershell
git ls-remote https://github.com/actions/checkout "refs/tags/v4.4.0*"
```

Put the long id behind the `@` and the version behind the `#`. If two lines come back, take the one that ends with `^{}`.
`actions/cache` is used twice: change both. Update one action at a time. A new first number (v4 to v5) can change how it works.

## Sources

Checked on 2027-01-02.

- GitHub: [cache rules](https://docs.github.com/en/actions/reference/workflows-and-actions/dependency-caching),
  [pinning actions](https://docs.github.com/en/actions/reference/security/secure-use),
  [secrets](https://docs.github.com/en/actions/concepts/security/secrets),
  [start by hand](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/manually-run-a-workflow),
  [runner sizes](https://docs.github.com/en/actions/reference/runners/github-hosted-runners),
  [public or private](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/managing-repository-settings/setting-repository-visibility)
- GameCI: [licence](https://game.ci/docs/github/activation), [build options and cache](https://game.ci/docs/github/builder)
- Unity: [licence request file](https://docs.unity.com/en-us/engine/6000.7/manual/get-started/install-and-upgrade/licenses-and-activation/manual-license-activation/manual-activation-cmd-win),
  [keystore](https://docs.unity3d.com/6000.3/Documentation/Manual/android-keystore-load.html)

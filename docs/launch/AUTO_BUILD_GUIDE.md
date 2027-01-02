# Automatic APK builds: your guide

This is step 4 of `docs/design/ANDROID_BUILD_PIPELINE.md`. **It is not switched on.** You decide.

## Do you still need it?

Since 2027-01-02 GitHub can build APKs too ([guide](../design/GITHUB_BUILD_GUIDE.md)). GitHub builds only when you
push a version tag or press **Run workflow**. It does not build every merge.

| You want | Use |
| --- | --- |
| A version for other people, with a download link | GitHub: push a tag. You don't need this task |
| An APK of every change on `main`, without a tag and without thinking of it | This task |
| The newest APK already on the phone that is plugged into your PC | This task |
| A build while your PC is off | GitHub |

If tagged versions are enough, **leave this task off**. It costs memory and time on your PC. Both can also run side by
side: they do not know of each other and use different folders.

## What it does

`tools/watch-main.ps1` checks GitHub's `main`. Windows runs it every 10 minutes.

- New code: it builds the APK with `tools/build-android.ps1`.
- Only documents changed (`docs/` or `.md` files): no build.
- It never runs twice at once.
- It takes one of the two Unity slots first. No free slot, or less than 3 GB free memory: it tries again later.
- A build that fails inside Unity is not repeated until `main` changes. A build that fails before Unity starts is tried 3 times.

## Before you switch it on

- [ ] Your main project folder is on a branch that has `tools/watch-main.ps1`. The task uses the scripts and the Photon settings of that folder.
- [ ] Run it from the main folder, not from a `.claude\worktrees` copy. The script refuses, because a copy could not meet other players.

## 1. Try it without building

In PowerShell, in the main project folder:

```powershell
.\tools\watch-main.ps1 -DryRun
```

It says `would BUILD` or `would SKIP` and why. It builds nothing and saves nothing.

## 2. Switch it on

Same window, same folder. Paste all of it:

```powershell
$script = (Resolve-Path .\tools\watch-main.ps1).Path
$action = New-ScheduledTaskAction -Execute "$env:SystemRoot\System32\conhost.exe" -Argument "--headless powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$script`""
$trigger = New-ScheduledTaskTrigger -Once -At (Get-Date) -RepetitionInterval (New-TimeSpan -Minutes 10)
$settings = New-ScheduledTaskSettingsSet -MultipleInstances IgnoreNew -ExecutionTimeLimit (New-TimeSpan -Hours 3) -StartWhenAvailable
Register-ScheduledTask -TaskName 'FlagBandits auto build' -Action $action -Trigger $trigger -Settings $settings -Description 'Builds the Android APK when main has new code'
```

No window opens when it runs. If Windows says "Access is denied", open PowerShell as administrator and try again. **[CHECK]**

## 3. Look, pause, remove

What happened lately:

```powershell
Get-Content C:\UnityBuilds\watch.log -Tail 10
```

When it last ran:

```powershell
Get-ScheduledTaskInfo -TaskName 'FlagBandits auto build'
```

Pause it:

```powershell
Disable-ScheduledTask -TaskName 'FlagBandits auto build'
```

Start it again:

```powershell
Enable-ScheduledTask -TaskName 'FlagBandits auto build'
```

Remove it:

```powershell
Unregister-ScheduledTask -TaskName 'FlagBandits auto build' -Confirm:$false
```

## What the log says

| Line | Meaning | Your job |
| --- | --- | --- |
| `building` / `built` | It works. The APK is in `C:\UnityBuilds\APKs`. | None |
| `skipped: only documents changed` | Nothing new to play. | None |
| `waits: ...` | No Unity slot, little memory, or another build runs. | None, or close big programs |
| `BUILD FAILED, see ...` | Unity could not build this code. | Show the log file to the AI |
| `did not build (try 1 of 3)` | Something stopped it before Unity. | Look at `C:\UnityBuilds\watch-last-build.txt` |
| `Could not check: git fetch ...` | No internet, or GitHub wants a new sign-in. | Run `git fetch` once by hand |

To build the same code again:

```powershell
.\tools\build-android.ps1 -Force
```

## Limits

- It only runs while the PC is on and you are logged in. On battery it does not start.
- The APKs are test builds with the test key. **They cannot go to Google Play** (see `SIGNING_KEY_GUIDE.md`).
- The build copies the APK to a phone only if one is connected.

## What was tested, and what was not

Tested on 2027-01-02, with no real build:

- 40 checks with a stand-in GitHub, a stand-in build and a stand-in slot script: first run, no change, documents only, code change, failed build, retries, two checks at once, no free slot, no internet.
- A dry run against the real GitHub: newest `main` already had an APK, so it would skip.
- The way the task starts PowerShell without a window.

**Not tested:** a real build started by the watcher, and the scheduled task itself (it was not registered). After you switch it on, watch the log after the next code change on `main`.

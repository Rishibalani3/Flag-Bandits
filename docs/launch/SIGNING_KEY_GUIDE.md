# Release signing key: your guide

Checked on 2027-01-02. **[CHECK]** means: not confirmed, look before you rely on it.

You do this alone. **Never give the key file or its passwords to anyone: not in a chat, not to an AI, not by email, not in Git.**

## Words

| Word | Meaning |
| --- | --- |
| Signing key | A secret that proves an update comes from you. |
| Keystore | The file that holds the key. |
| Upload key | **Yours.** You sign the file you send to Google with it. |
| App signing key | **Google's.** Google signs the app that players download with it (Play App Signing). |
| AAB | The file type Google Play wants. Your test builds are APKs. |

You only make the upload key. If you lose it, Google can replace it. [Play App Signing](https://support.google.com/googleplay/android-developer/answer/9842756)

## 1. Before you start

1. Make the folder `C:\Keys`. It must be **outside** the project folder.
2. In a password manager, make two new long passwords: "keystore" and "upload key". Use English letters, numbers and symbols only.

## 2. Make the key in Unity

Source: Unity's pages [create a keystore](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/android/getting-started/keystore/create) and [add a key](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/android/getting-started/keystore/add-keys).

1. Open your project in Unity.
2. **Edit > Project Settings > Player**, the **Android** tab, **Publishing Settings**.
3. Click **Keystore Manager**.
4. Top left: **Keystore > Create New > Anywhere**.
5. In the save window go to `C:\Keys` (not the project folder). Name the file `flagbandits-upload`.
6. Type the keystore password in **Password** and again in **Confirm password**.
7. Under **New Key Values**:

| Field | What to type |
| --- | --- |
| Alias | `upload` |
| Password, Confirm password | The upload key password |
| Validity (years) | `50` (Unity's default) |
| First and Last Name | Your name or your developer name |
| Organizational Unit, Organization | Can stay empty |
| City or Locality, State or Province | Can stay empty |
| Country Code | `IN` |

Anyone who gets a file signed with this key can read these details. Do not type an address or phone number.

8. Click **Add key**. If it is grey, the text next to it says why.
9. Unity asks whether to use this as the project keystore. Choose **Yes**.

## 3. Back it up, the same day

- [ ] Copy `C:\Keys\flagbandits-upload.keystore` to two other places, for example a USB stick and your private cloud drive.
- [ ] In the password manager, save both passwords, the alias `upload` and where the copies are.

## 4. Check the key

Run this in your own PowerShell window. Type the keystore password when it asks. Do not put the password in the command.

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe" -list -v -keystore C:\Keys\flagbandits-upload.keystore
```

Look for:

- `Alias name: upload`
- A **Valid from ... until** date far after 22 October 2033 (Google's minimum). [Android: sign your app](https://developer.android.com/studio/publish/app-signing)
- `2048-bit RSA key` or bigger

## 5. Build the file for Google Play

Do this each time you upload a new version.

1. Get the newest `main`, as you normally do. Nothing should be half-finished in the project folder.
2. Find the version number:

```powershell
git fetch; git rev-list --count origin/main
```

3. In Unity, **Project Settings > Player > Android > Other Settings**: put that number in **Bundle Version Code**. It must be higher than your last upload. Put the version players see, for example `0.1.0`, in **Version** (near the top).
4. **Publishing Settings**: tick **Custom Keystore**, choose your file, type the keystore password, pick the alias `upload`, type the key password. Unity does not save passwords, so you type them again after each Unity restart. **[CHECK]** the exact labels in your editor.
5. **File > Build Profiles > Android**. Tick **Build App Bundle (Google Play)**. **Development Build** must be off.
6. Click **Build**. Save as `C:\UnityBuilds\release\FlagBandits_<number>.aab`.
7. Untick **Custom Keystore** again, so that everyday builds keep using the test key.

**Before your next commit:** Unity now has the keystore path in `ProjectSettings/ProjectSettings.asset`. Look at it:

```powershell
git diff ProjectSettings/ProjectSettings.asset
```

Do not commit the keystore lines. If the file has nothing else you want to keep, undo it:

```powershell
git restore ProjectSettings/ProjectSettings.asset
```

The automatic APK builds ignore your release key. `tools/AndroidBuild.cs` switches it off.

## 6. First upload

1. In Play Console, make the internal test release ([checklist](PLAY_STORE_CHECKLIST.md), part D).
2. At Play App Signing, keep **Google generates the app signing key** (the recommended choice). **[CHECK]** the wording.
3. Upload the `.aab`. The key that signed it becomes your upload key.
4. Testers who installed an APK by hand must **uninstall it once**. Its key is different, so Play cannot update it.
5. After your second upload, check that the phone updates from Play without uninstalling.

## If something goes wrong

| What happened | What to do |
| --- | --- |
| Lost or leaked key **before** the first upload | Delete it and make a new one. |
| Lost password, lost file, or leaked key **after** the first upload | Make a new keystore (parts 1 to 4). Export its certificate (below). Ask Google for an **upload key reset** in Play Console. |

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe" -export -rfc -keystore C:\Keys\NEW-FILE.keystore -alias upload -file C:\Keys\upload_certificate.pem
```

The `.pem` file is not secret. The keystore is.

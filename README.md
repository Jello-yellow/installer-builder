# Installer Builder

Turn any folder into one Windows setup file (`.exe`).

**[Download InstallerBuilder.exe](https://github.com/Jello-yellow/installer-builder/releases/latest/download/InstallerBuilder.exe)** — 419 KB, no install needed. You can also take the file from the [repository](https://github.com/Jello-yellow/installer-builder/blob/main/InstallerBuilder.exe).

![The Installer Builder window](screenshot.png)

Works on Windows 7, 8, 10 and 11. It needs .NET Framework 4, which is already on Windows 10 and 11.

SHA-256 of `InstallerBuilder.exe`: `42532fe453658dace339aa420067fe2d6137b3edef57f5e4a30ea7dc1bfde402`

## What you can do

- Put any folder into one setup `.exe`. All files and subfolders go in.
- Choose the file that the Desktop shortcut must open. The shortcut uses your `.ico` icon.
- Choose the icon of the setup file.
- Add a disclaimer window with text and a picture. The user must tick a box to continue.
- Add the app to Windows **Apps & features**, with a name and a version.
- Uninstall: removes the installed files, the Desktop shortcut and the Apps & features entry.
- Sign the setup with a `.pfx` certificate and its password.

## How to use

1. Download and run `InstallerBuilder.exe`.
2. Field 1: pick the folder to install.
3. Field 2: pick the file that the Desktop shortcut must open.
4. Field 3: type the app name. The setup uses it for the install folder and for Apps & features.
5. Field 4: pick where to save the setup.
6. Optional: setup icon, disclaimer text (type it or load a `.txt` file), disclaimer picture.
7. Optional: version, `.pfx` certificate and password.
8. Click **Build installer**.

The setup installs for the current user, in `%LOCALAPPDATA%\<app name>`. It needs no admin rights.

## Silent install

```text
setup.exe /S                          no windows
setup.exe /S /D=C:\Apps\MyApp         choose the install folder
setup.exe /S /NODESKTOP               no Desktop shortcut
```

`/D` must be the last switch and takes no quotes. The disclaimer does not show in silent mode.

## Signing

Pick a `.pfx` file and type its password. The builder signs the setup with Windows PowerShell (`Set-AuthenticodeSignature`) and the DigiCert timestamp server. If signing fails, the builder deletes the setup file and shows the reason. A self-signed certificate shows "Unknown publisher" on other computers.

## Build from source

You need .NET Framework 4 (`csc.exe`). Run `build.cmd`. It compiles the setup stub, the uninstaller and the builder, and puts the icon from `app.ico` on `InstallerBuilder.exe`.

## Files

| File | What it does |
| --- | --- |
| `Builder.cs` | The builder window. |
| `Stub.cs` | The setup program that is packed into each setup `.exe`. |
| `Package.cs` | Packs the folder, the files and the settings into one `.exe`. |
| `Uninstall.cs` | The uninstaller that the setup writes to the install folder. |
| `IconTool.cs` | Puts the chosen icon on the setup `.exe`. |
| `SignTool.cs` | Signs the setup `.exe`. |
| `build.cmd` | Builds everything with `csc.exe`. |
| `app.ico` | The icon of the builder. |
| `InstallerBuilder.exe` | The ready program. |

## Notes

- Windows only. The builder and the setup are .NET Framework 4 programs.
- Windows SmartScreen may warn about the download, because the file has no paid certificate.
- The setup writes only to the user's profile, the Desktop and `HKCU`. It needs no admin rights.

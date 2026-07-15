# Hermes Anywhere

Hermes Anywhere is a portable-first Windows manager for Hermes Agent.

- In an empty directory, it becomes an online component installer.
- Beside an existing portable bundle, it detects and manages that installation.
- Configuration stays beside the manager instead of `%APPDATA%` or `%LOCALAPPDATA%`.
- Same-drive paths are saved relative to the launcher, so USB drive-letter changes do not break them.
- Install, data, and download-cache locations are independently configurable.
- System-drive use is visible and can be rejected by policy.

## Current MVP

- Detect an existing Hermes portable installation and its versions.
- Launch Hermes.
- Run the portable repair and transactional Agent updater.
- Configure install, user-data, and cache directories.
- Warn when storage is placed on the Windows system drive.
- Define the versioned online component manifest model.

The signed download, SHA-256 verification, resumable installation, and component
selection UI are the next milestone.

## Build

```powershell
dotnet build
dotnet publish -c Release -p:PortablePublish=true -o publish
```

Published output is self-contained and does not require .NET on the target PC.

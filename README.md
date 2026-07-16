# Hermes Anywhere

[中文快速使用指南](QUICKSTART.zh-CN.md) · [中文故障排查](TROUBLESHOOTING.zh-CN.md)

Hermes Anywhere is a portable-first Windows manager for Hermes Agent.

> **Status: public preview / 公开预览。** Managing an existing portable bundle
> and downloading the manager/bootstrap work today. The production Hermes
> component channel is not enabled until clean-machine acceptance is complete.

> **Unofficial compatibility project.** Hermes Anywhere is independently
> developed and is not affiliated with, endorsed by, or sponsored by Nous
> Research. Hermes Agent and Hermes Desktop remain the work of their respective
> authors. This manager-only repository does not redistribute Hermes binaries.

- In an empty directory, it provides a verified component-installation flow;
  this requires a trusted manifest URL and is not publicly configured yet.
- Beside an existing portable bundle, it detects and manages that installation.
- Configuration stays beside the manager instead of `%APPDATA%` or `%LOCALAPPDATA%`.
- Same-drive paths are saved relative to the launcher, so USB drive-letter changes do not break them.
- Install, data, and download-cache locations are independently configurable.
- System-drive use is visible and can be rejected by policy.
- The first-run guide and manager UI support Chinese and English.
- Plain-language status summaries and per-action consequence descriptions help
  non-technical users understand what each operation will change.

## Current capabilities

- Detect an existing Hermes portable installation and its versions.
- Launch Hermes.
- Run the portable repair and transactional Agent updater.
- Configure install, user-data, and cache directories.
- Warn when storage is placed on the Windows system drive.
- Define the versioned online component manifest model.
- Download the pinned official Nous Research installer and require both its
  exact SHA-256 and valid Authenticode publisher signature before opening it.
- Download required components from HTTPS manifests with progress reporting.
- Verify declared sizes and SHA-256 hashes before changing the installation.
- Extract into isolated staging directories and transactionally apply files with rollback.
- Generate `hermes-anywhere.paths.cmd` using bundle-relative paths for removable drives.
- Run a privacy-safe portability diagnostic covering drive placement, free space,
  write access, required launch files, relative-root integration, and stale venv paths.
- Offer a 60 KiB native bootstrap that requires no .NET runtime, writes beside
  itself, and accepts only one hard-pinned manager SHA-256.
- Guide first-time users to manage an existing bundle or create a new portable
  layout, while storing the choice and language beside the executable.
- Present localized, structured portability diagnostics with actionable advice,
  and detect Electron launch-pipe configurations that can cause EPIPE failures.

## What works now

1. Put `HermesAnywhere.exe` beside an existing portable bundle.
2. Open it and select that bundle on first run.
3. Run diagnostics, repair the portable integration, or launch Hermes.

Creating a new installation from an empty directory remains a private-channel
feature. It needs a trusted HTTPS manifest configured under Advanced settings.
The bootstrap can download the pinned manager release anonymously. It does not
yet provide the separate production Hermes component channel.

The manifest format is illustrated in `manifest.example.json`. Packages are ZIP
archives whose contents are relative to their declared `targetPath`. A production
publisher must generate the exact SHA-256 and byte size for every component.

Package hashes protect component integrity, while ECDSA P-256 signatures protect the manifest.
The publisher public key is embedded in the single executable so it cannot be
silently replaced alongside a malicious manifest. An explicit external trusted
key file remains available for private or test release channels.

## Publisher

Create a signing key once, then keep the private key offline and out of Git:

```powershell
dotnet run --project tools/HermesAnywhere.Publisher -- keygen publisher-private.pem Assets/trusted-manifest-key.pem
dotnet run --project tools/HermesAnywhere.Publisher -- publish publisher-spec.json publisher-private.pem release
```

The `publish` command produces component metadata, ZIP packages,
SHA-256 values, a signed envelope, and the matching public key. Never distribute
or upload the private PEM file.

## Portable storage contract

Hermes Anywhere writes `hermes-anywhere.paths.cmd` beside `hermes.bat`. The batch
launcher reads it after determining `%ROOT%`. Paths on the same drive use `%ROOT%`
and remain valid when a USB device receives a different drive letter. Cross-drive
paths remain absolute and are therefore intentionally not fully portable.

## Verification

```powershell
dotnet run --project tests/HermesAnywhere.SelfTest/HermesAnywhere.SelfTest.csproj -c Release
```

The self-test performs a real ZIP install and confirms that invalid hashes are
rejected without modifying an existing installation.

## Build

```powershell
dotnet build
dotnet publish -c Release -p:PortablePublish=true -o publish
```

Published output is self-contained and does not require .NET on the target PC.

Pushing a `v*` tag runs the self-test, creates the self-contained Windows manager,
builds the native bootstrap with a hash-pinned portable Zig toolchain, calculates
both SHA-256 hashes, and attaches all files to a GitHub Release. See
`SECURITY.md` before creating or uploading downloadable Hermes component packages.

See `THIRD_PARTY_NOTICES.md` before redistributing any compatible third-party
software. The Hermes Anywhere manager itself is available under the MIT License.
Exact upstream pins and verification evidence are documented in `UPSTREAM.md`.
Binary release archives include the license and third-party notices required for
redistribution. GitHub also generates source archives for every tagged release.

## Project documentation

- [Architecture](ARCHITECTURE.md): component boundaries, portable storage and trust flow.
- [Changelog](CHANGELOG.md): user-visible changes by release.
- [Contributing](CONTRIBUTING.md): development and review requirements.
- [Release procedure](RELEASE.md): repeatable release and rollback procedure.
- [Portable compatibility component](bundle-tools/README.md): signed, relocatable bundle integration scripts.
- [Security](SECURITY.md): threat model and disclosure guidance.
- [Support](SUPPORT.md): support scope and information to collect.
- [Upstream provenance](UPSTREAM.md) and [third-party notices](THIRD_PARTY_NOTICES.md).
- [多角色产品验收](UX-ACCEPTANCE.zh-CN.md): multi-role product acceptance criteria.

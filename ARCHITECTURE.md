# Architecture

Hermes Anywhere is an independent Windows manager. It does not fork, embed or
claim ownership of Hermes Agent or Hermes Desktop.

## Components

- **WPF manager**: configuration, status, diagnostics and user-approved actions.
- **Config service**: stores manager settings beside the executable and converts
  same-drive paths to `{APP}`-relative values.
- **Installation service**: launches an existing bundle and invokes its repair or
  transactional update scripts.
- **Manifest installer**: verifies an ECDSA-signed manifest, package sizes and
  SHA-256 values before applying a staged transaction with rollback.
- **Official bootstrap service**: downloads one pinned Nous installer and checks
  both its hash and Authenticode publisher before opening it.
- **Native bootstrap**: a no-runtime downloader that trusts one tagged manager URL
  and one SHA-256 compiled into the executable.
- **Publisher**: creates signed component manifests; its private key is never a
  runtime or release asset.
- **Portable compatibility component**: manager-owned launcher and ASAR Web UI
  materializer installed at the bundle root through the signed manifest.

## Portable boundary

Manager state lives in `config` beside `HermesAnywhere.exe`. Bundle state lives
under the selected install, data and cache roots. Same-drive paths are stored
relative to the manager or bundle root. Cross-drive paths remain absolute and are
reported as intentionally less portable.

The manager release contains no Hermes binaries or personal installation data.
Bundle repair tools are separate, manager-owned compatibility assets. They are
versioned here and must be hash-checked through a signed component manifest.

## Startup health

File presence and process existence are insufficient evidence of a healthy start.
The acceptance test closes Electron and the bundle-owned Python backend, launches
again, requires `HERMES_DASHBOARD_READY`, rejects `backend exited`, and checks the
materialized Web UI path used by Python.

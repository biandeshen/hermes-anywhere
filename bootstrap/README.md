# Native bootstrap

`HermesAnywhereBootstrap.exe` is the minimal no-runtime entry point. Place it in
the directory where the portable manager should live. It downloads one pinned
manager version over HTTPS, verifies the hard-coded SHA-256, atomically installs
it beside itself, and launches it.

The bootstrap never writes to AppData or the registry. A new bootstrap build is
required when the pinned manager version or hash changes. Release automation
injects the tagged manager URL and its computed SHA-256, then verifies the pin
before publishing. This deliberately avoids trusting an unsigned "latest"
response.

Release automation can test the trust pin without opening the GUI:

```powershell
HermesAnywhereBootstrap.exe --verify-only HermesAnywhere.exe
```

Exit code `0` means the pinned manager hash matches; exit code `5` means it does
not match.

The current download points to the public same-tag GitHub Release and works
without a GitHub account. It downloads only Hermes Anywhere, not Hermes Agent or
Hermes Desktop components.

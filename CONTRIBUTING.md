# Contributing

By participating, you agree to follow the [Code of Conduct](CODE_OF_CONDUCT.md).
Use the repository Issue and pull-request templates so portability, privacy and
verification evidence are not omitted.

## Requirements

- Keep the manager independent from upstream Hermes source and branding.
- Do not commit personal bundles, credentials, logs, conversation data or signing keys.
- Preserve removable-drive operation and avoid AppData or registry dependencies.
- Explain user-visible consequences before actions that write files or use the network.
- Use UTF-8 for source and documentation.

## Change process

1. Work from an up-to-date branch and keep unrelated local changes intact.
2. Update tests and user documentation with behavior changes.
3. Run the Release self-test.
4. For launcher or bundle-runtime changes, run the three-attempt cold-start test.
5. Review security, licensing and upstream provenance before adding downloads.
6. Use a new semantic version; never move an existing release tag.

```powershell
dotnet build -c Release
dotnet run --project tests/HermesAnywhere.SelfTest/HermesAnywhere.SelfTest.csproj -c Release
```

The cold-start test intentionally stops Hermes and its bundle-owned Python backend;
run it only on a test installation with the user's permission.

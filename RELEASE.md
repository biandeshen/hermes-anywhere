# Release procedure

1. Confirm the worktree is clean and the project version matches the intended tag.
2. Run the self-test and, when startup integration changed, the cold-start test.
3. Review `SECURITY.md`, `THIRD_PARTY_NOTICES.md` and `UPSTREAM.md`.
4. Commit intentionally, push `main`, then create an annotated `vX.Y.Z` tag.
5. Push the tag. GitHub Actions builds the self-contained manager and native bootstrap.
6. Verify the Release contains both executables and both `.sha256` files.
7. Confirm the Release is neither a draft nor a prerelease unless intentionally marked.

## Portable compatibility component

1. Review the original compatibility files under `bundle-tools`.
2. Run `tests/Test-PortableCompatibilityAssets.ps1` (with execution-policy bypass when required locally).
3. Create a release-specific copy of `publisher-spec.compat.example.json` with the real HTTPS asset URL and version.
4. Run `HermesAnywhere.Publisher publish` with the offline ECDSA private key.
5. Upload the ZIP and signed manifest together; distribute the matching public key through the trusted manager build.
6. Install into a clean test bundle and complete the cold-start and changed-drive-letter tests before promotion.

This ZIP contains only Hermes Anywhere-owned scripts. It never contains Hermes
Agent, Hermes Desktop, user data or the manifest private key.

The workflow computes the manager hash before compiling the bootstrap, injects the
same-tag URL and hash, and invokes `--verify-only` before uploading assets.

Do not delete or retarget a published tag. If a release is wrong, publish a new patch
version. Keep the repository private until a public distribution decision explicitly
approves anonymous hosting and reviews licensing and privacy consequences.

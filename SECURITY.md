# Security model

Hermes Anywhere separates the small manager from downloadable Hermes components.

## Trust chain

1. The manager contains an embedded ECDSA P-256 publisher public key.
2. A release manifest carries a Base64 payload and an ECDSA-SHA256 signature.
3. The manager verifies the signature before downloading component URLs.
4. Every component declares its exact byte size and SHA-256 digest.
5. All packages are downloaded and verified before installation starts.
6. Replaced files are backed up and restored if applying the release fails.

HTTPS remains mandatory to protect metadata privacy and availability, but package
authenticity does not rely on HTTPS alone.

## Publisher key

`Assets/trusted-manifest-key.pem` is public and intentionally committed. The
matching private key must never be committed, uploaded as a release asset, placed
inside a distributed portable bundle, or copied to another person's USB drive.
The default private-key filename pattern is ignored by Git.

If the private key is exposed, publish a new manager containing a replacement
public key before trusting any further component manifests.

## Packaging personal installations

Do not publish a ZIP made directly from an actively used Hermes installation.
It may contain API keys, conversation data, logs, learned skills, browser state,
or other personal material. Public component packages must be assembled from a
clean upstream checkout and freshly provisioned runtimes.

The manager-only GitHub Release must not contain Hermes names or artwork in its
icon, upstream binaries, or files copied from an active personal installation.

## Native bootstrap

The bootstrap has no dynamic "latest" trust decision. Its source hard-codes the
manager URL and SHA-256. It downloads to a `.download` file beside itself,
verifies the complete file, then performs a write-through atomic replacement.
An existing manager with a different hash is never launched or overwritten.

The v0.4.0 bootstrap pins the private v0.3.0 manager Release. Anonymous downloads
will remain unavailable until the repository or a dedicated asset host is made
public. Changing repository visibility requires a separate deliberate decision.

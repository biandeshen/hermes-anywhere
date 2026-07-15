# Upstream provenance

Hermes Anywhere is an unofficial compatibility manager. It does not claim
ownership of Hermes Agent or Hermes Desktop.

## Pinned official installer

- Publisher page: https://hermes-agent.nousresearch.com/
- Download host: https://hermes-assets.nousresearch.com/
- Pinned URL: `https://hermes-assets.nousresearch.com/Hermes-Setup.exe?build=1f41bdbecda2`
- Size: `7,597,376` bytes
- SHA-256: `505DFB4C2C1052B055E3FC694A76CB7CE093A64962C7713AA294F5549C6734F5`
- Authenticode status: valid
- Certificate subject: `CN=Nous Research Inc., O=Nous Research Inc., L=Austin, S=Texas, C=US`
- Certificate issuer: `CN=Microsoft ID Verified CS EOC CA 03, O=Microsoft Corporation, C=US`

Hermes Anywhere requires both the pinned hash and a valid Windows signature
from Nous Research Inc. before opening this installer.

## Pinned source release

- Repository: https://github.com/NousResearch/Hermes-Agent
- Tag: `v2026.7.7.2`
- Annotated tag object: `b7751df34688835a108e0d630f3495fc11f3df79`
- Commit: `9de9c25f620ff7f1ce0fd5457d596052d5159596`
- Agent package version: `0.18.2`
- Desktop source version at the current upstream main snapshot inspected during development: `0.17.0`

The official installer pin and source pin are recorded independently because
the official website distributes its Windows bootstrap separately from GitHub
source releases.

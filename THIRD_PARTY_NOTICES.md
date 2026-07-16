# Third-party notices

Hermes Anywhere is an independent portable manager. This repository and its
manager-only release do not contain Hermes Agent, Hermes Desktop, their icons,
or their binary distributions.

The scripts under `bundle-tools` are original Hermes Anywhere compatibility
code. They operate on a separately obtained Hermes installation but do not copy
or incorporate upstream source or binaries.

## Hermes Agent and Hermes Desktop

Hermes Agent and its Desktop application are developed by Nous Research:

- Source: https://github.com/NousResearch/Hermes-Agent
- License: MIT
- Copyright: Copyright (c) 2025 Nous Research

If a future component release redistributes Hermes source or binaries, that
release must include the upstream copyright notice and MIT license, plus the
license notices required by all bundled third-party dependencies.

"Hermes", "Hermes Agent", Nous Research names, logos, and artwork belong to
their respective owners. Their mention identifies compatibility only and does
not imply sponsorship, endorsement, or affiliation.

## Zig compiler

The native bootstrap is built with Zig 0.16.0 from https://ziglang.org/. The
compiler toolchain is used only during builds and is not included in release
assets. Its official archive hash is pinned by the release workflow.

## Microsoft .NET

The self-contained manager includes portions of the Microsoft .NET 8 runtime and
Windows Desktop runtime. .NET is licensed under the MIT License:

- Source and license: https://github.com/dotnet/runtime
- Windows Desktop source and license: https://github.com/dotnet/wpf

Copyright (c) .NET Foundation and Contributors. The repository `LICENSE` text
applies to these MIT-licensed portions as well. Binary release archives also
include `DOTNET_THIRD_PARTY_NOTICES.txt` from the exact .NET build environment.

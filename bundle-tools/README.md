# Portable compatibility component

These files are maintained by Hermes Anywhere and contain no Hermes Agent or
Hermes Desktop binaries.

- `hermes.bat` is installed at the bundle root. It
  resolves every path at launch time, repairs the portable Python environment,
  prepares the Web UI and detaches Electron from the temporary console.
- `Extract-Hermes-WebDist.ps1` materializes the packaged `app.asar/dist` files
  for the Python gateway, which cannot read Electron's virtual ASAR path.
- `Repair-Portable-Venv.ps1` rewrites location-bound Python metadata after a
  drive-letter or folder change, using local files only.
- `Portable-Console-Entry.py` regenerates location-independent command shims.

Publish this directory through the signed component manifest. Do not ask users
to copy these files manually or download an unsigned latest version.

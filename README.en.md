<div align="center">

[简体中文](README.md) ｜ **English**

<img src="docs/assets/banner.png" alt="OpenUnlocker — open-source ransomware decryption and file recovery toolkit" width="100%" />

# OpenUnlocker

**Open-source, offline, read-only Windows toolkit for ransomware identification, file decryption and key recovery.**

One desktop app that walks you through the whole incident: **identify the ransomware → family profile → free decryptor pointers → built-in decryption engines / key recovery → emergency checklist**. Everything runs locally — no network calls, no telemetry, and encrypted originals are never overwritten.

[![Release](https://img.shields.io/github/v/release/AevirtCN/OpenUnlocker?label=release&color=2563eb)](https://github.com/AevirtCN/OpenUnlocker/releases/latest)
[![License](https://img.shields.io/badge/license-AGPL--3.0-blue)](LICENSE)
[![Build](https://github.com/AevirtCN/OpenUnlocker/actions/workflows/build.yml/badge.svg)](https://github.com/AevirtCN/OpenUnlocker/actions/workflows/build.yml)
[![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11%20x64-0078D6)](https://github.com/AevirtCN/OpenUnlocker/releases/latest)
[![Tests](https://img.shields.io/badge/tests-108%20passed-brightgreen)](tests/OpenUnlocker.Core.Tests)
[![Stars](https://img.shields.io/github/stars/AevirtCN/OpenUnlocker?style=social)](https://github.com/AevirtCN/OpenUnlocker/stargazers)
[![Gitee](https://img.shields.io/badge/Gitee-aevirtcn%2FOpenUnlocker-c71d23)](https://gitee.com/aevirtcn/OpenUnlocker)

[Download v1.0.5](#download-prebuilt-binaries) ｜ [What it does](#what-it-does) ｜ [Built-in engines](#built-in-engines) ｜ [CLI](#command-line-tool-ouexe) ｜ [Screenshots](#screenshots--ui) ｜ [Chinese README](README.md)

| 225 ransomware families | 204 extension signatures | 10 built-in engines | 17 encryption methods | 108 automated tests |
| :---: | :---: | :---: | :---: | :---: |
| 143 free · 55 partial · 26 key · 1 none | 47 magic signatures | 7 file + 3 key recovery | 10 schemes + 7 attack surfaces | real crypto vectors covered |

> **If OpenUnlocker helps you, please give it a Star or share it with someone who needs it.** Found an uncovered family or weakness? Issues and PRs are welcome.

</div>

> **License**: AGPL-3.0 ｜ **Platform**: Windows 10 1809+ / Windows 11 (x64, x86, ARM64) ｜ **Stack**: WinUI 3 (Windows App SDK 1.6, .NET 8) + pure-managed core library `OpenUnlocker.Core` + CLI `OpenUnlocker.Cli` ｜ **Repos**: GitHub <https://github.com/AevirtCN/OpenUnlocker> ｜ Gitee <https://gitee.com/aevirtcn/OpenUnlocker>

---

## Download (prebuilt binaries)

Don't want to build it yourself? Grab a release package — **unzip and double-click `OpenUnlocker.exe`**. It is self-contained: Windows App SDK and the .NET runtime are bundled, nothing else to install.

| Channel | Links |
| --- | --- |
| **GitHub Releases (recommended)** | [`OpenUnlocker-v1.0.5-win-x64.zip`](https://github.com/AevirtCN/OpenUnlocker/releases/download/v1.0.5/OpenUnlocker-v1.0.5-win-x64.zip) (GUI)<br>[`OpenUnlocker-v1.0.5-cli-win-x64.zip`](https://github.com/AevirtCN/OpenUnlocker/releases/download/v1.0.5/OpenUnlocker-v1.0.5-cli-win-x64.zip) (CLI, single-file `ou.exe`) |
| **Gitee Releases (mirror, faster in mainland China)** | <https://gitee.com/aevirtcn/OpenUnlocker/releases/tag/v1.0.5> |

> - Requirements: Windows 10 1809 (build 17763) or later / Windows 11, x64.
> - Windows SmartScreen may warn about an "unknown publisher" on first launch (no code-signing certificate). Click **More info → Run anyway**; the full source is in this repository, and you can also build it yourself.
> - Extract and run it on a **non-encrypted drive**, verify the output on one or two sample files first, then batch-process the rest.

---

## What it does

| Page | Purpose |
| --- | --- |
| **Scan & Identify** | Pick a drive or folder for a **read-only** walk. Matches ransomware extensions and ransom-note names / content markers against the built-in database, then reports hit families, encrypted file counts, algorithm, decryptability status, recommended tools and next steps. |
| **Decrypt & Key Recovery** | **7 file decryption engines + 3 key-recovery engines**. Parameters are generated dynamically per engine. Output is always written to a separate directory with the original ransomware extension restored. Batch decryption runs in parallel on multi-core machines. |
| **Ransomware Library** | Browse, search and filter all catalogued families by decryptability. View aliases, extensions, ransom-note fingerprints, encryption algorithm, status, recommended tools and references. |
| **Methods & Engines** | 17 method classes (10 encryption schemes + 7 attack-surface methods) with key hierarchy, known weaknesses, representative families and matching engines; also lists every parameter of all 10 built-in engines. |
| **Recovery Guide** | An 8-step standard procedure (isolate, preserve evidence, identify, try free options, check backups…) plus curated external resources. |
| **Command-line `ou.exe`** | Same core library, scriptable: `scan` (Markdown / JSON reports), `decrypt`, `recover`, `engines`, `families`, `methods`, `guide`, `version`. |

### An honest note on "cover everything"

There is no such thing as a complete list of ransomware encryption methods — new families and variants appear every year. More importantly, **modern ransomware (AES + RSA / ChaCha20 + Curve25519) has no cryptographic shortcut**: without the key, no tool can "crack" it. OpenUnlocker is therefore built around four honest pillars:

1. **Actionable built-in engines** for every scenario where a known weakness or key material exists: 1–3 byte XOR/ADD/SUB brute force, known-plaintext keystream recovery, known-key decryption (XOR, AES, RC4, ChaCha20/XChaCha20/Salsa20, TEA/XTEA/XXTEA), memory-dump key search, RSA private-key unwrapping with automatic padding, PEM private-key extraction.
2. **Extensible signature database** collecting public families, extensions, ransom-note markers, algorithms, decryptability and free-tool links in one JSON file (currently **225 families / 204 unique extension signatures / 17 method classes**), honestly labelled `free / partial / key / none` instead of pretending everything is solvable.
3. **Pointers to vendor free decryptors** for families that need a dedicated tool (STOP/Djvu, TeslaCrypt, GandCrab, WannaCry, LockBit, …), linking to No More Ransom, Emsisoft, Avast, Kaspersky No Ransom, KISA, CISA and ID Ransomware, backed by a curated index of 174 public resources in [docs/RESOURCES.md](docs/RESOURCES.md).
4. **Open contribution path**: add a family by editing `ransomware-db.json`; add a decryption algorithm by implementing `IFileDecryptEngine` and registering it in `EngineCatalog` (see [CONTRIBUTING.md](CONTRIBUTING.md)).

---

## Screenshots & UI

> The WinUI 3 `NavigationView` shell has six pages — Scan / Decrypt / Library / Methods / Guide / About — responsive to window size with light and dark themes. All screenshots below are captured from the real running application.

<p align="center">
  <img src="docs/assets/screenshot-scan.png" alt="Scan &amp; Identify: read-only walk and family matching" width="49%" />
  <img src="docs/assets/screenshot-decrypt.png" alt="Decrypt &amp; Key Recovery: real file restoration" width="49%" />
</p>
<p align="center"><sub>Left: Scan &amp; Identify (ScanPage) · Right: Decrypt &amp; Key Recovery (DecryptPage)</sub></p>

<p align="center">
  <img src="docs/assets/screenshot-database-dark.png" alt="Dark theme · Ransomware Library" width="100%" />
</p>
<p align="center"><sub>Dark theme · Ransomware Library (DatabasePage)</sub></p>

---

## Command-line tool (`ou.exe`)

Since v1.0.3, every release ships a standalone CLI (single-file, self-contained, no runtime needed) sharing `OpenUnlocker.Core` with the GUI:

```text
ou scan <path> [--out report.md|.json] [--json] [--no-recursive]
ou decrypt <engine-id> [--key <value>] [--key-format hex|base64|utf8] [--plaintext text|@file] [--cipher text|@file] [--set option=value]... [--out dir] [--jobs N] [--json] <file-or-dir...>
ou recover <engine-id> <material-file> [--private-key text|@file] [--sample file] [--plaintext text|@file] [--set option=value]...
ou engines [--json] | families [--status free|partial|key|none] [--search term] [--json]
ou methods [--json] | guide [family-id] | version | help
```

| Command | Description |
| --- | --- |
| `scan` | Read-only scan of a directory or single file. Prints hit families, counts and advice; `--out report.md` or `--out report.json` also exports a **Markdown / JSON report** (family summary table, encrypted file list, method notes) suitable for case notes or tickets. |
| `decrypt` | Batch-decrypt with a chosen engine. Default output is `./OpenUnlocker_Restored`; originals are never overwritten. Default parallelism equals CPU count (`--jobs 1` for serial). Example: `ou decrypt shortkey-bruteforce --set maxKeyLength=3 --out D:\Restored D:\Encrypted`; for `keystream-recovery` supply the known pair with `--plaintext @original --cipher @original.ext`; without `--key-format` the engine's own `keyFormat` option is honoured (e.g. `--key secret --set keyFormat=utf8`). |
| `recover` | Run `key-search` (find AES/RC4 keys in a memory dump), `rsa-unwrap` (unwrap a session key with a private key) or `pem-extract` (extract a PEM key). `--private-key @private.pem` reads the key directly from a file. |
| `engines` / `families` / `methods` / `guide` | Inspect engines and all their options (`--json` for scripting), search the library, browse methods, or print the general / per-family recovery guide. |
| `version` | Print CLI and core library versions. |

Exit codes: `0` success; `1` runtime failure (some files failed, family not found, …; `decrypt` returns `0` only when there are no failures and at least one file was restored); `2` invalid usage.

---

## Quick start (build from source)

### Requirements

- Windows 10 version 1809 (17763) or later, or Windows 11; x64 / x86 / ARM64
- Any of the following to build:
  - **Visual Studio 2022 (17.8+)** with the "Desktop development with C++" and "WinUI application development" workloads (or ".NET desktop development" + Windows App SDK)
  - or **.NET 8 SDK** for the CLI / core library / tests (`Microsoft.WindowsAppSDK` and `Microsoft.Windows.SDK.BuildTools` need NuGet access)

> `OpenUnlocker.Core`, `OpenUnlocker.Cli` and the unit tests are cross-platform and also run with `dotnet test` on Linux / macOS; only `OpenUnlocker.App` (WinUI 3) requires Windows + Visual Studio MSBuild to compile.

### Visual Studio 2022

1. Open `OpenUnlocker.sln` (Core, App, Cli, Tests).
2. Select platform **x64**, configuration **Release**.
3. Press F5, or Build → Publish to get the executable.

### Command line

```powershell
# 1. Core tests (cross-platform)
dotnet test tests\OpenUnlocker.Core.Tests\OpenUnlocker.Core.Tests.csproj -c Release

# 2. CLI (cross-platform, single-file ou.exe for Windows x64)
dotnet publish src\OpenUnlocker.Cli\OpenUnlocker.Cli.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o cli-out

# 3. WinUI 3 desktop app (from a Visual Studio Developer PowerShell)
msbuild src\OpenUnlocker.App\OpenUnlocker.App.csproj /restore /p:Configuration=Release /p:Platform=x64 /p:WindowsAppSDKSelfContained=true /m
```

> A machine with only the .NET SDK may fail on `MSB4062 ... ExpandPriContent` for the WinUI project because XAML compilation relies on Visual Studio MSBuild tasks; use method 3 above or build inside Visual Studio 2022. The bundled GitHub Actions workflow runs `msbuild` on `windows-latest` and publishes the `OpenUnlocker-win-x64` artifact; it also builds, smoke-tests and uploads the CLI artifact.

---

## Using the app (feature by feature)

### 1. Scan & Identify (ScanPage)

1. Type a folder path (defaults to your user folder) or click **Browse…**.
2. Click **Start scan**. Scanning is **read-only**: it only inspects file names, extensions and the first 64 KB of candidate ransom notes; it never writes, renames or deletes anything.
3. Results show **Detected families** (encrypted file count, total size, confidence, status badge, algorithm, advice) and **Findings** (up to 3,000 entries with file name, type, family, confidence, explanation).
4. Matching rules: extension match → confidence 0.9; ransom-note file name match (with `*` `?` wildcards) → 0.9; generic names like `readme.txt` only match when the content also contains family markers → 0.85, keeping false positives low.
5. Nothing matched but you are sure it is ransomware? Check the library, or submit a sample to <https://id-ransomware.malwarehunterteam.com/>.

### 2. Decrypt & Key Recovery (DecryptPage)

Five cards: ① file decryption engine & parameters → ② known-plaintext pair → ③ key recovery → ④ files to process → ⑤ output & run.

- **Engine and options**: every engine declares its own options; the form rebuilds automatically when you switch engines (combo boxes for choices, text boxes otherwise). Full parameter reference: [docs/DECRYPTION-METHODS.md](docs/DECRYPTION-METHODS.md) (Chinese).
- **Known-plaintext pair**: supply an original file and its encrypted twin for `keystream-recovery`, or type a known plaintext prefix (e.g. `%PDF-1.7`) in the hint box, which takes priority.
- **Key recovery**: choose `key-search` / `rsa-unwrap` / `pem-extract`, select the material file (memory dump, RSA-wrapped key block, or any file to scan). On success, `key-search` and `rsa-unwrap` fill the key material as hex and auto-switch to `aes-key` when a 16/24/32-byte symmetric key was recovered (including from `shortkey-bruteforce`); `pem-extract` fills the PEM private key box.
- **Adding files**: pick files, or scan a folder and collect detected encrypted files automatically, excluding ransom notes.
- **Output & run**: output directory (default `%USERPROFILE%\OpenUnlocker_Restored`), optional "delete encrypted file after successful decryption" (off by default), then **Start decrypting**. Every item reports success / failed / skipped with confidence and output path; the summary bar totals succeeded, failed, skipped, restored bytes and elapsed time. From v1.0.3 batch jobs run in parallel by default (half the CPU count, clamped to 1–8).
- **Safety contract**: outputs never overwrite originals; up to 4 layers of known ransomware extensions are stripped (`合同.docx.locky` → `合同.docx`); existing targets get `.restored`, `.restored2`… inserted before the extension; encrypted originals are kept unless you explicitly opt in to delete.

### 3. Ransomware Library (DatabasePage)

- Full-text search across names, aliases, extensions, algorithms, tools and notes;
- Filter by status (`All / Free / Partial / Key required / No solution`);
- Sorted by status (free > partial > key > none) then name;
- Detail pane shows name, status badge, algorithm, first seen, extension list, ransom-note fingerprints, recommended tool, reference URL and notes.

### 4. Methods & Engines (MethodsPage)

- Top: 17 method classes — the first 10 are encryption schemes (AES+RSA, Salsa20+RSA, ChaCha20+Curve25519, nonce reuse, RC4, short-key XOR, password KDF, AES-ECB, MBR-level encryption, …) and the last 7 are grouped by the weakness needed to decrypt (key disclosure, predictable PRNG seed, partial encryption reconstruction, runtime key escrow, memory forensics, keyless data recovery, runtime randomness recording);
- Bottom: 7 file engines + 3 key-recovery engines with category, key requirement, description and all option defaults.

### 5. Recovery Guide (GuidePage)

An 8-step timeline: 1. disconnect and isolate; 2. preserve the scene (don't delete encrypted files or notes); 3. scan and identify with OpenUnlocker; 4. try free options first; 5. check backups and volume shadow copies; 6. memory forensics; 7. keep samples and wait for new decryptors; 8. always decrypt to copies, never overwrite originals. A warning bar discourages paying ransoms; external links cover No More Ransom, Emsisoft, Avast, Kaspersky No Ransom, ID Ransomware, WanaKiwi and more.

### 6. About (AboutPage)

Version (read dynamically from the assembly), AGPL-3.0 notice, GitHub / Gitee links, feature overview, data sources and disclaimer.

---

## Built-in engines

### File decryption engines (`IFileDecryptEngine`, 7)

| Engine ID | Name | Needs key | Coverage |
| --- | --- | --- | --- |
| `shortkey-bruteforce` | Short-key brute force (XOR / ADD / SUB) | No | Keyless enumeration of 1 / 2 / 3-byte repeating-key **XOR**, **ADD** (`c = p + k`) and **SUB** (`c = p − k`). Default `mode=auto` tries all three and keeps the best; `maxKeyLength=2` by default, `3` enumerates ~16.77 M candidates with 256-way parallelism, magic-header prefiltering and a 47-signature scorer with early stop on a high-confidence hit. Covers Xorist, Nemucod and countless homemade XOR/ADD/SUB lockers. The old v1.0.2 ID `xor-bruteforce` still works as an alias. |
| `keystream-recovery` | Known-plaintext keystream recovery | No | Derives an XOR / ADD / SUB keystream from a known plaintext/ciphertext pair (`mode=auto` added in v1.0.3) and replays it across files sharing the same keystream (STOP/Djvu Salsa20 nonce reuse, NanoLocker, …). |
| `xor-keyed` | XOR / ADD / SUB with known key | Yes | Apply a known short key or passphrase; hex / UTF-8 / Base64 key formats and optional repeating. |
| `aes-key` | AES decryption | Yes | Restore files once you have the AES session key or passphrase: CBC / ECB / CFB-128 / CTR, 128/192/256-bit, raw / MD5 / SHA-1 / SHA-256 / SHA-384 / SHA-512 / PBKDF2-SHA1/256/512 derivation, IV from zeros / ciphertext prefix / suffix / fixed, PKCS7 / none / zero padding. v1.0.3 adds the `preset=hiddentear` family preset and hex / Base64 salt input. |
| `rc4-key` | RC4 decryption | Yes | RC4 with known session key or passphrase, multiple derivations (incl. SHA-384, PBKDF2-SHA512) and drop counts (0 / 256 / 768 / 3072). |
| `stream-cipher-key` | ChaCha20 / XChaCha20 / Salsa20 | Yes | New in v1.0.3. Decrypts stream-cipher files given the 32-byte key: `algorithm` = chacha20 (12-byte nonce, or 8-byte original 64-bit-counter nonce), xchacha20 (24-byte nonce, HChaCha20 subkey), salsa20 (8-byte nonce); initial block counter, arbitrary key derivation, PBKDF2 salt / iterations. |
| `xtea-key` | TEA / XTEA / XXTEA | Yes | New in v1.0.3. 16-byte key; TEA/XTEA support ECB / CBC, 32 or 64 rounds, little/big-endian words, IV, PKCS7 / none / zero padding; XXTEA handles whole-file variable-length blocks; supports key derivation and PBKDF2. |

### Key-recovery engines (`IKeyRecoveryEngine`, 3)

| Engine ID | Name | Purpose |
| --- | --- | --- |
| `key-search` | Memory-dump key search | Slides a window over a memory dump / large file looking for AES / RC4 key candidates, scoring each by the file signature of the decrypted ciphertext sample to suppress false positives. Cipher layout: `raw`, `iv-prefix`, or `iv-suffix` (new in v1.0.3). |
| `rsa-unwrap` | RSA private-key session-key unwrap | Unwraps an RSA-encrypted session key with a PEM private key (or hex / Base64 DER). Since v1.0.3 `padding=auto` tries PKCS#1 v1.5 → OAEP-SHA1 → OAEP-SHA256 → OAEP-SHA512 automatically. |
| `pem-extract` | PEM private-key extraction | Finds the first `-----BEGIN ... PRIVATE KEY-----` block in a dump and fills the private-key box for `rsa-unwrap`. |

> Full option tables, defaults and tuning tips: [docs/DECRYPTION-METHODS.md](docs/DECRYPTION-METHODS.md) (Chinese).

---

## Signature database statistics

| Metric | Value |
| --- | --- |
| Families | 225 |
| Unique extension signatures | 204 |
| Method classes | 17 (10 encryption schemes + 7 attack-surface methods) |
| Status: free (`free`) | 143 |
| Status: partial (`partial`) | 55 |
| Status: key required (`key`) | 26 |
| Status: no solution (`none`) | 1 |
| Built-in engines | 10 (7 file + 3 key recovery) |
| Database last updated | 2026-12-23 |
| Reference index | 174 items ([docs/RESOURCES.md](docs/RESOURCES.md)) |

The database is a single embedded JSON file (`src/OpenUnlocker.Core/Data/ransomware-db.json`). Status meanings:

- **free**: master key published or algorithm weakness known — a dedicated tool or built-in engine can restore files directly (e.g. TeslaCrypt, Nemucod, some Xorist);
- **partial**: only some variants / conditions are recoverable (e.g. STOP/Djvu offline keys only for `.t1` IDs; online IDs need known plaintext or waiting);
- **key**: modern strong encryption — requires the matching private / session key (LockBit, Conti, REvil …), possibly from leaks, memory dumps or unwrapping;
- **none**: no public free solution yet; keep samples and watch for future decryptors.

---

## Project structure

```
OpenUnlocker/
├─ LICENSE                      AGPL-3.0 full text
├─ OpenUnlocker.sln             Solution (Core / App / Cli / Tests)
├─ README.md / README.en.md     简体中文 / English
├─ CHANGELOG.md / CONTRIBUTING.md / SECURITY.md
├─ docs/
│  ├─ DECRYPTION-METHODS.md     17 methods + full engine parameter reference (Chinese)
│  ├─ ARCHITECTURE.md           Architecture notes (Chinese)
│  ├─ RESOURCES.md              174 curated references
│  ├─ assets/                   Banner and real-app screenshots
│  └─ references/               Source docx and CSV
├─ .github/workflows/build.yml  Windows CI: tests + WinUI 3 build + CLI publish
├─ src/
│  ├─ OpenUnlocker.Core/        Cross-platform pure-managed core (net8.0)
│  │  ├─ Data/ransomware-db.json        Embedded signature database
│  │  ├─ Models/ … Engines/ … Services/ DecryptService, ReportExporter, RecoveryGuide
│  ├─ OpenUnlocker.App/         WinUI 3 desktop app (net8.0-windows10.0.19041.0)
│  │  ├─ Pages/                 ScanPage / DecryptPage / DatabasePage / MethodsPage / GuidePage / AboutPage
│  │  ├─ ViewModels/            Scan / Decrypt / Database view models
│  │  └─ Services/PickerService File/folder pickers
│  └─ OpenUnlocker.Cli/         CLI `ou` (net8.0, single-file ou.exe)
└─ tests/OpenUnlocker.Core.Tests/  108 xUnit tests
```

---

## Tests

```powershell
dotnet test tests\OpenUnlocker.Core.Tests\OpenUnlocker.Core.Tests.csproj -c Release
```

All **108 tests** pass:

- Signature database integrity (225 families, extension / ransom-note matching, generic-name false-positive guard, required JSON fields), newly added families and 17 method classes;
- `aes-key` (CBC/ECB/CFB/CTR, 128/256-bit, multiple derivations, IV prefix/fixed, PKCS7/no padding), `rc4-key` (incl. the classic `Key`/`Plaintext` → `BBF316E8D940AF0AD3` vector and drop counts);
- `shortkey-bruteforce` (auto, 1-byte XOR, 3-byte XOR / SUB, text scoring, legacy ID alias), `xor-keyed`, `keystream-recovery`;
- `stream-cipher-key` (ChaCha20 / XChaCha20 / Salsa20 reference vectors, counters, key derivation) and `xtea-key` (XTEA / TEA / CBC big-endian 64 rounds / XXTEA, derivation);
- `key-search` (memory-dump AES/RC4 search, raw & iv-prefix & iv-suffix layouts, false-positive suppression), `rsa-unwrap` (PKCS#1 v1.5 / OAEP, auto padding, Base64 DER), `pem-extract`;
- `DecryptService` (no overwrite, `.restored` naming, extension stripping, failure/skip stats, parallel runs with colliding output names, cancellation);
- `FileScanner` (read-only scan, hidden files, ransomware detection), `RecoveryGuide`, `ReportExporter` (Markdown / JSON escaping and truncation), 47 magic signatures and short-key prefilter.

---

## Documentation & references

- [docs/RESOURCES.md](docs/RESOURCES.md) — searchable index of 174 public references (official catalogues, vendor analyses, law-enforcement actions, government guidance, academic papers, Chinese write-ups, 42 open-source implementations);
- `docs/references/` — the source compilation docx and CSV;
- [docs/DECRYPTION-METHODS.md](docs/DECRYPTION-METHODS.md) — Chinese manual mirroring the "Methods & Engines" page, with every engine parameter explained;
- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) — how Core, App and Cli fit together;
- [CHANGELOG.md](CHANGELOG.md) — release history (v1.0.0 → v1.0.3).

---

## Star & contribute

If this project restored your files or simply gave you one more option in a bad moment:

- give it a **Star** on GitHub / Gitee so people who need it can actually find it;
- share it with friends, communities or security groups;
- open an Issue / PR to add ransomware families (`src/OpenUnlocker.Core/Data/ransomware-db.json`), add decryption engines, or improve docs and translations;
- report uncovered samples in an Issue (never upload real victims' private data).

---

## Security & legal notice

- This tool is **only for recovering data you own or are explicitly authorized to recover**, and for security research and education. Do not use it unlawfully.
- Scanning is read-only; decryption output is always written to a separate directory and never overwrites originals. Back up first, and validate keys/parameters on one or two sample files before any batch job.
- The built-in engines make no false promise of "brute-forcing strong encryption": AES+RSA / ChaCha20+Curve25519 can only be decrypted with the key.
- Family statuses, tools and links come from public sources and vendor support lists can change at any time; always check the linked page for the latest statement.
- This software is provided "as is" under AGPL-3.0, without warranty of any kind.

## License

[GNU Affero General Public License v3.0 (AGPL-3.0)](LICENSE)

You are free to use, modify and distribute this software; if you distribute modified versions or expose its functionality over a network, you must release the complete corresponding source code under the same license.

## Acknowledgements

- [No More Ransom — Decryption Tools](https://www.nomoreransom.org/en/decryption-tools.html)
- [Emsisoft Ransomware Decryption Tools](https://www.emsisoft.com/en/ransomware-decryption-tools/)
- [Avast Ransomware Decryption Tools](https://www.avast.com/ransomware-decryption-tools)
- [Kaspersky No Ransom](https://noransom.kaspersky.com/)
- [ID Ransomware](https://id-ransomware.malwarehunterteam.com/)
- [WanaKiwi](https://github.com/gentilkiwi/wanakiwi)
- Public technical analyses from Check Point, Cisco Talos, Brandefense and others
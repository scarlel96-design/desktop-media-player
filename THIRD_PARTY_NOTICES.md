# Third-Party Notices — Desktop Media Player

This document lists the third-party software that Desktop Media Player
("the application") uses or distributes together with its Windows x64 native
bundle, and records the open items that must be closed before any external
distribution. It covers copyright licensing only. Patent questions about
video codecs are handled separately in section 9.

This document is not legal advice.

> **Status: draft for the License Gate (Phase B-1).** Several checklist items
> below are still open (marked *open* or *pending*). Nothing in this document
> means that external distribution has been approved.

## 1. Overview

| Item | Value |
|---|---|
| Application license | MIT (see [`LICENSE`](LICENSE)) |
| Current native bundle build ID | `BLD-20260905-NATIVE-002` (baseline) |
| Native bundle linkage | Dynamic linking only (separate DLL files under `native/win-x64/`) |
| Bundled native DLLs | 19 (listed in section 3) |
| .NET runtime | Not bundled (framework-dependent deployment, see section 6) |
| Product NuGet dependencies | 0 (see section 6) |

The application loads `libmpv-2.dll` at runtime through the libmpv client
API. `libmpv-2.dll` in turn loads the FFmpeg libraries and the other DLLs in
section 3 from the same folder. No native library is statically linked into
the application binaries.

## 2. Build configuration relevant to licensing (current baseline)

The current baseline bundle was built from source. Recorded configuration:

- **FFmpeg (n7.1.1)** — shared libraries, built with:

  ```
  --enable-shared --disable-static --disable-programs --disable-doc --disable-debug --enable-d3d11va --enable-dxva2 --enable-zlib --disable-bzlib
  ```

  Recorded result: `FFMPEG_LICENSE` = "LGPL version 2.1 or later",
  `CONFIG_GPL` = 0, `CONFIG_NONFREE` = 0, `CONFIG_VERSION3` = 0.
  `--disable-gpl --disable-nonfree` were **not** passed explicitly in the
  baseline build (these are the FFmpeg defaults). The Phase B-1 rebuild plan
  recommends adding `--disable-gpl --disable-nonfree` explicitly; the
  resulting license is expected to stay the same.
- **mpv (v0.40.0)** — libmpv only, built with `-Dgpl=false -Dlua=disabled`
  (among other options); recorded `gpl : false`, `HAVE_GPL` = 0.
  `-Dlua=disabled` is kept in future rebuilds.
- Toolchain recorded for the baseline: `x86_64-w64-mingw32-gcc (GCC) 14-posix`.
- No prebuilt DLLs were downloaded; all bundled libraries were compiled from
  source.

## 3. Bundled third-party DLLs (19) — current baseline `BLD-20260905-NATIVE-002`

The SHA-256 values below identify the **current n7.1.1 baseline** files. They
match the recorded native lock file, the baseline provenance record, and the
baseline staging files.

### 3.1 FFmpeg (6 DLLs) — FFmpeg n7.1.1, LGPL-2.1-or-later

| DLL | Library version | License | SHA-256 (n7.1.1 baseline) |
|---|---|---|---|
| `avcodec-61.dll` | 61.19.101 | LGPL-2.1-or-later | `3d8ea3716b7edf9c8bd9ac6abe4fd34c966407dcebf57647e65068f88e954cf0` |
| `avformat-61.dll` | 61.7.100 | LGPL-2.1-or-later | `e8846adcef16573d95fcba33906a2a0520548090cf2eaa36f72923d9c4049b22` |
| `avutil-59.dll` | 59.39.100 | LGPL-2.1-or-later | `c46986adf99d637880c1eda38babee8b7319c26091081b45b06494f3fca7efe1` |
| `avfilter-10.dll` | 10.4.100 | LGPL-2.1-or-later | `7308f9b0e60b2535d54023a14c18982dc55b2932e5067d382bb1f3bc73ea9515` |
| `swresample-5.dll` | 5.3.100 | LGPL-2.1-or-later | `be4366ca1ebaabc214680e2c5a2e894678eb01abd48e85dd0c120bc52e550005` |
| `swscale-8.dll` | 8.3.100 | LGPL-2.1-or-later | `b6411ecca7e5a9ad5519a15d209e20c0db3b650f39e7fc9bdc853fb37dce3698` |

FFmpeg source: n7.1.1, commit `db69d06eeeab4f46da15030a80d539efb4503ca8`.
All six DLLs contain the string "LGPL version 2.1 or later". The bundle does not contain `avdevice` or `postproc` DLLs.

### 3.2 libmpv (1 DLL) — mpv v0.40.0, LGPL-2.1-or-later

| DLL | Component / version | License | SHA-256 (n7.1.1 baseline) |
|---|---|---|---|
| `libmpv-2.dll` | mpv v0.40.0 | LGPL-2.1-or-later (built with `-Dgpl=false`) | `ef8cbb703f38a4198c5c313c34a0c5a34c834e62886826f30d15b8dfb10748f6` |

mpv source commit: `e48ac7ce08462f5e33af6ef9deeac6fa87eef01e`. mpv as a whole
is GPL-2.0-or-later by default; it is LGPL-2.1-or-later when built without its
GPL-only files, which is what `-Dgpl=false` does.

### 3.3 Other third-party libraries (9 DLLs)

| DLL | Component / version | License | SHA-256 (n7.1.1 baseline) |
|---|---|---|---|
| `libplacebo-349.dll` | libplacebo v7.349.0 | LGPL-2.1-or-later | `bb836a66fbf23d0fdfc499c06860eeb7c775e3ed7f3fdc164f484dc1555ca13a` |
| `libass-9.dll` | libass 0.17.3 | ISC | `d2532b3f77e134d83c3b1da280f46b9b7dc8e91490664072234d1e04415a7c0b` |
| `libfreetype-6.dll` | FreeType 2.13.3 | FTL (dual-licensed: FTL or GPL-2.0-or-later; see note) | `7d6fa1f11ec7fa1f10e9aa3045c7ca0f105384aacfa7fea013e7be92372e0ddc` |
| `libfribidi-0.dll` | FriBidi 1.0.16 | LGPL-2.1-or-later | `28858efac562b2edb8061525365f30b7bbe7c7b68244038dfc2fce768c3c384e` |
| `libharfbuzz-0.dll` | HarfBuzz 10.2.0 | MIT ("Old MIT") | `24c8734d7f0bacaf544e9ef9aec1b41ee0172be9574addf9b2f32f1313904327` |
| `libshaderc_shared.dll` | shaderc v2024.1 | Apache-2.0 | `1d4445e3564d033e69ff0777b356a5eca090df5f3dbe35a3de611e49ef524ad3` |
| `libSPIRV-Tools-shared.dll` | SPIRV-Tools (built as a shaderc dependency; no separate version record) | Apache-2.0 (see note) | `64515c6e324d6842fa2fcc82148ea7c5285cdffd8e6c7bded11ae7be66009e67` |
| `libspirv-cross-c-shared.dll` | SPIRV-Cross vulkan-sdk-1.3.296.0 | Apache-2.0 | `fc46049acaacc75a2d2aef54372d770982cc2a1bef0860a02ebd4546849da957` |
| `zlib1.dll` | zlib 1.3.1 | Zlib | `b76a6ab53784d28090b6d36cb22c61befecd8e60ab86532cc97eceebb74c009d` |

Notes:

- **FreeType (FTL):** FreeType is dual-licensed (FTL or GPL-2.0-or-later).
  Under the FTL, the FreeType project asks that the product documentation
  credit the FreeType Project (the FTL "advertising" clause). Whether and
  where this credit is required for this product is *pending* confirmation
  at the License Gate.
- **SPIRV-Tools:** the native lock file records no separate component,
  version or license for `libSPIRV-Tools-shared.dll` and maps it to shaderc.
  The SPIRV-Tools source vendored by shaderc v2024.1 (shaderc `DEPS` pins
  revision `dd4b663e13c07fea4fbb3f70c1c91c86731099f7`) carries the Apache
  License 2.0 text. The exact version string is still *pending*.

### 3.4 MinGW-w64 runtime (3 DLLs)

| DLL | Component | License | SHA-256 (n7.1.1 baseline) |
|---|---|---|---|
| `libgcc_s_seh-1.dll` | GCC runtime (libgcc), from the Debian MinGW-w64 GCC runtime package | GPL-3.0-or-later WITH GCC-exception-3.1 | `172cfdc9d83703ec0a0ca2cee08f6cf2a166b801717ee51a56b3a63b36bc2f83` |
| `libstdc++-6.dll` | GCC C++ runtime (libstdc++-v3), from the Debian MinGW-w64 GCC runtime package | GPL-3.0-or-later WITH GCC-exception-3.1 | `5fe5d4d8f6636eb6f2dc55be99dc5dc8a6c40db1abdf592e84480d1e6985abd0` |
| `libwinpthread-1.dll` | mingw-w64 winpthreads, from the Debian mingw-w64 development package | MIT (Expat) for most files; some files BSD-3-Clause (Lockless Inc.), BSD-3-Clause, or public domain (see note) | `fc3cd567190f3f24e8201c2e1602f7d1f1e583a572efb7dbd8746d7928538e94` |

The native lock file lists these three DLLs as unmapped, but their origin and
licenses can be checked on the build system:

- `libgcc_s_seh-1.dll` and `libstdc++-6.dll` are byte-identical (same
  SHA-256) to the copies shipped in the Debian package
  `gcc-mingw-w64-x86-64-posix-runtime` version `14.2.0-19+27+b1` (source
  package `gcc-mingw-w64`). That package's copyright file states that the
  GCC runtime libraries, including libgcc and libstdc++-v3, are licensed
  under the GNU General Public License, version 3 or later, with version
  3.1 of the GCC Runtime Library Exception.
- `libwinpthread-1.dll` is byte-identical (same SHA-256) to the copy
  shipped in the Debian package `mingw-w64-x86-64-dev` version `12.0.0-5`
  (source package `mingw-w64`). That package's copyright file licenses
  `mingw-w64-libraries/winpthreads/*` under the Expat (MIT) license, with
  these exceptions: `include/pthread.h` and `include/pthread_compat.h`
  (Lockless Inc., BSD-3-Clause), `src/libgcc/dll_math.c` (BSD-3-Clause), and
  `src/clock.c` and `src/nanosleep.c` (public domain). The test directory is
  listed separately and is not part of the library.
- These three DLLs were therefore taken from the distribution's MinGW-w64
  toolchain packages, not built from source in this project.
- License texts: see section 7. The standalone winpthreads license text is
  *open* because no upstream winpthreads license file was found on the
  build system.

### 3.5 LGPL-2.1-or-later components (summary)

FFmpeg (6 DLLs), mpv / libmpv (1 DLL), libplacebo (1 DLL) and FriBidi (1 DLL)
are LGPL-2.1-or-later. The LGPL obligations for these are tracked in section 4.

## 4. LGPL-2.1+ corresponding-source compliance checklist

"Corresponding source" here means the source that matches the distributed
binaries exactly (the fixed source), together with the build scripts,
configure/meson options and toolchain information needed to rebuild them.

| # | Item | Status |
|---|---|---|
| L1 | State clearly that LGPL libraries are used | Done in this document (sections 3.1–3.3, 3.5) |
| L2 | Include the LGPL-2.1 license text | Done — `licenses/` contains the verbatim LGPL-2.1 texts from FFmpeg n7.1.6 (`COPYING.LGPLv2.1`), mpv (`LICENSE.LGPL`), libplacebo (`LICENSE`) and FriBidi (`COPYING`), plus the license texts of the other bundled components (section 7). *Open*: a standalone upstream winpthreads license text for `libwinpthread-1.dll` was not found |
| L3 | Copyright notices of each LGPL component | *Open* — per-source copyright notices still to be collected |
| L4 | State whether the LGPL sources were modified | *Open / unverified* — to be confirmed from the build records |
| L5 | Dynamic linking and the user's ability to replace the library | Dynamic linking confirmed. Replacement path exists (separate DLLs; `DMP_LIBMPV_PATH`). A replacement test on Windows is *not tested* |
| L6 | Corresponding source that exactly matches the distributed binaries (FFmpeg, mpv v0.40.0, dependent libraries, build scripts, configure/meson options, toolchain version) | *Open* — provenance, SBOM and native lock exist for the baseline bundle; a pinned source archive and build script for the bundle to be distributed are still required |
| L7 | How the corresponding source is provided (bundled / download from the same place / written offer valid for three years) | *Pending decision* by the project owner (U3) |
| L8 | If the application shows copyright information at runtime, include the library notices there | *Open* — existence of such a screen not yet checked |
| L9 | Relationship between Apache-2.0 components and the LGPL version | *Open* — to be reviewed at the License Gate |
| L10 | Relinking material for the application (only if LGPL section 6(a) is chosen) | To be re-checked if the shared-library approach of section 6(b) is not used |

## 5. FFmpeg n7.1.6 rebuild (Phase B-1)

Phase B-1 replaces FFmpeg n7.1.1 with **n7.1.6** to fix CVE-2026-125239
(KI-032). The rebuild built n7.1.6 together with mpv v0.40.0 using the same
toolchain ("Option B"). The SHA-256 values in this section are the measured
values of the rebuilt bundle. The n7.1.1 baseline values in section 3 are
kept unchanged as the historical record.

### 5.1 Sources and security fix

- FFmpeg source: n7.1.6, commit `bfc1195a2bc9b3d88cd4d1fddfb23193a6ef08ee`.
- The fix for **CVE-2026-125239**, commit
  `de333a373fa067be1ca330b27da8caec639cda90` (`de333a373f`,
  "avcodec/dxva2_hevc: reject tile counts the DXVA picture parameters cannot
  hold"), is included in n7.1.6 (confirmed as an ancestor of the built
  source).
- mpv source: v0.40.0, commit `e48ac7ce08462f5e33af6ef9deeac6fa87eef01e`
  (unchanged version).
- New bundle build ID: not assigned in the recorded rebuild evidence.

### 5.2 Build options (n7.1.6 bundle)

- **FFmpeg:** `--disable-gpl --disable-nonfree --disable-version3
  --enable-shared --disable-static --disable-programs --disable-doc
  --disable-debug --enable-d3d11va --enable-dxva2 --enable-zlib
  --disable-bzlib`. Recorded result: `FFMPEG_LICENSE` = "LGPL version 2.1 or
  later", `CONFIG_GPL` = 0, `CONFIG_NONFREE` = 0, `CONFIG_VERSION3` = 0.
- **mpv:** `-Dgpl=false -Dlua=disabled` (among other options). Recorded
  result: `HAVE_GPL` = 0, `HAVE_LUA` = 0.

### 5.3 DLL SHA-256 (n7.1.6 bundle, 19 DLLs)

Rebuilt (7):

| DLL | Component / version (n7.1.6 bundle) | License | SHA-256 (n7.1.6 bundle) |
|---|---|---|---|
| `avcodec-61.dll` | FFmpeg n7.1.6 · 61.19.101 | LGPL-2.1-or-later | `ad79b449c326c0a08fc0867e81274c6b17296f81842bac90e33f304773a88aaa` |
| `avformat-61.dll` | FFmpeg n7.1.6 · 61.7.103 | LGPL-2.1-or-later | `c0f1589bd1a0e2077f84a1fbe11f3052daaa1eeb9133edbf94a200994bc03fe6` |
| `avutil-59.dll` | FFmpeg n7.1.6 · 59.39.100 | LGPL-2.1-or-later | `1a6e4c78c050b37e2eef48c2852fffdfe28648c4fbb7b2c0f0b792d5055cad8c` |
| `avfilter-10.dll` | FFmpeg n7.1.6 · 10.5.100 | LGPL-2.1-or-later | `c255c25c26510651d1afda856341406b87bfe9c2d82ff3f698e8c60e71114d6a` |
| `swresample-5.dll` | FFmpeg n7.1.6 · 5.3.100 | LGPL-2.1-or-later | `2b851dbf5401a4980d2a9ce9b92a1e3d1d516dac126c2854446c53042675f730` |
| `swscale-8.dll` | FFmpeg n7.1.6 · 8.3.100 | LGPL-2.1-or-later | `a71f02cca7bd965b4591416b264307fbbfd188330d6b4c92e91fc6cba38c0bf1` |
| `libmpv-2.dll` | mpv v0.40.0 (rebuilt against n7.1.6) | LGPL-2.1-or-later | `8fda8c84e34b6090f0fa82b2c8116ae30796cc4021c1d069961ccb6403fd5727` |

Carried over unchanged from the n7.1.1 baseline `BLD-20260905-NATIVE-002`
(12; identical SHA-256):

| DLL | Component / version | License | SHA-256 (n7.1.6 bundle) |
|---|---|---|---|
| `libplacebo-349.dll` | libplacebo v7.349.0 | LGPL-2.1-or-later | `bb836a66fbf23d0fdfc499c06860eeb7c775e3ed7f3fdc164f484dc1555ca13a` |
| `libass-9.dll` | libass 0.17.3 | ISC | `d2532b3f77e134d83c3b1da280f46b9b7dc8e91490664072234d1e04415a7c0b` |
| `libfreetype-6.dll` | FreeType 2.13.3 | FTL (dual-licensed; see section 3.3) | `7d6fa1f11ec7fa1f10e9aa3045c7ca0f105384aacfa7fea013e7be92372e0ddc` |
| `libfribidi-0.dll` | FriBidi 1.0.16 | LGPL-2.1-or-later | `28858efac562b2edb8061525365f30b7bbe7c7b68244038dfc2fce768c3c384e` |
| `libharfbuzz-0.dll` | HarfBuzz 10.2.0 | MIT ("Old MIT") | `24c8734d7f0bacaf544e9ef9aec1b41ee0172be9574addf9b2f32f1313904327` |
| `libshaderc_shared.dll` | shaderc v2024.1 | Apache-2.0 | `1d4445e3564d033e69ff0777b356a5eca090df5f3dbe35a3de611e49ef524ad3` |
| `libSPIRV-Tools-shared.dll` | SPIRV-Tools (shaderc dependency) | Apache-2.0 (see section 3.3) | `64515c6e324d6842fa2fcc82148ea7c5285cdffd8e6c7bded11ae7be66009e67` |
| `libspirv-cross-c-shared.dll` | SPIRV-Cross vulkan-sdk-1.3.296.0 | Apache-2.0 | `fc46049acaacc75a2d2aef54372d770982cc2a1bef0860a02ebd4546849da957` |
| `zlib1.dll` | zlib 1.3.1 | Zlib | `b76a6ab53784d28090b6d36cb22c61befecd8e60ab86532cc97eceebb74c009d` |
| `libgcc_s_seh-1.dll` | GCC runtime (libgcc), Debian MinGW-w64 GCC runtime package | GPL-3.0-or-later WITH GCC-exception-3.1 | `172cfdc9d83703ec0a0ca2cee08f6cf2a166b801717ee51a56b3a63b36bc2f83` |
| `libstdc++-6.dll` | GCC C++ runtime (libstdc++-v3), Debian MinGW-w64 GCC runtime package | GPL-3.0-or-later WITH GCC-exception-3.1 | `5fe5d4d8f6636eb6f2dc55be99dc5dc8a6c40db1abdf592e84480d1e6985abd0` |
| `libwinpthread-1.dll` | mingw-w64 winpthreads, Debian mingw-w64 development package | MIT (Expat), with some BSD-3-Clause and public-domain files (see section 3.4) | `fc3cd567190f3f24e8201c2e1602f7d1f1e583a572efb7dbd8746d7928538e94` |

The six FFmpeg DLL names (SONAME) are unchanged. Compared with the baseline,
avfilter changed from 10.4.100 to 10.5.100 and avformat from 61.7.100 to
61.7.103; the other FFmpeg library versions are the same.

### 5.4 Verification status (n7.1.6 bundle)

- Static binary and license checks of the rebuilt bundle: PASS (19 PE32+
  x64 DLLs, SONAME unchanged, no unresolved imports, no remaining n7.1.1
  strings, LGPL-2.1-or-later strings present).
- Independent binary review: **CONDITIONAL PASS** — the static content
  review of the bundle was met; at the time of that review the Windows
  runtime, WPF and CI checks were not yet covered, and the review is not an
  approval to distribute.
- Windows runtime verification (Windows Release/x64, isolated `--data-dir`
  runs): **PASS** — 17 launches / 17 exits, all `ExitCode=0`; Smoke A/B and
  the regression checks passed; the rebuilt native DLLs were loaded from the
  application folder.
- `hwdec-codecs=h264,vc1,vp8,vp9,av1,prores` was observed in all 17 cases, so
  HEVC hardware decoding stays excluded (SEC-HEVC-01). **C8 HEVC HOLD is
  still maintained**; no HEVC verdict is given (see section 9).
- This documentation commit itself ran no build or test.

## 6. .NET and NuGet

- **Product NuGet dependencies: 0.** None of the product projects
  (Contracts, Platform, Playback, Engine.Mpv, Shell) has a
  `PackageReference`.
- The deployment is **framework-dependent**: the .NET runtime is **not**
  bundled. The recorded deployment output references the
  `Microsoft.NETCore.App` and `Microsoft.WindowsDesktop.App` 10.0.0
  frameworks and contains no runtime DLLs.
- **Test-only** NuGet packages, which are **not** part of the distributed
  product: `Microsoft.NET.Test.Sdk` 17.14.1, `xunit` 2.9.3,
  `xunit.runner.visualstudio` 3.1.4.
- If the deployment is later changed to self-contained, a notice for the
  .NET runtime (MIT) must be added.

## 7. License texts

The `licenses/` folder contains verbatim copies of upstream license files
(byte-identical to the originals; nothing was edited or summarized). The
table maps each of the 19 bundled DLLs to its license file(s). The mapping
applies to both the n7.1.1 baseline (section 3) and the n7.1.6 bundle
(section 5), because the 12 carried-over DLLs are identical and the rebuilt
FFmpeg and mpv versions keep the same licenses.

| DLL(s) | License | License file(s) |
|---|---|---|
| `avcodec-61.dll`, `avformat-61.dll`, `avutil-59.dll`, `avfilter-10.dll`, `swresample-5.dll`, `swscale-8.dll` | LGPL-2.1-or-later | [`licenses/FFmpeg-COPYING.LGPLv2.1`](licenses/FFmpeg-COPYING.LGPLv2.1) |
| `libmpv-2.dll` | LGPL-2.1-or-later (built with `-Dgpl=false`) | [`licenses/mpv-LICENSE.LGPL`](licenses/mpv-LICENSE.LGPL) |
| `libplacebo-349.dll` | LGPL-2.1-or-later | [`licenses/libplacebo-LICENSE`](licenses/libplacebo-LICENSE) |
| `libfribidi-0.dll` | LGPL-2.1-or-later | [`licenses/fribidi-COPYING`](licenses/fribidi-COPYING) |
| `libass-9.dll` | ISC | [`licenses/libass-COPYING`](licenses/libass-COPYING) |
| `libfreetype-6.dll` | FTL (dual-licensed; see section 3.3) | [`licenses/FreeType-FTL.TXT`](licenses/FreeType-FTL.TXT) |
| `libharfbuzz-0.dll` | MIT ("Old MIT") | [`licenses/harfbuzz-COPYING`](licenses/harfbuzz-COPYING) |
| `libshaderc_shared.dll` | Apache-2.0 | [`licenses/shaderc-LICENSE`](licenses/shaderc-LICENSE) |
| `libSPIRV-Tools-shared.dll` | Apache-2.0 | [`licenses/SPIRV-Tools-LICENSE`](licenses/SPIRV-Tools-LICENSE) |
| `libspirv-cross-c-shared.dll` | Apache-2.0 | [`licenses/SPIRV-Cross-LICENSE`](licenses/SPIRV-Cross-LICENSE) |
| `zlib1.dll` | Zlib | [`licenses/zlib-LICENSE`](licenses/zlib-LICENSE) |
| `libgcc_s_seh-1.dll`, `libstdc++-6.dll` | GPL-3.0-or-later WITH GCC-exception-3.1 | [`licenses/GPL-3`](licenses/GPL-3), [`licenses/GCC-Runtime-Library-Exception-3.1.txt`](licenses/GCC-Runtime-Library-Exception-3.1.txt) |
| `libwinpthread-1.dll` | MIT (Expat), with some BSD-3-Clause and public-domain files (section 3.4) | *Open* — no upstream winpthreads license file was found on the build system |

Provenance of the files in `licenses/`:

- FFmpeg: `COPYING.LGPLv2.1` from the FFmpeg n7.1.6 source tree used for the
  rebuild. (The FFmpeg n7.1.1 copy differs only in form-feed characters.)
- mpv: `LICENSE.LGPL` from the mpv v0.40.0 source tree.
- libplacebo, FriBidi, libass, FreeType (`docs/FTL.TXT`), HarfBuzz, shaderc,
  SPIRV-Tools (the copy vendored by shaderc), SPIRV-Cross and zlib: the
  license file in each project's source tree used for the baseline build.
- `GPL-3`: the GNU General Public License version 3 text from the Debian
  common license files.
- `GCC-Runtime-Library-Exception-3.1.txt`: the GCC Runtime Library
  Exception, version 3.1, copied unchanged as a contiguous block from the
  copyright file of the Debian MinGW-w64 GCC runtime package. No standalone
  `COPYING.RUNTIME` file was available.

Open items for the License Gate:

- Standalone winpthreads license text for `libwinpthread-1.dll` (*open*).
- Whether the FreeType FTL credit is required, and where (*pending*,
  section 3.3).
- User decisions still pending: how the corresponding source is provided
  (L7 / U3), the H.264/HEVC patent-codec distribution policy (U2), and the
  final gate for external release (U4).

## 8. No warranty

The third-party components are provided by their authors under their own
licenses, without warranty, as stated in those licenses. The application
itself is provided under the MIT License (see [`LICENSE`](LICENSE)).

## 9. Patent-related codecs (H.264/HEVC) — separate from open-source licensing

Open-source copyright licenses (LGPL-2.1+, MIT, Apache-2.0, ISC, Zlib, FTL)
and patent licenses are **separate matters**:

- LGPL, MIT, Apache-2.0 and the other licenses above are **copyright**
  licenses. They do **not** grant rights under patents covering H.264/AVC or
  HEVC. Complying with the LGPL does not resolve patent questions.
- The MIT License of the application has no patent clause. (An Apache-2.0
  patent grant, where present, covers patents held by contributors; it is not
  a license from the H.264/HEVC patent pools.)

Current state of the bundled FFmpeg build (from the recorded build
configuration): the software H.264 decoder and the software HEVC decoder are
enabled, and the DXVA2, D3D11VA and D3D11VA2 hardware accelerators for
H.264/HEVC are enabled. Software H.264/HEVC decoders and hardware-acceleration
code are therefore present in the binaries.

- **SEC-HEVC-01:** the application sets `hwdec-codecs` to
  `h264,vc1,vp8,vp9,av1,prores`, which excludes HEVC from hardware decoding;
  HEVC is decoded in software.
- **KI-032** (FFmpeg CVE-2026-125239) is **Open**.
- **C8 HEVC HOLD:** HEVC remains on HOLD; no HEVC verdict is given.
- The FFmpeg n7.1.6 rebuild (section 5) includes the CVE-2026-125239 fix
  (`de333a373f`), but the **SEC-HEVC-01 mitigation and the C8 HEVC HOLD stay
  in place** until a separate decision is made. Phase B-1 does not lift them.
- Hardware decoding is delegated to the OS/GPU decoder (D3D11VA/DXVA2);
  software decoding is done by the bundled FFmpeg decoders. In both cases,
  the patent assessment depends on distribution form, region and commercial
  use, and is subject to legal review.

Before any external distribution, the patent-codec distribution policy is
decided at a separate gate by the project owner, independently of the License
Gate.

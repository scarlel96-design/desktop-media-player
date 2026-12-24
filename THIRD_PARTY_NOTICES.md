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
| `libgcc_s_seh-1.dll` | MinGW-w64 / GCC runtime | Not recorded (*open*) | `172cfdc9d83703ec0a0ca2cee08f6cf2a166b801717ee51a56b3a63b36bc2f83` |
| `libstdc++-6.dll` | MinGW-w64 / GCC runtime | Not recorded (*open*) | `5fe5d4d8f6636eb6f2dc55be99dc5dc8a6c40db1abdf592e84480d1e6985abd0` |
| `libwinpthread-1.dll` | MinGW-w64 runtime | Not recorded (*open*) | `fc3cd567190f3f24e8201c2e1602f7d1f1e583a572efb7dbd8746d7928538e94` |

The native lock file lists these three DLLs as unmapped. Their license terms
(for example, whether the GCC Runtime Library Exception applies) have not been
confirmed from the original sources yet and must be confirmed before external
distribution.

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
| L2 | Include the LGPL-2.1 license text | *Open* — a `licenses/` folder with the LGPL-2.1 text (mpv `LICENSE.LGPL`, FFmpeg `COPYING.LGPLv2.1`) is planned but not part of this commit |
| L3 | Copyright notices of each LGPL component | *Open* — per-source copyright notices still to be collected |
| L4 | State whether the LGPL sources were modified | *Open / unverified* — to be confirmed from the build records |
| L5 | Dynamic linking and the user's ability to replace the library | Dynamic linking confirmed. Replacement path exists (separate DLLs; `DMP_LIBMPV_PATH`). A replacement test on Windows is *not tested* |
| L6 | Corresponding source that exactly matches the distributed binaries (FFmpeg, mpv v0.40.0, dependent libraries, build scripts, configure/meson options, toolchain version) | *Open* — provenance, SBOM and native lock exist for the baseline bundle; a pinned source archive and build script for the bundle to be distributed are still required |
| L7 | How the corresponding source is provided (bundled / download from the same place / written offer valid for three years) | *Pending decision* by the project owner |
| L8 | If the application shows copyright information at runtime, include the library notices there | *Open* — existence of such a screen not yet checked |
| L9 | Relationship between Apache-2.0 components and the LGPL version | *Open* — to be reviewed at the License Gate |
| L10 | Relinking material for the application (only if LGPL section 6(a) is chosen) | To be re-checked if the shared-library approach of section 6(b) is not used |

## 5. Pending update: FFmpeg n7.1.6 rebuild (Phase B-1)

Phase B-1 plans to replace FFmpeg n7.1.1 with **n7.1.6** to fix
CVE-2026-125239 (KI-032). The recommended approach rebuilds n7.1.6 together
with mpv v0.40.0 using the same toolchain and options, as a new bundle build
ID.

- The n7.1.6 rebuild has **not** been completed. Its DLL SHA-256 values are
  therefore **not available yet** and are deliberately left blank below.
- The n7.1.1 baseline values in section 3 stay unchanged as the historical
  record. The new bundle will be recorded in parallel, not by overwriting
  the baseline.
- Expected for n7.1.6: the six FFmpeg DLL names (SONAME) stay the same;
  avfilter changes from 10.4.100 to 10.5.100 and avformat from 61.7.100 to
  61.7.103; the other FFmpeg library versions stay the same.

Fill in after the Build Bot completes the n7.1.6 rebuild (follow-up commit):

| DLL | Component / version (n7.1.6 bundle) | License | SHA-256 (n7.1.6 bundle) |
|---|---|---|---|
| New bundle build ID | *pending* | — | bundle zip: *pending* |
| `avcodec-61.dll` | FFmpeg n7.1.6 · 61.19.101 (expected) | LGPL-2.1-or-later | *pending* |
| `avformat-61.dll` | FFmpeg n7.1.6 · 61.7.103 (expected) | LGPL-2.1-or-later | *pending* |
| `avutil-59.dll` | FFmpeg n7.1.6 · 59.39.100 (expected) | LGPL-2.1-or-later | *pending* |
| `avfilter-10.dll` | FFmpeg n7.1.6 · 10.5.100 (expected) | LGPL-2.1-or-later | *pending* |
| `swresample-5.dll` | FFmpeg n7.1.6 · 5.3.100 (expected) | LGPL-2.1-or-later | *pending* |
| `swscale-8.dll` | FFmpeg n7.1.6 · 8.3.100 (expected) | LGPL-2.1-or-later | *pending* |
| `libmpv-2.dll` | mpv v0.40.0 (rebuilt against n7.1.6) | LGPL-2.1-or-later | *pending* |
| Other DLLs (section 3.3, 3.4) | unchanged sources; SHA-256 to be re-recorded | as in section 3 | *pending* |

Build and runtime verification of the n7.1.6 bundle: Windows NOT TESTED.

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

The full license texts (LGPL-2.1, Apache-2.0, MIT, ISC, Zlib, FTL and
others as applicable) are planned for a `licenses/` folder. That folder is
**not** included in this commit (see L2).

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
- Replacing FFmpeg with n7.1.6 fixes CVE-2026-125239 at source level, but
  the **SEC-HEVC-01 mitigation and the C8 HEVC HOLD stay in place** until a
  separate decision is made. Phase B-1 does not lift them.
- Hardware decoding is delegated to the OS/GPU decoder (D3D11VA/DXVA2);
  software decoding is done by the bundled FFmpeg decoders. In both cases,
  the patent assessment depends on distribution form, region and commercial
  use, and is subject to legal review.

Before any external distribution, the patent-codec distribution policy is
decided at a separate gate by the project owner, independently of the License
Gate.

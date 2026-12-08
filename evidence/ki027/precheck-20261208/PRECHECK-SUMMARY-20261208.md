> 공개본: 계정명 1건을 <사용자>로 치환(검수 지적), PNP 인스턴스 ID 2건 VEN/DEV까지만 남김 — 원본 SHA ce5b11011173978a22230ba7a4505e16aa0f3202322901181930765441a31f70

# KI-027 sub-PC READ-ONLY precheck, 2026-12-08 (KST)

Order: 총괄 2026-12-08 10:42 KST "resume declared", precheck only. Sub-PC f24e229e (connected).
Nothing was measured: no P1/P2/P3, no player launch, no sha_check run, no delete, no push. Nothing was written on the sub-PC by this precheck.
The only sub-PC files besides dmp-test that appeared are the tool's own output captures under C:\Users\<사용자>\agent-tools\ (92b1d16f…, 4326c1c1…, ddbf0cc8…), which the Shell tool creates automatically. They were not deleted.
Desktop was not listed. No PNG exists in dmp-test (grep png = 0).

## 1) Codex activity (10:44:30 -> 10:44:40 KST, 10 s)
| pid | name | start | dCPU 10 s | window |
|---|---|---|---|---|
| 10916 | codex | 2026-12-08 05:28:29 | 0.17 | no |
| 24868 | codex | 2026-12-05 16:09:19 | 0.22 | no |
| 39464 | codex | 2026-12-05 16:09:12 | 0.02 | no |
| 36808 | codex-code-mode-host | 2026-12-05 16:12:03 | 0 | no |
| 42620 | codex-computer-use-swift | 2026-12-05 16:09:20 | 0 | no |
| 49164 | CodexQueueStudioPro (2) | 2026-12-05 16:08:35 | 0 | no |
| 9460 | codex-windows-sandbox-service | n/a | 0 | no |
- player=0, typeperf=0.
- Assessment: low background-level CPU (max 0.22 s per 10 s, about 2 % of one core), no windows. On 2026-11-27 the idle baseline was <=0.05. Two codex processes were slightly above that baseline, but nothing suggests active work. Judgement call: proceeded with the read-only checks. 총괄 may disagree.

## 2) OS / PowerShell / disk / GPU
- OS=Microsoft Windows 11 Pro Version=10.0.26300 Build=26300
- Session PowerShell host: PSVersion 5.1.26100.10068 edition=Desktop (Windows PowerShell 5.1). powershell.exe ProductVersion=10.0.26100.9818.
- pwsh=7.7.0 (WindowsApps).
- C: free_GB=62.2 used_GB=1844.24
- GPU (Win32_VideoController):
  - StarDesk Virtual Display Adapter PNP=ROOT\DISPLAY\0000 driver=18.43.12.322
  - NVIDIA GeForce RTX 3050 Laptop GPU PNP=PCI\VEN_10DE&DEV_25A2&…(생략) driver=32.0.16.1714
  - Intel(R) UHD Graphics 770 PNP=PCI\VEN_8086&DEV_A780&…(생략) driver=32.0.101.7092
- hp[0] vendor: NOT DETERMINED directly. The P0 spike logs (K0 x3, KP x1; run dir + data\) contain gpu_probe_lines=0, because gpu_probe is logged by the K2 HighPerformance condition, which has not run. The player was not launched.
  - Indirect evidence: the existing P0 K0 run1 spike.log has `gpu_policy pref=Auto adapter=none reason=default`, and `gpu_device name=NVIDIA GeForce RTX 3050 Laptop GPU` (L34, L35).
  - WMI shows a physical NVIDIA adapter with VEN_10DE.
  - Conclusion: hp[0]=10de is UNVERIFIED in this precheck. It is consistent with the NVIDIA adapter being present and being the Auto render device.

## 3) Lumen build exe + libmpv / FFmpeg DLLs (SHA-256 via .NET SHA256)
KI-027\B (DIAG 0dd719d):
| SHA-256 | bytes | LastWrite | filever | path |
|---|---|---|---|---|
| 613f5b754273289b4be95a156f5a2d414e0931d93d05730f06037249b407304b | 163328 | 2026-11-11 14:35:32 | 1.0.0.0 | KI-027\B\x\DesktopMediaPlayer.Shell.exe |
| 3d8ea3716b7edf9c8bd9ac6abe4fd34c966407dcebf57647e65068f88e954cf0 | 15389184 | 2026-10-31 06:18:28 | 61.19.101 | KI-027\B\x\native\win-x64\avcodec-61.dll |
| 7308f9b0e60b2535d54023a14c18982dc55b2932e5067d382bb1f3bc73ea9515 | 4184576 | 2026-10-31 06:18:28 | 10.4.100 | KI-027\B\x\native\win-x64\avfilter-10.dll |
| e8846adcef16573d95fcba33906a2a0520548090cf2eaa36f72923d9c4049b22 | 2592256 | 2026-10-31 06:18:28 | 61.7.100 | KI-027\B\x\native\win-x64\avformat-61.dll |
| c46986adf99d637880c1eda38babee8b7319c26091081b45b06494f3fca7efe1 | 1060864 | 2026-10-31 06:18:28 | 59.39.100 | KI-027\B\x\native\win-x64\avutil-59.dll |
| ef8cbb703f38a4198c5c313c34a0c5a34c834e62886826f30d15b8dfb10748f6 | 3492761 | 2026-10-31 06:18:28 | v0.40.0 | KI-027\B\x\native\win-x64\libmpv-2.dll |
| be4366ca1ebaabc214680e2c5a2e894678eb01abd48e85dd0c120bc52e550005 | 124928 | 2026-10-31 06:18:28 | 5.3.100 | KI-027\B\x\native\win-x64\swresample-5.dll |
| b6411ecca7e5a9ad5519a15d209e20c0db3b650f39e7fc9bdc853fb37dce3698 | 670208 | 2026-10-31 06:18:28 | 8.3.100 | KI-027\B\x\native\win-x64\swscale-8.dll |
DIAG zip: KI-027\B\dmp-BLD-20261111-PHASEA-SECHEVC01-004-DIAG-0dd719d.zip, 29580630 B, f3c7cc6bdfaed283fe3a85af52863c885c32dcf35d7ecbab20f3a0240248ff14

Other Lumen builds inside dmp-test:
- BLD-20261104-PHASEA-DIAGGPUPROBE-001-DIAG\DesktopMediaPlayer.Shell.exe: d9a6bd4091dec1405e7c7ab0342f491c57011569014fcd90aa4cdc918def7d03
- dmp-BLD-20261031-PHASEA-DIAGGPUFB-001-47aacb8\DesktopMediaPlayer.Shell.exe: 24ccf4a9455734cee4fec9e1b94f63baa7455af9dbb09c527170c6bd674be537
- The libmpv/FFmpeg DLL SHAs in both of these builds are identical to the KI-027\B values above (see raw-03 section 4).

## 4) dmp-test inventory (recursive)
entries_total=290, files=248, dirs=42, bytes=671069871. Full list with SHA-256, size and LastWriteTime: raw-03 section 4. No PNG.
| area | files | bytes |
|---|---|---|
| (dmp-test root files: KI027-staging-before/predelete/postdelete.txt) | 3 | 6281 |
| BLD-20261104-PHASEA-DIAGGPUPROBE-001-DIAG (+native) | 32 | 82745271 |
| dmp-BLD-20261031-PHASEA-DIAGGPUFB-001-47aacb8 (+native) | 32 | 82769883 |
| harness\ (dmp_probe_run.ps1, older probe harness) | 1 | 4163 |
| media\ (S1.mp4, S2.mp4; older clips) | 2 | 39065772 |
| KI-027\ root files (KI027-EXPECTED-SHA.txt, ki027_sha_check.ps1) | 2 | 13952 |
| KI-027\B | 33 | 112380541 |
| KI-027\harness | 29 | 88000 |
| KI-027\media | 2 | 353342849 |
| KI-027\results | 110 | 484326 |
| KI027-evidence\ (results-afterP0.zip, subpc-harness-sha-afterP0.txt) | 2 | 118833 |
- KI-027\results holds only P0-era files (latest LastWriteTime 2026-11-27 02:04:26). There are no P1 run dirs.
- KI-027-staging: TestPath=False. KI-027-archive: TestPath=False.
- results-afterP0.zip on the sub-PC = 3d20ab1812c7e720c6f23bca2569f4557956bcf90b234553356ea657d5c03fa4, the same value as the box copy on 11-27.

## 5) KI-027 prerequisites
- Clips in KI-027\media: exactly 2.
  - AV1: 252482157 B, 5a1eeb7732c75e6d673dbabfc5547805ef9a8489174cf805ee2ebb31a5f1a2f8, MATCH
  - ctl: 100860692 B, 5aedcdcc80324929cc97f7ac0a1414a582259eeb6b5c8669b9a7d630140b37c5, MATCH
- Expected list on the sub-PC, KI-027\KI027-EXPECTED-SHA.txt: sha 7249404b51298f3b1d4ba46a678b36a2507dbf303a4b3a97a01a9010a9de7d26, lines=64, CR=0. This equals the SoT value (scribe-builds docs/known-issues/KNOWN_ISSUES.md L637).
  - The box copy /workspace/ki027-v02r2-work/KI027-EXPECTED-SHA-64.txt is LOST (box reset recorded in SoT 4ae117a, 2026-12-02). The comparison used the sub-PC copy, whose file SHA equals the SoT value.
- List comparison: LIST_OK=64 MISMATCH=0 MISSING=0. EXTRA_COUNT=0 (results\ and the 2 root files excluded).
- Root script ki027_sha_check.ps1 = 4cf91a87da79c548df5ef54c4908ffae7fa0cb319501e4adfcd443f4f1471d71 = SoT.
- results SHA checks: pre1 PASS, pre2 PASS (11-27). No post.
- Tools: typeperf present (C:\windows\system32\typeperf.exe). The harness references typeperf (ki027_run.ps1 L199, lib.ps1 L89). ffprobe/ffmpeg are NOT_FOUND on PATH, and no harness reference to ffprobe was found. So no missing tool was identified.
- Box side: /workspace/perf-harness-ki034 (be9974a, B1-r2 aggregator), /workspace/evidence/ki027 and the plan tree are LOST (SoT 4ae117a). The sub-PC KI-027 tree is intact.

## Missing / open
- hp[0]=10de: UNVERIFIED (not determinable read-only without K2 runs).
- Box harness be9974a and box evidence lost. Needed for P0/P1 aggregation on the box; sub-PC copy of results-afterP0.zip exists.
- NOT TESTED: P1, P2, P3, post SHA check, ki027_sha_check re-run today (not run, to avoid writing results), Windows measurement.

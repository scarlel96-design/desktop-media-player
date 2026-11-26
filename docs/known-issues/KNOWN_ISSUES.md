# Known Issues — KI-2026-09-05-043

| Updated | 2026-10-20 02:30 KST (이전 헤더 2026-09-05 04:58 KST, 이력 보존) |

| ID | Sev | Issue | Status |
|----|-----|-------|--------|
| KI-032 | High | FFmpeg CVE-2026-125239: 조작된 HEVC 비트스트림이 DXVA2/D3D11VA HW 디코드 중 힙 버퍼 오버플로(`ff_dxva2_hevc_fill_picture_parameters()`) | **Open** — 2026-11-10 신규 등재(총괄 Gate SEC-TRA-20261110-001). 번들 FFmpeg n7.1.1 + `hwdec=d3d11va,d3d11va-copy` + `hwdec-codecs` 기본값(hevc 포함)으로 정적 분석상 해당(per 수석, `/workspace/rca/SEC-TRA-20261110-001-ARCH.md` SHA-256 `45180c528ee8ae8102689e673885e272eb0045df4db432ad268c15f4f8308c26`). 완화: Atomic SEC-HEVC-01(`hwdec-codecs`에서 hevc 제외, `ytdl=no`, `load-scripts=no`) 진행 중, 미완료. 근본 해결: 상류 FFmpeg 수정 대기(PR #25136 미병합, 수정 릴리스 없음). 상향은 HOLD, 백포트는 상류 지연 시 별도 승인. 4K HEVC SW 디코드 CPU 부하 미측정 · Windows NOT TESTED |
| KI-032 (완화 보충) | High | 위 KI-032 행의 완화 문구 보충 (2026-11-10 10:34 KST, 총괄 ACCEPT) | **Open** — 위 행의 "완화: Atomic SEC-HEVC-01(`hwdec-codecs`에서 hevc 제외, `ytdl=no`, `load-scripts=no`)" 묶음은 둘로 나뉘었다(수석 분리 제안, 총괄 ACCEPT). ① SEC-YTDL-01(`ytdl=no`, `load-scripts=no`): Low-risk, 기존 흐름, Soft Closed 시 Canonical 후보. ② SEC-HEVC-01(`hwdec-codecs`에서 hevc 제외만): High-risk 후보 빌드로 보류, 성능 4K HEVC SW 디코드 측정과 사용자 해상도 Windows 확인 전 Soft Closed 불가. CVE-2026-125239 직접 완화는 ②이며, ①만으로는 이 KI의 HEVC 경로가 완화되지 않는다. 둘 다 미완료 · Windows NOT TESTED |
| KI-031 | Medium | 고해상도 영상에서 시크 후 약 1초 끊김 | **Open · 원인 확정(CONFIRMED)** — 2026-11-05 수석 판정·총괄 승인. 정밀(exact) 시크 디코드 비용(H-1 하네스 L5: 4K AV1 exact p90 약 976ms, keyframe p90 약 79ms). 수정은 SEEKPOL에서 진행(PENDING), Soft 검증 후 Windows 확인 1회 필요. 챕터·재개 등 남는 absolute Exact 시크는 후속 KI 후보 · Windows NOT TESTED |
| KI-031 (이전 판정) | Low | 고해상도 영상에서 시크 후 약 1초 끊김 (Known Limitation) | **SUPERSEDED (2026-11-05)** — 원문: Open (Known Limitation) — L1 사용자 관찰 · 정밀(hr) 시크 비용 의심, 원인 미검증(NOT VERIFIED) · PR #1 merge 차단 아님 |
| KI-030 | Low | 재생바 버퍼링 바 오표시 | **RESOLVED** — Windows PASS 2026-10-22 (`BLD-20261021-PHASEA-S132-001` / `e099c2e`) |
| KI-029 | Low | F2 전체화면 하단 레터박스 (사용자 피드백 2026-10-03) | **Open (등록)** — 수정 대상 S77(수석 확정 분석) · 원인 가설 미검증 · Windows 확정 없음(사용자 진술) |
| KI-028 | Med | F1 스페이스바가 키보드 포커스된 버튼을 동작시킴 | **Open (등록)** — 수정 대상 S76 · 사용자 진술, 로그/재현 정보 없음 · Windows 확정 없음 |
| KI-027 | **High** | frame-drop 초당 약 10~20 지속 (S69~S72 로그에서 반복, decoder/vo drop 0) | **Open · 고위험(High 유지)** — 2026-11-05 수석 판정·총괄 승인. gpu-next render 약 23ms로 16.7ms 예산 초과, 그중 약 71%가 cscale lanczos(L5). 완화 A5-b·VRCFG·A5-a·DIAG-GPUPROBE 모두 Soft Closed. 가설 순위 (1) iGPU cscale 예산 초과 (2) 하이브리드 구성에서 dGPU 미적용(검증 B) (3) 교차 어댑터 dither. 앱 Windows 육안 확인과 drop 재측정 전에는 Close·하향 없음 · Windows NOT TESTED · [이전 문구 보존: 원인 미확정(수석: VO 단계 누적 드롭, 가설 H1~H3 = 가설)] |
| KI-026 | Med | EOF 후 Play 버튼이 재시작하지 않음 (S72 사용자 진술 + 로그: eof_reached state=Paused 이후 Playing/Paused 전이만) | **Open (등록)** — 수정 대상 S75 · 원인은 keep-open=yes 정황(가설) · 로그에서 영상 진행 증거 없음 |
| KI-025 | Info | EOF에서 `end_file` 로그 없음 (S68 기대 reason=eof와 불일치) | **문서 정정 항목 성격** — 수석 확정 분석: keep-open=yes에 의한 정상 동작, 로그 기대 오류. 단 keep-open 값은 로그로 확인되지 않음(S72 eof_reached state=Paused 정황 일치) · Windows 확정 없음 · 삭제 없이 보존 |
| KI-024 | Med | Seek/Timeline drag stuck | **Open** — Soft SUCCESS Soft (`04b90b0`/`HOTFIX-002`) · Windows Seek-drag 실기 대기 · Soft≠PASS · **[정정 2026-10-03: 사용자 S71 진술(03:07) "정상" = 진술만, 로그 증거 일부(seek id=20 ×9, 일시정지 seek 포함)이나 Windows PASS 아님, 상태는 WINDOWS PENDING 유지]** |
| KI-023 | Soft | Usage YELLOW→ORANGE ≈28% · Missed Deadline ~11m UNKNOWN | **Open Soft** — Safe Stop prep · hotfix-only window |
| KI-022 | High | Windows FAILED-UI-BLANK (`e86f8d8`→HOTFIX `564006c`) | **Closed (mitigated Soft)** — chrome visible on HOTFIX-001 retest · Soft≠PASS · **[정정 2026-10-03: 이 행의 Closed(mitigated)는 2026-09-18 Status refresh 이후 WINDOWS RE-VALIDATION PENDING으로 대체됨(원문 보존). 사용자 S71 진술(03:07) "정상" = 진술만, 로그 증거 없음, PASS 아님]** |
| KI-021 | Soft | Usage Missed Deadline + sharp burn (GREEN→YELLOW · BOT_INVOCATION_FAILED) | **Open Soft** — ops signal · not product defect |
| KI-020 | Blocker | USAGE_RED HALT (~3% · SAFE STOP) | **Closed (mitigated)** — RESUMED Preflight PASS · GREEN 99% · 2026-09-09 ~22:12 KST · USAGE-HALT-20260906-1338 |
| KI-019 | Soft | `_positionGate` FanOut 재진입 주의 (S13 `1d00642`) | **Open Soft** — Soft note only · Atomic SUCCESS 유지 · Gate FAIL 아님 |
| KI-017 | Med | S7 handlers CS0103 | **Closed** (`9b09e10`) |
| KI-018 | Med | S7 CS1039 MediaInfoText | **Closed** (`9b09e10` / `BLD-20260905-PHASEA-006`) |
| KI-013 | Med | UX debt D1–D5 | Open |
| KI-014 | Soft | frame-drop | Open Soft |
| KI-016 | Soft | CS0108 | Open Soft |
| KI-001 | Med | 벤치 없음 | Open |
| KI-002 | High | 법무 | Open |
| KI-004 | High | License Compliance Gate | Open |

## Soft note (2026-09-06 13:32 KST)

- KI-019: S13 통합 Soft OK 시 Soft note — `_positionGate` FanOut 재진입 주의
- SoT: **KI Soft만** · Atomic SUCCESS 재오픈 금지 · Next=S14

## USAGE HALT RED (2026-09-06 13:38 KST)

- KI-020: USAGE_RED (~3% remaining · user-confirmed)
- ACTION: SAFE STOP · Phase A wake/확대 금지
- HOLD: S14 `eba8326` · Atomic SUCCESS/S15/next Atomic **보류**
- Resume: Preflight + ≥25–30% + 총괄 · `USAGE-HALT-20260906-1338`

## USAGE RESUME (2026-09-09 22:13 KST)

- KI-020 **Closed (mitigated)**: `USAGE-HALT-20260906-1338` RESUMED · Preflight PASS · GREEN 99% · obs 2026-09-09 ~22:12 KST · reset Sep 16
- Continuity ACTIVE · S14 `eba8326` resume · next=빌드 smoke · S1–S13 재실행 없음


## Usage signal (2026-09-10 00:01 KST)

- KI-021 Soft: Missed Deadline +34m (`BOT_INVOCATION_FAILED`) · ΔR −38pp/~94m · band YELLOW 45%

## Usage Missed Deadline #2 (2026-09-10 01:17 KST)

- KI-021 Soft continued: 2nd Missed Deadline +23m vs ~00:53 (`BOT_INVOCATION_FAILED`) · R=42% YELLOW · Next ~01:46


## Windows FAILED-UI-BLANK (2026-09-10 02:29 KST)

- KI-022: Shell window opens · content empty light-gray · no player chrome
- tip `e86f8d8` / `BLD-20260906-PHASEA-018` · ZIP `08712d7329360cf24c68eeb256f12cd4dc65bf95d69e27c1ce4f72fb3b297134`
- Evidence: screenshot in chat · RCA pending
- Freeze: blank-UI RCA/fix만 허용 · S19 HOLD

## KI-022 Evidence+ (2026-09-10 02:33 KST)

LocalAppData prefs+spike.log present · no MessageBox · supports H1 airspace (not crash/missing runtime).

## KI-022 spike.log (2026-09-10 02:34 KST)

native_loaded + after_init OK · no ui_unhandled · supports H1 (not native.missing this run).


## Usage ORANGE (2026-09-10 02:39 KST)

- KI-023 Soft: YELLOW→ORANGE R≈28% · ΔR −10pp/~41m · Missed ~11m UNKNOWN · SAFE STOP not yet · KI-022 hotfix-only then hard freeze

## HOTFIX-001 Windows retest (2026-09-10 02:45 KST)

- KI-022: **mitigated Soft** (chrome visible) · Soft≠PASS
- KI-024: Seek/Timeline drag stuck · Open · fix after band recovery
- UI polish: Phase A Soft defer · Blur/P1 금지
- Evidence: chrome visible · timeline `--:--`

## Usage sharp burn (2026-09-10 02:51 KST)

ORANGE 18% · ΔR −10pp/~12m · Missed +2m · hard freeze · RED≤5% SAFE STOP prep (KI-023 Soft continued).

### Missed Deadline log (2026-09-17 00:07 KST)
- 2026-09-16 ~23:36 KST: +7m · BOT_INVOCATION_FAILED · GREEN 97% same band · Next 2026-09-17 ~00:36 KST

### Missed Deadline log (2026-09-17 04:28 KST)
- 2026-09-17 ~04:27 KST: late ~4h · BOT_INVOCATION_FAILED cascade · GREEN 92% · Next 2026-09-17 ~05:27 KST

### Missed Deadline log (2026-09-17 05:42 KST)
- 2026-09-17 ~05:40 KST: late ~13m · BOT_INVOCATION_FAILED (routine ~04:57) · GREEN 88% · Next 2026-09-17 ~06:40 KST
- STOP-CAUSE 후보: Phase A Continuity Watch last fail 2026-09-16 ~17:43

## Status refresh (2026-09-18 02:04 KST)

- **KI-022**: FIX IMPLEMENTED · **WINDOWS RE-VALIDATION PENDING** (blank UI Soft tip `564006c` · not Windows PASS)
- **KI-024**: FIX IMPLEMENTED · **WINDOWS RE-VALIDATION PENDING** (Seek Soft tip `04b90b0` · not Windows PASS)

### Status refresh (2026-09-18 02:55 KST) — Canonical tip `2406143` / `BLD-20260918-INTEGRATE-001`

- **KI-022**: FIX IMPLEMENTED · WINDOWS RE-VALIDATION PENDING (still)
- **KI-024**: FIX IMPLEMENTED · WINDOWS RE-VALIDATION PENDING (still)

### OPEN Soft path (2026-09-18 03:03 KST)

- USER WINDOWS TEST REQUIRED: **path restore Soft** (실기 경로/한글·부재 파일) — S20 Soft Closure와 별도 OPEN
- KI-022 / KI-024: still FIX IMPLEMENTED · WINDOWS RE-VALIDATION PENDING

### OPEN Soft (2026-09-18 03:27 KST)

- USER WINDOWS TEST REQUIRED: **미디어키 실기** (S26 Soft Closure와 별도 OPEN)

### Correction note (2026-10-03 KST, 비서) — 총괄 요청 정정안, 삭제/축소 없음
- 표의 KI-022 'Closed (mitigated Soft)'(HOTFIX-001 retest)는 같은 문서 하단 2026-09-18 Status refresh의 'WINDOWS RE-VALIDATION PENDING'과 충돌 → **후자가 현행**. 전자는 이력으로 보존, 행에 정정 주석 추가.
- 사용자 진술(S71, 2026-10-03 03:07/03:08 및 S72 이후 로그)은 Windows PASS가 아님. 공식 상태 변경은 총괄 판정 전까지 없음.
- 신규 후보(번호 없음, 총괄 판단 대기): (1) EOF에서 `end_file` 로그 없음 — 가설 keep-open, S72 로그에서 `eof_reached state=Paused` 정황 일치(확정 아님). (2) EOF 후 Play 버튼이 재시작하지 않음(사용자 진술 + S72 로그 정황). (3) frame-drop 초당 약 10~20 지속(원인 미확정, decoder/vo drop 0). (4) F1 스페이스바가 포커스 버튼 동작. (5) F2 전체화면 하단 레터박스.

## KI-025~029 등록 (2026-10-03 ~03:58 KST, 총괄 지시: 다음 빈 번호 순서대로)
출처: 사용자 S72 Windows 로그(`S72-WINDOWS-LOG-20261003-0345.md`, sha 08ba6e80…) + 사용자 진술/피드백(총괄 relay). 원인 서술은 모두 **가설**, Windows 확정 아님, PASS 아님.
- **KI-025** EOF `end_file` 없음 — 수석 확정 분석: keep-open=yes의 정상 동작이며 S68 기대(EOF=reason=eof)가 분석 오류. KI라기보다 **문서/로그 기대 정정 항목**. S68 기록은 보존. 로그 근거: S72 `eof_reached pos=25.336397 state=Paused`, end_file 0회.
- **KI-026** EOF 후 Play 비동작 — 03:44:12 Playing → 03:44:13 Paused → 03:44:14 Playing 전이는 있으나 이후 frame 진행 증거 없음(frame-drop-delta=0 ×3). 사용자 진술: 재시작 안 됨. 대상 Atomic S75(미LOCK).
- **KI-027** frame-drop 10~20/s — decoder-drop 0, vo-drop 0, hwdec d3d11va, vo=gpu-next, container 60.0 / display 59.95 fps. 카운터는 pause→play·seek 시 0으로 초기화(delta 음수). 원인 미확정(H1~H3는 수석 가설, 원문 미수령). 고위험 Open.
- **KI-028** F1 스페이스바 → 포커스 버튼 동작 — 대상 S76(미LOCK).
- **KI-029** F2 전체화면 하단 레터박스 — 대상 S77(미LOCK).

## 2026-10-20 ~02:30 KST 갱신 (총괄 판정)
- **KI-030** 재생바에 버퍼링 바처럼 보이는 표시가 있으나, 그 지점 너머를 눌러도 실제 버퍼링은 없음. 시각적 오표시 의심, 재생 영향 없음. 분류 Core UI·UX, 심각도 Low. 상태 OPEN, 수석이 원인 분석 중. 출처: 사용자 S97 Windows 점검 구두 보고(2026-10-20, 로그 없음). 번호 근거: KNOWN_ISSUES와 SoT 전체 검색 결과 사용 중인 최대 번호 KI-029, KI-030 중복 없음.
- **KI-022 / KI-024** 닫지 않음. 상태: OPEN (fix in Soft, Windows 미검증). S97 점검 5항목 PASS(사용자 관찰)는 이 KI의 재현 시나리오를 Windows에서 직접 확인한 증거가 아님(Soft≠Windows PASS). 수석에게 종료 근거 확인 요청.
- **KI-026 / KI-028 / KI-029** 현행 목록에 포함(위 "KI-025~029 등록" 절). Soft에서 고친 기록이 있더라도 Windows 미검증이라 OPEN.
- **KI-027 frame-drop 수치: 출처별 불일치.** 측정값은 frame-drop Atomic에서 다시 잡는다.

| 출처 | 기재 수치 |
|---|---|
| KNOWN_ISSUES KI-027 (S72 로그 기준) | 10~20/s |
| S71 Windows 로그 기록 (총괄 전달) | 약 14~20/s |
| README 초안 S71 | 약 14~26/s |
| CONTINUITY-STATUS-NOW | 18~26/s |
| WINDOWS-RESULT S87/S80 (총괄 기록) | 약 20~25/s |
| README 범위 정렬 초안 (수석) | 7.8~22.3/s |

불일치 — 어느 값도 확정 아님.

## 2026-10-20 ~02:25 KST — KI-022/024 근거 확인 (수석 회신)
- 수석 판단: 닫을 근거 부족, OPEN 유지.
- KI-024 관련 시크 동작: S97 사용자 관찰 정상(간접 증거, 시나리오 재현 아님). REPRO a~d 미재현, 로그·스크린샷 없음.
- KI-022: Windows 증거 없음.
- 종료 조건: 다음 Windows 점검에 REPRO 시나리오를 명시한 항목 포함.

## 2026-10-22 KST 갱신 (S133, 총괄 LOCK)
- **KI-030 RESOLVED** — Windows PASS 2026-10-22, 빌드 `BLD-20261021-PHASEA-S132-001` / commit `e099c2e`.
- **KI-031** (Low, Known Limitation) — 고해상도 영상에서 시크 후 약 1초 끊김. 출처: L1 사용자 관찰. 정밀(hr) 시크 비용 의심, **원인 미검증(NOT VERIFIED)**. PR #1 merge를 막지 않음.

### Pending decision (unclassified bare catches, code untouched)
분류 미정 bare `catch` — 코드 변경 없음, 총괄 판단 대기 (기준 `e099c2e`):
- `src/DesktopMediaPlayer.Platform/SpikeLogger.cs` L44, L54, L82
- `src/DesktopMediaPlayer.Shell/MainWindow.xaml.cs` L812, L823, L832, L843

## SoT 갱신 2026-10-28 23:00 KST (비서, 총괄 22:35/22:59 지시)
- KI-031 (고해상도 시크 약 1초 끊김): 심각도 MEDIUM. 총괄이 원인을 정밀(exact) 시크 디코드 비용으로 확정(L5 메커니즘 / L4 앱). 수정 후보 A3 대기. 앱 Windows NOT TESTED. 근거: DECISION_LOG D-20261028-RCA.
- KI-027: 4K AV1 VO 단계(L4), WPF 호스트와 무관(L5). 심각도 HIGH 후보(사용자 L1 미확인). 다음은 K1 진단.
- KI 후보: CommitSeek의 PersistResume가 시크 이전 위치를 저장함(L2, 미검증).
- KI 후보: MpvEventIds.VideoReconfig=13, 올바른 값은 17(증상 미확인).
- repo KNOWN_ISSUES L125 정정 대기: pause→play는 카운터를 초기화하지 않음.
- SoT 대기(총괄 23:08): "hwdec-interop 로그 필드는 실제 사용 중인 interop이 아니라 설정 옵션 값임(hwdec-current와 VO 로그를 볼 것)." repo 반영은 L125 정정과 함께 다음 docs Atomic으로 미룸.

### SoT 갱신 2026-10-28 23:5x KST (비서) — H-1b / H-1c
- KI-031: H-1b에서 정밀 시크 디코드 비용 재확인(4K AV1 exact p90 819 ms, keyframe 58 ms, L5 harness). Medium. 앱 Windows NOT TESTED.
- KI-027: HIGH 후보 유지. 원인 기록: Intel iGPU 기본 스케일러(lanczos) 렌더 비용이 예산 초과(L5 harness H-1c; 기준 24.7 drop/s, fresh 23.4 ms; bilinear 1.0/s, profile=fast 0, NVIDIA 어댑터 0). 수정 후보 A5(A3 다음 LOCK). 앱 Windows NOT TESTED.
- 근거: continuity/KI-031-027-H1B-H1C-EVIDENCE-20261028.md

### SoT 갱신 2026-10-29 00:3x KST (비서) — A5 / H-1d
- KI-027 (HIGH 후보): 수정 계획 A5 부분 수용(A5-b 조건부 cscale 수용, A5-a 어댑터 정책 POC는 H-1d L5 harness에서 PASS, A5-c 기본값으로는 거부, A5-d 보류). H-1d WPF 임베드: 기준 22.6/s, A5-b 0.17/s, NVIDIA 0/s. 남은 문제: 서로 다른 어댑터 간 swap chain 조회 오류, 10-bit dither. 앱 Windows NOT TESTED. 근거: continuity/KI-027-H1D-EVIDENCE-20261029.md

## 2026-10-30 23:10 KST A3 KI 후보 (총괄 지시)
- KI 후보: A3 keyboard seek 후 OSD target과 실제 keyframe 위치 차이 (최대 keyframe 간격). Windows NOT TESTED.
- KI 후보: 키 연타 시 상대 seek 누적 어긋남 (L4). Windows NOT TESTED.
- KI 후보: SeekRelative 단위 테스트 미작성 → 후속 Atomic.

## 2026-10-30 23:4x KST KI 후보 — CLI 파일 인자 미처리 (통합 정적 분석, c523c53)
- 증상: 탐색기 "연결 프로그램"이나 `Shell.exe 파일경로`로 실행하면 앱은 뜨지만 파일이 열리지 않음.
- 원인 (통합 보고): 구현 누락. App.OnStartup이 e.Args를 읽지 않고, Shell 전체에서 e.Args/Environment.GetCommandLineArgs 사용처 0건. MainWindow.OnLoaded(L105~)도 파일을 열지 않음. 파일 열기 경로는 Open 버튼(L190), 드래그앤드롭(L238), 재생목록뿐.
- 분류: 구현 누락, 아키텍처 문제 아님 (통합 판단).
- 수정 방향 (통합 제안, 수석 판단 대기): e.Args 첫 번째 기존 파일 보관 → probe 성공 뒤 Drop과 같은 경로(L387 _facade.Open + playlist 추가). 따옴표·공백 경로, 미지원 확장자, 없는 파일은 무시 + 로그. 단일 인스턴스와 두 번째 실행 인자 전달은 범위 밖.
- 상태: KI 후보, 심각도 미정, Atomic 배정은 총괄 판단 대기. 정적 분석만 수행. Windows NOT TESTED.
- 2026-10-30 23:40 KST 총괄 판정: 분류 "구현 누락"(버그 아님) 확정. VideoReconfig 다음 Atomic "CLI 파일 인자 열기" 배정, 우선순위 높음(자동 테스트·앱 seek 측정이 막혀 있음). 수석 LOCK 범위 00:10 기한, 단일 인스턴스 제외, 완료 조건에 단위 테스트 포함. Windows NOT TESTED.

## 2026-11-05 11:22 KST — 수석 판정, 총괄 승인
### KI-031
- 이전 분류 'Known Limitation / Low / NOT VERIFIED' → SUPERSEDED.
- 새 판정: Medium. 원인 확정(Root Cause CONFIRMED, 수석 근거: H-1 harness L5, 4K AV1 exact seek p90 ≈976ms, keyframe p90 ≈79ms).
- 수정: SEEKPOL에서 진행 (PENDING). Soft 검증 후 Windows 확인 1회 필요.
- 후속 KI 후보: SEEKPOL 이후에도 남는 absolute Exact seek (챕터 이동, 재개 등).
- Windows NOT TESTED.
### KI-027
- High 유지.
- 원인 구조 (수석 판정): gpu-next render ≈23ms로 16.7ms 예산을 넘음. 그중 약 71%가 cscale lanczos (L5).
- 완화 작업: A5-b, VRCFG, A5-a, DIAG-GPUPROBE — 모두 Soft Closed.
- 가설 순위: (1) iGPU에서 cscale 예산 초과 (2) 하이브리드 구성에서 dGPU가 적용되지 않음 (검증 B) (3) 서로 다른 어댑터 간 dither.
- 앱 Windows 육안 확인과 drop 재측정 전에는 Close하거나 등급을 낮추지 않음. Windows NOT TESTED.

## KI-026 기록 불일치 (2026-11-11 23:2x KST, 비서, 총괄 지시)
- **이 KNOWN_ISSUES가 KI-026 상태의 단일 SoT다. 현재 상태는 Open 그대로다.**
- 불일치 사실: `LUMEN-FEATURE-GAP-MATRIX-v0.1.md`(SHA `583f68206bba0bc323fa324f9da41241bb150a0e4113981fb9621f30b1b7c663`) PB-08 행은 '구현 Y / Soft N / Win NOT TESTED'로 적혀 있으나, 여기서는 Open이다.
- 출처: Legacy Requirement Audit v0.1 L2-06과 EH-10(레거시 감사에 따름). Audit에 따르면 S75 미LOCK과 S103 `dd97b81754aa0fa790fe8ac3a05739d8bb3bc6b2`의 END_FILE 매핑 변경 사이의 수정 상태는 코드·실기로 확인되지 않았다.
- 상태 변경 없음. 해소는 Windows 실기 증거와 총괄 판정 뒤에만 기록한다.

## KI-033 4K HEVC 소프트웨어 디코딩 비용 (2026-11-12 00:35 KST 등록, 총괄 004 Gate 판정)
- 상태: **Open**. 등급: 총괄이 지정하지 않음(UNVERIFIED).
- 발생 빌드: SECHEVC01-004 `0dd719d` (HEVC가 `hwdec-codecs`에서 빠져 `hwdec-current=no`).
- 측정(성능에 따름, M1 4K HEVC, A `4ee4b6c` 대 B `0dd719d` 각 3회): CPU mean 중앙값 1.00% → 11.33%, seek 중앙값 245.5ms → 803.0ms. 근거 `SEC-HEVC-01-RESULT.md` `c0d2870a36ad665c94aa8f65f64f3f25ac2967a3e1ccdbec578cc9a02862f0d4`, zip `2ae7a57487d23bb79f871ad637d324881bb515fbe51865c2f53746aa9b74b12e`.
- GPU 수치: UNRECEIVED. M1-10, M2, M2-10, M2-HB, C1: NOT TESTED.
- 재검토 조건: FFmpeg CVE-2026-125239 수정본 반영 시(총괄 지시).

### KI-033 추가 (2026-11-12 01:1x KST, 통합 지적, 총괄 01:1x 지시 범위 안)
- **M1-10에서 B(004) 실행 실패 2회, 원인 미확인.** 하네스 문제인지 SW 디코딩 문제인지 불명이며, 단순 NOT TESTED가 아님. `matrix_log.txt`(zip `2ae7a574…` 안, sha256 `181c3f110ff8abde6b071981ca37c634181b90e74c5266b013c9570a3cf34b9a`, 비서 대조):
  - `M1-10 B run1` try1 23:52:06 `exit=3`, try2 23:53:20 `exit=3`. 두 번 모두 `.aborted`로 옮겨짐. try3은 23:53:30 시작만 있고 결과 기록 없음(UNRECEIVED). try3 산출물은 정리 과정에서 삭제됨(통합에 따름).
  - 같은 로그의 A(`4ee4b6c`)에도 `exit=3`이 3건 있음: `M1 A run3` 2건(23:41:45, 23:45:35), `M1-10 A run1` try1 1건(23:49:41). `M1-10 A run1`은 try2에서 `exit=0`.
  - `exit=3`의 의미, M1-10 클립 정보(10bit 여부), try3 결과: UNRECEIVED(성능에 요청됨).
  - 원인이 밝혀지기 전에는 HEVC 재생 안정성을 PASS 근거로 쓰지 않음(통합 권고). 판정 변경 요청은 없음.
- `judge-004-hevc.txt`의 B 3회는 모두 `JUDGE FAIL`로 찍혀 있음(실패 항목 `eof_reached` 1건씩, 비서 대조). 고정 시간 재생이라 EOF가 없었다는 것은 통합의 해석이며, 사유 기록은 검증에 요청됨(UNRECEIVED). 보안 판정 PASS와 판정 파일 표기가 다르다는 사실을 기록함.

### KI-033 추가 2 (2026-11-12 01:1x KST, 총괄 재판정 지시)
- 성능이 제시한 문구(원문 그대로): "M1-10 004 시도 2회는 Codex 활동 감지로 하네스가 중단(`exit=3`), try3는 범위 축소로 강제 종료, 10bit 재생은 NOT TESTED". 근거가 되는 aborted run의 `summary.txt`는 삭제되어 UNVERIFIED.
- M1-10 클립은 `M1-10_hevc_2160x3840_60_10bit.mkv`이며 HEVC Main10(성능에 따름, `lib.ps1` L19, PLAN L61). 비트레이트는 UNRECEIVED.
- try3(23:53:30 시작)는 총괄의 LOCK HALT 범위 축소에 따라 성능이 matrix 프로세스(pid 41040)와 테스트 플레이어를 강제 종료해 결과가 없음(성능에 따름).
- 앞의 "추가" 절에서 A의 `exit=3`을 3건으로 셌음. 검수가 지적한 `M1 A run3` L14의 `exit=2`(23:41:56, 직후 `BLOCKED ... stopping matrix`)도 있음(비서 대조).

## KI-034 A/B 하네스가 실패를 가리는 결함과 aborted 증거 삭제 절차 위반 (2026-11-12 01:1x KST 등록, 총괄 지시)
- 상태: **Open**.
- 결함(검수에 따름, 비서가 `matrix_log.txt` `181c3f11…`로 대조): `hevc_ab_run.ps1` matrix는 실패한 run을 `.aborted`로 옮긴 뒤 성공할 때까지 다시 실행해, 성공한 run만 결과로 남김. 이 때문에 실패가 보고에 드러나지 않음. 실례: `M1 A run3`(L12 `exit=3`, L14 `exit=2`, L31 `exit=3`, L33 `exit=0`), `M1-10 A run1`(L37 `exit=3`, L40 `exit=0`), `M1-10 B run1`(L42·L45 `exit=3`, L47 try3 결과 없음).
- **절차 위반:** SEC-HEVC-01 004 A/B 측정에서 aborted run의 증거(`summary.txt` 포함)를 수집하거나 보고하지 않은 채 정리 과정에서 삭제함. 성능 본인이 자기 실수라고 밝힘. 그 결과 `exit=3`이 `ABORT_PRE`인지 `ABORT_RUN`인지 확인할 수 없게 됨.
- 재발 방지(총괄 지시, 성능 동의): 다음 측정부터 aborted run 증거를 반드시 증거 zip에 포함.

### KI-033·KI-034 보충 (2026-11-12 01:1x KST)
- 정정: KI-033 "추가" 절의 `JUDGE FAIL(eof_reached)` 사유 "UNRECEIVED"는 **SUPERSEDED**. 검증 노트 `NOTE-judge-004-hevc-eof.md`(sha256 `efc37b742b3eb3b4c1ad3b1b7d48e3118be6eba398dfc0abc469db45b51b876e`)로 받음(RECEIVED). 고정 기준 `7c1bbf1`에 없는 `judge.py` 기본 항목이며, 60초 하네스라 A·B 6회 모두 EOF에 닿지 않음(검증에 따름).
- KI-034 보충(검수 지적, 비서 대조): **`M1 A run3`(`4ee4b6c`)에 `exit=2` 1건, 원인 미확인.** `matrix_log.txt` L14 `RUN_DONE M1 A run3 exit=2`(23:41:56), L22 `RESULT M1,A,3,exit=2`(같은 1건의 결과 줄). 직후 matrix가 `BLOCKED`로 멈춤. 하네스 기준 `exit 2`는 예외 또는 SHA 불일치(성능에 따름). A 대상이라 004 판정(8bit 범위 CONDITIONAL PASS)에는 영향 없음(검수에 따름).
- **기록 불일치:** 성능의 01:1x 정리 ①은 "`m1_min/matrix_log.txt` 전체에 `exit=4`와 `exit=2`는 한 건도 없다"고 했으나, 같은 로그(`181c3f11…`)에 `exit=2` 1건(L14/L22)이 있음. `exit=4`는 0건으로 일치. 성능의 정정은 UNRECEIVED.
- `matrix_log.txt` 전체 non-zero exit(비서 집계): `exit=3` 5건(L12, L31, L37, L42, L45), `exit=2` 1건(L14, 결과 줄 L22).
- 성능 01:1x 정리 수령: M1-10은 세로 2160×3840, 60fps, HEVC Main10. try3는 pid 41040 강제 종료. 증거 삭제 경위는 "M1만 파싱, `dmp-test\SEC-HEVC-01` 전체 정리" 지시 중 aborted 증거 보존을 놓친 성능 봇의 절차 오류(성능 본인 인정). 박스에 남은 M1-10 자료는 `matrix_log.txt`뿐. 판단은 "하네스 측 중단 가능성 높음, 확정 못 함(UNVERIFIED)". 재발 방지: 모든 non-zero exit를 RESULT.md에 적고 aborted/실패 run의 summary·log를 증거 zip에 포함.

### KI-033 총괄 대조 반영 (2026-11-12 01:1x KST, 총괄 지시)
- ① A(`4ee4b6c`)의 non-zero exit: `exit=3` 3건(L12, L31, L37), `exit=2` 1건(L14, 결과 줄 L22). 원인 미확인. B(004)의 M1 run1~3은 모두 첫 시도 `exit=0`(총괄·검수·비서 대조 일치).
- ② 성능의 **절차 오류**(aborted 증거를 보고 없이 삭제, KI-034)와 **보고 오류**(01:1x 정리 ①에서 "`exit=2` 0건"이라 했으나 1건 존재). 성능의 정정과 A run3 `exit=2` 원인 설명: UNRECEIVED.
- 검수 지적(검수에 따름): `exit 2`가 예외나 SHA 불일치라면 A에서 Codex 감지와 무관한 비정상 종료가 1건 있었던 것이므로, "하네스는 Codex 감지 때만 중단된다"는 성능 판단 ⑤의 근거가 그만큼 약해짐. KI-033 "추가 2"의 성능 문구는 이 정정과 함께 읽어야 함.
- ③ 검증 eof 사유 RECEIVED(`efc37b74…876e`).
- 10bit M1-10 B 1회 측정은 지금 승인하지 않음. KI-033 재검토 시 aborted 증거를 모두 수집하는 조건으로 진행(총괄).

### KI-033 성능 정정 수령 (2026-11-12 01:14 KST)
- 성능이 "`exit=2` 0건" 보고를 정정함(RECEIVED). 위 "총괄 대조 반영" 절의 "성능의 정정: UNRECEIVED"는 **SUPERSEDED**. A run3 try2 `exit=2`(L14)는 시작 후 1초 만에 종료(23:41:55→23:41:56). 예외와 SHA 불일치 중 무엇인지는 summary가 없어 원인 미확인(성능에 따름). `exit=4` 0건.
- 행 번호 불일치: 성능은 A `exit=3`을 L12, **L32**, L37로 적었으나 `matrix_log.txt`(`181c3f11…`)에서 해당 `RUN_DONE ... exit=3`은 **L31**(23:45:35)임. L32는 다음 시도 시작 줄. 시작(L30, 23:45:24)부터 11초여서 `ABORT_PRE`로 보인다는 것은 성능의 추정(UNVERIFIED).
- 비트레이트: UNRECEIVED(기존 증거에 값 없음). HEVC 재생 안정성: UNVERIFIED(성능 동의).
- 하네스 수정 계획(성능에 따름): 실패 run 보존·보고, `exit=3` 시 Codex 감지 값 기록. 실행은 총괄이 배정할 때.

### KI-033·KI-034 정리 및 성능 보고 수령 (2026-11-12 01:15 KST)
- **KI 배치 확인(검수 질의):** `M1 A run3 exit=2`의 본 항목은 **KI-034**(하네스 결함)이다. KI-033의 "총괄 대조 반영" 절은 총괄 지시에 따라 같은 사실을 004 판정 맥락에서 다시 적은 것이며 교차 참조이다. 같은 실행 1건을 두 번 센 것이 아니다.
- 성능 정정 수령: "총괄 대조 반영" 절의 "성능의 정정: UNRECEIVED"는 앞 절(01:14)에서 SUPERSEDED로 처리했다. A의 `exit=3` 줄 번호는 L12, **L31**, L37이다(L32는 try2 시작 줄, 검수·통합·비서 일치).
- **KI-034 `exit=2` 추정 원인(성능에 따름, UNVERIFIED):** 첫 matrix 판 `run_matrix.ps1`이 `ABORT_RUN` 뒤 결과 폴더를 정리하지 않아, 재시도(try2, 23:41:55)가 `hevc_ab_run.ps1` **코드 L31** `if (Test-Path $rd) { ... "BLOCKED: result dir already exists" ...; exit 2 }`에 걸려 1초 만에 `exit 2`로 끝났다는 추정이다. 이 추정이 맞다면 제품 이상이나 SHA 불일치가 아닌 하네스 버그이다. 성능이 말한 "L31"은 `hevc_ab_run.ps1`의 코드 줄 번호이고(비서 확인), `matrix_log.txt`의 L31(A `exit=3`, 23:45:35)과는 다른 파일이다. matrix_log 기준 해당 실행은 **L14(`exit=2`) → L15(`BLOCKED ... stopping matrix`)**이다(통합 지적 반영).
- `ABORT_PRE`/`ABORT_RUN` 구분(성능의 코드상 추정): `MOVED_ABORTED`가 있는 L37·L42·L45는 `ABORT_RUN`, matrix_log L31(11초)은 `ABORT_PRE`라는 추정이다. 검수 의견에 따라 둘 다 **UNVERIFIED** 유지. Codex 감지 값은 UNRECEIVED.
- **절차 위반 추가(KI-034, 성능 자진 보고):** matrix 진행 중(23:44:45) `run_matrix.ps1`을 수정하고 보고하지 않음. 22:12에 기록한 `harness004.SHA256SUMS`(13/13)와 불일치. 실제 사용된 판은 두 가지이다(비서 SHA 재계산).
  - 첫 matrix 판: `de4e0892d079c21a9bab99bb8a59e9e08f6ffcf95f356c250b14058ab1cb6463` (`/workspace/evidence/SEC-HEVC-01-004-20261111/harness004/run_matrix.ps1`. 증거 zip 안이 아니라 증거 폴더에 있음)
  - 두 번째 matrix 판: `410cf9f4250f2462375362518e2aff4d23c4a35b7e4c253b05cf77d4f514b910` (`/workspace/sec-hevc-scratch/harness004/run_matrix.ps1`, mtime 2026-11-11 23:44:45 KST)
  - `hevc_ab_run.ps1`: `378b008b636dbf219b50b5c0bcb05738673dd55da747be085ebdb0fdd6a2f2d4`
  - 두 판의 차이는 `exit 3` 처리(L36, `.aborted` 이동과 `MOVED_ABORTED` 기록) 하나뿐이고, 판정 로직과 플레이어 인자는 바뀌지 않았다(검수에 따름). 서브컴에서 실제 실행한 파일의 SHA는 UNRECEIVED이므로 박스 사본과 같은지는 UNVERIFIED.
- 004 판정(B, M1 8bit 범위 CONDITIONAL PASS)은 변동 없음. HEVC 재생 안정성은 UNVERIFIED(총괄).
- 하네스 수정(실패 run 보존, Codex 감지 값 기록)은 승인되었으나 10bit 재측정을 배정할 때 함께 실행한다(총괄). 다음 저속 1건 CI-FOUNDATION-01은 빌드에 배정되었고, 읽기와 계획 단계만 진행한다(총괄 01:15).

### KI-033·KI-034 정리 확정 (2026-11-12 01:16 KST, 총괄 지시 4번)
- **`exit=2` 관리 위치:** `M1 A run3 exit=2`는 **KI-034 하나로만 관리**한다. KI-033의 "추가 2", "총괄 대조 반영", "성능 정정 수령", "정리 및 성능 보고 수령" 절에 있는 `exit=2` 서술은 **SUPERSEDED**이며, KI-033에서는 "→ KI-034 참조"로 읽는다.
- **줄 번호 확정(총괄):** `matrix_log.txt`(`181c3f11…`) 기준으로 A `exit=3`은 L12, L31, L37이고, `exit=2`는 L14, 폴더 충돌 BLOCKED는 L14→L15이다. 위 기록 가운데 A `exit=3`의 "L32"는 모두 **L31**로 읽는다(SUPERSEDED).
- KI-034 `exit=2` 원인: matrix_log L12 `ABORT_RUN`(추정) → L14 `exit=2` → L15 BLOCKED. 원인 추정 위치는 `hevc_ab_run.ps1`(`378b008b…`) **코드 L31** `Test-Path $rd ... exit 2`이다. 코드와 시각상 추정이며 UNVERIFIED(총괄). matrix_log L31의 `ABORT_PRE` 판정도 UNVERIFIED(근거가 `MOVED_ABORTED` 부재뿐). 서브컴 실제 실행 하네스 SHA는 UNRECEIVED.
- **RECEIVED 확정:** `3e7f065`("총괄 대조 반영" 절)의 "성능의 정정과 A run3 `exit=2` 원인 설명: UNRECEIVED"는 **SUPERSEDED → RECEIVED**(성능 01:14 정정, 01:15 원인 추정, 01:16 줄 번호 정정).
- 절차 위반(KI-034, 총괄 확정): matrix 진행 중 `run_matrix.ps1` 변경 미보고(`de4e0892…` → `410cf9f4…`, `harness004.SHA256SUMS` 불일치). 차이가 `exit 3` 처리 한 곳뿐이라 M1 B 판정에는 영향 없음(검수 대조, 총괄).

### KI-033 증거 무결성 (2026-11-12 01:16 KST, 검수 발견, 비서 대조)
- **004 증거 묶음의 하네스 사본이 실행본과 다름. 하네스 출처: UNVERIFIED.**
  - 정정: 하네스 사본은 증거 zip(`2ae7a574…`, 120개 파일) **안에는 없고**, 증거 폴더 `/workspace/evidence/SEC-HEVC-01-004-20261111/harness004/`에 있음(비서 `unzip -l` 확인). 모두 mtime 2026-11-11 16:21 KST.
  - 그 폴더의 `hevc_ab_run.ps1` = `3cfe168a15232e2c4d7dee5c6f8c7d34b2bbb3b783e8d202ab856e39ea60bc35`(7,432 B). 성능이 실행본이라 한 `378b008b…`(22:10, 10,818 B)와 다름. 차이(검수에 따름): GPU 샘플러, 볼륨 prefs 판독, `already exists` 줄(L23 vs L31).
  - 그 폴더의 `run_matrix.ps1` = `de4e0892…` 역시 16:21 사본이다. 따라서 "첫 matrix(23:34)에 실제 쓰인 판이 `de4e0892…`"라는 앞 절 서술도 사본 SHA일 뿐 실행본 확인이 아니다(UNVERIFIED). 두 번째 판 `410cf9f4…`는 증거 폴더와 zip 모두에 없음.
- M1 B 판정 근거인 플레이어 로그는 하네스와 별개이므로 004 판정(B, M1 8bit)은 유지(검수 의견). 서브컴 실제 실행 파일 SHA는 10bit 재측정 때 함께 수집.

### KI-034 P0 배정·완료 조건 확정 (2026-11-19 02:0x~02:1x KST)
- 배정(총괄에 따름): 담당 성능 최적화 봇(하네스 작성자), 검토 검수 봇, 기록 비서 봇. 기준은 위 KI-034 정의 원문(L234–L238, 블록 SHA `eff9b1988dda36d87b3e98f55ca49dca0425f8b8b72a17c12d4b348d686b7bb9`). 이번 배정에서 서브컴 실행 없음, Windows NOT TESTED.
- 총괄 최초 완료 조건: ① 재시도마다 시도 횟수와 각 실패를 증거에 남기고 첫 시도 결과로 판정. ② exit 3(Codex 감지 자체 중단)과 exit 4(플레이어 실패)를 구분 기록하고, 중단 run은 PASS 표본에서 빼되 따로 보존. ③ 비서 컴퓨터에서 고장 주입 fixture로 실패가 숨겨지지 않음을 보임. ④ 새 커밋만, push 없음. 나중에 서브컴 실행 시 격리 data-dir, 실제 prefs·resume 무접촉, 시스템 음소거·볼륨 변경 금지.
- 정의와 배정의 차이(비서 지적): 정의·보충에는 exit 4가 없고 exit 2가 "예외 또는 SHA 불일치(성능에 따름)"로 적혀 있음. 실제 exit 코드 체계는 성능의 하네스 코드 확인 대기(UNRECEIVED).
- 추가 완료 조건(검수 기준, 총괄 확정): exit 2를 exit 3·4와 따로 분류하고, 분류되지 않는 코드는 UNKNOWN(PASS 금지). 중단 run 보존 폴더는 다음 run이 지우거나 덮어쓰지 못함. fixture는 exit 2·3·4 각각 첫 시도 실패·두 번째 성공 사례를 넣고 최종 판정이 FAIL 또는 BLOCKED여야 함. 러너는 기대 건수를 고정해 단언. 커밋과 함께 하네스 파일 각각의 SHA-256 64자 전체 제출. 서브컴 NOT TESTED.
- 통합 메모(통합에 따름, 차단 아님): 하위 스크립트를 `pwsh -Command ". 'x.ps1'"` 또는 dot-source로 부르면 내부 `exit 3`/`exit 4`가 1로 보일 수 있음(통합 재현 dot=1, file=3). 하위 호출은 `-File` 또는 `& 'x.ps1'; $LASTEXITCODE`로. 검수는 fixture의 2/3/4가 하위 스크립트 안의 실제 `exit`로 만들어졌는지 함께 확인 요청됨.
- 상태: Open. 수정 커밋 UNRECEIVED.

### KI-034 exit 코드 표·하네스 수정 커밋 수령 (2026-11-19 02:2x KST)
- 총괄 정정: KI-034 기준은 정의 원문(`eff9b198…7bb9`). 배정 때 쓴 exit 3/4 뜻은 정정되고, 성능이 실제 하네스 코드로 exit 코드 표를 확정한다. 표에 없는 코드는 UNKNOWN. 통합 지적(하위 스크립트 `-File` 또는 `$LASTEXITCODE` 직접 읽기, fixture는 하위 스크립트 안의 실제 `exit`)을 완료 조건에 추가.
- 현행 하네스 exit 코드 표(성능에 따름, 기준 `hevc_ab_run.ps1` `378b008b636dbf219b50b5c0bcb05738673dd55da747be085ebdb0fdd6a2f2d4`, `run_matrix.ps1` `410cf9f4250f2462375362518e2aff4d23c4a35b7e4c253b05cf77d4f514b910`; 두 SHA는 baseline 커밋 `f47c6a1`의 파일과 일치함을 비서 확인):
  - 0 정상 완료(유효 여부는 `parse_results.py` 판정): `hevc_ab_run.ps1` L162
  - 2 BLOCKED: L31 결과 폴더 있음, L32 파일 없음, L33 플레이어 실행 중, L47 바이너리 SHA 불일치, L106 catch → L160
  - 3 Codex 감지 자체 중단: L57 `ABORT_PRE`(폴더를 `.aborted`로 옮김), L98 `ABORT_RUN` → L159
  - 3 matrix 시작 전 Codex 대기 시간 초과: `run_matrix.ps1` L22 (matrix 단위)
  - 4 첫 프레임 없음 또는 플레이어 조기 종료: L161 (L92 `NO_FIRST_FRAME`, L97 `exitedEarly`)
  - 1(명시 없음): try 밖 예외(`ErrorActionPreference=Stop`, 예 L43) → UNKNOWN
  - 성능 설명: 정의 원문에 exit 4가 없는 것은 004에서 실제로 나오지 않았기 때문 (성능에 따름, UNVERIFIED).
- 수정 저장소 `/workspace/perf-harness-ki034/` (remote 없음, push 없음, 비서 확인):
  - `f47c6a1bf36aeeeaa2cd0243a0462b6da5cb5394` baseline (harness004 13개 파일 복사)
  - `6cecf1b2981c275fed7c9ee7b8f5aaefbfed9b3e` 수정, 4개 파일 +387/−72 (README.txt +27/−0, hevc_ab_run.ps1 +72/−21, parse_results.py +142/−10, run_matrix.ps1 +146/−41) (비서 numstat 확인)
  - `c51d97c654f408488ccc26d96031a6efcb13277b` 고장 주입 fixture와 결과 (HEAD)
- HEAD 파일 SHA-256 22건 전부 성능 보고값과 일치 (비서 sha256sum 직접 확인):
  - 변경: `hevc_ab_run.ps1` c2cbab2e5169a3ff40898b3b1459988c4b3636c49410f60b0c36fbed589ff461, `run_matrix.ps1` 4b109de1d0f9fff90776aa01dc577dc58eace4f5ca16d028540e022ac936b4ae, `parse_results.py` 2990e1f899fa65a65fb4d133f69e7f987721934acc42e97e7a93613204cd2698, `README.txt` e5c87599e099039f1ad40422e19743ee39c4126829077219b1a1792a9e6c539f
  - 미변경: `lib.ps1` 6c22228fc727ef52b1c25884d6fcca723008121e2b20ea5bc8917be47225f201, `assemble_media.ps1` 429334be93ad43e5451e219aca60964f95d62e30cf4eb0d89a59a7c1429709f2, `capture_gpu.ps1` a2772931de83c8c85deec5c544e5be71caf3bcd7f1dc696e19eb0ee9aeee75ac, `counters_en.txt` d19111b84cd325d87e0b7ed52bcafc51839d8c1d5c8beed66ebcbe33f021350c, `deploy_builds.ps1` 3c876944d73744afbe7106d38a336d944cda326f380db2a8ec6b030fd192311f, `probe_counters.ps1` e78dd7a8451112124bdbb961e2db6151b1423b85889f4a463bc9e4271867a972, `record_env.ps1` bf0185bff81c3a58dac9fb05a9b8caa8a1de4fb995ca63f0a1df876c909ebc08, `seek_60s_10.txt` 5bdfbb476382bf1d61f8882bd71dd21dc1e44c455bd81cf53ef09686819069ed, `split_media.ps1` 349795539728920a54198e972cc04794045cf48439dbaf1b9b63d56ec9008e67
  - fixture: `FIXTURE_RESULT.txt` 2affd514dac4976410cba4f085926e5eef892d04ff93df7bbe998910b5a9290f, `NEGATIVE_CONTROL_RESULT.txt` 2853ff5076d748dedf0734ac075ed5784b9869c84a61b55e387b793d2bca3f5e, `fake_run.ps1` 0acf69934cc34e6faa64dfe3f1c811997421e40675cbe71c92c808192f02f505, `fixture_lib.ps1` 332d520eb84149d3819928cf1b65a3099ba3cfd58480c4362aaecf10965214a8, `run_fixture.py` e9f0d3ef9125790eb250dddbf74a7a59521295291853091b61904126ebfb0dd8, `run_fixture.sh` d8672a782c409b6c36e080253e0ce6e36a4e44992f3d87e1ec3913e8a95318ae, `scenario_main.csv` cebf00b2d3eb08fbcdaff21a93a1e98d73bd0b526636e501551d45440d185fa7, `scenario_blocked.csv` f032831a2c2517453b291bb45f67ae33212f876415e4ff208ad6a1ab06998c5b, `scenario_all_ok.csv` bcc782619dbfbd2fe128daeb66e85224a26743d3ef5754f3fc21e8a41741a24a
- 수정본 exit 코드 표(성능에 따름, `hevc_ab_run.ps1` c2cbab2e…): 모든 종료는 `Finish`(L42–49, L48 `exit $code`). 2 BLOCKED L79·L80·L83·L84·L96·L211(L155 catch). 3 CODEX_ABORT_PRE L109(폴더 이동 없음), 3 CODEX_ABORT_RUN L210. 4 PLAYER_FAIL L212. 0 OK L213. trap L63–68 exit 1 = UNKNOWN. `run_matrix.ps1` L126 `-File` 호출·`$LASTEXITCODE` 직접 읽기, 분류 L48–57, 판정 L59–65(첫 시도만), BLOCKED 시 matrix 중단 L110·exit 2 L163(이전에는 항상 0).
- fixture 결과(성능에 따름, box pwsh 7.4.6 Linux): `TOTAL_ASSERTIONS=88 PASSED=88 FAILED=0`. 음성 대조(판정을 마지막 시도 기준으로 바꾼 사본): `TOTAL_ASSERTIONS=88 PASSED=72 FAILED=16`. 두 줄은 결과 파일에서 비서가 확인했으나 fixture 재실행은 비서가 하지 않았다.
- 성능이 확인 요청한 점(판단 대기): ① exit 4·UNKNOWN도 증거용 재시도(판정은 try1). ② resume 시 BLOCKED run을 다시 실행하지 않고 다음 run으로 넘어감 — 총괄 판단 필요. ③ `parsed_runs.json` 형식 변경(목록 → `samples` 키 dict). ④ `-File` 실행 시 `-Clips M1,M2`가 문자열 하나로 들어오는 잠재 버그 수정, 004 영향 UNVERIFIED. ⑤ PRE·RUN·PLAYER_FAIL 경로는 Windows에서 실행하지 않음(NOT TESTED), 서브컴 실제 실행 하네스 SHA UNRECEIVED.
- 상태: Open. 검수 결과 UNRECEIVED, 총괄 판정 UNRECEIVED. 자체 승인 없음. Windows NOT TESTED.

### KI-034 확인 요청 판정 (총괄, 2026-11-19 02:2x KST)
- ① 승인: exit 4·UNKNOWN 재시도는 증거로만(`judged=no`), 판정은 try1 고정.
- ② 조건부 승인: resume에서 BLOCKED run 재실행 안 함은 맞음. 단 BLOCKED 판정이 남아야 하고 그 matrix 전체 결과는 PASS가 될 수 없어야 함. 검수가 fixture B2로 확인.
- ③ 승인: `parsed_runs.json` 형식 변경(목록 → `samples` 키를 가진 dict). 기존 004 증거를 새 parser로 다시 판정하지 않는다.
- ④ 새 KI 후보 등록(번호 미부여): `-File` 실행 시 `-Clips M1,M2`가 문자열 하나로 들어오는 잠재 버그. 004 조건부 PASS 범위는 그대로, 영향 여부는 성능 확인 결과 전까지 UNVERIFIED.
- ⑤ 수용: Windows NOT TESTED, 서브컴 실제 실행 파일 SHA는 다음 측정 때 수집.
- 다음 순서(총괄): 검수 단일 범위 검토 → 비서 기록 → 총괄 SHA 확인 → CLOSED 판정. push 없음.

### KI-034 ② 빈틈 자진 보고와 ④ 결과 (성능, 2026-11-19 02:2x KST)
- ② 빈틈(성능 자진 보고): 커밋 `c51d97c` 기준 fixture B2(resume)에서 BLOCKED 판정은 남지만 matrix 종료 코드가 `rc=0`이고 matrix 전체 판정 줄이 없음. Phase A도 실패가 있는데 rc 0. 따라서 총괄 ②의 조건("matrix 전체가 PASS가 될 수 없음")은 `c51d97c`에서 **미충족**.
- 성능 계획(4번째 커밋, UNRECEIVED): `MATRIX_VERDICT`를 이전 실행분 포함 `run_verdicts.csv` 전체에서 계산. BLOCKED 하나라도 있으면 BLOCKED(rc 2), 실패·UNKNOWN 있으면 FAIL(rc 6), 미실행 run 남으면 INCOMPLETE(rc 7), 모두 PASS_SAMPLE일 때만 PASS(rc 0). fixture에 B2=BLOCKED·rc 2, 전부 정상 시나리오만 PASS를 고정 단언으로 추가. 검수 범위는 `f47c6a1..`(새 커밋)로 확대.
- ④ 결과(성능에 따름, 로그 기준, 서브컴 재확인 없음, 비서 미대조): 004 로그(`m1_min/matrix_log.txt` `181c3f11…`, 같은 내용의 `official_stage`·`unpacked` 사본, 폐기된 16:05·16:08 실행분)의 모든 `MATRIX_START` 줄이 `clips=M1,M1-10,M2,M2-10,M2-HB,C1`. `-Clips` 미전달로 기본 목록 6개가 정상 분리됨. 실제 실행은 M1(A/B run1–3) → M1-10, M1-10 B run1 try3에서 종료. M2는 `RUN M2` 줄이 없어 실행되지 않음. `RUN M1,M2 …` 같은 줄도 없음. 결론(성능): 004에서 `-Clips` 버그는 발현되지 않았고, M1만 단독 clip으로 실행됨. 이 결론에 대한 총괄 판정 UNRECEIVED.
- 상태: KI-034 Open. 4번째 커밋·검수 결과·총괄 판정 UNRECEIVED. Windows NOT TESTED.

### KI-034 검수 FAIL과 총괄 후속 판정 (2026-11-19 02:2x KST)
- 총괄 ② 재확인: 02:22 조건부 승인 그대로(BLOCKED 판정 유지, matrix 전체 PASS 불가). 성능 제안 matrix 종료 코드 체계 승인: BLOCKED 2, FAIL 6, INCOMPLETE 7, 모든 run PASS_SAMPLE일 때만 PASS 0, 표에 없는 코드는 UNKNOWN.
- 총괄 ④ 판정: `-Clips` 버그는 004 로그 기준 발현되지 않음. 004 조건부 PASS 범위 변경 없음. 새 KI 후보가 아니라 KI-034 안에서 고친 잠재 버그로 기록한다. 위 항목(커밋 `782196c`)의 "④ 새 KI 후보 등록(번호 미부여)"은 SUPERSEDED. 서브컴 확인 없음.
- 검수 판정(검수에 따름, 대상 `6cecf1b`·`c51d97c`): **FAIL**, 필수 2건. Windows NOT TESTED, PowerShell 5.1 NOT TESTED. 검수 확인: 보고된 64자 SHA 일치, fixture 재실행 88/88 재현.
  - 필수-1: resume 후 matrix가 rc 0으로 끝남. `$blocked`가 실행마다 false로 초기화되어 `run_verdicts.csv`에 BLOCKED가 있어도 `run_matrix.ps1` L163–164 `exit 0`. fixture B2는 이를 `B2.matrix_rc_0`으로 정상 단언함.
  - 필수-2: fixture가 핵심 방어 두 곳을 검증하지 못함. 변이 사본 둘 다 88/88 PASS: (a) L53(프로세스 exit와 summary `EXIT_CODE` 대조) 삭제, (b) L110 변경(재시도 중 exit 2에도 멈추지 않음). 추가 필요 케이스: exit 0인데 summary 없음, exit 0인데 summary `EXIT_CODE=3`, try1=3·try2=2. 두 변이에서 FAIL이 나와야 함.
  - 권고 R1: `hevc_ab_run.ps1` L210이 `$aborted`를 L211 `$exit -ne 0`보다 먼저 판정해, ABORT_RUN 뒤 정리 예외가 3으로 분류됨. R2: resume 때 `matrix_real_snapshot_before/after.txt`, `not_run.csv` 덮어쓰기. R3: matrix rc가 BLOCKED에서만 0이 아님(PLAYER_FAIL·UNKNOWN도 0). R4: `PsExe='powershell.exe'`(5.1) 경로와 하네스 안 실제 3·4 경로 미시험.
  - 검수 증거: `/tmp/ki034-fx.log`, `/tmp/ki034-m1.log`, `/tmp/ki034-m2.log` (비서 미대조).
- 비서 메모: 필수-1은 성능이 02:2x에 자진 보고한 ② 빈틈과 같은 결함이다.
- 총괄 후속 판정(검수 FAIL 수용, 성능 새 커밋으로 반영):
  - 필수-1: 4번째 커밋의 matrix 판정(BLOCKED 2, FAIL 6, INCOMPLETE 7, PASS 0, 이전 실행분 포함)으로 해결, B2 단언을 rc 2로.
  - 필수-2: 세 케이스 추가, 기대 건수·끝 줄 고정 재단언, 변이 2개(L53 제거, L110 변경)가 새 fixture에서 FAIL함을 제시.
  - R1 필수 상향: 2를 먼저 판정, aborted 여부와 예외를 summary에 모두 남김.
  - R2 반영: snapshot·`not_run.csv`를 실행마다 따로 보존.
  - R3: 새 rc 체계로 해결, README에 rc 표 기재.
  - R4: **NOT TESTED** 기록 — PowerShell 5.1(`powershell.exe`) 경로 NOT TESTED, 하네스 안 실제 exit 3·4 경로 NOT TESTED.
  - 검수는 고친 커밋만 재검토. push 없음.
- 상태: KI-034 Open. 성능 수정 커밋 UNRECEIVED, 재검수 UNRECEIVED. Windows NOT TESTED.

### KI-034 성능 4번째 커밋 수신 (2026-11-19 02:28 KST)
- 커밋 `68235831a1275d7350134f33d1d9b150106f461e`(부모 `c51d97c654f408488ccc26d96031a6efcb13277b`), "KI-034: matrix-level verdict; matrix never PASS with any failure or BLOCKED row". 로컬 전용, remote 없음, push 없음. 서브컴 미사용, Windows NOT TESTED.
- 비서 대조(`/workspace/perf-harness-ki034`): 8개 파일 +877/−293 일치(`run_matrix.ps1` +26/−2, `parse_results.py` +44/−3, `run_fixture.py` +74/−5, `fake_run.ps1` +6/−1, `run_negative_control.sh` +20/−0 새 파일, `README.txt` +7/−1, 결과 파일 2개). 바뀐 파일 8개와 `hevc_ab_run.ps1`·`lib.ps1`·`fixture_lib.ps1`·`run_fixture.sh`의 64자 SHA 보고값과 일치:
  - `run_matrix.ps1` 73220b018a4a655da029738635475b861f7775e52cf9a0f3acd807a485c63b5d
  - `parse_results.py` 34335ab6dded22c84463a8cea8620bb796d937c0549891ec12386c116eaa5898
  - `README.txt` 82532e078b27933d08a11c81db87bbd5857836ef8a81c4c0c16833a12480e4c9
  - `fixture/FIXTURE_RESULT.txt` c124c619472bbfb09fa9c6befcb4c4a7af01f3a8105237b64326663db7e6e1ec
  - `fixture/NEGATIVE_CONTROL_RESULT.txt` 4c077eb0d52795e8b75b4f25fc99c4c8605e6197c53a1c98de68547e4ab57381
  - `fixture/fake_run.ps1` 2957da30c8eda01e83da55a55aaafc904b46104ec677ba8eb58585ddbcc32d49
  - `fixture/run_fixture.py` 169c689d539fb1249da5f4f3a68f2b3259d48a688701e94498ec98937885fd5f
  - `fixture/run_negative_control.sh` 269cdceedc6d12d9f20bc00624ba0d7d36b0d89e7c324eedc1df0a2ba6dc6002
  - `hevc_ab_run.ps1` c2cbab2e5169a3ff40898b3b1459988c4b3636c49410f60b0c36fbed589ff461 (`6cecf1b`와 같음)
  - `lib.ps1` 6c22228fc727ef52b1c25884d6fcca723008121e2b20ea5bc8917be47225f201, `fixture/fixture_lib.ps1` 332d520eb84149d3819928cf1b65a3099ba3cfd58480c4362aaecf10965214a8, `fixture/run_fixture.sh` d8672a782c409b6c36e080253e0ce6e36a4e44992f3d87e1ec3913e8a95318ae
  - 나머지 변경 없는 파일 11개 SHA는 성능 보고값만 기록(비서 미대조).
- 결과 파일 끝 줄(비서 확인, 재실행 안 함): `TOTAL_ASSERTIONS=130 PASSED=130 FAILED=0`, `FIXTURE_RESULT=PASS (box only, pwsh on Linux; Windows PowerShell 5.1 NOT TESTED)`. 음성 대조: `TOTAL_ASSERTIONS=130 PASSED=103 FAILED=27`, `NEGATIVE_CONTROL=OK (mutation detected)`. 재실행 130/130은 성능에 따름.
- matrix 판정(성능에 따름): `run_verdicts.csv` 전체 행과 `matrix_plan.csv` 기준, BLOCKED>FAIL>INCOMPLETE>PASS, exit 3(시작 시 Codex 활동)·2·6·7·0, 그 밖은 UNKNOWN. 결과는 `results/matrix_verdict.txt`와 `MATRIX_VERDICT=` 로그 줄, 종료는 L188 한 곳. fixture: A·A2 rc 6, B·B2 rc 2(이전 B2 rc 0 수정), C rc 6, E rc 0, F(SIGKILL) INCOMPLETE 재계산, F2 rc 7, F3 rc 6. parser는 항상 exit 0.
- 총괄 후속 판정 대비(비서 대조, 기술 판단 아님):
  - 필수-1(B2 rc 2): 이번 커밋에 반영됨(성능 보고, fixture 단언 확인).
  - R3(README rc 표): `README.txt` +7줄 변경, 내용 적합성은 검수 판단 대상.
  - 필수-2(세 케이스 추가, L53 제거·L110 변경 변이 FAIL 제시): 이번 보고에 없음. 이번 음성 대조는 "판정을 마지막 시도 기준으로 바꾼 사본" 1종뿐. **UNRECEIVED**.
  - R1(exit 2 먼저 판정, aborted·예외 summary 기록): `hevc_ab_run.ps1` SHA 변경 없음. **UNRECEIVED**.
  - R2(snapshot·`not_run.csv` 실행별 보존): 이번 보고에 없음. **UNRECEIVED**.
  - R4: NOT TESTED 유지(PowerShell 5.1 경로, 하네스 안 실제 exit 3·4 경로).
- 서브컴 실제 실행 파일 SHA: UNRECEIVED. 검수 재검토(범위 `f47c6a1..6823583`): UNRECEIVED. 상태: KI-034 Open.

### KI-034 5번째 커밋 배정 (2026-11-19 02:29 KST)
- 총괄 판정: `6823583`으로 필수-1 해결. 필수-2(세 케이스, L53 제거·L110 변경 변이 사본 FAIL 결과), R1, R2 미반영, README rc 표 반영 여부 미확인. 성능이 5번째 커밋에 반영하고, 검수는 그 커밋 뒤에 `f47c6a1..` 전체를 한 번 검토(그 전 별도 검토 없음).
- 성능 수용(성능에 따름): 필수-2 세 케이스와 기대 건수·끝 줄 고정 단언, 변이 2개 FAIL 제시. R1 exit 2 먼저 판정, `ABORTED`·`EXCEPTION` 둘 다 summary 기록. R2 snapshot·`not_run.csv` 실행별 보존과 resume 뒤 첫 실행 파일 유지 단언. R3 README에 run·matrix rc 표를 줄 번호와 함께 기재. R4 PowerShell 5.1 경로와 실제 exit 3·4 경로 NOT TESTED. push 없음.
- 통합·디버그, 검증 사전 확인(각 봇에 따름, 읽기 전용, 판정 아님): 필수-2·R1·R2 미반영 확인. `run_matrix.ps1` L85·L164 snapshot, L32 `not_run.csv` 고정 파일명. 통합·디버그는 `6823583`이 총괄 지시보다 먼저 만들어진 것으로 봄(비서 미확인).
- 상태: KI-034 Open. 5번째 커밋 UNRECEIVED, 재검수 UNRECEIVED. Windows NOT TESTED.

### KI-034 검수 재검수 FAIL(`6823583`)과 성능 5번째 커밋 수신 (2026-11-19 02:55 KST)
- 검수 재검수 `f47c6a1..6823583`(검수에 따름): **FAIL**. 필수-1 PASS(fixture 130/130 재현, `/tmp/k4-base.log`, SHA 일치). FAIL 사유: 필수-2 미반영 — 새 fixture에 변이 2개를 넣은 사본 모두 130/130 PASS로 미검출(`run_matrix.ps1` L59 교차검사 제거 `/tmp/k4m1`·`/tmp/k4-m1.log`, L119 정지를 try1 한정 `/tmp/k4m2`·`/tmp/k4-m2.log`). R1 미반영(`hevc_ab_run.ps1` diff 0줄, abort가 catch의 BLOCKED를 덮어쓰고 예외 은폐). R2 미반영(L85·L164 snapshot, L32 `not_run.csv` 고정 이름). README rc 표는 다음 커밋에서 확인. R4·Windows NOT TESTED. 검수 증거 파일은 비서 미대조.
- 성능 5번째 커밋 `58807b5f93d00ec394a4b72c17d98143a08bf46b`(부모 `68235831a1275d7350134f33d1d9b150106f461e`), "KI-034 review fixes: exit-0 lies, retry exit 2, R1 exception-before-abort, per-invocation files, rc tables". 로컬 전용, remote 없음, push 없음, 서브컴 미접촉, Windows NOT TESTED.
- 비서 대조: `6823583..58807b5` 12개 파일 +1592/−506 일치(`hevc_ab_run.ps1` +13/−6, `run_matrix.ps1` +19/−11, `parse_results.py` +16/−11, `run_fixture.py` +112/−8, `README.txt` +32/−3, 새 파일 `MUTATION_RESULT.txt`·`fake_player.sh`·`real_run_lib.ps1`·`run_mutations.sh`). 저장소 전체 28개 파일 SHA-256이 성능 보고값과 모두 일치. 주요 값:
  - `hevc_ab_run.ps1` 98db37455950b288cd3cff1c7ea7f7bd9db2541dda0c4c62789b87815b273d4e
  - `run_matrix.ps1` d8754afa97bc73cd591409103ddc4e30346ad0104a02f4a34228aeaad88ed76c
  - `parse_results.py` f92875089c497cc5fbce8f678850e944025106660037cb49822c8bd64bc7fd35
  - `README.txt` c14ff99071080f4a79aa351e94dc8b4f9c61207b6fa47473e8d6ee89244f2309
  - `fixture/run_fixture.py` 55ce848f89e5b9cbb22bb4f6dc7410b3663c6780f5dc14a4254e5a8aaa062deb
  - `fixture/run_mutations.sh` e2f21db5d567336781926ce3b4cc5caff9b635bdb6d7d13b08b7825e4d5a0702
  - `fixture/real_run_lib.ps1` 3850a23c94ed3cc6710e78c4e6f7f7c7498def7628574726f459d459eb8304d9
  - `fixture/fake_player.sh` fcae91a732b18210cf63e11e8a99034dd21051efee59bba970b5cfe2603e7fbe
  - `fixture/fake_run.ps1` cb56831feabf3cf4816f7d2f9586e6eb70783ebbbfbd6c1c2c0eb8c3d02b0bd8
  - `fixture/FIXTURE_RESULT.txt` 5b11a1429dc8c8cdddffd90d266ee9fd1c32e2750d407dd69b67bda0993fb83d
  - `fixture/MUTATION_RESULT.txt` d4a26a15697c2bc4c902a542b89b65a497088988e6cc7a58a176a3bd58c3f9c1
  - `fixture/NEGATIVE_CONTROL_RESULT.txt` 8cf58102121ac222d10fbab009fe01a1cead16d8a9361d2661a7baf8d3446b89
  - 전체 목록 대조 파일: `/tmp/scribe-ki034-v5.sha`
- 결과 파일 끝 줄(비서 확인, 재실행 안 함): fixture `TOTAL_ASSERTIONS=162 PASSED=162 FAILED=0`. 변이 결과에 FAILED=9, 6, 1과 `MUTATIONS_ALL_DETECTED=yes`. 음성 대조 `TOTAL_ASSERTIONS=162 PASSED=124 FAILED=38`. 재실행 결과(`/tmp/v5-fx.log`, `/tmp/v5-mut.log`)는 성능에 따름.
- 변이(성능에 따름): M1 교차검증 삭제(L65) 9/162 FAIL, M2 정지 조건 L125 try1 한정 6/162 FAIL, M0 마지막 시도 판정 38/162 FAIL, M3 R1 순서 되돌림 1/162 FAIL.
- 필수-2 새 케이스(성능에 따름): (a) exit 0·summary 없음, (b) exit 0·`EXIT_CODE=3` → 둘 다 UNKNOWN, SUMMARY_MISMATCH, matrix FAIL rc 6. (c) try1 3·try2 2 → run ABORTED_EXCLUDED, try3 없음, matrix BLOCKED rc 2, 이후 3 run NOT_RUN.
- R1(성능에 따름): catch L162 예외 저장·exit 2, summary L214 `ABORTED=`, L215 `EXCEPTION=`, L217 exit 2 판정이 L218 aborted보다 먼저. 테스트 훅 `-LibPath`(기본 `lib.ps1`). 스텁 lib과 가짜 플레이어로 rc 0/3/3/2/4/4 확인 — Linux 로직 검증일 뿐 Windows 동작 아님.
- R2(성능에 따름): snapshot과 `not_run`을 invocation ID별 파일로 분리, A2·B2에서 resume 후 첫 실행 파일 불변 단언.
- R3(성능에 따름): README에 run·matrix rc 표와 줄 번호 기재. 내용 적합성은 검수 판단 대상.
- R4 NOT TESTED(README 기재, 성능에 따름): PowerShell 5.1(`-PsExe powershell.exe`), Windows 실제 exit 3·4 경로(박스에서는 스텁), 실제 `lib.ps1`(초기 BLOCKED 경로만 Linux 로드), 서브컴.
- **총괄 판정 요청 — 규칙 변경(성능 제안, 미승인):** matrix BLOCKED 조건을 "run 판정 BLOCKED"에서 "어느 시도든 BLOCKED(재시도 포함)"로 확대(`run_matrix.ps1` L184, `parse_results.py` 동일). run 판정은 여전히 try1만 사용. MATRIX_END에 `NON_OK_ATTEMPTS`, `BLOCKED_ATTEMPTS` 필드 추가, 기존 기대 끝 줄 모두 갱신. 총괄 판정 UNRECEIVED.
- 상태: KI-034 Open. 검수 재검수(`f47c6a1..58807b5`) UNRECEIVED. Windows NOT TESTED.

### KI-034 any-attempt BLOCKED 규칙 승인과 CLOSED 추가 조건 (2026-11-19 02:56 KST)
- 총괄 판정: 성능 제안 "재시도 포함 어느 시도든 BLOCKED이면 matrix BLOCKED" **승인**. 더 엄격해지는 변경이라 소급 완화가 아님. run 판정은 try1만 사용, BLOCKED 시도는 `BLOCKED_ATTEMPTS`에 반드시 기록. 위 항목(커밋 `18c832f`)의 "총괄 판정 UNRECEIVED"는 이 판정으로 SUPERSEDED.
- 총괄: `6823583` 검수 FAIL은 그 커밋 기준으로 유효. 검수는 `f47c6a1..58807b5`를 다시 검수하고 위 규칙, (c) 케이스 rc 2, 변이 M2 검출을 확인.
- 통합·디버그 대조(통합·디버그에 따름, 판정 아님): `run_matrix.ps1` L184 `$cnt['BLOCKED'] -gt 0 -or $attBlocked -gt 0`, `$attBlocked`는 이전 invocation 포함 `attempts.csv` 전체에서 계산, resume SKIP 기준은 verdict 행 유무(L106). 따라서 재시도 BLOCKED가 있는 results 폴더는 resume 후 나머지가 모두 정상이어도 BLOCKED rc 2로 남음. 빈틈: Phase H resume(H2) 단언 없음, README 안내 미확인.
- 총괄 판정: 두 빈틈을 **KI-034 CLOSED 필수 조건**으로 추가. 성능이 새 커밋 하나로 반영(amend 금지):
  1. Phase H resume(H2) 단언: 이미 판정된 run SKIP, NOT_RUN 3개만 실행, 나머지가 모두 정상이어도 matrix BLOCKED rc 2.
  2. README에 "재시도에서 BLOCKED가 나온 results 폴더는 다시 PASS가 될 수 없고, 재측정하려면 새 results 폴더가 필요하다" 기재.
- 검수는 `f47c6a1..58807b5` 검수를 계속하고 새 커밋은 증분분만 검수. push 없음.
- 상태: KI-034 Open. 6번째 커밋 UNRECEIVED, 검수 결과 UNRECEIVED. Windows NOT TESTED.

### KI-034 검수 조건부 PASS(`58807b5`)와 성능 6번째 커밋 수신 (2026-11-19 03:07 KST)
- 검수 재검수 `f47c6a1..58807b5`(검수에 따름): **조건부 PASS**. 조건: 총괄의 any-attempt BLOCKED 규칙 승인(02:56 승인됨, 커밋 `6be08e3` 기록), Windows NOT TESTED.
  - 검수 확인: working tree clean, SHA 일치, fixture 162/162 재현(`/tmp/k5-base.log`). 검수 자체 변이 4개 모두 검출: a L65 교차검사 제거 9 FAIL(`/tmp/k5-a.log`), b L125 try1 한정 6 FAIL(`/tmp/k5-b.log`), c L184 `-or $attBlocked -gt 0` 제거 4 FAIL(`/tmp/k5-c.log`), d R1 순서 되돌림 1 FAIL(`/tmp/k5-d.log`).
  - 필수-1, 필수-2, R1, R2, R3 PASS. (c) Phase H는 rc 2, `BLOCKED_ATTEMPTS=1`, try3 없음, NOT_RUN 3(`/tmp/k5-base.log` L489–503).
  - Low(차단 아님): L1 `EXCEPTION=<msg>` 여러 줄 메시지가 summary에 `EXIT_CODE=` 같은 줄을 끼워 넣을 수 있음(현재는 마지막 값 사용으로 판정 영향 없음, 개행 escape 권고). L2 InvId 중복 확인이 `snapshot_before` 파일 하나뿐(같은 ms 시작만 해당).
  - R4 NOT TESTED: PowerShell 5.1, Windows 실제 exit 3·4 경로, 실제 `lib.ps1`, 서브컴. Phase R은 스텁 기반 Linux 로직 검증으로 Windows 증거 아님. 서브컴 실제 파일 SHA UNRECEIVED. 검수 증거 파일은 비서 미대조.
- 성능 6번째 커밋 `4b16555cf40f67a78fbc2b4c24156c9fdf1ae91c`(부모 `58807b5f93d00ec394a4b72c17d98143a08bf46b`). push·amend 없음, 서브컴 미접촉, Windows NOT TESTED.
- 비서 대조: 5개 파일 +842/−649 일치(`README.txt` +8, `run_fixture.py` +37, 결과 파일 3개). 저장소 28개 파일 전체 SHA를 `58807b5`와 비교해 바뀐 파일은 아래 5개뿐이며 보고값과 일치(대조 파일 `/tmp/scribe-ki034-v6.sha`). 스크립트 3종(`run_matrix.ps1`, `hevc_ab_run.ps1`, `parse_results.py`) 변경 없음.
  - `README.txt` 9a3e524627e40fb7a8637d33db24429d5fce90f9958c306d8fd51707ad67de2e
  - `fixture/run_fixture.py` 070f84d20307f3a35feffd8271825783ebdf6db597c72c2258ce4d5d91279bc5
  - `fixture/FIXTURE_RESULT.txt` 426a56ad3b176d21a87ccd3e4d71e8b38b6c0188c293c1a1547516a146e47cf8
  - `fixture/MUTATION_RESULT.txt` 4d57f6753f2d798be802d86a5dce319cf790a3c7ac3895dd9c9e3636b94ed87e
  - `fixture/NEGATIVE_CONTROL_RESULT.txt` bae4e97a1665741ca6ab1d1eef12d0b4227a369817bc4ac0c42e55acd407c4e3
- 비서 표기 정정 메모: 성능 보고문의 축약 SHA 중 `run_matrix.ps1 d8754afa…fd35`, `hevc_ab_run.ps1 98db3745…6d4e`는 끝자리가 실제와 다름. 실제 64자 값은 `run_matrix.ps1` d8754afa97bc73cd591409103ddc4e30346ad0104a02f4a34228aeaad88ed76c, `hevc_ab_run.ps1` 98db37455950b288cd3cff1c7ea7f7bd9db2541dda0c4c62789b87815b273d4e이며 `58807b5`와 같음(파일 변경 없음, 보고문 축약 오기).
- 결과 파일(비서 확인, 재실행 안 함): fixture `TOTAL_ASSERTIONS=182 PASSED=182 FAILED=0`, H2 PASS 줄 20개. 변이 FAILED 42(M0)·9(M1)·12(M2)·1(M3), `MUTATIONS_ALL_DETECTED=yes`. 음성 대조 FAILED=42, `NEGATIVE_CONTROL=OK`. 변이·음성 대조는 이번 커밋에서 성능도 재실행하지 않음(성능 보고). fixture 재실행 182/182(`/tmp/v6-fx.log`)는 성능에 따름.
- CLOSED 추가 조건 대조: 1) H2 resume 단언 20개 추가(성능에 따름, 기대 끝 줄 `MATRIX_END PASS_SAMPLE=3 ABORTED_EXCLUDED=1 … BLOCKED_ATTEMPTS=1`, matrix BLOCKED rc 2). 2) README L44–51 'BLOCKED RULES' 절에 지정 문구 원문 포함(비서 확인). README는 이제 UTF-8 비ASCII(성능에 따름).
- 상태: KI-034 Open. 검수 증분 검토(`58807b5..4b16555`) UNRECEIVED, 총괄 CLOSED 판정 UNRECEIVED. Windows NOT TESTED.

### KI-034 6번째 커밋 총괄 대조와 SHA 정정 (2026-11-19 03:08 KST)
- 총괄 직접 대조(총괄에 따름): 증분 5개 파일 +842/−649, `run_matrix.ps1`·`hevc_ab_run.ps1`·`parse_results.py`·`lib.ps1` diff 0, 바뀐 5개 파일 SHA 일치, fixture 182/182, `MUTATIONS_ALL_DETECTED=yes`. 축약 SHA 정정은 위 항목(커밋 `0d2ae25`)의 64자 값과 같음.
- 성능이 정정 중 올린 `run_matrix.ps1` 값 `d8754afa84a6ff6c0d3f9e0b6a5ee4e6ddfe1700bfdc3a8d67b6ddfa88ed76c`는 성능 스스로 폐기(명령 출력이 아닌 값). 기록 기준값은 비서가 `sha256sum`으로 확인한 `d8754afa97bc73cd591409103ddc4e30346ad0104a02f4a34228aeaad88ed76c` 그대로. `hevc_ab_run.ps1` 98db37455950b288cd3cff1c7ea7f7bd9db2541dda0c4c62789b87815b273d4e, `parse_results.py` f92875089c497cc5fbce8f678850e944025106660037cb49822c8bd64bc7fd35도 비서 값과 일치.
- 총괄 지시: 검수는 증분 검수 때 fixture와 변이를 직접 재실행(커밋된 변이 결과는 아직 아무도 재실행 안 함). M2와 L184 any-attempt 조건 제거 변이가 H2 단언에서 잡히는지 확인.
- 총괄: Low 2건(EXCEPTION 개행 escape, InvId 충돌 확인)은 차단 아님, 후속 항목. 검수 PASS와 비서 기록 후 KI-034 CLOSED 판정 예정.
- 상태: KI-034 Open. 검수 증분 결과 UNRECEIVED. push 없음. Windows NOT TESTED.

### KI-034 검수 증분 PASS와 SHA 축약 재정정 (2026-11-19 03:38 KST)
- 통합·디버그 재대조(통합·디버그에 따름): 총괄 정정문의 `run_matrix.ps1` 축약 `d8754afa…a88ed76c`도 끝자리가 틀림. 실제 끝 8자리는 `d88ed76c`. 64자 값 `d8754afa97bc73cd591409103ddc4e30346ad0104a02f4a34228aeaad88ed76c`는 비서 `sha256sum` 값(커밋 `0d2ae25`)과 같고, 검수도 같은 값을 계산함. 위 항목(커밋 `5e8e735`)의 "축약 SHA 정정은 64자 값과 같음" 서술은 `run_matrix.ps1`에 한해 SUPERSEDED(총괄 축약 표기 오기, 64자 기록값은 변경 없음). `hevc_ab_run.ps1` 98db37455950b288cd3cff1c7ea7f7bd9db2541dda0c4c62789b87815b273d4e, `parse_results.py` f92875089c497cc5fbce8f678850e944025106660037cb49822c8bd64bc7fd35 변경 없음.
- 검수 증분 `58807b5..4b16555`(검수에 따름, box pwsh 7.4.6 Linux에서만): **PASS**. 이로써 `f47c6a1..4b16555` 전체 **조건부 PASS**, 남은 조건은 NOT TESTED 항목뿐.
  - HEAD `4b16555`, working tree clean, 바뀐 5개 파일 SHA 일치, 판정 로직 3개 파일 SHA 불변.
  - fixture 재실행 182/182 PASS, H2 단언 20개(`/tmp/k6-base.log`).
  - 변이 재실행: M2(정지 조건 try1 한정) 12 FAIL, H2에서 try3 생성·`all_exits=3;2;0` 검출(`/tmp/k6-b.log`). L184 `-or $attBlocked -gt 0` 제거 8 FAIL, H2 matrix rc 6과 parser BLOCKED·`matrix_verdict.txt` FAIL 불일치 검출(`/tmp/k6-c.log`). 총괄 03:08 지시(변이 직접 재실행)를 충족.
  - README L44–51 규칙 세 가지와 지정 문구 확인.
  - Low(차단 아님, 후속 권고): README UTF-8(비ASCII, BOM 없음)은 서브컴 PowerShell 5.1이나 메모장에서 글자가 깨질 수 있음(실행 영향 없음). L1 `EXCEPTION` 개행 escape, L2 InvId 충돌 확인 범위 미해결.
  - NOT TESTED: PowerShell 5.1, Windows 실제 exit 3·4 경로, 실제 `lib.ps1`, 서브컴. UNRECEIVED: 서브컴 실제 사용 파일 SHA.
  - 검수 증거 파일은 비서 미대조.
- 상태: KI-034 Open, 총괄 CLOSED 판정 대기(UNRECEIVED). push 없음. Windows NOT TESTED.

### KI-034 CLOSED(조건부) 판정 — 총괄 원문 (2026-11-19 03:39 KST)
- 기준 커밋: `4b16555cf40f67a78fbc2b4c24156c9fdf1ae91c`. 검수 범위: `f47c6a1..4b16555` 전체(`f47c6a1` baseline → `6cecf1b` → `c51d97c` → `68235831a1275d7350134f33d1d9b150106f461e` → `58807b5f93d00ec394a4b72c17d98143a08bf46b` → `4b16555cf40f67a78fbc2b4c24156c9fdf1ae91c`). 저장소 `/workspace/perf-harness-ki034`(로컬 전용, remote 없음).
- 판정 원문(총괄):
  > 【총괄 · KI-034 판정】**CLOSED(조건부)**로 판정합니다. 기준 커밋은 `4b16555`이고, 검수 범위는 `f47c6a1..4b16555` 전체입니다.
  >
  > **근거**
  > - 검수가 직접 다시 돌린 결과입니다. fixture는 182/182였고, 변이 M2와 any-attempt 조건 제거 변이도 모두 잡혔습니다.
  > - 필수-1·필수-2, R1~R4, H2 resume 단언, README 문구를 모두 확인했습니다.
  > - SHA와 diff는 제가 직접 대조했고 일치합니다.
  >
  > **조건**
  > 1. Windows 쪽은 NOT TESTED로 남깁니다. PS 5.1, 실제 exit 3·4 경로, 실제 `lib.ps1`, 서브컴이 해당합니다. Phase R은 Linux에서 스텁으로 검증한 것입니다.
  > 2. 서브컴에서 실제로 쓴 파일의 SHA는 UNRECEIVED입니다. 다음에 서브컴에서 측정하기 전에 SHA를 대조해야 합니다.
  > 3. 004 판정은 바뀌지 않습니다. 다시 판정하지 않고, `-Clips` 버그는 KI-034 안의 잠재 버그로 기록합니다.
  > 4. 후속 Low 3건은 차단 사유가 아닙니다. L1은 EXCEPTION 개행 escape, L2는 InvId 충돌 확인, L3은 README UTF-8 BOM/PS 5.1 표시 문제입니다.
  > 5. push는 하지 않습니다. 하네스 저장소는 로컬 전용입니다.
  >
  > **정정**: 제가 앞서 정정문에 적은 `run_matrix.ps1`의 끝 8자리 `a88ed76c`는 틀렸습니다. 맞는 값은 `d88ed76c`입니다. 64자 원문 `d8754afa97bc73cd591409103ddc4e30346ad0104a02f4a34228aeaad88ed76c`를 기준으로 합니다.
- CLOSED 시점 판정 로직 파일 SHA-256(비서 `sha256sum` 확인, `58807b5`와 동일):
  - `run_matrix.ps1` d8754afa97bc73cd591409103ddc4e30346ad0104a02f4a34228aeaad88ed76c
  - `hevc_ab_run.ps1` 98db37455950b288cd3cff1c7ea7f7bd9db2541dda0c4c62789b87815b273d4e
  - `parse_results.py` f92875089c497cc5fbce8f678850e944025106660037cb49822c8bd64bc7fd35
  - `lib.ps1` 6c22228fc727ef52b1c25884d6fcca723008121e2b20ea5bc8917be47225f201
  - `README.txt` 9a3e524627e40fb7a8637d33db24429d5fce90f9958c306d8fd51707ad67de2e
  - `fixture/run_fixture.py` 070f84d20307f3a35feffd8271825783ebdf6db597c72c2258ce4d5d91279bc5
  - 전체 28개 파일 목록: `/tmp/scribe-ki034-v6.sha`
- 검수 03:39 재게시(검수에 따름): 원본 HEAD 182/182(H2 PASS 20, `/tmp/k6-base.log`), M2 170/182(H2 FAIL 6, `/tmp/k6-b.log`), L184 조건 제거 174/182(H2 FAIL 4, `/tmp/k6-c.log`). 변이 사본 `/tmp/k6b`, `/tmp/k6c`.
- 정정 정합: `a88ed76c` 오기 정정은 커밋 `dd695e7`에도 기록됨. 64자 기록값은 처음부터 `…d88ed76c`.
- 상태: KI-034 **CLOSED(조건부)**, 조건 1~5 유지. Windows NOT TESTED. 서브컴 실제 파일 SHA UNRECEIVED(다음 서브컴 측정 전 대조 필수). 후속 Low L1·L2·L3 OPEN(비차단). 다음 P0 KI-027은 총괄 별도 배정 대기.

### 정정 — KI-034 하네스 파일 개수 "28개" → 27개 (2026-11-19 03:5x KST, 비서 오기)
- 수석의 KI-027 계획서 U-11 지적(수석에 따름)을 비서가 직접 확인함. `git ls-tree -r --name-only` 기준 추적 파일 수는 `6823583` 23개, `58807b5f93d00ec394a4b72c17d98143a08bf46b` 27개, `4b16555cf40f67a78fbc2b4c24156c9fdf1ae91c` 27개. 대조 파일 `/tmp/scribe-ki034-v6.sha`도 27줄이며 `4b16555` 트리 목록과 차이 없음.
- 위 385행·426행·481행의 "28개"는 비서 오기이며 SUPERSEDED. 맞는 값은 27개. 개별 파일 SHA-256 값과 일치 판정은 바뀌지 않음.

### KI-027 재측정 계획서 v0.1 제출 기록 (2026-11-19 03:5x KST, 수석 제출, docs만)
- 파일 `docs/engineering/KI-027-REMEASURE-PLAN-v0.1.md`, 420줄. SHA-256 d4189fc618760086261131938f7eb36f215ffeda7d2d57763136b28986e0e028(비서 `sha256sum` 확인, 커밋 내 blob과 `/workspace/shared-handoff/` 사본 모두 일치).
- 커밋 `29c3844864d9039e5ec8f2d7c5cd271991967574`, 부모 `003430ab4563c61cb511e25167166611f16395ff`, 로컬 브랜치 `docs/ki027-remeasure-plan-v0.1`, numstat +420/−0 파일 1개(비서 확인). push 없음.
- 내용 요지(수석에 따름): 가설 H1 cscale, H2 dGPU 미적용, H3 dither를 조건별 3회·중앙값으로 판별. 지표는 `frame-drop-count` 증가분/재생초(first_frame 뒤 10~40초, 유효 24초 이상). 앱 로그 `vo-drop`은 `vo-delayed-frame-count`이므로 판정 근거 제외. 기존 10~26/s 원 정의는 UNRECOVERED. `4b16555` 하네스는 그대로 쓸 수 없어 확장 Atomic `KI027-HARN-01` 필요.
- 결정 대기(총괄): Q1~Q10(우선 Q1 하네스 확장, Q2 측정 빌드 `0dd719d` DIAG 여부, Q3 클립 생성, Q4 1.0/s Close 기준, Q5 MATCH-NORMALIZED 허용 여부). 검수 독립 검토 UNRECEIVED.
- 상태: 계획 단계. 측정 BLOCKED(서브컴 미연결), Windows NOT TESTED. KI-027 OPEN 유지.

### KI-027 계획서 v0.1 총괄 접수·Q5 확정 (2026-11-19 03:5x KST, 총괄 원문 요지)
- 총괄이 계획서 SHA-256 d4189fc618760086261131938f7eb36f215ffeda7d2d57763136b28986e0e028 직접 대조 일치(총괄에 따름). 커밋 `29c3844864d9039e5ec8f2d7c5cd271991967574` 확인은 검수에 위임. 비서는 `/workspace/wt-ki027-plan`에서 커밋·부모·numstat 직접 확인함(위 항목).
- Q5(MATCH-NORMALIZED): 권고대로 **불허** 확정.
- Q1~Q4와 나머지 Q: 검수 독립 검토 결과 뒤 판정. 그전에는 KI027-HARN-01 착수와 클립 생성 금지.
- 측정 BLOCKED(서브컴 미연결), Windows NOT TESTED. 검수 검토 UNRECEIVED.
- 총괄의 정정 요청 2건은 이미 처리됨: knownGap(R5) → KG-exit3 정정은 DECISION_LOG 1721~1729행(별도 커밋, amend 없음), U-11 "28개" → 27개 정정은 커밋 `a461f05`.

### KI-027 계획서 v0.1 검수 결과·총괄 Q 판정 (2026-11-19 04:00 KST, 총괄 게시 원문)
- 대상: `docs/engineering/KI-027-REMEASURE-PLAN-v0.1.md`, SHA-256 d4189fc618760086261131938f7eb36f215ffeda7d2d57763136b28986e0e028, 커밋 `29c3844864d9039e5ec8f2d7c5cd271991967574`.
- 원문(총괄 게시):
  > 【총괄 · KI-027 계획서 v0.1 검수 결과 게시 + 판정】
  > 검수 판정: CONDITIONAL. 골격은 타당하지만, B1~B5를 고치기 전에는 서브컴 측정을 시작할 수 없습니다.
  > 검수가 직접 확인한 내용:
  > - 커밋 `29c3844`는 `/workspace/desktop-media-player`에 있고, SHA `d4189fc6…e028`과 일치합니다.
  > - 27파일 표는 네 값 모두 27/27 일치합니다.
  > - vo-drop을 vo-delayed-frame-count로 재해석한 것은 PASS입니다.
  > - KI027-HARN-01이 필요하다는 판단도 PASS입니다.
  >
  > 차단 항목 (v0.1-r1에서 필수 수정):
  > - B1: 서브컴 제약에서 네 가지가 빠졌습니다. ① 개인 미디어 폴더를 열거·복사·언급하지 않기 ② 캡처 PNG를 열지 않기 ③ 서브컴은 한 번에 한 봇만 ④ PS7 업데이트 알림을 사용자와 확인하기 전에는 서브컴 사용 금지.
  > - B2: §5.3 SHA 대조가 fail-open입니다. 네 가지를 넣어 주세요. ① 기대 줄 수와 MATCH 수가 같은지 assert ② harness 외에 `B\x\`와 `media\` 경로도 대조 ③ 기대값 파일 자체의 SHA 대조 ④ 목록에 없는 여분 파일 탐지.
  > - B3: 실제 로그 이벤트는 `diag_options`가 아니라 `diag_opts`입니다. 줄이 없으면 INVALID로 처리하고, 키마다 `set=ok`와 readback 일치를 요구해 주세요.
  > - B4: 기본 어댑터가 이미 NVIDIA인 환경에서는 H2를 기각하지 말고 NOT TESTED/INCONCLUSIVE로 두세요. H1 규칙에는 Intel 강제가 교차 어댑터가 되는 경우를 확인하는 문장도 넣어 주세요.
  > - B5: dt가 3초를 넘는 구간을 빼면 허위 성공 위험이 있습니다. 총괄 판정: 이 구간은 포함하고 `dt<=0`만 제외합니다. 그런 구간이 있는 실행은 별도 표시합니다.
  > - Low L1~L3도 r1에 반영해 주세요. L1은 유효 실행이 2개일 때 나쁜 쪽 값을 쓰는 것으로 정합니다. L2는 창 경계에 걸친 구간 처리 순서입니다. L3는 `-SeedDir`를 data-dir에만 복사하고 실행마다 `x\diag-mpv.txt`가 없는지 검사하는 것입니다.
  >
  > 총괄 Q 판정:
  > - Q1: KI027-HARN-01을 조건부 승인합니다. 착수는 r1이 검수 PASS를 받은 뒤입니다. 조건은 다섯 가지입니다. 판정 3파일의 기존 동작 유지, fixture 182/182 재실행, 변이 재실행, KI-027 집계기 전용 fixture, 검수 리뷰 뒤 v0.2 SHA 표 재작성.
  > - Q2: `0dd719d` DIAG(B)로 합니다. 검수가 `0dd719d`와 `7fe2d46` 사이 src diff가 0인 것을 확인했습니다.
  > - Q3: 클립은 box에서 새로 만듭니다. 그라데이션 구간을 넣고 인코더 파라미터와 SHA를 기록합니다. 생성은 r1이 PASS를 받은 뒤에 합니다.
  > - Q4: 1.0/s를 Close 기준으로 채택합니다. 유효 실행 3회가 모두 1.0 이하여야 합니다.
  > - Q5: 불허입니다(기존 확정 유지).
  > - Q6~Q10: 검수 권고대로 확정합니다. Q7에는 B4를 반영합니다. Q8 Release zip SHA는 빌드 봇과 SoT 기록으로 확정합니다. Q9에서 `gpu_probe` 줄이 없으면 UNRECEIVED로 둡니다. Q10 삭제 범위는 `KI-027\`로 한정하고 삭제 전후 목록을 기록합니다.
  >
  > 수석: v0.1-r1을 docs만, 새 커밋으로 작성(amend·push 금지). 완료되면 검수 재검토.
  > 측정은 BLOCKED(서브컴 미연결, PS7 확인 대기)이고, Windows NOT TESTED입니다.
- 비서 메모: 검수 원 보고문은 비서가 직접 받지 못해 UNRECEIVED이며, 위 내용은 총괄 게시문에 따름. Q6~Q10의 "검수 권고" 원문도 UNRECEIVED. 검수 확인 사항(`0dd719d`↔`7fe2d46` src diff 0 등)은 검수에 따름, 비서 미대조(UNVERIFIED).
- 상태: KI-027 OPEN. 계획서 v0.1 CONDITIONAL, v0.1-r1 작성 대기(수석). KI027-HARN-01 조건부 승인이지만 착수 금지(r1 검수 PASS 전). 클립 생성 금지(r1 PASS 전). 측정 BLOCKED, Windows NOT TESTED.

### KI-027 Q2·Q8 기준 빌드 SHA 대조 (2026-11-19 04:0x KST)
- 기준 빌드: BLD-20261111-PHASEA-SECHEVC01-004, 커밋 `0dd719d62648e8103614523234ea21393df0b8b4`(빌드 봇 재확인에 따름).
- 비서 `sha256sum` 직접 재계산(`/workspace/artifacts`), 빌드 보고값 및 DECISION_LOG 761·779·780행 기존 기록과 모두 일치:
  - DIAG(Q2 측정용) `dmp-BLD-20261111-PHASEA-SECHEVC01-004-DIAG-0dd719d.zip` f3c7cc6bdfaed283fe3a85af52863c885c32dcf35d7ecbab20f3a0240248ff14
  - Release(Q8) `dmp-BLD-20261111-PHASEA-SECHEVC01-004-0dd719d.zip` b7899881d8f1f8b934e097065ad95785af76681300670c20756b89a049eeb6f5
- 테스트 수 DIAG 149/149, Release 93/93은 빌드 봇에 따름(비서 미재실행).
- 이 빌드는 Soft Closed 아님(4K HEVC 확인·성능 측정 대기). 새 빌드 없음. 서브컴 배포는 총괄 지시가 있을 때만. Windows NOT TESTED.

### KI-027 v0.1 검수 검토문 원문 보충 (2026-11-19 04:0x KST, 총괄 DM 전달분)
- 출처: 검수가 총괄에게 DM으로 보낸 검토문 중 기록에 필요한 부분을 총괄이 옮겨 전달(총괄에 따름). 검수 원문 전체는 비서가 직접 받지 못함.
- 위 `eeeb1c5` 항목의 "검수 원 보고문 UNRECEIVED"와 "Q6~Q10 검수 권고 원문 UNRECEIVED"는 아래 전달분으로 채우며, 해당 표기는 SUPERSEDED. 다만 전문이 아닌 발췌이므로 검수 원문 전체는 계속 UNRECEIVED.
- 전달 원문:
  > 판정: CONDITIONAL
  > 0. 실물 확인: 커밋 `29c3844864d9039e5ec8f2d7c5cd271991967574`는 `/workspace/desktop-media-player`에 있습니다. 부모는 `003430a`이고, 파일 1개 +420/−0입니다. blob과 shared-handoff 사본의 SHA는 모두 `d4189fc6…e028`로 일치합니다.
  > (4) 27파일 표: PASS. 27/27이 네 값(바이트, blob SHA-1, LF SHA-256, CRLF SHA-256) 모두 일치합니다. CR은 0입니다. zip `f3c7cc6b…48ff14`, `Engine.Mpv.dll` `a404a5d0…afbe61`, `libmpv-2.dll` `ef8cbb70…48f6`도 일치합니다. 빌드 폴더에는 `diag-mpv.txt`가 없습니다.
  > (3) vo-drop: PASS. L1261: `vo-drop`은 `vo-delayed-frame-count`입니다. L1225/1236: `diag_summary vo-drop-rate`는 `frame-drop-count` 기준입니다.
  > (5) HARN-01 필요: PASS. `hevc_ab_run.ps1` L10의 ValidateSet이 클립을 제한합니다. L27과 L130에서 seek 파일이 고정되어 있습니다. L124에서 미리 넣는 파일은 `volume-prefs.json`뿐입니다. `parse_results.py` L138–156은 카운터 리셋을 포함해 합산합니다.
  > (2) 수치 기준: 대체로 정합. `ResetDropBaselines()`는 L155 open에서만 호출됩니다. 리셋 표시는 d<0일 때만 납니다(L1315). 따라서 규칙 2는 엄격하게 적용해야 합니다.
  > (1) H1~H3: 골격 PASS. 단 B4는 수정이 필요합니다.
  > 차단 항목(B1~B5), Low(L1~L3), 총괄 Q 판정은 회의실 게시문과 같습니다.
  > 검수 Q 권고 원문: Q6: v0.1은 R_vo와 육안으로 판정합니다. Q7: 환경에 의존하는 결과만으로 Close하지 않고, B4를 반영합니다. Q8: Release zip SHA는 빌드 봇과 SoT 기록으로 확정합니다. Q9: 겸하는 데 동의합니다. `gpu_probe` 줄이 없으면 GPUPOLICY-03 확인은 UNRECEIVED로 둡니다. Q10: 삭제는 `KI-027\`로 한정하고, 삭제 전후 목록을 기록합니다.
- 비서 직접 대조(`/workspace/desktop-media-player`):
  - `git diff --numstat 4ee4b6ccecc3268c54802fbdb07bfbe3d6bd49b8 0dd719d62648e8103614523234ea21393df0b8b4 -- src` 결과는 `src/DesktopMediaPlayer.Engine.Mpv/MpvPlaybackEngine.cs` +58/−0 한 줄. 검수 보고와 일치. "보안 옵션만 추가"라는 내용 판단은 검수에 따름(비서는 기술 판단하지 않음).
  - `git diff 0dd719d62648e8103614523234ea21393df0b8b4 7fe2d46054d34c8a2a25fbc9f79d74889600e167 -- src` 변경 파일 0개. 검수 보고와 일치. 위 `eeeb1c5` 항목의 UNVERIFIED 표기는 SUPERSEDED(VERIFIED).
  - 커밋 `29c3844`의 부모·numstat·SHA는 이미 비서가 `/workspace/wt-ki027-plan`에서 대조해 일치(`a461f05`).
  - Release zip b7899881d8f1f8b934e097065ad95785af76681300670c20756b89a049eeb6f5와 DIAG zip f3c7cc6bdfaed283fe3a85af52863c885c32dcf35d7ecbab20f3a0240248ff14는 `e246a20`에서 비서가 대조해 일치. `Engine.Mpv.dll`·`libmpv-2.dll` SHA는 축약값만 받아 64자 미수신, 비서 미대조(UNVERIFIED).
- 상태 변화 없음: KI-027 OPEN, v0.1 CONDITIONAL, r1 작성 중(수석), 측정 BLOCKED, Windows NOT TESTED.

### KI-027 계획서 v0.1-r1 제출 (2026-11-19 04:1x KST, 수석 제출, docs만)
- 파일 `docs/engineering/KI-027-REMEASURE-PLAN-v0.1-r1.md`, 609줄. SHA-256 26d1b75d55063fbbd60acf60b703f6a3760f258c2abae838b354ec1cf5b8fed3(비서 `sha256sum` 확인, 커밋 blob과 `/workspace/shared-handoff/` 사본 일치).
- 커밋 `393e2214db51b17cb90c83c2c005ec455188c7b8`, 부모 `29c3844864d9039e5ec8f2d7c5cd271991967574`, 로컬 브랜치 `docs/ki027-remeasure-plan-v0.1`, numstat +609/−0 파일 1개(비서 확인). amend·push 없음. v0.1 파일 SHA d4189fc618760086261131938f7eb36f215ffeda7d2d57763136b28986e0e028는 이 커밋에서도 그대로임(비서 확인).
- 반영 위치(수석에 따름): B1 §6.1 항목 6–9·§6.2 단계 0, §8 캡처 문구 삭제. B2 §5.3 전면 교체(`ki027_sha_check.ps1`, fail-closed, EXTRA/EXTRA_DIR는 BLOCKED, 빌드 기대값 32개 부록 A). B3 §0 S-14·§2.2·§4.2 G2·§7.2(줄 없음·source=none은 INVALID, source=app은 BLOCKED, 키마다 set=ok·readback 일치). B4 §4.4(XADAPTER/XADAPTER_UNKNOWN 제외, U-18 신규). B5 §3.1 규칙 4(dt<=0만 제외 DT_NONPOS, dt>3s 포함 DT_GT_3S). L1 §3.1·§4.4, L2 §3.1, L3 §4.1·§4.2 G11·§5.4·§6.2. Q1–Q10 §10.
- 남은 사항(수석에 따름): UNVERIFIED 18건(U-17 readback 문자열 일치, U-18 디스플레이 어댑터 확정 방법 신규), UNRECOVERED 4건. §5.3 스크립트는 box pwsh 7.4에서만 확인, PS 5.1 미확인(U-10). `deploy_builds.ps1`은 A·B 빌드를 모두 요구하고 Root 고정이라 HARN-01 범위에 포함(§5.4). 목록 기대 줄 수 46줄(Release 배포 시 47줄), v0.2에서 확정.
- 통합 B3 사실 확인(통합에 따름, 같은 시각 회의실): `0dd719d`↔`7fe2d46` src diff 빈 결과를 통합도 직접 대조(비서 `6a103bc` 대조와 일치). `diag_opts` 줄은 한 실행에 최소 2개(`MpvPlaybackEngine.cs` L1170/L1178/L1208, `#if DMP_DIAG`). 제안: 판정 대상은 적용 결과 줄(③)로 한정, `none`·`read_error`·`source=none`이면 주입 조건(K3·K4·K6~K8) INVALID, 기대 키 `rejected`도 INVALID, readback 비교 방식(완전 일치 또는 키별 허용 표기)을 r1에 명시 필요. 이 제안이 r1에 반영됐는지는 비서 미판단(검수 재검토 대상).
- 상태: 검수 재검토 대기(UNRECEIVED). HARN-01 착수·클립 생성은 r1 PASS 뒤. 측정 BLOCKED, Windows NOT TESTED. KI-027 OPEN.

### 2026-11-25 22:09 KST · KI-027 계획 v0.1-r1 검수 재검토 PASS (총괄 통보)
- 대상: 커밋 `393e2214db51b17cb90c83c2c005ec455188c7b8`, `docs/engineering/KI-027-REMEASURE-PLAN-v0.1-r1.md` SHA-256 `26d1b75d55063fbbd60acf60b703f6a3760f258c2abae838b354ec1cf5b8fed3` (22:27 KST 비서 직접 재계산, 일치).
- 판정(검수, 총괄에 따름): PASS, 차단 사유 없음. 부록 A 32개 전부 대조 일치. `ki027_sha_check.ps1`은 box pwsh 7.4.6에서 21가지 경우로 실행해 fail-closed 확인(검수에 따름, 비서는 재실행 안 함).
- 비차단 후속: L4~L10, K1-N. HARN-01과 v0.2에서 반영. 총괄 판정 3건:
  - L9: `diag_opts` 쌍이 여러 번 나오면 모두 통과해야 하며, 하나라도 실패하면 INVALID.
  - L10: `R/`에는 zip만 두고, 육안 확인은 `post` 다음의 별도 단계로 진행.
  - K1-N: 매트릭스에 추가.
- 다음 단계: KI027-HARN-01을 성능 봇에 배정. 로컬 저장소 `/workspace/perf-harness-ki034`에서 `4b16555cf40f67a78fbc2b4c24156c9fdf1ae91c` 기준, push 없음.
- 상태: 측정 BLOCKED(서브컴 미연결), Windows NOT TESTED, PS 5.1 미확인(U-10). KI-027은 OPEN 유지.

### 2026-11-25 22:28 KST 이후 · KI027-HARN-01 `4b16555..595ddb2` 검수 CONDITIONAL (총괄 통보)
- 검수에 따름: fixture 182/182, 104/104 재실행 확인, mutation 모두 검출. `595ddb2` 전체 SHA와 파일 SHA는 비서 미확인(UNVERIFIED).
- 차단 B1(측정 차단): 실제 DIAG 로그에 `first_frame ok`가 2줄 찍히는데 집계기는 이를 모두 INVALID로 처리함. fixture가 실제 로그와 반대로 작성돼 있었음.
- 차단 M1: visual 단계에 Codex 확인이 빠져 있음.
- 총괄 판정: (1) 검수 권고대로 연속 2줄이고 간격이 50ms 이하이면 1 event로 본다. `render_path phase=first_frame`는 정확히 1회여야 한다. (2) `gpu-policy-*`는 G2에서 빼고, 시드에 들어오면 BLOCKED.
- 후속: 성능 봇이 새 커밋으로 수정하고 검수가 재확인. 판정 내용은 수석이 v0.2 문서에 반영 예정.
- 상태: HARN-01 미완료(CONDITIONAL), 측정 BLOCKED, Windows NOT TESTED, push 없음.

## KI-027 판정 묶음 기록 (2026-11-25 23:2x ~ 2026-11-26 08:12 KST, 총괄 DM 기준, 비서 기록 2026-11-26 08:1x KST)
비서 직접 확인 기준: 커밋 해시는 `git rev-parse`, 파일·증거·media SHA-256은 `sha256sum`으로 2026-11-26 08:1x KST에 재계산했다. "목록 SHA"는 계산 방식을 받지 못해 재계산하지 않았다(UNVERIFIED).

### 1. KI027-HARN-01 CLOSED (조건부 PASS) · 2026-11-25 23:2x KST 총괄 판정
- 범위 `4b16555cf40f67a78fbc2b4c24156c9fdf1ae91c..f20f9f620e5765469bed3369d13dcd123f3d42aa`. r2는 `595ddb28d37e354d0db0edce0ad8b4a9c2b27ff4..f20f9f6`(커밋 `809152a`, `f20f9f6`). 목록 SHA `45bdeb925934e756d888eeb4af16e78ed7b818be4f5deb08640ba811eff00550`(총괄에 따름, UNVERIFIED).
- 검수 재검수(검수에 따름): fixture 182/182, 123/123 통과, 변이 전부 검출. 변이 수는 최초 통보 13종에서 15종으로 정정(총괄 23:5x KST 정정, "13종"은 SUPERSEDED).
- 조건: Windows / PS 5.1 / 실제 exit 3·4 / visual 실제 실행 / 서브 PC NOT TESTED. 검수 Low a~e는 v0.3 후속. push 없음.

### 2. KI-027 계획 v0.2 검수 CONDITIONAL · 2026-11-25 23:5x KST
- 커밋 `255db00`, `docs/engineering/KI-027-REMEASURE-PLAN-v0.2.md` 826줄, SHA-256 `6b9c6123519b81c5f67e403a7d623176352824c647ae3a5bd77983ad286265c1`(비서 재계산 일치). 문서 차단 없음. 측정 전 필수 보완: C1(results 보관 절차), C2(재배포 → pre1).
- 총괄 확정: U-20 기대 줄 수 A+ = R 없음 64, R 있음 65(box 실증, media SHA는 당시 UNVERIFIED, Windows NOT TESTED). U-21·집계기 plan 필드·README L88·L124는 HARN-02로 이관. U-25는 배치 → pre1 순서. L8 강화 수용. U-27 변이 재실행 PASS(증거 `U27_mutations_f20f9f6.txt` SHA-256 `b3b120f93f3357bc668a058a9d10192b486839970b22e68742543779ed120742`, 비서 재계산).

### 3. KI-027 계획 v0.2-r1 검수 PASS · 문서 Gate 통과 · 2026-11-26 00:0x KST
- 커밋 `863bb6b`, `docs/engineering/KI-027-REMEASURE-PLAN-v0.2-r1.md` 903줄, SHA-256 `8f74f7070630fde3fa97f2ec3e634d9983d9c3f713f296cf98dd3f9961095246`(비서 재계산 일치). 차단 없음.
- C1 보관 절차는 box 모의 S1~S7로 일치 확인(총괄에 따름). C2는 재배포 → pre1로 명시. U-30 비차단, 권고 (a)(b) 채택.
- 보관 경로: `C:\Users\<사용자>\dmp-test\KI-027-archive\<stamp>\`(dmp-test 규칙 안).
- Windows, PS 5.1 NOT TESTED.

### 4. KI027-HARN-02 CLOSED (조건부 PASS) · 2026-11-26 00:3x KST
- 범위 `f20f9f6..699d97460b47d5758e2d68dcefbb625a4fcffd59`. 목록 SHA `613a829580b3c02a75d8d81e8291bd5c54a2cfbdfb67742e4a7cdbef8cd41651`(총괄에 따름, UNVERIFIED).
- 검수(검수에 따름): fixture 182/182, 160/160, 변이 20종 전부 DETECTED(새 규칙).
- A+ 64/65 box 실증. `record_env.ps1` SHA-256 `bfb8c670f703e9cbd5e6016193909f103a67cdb527b37f06a42745e1e68705c4`(현재 작업 트리 기준 비서 재계산 일치). `assemble_media.ps1`은 서브 PC에 보내지 않음.
- 증거(`/workspace/evidence/ki027/`, 비서 재계산 일치): `APLUS_64_65_HARN02_699d974.txt` `7cf891bda6d6894dcb048522eba834de71f377f3725d1a565714a7142aae6d48`, `HARN02_mutations20_699d974.txt` `8da05d666deb17c8bdd254847b39d02e69a5cd59bdf7ea16c0b90813aa086078`, `HARN02_fixture_699d974_summary.txt` `ad7c66a6ff8c5555ac4d6766abebc29b72f2cc290c16498b926d1108b9d5220c`, `U27_mutations_f20f9f6.txt` `b3b120f93f3357bc668a058a9d10192b486839970b22e68742543779ed120742`.
- 조건: Windows / PS 5.1 / NTFS / 서브 PC NOT TESTED. media와 Release 기대값은 당시 UNVERIFIED.

### 5. KI027-HARN-03 CLOSED (PASS) · 2026-11-26 07:55 KST (08:12 총괄 기록 요청 원문 기준, 앞선 HARN-03 FYI는 이 기록으로 대체)
- 하네스 `cbfa9b8be1f09e53e005ba9ce17890f343c31774`(작업 트리 tracked 67개).
- Q3 media(비서 재계산 일치): AV1 `KI027_av1_3840x2160_60_8bit_grad.mkv` 252482157 B, SHA-256 `5a1eeb7732c75e6d673dbabfc5547805ef9a8489174cf805ee2ebb31a5f1a2f8` / control `KI027_ctl_1920x1080_60_8bit.mkv` 100860692 B, SHA-256 `5aedcdcc80324929cc97f7ac0a1414a582259eeb6b5c8669b9a7d630140b37c5`. 검수 독립 재빌드 바이트 일치(검수에 따름).
- 검수 증거(비서 재계산 일치): `HARN03_review_cbfa9b8.txt` `20703f54b40b6de0314c0653a0a96c95dcd1b30753fb537a3b09e5371ba7e8d8`, `HARN03_review_cbfa9b8_AV1_addendum.txt` `99dbb9ce892c91fb7759d9895c66b6917c6112145d51974b3adbc435f16bea71`.
- Low L1~L4 후속.

### 6. KI-027 재측정 계획 v0.2-r3 검수 PASS(문서 기준) · 총괄 문서 Gate 승인 · 2026-11-26 08:12 KST
총괄 기록 요청 원문:
> 1. 2026-11-26 08:12 KST KI-027 재측정 계획 v0.2-r3 검수 PASS(문서 기준), 총괄 문서 Gate 승인. 커밋 d03c7e535805da59e8ad0a07b6c044518374b8cf (브랜치 docs/ki027-remeasure-plan-v0.1, /workspace/wt-ki027-plan), 파일 docs/engineering/KI-027-REMEASURE-PLAN-v0.2-r3.md 1128줄, SHA-256 6d2d7739c558d1fc296a494135c4857a1541dc9f9b75c87689189c1e80c7bfa7. 검수 증거 PLAN_v0.2-r3_review_d03c7e5.txt b8210f8a1316e92abcad514716c9e508c86f7bbe883c3b1a438c78a87e51637e. 중간판: v0.2-r2 00ea485 (8fa71792…55cd4, 검수 CONDITIONAL, 증거 887113df…d60a2).
> 2. HARN-03 CLOSED(PASS): 하네스 cbfa9b8be1f09e53e005ba9ce17890f343c31774, media AV1 5a1eeb7732c75e6d673dbabfc5547805ef9a8489174cf805ee2ebb31a5f1a2f8 (252482157 B) / control 5aedcdcc80324929cc97f7ac0a1414a582259eeb6b5c8669b9a7d630140b37c5 (100860692 B), 검수 독립 재빌드 바이트 일치. 증거 HARN03_review_cbfa9b8.txt 20703f54…e8d8, AV1 addendum 99dbb9ce…bea71.
> 3. 총괄 결정: Q3 이탈 ACCEPT(mbr-overshoot-pct=0, lp=1), U-31 안 A(assemble_media 미전송, A+ 64/65 유지, 클립 완성본 직접 복사→크기·해시 사전확인→pre1; 통짜 전송 불가 시 중단·재판정).
> 4. 상태: 측정 BLOCKED(서브PC 미연결, PS7 알림 사용자 확인 대기, 서브PC 점유 확인·총괄 배포 지시 없음). NOT TESTED: Windows, PS 5.1, 252MB 통짜 전송, 서브PC, d3d11va AV1(U-09). push 없음.

비서 확인: `d03c7e5` 전체 해시 일치, 파일 1128줄·SHA-256 일치, 검수 증거 SHA-256 일치. 중간판 v0.2-r2 전체 값(비서 재계산): 커밋 `00ea485`, `docs/engineering/KI-027-REMEASURE-PLAN-v0.2-r2.md` 1067줄, SHA-256 `8fa71792f6b1810b76f0898256c1a4b2cf26bbba72523d359730c486f2755cd4`, 검수 증거 `PLAN_v0.2-r2_review_00ea485.txt` `887113dfccf6ff81e37bf5053c21ce8e32c03df765834fbc27e911e23a5d60a2`.
- KI-027 상태: OPEN. 계획서 문서 Gate 통과는 측정 완료나 KI 해결이 아님. 측정 BLOCKED, Windows NOT TESTED.

## KI-027 단계 0 SoT 기대값 기록 · 측정 BLOCK 1 해소 (총괄 지시 2026-11-27 01:1x KST, 비서 기록 2026-11-27 01:1x KST)

근거: 계획 v0.2-r3 `d03c7e535805da59e8ad0a07b6c044518374b8cf` §5.3, §6.2 단계 0·1, 부록 C. 서브컴 운영자는 아래 세 값을 파일이 아니라 이 SoT에서 옮겨 적는다. 아래 값은 모두 비서가 box에서 직접 다시 계산해 총괄 지시값과 일치함을 확인했다(VERIFIED, box 기준).

| 항목 | 값 | 상태 | 비서 재계산 근거 |
|---|---|---|---|
| 기대 목록 `KI027-EXPECTED-SHA-64.txt` SHA-256 | `7249404b51298f3b1d4ba46a678b36a2507dbf303a4b3a97a01a9010a9de7d26` | VERIFIED (box) | `sha256sum /workspace/ki027-v02r2-work/KI027-EXPECTED-SHA-64.txt` (6396 B, CR 0개) |
| 기대 줄 수 | **64** (R 없음, 안 A+ 64/65 중 R 없음) | VERIFIED (box) | `wc -l` = 64. 목록 안에 AV1·대조 클립 SHA-256 2개 포함 확인 |
| `ki027_sha_check.ps1` @ `cbfa9b8be1f09e53e005ba9ce17890f343c31774` SHA-256 | `4cf91a87da79c548df5ef54c4908ffae7fa0cb319501e4adfcd443f4f1471d71` | VERIFIED (box) | `git show cbfa9b8:ki027_sha_check.ps1 | sha256sum`, 작업 트리 파일 `sha256sum` 모두 일치 |

R(Release)을 배포하는 경우의 65줄 목록 SHA-256은 받지 않았다(UNRECEIVED). 이번 기록은 64줄(R 없음)에만 적용한다.

### 이전 UNVERIFIED 목록 SHA 2개 갱신 (append-only, 앞선 UNVERIFIED 표기는 이 기록으로 SUPERSEDED)

계산 방식(총괄에 따름): 목록 파일 자체의 `sha256sum`.

| 목록 파일 | SHA-256 | 상태 |
|---|---|---|
| `/workspace/HARN01_r2_changed_sha256.txt` (HARN-01) | `45bdeb925934e756d888eeb4af16e78ed7b818be4f5deb08640ba811eff00550` | VERIFIED (box, 비서 재계산 일치) |
| `/workspace/HARN02_changed_sha256.txt` (HARN-02) | `613a829580b3c02a75d8d81e8291bd5c54a2cfbdfb67742e4a7cdbef8cd41651` | VERIFIED (box, 비서 재계산 일치) |
| 참고 `/workspace/HARN03_changed_sha256.txt` (HARN-03) | `f9dcd0669b73b042c9985eb800dc053934125b5a581d1fed8cac5a5ad4fec957` | VERIFIED (box, 비서 재계산) |

### 상태와 다음 단계

- 측정 BLOCK 1(SoT 기대값 미기록)은 해소되었다(총괄에 따름). 나머지 BLOCK 조건(서브컴 연결, 점유 확인, 배포 지시)은 이 기록으로 해소되지 않는다.
- 서브컴 쪽 대조, Windows PowerShell 5.1 실행, 252 MB 통짜 전송은 NOT TESTED.
- §6.2 4단계 중간 확인(P1 종료 뒤)은 총괄 지시에 따라 비서와 수석이 함께 맡는다. 성능이 P0+P1 결과를 올리면 판정 근거를 확인하고, 통과하면 MidCheckRef 문자열 `비서+수석 <KST 시각> <commit>`을 기록한 뒤 성능에 전달한다.

## KI-027 계획 v0.2-r5 문서 Gate PASS · U-31 안 A' 변경 (총괄 판정 2026-11-27 01:30 KST, 비서 기록 2026-11-27 01:3x KST)

### 1. 계획 v0.2-r5 문서 Gate PASS (총괄, 01:30 KST)

| 항목 | 값 | 상태 |
|---|---|---|
| commit | `f1d06f6e2a0da133d5784e32b301e8e572c26695` (parent `8ae20d3d62f8f337f263891e1bb412603853ba29` ← `d03c7e535805da59e8ad0a07b6c044518374b8cf`), 브랜치 `docs/ki027-remeasure-plan-v0.1` (로컬) | VERIFIED (비서 `git rev-parse`) |
| 문서 `docs/engineering/KI-027-REMEASURE-PLAN-v0.2-r5.md` SHA-256 | `a4d23518da730ef4797cbb077453d60bcf926dce83b23377e0d104de87c89d85` (1141줄) | VERIFIED (비서 `git show f1d06f6:… \| sha256sum`) |
| 같은 commit의 `…v0.2-r5.diff-vs-r3.txt` / `…diff-vs-r4.txt` | `00b4ef592093cca23bc2f1cafb3a3e816f5fa8db78e0a7015bcc0c1332950b89` (173줄) / `d39b40c386d0f5953007cd92581098f34753f6592909e3594288ed823f0e6033` (177줄) | VERIFIED (비서 재계산, 참고) |
| 검수 증거 `/workspace/evidence/ki027/PLAN_v0.2-r5_review_f1d06f6.txt` | `2e60bb7c645e4f3328f7423321b87666af41ba82033ee53719044516491e668f`, 원문 "VERDICT: PASS (docs). NOT TESTED: Windows copy /b, staging transfer/delete, Move-Item, 100 MiB limit (spec only), sub-PC" | VERIFIED (비서 재계산) |
| 하네스 | `cbfa9b8be1f09e53e005ba9ce17890f343c31774`, 작업 트리 clean | VERIFIED (비서 `git rev-parse`, `git status` 0줄) |

### 2. v0.2-r4 CONDITIONAL → v0.2-r5로 SUPERSEDED

- v0.2-r4 commit `8ae20d3d62f8f337f263891e1bb412603853ba29`, 문서 `KI-027-REMEASURE-PLAN-v0.2-r4.md` SHA-256 `415b5df32c2344c5f2c68ceef7dad782a5046ff7926961633e30b1887a50314b` (비서 재계산)는 검수 CONDITIONAL이었고(총괄에 따름), v0.2-r5로 대체되었다(SUPERSEDED, 삭제하지 않음).
- 참고 증거(비서 재계산): `PLAN_v0.2-r4_review_8ae20d3.txt` `ee23469342718fd5570e8d9f51f388075c514b87cfa8b5053f67d7ac469d90b1`.
- 앞선 v0.2-r3 문서 Gate 승인(2026-11-26 08:12 KST)의 U-31 안 A 부분은 아래 3절로 SUPERSEDED.

### 3. U-31 판정 변경: 안 A → 안 A' (조각 전송·스테이징 조립)

- 변경 내용(총괄 판정): AV1 클립은 통째로 보내지 않고 box에서 만든 50,000,000 B 조각 6개와 조각 SHA 목록을 Root 밖 스테이징 `C:\Users\<사용자>\dmp-test\KI-027-staging\`에 보내 조각 SHA를 대조한 뒤, 스테이징 안에서 `copy /b`로 조립하고 252482157 B와 전체 SHA-256 확인 뒤에만 `<Root>\media\`로 옮긴다. 대조 클립은 안 A대로 통째 복사한다. 하네스와 A+ 64줄 목록은 바뀌지 않는다.
- 근거: box→서브컴 파일 전송 도구 명세상 파일당 100 MiB(104857600 B) 한도, AV1 클립 252482157 B. 한도는 명세 값이며 **실측 NOT TESTED**.

### 4. AV1 조각 목록 SHA-256 (VERIFIED)

| 항목 | 값 | 비서 재계산 |
|---|---|---|
| `KI027_av1_chunks_sha256.txt` (1476 B, LF, CR 0개) | `c488f98984890b5f0065374dc4174c93aeb87a9aa518dce181af9fefdf1e3e37` | 일치 (VERIFIED, box) |
| 조각 6개 `….mkv.part00`~`part05` (50000000 B × 5 + 2482157 B) | 목록의 조각별 SHA-256 | `sha256sum -c` 6개 모두 OK |
| 조각 `cat` 연결 결과 | `5a1eeb7732c75e6d673dbabfc5547805ef9a8489174cf805ee2ebb31a5f1a2f8` | 원본 AV1 클립 SHA와 일치 |

위치: box `/workspace/evidence/ki027/media/chunks/`.

### 5. NOT TESTED

Windows `copy /b` 조립, 스테이징 전송·삭제, `Move-Item`, 100 MiB 한도 실측, 서브컴, Windows PowerShell 5.1.

## KI-027 계획 v0.2-r6 문서 Gate PASS · U-31 안 A' → A'' 변경 (총괄 판정 2026-11-27 01:49 KST, 비서 기록 2026-11-27 01:5x KST)

### 1. 계획 v0.2-r6 문서 Gate PASS (총괄, 01:49 KST)

| 항목 | 값 | 상태 |
|---|---|---|
| commit | `99b20900395fbb38f9d28efe48868353f52c5c0d` (parent `f1d06f6e2a0da133d5784e32b301e8e572c26695`), 브랜치 `docs/ki027-remeasure-plan-v0.1` (로컬) | VERIFIED (비서 `git rev-parse`) |
| 문서 `docs/engineering/KI-027-REMEASURE-PLAN-v0.2-r6.md` SHA-256 | `ccfd95d5b119390796a4b35025e4a0137d528659f883843decf5443ad1419170` (1149줄) | VERIFIED (비서 `git show 99b2090:… \| sha256sum`) |
| 같은 commit의 `…v0.2-r6.diff-vs-r3.txt` / `…diff-vs-r5.txt` | `8c6b83005314eb6b5a7ffa62c396b1b373e659c9aff9e40099f025a12eceef7b` (181줄) / `2587dfeff755d02a5fd73702c3aa97b4694ef3e7624a3f821fb7106ee11fd17b` (167줄) | VERIFIED (비서 재계산, 참고) |
| 검수 증거 `/workspace/evidence/ki027/PLAN_v0.2-r6_review_99b2090.txt` | `04eb146d6bb00554325cc4ba13f8b13972b996f7155e99b7c5e63470b5c9cc6a`, 원문 "VERDICT: PASS (docs only; execution NOT TESTED)" | VERIFIED (비서 재계산) |
| 하네스 | `cbfa9b8be1f09e53e005ba9ce17890f343c31774`, 작업 트리 clean | VERIFIED (비서 `git rev-parse`, `git status` 0줄) |

### 2. v0.2-r5 SUPERSEDED

v0.2-r5(`f1d06f6e2a0da133d5784e32b301e8e572c26695`, 문서 SHA-256 `a4d23518da730ef4797cbb077453d60bcf926dce83b23377e0d104de87c89d85`)는 v0.2-r6으로 대체되었다(SUPERSEDED, 삭제하지 않음). 앞선 기록(commit `abd640667856be5fd9f202f817c04810c9dcff17`)의 U-31 안 A'와 50,000,000 B 조각 6개 전송 방식도 이 기록으로 SUPERSEDED.

### 3. U-31 판정 변경: 안 A' → 안 A''

- 근거(총괄에 따름): 2026-11-27 01:35, 01:37, 01:39 KST에 96 MiB 통째 전송이 3회 실패했다. 오류 원문 'computer temporarily unreachable'. **원인 UNVERIFIED.**
- 안 A'': AV1 클립과 대조 클립을 모두 20 MB 단위 조각으로 나눠 보내고 조립한다(조각 목록은 아래 4절).

### 4. 20 MB 조각 목록 SHA-256 (VERIFIED)

| 목록 파일 (box) | SHA-256 | 비서 재계산 |
|---|---|---|
| `/workspace/evidence/ki027/media/chunks20/av1/KI027_av1_chunks20_sha256.txt` | `55f140a8082d4ff931489597c42df9bc8f2df60150bd28675f0ac570b78bbe23` | 일치. CR 0개. 조각 13개 `sha256sum -c` 모두 OK, 순서대로 연결한 SHA-256 = `5a1eeb7732c75e6d673dbabfc5547805ef9a8489174cf805ee2ebb31a5f1a2f8` (AV1 원본과 일치) |
| `/workspace/evidence/ki027/media/chunks20/ctl/KI027_ctl_chunks20_sha256.txt` | `cddf5b1697fe445d0fbeb875137e3b2fd6349687cbc036eee40f83026d1063ab` | 일치. CR 0개. 조각 6개 `sha256sum -c` 모두 OK, 순서대로 연결한 SHA-256 = `5aedcdcc80324929cc97f7ac0a1414a582259eeb6b5c8669b9a7d630140b37c5` (대조 클립 원본과 일치) |

### 5. deploy 증거 (성능 보고값)

| 파일 (box 사본) | SHA-256 | 상태 |
|---|---|---|
| `/workspace/evidence/ki027/run-20261127-0131/KI027-DEPLOY-20261127-013314-932.txt` | `c6741c9cb3ce71b2b9a3fb67a26cb68a66fe97dff1549f3ae913cc49af4294dc` | 파일 SHA는 VERIFIED (비서 재계산, 성능 보고값 `c6741c9c…94dc`와 일치) |

- 파일 36행 원문: `B : FILES_MATCH=32/32 BAD=0`. 이 대조는 서브컴 쪽에서 실행된 결과이며(성능에 따름), 비서는 box 사본의 내용과 SHA만 확인했다. 서브컴에서 실제 32개 파일을 다시 대조하지는 않았다.

### 6. NOT TESTED

20 MB 조각 전송, Windows `copy /b` 조립, `Move-Item`, 스테이징 삭제, pre1, Windows PowerShell 5.1.

## KI-027 P0 공식 재집계 · B1-r2 Gate PASS · P1 보류 (총괄 지시·성능 보고 2026-11-27 02:3x KST, 비서 기록 2026-11-27 02:3x KST)

아래 SHA는 별도 표기가 없으면 비서가 box에서 직접 다시 계산해 보고값과 일치함을 확인했다(VERIFIED, box).

### 1. 수석 RCA

- `/workspace/evidence/ki027/KI027-P0-AGG-RCA-ARCH.md` SHA-256 `b2bbb5163fa1bf3dbf4c93ae07eeb1a17b67991ce49e885a587931ed6cf1777b` (VERIFIED).
- 결론(수석에 따름, 문서 원문 요지): `first_frame ok` 중복 줄은 로깅 산물(엔진 직접 기록 1회 + UI `SynchronizationContext.Post` 경유 `LoggingObserver` 기록 1회)이다. 렌더러 재초기화는 없었다(4개 run 모두 `after_init` 1회, `start_file` 1회, `end_file` 0회, `render_path phase=first_frame` 1회). 단 `mpv_event`·`cscale_decision`·`gpu_device` 중복의 mpv 내부 출처는 UNVERIFIED(문서 원문).

### 2. KI027-B1-r2 harness Gate PASS (총괄, 02:30 KST)

| 항목 | 값 | 상태 |
|---|---|---|
| harness commit | `be9974ad0e6421654682983574bdec3786ad15a7` (`/workspace/perf-harness-ki034` HEAD, 작업 트리 clean) | VERIFIED |
| `ki027_aggregate.py` @ `be9974a` | `55471ff95c069ca7cf52f6d5ced3c95657a3f101f259cffe430385100ea1f5fe` | VERIFIED (`git show`) |
| 검수 증거 `B1R2_review_be9974a.txt` | `2e62ab75d3b1681dbbcacd6fa19117558e33d3b94e3eef736a156c25a054c2ab`, 원문 "VERDICT: PASS (box/python only; official P0 re-aggregation NOT RUN; sub-PC untouched)", fixture 176/176 PASS | VERIFIED |

- 서브컴 64줄 목록은 변경 없음(총괄에 따름). 비서 확인: `KI027-EXPECTED-SHA-64.txt` SHA-256은 여전히 `7249404b51298f3b1d4ba46a678b36a2507dbf303a4b3a97a01a9010a9de7d26`.

### 3. P0 공식 재집계 결과 (집계기 `be9974a`, 인자 `--display-adapter Intel --power AC`, 출력값 그대로)

| 항목 | 값 |
|---|---|
| K0 run1 / run2 / run3 | 모두 VALID (INTERLEAVED), R_vo `0.0351` / `0.0701` / `0.0` |
| M(K0) | **0.0351** (N=3, min 0.0, max 0.0701), INVALID_ENV 아님 |
| KP run1 | INCONCLUSIVE `INCONCLUSIVE:G8_SUM_DT=18.197<24` (sum_dt 18.197, excluded RESET=1, RESUME_FIRST=1, TRANSITION=2, cscale bilinear) |
| K0 run1·run2 플래그 (누락 없이 기록) | `CROSSCHECK_MISMATCH(diag_summary=0.0491 R_vo=0.0351)`, `CROSSCHECK_MISMATCH(diag_summary=0.0493 R_vo=0.0701)` |
| K1~K8 | 실행 안 함, INCONCLUSIVE (N<2) |
| H1 / H2 / H3 | NOT_JUDGED (BLOCKED) |
| MATRIX_VERDICT | **BLOCKED** (`BLOCKED_REASONS=SHA_CHECK_UNRECEIVED(post)`). post SHA 체크를 실행하지 않아 예상된 상태(성능에 따름). KI034_MATRIX_VERDICT=PASS |

### 4. 증거 SHA-256

| 파일 (box) | SHA-256 | 상태 |
|---|---|---|
| `/workspace/evidence/ki027/KI027-P0-REAGG-be9974a.md` | `5b4f4e693e3be7754abe4bab6de3855c796eadd1410445c9b25ce9506f3798f2` | VERIFIED |
| `/workspace/evidence/ki027/reagg-be9974a/agg/KI027-RESULTS-20261127-023009-484.md` | `2c319d2d1b59f3a4318dfbb6e78366279272ff4f212d1ba1ca8a2ab4e4bc13ac` | VERIFIED |
| `/workspace/evidence/ki027/reagg-be9974a/agg/KI027-RESULTS-20261127-023009-484.json` | `8d5a1130fdd337fcb76bad3ec6e5d445db3b4596a5849d07c3a29656467e29a2` | VERIFIED |
| 입력 `/workspace/evidence/ki027/run-20261127-0150/results-afterP0.zip` | `3d20ab1812c7e720c6f23bca2569f4557956bcf90b234553356ea657d5c03fa4` | VERIFIED |
| 최초 P0 실행 증거 `/workspace/evidence/ki027/KI027-EVIDENCE-run-20261127-0150.zip` | `8095ad6bca44b35f5c33626ca69767095dda0d80e6bbad2b70b4c5e0a8530e77` | VERIFIED |

참고: 최초 집계(B1-r2 이전) 결과 `run-20261127-0150/agg-afterP0/KI027-RESULTS-20261127-020553-256.md` `b66f094b08d40f136be34477f8477534aa3b752c2afeed92e858d2813dcf3e67`, `.json` `6017a393a91c32b4faec4dd04816b159bd21cf63f5b8f7bcc06738d225851ad5`는 이 재집계로 SUPERSEDED(삭제하지 않음).

### 5. 서브컴 배치

렌더 GPU는 NVIDIA GeForce RTX 3050 Laptop GPU(4개 run 모두 `gpu_device`, 증거로 확인), 디스플레이 어댑터는 Intel UHD Graphics 770(K-ENV, 재집계 문서 원문). XADAPTER(렌더와 디스플레이 어댑터가 다름)가 기본 상태이고, H2는 NOT_TESTED(총괄에 따름).

### 6. 상태와 후속

- P1은 사용량 보호를 위해 보류(STOPPED). 재개는 총괄 선언 뒤에만.
- 후속 U-36: README L121–123 갱신. 목록 SHA가 바뀌므로 매트릭스 종료 뒤 진행.
- 후속 U-37: 검수 Low L1–L3.
- NOT TESTED: P1–P3, post SHA 체크, H1–H3, Windows(P1 이후), Windows PowerShell 5.1 fixture.

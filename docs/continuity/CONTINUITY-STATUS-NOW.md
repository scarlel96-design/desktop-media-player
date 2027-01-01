# CONTINUITY-STATUS-NOW

> 이관 기록: 2026-11-10 STEP 1(SoT 정합)에서 비서 봇이 컴퓨터 로컬 문서 폴더(git 저장소 아님)에서 옮겼다. 원문은 그대로 두고 사용자 경로만 `C:\Users\<사용자>`로 가렸다. 지난 상태 표기는 아래 원문에 남아 있으며, 현재 상태는 이 파일 맨 위 섹션이 기준이다.

## 현재 상태 (2026-12-02 22:0x KST 기준, 이 섹션이 기준)
- 상태: HOLD. USAGE-HALT-20261127-0923 해제되지 않음. RESUME 선언 없음(총괄).
- 사용량: 2026-12-02 21:57 KST 잔여 100%, 주간 초기화(사용량 감시 봇에 따름, 총괄이 그 보고를 기준으로 접수). 비서 직접 확인 안 함(UNVERIFIED).
- 프리플라이트: BLOCK(총괄). 서브컴퓨터 미연결. 로컬 하네스 `be9974a`·계획 `99b2090`·`/workspace/evidence/ki027` 유실. 비서는 하네스 사본을 가지고 있지 않음.
- docs 원격 `docs/sec-builds-20261110` = `bd1c897`. main = `003430a`. 비서 로컬 `/workspace/scribe-builds`는 2026-12-02에 원격 `bd1c897`만 다시 checkout. 아래 11-10 섹션의 RESUMED 표기는 이 상태로 SUPERSEDED.
- KI-027: P0 재집계 완료(`bd1c897` 기록), P1·P2·P3·SEEKPOL·서브컴 측정 시작 안 함. Windows NOT TESTED.
- 상세: DECISION_LOG의 2026-11-27 09:23 / 2026-12-02 21:57 / 2026-12-02 22:0x 항목.

## 현재 상태 (2026-11-10 10:18 KST 기준, 이 섹션이 기준)
- 상태: RESUMED. USAGE-HALT-20261105-1743 RESOLVED (총괄 10:18 KST 선언, 사용자 승인 t580u).
- Canonical: `4ee4b6c` (BLD-20261105-PHASEA-GPUPOLICY03-002, GPUPOLICY-03 Soft Closed). Windows NOT TESTED.
- 사용량: 2026-11-10 08:53 KST 잔여 98.7% GREEN (per 사용량 감시). 초기화 예정 전 조기 회복, 원인 미확인(UNVERIFIED). 다음 측정 11-11 09:00 KST 전후, 11-11 22:00 KST.
- 재개 순서 (Premium Player Pivot v1.0 STEP): STEP 1 SoT 정합(비서) → FFmpeg CVE-2026-125239 영향 확인(수석) → CI-FOUNDATION-01 → KI-027 Windows 증거 → SEEKPOL·KI-031 → Windows Batch → 통합 PR.
- Open KI: KI-027 High, KI-031 Medium(원인 CONFIRMED), 둘 다 Windows NOT TESTED.
- Open KI 추가: KI-032 High · Open · Windows NOT TESTED (FFmpeg CVE-2026-125239, 완화 SEC-HEVC-01 진행, 근본 수정은 상류 대기).
- 정정(2026-11-10 10:37 KST, 총괄 지시, 검수 Low ①): 바로 위 줄의 "완화 SEC-HEVC-01 진행"은 SUPERSEDED. 완화: SEC-YTDL-01(보조) 진행, SEC-HEVC-01(직접 완화) High-risk 후보 보류. KI-032는 Open 유지. Canonical `4ee4b6c` 유지.
- BLOCKED: 서브 컴퓨터 미연결, Windows 단계 연결 전까지 BLOCKED.
- 아래 원문의 지난 HALT·재개 순서 표기는 SUPERSEDED.

## 로컬 원본 (이관 원문)

Updated: 2026-10-22 22:28 KST

- Usage 10/22 01:53 72% GREEN — BURN WARNING ~17pp/h (79→72 in ~24m, >10pp/h); ~3.5h to 10% SAFE STOP at this rate; NEXT 02:20; Reset Oct 28; On-Demand Disabled
- Soft concurrency 1. Small Atomic only. Duplicate/re-run forbidden.
- 2026-11-05 16:1x KST: Canonical 4ee4b6c (BLD-20261105-PHASEA-GPUPOLICY03-002, GPUPOLICY-03 Soft Closed). 27ac407 SUPERSEDED. 다음: 서브 컴퓨터 hp[0]=10de Soft 확인 → 성능 render_path → SEEKPOL(YELLOW로 보류). Windows NOT TESTED.
- 2026-11-05 17:39 KST: 사용량 잔여 12.7% ORANGE, SAFE STOP 조건 도달(총괄 판단 대기). Checkpoint: Canonical 4ee4b6c, hp[0]=10de BLOCKED(서브컴 연결 끊김), render_path 대기, SEEKPOL 보류. Windows NOT TESTED.
- 2026-11-05 17:4x KST: USAGE-HALT-20261105-1743 SAFE STOP. 재개 순서: hp[0]=10de → render_path → CLEANUP-01 확인 → SEEKPOL. 복구 감시: 11/11 22:00 KST 측정.
Rule: 모든 봇 보고·Handoff는 한국어로만 작성 (코드·식별자·로그 원문 예외) — 총괄 2026-10-30 재명시.
- SUPERSEDED: 7b74875, 63e0ad0, 5f30e4f, d31126a, ce0a1b4, 030f080, dd97b81, 7ff82c8, 619f0d2, 295bc9e, 6202427, 9474f30
Status: NEW LOCK HALT until Oct 28 reset (USAGE-HALT-20261022-2207 ACTIVE); PR #1 MERGED 22:24; S134 4e200e8 on docs/catch-classify-20261022 (merge undecided); S135 not LOCKed
- Windows: S98–S110 NOT TESTED
[03:45 USER: 정기 Windows 테스트 종료, 고위험만 요청 — USER-DIRECTIVE-20261003-0345.md] - USER DIRECTIVE (02:19): Diagnostic PASS ≠ UI PASS ≠ Visual PASS; UI/UX IMPLEMENTATION + VISUAL QUALITY는 독립 Gate; 현 외형을 baseline으로 고착 금지 (UI-VISUAL-QUALITY-GATE-DIRECTIVE-20261003-0219.md). 2차 로그(02:24, sha d5f2eeed…92e7, S69-WINDOWS-DIAGNOSTIC-LOG-2ND-20261003-0224.md): S68 end_file reason=stop 2경우 확인(Stop, 재생 중 다른 파일 열기), EOF/error 미측정; seek_latency 553/121ms는 시작 seek, 사용자 Seek 지연 미측정; 사용자 보고 진행 바 클릭 무시(Known Issue 후보, 미등록), 재생/일시정지 버튼 혼동(UI/UX Gate). frame-drop 18~26/s 재현(KI 아님).
- STANDING PRODUCT REQUIREMENT: Benchmark Policy (user-confirmed 2026-10-02 03:16 KST) recorded in STANDING-PRODUCT-REQUIREMENT-BENCHMARK-POLICY-20261002.md. Does not change Soft Atomic flow.
- BENCHMARK REFERENCES: 5 locked refs recorded in BENCHMARK-REFERENCE-LEDGER-20261002.md (no binaries in repo).
- STANDING (2026-10-03 04:10): CAVEMAN 정책 변경 — OFF 기본(공식 기록 전반) · LITE(봇 간 전달·상태·짧은 지시·비서 relay) · FULL 기본 적용 중단(재검증 Pilot·저위험만). matched comparison 장부 0쌍 INCONCLUSIVE. → CAVEMAN-POLICY-CHANGE-20261003-0410.md · CAVEMAN-MATCHED-COMPARISON-LEDGER.md · CAVEMAN-MODE-HISTORY-LEDGER.md. 09-24 Soft 오염 복원 기록: RECORD-CONTAMINATION-SOFT-TOKEN-20260924.md (원인 UNKNOWN).
- 00:48 S117 READY BLD-20261021-PHASEA-S117-001; 수석 final approval + 통합 spot Soft PASS recorded; awaiting 총괄 Soft Closed. Canonical still 024f9ea.

- 2026-11-06 08:54 KST: 사용량 감시 봇 보고에 따르면 잔여 8.3%(사용 91.7%)로 RED에 진입했다. 이전 잔여 12.7% 대비 4.4%p 하락했다. USAGE-HALT-20261105-1743에 따른 SAFE STOP을 유지하며 복구 후보가 아니다. 다음 측정 예정은 2026-11-07 09:00 KST 전후, 초기화 예정은 2026-11-11 21:49 KST이다. 프로젝트 재개 선언 없음.

- 2026-11-07 08:52 KST: 사용량 감시 봇 보고에 따르면 잔여 2.6%(사용 97.4%)이며 분류는 RED이다. 2026-11-06 08:54의 잔여 8.3% 대비 5.7%p 하락했다. USAGE-HALT-20261105-1743에 따른 SAFE STOP을 유지하며 복구 후보가 아니다. 다음 측정 예정은 2026-11-08 09:00 KST 전후, 초기화 예정은 2026-11-11 21:49 KST이다. 프로젝트 재개 선언 없음.

- 2026-11-10 08:53 KST: 사용량 감시 봇 보고에 따르면 잔여 98.7%(사용 1.3%)로 GREEN이며 복구 후보이다(재조회로 확인했다고 함). 예정된 초기화(2026-11-11 21:49 KST)보다 먼저 회복되었고, 원인은 조회 결과에 나오지 않아 UNVERIFIED이다. 2026-11-08 측정 기록은 없고(UNRECEIVED), 2026-11-09 일일 점검은 사용량 소진으로 실패했다. 재개 선언은 총괄만 하며, USAGE-HALT-20261105-1743은 총괄 선언 전까지 유지된다. 재개 시 순서(17:4x Checkpoint 기준): 서브 컴퓨터 `hp[0]=10de` 확인 → `render_path` 확인 → CLEANUP-01 zip 삭제 확인/종결 → SEEKPOL. Canonical `4ee4b6c`. 2026-11-06 Lumen 사용자 지침(Premium Player Pivot v1.0)은 사용량 회복 후 최우선 검토 대상이다(총괄 기록 기준). Windows NOT TESTED.
- 2026-11-10 08:5x KST: 총괄이 Resume Preflight 착수를 선언했다. 기준은 11-10 08:53 KST 잔여 98.7% GREEN으로, 초기화 예정일보다 일찍 회복되었으며 원인은 확인되지 않았다. 첫 단계는 Premium Player Pivot v1.0 State Refresh이며, 브랜치, 최신 커밋, Canonical `4ee4b6c` 대비 변경, 서브 컴퓨터 연결, 작업 트리를 확인한다. USAGE-HALT-20261105-1743은 유지된다. RESUME는 선언되지 않았고(Preflight 결과 후 총괄이 별도로 선언), 그 전까지 다른 봇은 작업을 시작하지 않는다.
- 2026-11-10 08:57 KST, 총괄 정정: 재개 후 작업 순서는 11-06 Premium Player Pivot v1.0의 STEP 순서를 따른다. 기존 Checkpoint 순서(`hp[0]=10de` → `render_path` → CLEANUP-01 → SEEKPOL)는 "대기, 재정렬 예정" 상태이며, 앞선 08:53·08:5x 항목의 재개 순서 서술도 이 정정으로 대체한다(SUPERSEDED). 같은 시각 총괄의 Preflight STEP 0 보고(읽기 전용): 작업 브랜치 tip은 `4ee4b6c`로 이후 커밋이 없고, main은 `003430ab`이며 작업 브랜치가 35커밋 앞서 있다. 열린 PR·Actions·main 보호 설정은 없다. KI-027(High)과 KI-031(Medium)은 Open이며 Windows NOT TESTED이다. CLEANUP-01 zip은 없음이 확인되었다. 후속 과제는 세 가지다. 서브 컴퓨터 미연결로 Windows 작업은 BLOCKED이다. README의 Canonical `e099c2e`와 KI-031 Low 표기, 다른 문서의 지난 USAGE-HALT 표기를 정리해야 한다. CONTINUITY-STATUS-NOW와 USAGE-HALT-20261105-1743 기록은 저장소에 없다. 비서 확인 결과 이 기록들은 컴퓨터 로컬 문서 폴더(git 저장소 아님)에만 있고 저장소에 반영되지 않았다. 재개는 선언되지 않았고 USAGE-HALT는 유지된다.
- 2026-11-10 08:57 KST, 총괄 배정: 로컬 기록(DECISION_LOG, USAGE 문서, CONTINUITY-STATUS-NOW)을 저장소 docs로 옮기는 작업과 README 정합화를 재개 선언 후 STEP 1(SoT 정합)의 첫 작업으로 비서에게 맡긴다. 그때까지 비서는 대기한다.

## 현재 상태 갱신 (2026-12-08 10:40 KST)

- USAGE-HALT-20261127-0923: RESUMED (총괄 선언). 2026-12-02 22:0x HOLD 항목은 SUPERSEDED.
- 저속 모드 유지. 잔여 20% 커밋 후 정지, 10% SAFE STOP.
- 4ae117a push: 검수 리뷰 대기, 사용자 승인 원문 비서 확인 대기(UNVERIFIED). 원격은 bd1c897.
- KI-027 P1: 하네스·계획 유실로 차단 가능성 있음(총괄 판단 대기).

## 2026-12-08 12:2x KST · 사용량 20% 통과 (비서, append-only)
- 잔여 15.8%(12:23, 사용량 감시 봇에 따름). 커밋 후 정지 기준 도달. 10%에서 SAFE STOP. 정지·재개 판단은 총괄.
- 진행 중(총괄에 따름): KI-027 P0(성능, eb530b7 기준), VD-01b r2 Draft PR 대기, C1 보관. 상세는 DECISION_LOG 같은 시각 항목.
- docs 원격 70bdd1c, 이 커밋은 로컬 전용(검수 대기). Windows NOT TESTED.

## 2026-12-08 12:4x KST · USAGE-HALT-20261208-1246 SAFE STOP (비서, append-only)
- 잔여 8.7%(12:46). 12:2x "20% 통과 계속" 상태는 SUPERSEDED.
- KI-027 P0 = CLOSED (CONDITIONAL, PROVISIONAL)(총괄에 따름). 재개 순서: P1 → P2/P3 → 서브PC dmp-test 정리.
- Watchdog·Issue 감시 일시정지, Recovery Watch 켬. 재개는 총괄만 선언. 상세는 DECISION_LOG 같은 시각 항목. Windows NOT TESTED.

### 2026-12-09 22:1x KST 메모 — 성능 증거 SHA256SUMS 3쌍(UNVERIFIED) 및 사용량 회복
- 총괄 보고(22:1x KST)에 따름: 현재 박스 SHA256SUMS.txt 해시는 비공개 `7820ede37fdf39c31c1ad2c4a9c6be8086e25e670f1d17523ab6f43fe3f79374`, 공개 `5533ede6dabc4b4c90de3e714d9326cc3269473cb96d7c457e579e0abddb0020`.
- 비서 직접 재계산(sha256sum) 결과 위 두 값과 일치:
  - `evidence/ki027/p0-run-20261208-eb530b7-ps51/SHA256SUMS.txt` = `7820ede37fdf39c31c1ad2c4a9c6be8086e25e670f1d17523ab6f43fe3f79374`
  - `evidence/ki027/p0-run-20261208-eb530b7-ps51-public/SHA256SUMS.txt` = `5533ede6dabc4b4c90de3e714d9326cc3269473cb96d7c457e579e0abddb0020`
  - 이는 "현재 파일 내용"의 해시 일치만 확인한 것이며, 어떤 시점의 값인지는 확인하지 않았다.
- 3쌍 모두 UNVERIFIED 유지: (1) `72bca680…76aa` / `4765b910…3f96` (DEC 요청, 총괄 추정: P0 직후), (2) `24ba8dfe…3a35` / `ea62d52b…89bd` (SAFE STOP 선언, 총괄 추정: post 검사 파일 추가 후), (3) `7820ede3…9374` / `5533ede6…0020` (현재, 총괄 추정: C1 스냅샷 추가 후). 버전별 변경 원인은 총괄 추정이며 미확인.
- 재개 후 조치: 성능 봇에게 버전별 추가 파일 대조를 받아 정정(앞 2쌍의 64자 전체 값 포함). 정정 전까지 어느 쌍도 확정값으로 쓰지 않는다.
- 사용량: 2026-12-09 22:14 KST 잔여 100%, 초기화 회복(사용량 감시 봇에 따름, 비서 직접 확인 안 함). USAGE-HALT-20261208-1246은 총괄의 재개 선언 전까지 유지.

### 2026-12-09 22:14 KST · RESUME 선언, USAGE-HALT-20261208-1246 해제 (총괄 결정, 비서 기록, append-only)
- 결정: 총괄이 2026-12-09 22:14 KST에 USAGE-HALT-20261208-1246 해제와 RESUME를 선언함(운영·연속성 관제실).
- 근거(총괄에 따름): 사용량 감시 봇의 22:14 KST 보고 "잔여 100%, 초기화 회복", 그리고 예정된 주간 초기화 시각 21:49 KST와 맞음. 비서는 대시보드를 직접 확인하지 않음(UNVERIFIED).
- 루틴 조치(총괄에 따름): Handoff Watchdog 재개, GitHub Issue 감시(Dot·지피티) 재개, Recovery Watch 일시정지. 루틴의 실제 상태 전환은 비서가 확인하지 않음(UNVERIFIED).
- 재개 순서(총괄 22:14 선언 기준, 앞의 P1 → P2/P3 → 서브PC 정리 → Dot·지피티 보고 검토 순서는 SUPERSEDED):
  1. Issue #5에 재개 공지를 올리고, 밀린 Dot·지피티 질문에 댓글 하나로 묶어 답함.
  2. KI-027 P0 증거 SHA256SUMS 버전을 성능과 대조하고, 비서가 기록을 정정함(현재 3쌍 모두 UNVERIFIED).
  3. 비서의 미검수 로컬 커밋은 검수 PASS 후 (B) 규칙으로 push. 총괄은 af0e3d8·b05e1ca를 지정했으나, 실제 미검수 범위는 aa38f18..HEAD(af0e3d8, b05e1ca, 6c09153 및 이 기록 커밋)임.
  4. KI-027 P1 진행. P2/P3, 서브PC 정리, Dot·지피티 보고 검토는 미지정(UNVERIFIED: 순서 미선언).
- 사용량 감시 보고 기준(총괄 지시): 잔여 50%, 30%, 10% 구간 진입 시에만 보고. SAFE STOP 임계는 잔여 10%(앞 결정 유지).
- 정정 메모: 12-08 12:4x 기록의 "SHA256SUMS 11개 중 일치 없음"은 당시 값 2쌍에 대한 것임. 현재 값 7820ede3…9374 / 5533ede6…0020은 박스 파일과 일치함(6c09153 메모 참조).

### 2026-12-09 22:19 KST · docs push r7 및 성능 증거 SHA 쌍 부분 확정 (비서, append-only)
- push: docs/sec-builds-20261110 aa38f18 → df583673fbd0370d67819002220de8114aa18981, 1회, explicit refspec, force·tag 없음. 22:19:09 KST ls-remote로 원격 df58367 확인. 근거: 검수 r7 PASS `/workspace/evidence/docs-push/DOCS_PUSH_RANGE_r7_review_df58367.txt` (SHA-256 `87e166fe51e05bb2a9cd5636a7e70b2197ee29cc4282df63e42fe6c2d0676379`, 비서 재계산 일치), diff SHA `c5157e4aa381d892075da94fdd26567d414b4dc025344e7e68fe4d7588c01b7e`. 사용자 상시 승인 (B) 적용.
- 성능 증거 SHA256SUMS 쌍(검수 r7 참고 사항과 비서 확인):
  - 쌍 1 비공개 `72bca6808f093c6c8bc7eaf3c8280e64887cf7bd93c77c9e69e612265ac776aa` / 공개 `4765b910f1683085e14181df936eaa63a6fac464fd1dc921a8054653a4a23f96`: 검수 첫 검토 근거 `KI027_P0_eb530b7_review.txt` (`4b7bd3d00bc834f92885441cf6c3e774596f8e4b97829723b979b80d830cdb98`)에 64자 전체와 156/156이 적혀 있음을 비서가 확인. 검수가 P0 직후 시점에 확인한 값으로 기록(VERIFIED by 검수 근거 파일). 해당 시점의 파일 자체는 박스에 없어 비서 재계산 불가.
  - 쌍 3 비공개 `7820ede37fdf39c31c1ad2c4a9c6be8086e25e670f1d17523ab6f43fe3f79374` / 공개 `5533ede6dabc4b4c90de3e714d9326cc3269473cb96d7c457e579e0abddb0020`: 현재 박스 파일과 비서 재계산 일치. 검수 post 근거 `KI027_P0_post_C1_review_eb530b7.txt` (`43ff39d268d81a69629a2d322053654c32d5afa1fdb656107d972f036b87f1cf`)에는 8자 접두어만 적혀 있음. 검수는 269/269라고 했으나 비서가 근거 파일에서 본 숫자는 64/64이며, 269/269 표기는 확인하지 못함(UNVERIFIED).
  - 쌍 2 `24ba8dfe…3a35` / `ea62d52b…89bd`: 검수가 본 적 없고 64자 전체도 UNRECEIVED. 계속 UNVERIFIED.
- 버전별 추가 파일 대조는 재개 순서 2단계로 성능 봇 확인 대기.

- 정정(22:2x KST, 비서): 바로 위 "269/269 표기는 확인하지 못함(UNVERIFIED)"은 비서의 검색 누락임. 근거 파일 2행에 "both 269 listed = 269 files, sha256sum -c 0 bad. New entries = post/ (112) + KI-CANDIDATES.md"가 있음을 확인함. 쌍 3도 검수 post 근거 파일로 확인된 값(VERIFIED by 검수 근거 파일)으로 정정하며, 위 UNVERIFIED 문구는 SUPERSEDED.

### 2026-12-10 12:39 KST · 사용량 50% 구간 통과 (사용량 감시 봇에 따름, append-only)
- 잔여 48.1%, 50% 구간 첫 통과 보고. 비서 직접 확인 안 함(UNVERIFIED). 다음 보고 구간 30%, SAFE STOP 임계 10%. 총괄 조치는 UNRECEIVED.
- 총괄 조치(12:4x KST, 총괄에 따름): 중단 단계 아님, 병렬 수준 유지(빌드·검수 D11, 다음 검증 C1). 사용량 90% 소진(잔여 10%) 시 SAFE STOP, 그 전에 Dot 3~4일치 작업 지시를 Issue #5에 게시 예정(UNRECEIVED). 위 "총괄 조치 UNRECEIVED"는 SUPERSEDED.

### 2026-12-10 15:36 KST · USAGE-HALT-20261210-1536 선언 (총괄 결정, 비서 기록, append-only)
- 결정: 총괄이 15:36 KST에 USAGE-HALT-20261210-1536 선언(운영·연속성 관제실). 재개는 총괄만 선언.
- 사유(총괄에 따름): 15:34 KST 주간 사용량 86.8%(잔여 13.2%), 90% 임박. 초기화 예정 12-16 21:49 KST. 비서 직접 확인 안 함(UNVERIFIED). 기존 SAFE STOP 임계(잔여 10%) 도달 전 조기 중단이며, 총괄 판단으로 기록.
- 중단 전 조치(총괄에 따르면 완료, 비서 미확인 UNVERIFIED):
  - Dot 3~4일분 작업 지시를 Issue #5 댓글 7577559214에 게시.
  - 빌드(G8 재현 중), 검수(D13 검수 중), 통합·디버그(O-1)에 현재 단계 정지와 증거 저장 지시. 각 봇의 정지·증거 저장 결과는 UNRECEIVED.
- 재개 시 대기열(총괄 15:36 선언 기준):
  - 빌드: D13 판정, 재현 G8 → G10 → D14 → D15+
  - 검수: G11, SUMMARY, G3-R 게시 검토, G9-R v0.2
  - 통합·디버그: O-1 서브PC 조사
  - 사용자 확인(12-11 예정): user-check-d12
- 사용량 감시(사용량 감시 봇에 따름): Recovery Watch 전환, 하루 2회 측정, 12-16 21:49 KST 초기화 뒤 첫 회복만 보고. 이번 주기 30% 구간 통과 보고 누락(측정 간격 중 급소모 추정, 원인 UNVERIFIED). 12:39 48.1% → 15:34 13.2%.
- 비서 미검수 로컬 커밋: df58367(원격) 이후 69b4dab, 4bd562a, f3beb0b, b311e3f 및 이 기록 커밋. 재개 후 검수 PASS를 받은 뒤 (B) 규칙으로 push.

### 2026-12-16 22:0x KST · USAGE-HALT-20261210-1536 중 빌드 봇 정지 수신 및 사용량 회복 (총괄 지시로 다음 커밋에 포함, append-only)
- 빌드 봇 정지: UNRECEIVED → 수신 완료(총괄 전달, 총괄에 따름). G8 재현은 m5b DIAG 재검증 직전에 멈춤, 현재 실행 중인 작업 없음(총괄에 따름). Windows 테스트 안 함.
- 중간 결과 위치: /workspace/gpt-g8-repro
  - `G8_PARTIAL_RESULT.txt` SHA-256 `4995d696c95adf328662633501717de07c837083354790dbc487648891023827` — 비서 재계산 일치.
  - `SHA256SUMS.txt` SHA-256 `9705a4026a175821c131553e35ad5321fc9bf133e46b42494289f60e42764294` — 비서 재계산 일치.
  - `sha256sum -c SHA256SUMS.txt`: 113개 OK, 실패 0. 목록 2행에 G8_PARTIAL_RESULT.txt의 위 해시가 있음.
  - 파일 머리: "PARTIAL, stopped by USAGE HALT", 작성 2026-12-10 15:36:18 KST, "m5b DIAG restored-test run was in flight and was killed, so it is incomplete", Windows NOT TESTED.
- 검수, 통합·디버그 정지 결과: 이 시점 비서 기록상 UNRECEIVED(아래 재개 선언에서 갱신).
- 사용량: 2026-12-16 22:02 KST 잔여 100%, 초기화 회복(사용량 감시 봇에 따름, 비서 직접 확인 안 함 UNVERIFIED).

### 2026-12-17 00:5x KST · RESUME-20261216-2202 선언, USAGE-HALT-20261210-1536 해제 (총괄 결정, 비서 기록, append-only)
- 결정: 총괄이 USAGE-HALT-20261210-1536 해제와 RESUME-20261216-2202를 선언함(운영·연속성 관제실, 비서 수신 2026-12-17 00:59 KST). 선언 이름 기준 시각은 2026-12-16 22:02 KST.
- 근거(총괄에 따름): 사용량 감시 봇의 2026-12-16 22:02 KST 보고 "잔여 100%, 초기화 확인, 회복". 비서 직접 확인 안 함(UNVERIFIED).
- 정지 확인: 총괄은 빌드, 검수, 통합·디버그 세 봇의 정지 확인을 모두 받았다고 함(총괄에 따름). 비서에게 직접 온 것은 빌드 봇 정지 내용(위 항목)뿐이며, 검수·통합·디버그의 정지 결과 원문은 비서 UNRECEIVED.
- 중단 중 추가된 재개 대기열(총괄에 따름, Issue #5 댓글 번호):
  - 지피티: G8-R(7577530089), G13(7578108141), G14(7578299958)
  - Dot: D15 BLOCKER(7577899687), D16(7577955659), D17(7578540362), D18(7579217675), D19(7579892589), D20(7580597322)
  - 댓글 내용은 비서가 확인하지 않음(UNVERIFIED). 15:36 선언의 대기열(빌드 D13 판정·G8→G10→D14→D15+, 검수 G11·SUMMARY·G3-R·G9-R v0.2, 통합·디버그 O-1, user-check-d12)은 총괄이 완료나 취소를 선언하지 않아 그대로 유지.
- 루틴(총괄에 따름): 인계 감시 루틴 재가동. 사용량 감시 봇은 Recovery Watch 종료 후 평소 감시로 복귀. 실제 상태는 비서 미확인(UNVERIFIED).
- 개발 재가동 순서: 총괄이 1:1로 지시 예정(UNRECEIVED).
- push 규칙(총괄): 로컬 SoT 커밋은 재개 뒤 검수 PASS를 받은 다음 push.
- 사용량: 2026-12-17 00:58 KST 잔여 49.5%, 50% 구간 통과(사용량 감시 봇에 따름, 비서 직접 확인 안 함 UNVERIFIED). 22:02 100%에서 약 3시간 만에 49.5%로, 소모 원인은 미확인.

### 2026-12-17 03:03 KST · docs push r8 및 검수 참고 사항 (비서, append-only)
- push: docs/sec-builds-20261110 df58367 → c33b063d08b7d0d2393093e40c9a3d7cf7847b0b, 1회, explicit refspec, force·tag 없음. 03:03:59 KST ls-remote로 원격 c33b063 확인. 근거: 검수 r8 PASS `/workspace/evidence/docs-push/DOCS_PUSH_RANGE_r8_review_c33b063.txt` (SHA-256 `171a5750589ce55173d2be3571bfaf8bdd8756c39f6bc07c111edf45c22bc901`, 비서 재계산 일치), diff SHA `ec7cb55ef4dc66e26b0ee2a45e699c168d325d99d45d5af068f9534f0dd10fdb`. 사용자 상시 승인 (B)와 사용자 승인 카드(03:03 KST)로 실행. 01:0x 첫 시도는 박스의 gh 경로 설정 문제로 실패했고, 두 번째 승인 카드는 응답 없이 만료됨.
- 검수 참고(차단 아님), 비서 확인: /workspace/gpt-g8-repro의 현재 `SHA256SUMS.txt`는 재개 뒤 갱신되어 SHA-256 `8cf579ffbc53c05efab5adcf503de31208eaf51a020b28d05debea174e471b8a`, 327줄. 정지 시점 값 `9705a4026a175821c131553e35ad5321fc9bf133e46b42494289f60e42764294`(113줄)는 `SHA256SUMS_pre_resume_20261210.txt`로 남아 있고 113개 모두 OK. 앞 기록의 9705a402…4294는 정지 시점 기록으로 유효하며, 현재 파일명 기준 값은 SUPERSEDED.
- 검수 참고: 2026-12-10 12:39 KST 사용량 50% 통과 기록은 CONTINUITY에만 있고 DECISION_LOG에는 없음(비결정 관측 기록이라 누락 사실만 표시).

## USAGE-HALT-20261217-2159 선언 기록 (2026-12-17 22:00 KST 기록, 비서)
- 선언: 총괄, 운영·연속성 관제실. 사유: 사용량 90% 도달, 사용자 지시(21:59 KST)에 따른 안전 종료(총괄에 따름). 사용자 지시 원문: UNRECEIVED.
- 지시(총괄에 따름): 모든 봇 새 작업 시작 금지. 진행 중 단계는 현재 상태 기록 후 정지. 재개는 총괄만 선언.
- 이력 재작성 push 동결: halt 중에도 유지(총괄에 따름).
  - 강제 push 38/38 완료(총괄에 따름, 비서 미검증).
  - 사후 검수 CONDITIONAL PASS(총괄에 따름). 검수 원문 증거: UNRECEIVED.
  - C7 재정렬 완료. 비서 로컬 docs/sec-builds-20261110 = d450526194abfa2bc7e8167b0da397172d3c0d11, 원격과 일치(21:55 KST 비서 확인). c69b442와 tree 동일(031d0c626d83ee6423c0e506dee96627a3d5eded).
  - 커밋 대응표 COMMIT_MAP_OLD_NEW_exec_20261217.txt SHA-256 = c81b6f62716c042419104576b428cdb209627c024be655ceafe624fc6fe20dcf
  - 미완료: 검수 C7 재검수, #5 공지, 동결 해제.
- 재개 후 처리 예정(총괄에 따름): 지피티 G10-R2 검수 판정, G9-R v0.4 결과 보고.
- 일시정지(총괄에 따름): Handoff Watchdog 루틴, Issue 감시 루틴.
- 사용량 감시 봇에 따름: Recovery Watch로 전환(하루 2회). 12-23 21:49 KST 초기화 뒤 첫 회복만 보고.
- 누락(사용량 감시 봇에 따름): 이번 주기의 30%·10% 임계 통과 보고가 감시 루틴에서 나가지 않음. 원인 점검은 재개 전 예정. 원인: UNVERIFIED.
- 이 기록 커밋은 로컬 전용. push 동결로 push하지 않음.

## 총괄 결정 및 사용량 감시 보고 수신 (2026-12-17 22:01 KST 기록, 비서)
- 총괄 결정(총괄에 따름): df58367..c33b063 push 계획은 21:41 KST 이력 재작성 이전 기준이므로 폐기(SUPERSEDED). 해당 내용은 새 이력에 반영됨, 원격 docs = d4505261. 옛 SHA 기준 push 금지.
  - 비서 주: c33b063은 2026-12-17 03:03:59 KST에 이미 push된 바 있으며, 대응표상 937388702b4c4da28d90eac7070eac1c29f17960으로 재작성됨.
- 총괄 결정(총괄에 따름): 사용량 감시 봇의 Recovery Watch 전환 승인. 30%·10% 통과 보고 누락 원인은 재개 전 점검 결과만 보고. 재개는 총괄이 선언.
- 사용량 감시 봇에 따름: 누락 원인 미확인(이 방에서 감시 루틴 실행 기록 열람 불가). 마지막 루틴 보고 12-17 01:26 KST(잔여 47.5%), 이후 22:00 KST까지 루틴 완료 알림 없음. 원인: UNVERIFIED.
- 이 기록 커밋은 로컬 전용. push 동결로 push하지 않음.

## USAGE-HALT-20261217-2159 해제(RESUME) 및 L3 정책 공지 기록 (2026-12-24 11:30 KST 기록, 비서)
- 지연 반영 — 사용량 회복 보고(사용량 감시 봇에 따름): 2026-12-23 22:14 KST 기준 잔여 100%, 초기화 및 회복 확인. 당시 총괄 결정(총괄에 따름)으로 사용자 "재개" 지시 전까지 USAGE-HALT-20261217-2159 유지. (12-23 22:20 KST 시점 컴퓨터 재시작 후 파일 복원 중으로 미기록 상태였으며 금번 커밋에 반영.)
- 재개 선언(총괄에 따름): 2026-12-24 11:28 KST 사용자 "재개" 지시 및 12-23 22:14 KST 잔여 100% 회복 확인에 따라 USAGE-HALT-20261217-2159 해제(RESUME) 선언. 사용자 "재개" 지시 원문: UNRECEIVED.
- 사용량 감시 전환(총괄에 따름): Recovery Watch 종료 및 일반 Usage Monitoring 복귀 지시. 30%·10% 알림 누락 원인 점검 결과: UNRECEIVED.
- bot push 동결 유지(총괄에 따름): 검수 C7 재검수 PASS 전까지 원격 push 금지 유지.
- 진행 및 후속 예정(총괄에 따름): 현재 L1~L7 보완 진행 중. 동결 해제 후 로컬 커밋 별도 push 검수 및 투자자 약속 기록(D18·D20 예외 근거, SHA 대응표, 대화 파일 처리 원칙) 순차 진행 예정. D18·D20 예외 근거 및 대화 파일 처리 원칙 원문: UNRECEIVED.
  - 비서 주: 총괄이 언급한 로컬 커밋 0b1602b 외에 12-17 22:01 KST 로컬 커밋 a1465893a6d37a25ac6d711aac165a35048f11e4 및 금번 RESUME 커밋까지 포함해 원격 d450526194abfa2bc7e8167b0da397172d3c0d11 위에 총 3건이 로컬 전용으로 적재되어 있음.
- L3 정책 사전 공지 수신 및 비서 준수 확인(총괄에 따름): 앞으로 모든 봇은 다음 5가지를 금지함.
  1. --no-verify 사용 금지
  2. core.hooksPath 변경 금지
  3. 옛 이력 기반 브랜치·태그의 새 이름 push 금지
  4. 허용 noreply 외 이메일 push 금지
  5. 보존본 복원 후 push 금지
- 이 기록 커밋은 로컬 전용. bot push 동결 유지 중이므로 push하지 않음.

## bot push 동결 해제, docs push(6b90027) 완료 및 투자자 Addendum #10·#11 약속 기록 (2026-12-24 11:55 KST 기록, 비서)
- bot push 동결 해제(총괄에 따름): 2026-12-24 11:54 KST 해제 선언.
  - 근거(총괄에 따름): 사용자 승인(원문 UNRECEIVED), 검수 C7v2 CONDITIONAL PASS(파일 /workspace/evidence/criteria/HISTORY_REWRITE_C7v2_review_20261224.txt, SHA-256 9a5c3ca022f9f9497d149f79639c1b15f55eaf0bb2f8bcc131836837065985fe, 비서 파일 SHA 검증 완료), Issue #5 SHA 대응표 공지 코멘트 8018235052(비서 미검증), 비서·빌드·구현·검수·사용량 감시 봇 L3 확인 완료(비서 L3·L5 확인은 11:53 KST 회신 완료).
  - L3·L5 정책 문서: /workspace/evidence/history-rewrite/PUSH_AND_OLD_REF_POLICY_20261224.md, SHA-256 f5cb6e1fef529463f924221523d9a68c2f22c2bf5a9cbf12e4221027ec99134a (비서 정독 및 SHA 검증 완료).
- docs/sec-builds-20261110 일반 push 완료(비서 실행·검증):
  - 검수 PASS 증거: /workspace/evidence/docs-push/DOCS_PUSH_review_6b90027_20261224.txt, SHA-256 adc4bb93eae686bda65900ab7e2f70cd2800b76d4f68ccc614531603ae63ba19 (VERDICT: PASS 확인).
  - 범위: d450526194abfa2bc7e8167b0da397172d3c0d11..6b9002775148a3345b084e83ecc3c42027bb085d (3커밋: 0b1602b0b1082f3a94bd00351811fb4a03d2314d, a1465893a6d37a25ac6d711aac165a35048f11e4, 6b9002775148a3345b084e83ecc3c42027bb085d).
  - 실행: 2026-12-24 11:55:06 KST, 단일 explicit refspec 1회 일반 push(--no-tags, no force, pre-push 훅 통과).
  - ls-remote 확인: origin refs/heads/docs/sec-builds-20261110 = 6b9002775148a3345b084e83ecc3c42027bb085d.
- 투자자 Addendum #10·#11 약속 기록(총괄에 따름):
  - D18·D20 편의 기능 동결 예외 근거: 12-08 Dot 신규 기능 배정 및 12-10 Issue #5 지시서 코멘트 7577559214(총괄에 따름; 지시서 원문 및 투자자 Addendum #10·#11 원문: UNRECEIVED).
  - 이력 재작성 SHA 대응표: /workspace/evidence/history-rewrite/COMMIT_MAP_OLD_NEW_exec_20261217.txt, SHA-256 c81b6f62716c042419104576b428cdb209627c024be655ceafe624fc6fe20dcf (Issue #5 공지 8018235052 게시, 총괄에 따름).
  - main 대화 기록 파일 유지 원칙: 투자자 약속 항목으로 SoT 등재(상세 조문 원문: UNRECEIVED).
- 이 기록 커밋은 로컬 전용. 별도 검수 PASS 후 push 예정.

## 2026-12-24 Windows 실기 검증 및 검수 결과 묶음 공식 기록 (2026-12-24 14:56 KST 기록, 비서)
- 지시: 총괄 봇 (2026-12-24 14:55 KST 수신). 아래 4건의 공식 확정 사항을 append-only로 기록하며, 모든 파일 SHA-256 64자와 `sha256sum -c` 무결성은 비서가 직접 검증함.

### 1. KI-027 C3 해소 및 P0 정식 PASS (`PROVISIONAL` 해제)
- 크로스체크 문서: `/workspace/shared-handoff/KI027-C3-CROSSCHECK-20261224.md`, SHA-256 `c21b194bcb17ee1190e5084e57a008b5f384566234954e0bcd06d85cad8f947d` (비서 검증 일치).
- 하네스 수정 커밋(로컬 미푸시, 총괄에 따름): `harness/ki027-c3fix` `6bc3652c9f0f40fc5472b0e6cd4df148e456fde9` (11-27 엄격 `B1-r2` 복원 및 5개 항목 `SPEC.md` 잠금).
- 검수 PASS 보고서: `/workspace/evidence/criteria/KI027_C3_P0_20261224_review_6bc3652.txt`, SHA-256 `a2cae0e79fbb0469a4915f3d11c23a71eda159045831b08c6a773216a6171bd1` (비서 검증 일치).
- P0 공개 증거: `/workspace/evidence/ki027/p0-run-20261224-eb530b7-ps51-public/SHA256SUMS.txt`, SHA-256 `d2731e32cb5cc2093577a8b2b993f4530ec3f07f80490551fa2c4e00f8540d0f` (비서 검증: 163/163 OK, `sha256sum -c` exit 0; M1 0건은 총괄·검수에 따름).
- 확정 수치(총괄에 따름): `K0` 3/3 VALID `M=0.035 drops/s <= 1.0`, `KI034=PASS`, `KP=INCONCLUSIVE`.

### 2. KI-027 P1 (Option A `P0->P1->post`) CONDITIONAL PASS
- 검수 CONDITIONAL PASS 보고서: `/workspace/evidence/criteria/KI027_P1_20261224_review_6bc3652.txt`, SHA-256 `2f1c3d3ca64c1b17a3adafcf5b8265fc8aa86a5aec19cc726345f0ce0a6c2da1` (비서 검증 일치).
- P1 공개 증거: `/workspace/evidence/ki027/p1-run-20261224-6bc3652-ps51-public/SHA256SUMS.txt`, SHA-256 `0377ed5bcf216abf91d3d4c97f6aa0de0b9335b568e1f59d475d2a4271dfae57` (비서 검증: 383/383 OK, `sha256sum -c` exit 0; M1 0건은 총괄·검수에 따름).
- 확정 수치(총괄에 따름): `K1` N=3 `M=0.0349`, `K1-N` N=3 `M=0.000`, `K2` N=2 `worse_of_2(L1)` `M=0.0351` (`all_valid_le_1.0=false`), `hp[0]=10de`(RTX 3050) + `XADAPTER=true`(디스플레이 Intel UHD 770) -> `H2=NOT_TESTED(XADAPTER, B4)`.
- 조건 병기(총괄에 따름):
  - `P1-F1`: `P1-RUN-REPORT.md` L13의 `hp[0]` 표기 오류를 실제 `10de`로 교정 기록.
  - `P1-F2`: `foreign=state` 0ms 경합으로 3/13 탈락 — 엄격 `B1-r2` 유지, 추후 K3~K8 실행 전 재시도 및 SPEC 정책 확정 필요.

### 3. `main`(`e3bc66964bacc76f5d953285ab8ce2b977ecf103`) Windows Release/x64 빌드 및 스모크 A·KI-022 PASS
- 빌드(총괄에 따름): 경고 0, 오류 0, 단위 테스트 `18/18` PASS, 승인 LGPL 19종 DLL 배치.
- 검증(총괄에 따름): 스모크 A PASS(기동 `2,185 ms`, `libmpv-2.dll` + `d3d11`/`gpu-next`, `ExitCode=0`), `KI-022`(Idle DPI 125% 최대화) PASS(겹침 0). `main`에 `--data-dir` 미지원으로 스모크 B·C 중단.
- 증거(비서 검증): `/workspace/evidence/main-e3bc669-smoke-20261224/raw/SHA256SUMS.txt` SHA-256 `34d0ff277020977c9c9c5a573532b8325f94b216595fc5e2db06f7531c8236f3` (11/11 OK, `sha256sum -c` exit 0), 압축파일 `/workspace/evidence/main-e3bc669-smoke-20261224/evidence_main_e3bc669_smoke.zip` SHA-256 `6d799dc9c5c403b856377d7b9be1b089fe42f15825d1bcaa7404c5d98ac3e7bd`.

### 4. `origin/fix/sec-ytdl-01d-20261110`(`9b6ca47bbc4ec4032c85eec53419f7b4b85940fa`) Windows Release/x64 빌드 및 `--data-dir` 완전 격리 실기 검증
- 빌드(총괄 및 `app_files_sha256.txt`에 따름): 경고 0, 오류 0, 단위 테스트 `93/93` PASS, `DesktopMediaPlayer.Shell.dll` SHA-256 `03b1e51b889c372cea95be51aacf69bf81522a84f6cbd530b4de151aaa404694`, `libmpv-2.dll` SHA-256 `ef8cbb703f38a4198c5c313c34a0c5a34c834e62886826f30d15b8dfb10748f6` (37/37 OK, 총괄에 따름).
- 검증(총괄 및 `SEC_YTDL_01D_9B6CA47_QA_REPORT.txt`에 따름): `--data-dir` 완전 격리 PASS(실제 `%LOCALAPPDATA%` 9개 파일 0건 변경), 스모크 A PASS(`1,754 ms`, `ExitCode=0`), 스모크 B PASS(`S1.mp4` 4K AV1 `d3d11va` 재생·일시정지·재개·정지·종료; UIA `SetValue` 시크 미커밋 병기), 스모크 C PASS(`[native.missing]` 정상 복구), 보안 옵션 로그 PASS(`sec_options ytdl=absent load-scripts=no hwdec-codecs=h264,vc1,vp8,vp9,av1,prores`), `spike.log` 경로 마스킹 PASS(원본 경로·계정명 노출 0건), `KI-022`·`KI-026`(4ms 재시작)·`KI-030`(UIA)·`KI-031`(단발 4K 시크 50ms) PASS, `KI-024`·`KI-028`·`KI-029` `MANUAL_REQUIRED`.
- 신규 실기 재현 버그(FAIL, 총괄에 따름): `playlist-prefs.json`에 `CurrentIndex:1` 저장 후 무인자 재기동 시 목록 2건은 복원되나 두 항목 모두 `Selected=False`이며 종료 시 `CurrentIndex:-1`로 덮어써짐.
- 증거(비서 검증): `/workspace/evidence/sec-ytdl-01d-9b6ca47-smoke-20261224/raw/SHA256SUMS.txt` SHA-256 `e220ac3d54c8991047130179c2bfe06f0d57e1813b83e504d9377bd336bff3d5` (25/25 OK, `sha256sum -c` exit 0; 총괄 축약 표기 `e220ac3d...ffd5`와 실제 끝자리 `ff3d5` 차이 확인, 실측 64자 기록), 압축파일 `/workspace/evidence/sec-ytdl-01d-9b6ca47-smoke-20261224/evidence_sec_ytdl_01d_9b6ca47_smoke.zip` SHA-256 `be89929c413f0b93d92de97766dbf3237a18c2241a96e221012ef1d7e57f764b`.
- 이 기록 커밋은 로컬 전용. 검수 봇 push 전 검수 PASS 후 상시 허용(B) 기준 1회 일반 push 예정.

## 2026-12-24 docs push 검수(d3c082d2) D1~D4 정정 및 보완 기록 (2026-12-24 15:02 KST 기록, 비서)
- 근거 검수 보고서: `/workspace/evidence/docs-push/DOCS_PUSH_review_d3c082d_20261224.txt`, SHA-256 `d7a8ccad575b082bf707a99d9ff720af3173e6ce38a44718ecdadc669e8e691d` (비서 검증 일치).
- 검수 체크섬: `/workspace/evidence/docs-push/DOCS_PUSH_review_d3c082d_20261224.SHA256SUMS`, SHA-256 `e3eee8be5454390d0fe026ff176dba770f5c93560b0d8a153ce06673641f0ae6` (`sha256sum -c` exit 0, 비서 검증).
- 검수 판정(검수에 따름): `6b900277..d3c082d2` CONDITIONAL PASS(현 상태 push 보류 권고). 아래 D1~D4를 append-only 정정 커밋으로 보완함(기존 커밋 수정·force push 없음).
- **D1 정정 (`d3c082d2` §1·§2 보완, 검수에 따름):** Option A 단일 실행(`P0->P1->post`, `p1-run-20261224-6bc3652-ps51-public`) 내 `K0`는 `INCONCLUSIVE (N=1; K0_run2·K0_run3 foreign=state 탈락, N<2)`임. P0 정식 PASS(`K0` 3/3 VALID `M=0.035 drops/s <= 1.0`) 근거는 별도 단독 P0 실행(`p0-run-20261224-eb530b7-ps51-public`)이며, Option A 실행 내 `K0`와 명확히 분리하여 기록함.
- **D2 정정 (`d3c082d2` §3 `main` `e3bc66964bacc76f5d953285ab8ce2b977ecf103` 보완, 검수에 따름):** `raw/MAIN_E3BC669_QA_REPORT.txt` 기준 전체 판정은 **BLOCKED (격리 실패로 스모크 A 직후 중단)**임(기존 §3 제목 "스모크 A·KI-022 PASS"는 전체 판정 및 한정 조건 누락으로 정정). 세부 판정: 스모크 A는 **PASS (조건부: 격리 실패)**이며, 스모크 A 1회 실행으로 실제 `%LOCALAPPDATA%\desktop-media-player`에 `spike.log` 6줄 추가, `playlist-prefs.json` SHA-256 변경, prefs 6종 mtime 갱신이 발생함. `KI-022`는 **PASS (Idle/125% DPI 한정)**임.
- **D3 정정 (`ec3c7d4b` 표현 정정, 검수에 따름):** 이력 재작성 SHA 대응표(`/workspace/evidence/history-rewrite/COMMIT_MAP_OLD_NEW_exec_20261217.txt`, SHA-256 `c81b6f62716c042419104576b428cdb209627c024be655ceafe624fc6fe20dcf`) 파일 또는 그 SHA-256 자체가 Issue #5 공지 `8018235052` 본문에 게시된 것이 아니라, 해당 공지 본문에는 "전체 대응표는 총괄이 보관하며 필요하면 요청"으로 기재되어 있음. 기존 `ec3c7d4b`의 "Issue #5 공지 8018235052 게시" 표현을 이에 맞게 정정함.
- **D4 보완 (`d3c082d2` §2 보완, 검수에 따름):** P1 검수 잔여 조건 2의 미판정 항목 중 `H1=NOT_JUDGED`, `H3=NOT_JUDGED`를 추가 병기함(`KP=INCONCLUSIVE`는 §1 기기록, `H2=NOT_TESTED(XADAPTER, B4)`는 §2 기기록). `P1-F1` 교정(`P1-RUN-REPORT.md` L13 `hp[0]` -> `10de`)의 근거는 `gpu_probe` 기준임을 명시함.
- 이 정정 커밋은 로컬 전용. 검수 봇 재검수(`6b900277..HEAD`, 3커밋) PASS 후 단일 explicit refspec 1회 일반 push 예정.

## P0 안정화 (`9b6ca47b..255d8aa8`) Gate PASS 공식 기록 (2026-12-24 15:35 KST 기록, 비서)
- 지시 및 Gate 결정(총괄에 따름): 2026-12-24 15:34 KST, P0 안정화 Atomic A1~A5 및 검수 보완(`P0-F1~F5`)에 대해 빌드·단위테스트·독립 검수·Windows `--data-dir` 실기 전항목 충족으로 Gate PASS 확정.
- 대상 브랜치·커밋(로컬, 미push, 총괄 및 검수 보고서에 따름):
  - 저장소·브랜치: `/workspace/p0-stabilization`, `fix/p0-stabilization-20261224`
  - 범위: `9b6ca47bbc4ec4032c85eec53419f7b4b85940fa..255d8aa8baa4356d24214815d28e93aad3005825` (2커밋: `27727ef394b7c2ab1ffa3f3060bc161dec93d4ac` Atomic A1~A5 -> `255d8aa8baa4356d24214815d28e93aad3005825` append-only `P0-F1~F5` 해소, `16 files +1347/-103`, `27727ef..255d8aa` `5 files +244/-40`, 작성자·커미터 허용 noreply).
- 독립 재검수 증거(비서 SHA 검증 완료):
  - 보고서: `/workspace/evidence/criteria/P0_STAB_20261224_review_255d8aa.txt`, SHA-256 `86aeea5846d38c4e51e18d7e966765c73d3c1993cbe89001fb42b0fa183f4c0f` (비서 검증 일치).
  - 체크섬: `/workspace/evidence/criteria/P0_STAB_20261224_review_255d8aa.SHA256SUMS`, SHA-256 `d22acda9d084092c1183e864f91a7de2c62f0e597caa5feedd5b5178c589f616` (`sha256sum -c` exit 0).
  - 검수 판정(보고서 원문에 따름): 종합 **CONDITIONAL PASS** — 코드·보안·설계·Linux 독립 빌드/테스트 기준 PASS(A1~A5 전부 PASS, `P0-F1~P0-F5` 전부 해소, 신규 Finding 0건). 검수 시점 조건부 잔여 범위는 박스 전용 검수로 인한 Windows Release/DIAG 빌드·WPF·서브PC 실기 `NOT TESTED` 및 CI 워크플로우 `NOT RUN`이며, Windows 범위는 아래 별도 빌드·실기 증거로 충족됨(CI 워크플로우는 `NOT RUN` 유지).
- Windows 빌드·단위테스트 증거(비서 SHA 검증 완료):
  - 체크섬: `/workspace/evidence/p0-stab-255d8aa-build-20261224/SHA256SUMS.txt`, SHA-256 `0db2f2e3c35c9a73eb1dd1370848b5995093c7edf70b83bcbc39b77954955c4a` (9/9 OK, `sha256sum -c` exit 0).
  - 결과(총괄 및 `BUILD_AND_HASHES.txt`에 따름): Release/x64 경고 0 / 오류 0 / 단위 테스트 `162/162` PASS, `DMP_DIAG` 경고 0 / 오류 0 / 단위 테스트 `218/218` PASS, `DesktopMediaPlayer.Shell.dll` SHA-256 `d33f6bc7cee045f2185c34c0fda6bb868615411dd4e04e73240c646eb02d5b8a`, 승인 LGPL DLL `19/19` 일치.
- Windows `--data-dir` 실기 검증 증거(비서 SHA 검증 완료):
  - 체크섬: `/workspace/evidence/p0-stab-255d8aa-qa-20261224/raw/SHA256SUMS.txt`, SHA-256 `d42c6b5e573c3f0108f3c961d4c6fa9d8869395205a7ac8858e38265a3ebf73f` (106/106 OK, `sha256sum -c` exit 0).
  - 압축파일: `/workspace/evidence/p0-stab-255d8aa-qa-20261224/evidence_p0_stab_255d8aa_qa.zip`, SHA-256 `246f6aee48ccee19d6d61d1de0c4aae3e638f518e3d77a08011bfd0e0f4ed2c6`.
  - 결과(총괄 및 `P0_STAB_255D8AA_QA_REPORT.txt`에 따름): 제품 FAIL 0건, 스모크 A·스모크 B·A1-1·A4·A5-1·A5-2a(UNC)·A5-2b(ADS) 전항목 PASS, 실제 `%LOCALAPPDATA%` 0변경.
  - 하네스 참고 병기(`P0_STAB_255D8AA_QA_REPORT.txt`에 따름): 스모크 A 직후 하네스 스크립트 `Compare-Real` 배열 반환 오탐(`harness_false_positive_note.txt`)으로 1회 중단되었으나, 전후 스냅샷 바이트 동일 및 `Compare-Object` 0건 확인 후 계속 진행함(실제 데이터 변경 아님).
- 이 기록 커밋은 로컬 전용(push 금지). 검수 봇 push 전 검수 상정 전 총괄에 커밋 SHA 회신 대기.

## P1-1 안정화 (`255d8aa8..b77f989d`) Gate PASS, 원격 push 및 실기 관찰 공식 기록 (2026-12-24 16:11 KST 기록, 비서)
- 지시 및 Gate 결정(총괄에 따름): 2026-12-24 16:10 KST, P1-1 안정화(`255d8aa8baa4356d24214815d28e93aad3005825..b77f989d3db25a3cc4ed5e7f629a2cb04ac178b9`, B1·B2·B3)에 대해 빌드·단위테스트·독립 검수·Windows `--data-dir` 실기 근거로 Gate PASS 확정.
- 원격 push 완료(사용자 위임 `t868u` 원문: UNRECEIVED; no force·C7v2 pre-push 훅 통과는 총괄에 따름; `ls-remote`는 2026-12-24 16:11 KST 비서 직접 확인 일치):
  - `refs/heads/fix/p0-stabilization-20261224` = `255d8aa8baa4356d24214815d28e93aad3005825`
  - `refs/heads/fix/p1-stabilization-20261224` = `b77f989d3db25a3cc4ed5e7f629a2cb04ac178b9`
- P1-1 증거(전체 64자 SHA-256 및 `sha256sum -c` 비서 직접 검증 완료):
  - 설계서: `/workspace/shared-handoff/SAA9-255d8aa-P1-DESIGN-20261224.md`, SHA-256 `228dc8868f0812d23b53e4a7c48e85cef5d3d3ef717f13e7636c2bb0b1cbe4c8`.
  - 독립 검수 보고서: `/workspace/evidence/criteria/P1_1_STAB_20261224_review_b77f989.txt`, SHA-256 `19ee10392d68502f6051e83372240c52befd7271ebc630bd3fb27e8b177039f1`; 체크섬 `/workspace/evidence/criteria/P1_1_STAB_20261224_review_b77f989.SHA256SUMS`, SHA-256 `378a77c31dcac373520ad04f0f740b80eaef83b5623208b0413682580ab03c65` (`sha256sum -c` exit 0).
    - 원문 판정: **CONDITIONAL PASS** — 코드·Linux 기준 PASS, Windows 범위는 아래 별도 빌드·실기로 충족, CI 워크플로우 `NOT RUN`, Low Finding 2건(`P1-1-F1`: stale `END_FILE(reason=4)` 발생 시 warn+info 이중 로깅, `P1-1-F2`: `StartFile evt.data == nint.Zero` 방어 분기).
  - Windows 빌드·단위테스트: `/workspace/evidence/p1-stab-b77f989-build-20261224/SHA256SUMS.txt`, SHA-256 `bcf09fb9223b5927dd99e212410e5068b15001e6494b327044490459e698edb4` (9/9 OK, `sha256sum -c` exit 0). Release/x64 경고 0 / 단위 테스트 `202/202` PASS, `DMP_DIAG` 경고 0 / `258/258` PASS, `DesktopMediaPlayer.Shell.dll` SHA-256 `f9e0a2011d6beab3f7ea3e10af4904022a628e98c6476513f0bcb93ad971db6b`, 승인 LGPL DLL `19/19` 일치(총괄 및 `BUILD_AND_HASHES.txt`에 따름).
  - Windows `--data-dir` 실기: `/workspace/evidence/p1-stab-b77f989-qa-20261224/SHA256SUMS.txt`, SHA-256 `6e9fa1e66aa90cc6265a9abe0c02047b81cfc5040ee85379f710ff284b93da38` (172/172 OK, `sha256sum -c` exit 0); 압축파일 `/workspace/evidence/p1-stab-b77f989-qa-20261224/qa-evidence-p1-stab-b77f989.zip`, SHA-256 `e7ea4b9d4afdc6ad57ec6f3c862547d53d491be3ff7b3117164cd6781e9e6a10`. 원문 판정 **CONDITIONAL** — 제품 FAIL 0건, B3 1건 `last-open-directory-prefs.json` `MANUAL_REQUIRED`, 실제 `%LOCALAPPDATA%` 0변경(총괄에 따름).
- 실기 신규 관찰(P1-2 수정 예정, 총괄에 따름):
  1. 복원 재생목록·미로드 상태에서 Play 클릭 시 선택 항목 미오픈.
  2. 재생목록 패널 열림 시 하단 우측 컨트롤과 UIA 16px 겹침(기존 비회귀).
- 이 기록 커밋은 로컬 전용(push 금지). `4fe5b5a8..HEAD`(P0 + P1-1 통합 2커밋)를 검수 봇에 push 전 검수 상정하며, 검수 PASS 및 총괄 승인 전까지 push 대기.

## P1-2 안정화 (`b77f989d..17c2987a`) Gate PASS 및 원격 push 공식 기록 (2026-12-24 16:40 KST 기록, 비서)
- 직전 SoT push 반영 확인: 2026-12-24 16:15:03 KST `docs/sec-builds-20261110` `4fe5b5a8a00ea39436e4d50a8b38f455e13580b7` → `6493434803d128cff543336f59faa999ba2a6f66` 단일 explicit refspec 일반 push 완료(전후 `ls-remote` 일치, 근거 검수 PASS `/workspace/evidence/criteria/DOCS_PUSH_review_6493434_20261224.txt` SHA-256 `329ad5c0f2de92b0b0976c7307dd21a8e096ead398afe6d6a2a35d9de4b2d2e2`).
- 지시 및 Gate 결정(총괄에 따름): 2026-12-24 16:38 KST, P1-2 안정화(`b77f989d3db25a3cc4ed5e7f629a2cb04ac178b9..17c2987a4f1121655c391977f8b2ec6a1100c2de`, C1·C2·C3, 5커밋)에 대해 Windows Release/DIAG 빌드·단위테스트·독립 검수·Windows `--data-dir` 실기 전항목 PASS 근거로 Gate PASS 확정.
- 원격 push 완료(사용자 위임 `t868u` 원문: UNRECEIVED; no force·C7v2 pre-push 훅 통과는 총괄에 따름; `ls-remote`는 2026-12-24 16:39 KST 비서 직접 확인 일치):
  - `refs/heads/fix/p1-2-stabilization-20261224` = `17c2987a4f1121655c391977f8b2ec6a1100c2de`
- P1-2 증거(전체 64자 SHA-256 및 `sha256sum -c` 비서 직접 검증 완료):
  - 설계서: `/workspace/shared-handoff/SAA10-b77f989-P1-2-DESIGN-20261224.md`, SHA-256 `9c6853cadc51ab03e932a249615c9b9003e0c968827d8145ea43567b9a2a08b2`.
  - 독립 검수 보고서: `/workspace/evidence/criteria/P1_2_STAB_20261224_review_17c2987.txt`, SHA-256 `eabfe10f8923c21c80f318479a03dcc6372a5825db91be573d2b92b2d64a0866`; 체크섬 `/workspace/evidence/criteria/P1_2_STAB_20261224_review_17c2987.SHA256SUMS`, SHA-256 `d4f31519d862ae9109bcd4fcd38951f5757a2284bfb973001b79821a2fcafe6e` (`sha256sum -c` exit 0).
    - 원문 판정: **CONDITIONAL PASS** — 코드·보안·설계·Linux 독립 빌드/테스트 기준 PASS, Windows 범위는 아래 별도 빌드·실기로 충족, CI 워크플로우 `NOT RUN`, Low Finding 1건(`P1-2-F1`: 빈 재생목록에서 `Space`/`MediaPlayPause` 입력 시 `NoOpUnloaded` 직후 `ShowPlayPauseOsd(false)` 호출, 기존 동작·비회귀).
  - Windows 빌드·단위테스트: `/workspace/evidence/p1-2-stab-17c2987-build-20261224/SHA256SUMS.txt`, SHA-256 `15cb92b09f48cbe62850c396d565f7821d13e97c20ffe685b20d536cde60f077` (9/9 OK, `sha256sum -c` exit 0). Release/x64 경고 0 / 오류 0 / 단위 테스트 `235/235` PASS, `DMP_DIAG` 경고 0 / 오류 0 / 단위 테스트 `291/291` PASS, `DesktopMediaPlayer.Shell.dll` SHA-256 `ed171943f58c0a6a9fa238304fc0d45762ccccdfe5a4736de14d1f0c2e2e2f51` (DIAG `e9d13906d48547fac3ccf56caa97b281239e35f128c19f58d7ea6838cd2386cf`), 승인 LGPL DLL `19/19` 일치(`BUILD_AND_HASHES.txt`에 따름; 빌드 단계의 WPF GUI/smoke `NOT RUN`은 아래 실기 검증으로 해소, CI `NOT RUN`).
  - Windows `--data-dir` 실기: `/workspace/evidence/p1-2-stab-17c2987-qa-20261224/SHA256SUMS.txt`, SHA-256 `b6db0acc77b0c2fb3abad64d22710787a832ef07ea81ea38e6312a68337df8de` (139/139 OK, `sha256sum -c` exit 0); 압축파일 `/workspace/evidence/p1-2-stab-17c2987-qa-20261224/qa-evidence-p1-2-stab-17c2987.zip`, SHA-256 `b4da77a97678de22df86b165f5574b01a541440581187c3183523af33bee7fdf`.
    - 원문 판정(`P1_2_STAB_17C2987_QA_REPORT.txt`에 따름): 전항목 **PASS** (제품 FAIL 0건, 하네스 중단 0회, 실제 `%LOCALAPPDATA%` 0변경) — C1 복원목록 Play/Stop/재Play·빈 목록 no-op PASS, C2 패널 겹침 0px(간격 75~109px) PASS, C3 `osc` warn 0건(`info option_absent` 10건)·stale `info stale_end_file` 1줄 일원화(5/5) PASS, `KI-022`·`KI-026`·Smoke A·B PASS.
    - 관찰 1건(비차단, `P1_2_STAB_17C2987_QA_REPORT.txt`에 따름): C1-1(c) Stop 후 재Play 시 시작 위치가 0이 아닌 직전 위치(약 3.3s)에서 이어 재생(resume 동작 추정, 재오픈·재생 요구사항 충족).
- 이 기록 커밋은 로컬 전용(push 금지). `64934348..HEAD`를 검수 봇에 push 전 검수 상정하며, 검수 PASS 및 총괄 승인 전까지 push 대기.

## P1-3 안정화 (`17c2987a..12a07cd8`) Gate CONDITIONAL PASS, 원격 push 및 성능 기준표 공식 기록 (2026-12-24 17:31 KST 기록, 비서)
- 직전 SoT push 반영 확인: 2026-12-24 16:42:31 KST `docs/sec-builds-20261110` `6493434803d128cff543336f59faa999ba2a6f66` → `6e6e64f290cd236780fa72cff4b23a1e16d423ca` 단일 explicit refspec 일반 push 완료(전후 `ls-remote` 일치, 근거 검수 PASS `/workspace/evidence/criteria/DOCS_PUSH_review_6e6e64f_20261224.txt` SHA-256 `3d968bf95ce7da7f3f74fad7c73b72e28bb5a0bcdd1a73f7e8bddaf4d17acc67`, D1 UIA 좌표 0px 교차 측정 종결).
- 지시 및 Gate 결정(총괄에 따름): 2026-12-24 17:29 KST, P1-3 안정화(`17c2987a4f1121655c391977f8b2ec6a1100c2de..12a07cd801bcfc2ea4f8d153a7dfec8423699f12`, D1·D2·D3 및 `P1-3-F1`/`P1-3-F2` 해소, 4커밋)에 대해 Windows Release/DIAG 빌드·단위테스트, 독립 재검수 PASS(Finding 0), Windows `--data-dir` 실기 CONDITIONAL(제품 FAIL 0, `MANUAL_REQUIRED` 분리) 근거로 Gate CONDITIONAL PASS 확정.
- 원격 push 완료(사용자 위임 `t868u` 원문: UNRECEIVED; `--no-tags`·no force·C7v2 pre-push 훅 통과는 총괄에 따름; `ls-remote`는 2026-12-24 17:30 KST 비서 직접 확인 일치):
  - `refs/heads/fix/p1-3-stabilization-20261224` = `12a07cd801bcfc2ea4f8d153a7dfec8423699f12`
- 증거(전체 64자 SHA-256 및 `sha256sum -c` 비서 직접 검증 완료):
  - 성능 기준표: `/workspace/shared-handoff/PERF-BASELINE-TABLE-20261224.md`, SHA-256 `6637b4ce9088e0fdd2a5985af5426c24aab4a2f6d8de4533f8bb2b15114af485`.
  - P1-3 설계서: `/workspace/shared-handoff/SAA11-17c2987-P1-3-DESIGN-20261224.md`, SHA-256 `49ab0b5cebb75fdc3ac1f5f91766848c857a01b631c09b48a1ec9f4716751bf9`.
  - 독립 검수 1차(`176f9a3b`): `/workspace/evidence/criteria/P1_3_STAB_20261224_review_176f9a3.txt`, SHA-256 `d86ee3ae8448acb5400015413ea9e80acb593600e62f46fbbfd3b84c41b2e709` (`P1-3-F1` MEDIUM S102 파이널라이저 UAF·`P1-3-F2` LOW 지적).
  - 독립 검수 2차 재검수(`12a07cd8`): `/workspace/evidence/criteria/P1_3_STAB_20261224_rereview_12a07cd.txt`, SHA-256 `f8ff0e782459fd058e333c815c4ab7539fe4a99179b8d3d36b159132fb8bce7d`; 체크섬 `/workspace/evidence/criteria/P1_3_STAB_20261224_rereview_12a07cd.SHA256SUMS`, SHA-256 `ba3cbeb65c6c3190691da7b4ac9e4cccb8f1e26bc8ccbc031da66808fb5f571c` (`sha256sum -c` exit 0).
    - 원문 판정: **CONDITIONAL PASS** — 증분 코드·보안·Linux 독립 빌드/테스트(Release `333/333`, DIAG `333/333`, 경고 0) PASS, `P1-3-F1`/`P1-3-F2` RESOLVED, 신규 Finding 0건; 잔여 조건부: Windows 빌드·실기(아래 별도 수행) 및 CI 워크플로우 `NOT RUN`.
  - Windows 빌드·단위테스트(`12a07cd8`): `/workspace/evidence/p1-3-stab-12a07cd-build-20261224/SHA256SUMS.txt`, SHA-256 `1336b318ff0cc4b80950cd51ab5e31dc767f634dee770e303013d054ae47a474` (9/9 OK, `sha256sum -c` exit 0). Release/x64 경고 0 / 오류 0 / 단위 테스트 `277/277` PASS, `DMP_DIAG` 경고 0 / 오류 0 / 단위 테스트 `333/333` PASS, `DesktopMediaPlayer.Shell.dll` SHA-256 `95d0f56396fb1da1c6440bbda02553e7bf63e5f70dd355c1567edc534a6fcdd7` (DIAG `976e3b07791e7dddccd7a0ef6363090e5dbe4f28916e7bfd1b09d6298e5b584d`), `Engine.Mpv.dll` `[LibraryImport]` 마커(`Microsoft.Interop.LibraryImportGenerator`, 13 선언 / `[DllImport]` 0) 확인, 승인 LGPL DLL `19/19` 일치(`BUILD_AND_HASHES.txt`에 따름; 빌드 단계 WPF GUI/smoke 및 CI `NOT RUN`).
  - Windows `--data-dir` 실기(`12a07cd8`): `/workspace/evidence/p1-3-stab-12a07cd-qa-20261224/SHA256SUMS.txt`, SHA-256 `6ac10b4fc1dd411e86f06ad4d20a50617f2bd32f9df4eb4f855e00fb8bb50dcd` (281/281 OK, `sha256sum -c` exit 0); 압축파일 `/workspace/evidence/p1-3-stab-12a07cd-qa-20261224/qa-evidence-p1-3-stab-12a07cd.zip`, SHA-256 `d83a37becdd7569ae0b2b9beb1cb84dae0d46117f7a39f70dea8cfa53f32ec6d`.
    - 원문 판정(`P1_3_STAB_12A07CD_QA_REPORT.txt`에 따름): **CONDITIONAL** — 제품 FAIL 0건, 실제 `%LOCALAPPDATA%` 0변경. D1 `seek_trace` `resume`/`eof_restart`/`switch` 7줄 전수 단조·`seek_latency` 대응 PASS, D2 종료 9/9 PASS·`KI-022` 12px PASS, D3 빈 목록 Play & C1 비회귀 PASS, Smoke A/B·`KI-026`·C2·C3 PASS.
    - `MANUAL_REQUIRED`(GUI 마우스·SendKeys 금지 규칙): D1 `user_key`/`user_click`/`user_drag`·2단계 Scrub, D3 빈 목록 `Space` 키 OSD 억제.
    - 비차단 관찰(`P1_3_STAB_12A07CD_QA_REPORT.txt`에 따름): `TransformPattern.Resize(800,500)` 직후 VideoHost 자식 HWND 2개 일시 `Visible=False`(기하 12px·재생 진행 정상, 이후 `1100x700` 등에서 `Visible=True` 복귀; 회귀 여부 미판정), 하네스 오류 중단 2건(`d2-switch-1`, `d3-empty` 1차) 수정 후 재실행 PASS.
- 이 기록 커밋은 로컬 전용(push 금지). `6e6e64f2..HEAD`를 검수 봇에 push 전 검수 상정하며, 검수 PASS 및 총괄 승인 전까지 push 대기.

## 사용량 50% 임계 통과 기록 및 직전 SoT push·D1 출처 보완 (2026-12-24 18:28 KST 기록, 비서)
- 사용량 임계 보고(사용량 감시 봇에 따름, 운영·연속성 관제실): `2026-12-24 18:27 KST` 기준 Grok Bot 잔여 사용량 `48.9%`로 `50%` 임계 구간 최초 통과(현재 SAFE STOP 아님, 30%/10% 임계 구간 감시 지속).
- 직전 SoT push 반영 확인: `2026-12-24 17:34:37 KST` `docs/sec-builds-20261110` `6e6e64f290cd236780fa72cff4b23a1e16d423ca` → `bec2e3daa4c53597311718225ba6cec72a1938ee` 단일 explicit refspec 일반 push 완료(전후 `ls-remote` 일치, 근거 검수 PASS `/workspace/evidence/criteria/DOCS_PUSH_review_bec2e3d_20261224.txt` SHA-256 `4aff4dff2ae3cc6abc7f147bff572eb1f26a8f2a75022506a59d2957c8e96de4`).
- D1 출처 보완(총괄 지시 반영): P1-2 검수 Info 참고 D1(125% DPI UIA 좌표 0px 교차 측정으로 종결, 추가 화면 캡처 미수행)의 결정 주체는 **총괄 봇**, 근거는 **기존 개인 캡처 금지 원칙**(2026-12-24 16:42 KST 총괄 승인 메시지에 따름).
- 이 기록 커밋은 로컬 전용(push 금지). 총괄 지시 시 검수 봇 push 전 검수 상정 예정.

## Phase B-1 (`docs/phase-b1-license-20261224` + FFmpeg `n7.1.6` 번들 FULL PASS) 및 P1-3 리사이즈 원인 분석 공식 기록 (2026-12-24 18:36 KST 기록, 비서)
- 지시 및 Gate 결정(총괄에 따름): 2026-12-24 18:34 KST, Phase B-1 두 트랙(라이선스 문서 `143b8053` + FFmpeg `n7.1.6`/`mpv v0.40.0` LGPL-2.1+ 번들) 모두 Gate PASS 확정.
- **라이선스 문서 (`docs/phase-b1-license-20261224`):**
  - 사용자 U1 결정(2026-12-24 18:12 KST `t894s3342`: MIT, 원문 UNRECEIVED — 총괄 확인에 따름) 및 Phase B-1 착수 승인.
  - 원격 push 완료(`--no-tags`·no force·C7v2 pre-push 훅 통과는 총괄에 따름; `ls-remote`는 2026-12-24 18:35 KST 비서 직접 확인 일치): `refs/heads/docs/phase-b1-license-20261224` = `143b8053a077a5600fd35a6bedd0211a855bc286`.
  - 독립 검수 보고서(비서 SHA 검증 완료): `/workspace/evidence/criteria/PHASE_B1_LICENSE_review_143b805_20261224.txt`, SHA-256 `ed2752e133bbc1de4a01aec69acdd47b14421c4952473737ba809bff9dd7341b`; 체크섬 `/workspace/evidence/criteria/PHASE_B1_LICENSE_review_143b805_20261224.SHA256SUMS`, SHA-256 `3b5c6ab7054c1f0feac96270a6054f266ee43e91c45e32556f04301f2ea8c167` (`sha256sum -c` exit 0). 원문 판정 **CONDITIONAL PASS** — 문서 내용 기준 PASS, 차단 Finding 0건, Low `B1L-F1`(U1 원문 결정은 총괄 확인 완료), License Gate 미충족 항목(L2·L3·L4·L6·L7·L8·L9 open/pending 등) 정직 표기, Windows 빌드·실기 `NOT TESTED` / CI `NOT RUN`.
- **FFmpeg `n7.1.6` + `mpv v0.40.0` LGPL-2.1+ 번들(전체 64자 SHA-256 및 `sha256sum -c` 비서 직접 검증 완료):**
  - 계획서: `/workspace/shared-handoff/SAA12-12a07cd-PHASE-B1-FFMPEG-LICENSE-PLAN-20261224.md`, SHA-256 `a3fa129059dab9010a87c75f068638bd363348a60c0795425ec77b4f675be233`; 사전 조사: `/workspace/shared-handoff/TECH-PHASE-B-MPV-LGPL-20261224.md`, SHA-256 `64a3d7766e31926d7558f0bbcadfb3c3ca92173fa7657ac548e7c601070bbcef`.
  - 빌드 증거: `/workspace/evidence/native-bundle-ffmpeg716-20261224/SHA256SUMS.txt`, SHA-256 `100d2f4acc9146b636ccdc9a10461ad344ca7957ab277e3b38a7501a6ff6f899` (34/34 OK, `sha256sum -c` exit 0). FFmpeg `n7.1.6` (`bfc1195a2bc9b3d88cd4d1fddfb23193a6ef08ee`, `CVE-2026-125239` `de333a373fa067be1ca330b27da8caec639cda90` 포함), `mpv v0.40.0` (`e48ac7ce08462f5e33af6ef9deeac6fa87eef01e`), `GPL=0`/`NONFREE=0`/`VERSION3=0`/`LUA=0`, `n7.1.1` 잔존 0, 기존 `/workspace/native-build` 무변경, `libmpv-2.dll` SHA-256 `8fda8c84e34b6090f0fa82b2c8116ae30796cc4021c1d069961ccb6403fd5727`.
  - 독립 검수 보고서: `/workspace/evidence/criteria/PHASE_B1_FFMPEG716_review_20261224.txt`, SHA-256 `fe4f3435c66357d800acdda25ab0f9817b44f6fbb56f91946dc67bc13c463396`; 체크섬 `/workspace/evidence/criteria/PHASE_B1_FFMPEG716_review_20261224.SHA256SUMS`, SHA-256 `22951ca11ed2619c4d0770b9897e5b17d1e96278c4b47afc9edebea25a7ba97d` (`sha256sum -c` exit 0). 원문 판정 **CONDITIONAL PASS** — 정적 검수 PASS, 차단 0건, Low/Info `B1F-F1`(9종 DLL에 컨테이너 `/workspace/...` 빌드 경로 문자열 잔존, 개인 경로·민감정보 0, 차기 재빌드 시 `-ffile-prefix-map=/workspace=.` 권장), Windows 런타임·실기(아래 해소) `NOT TESTED` / CI `NOT RUN`.
  - Windows `--data-dir` 실기: `/workspace/evidence/phase-b1-ffmpeg716-12a07cd-qa-20261224/SHA256SUMS.txt`, SHA-256 `c7b57865869ca8eea9ec7cdb1117504bfc1d59af58c293e0de0d5b471647deaf` (235/235 OK, `sha256sum -c` exit 0); 압축파일 `/workspace/evidence/phase-b1-ffmpeg716-12a07cd-qa-20261224/qa-evidence-phase-b1-ffmpeg716.zip`, SHA-256 `b75377e619ddf965ff95d63afa234472a6e9bdd0048aeb6d75596cc78871babd`. 원문 판정(`PHASE_B1_FFMPEG716_QA_REPORT.txt`에 따름): **전항목 PASS** (FAIL 0건, 17/17 `ExitCode=0`, 19/19 DLL SHA 일치·새 경로 로드 확인·혼입 0건, Smoke A/B·`KI-026`·`seek_trace` 7/7·C1·C2·`KI-022`·C3·D2 6/6 종료 PASS, C8 HEVC HOLD 유지, 실제 `%LOCALAPPDATA%`·기존 `p1-3` 폴더 0변경).
- **참고·원인 분석 명시:**
  - 직전 검수 D1 참고사항(P1-2 125% DPI UIA 좌표 0px 종결의 결정 주체=총괄 봇, 근거=기존 개인 캡처 금지 원칙): 직전 커밋 `3f816d75`에 명시 완료.
  - P1-3 리사이즈 `Visible=False` 원인 분석(총괄에 따름): 회귀 아님, 기존 WPF `HwndHost` 동작이며 코드 수정 불필요.
- 이 기록 커밋은 로컬 전용(push 금지). `bec2e3da..HEAD`(2커밋: `3f816d75` + 본 커밋)를 검수 봇에 push 전 검수 상정하며, 검수 PASS 및 총괄 승인 전까지 push 대기.

### 2026-12-24 18:40 KST — `bec2e3da..7691d70e` 검수 결과(`CONDITIONAL PASS`) 반영 append-only 정정(D1~D4 보완)
- **검수 보고서:** `/workspace/evidence/criteria/DOCS_PUSH_review_7691d70_20261224.txt` (`1cf4961a6d6a9766cb8800fd7542ad395fc6a690e7bffb9c4587de72ca258156`, SUMS `/workspace/evidence/criteria/DOCS_PUSH_review_7691d70_20261224.SHA256SUMS` `d39fa1754dbdc4232d47dec5dbd4743eb5d3608d6d55cf213c88a1f2310589fb`, 판정 `CONDITIONAL PASS`, Medium 2건 D1·D2 / Info 2건 D3·D4, 민감정보 신규 유입 0건).
- **D1 정정 (`7691d70e` 제목·커밋 메시지 표현 정정):** `7691d70e` 제목·커밋 메시지의 `"FFmpeg n7.1.6 번들 FULL PASS"` 표현은 원문에 없는 요약 표현이므로 정정한다. 원문 기준 실제 상태는 정적·번들 검수 `CONDITIONAL PASS`(`PHASE_B1_FFMPEG716_review_20261224.txt`, Low `B1F-F1` `/workspace` 컨테이너 경로 문자열), CI `NOT RUN`, Windows 실기 QA 전항목 PASS(`17/17` `ExitCode=0`, 단 `C8 HEVC HOLD` 유지)이다.
- **D2 정정 (P1-3 리사이즈 `Visible=False` 판정·근거 구분):** P1-3 Windows 실기 QA 원문은 `"이전 빌드 비교 없음 → 회귀 여부 미판정"` 상태이며, `7691d70e`에 기재한 `"회귀 아님·기존 WPF HwndHost 동작·코드 수정 불필요"`는 총괄 봇 지시에 따른 안내 사항일 뿐 독립 원인 분석 근거 파일은 `UNRECEIVED`(미수신) 상태이다. 근거 파일 수신 전까지 회귀 여부 단정을 유보한다.
- **D3 보완 (P1-2 125% DPI UIA 0px 종결 구분):** `3f816d75`의 D1 출처 보완(결정 주체 총괄 봇·근거 개인 캡처 금지 원칙)은 UIA 좌표 0px 종결 기준에 관한 기록이며, 125% DPI 실제 시각 확인과는 별개이다.
- **D4 보완 (라이선스 잔여 항목 및 HOLD 재확인):** `docs/phase-b1-license-20261224`(`143b8053`) 검수 보고서(`PHASE_B1_LICENSE_review_143b805_20261224.txt`) 기준 `B1L-F1`(Low, U1 원문 결정 `UNRECEIVED`·총괄 확인)과 잔여 항목(`L2·L3·L4·L6·L7·L8·L9` open/pending)이 미종결 상태이며, `C8 HEVC HOLD`가 유지된다.
- **상태:** 로컬 append-only 정정 커밋 반영 완료(push 미실행). `bec2e3da..HEAD`(3커밋) 재검수 PASS 및 총괄 승인 후 1회 explicit-refspec 일반 push(`--no-tags`, no force) 예정.

### 2026-12-24 18:41 KST — `docs/phase-b1-license-20261224` 증분 커밋 `b6f4888d` 검수 PASS·원격 push 반영 및 D1·D2 보완 구체화
- **라이선스 문서 증분 커밋 (`docs/phase-b1-license-20261224`):**
  - 원격 `ls-remote` 직접 확인: `refs/heads/docs/phase-b1-license-20261224` = `b6f4888dd1574589fbf12533a6de33003f0a8ff8` (`143b8053..b6f4888d`, 1커밋, `THIRD_PARTY_NOTICES.md` `+80/-28`, `LICENSE`·`src/` 무변경).
  - 내용: `THIRD_PARTY_NOTICES.md` Section 5.3에 FFmpeg `n7.1.6` 번들 19종 DLL SHA-256(재빌드 7 + 승계 12) 반영.
  - 독립 검수 보고서: `/workspace/evidence/criteria/PHASE_B1_LICENSE_review_b6f4888_20261224.txt` (`399d0e3df0395b37aa437ead01e299fc39fe4b77f1ecaa5a62d919d615da015d`, SUMS `/workspace/evidence/criteria/PHASE_B1_LICENSE_review_b6f4888_20261224.SHA256SUMS` `3e3004c29efd52c652cbcf89ace26153c5e5c1f91eb9f6e756d494ec45af668e`, `sha256sum -c` OK) — 증분 내용 검수 **PASS**(신규 Finding 0건, 19/19 DLL SHA 일치, CI `NOT RUN`).
  - 비고(원문 그대로 유지): 본 PASS는 증분 내용 검수이며 License Gate 통과를 의미하지 않음(`B1L-F1` 미재확인, `L2~L9` open/pending, `licenses/` 전문 미포함, MinGW 런타임 3종 라이선스 open 유지).
- **D1·D2 보완 구체화 (총괄 `ask-73fv54` 반영):**
  - D1: FFmpeg `n7.1.6` 번들 판정은 독립 바이너리·라이선스 검수 `CONDITIONAL PASS`(정적·CVE·LGPL 충족, Low `B1F-F1`, CI `NOT RUN`)와 Windows Release/x64 `--data-dir` 실기 QA `PASS`(`17/17` `ExitCode=0`, `C8 HEVC HOLD` 유지)로 구분 기재.
  - D2: P1-3 리사이즈 `Visible=False` 실기 QA 증거 원문은 `회귀 여부 미판정`이며, 통합·디버그 봇의 WPF `HwndHost` 비동기 가시성 동기화 원인 분석은 봇 간 분석 보고(별도 Windows 재현 증거 파일 미보존·`UNRECEIVED`)임을 명시(총괄에 따름).
- **상태:** 로컬 append-only 커밋 반영 완료(push 미실행). `bec2e3da..HEAD`(4커밋) 검수 PASS 및 총괄 승인 대기.

### 2026-12-24 20:30 KST — 사용량 30% 임계 통과(잔여 28.2%) 및 직전 SoT push(`603dad44`) 기록
- **사용량 관측 (운영·연속성 관제실, 사용량 감시 봇에 따름):** `2026-12-24 20:30 KST` 기준 Grok Bot 잔여 사용량 **28.2%** — **30% 임계 구간 통과**(직전 50% 임계 `18:27 KST` 잔여 48.9%).
- **운영 방침 (총괄 봇에 따름):** 잔여 10%(사용량 90%) 도달 시에만 안전 중단(SAFE STOP). 현재 SAFE STOP 미발동 상태이며 10% 임계 감시 지속(리셋 예정 `2026-12-30 21:49 KST`).
- **직전 SoT 원격 push 완료 근거:** `2026-12-24 18:44:05 KST` 단일 explicit-refspec 일반 push(`--no-tags`, no force, C7v2 훅 통과)로 `docs/sec-builds-20261110` 원격 `bec2e3daa4c53597311718225ba6cec72a1938ee` → `603dad44434ea6dd329bb6145286298251c61519` 동기화 완료(`ls-remote` 일치, 검수 보고서 `/workspace/evidence/criteria/DOCS_PUSH_review_603dad4_20261224.txt` `ca9ea1225540bcbbc1b96a1e86be78fba691a4226fa7cb5dab9ac430c09db87e` `PASS`, SUMS `b8a3b940f22d31a9e344afbb025559b05ca54f19edba3d8d70b64bec3713e15e`).
- **상태:** 로컬 append-only 커밋 완료(push 미실행). 다음 검수·승인 묶음에 포함 예정.

### 2026-12-24 21:32 KST — Phase C 완료(C-1·C-3·C-2) 공식 기록 (로컬 append-only, push 대기)
- **공통 설계·스펙 및 불변 확인:**
  - 설계·스펙: `/workspace/shared-handoff/SAA13-12a07cd-PHASE-C-DESIGN-20261224.md` (`8bb1a3eec64ce3d9b129f207c92926df34ddeff6ee2a4638303bdfe09289dd64`), `/workspace/shared-handoff/UIUX-PHASE-C-SPEC-20261224.md` (`7c1a52a8cdc2fc2bf4ddc3cddd618df20350862c5cb34443b2f9f89107762d44`).
  - 불변 검증: `IPlaybackEngine.cs` (`5b60ac6418a14188701333b36013fea76ce8a596f05735c2f3f893b752bfc3e7`, 변경 0줄) 및 **C8 HEVC HOLD**(`HwdecCodecs = "h264,vc1,vp8,vp9,av1,prores"`) 전 구간 무변경(검수 보고서 기준). `origin/main` = `e3bc66964bacc76f5d953285ab8ce2b977ecf103` 무변경(`ls-remote` 직접 확인).
- **Phase C-1 (`feat/phase-c1-ui-motion-20261224`):**
  - 원격 `ls-remote` 일치: `e8640c3f037a4b048ef49d8e00cb404d78275277`.
  - 독립 검수: `/workspace/evidence/criteria/PHASE_C1_rereview_e8640c3_20261224.txt` (`9aecb3ad76b73c973a6dad5af4cf4d0ee282b16f7613c47352a1ba09af9b9f99`, SUMS `9c18c49a462e878a1cf5d17f80bbe93bcd460a02334a6a206c02958509bba96f`, `sha256sum -c` OK) — **CONDITIONAL PASS** (차단 0, Low: 신규 `PC1-F5` 및 기존 `PC1-F2`·`PC1-F3` 잔존, CI `NOT RUN`, WPF Linux smoke `NOT RUN`).
  - Windows 빌드: `/workspace/evidence/phase-c1-ui-e8640c3-build-20261224/SHA256SUMS.txt` (`cfccd183feed5c0c9f5bccac3ab9d2d56bfd1b682d704c1550448b1769ca8067`, 9/9 OK) — Release **351/351** · DIAG **407/407**, 0 warnings.
  - Windows `--data-dir` 실기 QA: `/workspace/evidence/phase-c1-ui-e8640c3-qa-20261224/qa-evidence/PHASE_C1_UI_E8640C3_QA_REPORT.txt` (`486e9021c431d80174282549e320b95b50792f81466e8ee649c60992c5d3134a`, SUMS `3a7ab41fa79de2f9824535754ae1904920e2c2c187d2541be4cc5f12961d32fe` 212/212 OK, zip `6616dc7eeb6860659c2861b375731b139ae98a22640233367bcf671abaec7cef`) — **PASS** (자동 검증 항목 전부 PASS, FAIL 0건; 시각/입력 의존 항목 `MANUAL_REQUIRED`; 이전 FAIL-1·FAIL-2 해소).
- **Phase C-3 (`feat/phase-c3-audio-20261224`):**
  - 설계: `/workspace/shared-handoff/SAA14-e8640c3-PHASE-C3-AUDIO-SPEC-20261224.md` (`42304a28e4e6a7ae24ed47814164c45d299a408daa76a0cc00cbe750065a1b2d`).
  - 원격 `ls-remote` 일치: `ec5ba4e4c07aaea4154503997c5ece58afff29af`.
  - 독립 검수: `/workspace/evidence/criteria/PHASE_C3_review_ec5ba4e_20261224.txt` (`3c16a48ec85ae237dc6f374afa1967a35ae0a5c753b98cb744abd3c99bd1ce60`, SUMS `13411d1cf8955ab76f614fcddf31b45f99808a56f7ba1a40a81842d9eca82863`, `sha256sum -c` OK) — **CONDITIONAL PASS** (차단 0, Low 3건 `PC3-F1`·`PC3-F2`·`PC3-F3`, CI `NOT RUN`, WPF Linux smoke `NOT RUN`).
  - Windows 빌드: `/workspace/evidence/phase-c3-audio-ec5ba4e-build-20261224/SHA256SUMS.txt` (`6c18888cb7a2beaf933f3302eb24c8d00a62fc10c527084f0fa670576ea98c43`, 9/9 OK) — Release **427/427** · DIAG **483/483**, 0 warnings.
  - Windows `--data-dir` 실기 QA: `/workspace/evidence/phase-c3-audio-ec5ba4e-qa-20261224/qa-evidence/PHASE_C3_AUDIO_EC5BA4E_QA_REPORT.txt` (`50636ece6c3578f81decf10982b52dd0c6dee268648846e9113ddd28996b66b4`, SUMS `e95b8f482c3963bc119e92e9f2e90c14b609b0ea934b1366cc39593a92872a3e` 263/263 OK, zip `b1f8650e3d24297cb11508ff7effac0ab5404a92a9ffa83f2c92d4f79bc9ce8e`) — **PASS** (자동 검증 항목 전부 PASS, FAIL 0건; GUI/청감 항목 `MANUAL_REQUIRED`).
- **Phase C-2 (`feat/phase-c2-hdr-20261224`):**
  - 설계: `/workspace/shared-handoff/SAA15-ec5ba4e-PHASE-C2-HDR-SPEC-20261224.md` (`f24b2c1ca666999fd1cc8aa758e215ee4ab4748e140829fc59179507bdf2d19b`).
  - 원격 `ls-remote` 일치: `c5d0687715c50f13ec4fa96f7acb1c04a6592e79`.
  - 독립 재검수: `/workspace/evidence/phase-c2/PHASE_C2_rereview_c5d0687_20261224.txt` (`ac65d1b354a417ac5e5efff8de2c4a600e11d96ccdef707c4ac9c69a0ff4f5ab`, SUMS `847ff2c03f508fc46f5b987f87b29c9380422c9d14c971c7e472a0efe9647111`, `sha256sum -c` OK) — **CONDITIONAL PASS** (`PC2-F1`~`PC2-F3` 해소, 신규 Low 1건 `PC2-F4`, Medium/High/Critical 0건, CI `NOT RUN`, WPF Linux smoke `NOT RUN`).
  - Windows 빌드: `/workspace/evidence/phase-c2-hdr-c5d0687-build-20261224/SHA256SUMS.txt` (`acd5cc3a5cf050a81c11813227c92acbfc492414de2a6cbcb97412bada80019d`, 9/9 OK) — Release **525/525** · DIAG **581/581**, 0 warnings.
  - Windows `--data-dir` 실기 QA: `/workspace/evidence/phase-c2-hdr-c5d0687-qa-20261224/PHASE_C2_HDR_C5D0687_QA_REPORT.txt` (`9b924cd5c419e5940637f6f9f74d4066d4370e89973bac3760d08992f7f10e38`, SUMS `b6c5024a39debc1e88c6f4d23e1b066835da115c20f0ebefdf1ed11ef0019482` 556/556 OK) — **조건부 PASS** (10-bit PQ HDR10 합성 클립 포함 기능 항목 FAIL 0건; 단서 2건: 직접 libmpv 프로브 `"invalid-curve"` 거부 시 기대값 `rc=-11` 대신 `rc=-9`/`-7`/`-12` 반환(기존 값 `clip` 유지), 빌드 `SHA256SUMS.txt` 43항목 중 `33 OK / 0 BAD / 10 MISSING` — 빌드 폴더에 없는 `src-c5d0687.zip`·`logs\*` 8개·미접근 `tmp\native-n716.zip`, `app\` 32개 파일 전후 `diff=0`; 참고: `d1-switch` 5번째 전환은 종료 직전 `seek_trace` 미기록, 기록된 resume 1 + switch 4 모두 단조).
- **최신 검증 Windows 실행 파일 및 UI 스샷:**
  - 실행 파일: `C:\Users\<사용자>\dmp-test\phase-c2-hdr-c5d0687-20261224\app\DesktopMediaPlayer.Shell.exe` — `DesktopMediaPlayer.Shell.exe` (`10b901a6973b730107719d1f544aacc4d5eba617b45581dafe9b1d5323a2fb0d`), `DesktopMediaPlayer.Shell.dll` (`9af773b57800f0a571b97a21adba23347e070d825e0c352e9e4ba63a6c785387`), FFmpeg `n7.1.6` 네이티브 DLL 19/19 일치.
  - UI 기본 스샷: `/workspace/evidence/phase-c-screenshots/SHA256SUMS.txt` (`22595b762d1234a2c3e71af04541950b49c37effd5ad19e662f0ca7f5540ef2c`, 2/2 OK) — `lumen-phase-c-idle.png` (`f6ca8a567817656bd4871abaa22b62bd2379caf29015f14c4c9ec537de77851a`), `lumen-phase-c-playback.png` (`b84c560fd02559af336dd529a4207ac63fb98624c555b938a77fda582172ca31`).
- **상태:** 로컬 append-only 커밋 반영 완료(push 미실행). `603dad44..HEAD`(2커밋) 검수 PASS 및 총괄 승인 후 1회 explicit-refspec 일반 push(`--no-tags`, no force) 예정.

### 2026-12-24 21:35 KST — `603dad44..d5ec54af` 검수 결과(`CONDITIONAL PASS`) 반영 append-only 정정(D1·D2 보완)
- **검수 보고서:** `/workspace/evidence/criteria/DOCS_PUSH_review_d5ec54a_20261224.txt` (`3ef49936ce0cc220e1982e18a4849e0b1cef068e1770bb038108042c12dd7585`, SUMS `/workspace/evidence/criteria/DOCS_PUSH_review_d5ec54a_20261224.SHA256SUMS` `a25f2c77f62aa03e03848945c2ab88475f0aebecdd55cc19f18f3390938c1c8d`, `sha256sum -c` OK; 판정 `CONDITIONAL PASS`, Medium 1건 D1 / Low 1건 D2, 민감정보·경로 위생 PASS).
- **D1 정정 (`d5ec54af` 제목·커밋 메시지 표현 정정):** `d5ec54af` 제목·커밋 메시지의 `"Phase C 완료(C-1·C-3·C-2)"` 표현은 과장 표현이므로 정정한다. 실제 원문 기준 상태는 Phase C 3개 기능 브랜치(C-1 `e8640c3f`, C-3 `ec5ba4e4`, C-2 `c5d06877`)에 대한 **독립 검수 모두 `CONDITIONAL PASS`**(잔여 Low Finding 존재, CI `NOT RUN`), **C-1·C-3 Windows 실기 QA 자동 검증 `PASS`**(시각/입력·GUI/청감 항목 `MANUAL_REQUIRED`), **C-2 Windows 실기 QA `조건부 PASS`**(기능 FAIL 0건, 단서 2건) 및 각 기능 브랜치 원격 push 상태이다.
- **D2 보완 (미종결·미검증 항목 명시):** 본 시점 기준 다음 항목이 미종결/미검증 상태로 유지된다 — (1) `WPF Linux smoke (exit 150) NOT RUN`, (2) C-2 `Visual Gate NOT TESTED`, (3) `License Gate` 미충족(`L2`~`L9` open/pending, `licenses/` 전문 미포함, MinGW 런타임 3종 open, `B1L-F1` 유지), (4) Phase C 기능 브랜치 `origin/main` (`e3bc66964bacc76f5d953285ab8ce2b977ecf103`) 미머지, (5) `C8 HEVC HOLD` 유지.
- **상태:** 로컬 append-only 정정 커밋 반영 완료(push 미실행). `603dad44..HEAD`(3커밋) 재검수 PASS 및 총괄 승인 후 1회 explicit-refspec 일반 push(`--no-tags`, no force) 예정.

### 2026-12-25 10:29 KST — 사용량 10% 임계 통과(잔여 9.9%) · SAFE STOP 기준 도달 및 직전 SoT push(`19f61c67`) 기록
- **사용량 관측 (운영·연속성 관제실, 사용량 감시 봇에 따름):** `2026-12-25 10:29 KST` 기준 Grok Bot 잔여 사용량 **9.9%** — **10% 임계 구간 통과, SAFE STOP 기준 도달(총괄 선언 대기)** (리셋 예정 `2026-12-30 21:49 KST`).
- **직전 SoT 원격 push 완료 근거:** `2026-12-24 21:37:50 KST` 단일 explicit-refspec 일반 push(`--no-tags`, no force, C7v2 훅 통과)로 `docs/sec-builds-20261110` 원격 `603dad44434ea6dd329bb6145286298251c61519` → `19f61c67924585a23e63ceeb961381ec00e36f5a` 동기화 완료(`ls-remote` 일치, 검수 보고서 `/workspace/evidence/criteria/DOCS_PUSH_review_19f61c6_20261224.txt` `3bc11cfdc21901fbdb99185bb8f3bf0c9a15ac0bb9b91b26a9e58dec10ae34bb` `PASS`, SUMS `3606dde8e421369a14dad701128f1d9d0588a92abbb88845e8b9b619778623db`).
- **상태:** 로컬 append-only 체크포인트 커밋 완료(push 미실행). 총괄 봇 SAFE STOP 공식 선언 및 후속 지시 대기.

### 2026-12-30 22:03 KST — `USAGE-HALT-20261224-2249` 해제·재개 선언 및 기술조사 Radar 상태 최소 갱신
- **HALT 경과 (총괄 봇에 따름):** `USAGE-HALT-20261224-2249`는 `2026-12-24 22:49 KST` 기준 전 작업 중단·자동 감시 루틴 일시 중지·서브PC 락 반납으로 발동되었고, `2026-12-25 10:29 KST` 잔여 9.9% 시점에 공식 유지·확정되었다. 비서 로컬 체크포인트 `ea3d045a099685b7aacc40851d021b74802f3e98`는 유지·확정 선언 직전에 생성되었으며 이후 HALT 기간 중 추가 커밋은 없다.
- **회복 (사용량 감시 봇에 따름):** `2026-12-30 22:02 KST` 잔여 **100%** — 주간 한도 초기화 확인.
- **해제·재개 (총괄 봇에 따름):** `2026-12-30 22:02 KST` `USAGE-HALT-20261224-2249` 해제 및 재개 선언. 작업 인계 감시 루틴과 GitHub Issue 감시 루틴 재가동.
- **재개 순서 (총괄 봇에 따름):**
  1. 1순위: 사용자 v2.0 전면 재설계 명세서 정밀 분석 — 수석 엔지니어 봇(아키텍처 갭·`main` 병합 경로), UI·UX 봇(Optical Quiet 스펙), 기술조사 봇(지정 오픈소스·라이선스) 병렬 배정.
  2. 코드 작업은 위 분석으로 Design Gate를 다시 잠근 뒤 시작.
  - 명세서 원문 및 각 봇 분석 산출물: `UNRECEIVED`.
- **기술조사 Radar 상태 (총괄 봇에 따름, 원문 증거 `UNRECEIVED`):** 마지막 성공 `2026-12-29 10:18 KST`, 다음 예정 `2027-01-01 10:09 KST`, 중요 변경 없음.
- **원격 상태:** `docs/sec-builds-20261110` 원격 `19f61c67924585a23e63ceeb961381ec00e36f5a` (`2026-12-30 22:03 KST` `ls-remote` 직접 확인). 로컬 `ea3d045a` 및 본 커밋은 push 미실행 — 검수 PASS 및 총괄 승인 후 단일 explicit-refspec 일반 push(`--no-tags`, no force) 예정.

### 2026-12-30 22:08 KST — `19f61c67..5cbd49bb` 검수 결과(`CONDITIONAL PASS`) 반영 append-only 정정(D1·D2)
- **검수 보고서:** `/workspace/evidence/criteria/DOCS_PUSH_review_5cbd49b_20261230.txt` (`769e1222d555618a9f4f9da703f3cb09082d735e05a1b34b706988fec6783dd6`, SUMS `/workspace/evidence/criteria/DOCS_PUSH_review_5cbd49b_20261230.SHA256SUMS` `ce175c4b9aa57da72d6334c824f0e7b81b9d1c8248045b85c48387abbb966938`, `sha256sum -c` OK; 판정 `CONDITIONAL PASS`, Low 2건 D1·D2 / Info 1건 D3).
- **D1 정정 (v2.0 명세서 원문 수신 상태):** `5cbd49bb`의 "명세서 원문 및 각 봇 분석 산출물: `UNRECEIVED`" 중 명세서 원문 부분을 정정한다. 원문은 `/workspace/shared-handoff/USER-UIUX-REVIEW-20261224-2334.md` (`c77938a6187cb9766aac5c317d8f75e31d76855f9b0d6506c7ec7f8d4a7fe1d8`, 31227바이트, 파일 시각 `2026-12-24 23:34:23 KST`, 비서 직접 실측)로 존재한다. `UNRECEIVED`는 수석 엔지니어 봇·UI·UX 봇·기술조사 봇의 분석 산출물에만 해당한다.
- **D2 정정 (`ea3d045a` 생성 시점):** `5cbd49bb`의 "`ea3d045a`는 유지·확정 선언 직전에 생성" 표현을 정정한다. `ea3d045a` 커밋 시각은 `2026-12-25 10:29:42 KST`(비서 실측)이며, 총괄 봇의 HALT 유지·확정 선언 시각은 `10:29:34 KST`(검수 봇 실측에 따름)로 선언 **8초 후** 생성되었다. 해당 커밋은 선언 메시지 수신 전 시작한 체크포인트 기록이며 내용은 사용량 관측·직전 push 기록에 한정된다.
- **D3 (Info, 정정 불요):** 2026-12-24 20:30 KST 기록의 "잔여 10% 도달 시에만 안전 중단" 방침과 달리 실제 HALT는 `2026-12-24 22:49 KST`(총괄 봇에 따름)에 시작되었음을 참고로 남긴다.
- **상태:** 로컬 append-only 정정 커밋(push 미실행). `19f61c67..HEAD`(3커밋) 재검수 PASS 및 총괄 승인 후 push 예정.

### 2026-12-30 23:52 KST — `main` 병합·push, v1.0 중간 출시 결정, 미사용 회의실 정리 결정 기록
- **1. `main` 병합 및 push**
  - 원격 `main` 변경: `e3bc66964bacc76f5d953285ab8ce2b977ecf103` → `7f7e497d507d4dcff6dcb520aaa937ee0451df7d` (`2026-12-30 23:51 KST` 비서 `ls-remote` 직접 확인, `e3bc6696`은 `7f7e497d`의 조상 → Fast-Forward 관계 확인, 누적 131파일 `+16875/-738`).
  - push: `2026-12-30 23:49:42~45 KST` 통합·디버그 봇이 일반 FF push 1회 실행(`--no-tags`, 단일 refspec, C7v2 훅 적용) (총괄 봇에 따름).
  - 병합 2건(비서 직접 확인, 신원 모두 허용 noreply):
    - 병합 1: `a02b526291a3c0ca8644af238eec76d1666b26ad` (부모 `e3bc6696` + `c5d0687715c50f13ec4fa96f7acb1c04a6592e79`, `--no-ff`, P0→P1-3·C-1·C-3·C-2 포함, 커밋 시각 `23:35:45 KST`)
    - 병합 2: `7f7e497d507d4dcff6dcb520aaa937ee0451df7d` (부모 `a02b5262` + `d2e4a07b1c7a4109fa9d230f98b457440f70c2cd` = 원격 `docs/phase-b1-license-20261224` 현재 tip, `--no-ff`, MIT `LICENSE`·`THIRD_PARTY_NOTICES.md`·`licenses/`, 커밋 시각 `23:35:54 KST`)
  - 검수 근거: `/workspace/evidence/main-merge-20261230/MAIN_MERGE_review_7f7e497_20261230.txt` (`4e099ff90fbcd4f077e1fa624ad87243f209aa1045b1688ed661a793b0c0389e`, SUMS `6e8b894e878aad3b6cbfa8acd59fa8ae159660a9bd164a19a85dcc3a18684b65`, `sha256sum -c` OK) — **PASS** (Medium 이상 0건, Low 0건, Info 2건; 박스 기준 독립 빌드·테스트 Release 525/525·DIAG 581/581; GitHub Actions CI `NOT RUN`, WPF Linux smoke `NOT RUN`; 판정은 push/merge 승인 아님).
  - 사용자 승인 (총괄 봇에 따름, 원문 `UNRECEIVED`): `22:33 KST` 병합 승인, `23:34 KST` 라이선스 브랜치 포함, `23:49 KST` 통합·디버그 채팅에서 push 직접 승인.
  - 총괄 봇 `23:5x KST` `ls-remote` 원격 `main` = `7f7e497d` 확인(총괄 봇에 따름) 및 비서 `23:51 KST` 재확인 일치.
  - 유지 사항: C-2 `Visual Gate NOT TESTED`, `C8 HEVC HOLD`, Windows 실기 QA 기준 미충족 항목은 병합으로 해소되지 않음.
- **2. 사용자 결정 (`23:48 KST`, 총괄 봇에 따름, 원문 `UNRECEIVED`)**
  - 다이나믹 사운드 등 무거운 작업(Phase 2·3)은 뒤로 미룬다.
  - `main` 재생기와 Lumen v2 Phase 1(Windows QA 통과 조건)을 v1.0 중간 버전으로 먼저 정식 출시하고, 이후 고도화를 병행한다.
  - 출시 범위 문서: 기획 봇이 `RELEASE-SCOPE-v1.0` 작성 중(`UNRECEIVED`). v1.0은 Windows QA 통과 전까지 출시 확정이 아니다.
- **3. 사용자 결정 (`23:49~23:50 KST`, 총괄 봇에 따름, 원문 `UNRECEIVED`)**
  - 쓰지 않는 회의실은 대화 기록을 보관한 뒤 제거한다. 보관본 작성 진행 중(대상 회의실 목록·보관본 경로·SHA-256 `UNRECEIVED`).
- **직전 검수 Info 반영 (`DOCS_PUSH_review_678e1f3_20261230.txt` `4f37b35d…7741`):**
  - N1: `ea3d045a`를 HALT 유지·확정 선언 수신 전에 시작했다는 설명은 작업 시작 시각을 직접 보여주는 자료가 없어 `UNVERIFIED`로 둔다.
  - N2: `678e1f34` 정정 섹션 제목 `22:08 KST`는 실제 커밋 시각 `2026-12-30 22:07:16 KST`와 다르다(제목 시각은 작성 시각 근사치).
- **기록 위치 참고:** 요청된 `PROJECT-STATUS` 파일은 이 브랜치에 없어 기존 관례대로 `DECISION_LOG-20261105-20261110.md`와 `CONTINUITY-STATUS-NOW.md`에 같은 내용을 기록한다.
- **상태:** 로컬 append-only 커밋(push 미실행). 검수 PASS 후 상시 허용(B)에 따라 단일 explicit-refspec 일반 push 예정.

### 2026-12-30 23:55:02 KST(작성 시각) — `678e1f34..04f43bd1` 검수 결과(`CONDITIONAL PASS`) 반영 append-only 보완
- **검수 보고서:** `/workspace/evidence/criteria/DOCS_PUSH_review_04f43bd_20261230.txt` (`81838373ea737a76c423501ecab2485a1151cd57abefcc97fbd9ee3d6532ab55`, SUMS `b9b306ef32ee739c87069194609f69d15ae624efdcdc19e8982b26930cc83da2`, `sha256sum -c` OK; Low 2건 D1·D2, Info 4건 N1~N4).
- **D1 보완:** 병합 결과물 `main` = `7f7e497d507d4dcff6dcb520aaa937ee0451df7d` 기준 Windows 실기 빌드·실행은 **`NOT TESTED`**이다. 병합 검수의 빌드·테스트(Release 525/525·DIAG 581/581)는 박스(Linux) 기준이며 GitHub Actions CI와 WPF Linux smoke는 `NOT RUN`이다.
- **D2 보완:** `main` push 시각(`2026-12-30 23:49:42~45 KST`)과 실행 주체(통합·디버그 봇)는 총괄 봇·통합·디버그 봇 보고에 따른 것으로 비서는 직접 관측하지 않았으므로 **`UNVERIFIED`**로 표기한다. 비서가 직접 확인한 것은 `23:51 KST` 원격 `main` = `7f7e497d`뿐이다.
- **N1 (Info):** `04f43bd1` 섹션 제목 `23:52 KST`는 실제 커밋 시각 `2026-12-30 23:51:43 KST`와 다르다. 이번 섹션부터 제목에는 작성 시각을 초 단위로 적는다.
- **N2 (Info, 검수 봇 실측에 따름):** `23:49:25 KST` 첫 `main` push 시도는 인증 실패로 끝났고 원격은 바뀌지 않았다. 이후 `23:49:42~45 KST` 시도가 성공했다.
- **N3 (Info):** v1.0 중간 출시 구성(`main` 재생기 + Lumen v2 Phase 1, Windows QA 통과 조건)은 사용자 발언 원문이 아니라 총괄 봇의 정리·기본안에 가까울 수 있다(검수 봇 지적). 사용자 원문은 `UNRECEIVED`이며 출시 범위는 `RELEASE-SCOPE-v1.0` 확정 전까지 미확정이다.
- **N4 (Info, 검수 봇에 따름):** 병합 검수 Finding `MM-F1`(병합 커밋 메시지 유지)은 수용되어 병합 메시지를 바꾸지 않았다.
- **상태:** 로컬 append-only 커밋(push 미실행). `678e1f34..HEAD`(2커밋) 재검수 PASS 후 상시 허용(B)에 따라 단일 explicit-refspec 일반 push 예정.

### 2026-12-30 23:55:44 KST(작성 시각) — 2026-12-30 사용자 원문 보강(`UNRECEIVED` 해소) 및 출처 대조 결과
- **근거:** 총괄 봇 보강 요청(`ask-5n5u3i`)을 받고 비서가 총괄 봇 1:1 transcript와 통합·디버그 봇 1:1 transcript를 직접 읽어 대조했다. 카드 ID(`t953s3502`, `t959s3520`)는 총괄 봇에 따름이며 비서가 ID 자체는 확인하지 못했다.
- **22:33 KST `c5d06877` 병합 승인 (확인):** 총괄 봇이 `22:24:10 KST`에 올린 결정 카드 "v2.0 진행에 필요한 결정 3가지"의 응답값에 "c5d06877을 지금 main에 --no-ff로 병합해줘", "HEVC 보류는 유지하고 2단계 기준은 AV1·VP9 10-bit HDR로 대신 검증해줘"가 원문 그대로 있다. 세 번째 응답 "Blood는 Blood UI 계열 UI 키트야"는 검색 결과가 잘려 비서가 끝까지 확인하지 못했다(`UNVERIFIED`). 응답 시각은 `22:32:08`~`22:33:26 KST` 사이이며, 총괄 봇이 `22:33:26 KST`에 수령을 알렸다.
- **라이선스 브랜치 포함 승인 (출처 차이 있음):** 실제 카드는 총괄 봇이 `22:39:02 KST`에 올린 질문 "이번 병합에 라이선스 브랜치도 함께 넣을까요?"이며 사용자 응답은 **"함께 병합"**이다. 총괄 봇이 전한 "라이선스 브랜치(d2e4a07b)도 이번 main 병합에 함께 넣어줘"는 사용자 원문이 아니라 총괄 봇의 풀어 쓴 문장이다. 총괄 봇은 `23:34:24 KST`에 이 승인을 반영했으며, 응답 시각 자체는 `22:39:02`~`23:34:24 KST` 사이로만 확인된다.
- **23:48 KST 사용자 원문 (확인, `23:48:13 KST`):** "일단 무거운 작업이면서 우선순위에서 떨어지는 그런 작업 사항들 있지 예를들어 다이나믹 사운드등등등 이런건 뒤로 밀어두고 너가 말한대로 중간버전을 먼저 정식출시하는 걸 목표로 하고 그 뒤에 플레이어를 더 고도화시키고 개발하면서 같이 진행하는 편이 좋을 것 같다"
  - v1.0 구성(`main` + Lumen v2 Phase 1, Windows QA 통과 조건, Phase 2·3 이후)은 원문의 "너가 말한대로"에 해당하는 **총괄 봇 기본안**이다(`23:48:27 KST` 총괄→기획 지시). 사용자가 구성 항목을 직접 열거한 것은 아니다.
- **23:49 KST 사용자 원문 (확인, `23:49:53 KST`):** "회의실도 사용안하는 건 그냥 제거해줘 어차피 사용량 때문에 너가 사용안한다고 했으니깐"
- **23:50 KST 사용자 원문 (확인, `23:50:14 KST`):** "대화 기록도 고려해서"
  - 총괄 봇은 `23:54:55 KST` 기준 회의실 5곳의 대화 기록을 보관본으로 받는 중이다(총괄 봇에 따름). 보관본 경로·SHA-256은 `UNRECEIVED`.
- **23:49 KST `main` push 승인 (출처 차이 있음):** 통합·디버그 봇이 `23:46:12 KST`에 자기 채팅에서 올린 질문 "검수를 통과한 7f7e497d를 원격 main에 일반 push로 1회 올릴까요?"에 사용자가 **"승인, main에 push"**로 응답했다. 통합·디버그 봇은 `23:49:16 KST`에 승인 수령을 알렸다. 통합·디버그 봇 보고의 "7f7e497d를 main에 일반 push 1회 승인합니다"는 사용자 원문이 아니라 카드 내용을 풀어 쓴 문장이다.
- **push 시각·주체 (`UNVERIFIED` 일부 해소):** 통합·디버그 봇이 `23:49:57 KST` 자기 채팅에 "원격 main이 e3bc6696에서 7f7e497d로 올라갔어요. 일반 push 1회(23:49 KST)"라고 남겼고, 첫 시도는 박스 git 인증 경로 오류로 원격에 닿기 전에 실패했다고 기록했다. 실행 주체가 통합·디버그 봇인 것은 transcript로 확인된다. 초 단위 시각(`23:49:42~45 KST`)은 비서가 직접 관측하지 않아 `UNVERIFIED`로 유지한다.
- **상태:** 로컬 append-only 커밋(push 미실행). `678e1f34..HEAD`(3커밋) 검수 PASS 후 상시 허용(B)에 따라 단일 explicit-refspec 일반 push 예정.

### 2026-12-31 00:32:14 KST(작성 시각) — 사용량 50% 통과, 회의실 보관·정리, v1.0 출시 결정 6건, 직전 검수 Info R1·R2·R4 반영
- **사용량 (운영·연속성 관제실, 사용량 감시 봇에 따름):** `2026-12-31 00:31 KST` 잔여 **32.6%** — 50% 임계 통과. `2026-12-30 22:31 KST` 잔여 90.8%에서 2시간 만에 58%p 감소(급소모). SAFE STOP 미발동.
- **직전 SoT push:** `2026-12-30 23:59:36 KST` 단일 explicit-refspec 일반 push(`--no-tags`, no force)로 원격 `678e1f342bbeeae9d149e145d9e489a7d568740b` → `5c063a57bf9410cac359ebdc9b0eb72b273df6f5` (`ls-remote` 전·후 확인). 검수 근거 `/workspace/evidence/criteria/DOCS_PUSH_review_5c063a5_20261230.txt` (`a50a5f3161fac7ec4ff6d88f9b0f872786713832b1998a43b4818c77dd979cf0`, PASS, SUMS `b42d41c1c7dcbcc5332e16feaf86168b81d46f9321fa8bbab9662939102a9fbb`).
- **회의실 대화 기록 보관본 (`UNRECEIVED` 해소):**
  - 경로: `/workspace/archive/meeting-rooms-20261230/` (박스 로컬 전용, SoT 저장소 밖). 보관 완료 `2026-12-30 23:55:43 KST`(검수 봇에 따름), 파일 시각 `23:53 KST`(비서 실측).
  - SHA-256 (비서 직접 실측, `SHA256SUMS.txt` `cd78ccea9a20af64722233ad0fecfba962c98b2c7e3b8c8e5b55da549b18b8bc` `sha256sum -c` 6/6 OK):
    - `INDEX.md` `006edbc3e632b4d048b8e0b66d9e67ceaf2ee1ae87782b8fc2fd9c60ae056c25`
    - `planning-design.md` `eb64c56af4eae484425630ffdc97bd90b49c96f0690d6a15d63e0ce0dd0976d0`
    - `development-integration.md` `34572f2c00066e3c127285a46147e407b274dde7a0b3560e65c54e5da5121964`
    - `verification-quality.md` `6179ccc977dd5194f447bd9c3ba0b1d4964bb9c97b7b93206300888e1c0bde97`
    - `release.md` `64214eca0063788da8c503c18b0b421eebaa0ce4291990270a336ccaca3012a7`
    - `operations-continuity.md` `66e3698dd9ef5d021307e39b86008f7a227449b27328a5b4d96cf95d553ea389`
  - 메시지 수 총 3,571건(총괄 봇에 따름, `UNVERIFIED`).
  - **공개 금지:** 보관본에 실제 개인 경로 56건과 미디어 폴더 경로 2건이 들어 있다(총괄 봇에 따름). 내용은 공개 저장소에 올리지 않으며 SoT에는 경로와 SHA-256만 기록한다.
- **회의실 정리 조치 (`2026-12-30 23:5x KST`, 총괄 봇에 따름, `UNVERIFIED`):** 기획·설계, 개발·통합, 검증·품질 회의실은 총괄 봇만 남기고 나머지 멤버를 제거했다. 운영·연속성 관제실은 사용 중이라 유지한다. 릴리스 회의실은 총괄 봇이 멤버가 아니어서 변경하지 못했다(미조치). 이후 Gate·RC·릴리스 판단은 1:1로 진행한다.
- **v1.0 출시 결정 6건 (`2026-12-31 00:21 KST`, 총괄 1:1 카드 `t997s3633`, 총괄 봇에 따름 — 비서 transcript 대조 `UNVERIFIED`):** 사용자 선택 원문으로 전달된 내용
  1. "서명 없는 zip (SmartScreen 경고 감수)"
  2. "GitHub 릴리스에 소스 패키지 같이 첨부"
  3. "위험을 인지했다고 기록하고 배포"
  4. "v1.0은 수동 다운로드, 자동 업데이트는 나중에"
  5. "Windows 11만 (Win10은 실기 확인 후 추가)"
  6. "수 시간 반복 재생·전환 시험으로 대체"
  - **총괄 결정:** 대체 시험은 4시간으로 한다. 무서명 배포본의 SHA-256을 공개한다. R-9(코드 서명)는 v1.0 범위에서 제외한다.
  - **위험 인지 기록:** 사용자는 무서명 배포로 Windows SmartScreen 경고가 표시되는 위험을 인지하고 배포를 선택했다(위 3번, 총괄 봇에 따름).
  - v1.0은 아직 출시 확정이 아니다. Windows 11 실기 QA, 4시간 반복 재생·전환 시험, `RELEASE-SCOPE-v1.0`(`UNRECEIVED`) 확정이 남아 있다.
- **직전 검수 Info 반영 (`DOCS_PUSH_review_5c063a5_20261230.txt`):**
  - R1: `b3bfb6e1`의 N2 "검수 봇 실측에 따름"을 "검수 봇이 통합·디버그 보고로 확인"으로 정정한다. 사실 자체(`23:49:25 KST` 첫 시도 인증 실패, 원격 무변경)는 같다.
  - R2: `5c063a57`의 `23:49:57 KST` 통합·디버그 인용은 백틱이 빠지고 중간에서 끊긴 발췌다. 원문은 "원격 `main`이 `e3bc6696`에서 `7f7e497d`로 올라갔어요. 일반 push 1회(23:49 KST)였고, force push나 태그는 없었고 pre-push 훅도 그대로 적용됐어요."이다.
  - R4: 위 보관본 항목으로 경로·SHA-256 `UNRECEIVED`를 해소했다.
- **상태:** 로컬 append-only 커밋(push 미실행). 검수 PASS 후 상시 허용(B)에 따라 단일 explicit-refspec 일반 push 예정.

### 2026-12-31 00:37:01 KST(작성 시각) — `5c063a57..998fd17c` 검수 결과(`CONDITIONAL PASS`) 반영 append-only 정정
- **검수 보고서:** `/workspace/evidence/criteria/DOCS_PUSH_review_998fd17_20261231.txt` (`92a64b37ba28a6ad035cc81f1ec6179ee016be760f90fc755cea231addc74612`; Low 1건 D1, Info 4건 N1~N4; 판정은 push 승인 아님).
- **D1 정정 (위험 인지 기록 근거):** `998fd17c`의 "위험 인지 기록"이 SmartScreen 경고 위험의 근거로 3번을 든 것은 잘못이다. SmartScreen 경고 감수의 근거는 **1번** "서명 없는 zip (SmartScreen 경고 감수)"이다. 3번 "위험을 인지했다고 기록하고 배포"는 H.264 등 **특허 코덱 위험**에 대한 선택이며(총괄 봇에 따름), 이 선택과 별개로 `C8 HEVC HOLD`는 유지된다.
- **원문 대조 결과 (검수 봇이 총괄 1:1 transcript로 대조):** 카드 `t997s3633`(`2026-12-31 00:21:01 KST`)의 1~5번 응답은 `998fd17c` 기록과 문자 단위로 일치한다. 따라서 1~5번의 `UNVERIFIED` 표기를 해제한다. 6번 "수 시간 반복 재생·전환 시험으로 대체"는 원본 카드 기록이 잘려 앞부분만 일치가 확인되어 **`UNVERIFIED`를 유지**한다(N1). 총괄 결정 3건(4시간 대체 시험, 무서명 배포본 SHA-256 공개, R-9 제외)도 내용이 일치한다.
- **N2 (Info):** `RELEASE-SCOPE-v1.0`에 대해 총괄 봇이 `2026-12-31 00:28:38 KST`에 출시 범위 확정을 알렸다(검수 봇이 확인). 확정 문서 본문·경로·SHA-256은 비서가 받지 못했다(`UNRECEIVED`). v1.0은 Windows 11 실기 QA와 4시간 반복 재생·전환 시험이 남아 여전히 출시 확정이 아니다.
- **N3 (Info) — 코드 서명 계획 (총괄 봇에 따름, 비서 원문 대조 `UNVERIFIED`):** 사용자가 `2026-12-31 00:23 KST`(t1003u)에 "SignPath 가 가장 현실적이네"라고 했다. 이에 따라 v1.0은 무서명으로 배포하고, 출시 후 SignPath Foundation에 신청하며, 서명 빌드는 v1.0.x부터 적용한다.
- **N4 (Info):** 사용량 감소폭은 90.8% → 32.6%로 정확히 **58.2%p**다(`998fd17c`의 "58%p"는 반올림값).
- **상태:** 로컬 append-only 커밋(push 미실행). `998fd17c..HEAD` 범위 재검수 PASS 후 상시 허용(B)에 따라 단일 explicit-refspec 일반 push 예정.

### 2026-12-31 00:37:17 KST(작성 시각) — 총괄 봇 보완 지시(`ask-dfngck`) 반영: 출시 범위 r4, 4시간 시험 기준, 서브PC 시험 규칙
- **D1·N3 처리:** 직전 섹션(`8a6d33a4`)에서 이미 반영했다. SmartScreen 위험의 근거는 1번, 3번은 특허 코덱 위험의 근거로만 남긴다. SignPath 계획은 출시 후 SignPath Foundation에 신청하고 서명 빌드는 v1.0.x부터 적용한다(사용자 발언 `00:23 KST` "SignPath 가 가장 현실적이네", 총괄 봇에 따름).
- **6번 원문:** 총괄 봇이 전달한 원문은 "수 시간 반복 재생·전환 시험으로 대체"이며 `998fd17c` 기록과 같다. 검수 봇의 transcript 대조에서는 원본 카드 기록이 잘려 끝까지 확인되지 않았으므로 `UNVERIFIED`를 유지한다. 검수 봇이 전체 일치를 확인하면 해제한다.
- **N2 반영 — 출시 범위·4시간 시험 기준 (`UNRECEIVED` 해소, SHA-256은 비서가 박스 파일로 직접 실측해 총괄 봇 전달값과 일치 확인):**
  - 출시 범위 최신본 r4: `/workspace/shared-handoff/RELEASE-SCOPE-v1.0-20261231-r4.md` `74e6e6866c10ed8fa60d82ab2f83d285f59eb158e70cedbbc3b268ef336cbfa4`
  - 4시간 시험 기준: `/workspace/shared-handoff/SOAK-4H-CRITERIA-PROPOSAL-v1.0-20261231.md` `66555db100a3417f97cc6cf023b681c3cd4e1f728f4844aae76e4b724d12bfb2`
  - 4시간 시험 기준 추가 문서: `/workspace/shared-handoff/SOAK-4H-CRITERIA-ADDENDUM-v1.0-20261231.md` `7703b9cbf0a5f326f9e09308a7fd60ec4637ffba8ad9d97b23ad025aea2f7c9d`
  - 문서 내용의 확정 여부와 확정 시각은 총괄 봇에 따른다. v1.0은 Windows 11 실기 QA와 4시간 시험 결과가 나오기 전까지 출시 확정이 아니다.
- **추가 규칙 (`2026-12-31 00:31 KST` 사용자 지시, 총괄 봇에 따름, 원문 대조 `UNVERIFIED`):** 서브PC 시험은 보조 모니터에서만 진행한다. 기존 규칙(산출물은 `C:\Users\<사용자>\dmp-test\` 아래에만, 바탕화면 생성 금지, 시스템 음소거·볼륨 변경 금지)은 그대로 유지한다.
- **상태:** 로컬 append-only 커밋(push 미실행). `998fd17c..HEAD`(2커밋) 재검수 PASS 후 상시 허용(B)에 따라 단일 explicit-refspec 일반 push 예정.

### 2026-12-31 01:02:15 KST(작성 시각) — 사용량 20% 통과·병렬 축소 체크포인트, RELEASE-SCOPE r5, `fb76f2b5` 검수, A14-F7 보류, 직전 push 기록
- **사용량 (운영·연속성 관제실, 사용량 감시 봇에 따름):** `2026-12-31 01:01 KST` 잔여 **16.2%** — 20% 임계 통과. 직전 `00:31 KST` 32.6%. SAFE STOP 미발동.
- **총괄 판단 (`00:31 KST` 시점, 총괄 봇에 따름):** 이 속도면 40~50분 안에 안전 중단선(잔여 10%)에 닿는다고 보고 병렬 작업을 줄인다.
  - 계속하는 작업: 검수 `3bdf9a73..fb76f2b5` 검수에 이어 `83c34722` 검수 / 검증 `c8bf1027` Windows QA(2번 모니터에서만) / UI·UX 앱 아이콘 제작.
  - 새로 시작하지 않는 작업(사용량 회복 후 재개): 빌드 R-4 CI 로컬 준비 / 기획 r3 반영 / 성능 soak 기준 문서 / 수석 SignPath 검토.
  - 안전 중단: 사용량 감시 봇이 잔여 20%·12% 도달 시 즉시 보고하고, 12% 보고를 받으면 총괄 봇이 안전 중단을 선언한다.
- **체크포인트 (비서 실측, `2026-12-31 01:02:15 KST`):**
  - 원격 `main` = `7f7e497d507d4dcff6dcb520aaa937ee0451df7d` (`ls-remote`).
  - 원격 `docs/sec-builds-20261110` = `510b47a75ad6c01453997fabefe7bbe3b8a51943` (`ls-remote`). 총괄 봇 요청문의 `5c063a57`는 이 push 이전 값이다.
  - Lumen v2 로컬 작업 저장소 `/workspace/lumen-v2-ci-r4` (모두 로컬 전용, 원격 미반영):
    - `83c347228d731eacf350664f57e7468711201321` — R-2 버전 (검수 중, 총괄 봇이 전한 로컬 HEAD)
    - `666fee022c079bded0a8c4137d068443b3ff05dc` — 아이콘 (검수 중)
    - `07367d90687dde5157966467f875b1c24343e6ae` — CI (검수 보류)
    - `fb76f2b5bbad449c76f88d28baefacd526cfa3c0` (범위 시작 `3bdf9a73332e4f672892971ffbf801a9228c8251`)
  - 커밋 설명·검수 상태는 총괄 봇에 따른다.
- **직전 SoT push:** `2026-12-31 00:41:17 KST` 단일 explicit-refspec 일반 push(`--no-tags`, no force)로 원격 `5c063a57` → `510b47a7`(3커밋 `998fd17c`·`8a6d33a4`·`510b47a7`), `ls-remote` 전·후 확인. 근거 `/workspace/evidence/criteria/DOCS_PUSH_review_510b47a_20261231.txt` (`15779e50c4ed3297ffb22de4391da65afa366719fb6030aaff0fbe2ea5da5425`, PASS). `00:41:07 KST` 첫 시도는 박스 셸 인용 오류로 git 단계에서 끝나 원격에 닿지 않았다.
- **RELEASE-SCOPE r5 등록 (비서 실측):** `/workspace/shared-handoff/RELEASE-SCOPE-v1.0-20261231-r5.md` `270f68cd453c0cd8089168caf7e4e4358c98df796cecb668547433373851cfe5`, 482행. 제출 시각 `00:38:11 KST`(검수 봇에 따름). r4(`74e6e686…cbfa4`)를 대체한다.
- **검수 결과 `3bdf9a73..fb76f2b5` — `CONDITIONAL PASS` (총괄 봇에 따름):** 증적 `/workspace/evidence/lumen-v2/R3_MUTE_OSD_A14C_SS_review_fb76f2b_20261231.txt` `8e3ab2c28d048552d08ababa8ced4ec89aa65fce3a9ca9dad5c077d47e3b425e`(비서 실측). 구현 봇 후속 수정 대상: SS-F1(Medium), TF-F3, SS-F2, TF-F1, R3-F1. 수정 전까지 해당 범위는 완료로 보지 않는다.
- **A14-F7 결정 (총괄 결정, 00시대 A1-4 정리 판정, 총괄 봇에 따름):** `QuickSettingsDrawer.xaml` 분리는 v1.x로 미룬다.
- **직전 검수 I4 반영:** SignPath 계획은 "출시 후 SignPath Foundation에 신청하고, **승인되면** 서명 빌드를 v1.0.x부터 적용한다"로 정정한다.
- **직전 검수 I1:** v1.0 결정 6번 원문은 `UNVERIFIED`를 유지한다.
- **상태:** 로컬 append-only 커밋. 총괄 봇 지시에 따라 **push하지 않는다**.

### 2026-12-31 01:23:14 KST(작성 시각) — 안전 중단 전 체크포인트 추가: `28016d80` 재검수 PASS, `c8bf1027` Windows QA 결함 QA-D1·QA-D2, 재개 순서
- **재검수 `666fee02..28016d80` — PASS, 새 Finding 0건 (총괄 봇에 따름):**
  - 범위 끝 `28016d803b25abbd8366b137036c6448834ec451` (`/workspace/lumen-v2-ci-r4`, 로컬 전용, 원격 미반영).
  - 증적 `/workspace/evidence/lumen-v2/R3R2_followup_review_28016d8_20261231.txt` `7c947fa5fc67a3e29731a831eadc4266fd8675e7470bbfabf54408eea0ee3cc3` (비서 실측).
- **통합·디버그 분석 (총괄 봇에 따름):** `/workspace/analysis-c8bf102-20261231/ANALYSIS.txt` `90e1297190a2adc3e3c308d96549f07f83971a60aa421752734fdf1747cf545c` (비서 실측). 사용량 문제로 수정은 재개 후 1순위로 미루며 담당은 구현 봇이다. 아래 결함은 **미수정**이다.
  - **QA-D1 (앱 결함, `c8bf1027`에서 도입):** 서랍 탭 ToggleButton이 Click에만 연결되어 UIA Toggle로는 전환되지 않는다. 수정 방향은 Checked 이벤트에 연결하고 재진입 가드를 두는 것이다.
  - **QA-D2 (기존 동작):** 미디어가 없거나 Idle/Stopped 상태에서도 탐색 OSD `00:00 / --:--`가 표시된다. 수정 방향은 재생 상태를 기준으로 탐색 요청과 OSD 표시를 막는 것이다.
  - **하네스 수정 (검증 봇 담당):** 정지 단계 전에 비디오 탭을 열고, HoverTimePopup은 별도 HWND로 찾는다.
  - **의도된 설계로 판정 (결함 아님):** 캡슐 StopButton 없음, StatusText `IsOffscreen`.
  - 따라서 `c8bf1027` Windows QA는 PASS가 아니다(QA-D1·QA-D2 미해소).
- **재개 순서 (총괄 결정):** ① QA-D1·QA-D2 수정(구현 봇) → ② 검수 → ③ Windows 빌드(`RequireSourceRevision=true`) → ④ 보조 모니터 QA → ⑤ R-5~R-8.
- **상태:** 로컬 append-only 커밋. 총괄 봇 지시에 따라 **push하지 않는다**. SoT 로컬 HEAD는 원격 `510b47a7`보다 2커밋 앞선다(`46ec7da6`와 이 커밋).

### 2027-01-01 16:00:33 KST(작성 시각) — 사용량 운영 변경(2배 이벤트 기간 안전 중단 미적용) 및 재개 체크포인트
- **운영 변경 (`2027-01-01 15:58 KST`, 사용자 지시, 총괄 봇에 따름, 원문 대조 `UNVERIFIED`):**
  - 2027-01-04까지 사용량 2배 이벤트 기간이므로 잔여 사용량이 줄어도 안전 중단(USAGE-HALT)을 하지 않고 작업을 계속한다.
  - 대신 언제 끊겨도 이어갈 수 있도록 비서 봇이 단계(커밋, 검수 결과, 빌드, QA)가 끝날 때마다 로컬 체크포인트를 남긴다. 기준 SHA, 진행 중인 작업, 다음 단계를 담는다. push는 기존 상시 허용(B) 규칙대로 한다.
  - 사용량 감시 봇은 임계값 보고를 멈추고, 잔여 1% 이하 소진과 회복 때만 30분 주기로 한 줄 보고한다(사용량 감시 봇에 따름). 완전 소진 시 감시 루틴도 멈춰 소진 보고가 나가지 않을 수 있다.
  - 이 변경으로 `2026-12-31 01:01 KST` 총괄 판단의 "잔여 12% 보고 시 USAGE-HALT 선언"은 이벤트 기간 동안 적용하지 않는다. 2026-12-31 01:01 KST 이후 USAGE-HALT 선언 기록은 비서가 받지 못했다.
- **체크포인트 (비서 실측, `2027-01-01 16:00:33 KST`):**
  - 원격 `main` = `7f7e497d507d4dcff6dcb520aaa937ee0451df7d`, 원격 `docs/sec-builds-20261110` = `510b47a75ad6c01453997fabefe7bbe3b8a51943` (`ls-remote`).
  - SoT 로컬 HEAD는 원격보다 2커밋 앞선다(`46ec7da6`, `34e92bb4`, 이 커밋 포함 시 3커밋). 미push 사유: 2026-12-31 총괄 봇 "push하지 말 것" 지시. 다음 push는 검수 PASS 후 규칙 B로 한다.
  - Lumen v2 로컬 저장소 `/workspace/lumen-v2-ci-r4` (모두 로컬 전용):
    - `feat/lumen-v2-phase1-20261230` = `28016d803b25abbd8366b137036c6448834ec451` — 재검수 `666fee02..28016d80` PASS (증적 `7c947fa5…e3cc3`).
    - `ci/lumen-v2-r4-20261231` = `07367d90687dde5157966467f875b1c24343e6ae` — CI R-4, 검수 보류(현재 체크아웃 브랜치).
  - 기준 문서: `RELEASE-SCOPE-v1.0-20261231-r5.md` `270f68cd453c0cd8089168caf7e4e4358c98df796cecb668547433373851cfe5`.
  - 미해소: QA-D1·QA-D2(앱 결함, 구현 봇), 하네스 수정(검증 봇). `c8bf1027` Windows QA는 PASS 아님.
  - 대기: 빌드 봇 `RequireSourceRevision` 반영. Windows QA는 새 빌드로 보조 모니터에서만, Codex가 IDLE일 때만 진행한다.
- **재개 순서 (`15:58 KST` 총괄 결정, 이전 순서를 대체):** ① QA-D1·QA-D2 수정(구현 봇) → ② CI `07367d90` 검수(검수 봇) → ③ 수정분 검수 → ④ CI merge와 Windows 빌드(빌드 봇) → ⑤ 보조 모니터 Windows QA(검증 봇, Codex IDLE일 때만) → ⑥ R-5~R-8.
- **상태:** 로컬 append-only 커밋(push 미실행).

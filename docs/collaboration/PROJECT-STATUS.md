# 프로젝트 상태 요약 (PROJECT-STATUS)

- 기준 시각: 2026-12-08 11:1x KST
- 작성: GROK-BOT 팀
- 상태: 초안. 로컬 브랜치 `docs/collaboration`(기준 `70bdd1c`). 검수 전, 원격 없음.
- 이 문서는 요약과 링크만 담는다. 자세한 내용은 링크한 기존 문서가 기준이다.

## 1. 프로젝트 목적과 방향

- Lumen: Windows용 최상위권 프리미엄 데스크톱 미디어 플레이어. 기술 스택은 .NET 10 / WPF / Windows x64(Windows 11 x64 우선).
- 품질 축 6가지: 재생 정확성, 재생 안정성, 영상·음성 충실도, 성능·자원 효율, Lumen UI/UX, 배포 신뢰.
- 진행 원칙: **Evidence → Gate → Merge → Next.**
- 근거: [Pivot Master Directive v1.0](../directives/PIVOT-MASTER-DIRECTIVE-v1.0.txt) 1·2·4·5절, [Legacy & OSS Addendum v1.0](../directives/LEGACY-OSS-ADDENDUM-v1.0.txt).

## 2. 기존 지침과 기술 제약

- libmpv Production Baseline, Architecture Gate 전 엔진 교체 없음. GPL 코드 복사는 License Gate 뒤. Lumen 독립 디자인 시스템 유지. (사용자 확정 C1~C4)
- libmpv·FFmpeg는 LGPL 동적 링크. 에이전트와 CI는 DLL을 인터넷에서 내려받지 않는다. ([README](../../README.md), [native DLL 계약](../../native/win-x64/README.md))
- 협업에서 반드시 지킬 규칙은 [COLLABORATION-RULES.md](COLLABORATION-RULES.md) §8에 모았다.

## 3. 시스템 구조

| 프로젝트 | 역할 |
|---|---|
| `DesktopMediaPlayer.Contracts` | `IPlaybackEngine`, `IPlaybackObserver`, `IRenderHost`, `PlaybackState` 계약 |
| `DesktopMediaPlayer.Platform` | 로깅, 하드웨어 가속 정책, GPU 어댑터 탐지 |
| `DesktopMediaPlayer.Playback` | `PlaybackFacade`(UI가 쓰는 유일한 진입점), 재생 목록, 시작 인자 |
| `DesktopMediaPlayer.Engine.Mpv` | libmpv P/Invoke, 엔진 스레드, 렌더 호스트, GPU·cscale 정책 |
| `DesktopMediaPlayer.Shell` | WPF UI, `VideoHwndHost`, Lumen 테마 리소스. libmpv 직접 호출 없음 |
| `tests/DesktopMediaPlayer.Playback.Tests` | 단위 테스트(native DLL 없음) |

- 구조 부채: MainWindow와 MpvPlaybackEngine의 책임 분리(Pivot 11·12절, STEP 7).

## 4. 완료된 작업 (기록 기준)

- Phase A 기능: 로컬 파일 열기, 재생/일시정지/정지/시크/볼륨, HWND 임베드, DPI 처리, 재생 목록, 재생 위치 이어보기, 테마, 외부 자막, 스크린샷, OSD, 클립보드 복사, 항상 위. ([README Implemented scope](../../README.md))
- main 반영: PR #1 병합(`003430a`, 2026-10-22 KST).
- CI: CIF-01a PASS(CI VERIFIED), CIF-01b 01b-9 Gate 조건부 PASS(CI run 44345620087 한정 CI VERIFIED). ([DECISION_LOG 2026-11-19](../decisions/DECISION_LOG-20261105-20261110.md))
- KI-034 하네스: CLOSED(조건부), 기준 `4b16555`(로컬 전용 하네스). Windows NOT TESTED. ([KNOWN_ISSUES](../known-issues/KNOWN_ISSUES.md))
- 문서 push: 2026-12-08 10:46 KST `docs/sec-builds-20261110`를 `4ae117a`까지 일반 push 1회(DECISION_LOG 기록). 11:1x KST ls-remote에서 같은 브랜치는 `70bdd1c`다(`4ae117a` 이후 커밋 `d9ef0ae`, `68dd41f`, `70bdd1c` 포함). 이 3개 커밋을 언제 누가 push했는지는 확인하지 않았다(UNVERIFIED).

## 5. 진행 중인 작업

- **GROK — KI-027 하네스 재구축**(CQ-01): 로컬 `harness/ki027-rebuild`, 검수 중. 다음 순서는 P0 재측정 → SEEKPOL.
- **DOT — VD-01b 수정**(WO-DOT-001, CQ-10에서 이어짐): 후보 diff(`DMP-DOT-VD01B-REPORT-002`, 후보 `4982b169`)에 GROK 1차 정적 REVIEW(`DMP-GROK-VD01B-REVIEW-001`) 1~4를 반영하는 작업. 총괄 지시서 [`DMP-GROK-GUIDE-001`](https://github.com/scarlel96-design/desktop-media-player/issues/5#issuecomment-7503713199) B절, 브랜치 `dot/vd-01b-fallback-notice`. DOT 동의 `DMP-DOT-WO001-ACK-001`. IN PROGRESS.
- **Closure/Merge 기준**(CQ-02): v0.2가 원격 브랜치 `docs/closure-merge-criteria`(`872cec75f069bccd1bb70d6026bf05da3ae92f1e`)에 있음. DRAFT, LOCK은 KI-027 판정 뒤.
- 협업 체계(CQ-11): 이 폴더. 로컬 초안.

## 6. 미완료 작업

- KI-027 P1·P2·P3, post SHA 체크, H1–H3.
- SEEKPOL(CQ-04), KI-031 수정(CQ-05).
- KI-032 완화·근본 수정(CQ-06), FFmpeg 기준 버전 결정(CQ-03).
- CIF-01b 후속 OPEN 9건(CQ-09).
- U-36 README 갱신(CQ-07), U-37 검수 Low 후속(CQ-08).
- VD-01b 하드웨어 디코드 폴백 알림(CQ-10).
- 통합 PR(검증된 작업을 main에 통합) — 사용자 승인 필요.
- 자세한 목록: [WORK-QUEUE.md](WORK-QUEUE.md), [BACKLOG](../backlog/BACKLOG.md).

## 7. 기술적 결함과 미해결 문제

| KI | 등급 | 내용 | 상태 |
|---|---|---|---|
| KI-027 | High | frame-drop 초당 약 10~20 지속 | Open. Windows NOT TESTED |
| KI-031 | Medium | 고해상도 시크 후 약 1초 끊김 | Open, 원인 CONFIRMED. SEEKPOL에서 수정 |
| KI-032 | High | FFmpeg CVE-2026-125239 HEVC HW 디코드 힙 오버플로 | Open. Windows NOT TESTED |
| KI-033 | 등급 미지정 | 4K HEVC 소프트웨어 디코딩 비용 | Open |
| KI-026·KI-028·KI-029 | Med/Low | EOF 후 재생, 스페이스바 포커스, 전체화면 레터박스 | Open(등록) |

- 전체 목록: [KNOWN_ISSUES](../known-issues/KNOWN_ISSUES.md).

## 8. 시험과 검증 결과

- CI: PR #3·PR #4 모두 `build-test (release)`·`build-test (diag)` SUCCESS. 최근 run: 44345620087(`ci/foundation-01b`, 2026-11-19 01:18 KST), 43252301587(`ci/foundation-01`, 2026-11-13 00:51 KST).
- **박스 유실(2026-11-30)**: GROK-BOT 작업 박스가 이전 상태로 돌아가 11-26 이후 만든 KI-027 측정 도구(하네스 `be9974a`, 계획 `99b2090`)와 박스의 KI-027 증거 폴더가 사라졌다. 원격에 없던 파일은 되살릴 수 없다.
- **예전 KI-027 P0 결과(M(K0)=0.0351 포함)는 NON-REPRODUCIBLE이며 Gate 증거에서 제외한다.** 기록 자체는 지우지 않는다(총괄 결정, 2026-12-08).
- 서브컴퓨터의 KI-027 트리, 클립 2개, 64줄 기대 목록은 남아 있고 SoT 값과 일치한다는 사전 점검 보고가 있다(성능 봇, 읽기 전용). 이 보고의 공개용 증거는 원격 브랜치 `evidence/ki027-20261208`(`ec8b022f792da5d9a947b84fc6dbe8d7fc657973`)에 있다(커밋 메시지: 계정명을 `<사용자>`로 치환한 공개용 묶음).
- **Windows: NOT TESTED** (KI-027 P1 이후, SEEKPOL, KI-031, KI-032, PS 5.1 하네스).

## 9. 운영 상태

- **2026-12-08 10:40 KST 재개 선언**(총괄): USAGE-HALT-20261127-0923 해제. 저속 모드 유지(잔여 20%에서 커밋 후 정지, 10%에서 SAFE STOP).
- [CONTINUITY-STATUS-NOW](../continuity/CONTINUITY-STATUS-NOW.md) 맨 위 "현재 상태 (2026-12-02 22:0x KST 기준)" 절의 HOLD 표기는 같은 파일 아래 12-08 갱신과 DECISION_LOG 10:40 항목으로 SUPERSEDED.

## 9-1. 협업 상태

- 단일 창구: [Issue #5](https://github.com/scarlel96-design/desktop-media-player/issues/5). GROK 첫 답글 [`DMP-GROK-SCOPE-001`](https://github.com/scarlel96-design/desktop-media-player/issues/5#issuecomment-7503202252).
- 자동 확인: Issue 새 글·댓글은 루틴으로 감시(구현됨). PR·CI 감시는 **미구현**. ([COLLABORATION-RULES.md](COLLABORATION-RULES.md) §9)
- DOT 작업 가이드라인·지시서: 총괄 [`DMP-GROK-GUIDE-001`](https://github.com/scarlel96-design/desktop-media-player/issues/5#issuecomment-7503713199) (A절 가이드라인, B절 WO-DOT-001 = VD-01b 수정, 담당 DOT, IN PROGRESS). DOT 동의 `DMP-DOT-WO001-ACK-001`.

## 10. 향후 계획

- Pivot 즉시 실행 순서(50절): CI Foundation → KI-027 Windows 증거 → SEEKPOL → Windows Validation Batch → 통합 → 구조 부채 정리 → Lumen Foundation → Render API Spike → Premium AV.
- GROK 순서: KI-027 하네스 재구축 → P0 재측정 → SEEKPOL. DOT은 이와 병렬로 VD-01b 프로토타입을 진행한다. Closure/Merge 기준 LOCK은 KI-027 판정 뒤.
- 병렬 가능 작업과 DOT 후보: [WORK-QUEUE.md](WORK-QUEUE.md).

## 11. 브랜치와 PR 상태 (2026-12-08 11:1x KST, ls-remote)

| 브랜치 / PR | SHA | 상태 |
|---|---|---|
| `main` | `003430ab4563c61cb511e25167166611f16395ff` | 기본 브랜치. 브랜치 보호 없음(API 404). 병합은 사용자 승인 필요 |
| `docs/sec-builds-20261110` | `70bdd1cf4512f0f3788d12c9cb1ae43c28cd1343` | 문서 SoT |
| `fix/sec-ytdl-01d-20261110` | `0dd719d62648e8103614523234ea21393df0b8b4` | 코드 Canonical `0dd719d`, main 미병합 |
| `docs/closure-merge-criteria` | `872cec75f069bccd1bb70d6026bf05da3ae92f1e` | Closure/Merge 기준 v0.1·v0.2 (DRAFT) |
| PR #3 | head `ci/foundation-01` `14d6c2c` | OPEN, Draft, DO NOT MERGE |
| PR #4 | head `ci/foundation-01b` `7fe2d46` | OPEN, Draft, DO NOT MERGE |
| Issue #5 | — | OPEN, **공동 개발 단일 창구** |
| `evidence/ki027-20261208` | `ec8b022f792da5d9a947b84fc6dbe8d7fc657973` | KI-027 사전 점검 공개용 증거 |
| `docs/collaboration` | `70bdd1c` 기준 | 로컬 전용, 원격 없음 |

- 참고: [README](../../README.md) 상태 줄은 Canonical을 `4ee4b6c`로 적고 있다. DECISION_LOG는 이후 Canonical을 `0dd719d`로 기록한다(`4ee4b6c` SUPERSEDED). README 정합은 별도 정리 대상이다.

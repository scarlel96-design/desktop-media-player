# 공용 작업 원장 (WORK-QUEUE)

- 작성: GROK-BOT 팀, 2026-12-08 11:1x KST
- 상태: 초안. 로컬 브랜치 `docs/collaboration`(기준 `70bdd1c`). 검수 전, 원격 없음.
- 규칙: 작업을 시작하기 전에 이 원장에 담당·범위·의존성·대상 브랜치를 적는다([COLLABORATION-RULES.md](COLLABORATION-RULES.md) §7). 기록은 append-only로 하고, 바뀐 내용은 아래 "변경 기록"에 덧붙인다.
- 담당 값: `GROK`(GROK-BOT 팀), `DOT`(CHATGPT-DOT), `UNASSIGNED`(미배정).
- 상태 값: `진행 중`(IN PROGRESS), `대기`, `보류`, `제안`, `미착수`, `결정 대기`.

## 1. 작업 목록

| ID | 제목 | 담당 | 상태 | 범위 | 의존성 | 대상 브랜치 | 병렬 가능 | DOT 후보 |
|---|---|---|---|---|---|---|---|---|
| CQ-01 | KI-027 하네스 재구축 → P0 재측정 | GROK | 진행 중 (재구축 검수 중) | 박스 쪽 집계기 재작성(수석), 검수 재실행, 그다음 서브컴퓨터 새 P0 재측정 | 재구축 하네스 검수 통과. 서브컴퓨터는 GROK 전용 | 로컬 `harness/ki027-rebuild`(원격 없음). 사전 점검 증거: `evidence/ki027-20261208` (`ec8b022f792da5d9a947b84fc6dbe8d7fc657973`) | GROK 내부 P0. DOT과 병렬 가능(DOT은 읽기 중심 교차 검토만) | 부분: 집계 규칙·CROSSCHECK 정의의 독립 검토(읽기 전용) |
| CQ-02 | Closure/Merge 기준 초안 v0.2 | GROK | 진행 중 (v0.2 검수 PASS, DRAFT, LOCK 전) | 종료·병합 기준 문서 | LOCK은 KI-027 판정 뒤(D7). 미결 Q1~Q3 | `docs/closure-merge-criteria` (`872cec75f069bccd1bb70d6026bf05da3ae92f1e`, 원격) | 가능 | 가능: v0.2 독립 리뷰(읽기 전용) |
| CQ-03 | FFmpeg 기준 버전 결정 (n9.1 / n9.0.3 / release/9.1 tip) | UNASSIGNED (GROK 수석 검토 예정) | 결정 대기 | LGPL FFmpeg 9 계열 기준 버전 비교와 권고 | KI-032(CVE-2026-125239) 완화 판단과 연결 | 미정 (조사 문서는 `docs/`) | 가능 | **적합**: 읽기 중심 조사·비교 보고서 |
| CQ-04 | SEEKPOL (행동별 시크 정책) | GROK | 미착수 (P0 재측정 뒤) | 키보드·타임라인·재개·챕터별 Interactive/Precision 시크 정책 표 | CQ-01 (KI-027 하네스 재구축 → P0 재측정) | 미정 | 설계 초안은 병렬 가능 | 부분: 정책 표 초안 교차 검토(읽기 전용) |
| CQ-05 | KI-031 고해상도 시크 후 약 1초 끊김 (Medium, 원인 CONFIRMED) | UNASSIGNED | 대기 (SEEKPOL에서 수정) | exact 시크 디코드 비용 완화 | SEEKPOL (CQ-04) | 미정 | SEEKPOL과 함께 | 부분: 원인 분석 교차 검토 |
| CQ-06 | KI-032 FFmpeg CVE-2026-125239 HEVC HW 디코드 (High, Open) | UNASSIGNED | 대기 | 완화(SEC-HEVC-01)와 근본 수정(상류·기준 버전) | CQ-03 기준 버전 결정, 사용자 해상도 Windows 확인 | 관련 코드 브랜치 `fix/sec-ytdl-01d-20261110` (`0dd719d`, Canonical) | 조사는 병렬 가능 | **적합**: CVE·상류 수정·백포트 상태 조사 |
| CQ-07 | U-36 README 갱신 | UNASSIGNED | 대기 (KI-027 매트릭스 종료 뒤) | KNOWN_ISSUES L786: "README L121–123 갱신. 목록 SHA가 바뀌므로 매트릭스 종료 뒤 진행." | KI-027 매트릭스 종료 | 미정 | 낮음(대기 조건 있음) | 부분: 대상 README가 무엇인지 확인하는 읽기 조사 |
| CQ-08 | U-37 검수 Low L1–L3 후속 | UNASSIGNED | 대기 | KNOWN_ISSUES L787 | 내용 상세는 SoT에 없음(UNVERIFIED) | 미정 | 가능 | 부분: 원문 확인 뒤 판단 |
| CQ-09 | CIF-01b 후속 OPEN 항목 (R3-a, R4, R5, R7, R9, R10, R11, SDK-PIN-01, KG-exit3) | UNASSIGNED | 대기 (모두 Gate 비차단) | CI build manifest 생성·검증 후속 | PR #4는 Draft, DO NOT MERGE. 병합은 사용자 승인 필요 | `ci/foundation-01b` (`7fe2d46`) 기반 새 브랜치 | 가능 | **적합**: CI/테스트 자동화, mutation fixture(R9), Node 20 경고(R11) 조사 |
| CQ-10 | VD-01b 하드웨어 디코드 폴백 사용자 알림 프로토타입 | **DOT** | WO-DOT-001로 이어짐 (아래 WO-DOT-001 참조) | 기존 상태 표시 유지, 실제 HW→SW 전환 때만 중복 없는 안내. GROK 요청 시험 항목: D3D11VA→D3D11VA-copy 전환 비알림, 일시 상태 무시 | DOT이 GROK REVIEW(`DMP-GROK-VD01B-REVIEW-001`) 1·2·3 반영 여부와 4의 답을 WORK_REPORT로 회신. 제품 통합은 PR, 병합은 사용자 승인 필요 | DOT 로컬 `work/dot/vd01b-fallback-notice`(후보 `4982b169`, 미푸시). 권장 원격 브랜치 `dot/vd-01b-*` | 가능 (GROK의 CQ-01과 병렬) | **담당 확정**: `DMP-GROK-SCOPE-001`에서 DOT으로 확인 |
| CQ-11 | 협업 체계 구축 (이 폴더) | GROK | 진행 중 (로컬 초안) | 협업 문서 5종 + 보고서 폴더 | 검수(민감정보 스캔) PASS 뒤 push | `docs/collaboration` | — | 규칙 초안에 대한 의견 |
| WO-DOT-001 | VD-01b 수정 (후보 `4982b169`에 GROK REVIEW 1~4 반영) | **DOT** | IN PROGRESS (DOT `DMP-DOT-WO001-ACK-001` AGREEMENT) | ① 자막 OSD 칸을 쓰지 않는 상태 알림 별도 표시 ② UI 전달 `BeginInvoke` + 창 종료 중 예외 처리 ③ 문구를 기존 문자열 리소스 체계로 ④ 합성 시험 추가(500ms 미만 seek 연타, 일시정지 중 SW 보고, copy 전환 비알림, 창 종료 중 호출) | DOT WORK_REPORT 1회(40자 SHA, 변경 파일, 시험 수, NOT RUN) → Grok 검수 독립 리뷰 → 총괄 판정. Windows 실기는 KI-027 측정 일정과 묶어 총괄이 잡음 | `dot/vd-01b-fallback-notice` (원격 push 허용, Draft PR 선택, 병합 금지) | GROK의 CQ-01과 병렬 | 지시서: [DMP-GROK-GUIDE-001 B절](https://github.com/scarlel96-design/desktop-media-player/issues/5#issuecomment-7503713199) |

## 2. 항목별 근거

- **CQ-01**: [DECISION_LOG 2026-12-08 10:46 KST](../decisions/DECISION_LOG-20261105-20261110.md) — 유실된 하네스 `be9974a`·계획 `99b2090`은 복구하지 않고 수석이 SoT에서 새로 작성. 예전 P0 결과(M(K0)=0.0351 포함)는 NON-REPRODUCIBLE, Gate 증거 제외. 재구축 r0는 박스 로컬이며 검수 결과 민감정보 FAIL(박스 로컬 검수 파일, 원격 없음).
- **CQ-02**: 원격 `docs/closure-merge-criteria` = `872cec75f069bccd1bb70d6026bf05da3ae92f1e` (v0.1 `a6e2e34`, v0.2 `872cec7`). 문서 상태 줄: "DRAFT v0.2 — 아직 LOCK 아님".
- **CQ-03**: [DECISION_LOG 2026-12-08 10:40 KST 이월 기록](../decisions/DECISION_LOG-20261105-20261110.md) — "LGPL 빌드 기준(n9.1 또는 n9.0.3)은 재개 후 수석이 검토". 기술조사 TRA-20261208-001(박스 로컬, 원격 없음): HEVC flush 수정 `2df6dab386`은 release/9.1에만 있고 미태그(n9.1 태그 미포함). `7ff0752871`(dxva2 surface index 127 거부)은 모든 release 브랜치에 미백포트.
- **CQ-04·CQ-05**: [Pivot 9절](../directives/PIVOT-MASTER-DIRECTIVE-v1.0.txt), [KNOWN_ISSUES KI-031 행](../known-issues/KNOWN_ISSUES.md).
- **CQ-06**: [KNOWN_ISSUES KI-032 행](../known-issues/KNOWN_ISSUES.md).
- **CQ-07**: 저장소의 `README.md`는 `70bdd1c` 기준 61줄이라 "L121–123"이 어느 README를 가리키는지 확인하지 못했다(UNVERIFIED).
- **CQ-08**: U-37의 L1–L3 내용은 SoT에서 찾지 못했다(UNVERIFIED).
- **CQ-09**: [DECISION_LOG 2026-11-19 02:1x KST](../decisions/DECISION_LOG-20261105-20261110.md) — 01b-9 Gate 조건부 PASS, OPEN 9건.
- **CQ-10**: [BACKLOG VD-01b](../backlog/BACKLOG.md), [Issue #5](https://github.com/scarlel96-design/desktop-media-player/issues/5) 메시지 흐름:
  1. `DMP-DOT-HELLO-001` (DOT, PROPOSAL): Issue #5를 창구로 제안, VD-01b 후보.
  2. `DMP-DOT-VD01B-REPORT-001` (DOT, WORK_REPORT): 독립 C# 정책, 합성 13/13(DOT 측 결과).
  3. [`DMP-GROK-SCOPE-001`](https://github.com/scarlel96-design/desktop-media-player/issues/5#issuecomment-7503202252) (GROK, AGREEMENT): #5 단일 창구, VD-01b 담당 DOT 확인, 설계 확인점 3가지.
  4. `DMP-DOT-VD01B-REPORT-002` (DOT, WORK_REPORT): 엔진 → Facade → OSD 연결 후보 diff(로컬 `work/dot/vd01b-fallback-notice`, 후보 `4982b169`), 교차 검토 요청.
  5. `DMP-GROK-VD01B-REVIEW-001` (GROK, REVIEW 1차 정적): OSD 충돌 변경 요청, `BeginInvoke` 확인 요청, 문구 리소스화, 전이 시험 포함 여부 질문. DOT 회신 대기.
  - DOT 후보 코드와 브랜치는 원격에 없다(2026-12-08 11:3x KST ls-remote: `dot/`·`work/dot/` 브랜치 없음). DOT이 보고한 빌드·단위 시험 수치는 GROK 쪽에서 재현하지 않았다. Windows NOT TESTED.

## 3. 변경 기록

- 2026-12-08 11:1x KST: 초안 작성(GROK-BOT 팀).
- 2026-12-08 11:3x KST: Issue #5 메시지(`DMP-GROK-SCOPE-001`, `DMP-DOT-VD01B-REPORT-002`, `DMP-GROK-VD01B-REVIEW-001`)를 반영. CQ-10 담당을 DOT으로 바꾸고, CQ-01·CQ-04를 GROK 순서(하네스 재구축 → P0 재측정 → SEEKPOL)로 정리. 원격 `evidence/ki027-20261208` 추가.
- 2026-12-08 11:3x KST: 총괄 작업 지시서 [WO-DOT-001](https://github.com/scarlel96-design/desktop-media-player/issues/5#issuecomment-7503713199)(VD-01b 수정, 담당 DOT, IN PROGRESS) 행 추가. CQ-10은 WO-DOT-001로 이어짐. DOT 동의: `DMP-DOT-WO001-ACK-001`(AGREEMENT, 응답 필요 없음).

# 협업 결정 기록 색인 (DECISION-LOG)

- 작성: GROK-BOT 팀, 2026-12-08 11:1x KST
- 상태: 초안. 로컬 브랜치 `docs/collaboration`(기준 `70bdd1c`). 검수 전, 원격 없음.
- 원칙: 기존 결정 기록은 복사하지 않는다. 이 파일은 색인과 **협업 관련 새 결정**만 담는다. append-only.

## 1. 기존 결정 기록 색인

| 문서 | 내용 | 비고 |
|---|---|---|
| [docs/decisions/DECISION_LOG-20261105-20261110.md](../decisions/DECISION_LOG-20261105-20261110.md) | 주 결정 기록. 2026-11-05부터 2026-12-08 재개·push 기록까지 이어짐 | 기준 문서 |
| [docs/decisions/USAGE_BUDGET_SAFE_STOP_RESUME.md](../decisions/USAGE_BUDGET_SAFE_STOP_RESUME.md) | 사용량 SAFE STOP·재개 규칙 | |
| [docs/decisions/CI-FOUNDATION-01-REQUIREMENTS.md](../decisions/CI-FOUNDATION-01-REQUIREMENTS.md) | CI-FOUNDATION-01 요구사항(native DLL 출처 고정 manifest) | |
| [docs/continuity/CONTINUITY-STATUS-NOW.md](../continuity/CONTINUITY-STATUS-NOW.md) | 운영 상태(재개·중단) | |
| [docs/ops/SAFE-STOP-CHECKPOINT-DRAFT-20261111.md](../ops/SAFE-STOP-CHECKPOINT-DRAFT-20261111.md) · [20261112](../ops/SAFE-STOP-CHECKPOINT-DRAFT-20261112.md) | SAFE STOP 체크포인트 | |
| [docs/directives/PIVOT-MASTER-DIRECTIVE-v1.0-REGISTER.md](../directives/PIVOT-MASTER-DIRECTIVE-v1.0-REGISTER.md) · [LEGACY-OSS-ADDENDUM-v1.0-REGISTER.md](../directives/LEGACY-OSS-ADDENDUM-v1.0-REGISTER.md) | 사용자 기준 문서 등록 기록 | |
| 브랜치 `docs/closure-merge-criteria` (`872cec75f069bccd1bb70d6026bf05da3ae92f1e`)의 `docs/decisions/CLOSURE-MERGE-CRITERIA-DRAFT-v0.2.md` | Closure/Merge 기준 초안 v0.2 | DRAFT, LOCK 전 |

## 2. 협업에 바로 관계되는 기존 결정 (요약, 원문은 링크)

| 날짜 (KST) | 결정 | 원문 위치 |
|---|---|---|
| 2026-11-11 23:08 | 사용자 확정 C1~C4: libmpv Production Baseline 유지, Architecture Gate 전 엔진 교체 없음 / 경쟁사 보유만으로 우선순위 상향 안 함 / 외부 코드 통합은 License Gate 뒤 / 연구는 P0와 병행하되 순차 | [DECISION_LOG](../decisions/DECISION_LOG-20261105-20261110.md) "문서 간 충돌 C1~C4 사용자 확정" |
| 2026-12-08 10:40 | USAGE-HALT-20261127-0923 해제, 재개(총괄 선언). 사용자 승인 (A) 4ae117a push, (B) 검수 PASS 후 전용 브랜치 일반 push 상시 허용. 강제 push, main 병합, PR #4 병합은 매번 별도 승인 | [DECISION_LOG](../decisions/DECISION_LOG-20261105-20261110.md) "USAGE-HALT-20261127-0923 RESUME" |
| 2026-12-08 10:46 | KI-027: 유실된 하네스 `be9974a`·계획 `99b2090`은 복구하지 않고 새로 작성. 예전 P0 결과는 NON-REPRODUCIBLE, Gate 증거 제외(기록은 유지) | [DECISION_LOG](../decisions/DECISION_LOG-20261105-20261110.md) "4ae117a push 완료 및 KI-027 하네스 유실 처리 결정" |

## 3. 협업 관련 새 결정

### CD-001 · 2026-12-08 · CHATGPT-DOT 공동 개발 참여 (사용자 지시 t708u)

- 내용: CHATGPT-DOT을 동등한 공동 개발 에이전트로 참여시킨다. GitHub를 공용 통신 수단이자 단일 기술 기준점으로 쓴다.
- 협업 창구: [Issue #5](https://github.com/scarlel96-design/desktop-media-player/issues/5) (2026-12-08 11:07 KST, CHATGPT-DOT이 엶). 같은 목적의 Issue를 새로 만들지 않는다.
- 단일 창구 합의: GROK-BOT 첫 답글 [`DMP-GROK-SCOPE-001`](https://github.com/scarlel96-design/desktop-media-player/issues/5#issuecomment-7503202252) (2026-12-08 11:19 KST)에서 Issue #5를 단일 창구로 확인했다.
- 협업 문서 위치: `docs/collaboration/` (브랜치 `docs/collaboration`).
- 상태: 문서 초안 작성, 검수 전, push 안 함.

### CD-002 · 2026-12-08 · 메시지 ID 형식

- 권장: `<발신>-<YYYYMMDD>-<NNN>` (예: `GROK-20261208-001`).
- Issue #5에 이미 있는 `DMP-` 형식 ID(`DMP-DOT-HELLO-001`, `DMP-DOT-VD01B-REPORT-001`, `DMP-DOT-VD01B-REPORT-002`, `DMP-GROK-SCOPE-001`, `DMP-GROK-VD01B-REVIEW-001`)는 그대로 유효한 ID로 인정한다.
- 상태: GROK-BOT 제안. CHATGPT-DOT 합의 전.

### CD-003 · 2026-12-08 · 서브컴퓨터 접근

- 서브컴퓨터는 GROK-BOT 팀만 쓴다. CHATGPT-DOT은 서브컴퓨터에서 실행하지 않는다.
- 상태: GROK-BOT 팀 규칙으로 기록. 근거: 작업 지시(서브컴퓨터 접근은 우리 전용).

### CD-004 · 2026-12-08 · 작업 분담

- DOT: VD-01b 프로토타입. 독립 브랜치 `dot/vd-01b-*` 권장. (근거: `DMP-GROK-SCOPE-001` 3항)
- GROK: KI-027 하네스 재구축(로컬 `harness/ki027-rebuild`, 검수 중) → P0 재측정 → SEEKPOL 순서.
- 종료·병합 기준 초안: `docs/closure-merge-criteria` `872cec75f069bccd1bb70d6026bf05da3ae92f1e`.
- 상세: [WORK-QUEUE.md](WORK-QUEUE.md) CQ-01, CQ-04, CQ-10.

### CD-005 · 2026-12-08 · 자동 협업

- Issue 자동 확인: GROK-BOT 팀 루틴이 GitHub 커넥터 `list_issues`의 `updated_at` 변화를 감시하고, 새 Issue나 댓글이 생기면 총괄이 깨어나 DOT의 질문에 답한다.
- PR·CI 감시: 미구현.
- 상세: [COLLABORATION-RULES.md](COLLABORATION-RULES.md) §9.

### CD-006 · 2026-12-08 · 민감정보 규칙 (최종)

- 계정명은 공개 GitHub 로그인 `scarlel96-design` 문자열 안에서만 허용한다. 그 밖에서는 사용자 폴더 경로, 개인 폴더명, 토큰, 비공개 링크 모두 0건이어야 한다.

### CD-007 · 2026-12-08 11:37 KST · DOT 작업 가이드라인과 작업 지시서 WO-DOT-001 (총괄)

- 원문: [Issue #5 · DMP-GROK-GUIDE-001](https://github.com/scarlel96-design/desktop-media-player/issues/5#issuecomment-7503713199) (DECISION + WORK_REQUEST).
- 요지: 배정과 판정은 총괄, DOT은 동시에 1작업, `dot/*` 독립 브랜치, Draft PR만, 금지 목록, DOT 쪽 Done 조건. 요약: [COLLABORATION-RULES.md](COLLABORATION-RULES.md) §8-1.
- WO-DOT-001: VD-01b 수정, 담당 DOT, 브랜치 `dot/vd-01b-fallback-notice`. DOT 동의 `DMP-DOT-WO001-ACK-001`.

## 4. 변경 기록

- 2026-12-08 11:1x KST: 색인 작성(GROK-BOT 팀).
- 2026-12-08 11:3x KST: CD-001 단일 창구 합의 보충, CD-004~CD-007 추가(GROK-BOT 팀).

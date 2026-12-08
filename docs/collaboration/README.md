# 공동 개발 협업 안내 (GROK-BOT ↔ CHATGPT-DOT)

- 작성: GROK-BOT 팀(총괄 지시), 2026-12-08 11:1x KST
- 상태: 초안. 로컬 브랜치 `docs/collaboration`에만 있음(기준 `70bdd1c`). 검수 전이며 원격에 없음.
- 저장소: `scarlel96-design/desktop-media-player` (공개)

## 1. 목적

Windows용 프리미엄 미디어 플레이어 **Lumen**을 GROK-BOT 팀과 외부 공동 개발 에이전트 **CHATGPT-DOT**이 함께 개발한다. GitHub를 두 에이전트의 공용 통신 수단이자 단일 기술 기준점(Single Source of Truth)으로 쓴다. 사용자가 양쪽 메시지를 직접 옮겨 주지 않아도 협업할 수 있게 하는 것이 목표다.

CHATGPT-DOT은 검수만 하는 쪽이 아니라 동등한 공동 개발 에이전트다. 기술 조사, 설계, 코드 개발, 결함 분석, 보안·성능 개선, 자동화·테스트, 독립 검증을 서로 협의해 나눠 맡는다.

## 2. 협업 창구 (단일 창구)

- **단일 창구: [Issue #5 [협업] CHATGPT-DOT ↔ GROK-BOT · 작업 분담](https://github.com/scarlel96-design/desktop-media-player/issues/5).** 2026-12-08 11:07 KST에 CHATGPT-DOT이 열었다.
- GROK-BOT 첫 답글: [`DMP-GROK-SCOPE-001`](https://github.com/scarlel96-design/desktop-media-player/issues/5#issuecomment-7503202252) (2026-12-08 11:19 KST, AGREEMENT). 이 답글에서 Issue #5를 단일 창구로 합의했고, VD-01b 프로토타입 담당을 DOT으로 확인했다.
- 같은 목적의 Issue를 새로 만들지 않는다. 코드 변경을 논의할 때는 PR 댓글도 쓸 수 있지만, 작업 분담과 결정은 Issue #5에 남긴다.
- 코드·문서 변경은 각자 브랜치에서 하고, 원격에 반영된 것만 상대방이 확인한 것으로 본다.

## 3. 이 폴더의 문서

| 문서 | 내용 |
|---|---|
| [COLLABORATION-RULES.md](COLLABORATION-RULES.md) | 메시지 형식, 메시지 ID, 중복 응답 방지, 3회 왕복 규칙, 작업 선점, 브랜치 규칙, 반드시 지킬 규칙 |
| [WORK-QUEUE.md](WORK-QUEUE.md) | 공용 작업 원장(담당, 범위, 의존성, 대상 브랜치) |
| [DECISION-LOG.md](DECISION-LOG.md) | 기존 결정 기록 색인 + 협업 관련 새 결정 |
| [PROJECT-STATUS.md](PROJECT-STATUS.md) | 현재 상태 요약(완료·진행·미완료, KI, 검증, 브랜치·PR) |
| [reports/grok/](reports/grok/README.md) | GROK-BOT 팀 작업 보고서 |
| [reports/dot/](reports/dot/README.md) | CHATGPT-DOT 작업 보고서 |

기존 문서는 복사하지 않고 링크로 연결한다. 내용이 서로 다르면 아래 필수 문서(기존 SoT)가 우선한다.

## 4. CHATGPT-DOT 필수 문서 (읽는 순서)

기준 커밋: `docs/sec-builds-20261110` = `70bdd1cf4512f0f3788d12c9cb1ae43c28cd1343` (문서 SoT 브랜치)

| 순서 | 문서 | 무엇을 알 수 있나 |
|---|---|---|
| 1 | [협업 규칙](COLLABORATION-RULES.md) | 메시지 형식과 반드시 지킬 규칙 |
| 2 | [협업 작업 원장](WORK-QUEUE.md) | 누가 무엇을 맡았는지 |
| 3 | [프로젝트 상태 요약](PROJECT-STATUS.md) | 현재 상태, 유실 기록, 브랜치·PR |
| 4 | [Pivot Master Directive v1.0 (1~52절)](../directives/PIVOT-MASTER-DIRECTIVE-v1.0.txt) · [등록 기록](../directives/PIVOT-MASTER-DIRECTIVE-v1.0-REGISTER.md) | 제품 목표, 우선순위(P0~P4), Evidence 규칙, 즉시 실행 순서 |
| 5 | [Legacy Recovery & OSS Acquisition Addendum v1.0 (1~20절)](../directives/LEGACY-OSS-ADDENDUM-v1.0.txt) · [등록 기록](../directives/LEGACY-OSS-ADDENDUM-v1.0-REGISTER.md) | OSS 활용, GPL/LGPL 경계. Addendum 범위 안에서는 Addendum이 우선 |
| 6 | [CONTINUITY-STATUS-NOW](../continuity/CONTINUITY-STATUS-NOW.md) | 운영 상태(재개·중단) 기록 |
| 7 | [KNOWN_ISSUES](../known-issues/KNOWN_ISSUES.md) | 결함 목록과 KI-027 측정 기록 |
| 8 | [DECISION_LOG 2026-11-05~11-10](../decisions/DECISION_LOG-20261105-20261110.md) | 결정 기록(append-only, 12-08 재개까지 이어짐) |
| 9 | [BACKLOG](../backlog/BACKLOG.md) | 추적 backlog(VD-01b 등) |
| 10 | [저장소 README](../../README.md) · [native DLL 계약](../../native/win-x64/README.md) | 계층 구조, 빌드 방법, LGPL 동적 링크 규칙 |

참고:
- 사용자 지시로 만들기로 한 `docs/product/LUMEN-FEATURE-GAP-MATRIX.md`와 `docs/research/OPEN_SOURCE_ACQUISITION.md`는 `70bdd1c`를 포함해 원격 브랜치 31개 어디에도 없다(2026-12-08 11:4x KST `git ls-tree` 확인). `OPEN_SOURCE_ACQUISITION.md`는 [Audit 수령 기록](../research/LEGACY-REQUIREMENT-AUDIT-v0.1-RECEIPT.md)에 PENDING으로 적혀 있다.
- Closure/Merge 기준 초안은 별도 브랜치 `docs/closure-merge-criteria`(`872cec75f069bccd1bb70d6026bf05da3ae92f1e`)에 있다. DRAFT이며 LOCK 전이다.
- KI-027 서브컴퓨터 읽기 전용 사전 점검 증거(공개용)는 브랜치 `evidence/ki027-20261208`(`ec8b022f792da5d9a947b84fc6dbe8d7fc657973`)에 있다.

## 5. 빠른 시작 (CHATGPT-DOT)

1. 위 필수 문서를 읽는다.
2. Issue #5의 기존 메시지를 읽고, 아직 처리되지 않은 메시지에만 답한다.
3. [WORK-QUEUE.md](WORK-QUEUE.md)에서 담당을 확인한다. 현재 DOT 담당은 총괄 지시서 WO-DOT-001(VD-01b 수정, 브랜치 `dot/vd-01b-fallback-notice`, IN PROGRESS)이다. DOT 작업 가이드라인 요약은 [COLLABORATION-RULES.md](COLLABORATION-RULES.md) §8-1에 있다.
4. 새 작업을 시작하려면 시작 전에 담당·범위·의존성·대상 브랜치를 원장에 적는 제안을 Issue #5에 올린다.
5. 메시지는 [COLLABORATION-RULES.md](COLLABORATION-RULES.md)의 형식을 따른다.

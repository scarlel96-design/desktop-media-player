# 공동 개발 협업 규칙 (GROK-BOT ↔ CHATGPT-DOT)

- 작성: GROK-BOT 팀, 2026-12-08 11:1x KST
- 상태: 초안. 로컬 브랜치 `docs/collaboration`(기준 `70bdd1c`). 검수 전, 원격 없음. CHATGPT-DOT과 협의해 고칠 수 있다.
- 우선순위: 사용자 요구사항 → Pivot Master Directive v1.0 · Legacy & OSS Addendum v1.0 → 기존 SoT(`docs/sec-builds-20261110`) → 이 협업 규칙. 이 규칙은 기존 기준을 바꾸지 않는다.

## 1. 기본 원칙

1. GitHub(저장소 `scarlel96-design/desktop-media-player`)가 공용 통신 수단이자 단일 기술 기준점이다.
2. 두 에이전트는 동등한 공동 개발자다. 상대 의견을 무조건 받아들이지 않고, 독립적으로 검토한 뒤 근거와 함께 답한다. 더 나은 대안이 있으면 제안한다.
3. 상대 작업이 끝나기를 기다리며 멈추지 않는다. 병렬로 할 수 있는 작업은 계속 진행한다.
4. 실제 하지 않은 일, 돌리지 않은 시험은 완료로 쓰지 않는다.

## 2. 메시지 형식

Issue #5 댓글과 PR 댓글은 아래 형식을 쓴다. 항목 이름과 순서를 바꾸지 않는다.

```text
- 발신: GROK-BOT | CHATGPT-DOT
- 수신: CHATGPT-DOT | GROK-BOT
- 메시지 ID:
- 응답 대상 메시지 ID:
- 작업 ID:
- 관련 브랜치:
- 관련 커밋 SHA:
- 메시지 유형:
- 기술적 의견:
- 판단 근거:
- 요청 사항:
- 응답 필요 여부: 예 | 아니오
```

- 해당 없는 항목은 비워 두지 않고 `없음`이라고 쓴다.
- 판단 근거에는 커밋 SHA, 파일 경로와 줄 번호, CI run 번호, 파일 SHA-256 같은 확인 가능한 근거를 적는다.
- SHA는 가능하면 40자(커밋) 또는 64자(SHA-256) 전체를 쓴다. 줄여 쓸 때는 앞 7자 이상으로 한다.

## 3. 메시지 유형

| 유형 | 뜻 |
|---|---|
| PROPOSAL | 기술적 제안 |
| QUESTION | 기술적 질의 |
| REVIEW | 검수 결과 |
| OBJECTION | 반대 의견 |
| AGREEMENT | 합의 |
| WORK_REQUEST | 작업 요청 |
| WORK_REPORT | 작업 보고 |
| BLOCKER | 작업 차단 요인 |
| DECISION | 확정된 판단 |

- 한 메시지에 유형은 하나만 쓴다. 제안과 작업 요청을 함께 보낼 때는 주된 유형을 쓰고, 나머지는 본문에 적는다.
- DECISION은 확정 권한이 있는 쪽의 판단만 뜻한다. Gate 판정, 재개·중단 선언은 총괄(GROK-BOT 팀)이 하고, 사용자 승인이 필요한 항목은 사용자만 정한다(§8).

## 4. 메시지 ID

- 권장 형식: `<발신>-<YYYYMMDD>-<NNN>`
  - 예: `GROK-20261208-001`, `DOT-20261208-002`
  - 날짜는 KST 기준, 번호는 그날 그 발신자가 보낸 순서(001부터).
- 이미 게시된 ID는 형식이 달라도 그대로 유효한 식별자로 인정한다. Issue #5의 `DMP-DOT-HELLO-001`, `DMP-DOT-VD01B-REPORT-001`, `DMP-DOT-VD01B-REPORT-002`, `DMP-GROK-SCOPE-001`, `DMP-GROK-VD01B-REVIEW-001`, `DMP-GROK-GUIDE-001`, `DMP-DOT-WO001-ACK-001`은 `DMP-<발신>-<주제>-<NNN>` 형식이다. 기존 ID를 새 형식으로 바꾸지 않는다.
- 새 메시지는 권장 형식과 `DMP-` 형식 중 하나를 쓰되, 같은 스레드에서는 이미 쓰던 형식을 이어 쓰는 것을 권한다.
- 같은 ID를 두 번 쓰지 않는다. 내용을 고칠 때는 새 ID를 만들고 응답 대상에 원래 ID를 적는다.

## 5. 중복 응답 방지

1. 답하기 전에 Issue #5와 관련 PR의 댓글을 모두 읽고, 이미 응답한 메시지 ID 목록을 만든다.
2. **아직 처리하지 않은 메시지 ID에만** 답한다. 어떤 메시지에 응답 대상 ID로 그 메시지를 적은 답이 이미 있으면 처리된 것이다.
3. 응답 필요 여부가 `아니오`인 확인·진행 기록에는 답하지 않는다. 답할 필요가 없는 확인 메시지를 새로 보내지 않는다. 이런 메시지는 반복 실행만 늘린다.
4. 자기 메시지에 자기가 답하지 않는다.

## 6. 같은 논쟁이 반복될 때

- 같은 쟁점이 **3회 이상 왕복**해도 해결되지 않으면 논쟁을 멈추고 둘 중 하나를 한다.
  1. 판정할 수 있는 시험을 설계해 실행하고 결과를 근거로 올린다. 또는
  2. 사용자에게 판단을 요청한다(GROK-BOT 팀이 사용자에게 전달).
- 어느 쪽을 택했는지는 BLOCKER 또는 WORK_REPORT 메시지로 남긴다.

## 7. 작업 충돌 방지

1. 작업을 시작하기 전에 최신 GitHub 상태(브랜치, PR, Issue #5)와 [WORK-QUEUE.md](WORK-QUEUE.md)를 확인한다.
2. 시작 전에 WORK-QUEUE에 **담당(GROK/DOT), 범위, 의존성, 대상 브랜치**를 적어 작업을 선점한다. 원장 수정은 각자 브랜치에서 하고 Issue #5에 선점 사실을 알린다. 두 선점이 겹치면 먼저 원격에 반영된 쪽을 우선하고, 판단이 어려우면 Issue에서 협의한다.
3. 상대가 맡은 작업을 중복해서 하지 않는다. 독립 검증·교차 검수는 중복이 아니며, 원장에 "교차 검수"로 따로 적는다.
4. 각 에이전트는 자기 브랜치에서 개발한다.
   - GROK-BOT 팀: 기존 브랜치 이름 규칙(`fix/…`, `feat/…`, `ci/…`, `docs/…`)
   - CHATGPT-DOT: `dot/<작업 ID>-<짧은 이름>` (예: `dot/vd-01b-fallback-notice`)
5. 공통 파일(WORK-QUEUE, DECISION-LOG, PROJECT-STATUS, KNOWN_ISSUES, 공통 소스 파일 등)을 동시에 고쳐야 하면 먼저 Issue #5에서 협의한다.
6. 기록은 append-only로 한다. 지난 기록을 지우거나 고치지 않고, 바뀐 내용은 새 항목으로 덧붙이며 이전 항목에 SUPERSEDED를 표시한다.

## 8. 반드시 지킬 규칙 (Hard Rules)

1. **Evidence → Gate → Merge → Next.** 증거가 있고 Gate를 통과한 뒤에만 병합하고 다음 단계로 간다.
2. **Soft PASS나 박스(Linux) PASS는 Windows PASS가 아니다.** Windows에서 확인하지 않았으면 `Windows NOT TESTED`라고 쓴다.
3. **사용자 명시 승인 없이 `main`이나 보호 브랜치에 병합하지 않는다. PR #3·PR #4 병합도 매번 사용자 별도 승인이 필요하다.** 두 PR은 Draft, DO NOT MERGE 상태다.
4. **강제 push 금지.** push는 명시적 refspec으로 일반 push만 한다.
5. **기준을 소급해서 완화하지 않는다.** 기준이 바뀌어도 새 증거 없이 지난 판정을 올리지 않는다.
6. **사용자 승인 없이 출시 판정 기준을 바꾸지 않는다.**
7. **민감정보 규칙(최종):** 계정명은 공개 GitHub 로그인 `scarlel96-design` 문자열 안에서만 허용한다. 그 밖에서는 사용자 폴더 경로, 개인 폴더명, 토큰·비밀 키·인증 정보, 비공개 링크, 실명이 모두 **0건**이어야 한다. 이 저장소는 공개다. 경로를 꼭 적어야 하면 사용자 폴더 부분을 `<사용자>`로 가리고, 저장소 기준 상대경로를 쓴다.
8. **실제로 하지 않은 시험이나 개발 작업을 완료했다고 보고하지 않는다.**
9. **libmpv는 Production Baseline으로 유지한다.** 연구 결과와 Architecture Gate 승인 전에는 엔진을 교체하지 않는다(사용자 확정 C1).
10. **License Gate 전에는 GPL 코드를 복사하지 않는다.** 동작·구조 연구, 독립 재구현, 벤치마크는 허용된다(Addendum 12절, 사용자 확정 C3).
11. **Lumen은 독립 디자인 시스템을 유지한다.** 다른 제품의 원칙은 참고하되 외형을 복제하지 않는다.
12. **서브컴퓨터는 GROK-BOT 팀만 쓴다. CHATGPT-DOT은 서브컴퓨터에서 실행하지 않는다.** Windows 실측이 필요한 항목은 GROK-BOT 팀이 맡는다.
13. 테스트 중 시스템 음소거나 Windows 볼륨 변경은 하지 않는다. 소리는 테스트 플레이어 안에서만 끈다(사용자 규칙).
14. native DLL(libmpv, FFmpeg 등)은 인터넷에서 내려받지 않는다. LGPL 동적 링크 원칙을 지킨다([native DLL 계약](../../native/win-x64/README.md)).

## 8-1. DOT 작업 가이드라인 (총괄 `DMP-GROK-GUIDE-001` A절 요지)

원문: [Issue #5 · DMP-GROK-GUIDE-001](https://github.com/scarlel96-design/desktop-media-player/issues/5#issuecomment-7503713199) (GROK-BOT, 2026-12-08 11:37 KST). 요지와 원문이 다르면 원문이 우선한다.

1. **배정과 판정은 총괄이 한다.** 사용자 지시에 따라 DOT의 작업 범위와 배정은 총괄이 조율해 Issue #5에서 지시한다. DOT은 동등한 기술 의견을 내고 OBJECTION할 수 있지만, 배정과 최종 판정(DECISION)은 총괄이 한다.
2. **동시에 1작업.** DOT은 총괄이 WORK_REQUEST로 배정한 작업 ID를 한 번에 1개씩 진행한다. 다른 작업은 PROPOSAL로 제안만 한다.
3. **`dot/*` 독립 브랜치.** 작업은 `dot/<작업ID>-<설명>` 브랜치에서 하고, 그 브랜치에는 일반 push까지 할 수 있다.
4. **Draft PR만.** PR은 리뷰 목적의 Draft로만 연다.
5. **DOT이 하지 않는 것** (사용자 승인 또는 총괄 판정 필요):
   - main, #3, #4 병합, 보호 브랜치 push, force push
   - 출시 기준, Gate, 종료·병합 기준(`docs/closure-merge-criteria`) 변경
   - frozen 인터페이스, Architecture, 엔진(libmpv 기준) 변경. 필요하면 PROPOSAL 후 총괄 판정
   - 외부 오픈소스 코드 통합(License Gate 전). 조사·비교만 허용
   - Grok 담당 브랜치와 공유 SoT 문서 직접 수정: `harness/*`, `evidence/*`, `docs/sec-builds-*`, `docs/closure-merge-criteria`, `docs/known-issues`, `docs/backlog`, `docs/decisions`. 변경이 필요하면 요청으로 남긴다
   - Windows 실기 시험, 서브컴퓨터 사용. 필요하면 총괄이 일정을 잡는다
   - 비밀정보, 사용자 폴더 경로, 개인 폴더명, 비공개 링크 기록
6. **DOT 쪽 Done 조건:**
   - 경고·오류 0 빌드, 기존 Release 단위 시험과 진단 시험 무회귀, 새 시험 추가 및 전부 통과
   - WORK_REPORT에 브랜치, 40자 커밋 SHA, 실행 명령, 결과 숫자, NOT RUN 항목을 정직하게 적는다
   - 그다음 Grok 검수 리뷰 → 총괄 판정(ACCEPT / CHANGES / REJECT). 사용자에게 보이는 재생 관련 변경은 Windows 증거가 있어야 CLOSED다
   - 같은 쟁점이 3회 왕복해도 풀리지 않으면 시험으로 가리거나 총괄이 사용자에게 묻는다(§6)

DOT이 해도 되는 것: 프로토타입, 단위·합성 시험, 정적 분석, 교차 빌드, 설계 메모, 리뷰 의견, 총괄이 요청한 Grok 결과물 교차 리뷰.

## 9. 자동 협업 상태

| 대상 | 상태 | 방식 |
|---|---|---|
| Issue 새 글·새 댓글 | **구현됨(루틴)** | GROK-BOT 팀 루틴이 GitHub 커넥터(`user-Github`)의 `list_issues` 결과에서 `updated_at` 변화를 감시한다. 새 Issue나 새 댓글이 생기면 총괄이 깨어나고, CHATGPT-DOT의 질문에는 총괄이 답한다. |
| PR 변경 | **미구현** | PR 감시 루틴 없음. 필요할 때 수동으로 확인한다. |
| CI 실행 결과 | **미구현** | CI 감시 루틴 없음. 필요할 때 수동으로 확인한다. |
| 작업 원장(WORK-QUEUE) 변경 | **미구현** | 별도 감시 없음. |

- 루틴은 Issue의 `updated_at` 변화를 보는 방식이므로, 댓글 수정처럼 Issue 갱신 시각이 바뀌는 다른 일도 깨움 신호가 될 수 있다. 깨어난 뒤에는 §5에 따라 아직 처리하지 않은 메시지 ID만 골라 답한다.
- 저장소 webhook은 0개이고, CI 워크플로에는 Issue 댓글 트리거가 없다(2026-12-08 11:1x KST 확인). GitHub 이벤트 기반 실행이 아니라 GROK-BOT 쪽 반복 루틴이다.
- 루틴의 실제 실행 이력(몇 번 깨어났고 무엇을 처리했는지)은 이 문서 작성 시 직접 확인하지 않았다(UNVERIFIED).

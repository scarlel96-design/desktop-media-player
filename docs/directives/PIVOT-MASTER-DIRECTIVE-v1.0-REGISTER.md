# Pivot Master Directive v1.0 원본 등록 기록

- 기록: 비서 봇, 2026-11-11 23:0x KST
- 지시: 사용자 "Master Directive v1.0 원본 전체 복구 및 기준 문서 교체 지시"(2026-11-11 22:57 KST, 운영·연속성 관제실), 총괄 등록 요청(23:01 KST)

## 1. 필수 기록 항목 (사용자 지시 5항)
- 문서명·버전: LUMEN PREMIUM PLAYER PIVOT — Grok Bot Master Directive v1.0
- 원본 작성일: 2026-11-06 (문서 내 '기준일: 2026-11-06')
- 복구에 쓴 첨부: 사용자가 총괄과의 1:1 채팅에 첨부한 텍스트 파일(ChatGPT 기록에서 복구했다고 사용자가 밝힘). 총괄 첨부 폴더의 파일명 `d73b9a8887efb4e0e7b2f9ffcd995cf2f17dcac306e6f1f547da00ee382ea450.txt`, 공유 사본 `/workspace/shared-handoff/PIVOT-v1.0-ORIGINAL-FULL-20261106.txt`
- repo 등록본: `docs/directives/PIVOT-MASTER-DIRECTIVE-v1.0.txt` (바이트 단위 그대로 복사, 내용 변경 없음, 확장자도 원본대로 .txt)
- SHA-256: `cd19c4dc37873e8041a90195e6c7ff865b1451e4f9c8940ef683c6c9e113c6af` — 원 첨부, 공유 사본, repo 등록본 세 파일 모두 비서가 직접 계산해 일치
- 크기: 30,952바이트, 1,896줄
- 전체 절 수: 52 (1~52절 제목이 순서대로 하나씩 있음, 비서 grep 확인)
- 누락 여부: 절 제목 기준 누락 없음. 5~13절 제목 존재(5 전체 우선순위 ~ 13 Render Architecture 연구 Track 신설). 본문 문장 단위 대조는 검수 대조 전까지 UNVERIFIED
- 기준 문서 적용 상태: 이 등록본을 Pivot v1.0의 기준 문서로 지정함(사용자 지시). 독립 검수 대조는 PENDING

## 2. 기존 보관본과의 차이 — 기존 보관본 SUPERSEDED
- 기존 보관본: `/workspace/shared-handoff/PIVOT-v1.0-t578u-20261106-PARTIAL.md`, SHA-256 `91f097e76b3b06a7e2d25b1afc1276972fade261f51d05051fb255843249e046`, 5,915바이트 (repo에는 없음, 파일 자체는 수정하지 않고 보존)
- 상태: SUPERSEDED. 앞으로 Pivot 기준 문서로 쓰지 않음.
- 구성(비서 확인): 앞부분에 Pivot 1~4절 제목이 있고, 그 뒤가 바로 14~20절(Feature Gap Matrix, OSS Inventory, Technology Radar, Development Rule, Product Identity Boundary, Immediate Action, Decision Principle)로 이어짐.
- 총괄 확인 사항(총괄에 따름): 11-06 메시지 한 통에 Pivot과 Legacy & OSS Addendum이 이어져 있었고, 보관본은 'Pivot 4절 중간부터 Addendum 13절까지'가 잘린 상태임. 보관본의 14~20절은 Pivot이 아니라 Addendum의 절임.
- 비서 확인: 원본 Pivot에는 "Feature Gap", "Flyleaf", "OSS Inventory"라는 문자열이 한 번도 나오지 않음(grep 0건). 원본 Pivot의 14~20절은 WPF Airspace 정책, Lumen Foundation 방향 변경, Visual Gate, Visual Regression, 접근성, Premium Video Track, Premium Audio Track으로 보관본과 제목이 다름.
- 따라서 이전 보고의 '5~13절 누락'은 Pivot 5~13절만이 아니라 Pivot 4절 뒷부분~52절 전체와 Addendum 1~13절이 빠진 것이었음(총괄 확인에 따름).

## 3. Legacy Recovery & Open Source Acquisition Addendum 상태
- 유효함(사용자 지시). Pivot과 합치지 않고 별도 문서로 유지.
- 보관 사본에 남은 부분: 14~20절만 온전함.
- 1~13절: 원문 누락, UNVERIFIED. 원본 확보 전까지 내용을 추측해 채우지 않음.
- Addendum 원본 파일은 아직 받지 못함. SHA-256 없음(UNRECEIVED).

## 4. 남은 일
- 검수 봇(또는 독립 검증 담당)의 원본·등록본 대조: PENDING
- Pivot 원본과 Addendum 정합성·충돌 검토: Addendum 1~13절 누락 때문에 일부만 가능, PENDING
- 원격 push: 하지 않음. 사용자 승인 후 총괄 지시가 있을 때만 함.

## 5. 보강 (2026-11-11 23:0x KST, 검수 재대조 Low 2건 반영, 총괄 지시)
위 §2와 §4의 내용은 지우지 않고, 이 절이 우선한다.

### 5.1 §2 '구성' 보강 — 보관본의 접합 흔적
- 보관본 117행에 `Window...y는 실제 도입 후보로 볼 수 있다.`라는 접합 흔적이 있음. 원본 Pivot에는 '도입 후보' 문자열이 0건임(비서 grep).
- 보관본 119~130행에 License Gate 확인 목록 조각(`dynamic linking`, `replacement capability`, `license notice`, `source obligations`, `modified library obligations`, `FFmpeg configure flags`, `transitive licenses` / `를 License Gate에서 확인한다.`)이 끼어 있음. 원본 Pivot에는 이 목록과 문장이 0건임. 원본에서 'License Gate'라는 낱말은 1160행과 1670행에만 나오며, 이 목록과는 다른 문장임(비서 grep).
- 보관본 마지막 줄 `향후 사용량 회복되면 최우선으로 검토할것`은 지시서 본문이 아니라 사용자 메모가 붙은 것임(검수에 따름).

### 5.2 §4 PENDING 갱신 — 검수 판정 (검수에 따름, 대상 `d616f9b`)
§4의 '검수 대조 PENDING'은 SUPERSEDED. 판정 번호는 총괄이 전달한 순서 그대로 적음.
- 1: PASS
- 2: PASS (`d616f9b`)
- 3: FAIL — 보관본 4절 잘림. 보관본을 SUPERSEDED로 처리해 해소함.
- 4: PASS
- 5: UNVERIFIED
- 등록본 바이트 동일과 REGISTER 내용 모두 PASS, Low 2건(5.1과 이 절로 반영)(검수에 따름).

### 5.3 문서 간 충돌 C1~C4 — 총괄의 임시 결정, 사용자 확인 전
아래는 총괄의 임시 결정일 뿐이며, 사용자 확인 전이라 확정이 아님.
- C1 Flyleaf: 연구만 하고 migration은 HOLD.
- C2 우선순위: 경쟁사가 가진 기능인지 여부로 정하지 않음.
- C3 Source Reuse: License Gate PASS 전에는 금지.
- C4 Research Track: 동시에 시작하지 않고 재개 순서를 유지함.

## 6. Addendum 상태 갱신 (2026-11-11 23:1x KST, 총괄 지시)
§3의 'Addendum 1~13절 원문 누락(UNVERIFIED), 원본 파일 UNRECEIVED'는 SUPERSEDED.
- Legacy & OSS Addendum 원본 전체(1~20절)를 받아 `docs/directives/LEGACY-OSS-ADDENDUM-v1.0.txt`로 등록함. SHA-256 `87864d81…2ec06`. 상세: `docs/directives/LEGACY-OSS-ADDENDUM-v1.0-REGISTER.md`
- Pivot과 Addendum은 서로 독립된 기준 문서이며, Addendum을 Pivot에 넣지 않음.
- §5.3의 'C1~C4는 총괄 임시 결정, 사용자 확인 전'은 SUPERSEDED. 사용자 확정 내용은 DECISION_LOG 2026-11-11 23:08 KST 항목을 따름.

## 7. 정정 (2026-11-11 23:1x KST, 검수 판정 `ce80513`, 총괄 지시)
- §6의 Addendum SHA 약기 `87864d81…2ec06`은 틀린 표기임(끝 5자가 실제 값과 다름). SUPERSEDED. 전체 값: `87864d81cf30834b3b602c82f6b3b282b5e89607668cfa2b42c70e2d04ec2c06`

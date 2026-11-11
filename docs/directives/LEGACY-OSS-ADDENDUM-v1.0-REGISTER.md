# Legacy Recovery & Open Source Acquisition Addendum 원본 등록 기록

- 기록: 비서 봇, 2026-11-11 23:1x KST
- 요청: 총괄(23:09 KST). 사용자가 원본 전체를 총괄과의 1:1 채팅으로 보냄(총괄에 따름).

## 1. 필수 기록 항목
- 문서명: Lumen Premium Player — Legacy Recovery & Open Source Acquisition Addendum (본문 제목 LUMEN LEGACY RECOVERY & OPEN SOURCE ACQUISITION)
- 버전: 문서 안에 버전 표기 없음. 등록 파일명의 v1.0은 Pivot Master Directive v1.0의 추가 지시서라는 뜻으로 붙인 것임.
- 날짜: 2026-11-06 (Pivot과 같은 11-06 메시지에 이어서 전달된 문서, 총괄에 따름). 문서 안에는 날짜 표기 없음.
- 첨부: 총괄 첨부 폴더의 `d6bb683d4d6378be48073561fca4b57edfece8f1abfed4c404265473bc8d1b02.txt`, 공유 사본 `/workspace/shared-handoff/LEGACY-OSS-ADDENDUM-ORIGINAL-FULL-20261106.txt`
- repo 등록본: `docs/directives/LEGACY-OSS-ADDENDUM-v1.0.txt` (바이트 단위 그대로 복사, 내용 변경 없음)
- SHA-256: `87864d81cf30834b3b602c82f6b3b282b5e89607668cfa2b42c70e2d04ec2c06` — 원 첨부, 공유 사본, repo 등록본을 비서가 직접 계산해 일치. 사용자가 제시한 값과도 일치(총괄에 따름).
- 크기: 8,808바이트, 555줄
- 절 수: 20 (1~20절 제목이 순서대로 하나씩 있음, 비서 grep 확인)
- 우선순위 문구(7행 원문): `기존 지시와 충돌하면 이 문서의 범위 내에서는 본 지시를 우선한다.`
- 적용 상태: Pivot Master Directive v1.0과 서로 독립된 기준 문서로 등록함. Pivot에 합치지 않음. 독립 검수 대조는 PENDING.

## 2. 기존 보관본과의 차이 (14~20절 대조, 비서 diff)
- 대조 범위: 원본 409~555행(14~20절) ↔ 보관본 `PIVOT-v1.0-t578u-20261106-PARTIAL.md`(SHA-256 `91f097e7…9e046`) 135행~끝
- 보관본 1~13절 해당 부분: 보관본에는 Addendum 1~13절이 없음(Pivot 4절 중간에서 Addendum 14절로 바로 이어짐, Pivot REGISTER §2·§5.1 참고).
- 문장 내용: 7개 절 모두 제목과 본문 문장이 일치함.
- 서식 차이(불일치로 기록):
  1. 경로 두 개에 큰따옴표가 붙어 있음 — 보관본 `"docs/product/LUMEN-FEATURE-GAP-MATRIX.md"`, `"docs/research/OPEN_SOURCE_ACQUISITION.md"` / 원본은 따옴표 없음.
  2. 보관본에는 절 사이 구분선 `---`이 7개 더 있음. 원본에는 없음.
  3. 19절 Immediate Action의 6개 항목 앞에 보관본은 `1.`~`6.` 번호가 붙어 있음. 원본은 번호 없음.
  4. 보관본 끝에 빈 줄 1개와 사용자 메모 `향후 사용량 회복되면 최우선으로 검토할것`(줄바꿈 없음)이 붙어 있음. 원본에는 없음.
- 판단: 보관본 14~20절은 서식이 바뀐 사본이며 원문으로 쓰지 않음. 기준은 이 등록본임.

## 3. 남은 일
- 검수 봇(또는 독립 검증 담당)의 원본·등록본 대조: PENDING
- 원격 push: 하지 않음. 사용자 승인 후 총괄 지시가 있을 때만 함.

## 4. 정정과 검수 판정 (2026-11-11 23:1x KST, 검수 판정 `ce80513`, 총괄 지시)
위 §2와 §3의 해당 문장은 지우지 않고, 이 절이 우선한다.

### 4.1 §2 서식 차이 2번 정정
- '절 사이 구분선 `---`이 7개 더 있음'은 SUPERSEDED. 대조 범위(보관본 135행~끝) 안에서는 **6개**임(비서 재계산). 보관본 133행의 `---` 1개는 14절 제목 바로 앞, 대조 범위 밖에 있음. 133행부터 세면 7개임.

### 4.2 §3 검수 판정 (검수에 따름)
§3의 '검수 대조 PENDING'은 SUPERSEDED. 판정 번호는 총괄이 전달한 순서 그대로 적음.
- 1: PASS
- 2: PASS
- 3: 혼합 없음 PASS
- 4: 등록본 바이트 PASS (`ce80513`)
- 5: UNVERIFIED — 사용자 결정 대기 2건이 남음.
  - R1: Lumen 라이선스 미결정
  - R2: URL/HLS/yt-dlp 요구와 SEC-YTDL 보안 기준선의 관계
  - 사용자 결정 전까지는 SEC-YTDL 보안 기준선을 유지함.

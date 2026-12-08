# KI-027 하네스 재작성 명세 r0 (harness/ki027-rebuild)

작성: 수석 엔지니어 봇, 2026-12-08 KST. 근거 SoT: 원격 `docs/sec-builds-20261110`(로컬 사본 `/workspace/scribe-builds`, tip 70bdd1c, 원격 4ae117a)의 `docs/known-issues/KNOWN_ISSUES.md`, `docs/decisions/DECISION_LOG-20261105-20261110.md`. 플레이어 로그 형식 근거는 레포 커밋 `0dd719d`(측정 빌드 B)의 소스.

**Windows NOT TESTED. PS 5.1 NOT TESTED. 서브PC NOT TESTED. 박스 전용 결과물은 Gate 증거가 아니다.**

## 0. 동등성 선언
- 유실된 하네스 `be9974a`(집계기 `55471ff9…`)와 `cbfa9b8`의 바이트 사본이 아니다. 같다고 주장하지 않는다.
- 박스에는 비교할 원본 바이트가 없다. 서브PC 배포본의 SHA 목록(`REFERENCE-SUBPC-DEPLOYED-20261208.tsv`, 2026-12-08 10:47 KST 프리체크 인벤토리에서 발췌)은 참고값이며 이번 재작성 파일과 비교 대상이 아니다(서브PC 파일은 PowerShell, 재작성분은 박스 Python).
- 규칙 표기: **SoT** = SoT 원문에 규칙이 있음. **RECONSTRUCTED** = SoT에 승인·결과 기록은 있으나 규칙 원문이 없어 결과 기록·코드와 모순되지 않게 다시 정의함(검수 확인 필요). **PROPOSED** = 총괄 결정 전 제안, 판정을 바꾸지 않음.

## 1. 범위
| 구성 | r0 | 비고 |
|---|---|---|
| `ki027_aggregate.py` (박스 집계기) | 재작성 | 원본은 박스 전용이었고 유실 |
| `ki027_sha_check.py` (박스 참고 구현) | 신규 | 서브PC `ki027_sha_check.ps1`(SoT SHA `4cf91a87…1d71`) 규칙의 박스 대응. ps1 대체 아님 |
| `tests/fixture_ki027.py`, `tests/mutations.sh` | 재작성 | 합성 로그만 사용 |
| 서브PC 실행부 ps1 15종·seeds (`ki027_run.ps1`, `ki027_matrix.ps1`, `run_matrix.ps1`, `lib.ps1`, `ki027_lib.ps1`, `record_env.ps1`, `capture_gpu.ps1`, `deploy_builds.ps1`, `ki027_visual.ps1` 등) | **재작성 안 함** | 원문이 SoT에 없음. 서브PC에 배포본이 남아 있고 그 SHA가 SoT 기록값과 일치(§6). 처리 방안은 총괄 결정 |

## 2. 지표 R_vo (SoT: plan v0.1, Q4)
- t0 = 첫 `first_frame ok` 줄의 시각. 창 = [t0+10 s, t0+40 s].
- 표본 = `render_path` 줄(모든 phase). 구간 = 연속 표본 쌍. dt = 두 줄 로그 시각 차(엔진 `DateTime.UtcNow` 기반 wall clock, `FormatDropDeltas`와 같은 기준).
- 증가분 = 구간 끝 `frame-drop`(누적 `frame-drop-count`) − 시작 `frame-drop`. `vo-drop`(=`vo-delayed-frame-count`)은 판정에 쓰지 않음(SoT, 검수 (3)).
- R_vo = Σ증가분 / Σdt (포함 구간만).
- 제외 분류(먼저 분류, 그다음 창 적용 — L2 **RECONSTRUCTED**):
  - `DT_NONPOS`: dt ≤ 0 (B5, SoT). dt > 3 s는 포함하고 `GAP_DT>3` 표시(B5, SoT).
  - `RESET`: 증가분 < 0 또는 `frame-drop-reset=1` (SoT 규칙 2 엄격 적용).
  - `TRANSITION`: 구간 안에 `state` 줄 존재. `RESUME_FIRST`: TRANSITION 바로 다음 구간 (**RECONSTRUCTED**, 이름은 SoT P0 출력 `RESUME_FIRST=1, TRANSITION=2`에서).
  - `NA`: `frame-drop=(n/a)`.
- 창 포함 = 구간 전체가 창 안(시작 ≥ t0+10, 끝 ≤ t0+40) (**RECONSTRUCTED**).
- G8: Σdt < 24 s → `INCONCLUSIVE:G8_SUM_DT=x<24` (SoT).
- 창 끝 전 `end_file` → INVALID (**RECONSTRUCTED**, 재생 종료 시 창 성립 불가).

## 3. first_frame 규칙
- B1 (SoT, 총괄 2026-11-25): `first_frame ok` 연속 2줄, 간격 ≤ 50 ms → 1 event. `render_path phase=first_frame` 정확히 1회.
- B1-r2 (승인 SoT: 2026-11-27 02:30 KST 총괄 "KI027-B1-r2 harness Gate PASS", 검수 `B1R2_review_be9974a.txt` PASS, 결과 표기 `VALID (INTERLEAVED)`. 규칙 원문은 SoT에 없음 → **RECONSTRUCTED**):
  - `first_frame ok` 0줄 → `INVALID:NO_FIRST_FRAME`; 3줄 이상 → `INVALID:FIRST_FRAME_COUNT=n`.
  - 2줄이면 간격 0~50 ms 필수(초과 `INVALID:FIRST_FRAME_PAIR_GAP_MS`).
  - 두 줄 사이 허용 이벤트 = `MaybeFirstFrame()`(0dd719d L1071–1086: `_logger.FirstFrame()` → `Raise(OnFirstFrame)`(SynchronizationContext.Post, L1420) → `LogRenderPath("first_frame")` → `ReportHwdec()`)와 그 직후 엔진이 낼 수 있는 이벤트: `render_path`(phase=first_frame만), `hwdec_active`, `hwdec_fallback`, `gpu_device`, `cscale_decision`, `mpv_event`(start_file/end_file 제외), `state`. 그 밖의 이벤트나 `render_path` 다른 phase가 끼면 `INVALID:FIRST_FRAME_NOT_ADJACENT(foreign=…)`.
  - B1의 모든 INVALID 조건(3줄, 50 ms 초과, render_path ff≠1)은 그대로 INVALID. 완화가 아니라 "줄 순서" 조건만 로그 형식 근거로 바꿈.

## 4. B3 diag_opts (SoT: r1 B3, 통합 제안, L9, Q5)
- 대상: 주입 조건 K3~K8(서브PC seeds에 `diag-mpv.txt`가 있는 조건). seeds 디렉터리 미지정·seed 없음 → INVALID(fail-closed).
- `diag_opts` 줄 없음, `none`, `read_error=`, `source=none` → INVALID. `key=rejected` → INVALID.
- 각 `key=accepted value=V set=ok readback=R`에서 R == V 완전 일치(Q5 MATCH-NORMALIZED 불허). 여러 번 나오면 모두 통과(L9). seed의 모든 키가 적용돼야 함.

## 5. 조건·매트릭스 판정
- 유효 3회 이상: 중앙값. 2회: 나쁜 쪽(L1, SoT). 2회 미만: `INCONCLUSIVE (N<2)`.
- Close 기준(Q4, SoT): 유효 3회가 모두 ≤ 1.0/s → `all_valid_le_1.0=true`. KI 판정은 하지 않음(총괄).
- `--power`가 AC가 아니면 조건 전체 `INVALID_ENV`.
- SHA 체크 결과: results 폴더의 `KI027-SHA-CHECK-<pre1|pre2|post>-*.txt`, 마지막 `SHA_CHECK_VERDICT=` 줄 기준(서브PC 사본 `ki027_matrix.ps1` `3902714a…3a91` L41–49와 같은 형식, 2026-12-08 입력 폴더로 확인). PASS 아닌 파일이 하나라도 있거나 pre1·pre2 PASS가 없으면 `REFUSED_PRE`(L48 `if ($v -ne 'PASS') { Refuse … }`의 박스 대응). post 없음 → `BLOCKED (SHA_CHECK_UNRECEIVED(post))`.
- KI-034 any-attempt 규칙(SoT 승인 2026-11-19 02:56): `attempts.csv` 모든 시도 exit 0, 시도마다 `attempt_logs/<run>.out.txt` 존재, 로그만 있고 행이 없으면 `M2_ATTEMPT_ROW_REMOVED`, 시도 행 없는 run 폴더 → BLOCKED. (`attempts.csv` 실제 형식: 따옴표 CSV `clip,build,run,try,judged,exit_code,exit_class,dir,start,end`, P0 원시 zip `3d20ab18…fa4`에서 확인. exit_code≠0 또는 exit_class≠OK → BLOCKED.)
- H1/H2/H3: r0은 자동 판정하지 않음(`NOT_JUDGED`). B4(SoT): 렌더 GPU(`gpu_device`)와 `--display-adapter`가 다르면 `XADAPTER=true`, H2=`NOT_TESTED(XADAPTER, B4)`.
- `ffmpeg_baseline`: 인자 미지정 시 `UNRECORDED`(표시만, PROPOSED 필드).

## 5a. CROSSCHECK (PROPOSED, 표시만)
- diag_summary 창(엔진 L1205–1240: 첫 프레임에서 기준 초기화, 첫 periodic 표본에서 기준 설정, 10 s 이상마다 `(cur−prev)/wall`) 중 [t0+10, t0+40]에 완전히 포함된 창만 사용.
- 그 창들의 span에서 R_vo 표본 증가분 합 N_rvo와 N_diag = Σ(rate×window)를 비교. |N_diag − N_rvo| ≤ 2 drops(span 양끝에서 두 기록이 frame-drop-count를 따로 읽어 끝마다 최대 1건 어긋날 수 있음) → OK, 초과 → `CROSSCHECK_MISMATCH` 표시. 판정(VALID 등)은 바꾸지 않음.

## 6. sha_check (SoT: r1 B2, A+ 64/65)
- 64줄 = harness 29 + B zip 1 + B/x 32 + media 2; Release 포함 65줄.
- 기대 목록 자체 SHA(SoT `7249404b51298f3b1d4ba46a678b36a2507dbf303a4b3a97a01a9010a9de7d26`, 64줄), 줄 수 assert, MATCH == 기대, harness/B\x/media 포함, EXTRA·EXTRA_DIR·`.tmp`/`.part` → BLOCKED, CR 있는 목록 → BLOCKED.
- 참고(대조 아님, 서브PC 인벤토리 기준): 서브PC `KI-027\KI027-EXPECTED-SHA.txt` = `7249404b…7d26`(6396 B), `ki027_sha_check.ps1` = `4cf91a87…1d71`, `record_env.ps1` = `bfb8c670…05c4`, 두 클립 = `5a1eeb77…a2f8`/`5aedcdcc…37c5`. 모두 SoT 기록값과 같은 값.

## 6a. 실 P0 원시 로그 교차검증 (Gate 증거 아님)
- 입력 `results-afterP0.zip` `3d20ab18…fa4`(SoT 값과 같음, 성능 봇이 서브PC에서 가져옴). 결과 `REAL-P0-CROSSVALIDATION-r0.txt`: K0 R_vo 0.0351/0.0701/0.0, M(K0)=0.0351, KP `INCONCLUSIVE:G8_SUM_DT=18.197<24`(RESET 1, RESUME_FIRST 1, TRANSITION 2), MATRIX BLOCKED `SHA_CHECK_UNRECEIVED(post)`, KI034 PASS — SoT 기록 출력값과 모두 같음. 따라서 L2·RESUME_FIRST·TRANSITION·B1-r2 재구성은 이 4개 로그에 대해 예전 집계기와 같은 판정을 냄(4건 한정, 일반 동등성 아님).

## 7. 미복구·UNVERIFIED
- B1-r2·L2·RESUME_FIRST·TRANSITION·attempts.csv 형식·SHA 결과 파일 형식 원문: UNRECOVERED(RECONSTRUCTED로 대체).
- H1/H2/H3 판정 규칙 원문: UNRECOVERED(자동 판정 안 함).
- 예전 CROSSCHECK 정의(0.0491/0.0493 산출식): UNRECOVERED.
- 서브PC ps1 실행부: 재작성 안 함.

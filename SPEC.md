# KI-027 하네스 재작성 명세 r1 (harness/ki027-rebuild)

r1 변경(2026-12-08 11:0x KST 총괄 판정 반영): 서브PC 사본 채택(§1), RECONSTRUCTED-PROVISIONAL 표기와 사용 제한(§0a), CROSSCHECK 총괄 조건부 승인·표시 전용(§5a), §6a 정정, `ffmpeg_baseline` 채택(§5b), 민감정보 스캔 수정(§8).

작성: 수석 엔지니어 봇, 2026-12-08 KST. 근거 SoT: 원격 `docs/sec-builds-20261110`(로컬 사본 `/workspace/scribe-builds`, tip 70bdd1c, 원격 4ae117a)의 `docs/known-issues/KNOWN_ISSUES.md`, `docs/decisions/DECISION_LOG-20261105-20261110.md`. 플레이어 로그 형식 근거는 레포 커밋 `0dd719d`(측정 빌드 B)의 소스.

**Windows NOT TESTED. PS 5.1 NOT TESTED. 서브PC NOT TESTED. 박스 전용 결과물은 Gate 증거가 아니다.**

## 0. 동등성 선언
- 유실된 하네스 `be9974a`(집계기 `55471ff9…`)와 `cbfa9b8`의 바이트 사본이 아니다. 같다고 주장하지 않는다.
- 박스에는 비교할 원본 바이트가 없다. 서브PC 배포본의 SHA 목록(`REFERENCE-SUBPC-DEPLOYED-20261208.tsv`, 2026-12-08 10:47 KST 프리체크 인벤토리에서 발췌)은 참고값이며 이번 재작성 파일과 비교 대상이 아니다(서브PC 파일은 PowerShell, 재작성분은 박스 Python).
- 규칙 표기: **SoT** = SoT 원문에 규칙이 있음. **RECONSTRUCTED-PROVISIONAL** = SoT에 승인·결과 기록은 있으나 규칙 원문이 없어 결과 기록·코드와 모순되지 않게 다시 정의함(검수 확인 필요). **PROPOSED** = 총괄 결정 전 제안, 판정을 바꾸지 않음.

## 0a. RECONSTRUCTED-PROVISIONAL 규칙의 사용 제한 (총괄 판정 2026-12-08 11:07)
- 대상: B1-r2 세부(사이 허용 이벤트), L2 창 포함 방식과 분류 순서, TRANSITION, RESUME_FIRST, END_FILE, H1~H3(자동 판정 안 함). 원문은 레거시 감사 봇이 찾는 중이며 그전까지 이 표기를 유지한다.
- P0 재측정에는 이 규칙을 쓸 수 있다. 다만 이 규칙에 기대어 낸 판정은 **Conditional**로만 둔다.
- 다음 둘 중 하나가 끝나기 전에는 이 규칙으로 낸 판정을 **CLOSED 근거로 쓰지 않는다**: (1) 레거시 감사가 원문을 회수해 대조, (2) P0 로그와 무관한, SPEC만 보고 만든 합성 fixture로 독립 검증.
- 순환 검증 한계: §6a의 실 P0 교차검증은 규칙을 맞출 때 참고한 바로 그 로그 4개로 다시 돌린 것이다. 출력이 같다는 것은 "예전 집계기와 이 4건에서 같은 판정을 낸다"는 것만 보여 줄 뿐, 규칙이 옳다는 증거가 아니다.

## 1. 범위
| 구성 | r0 | 비고 |
|---|---|---|
| `ki027_aggregate.py` (박스 집계기) | 재작성 | 원본은 박스 전용이었고 유실 |
| `ki027_sha_check.py` (박스 참고 구현) | 신규 | 서브PC `ki027_sha_check.ps1`(SoT SHA `4cf91a87…1d71`) 규칙의 박스 대응. ps1 대체 아님 |
| `tests/fixture_ki027.py`, `tests/mutations.sh` | 재작성 | 합성 로그만 사용 |
| 서브PC 실행부 ps1·seeds | **기준 = 서브PC 사본(SHA 일치)**, 재작성 안 함 | 총괄 판정(a). 사본은 `inputs/subpc-20261208/`(dmp-test 상대 경로)에 바이트 그대로 편입. 단 계정 경로(`Users\\<사용자>\\…`)가 들어 있는 9개 파일과 P0 zip은 민감정보 규칙에 따라 **편입하지 않음**(SHA만 `inputs/subpc-20261208/SHA256SUMS.txt`·`INGEST-VERIFY-r1.txt`에 기록, 바이트는 서브PC·box에만). 편입 26개는 SHA256SUMS와 25/25 MATCH + SHA256SUMS 자체 원본과 동일 |

## 2. 지표 R_vo (SoT: plan v0.1, Q4)
- t0 = 첫 `first_frame ok` 줄의 시각. 창 = [t0+10 s, t0+40 s].
- 표본 = `render_path` 줄(모든 phase). 구간 = 연속 표본 쌍. dt = 두 줄 로그 시각 차(엔진 `DateTime.UtcNow` 기반 wall clock, `FormatDropDeltas`와 같은 기준).
- 증가분 = 구간 끝 `frame-drop`(누적 `frame-drop-count`) − 시작 `frame-drop`. `vo-drop`(=`vo-delayed-frame-count`)은 판정에 쓰지 않음(SoT, 검수 (3)).
- R_vo = Σ증가분 / Σdt (포함 구간만).
- 제외 분류(먼저 분류, 그다음 창 적용 — L2 **RECONSTRUCTED-PROVISIONAL**):
  - `DT_NONPOS`: dt ≤ 0 (B5, SoT). dt > 3 s는 포함하고 `GAP_DT>3` 표시(B5, SoT).
  - `RESET`: 증가분 < 0 또는 `frame-drop-reset=1` (SoT 규칙 2 엄격 적용).
  - `TRANSITION`: 구간 안에 `state` 줄 존재. `RESUME_FIRST`: TRANSITION 바로 다음 구간 (**RECONSTRUCTED-PROVISIONAL**, 이름은 SoT P0 출력 `RESUME_FIRST=1, TRANSITION=2`에서).
  - `NA`: `frame-drop=(n/a)`.
- 창 포함 = 구간 전체가 창 안(시작 ≥ t0+10, 끝 ≤ t0+40) (**RECONSTRUCTED-PROVISIONAL**).
- G8: Σdt < 24 s → `INCONCLUSIVE:G8_SUM_DT=x<24` (SoT).
- 창 끝 전 `end_file` → INVALID (**RECONSTRUCTED-PROVISIONAL**, 재생 종료 시 창 성립 불가).

## 3. first_frame 규칙
- B1 (SoT, 총괄 2026-11-25): `first_frame ok` 연속 2줄, 간격 ≤ 50 ms → 1 event. `render_path phase=first_frame` 정확히 1회.
- B1-r2 (승인 SoT: 2026-11-27 02:30 KST 총괄 "KI027-B1-r2 harness Gate PASS", 검수 `B1R2_review_be9974a.txt` PASS, 결과 표기 `VALID (INTERLEAVED)`. 규칙 원문은 SoT에 없음 → **RECONSTRUCTED-PROVISIONAL**):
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

## 5b. ffmpeg_baseline (총괄 채택 2026-12-08 11:0x, fail-closed)
- 형식(`ki027-manifest/1`): `{"ffmpeg_baseline": {"id": "<태그 또는 branch@commit>", "avcodec": "<버전>", "libmpv_sha256": "<64 hex>", "avformat"?, "avutil"?, "native_lock_sha256"?}}`. 비교 키 = 객체 전체(정렬 JSON).
- 출처: run 폴더 `manifest.json`(우선) → results 폴더 `KI027-MANIFEST.json` → `--manifest <파일>`(results 폴더에 manifest가 없을 때만). results 폴더 manifest와 `--manifest`가 둘 다 있으면 `MANIFEST_SOURCE_AMBIGUOUS` → BLOCKED.
- UNKNOWN: 파일 없음, 필드 없음, 파싱 실패, `id`/`avcodec` 비었음, `libmpv_sha256`가 64 hex가 아님, `id`가 문자 그대로 UNKNOWN. **UNKNOWN 실행은 어느 조건에도 병합하지 않는다**(`merge_excluded`에 기록). 하나라도 있으면 `FFMPEG_BASELINE_UNKNOWN(n)` → BLOCKED.
- run manifest와 results manifest가 다르면 그 run은 `INVALID:FFMPEG_BASELINE_CONFLICT`.
- 한 조건 안에 알려진 기준선이 둘 이상이면 `INCONCLUSIVE:MIXED_FFMPEG_BASELINE`(M 없음), 매트릭스 `FFMPEG_BASELINE_MIXED` → BLOCKED.
- `--ffmpeg-baseline <id>`를 주면 id가 다른 run은 병합하지 않고 `FFMPEG_BASELINE_MISMATCH` → BLOCKED.
- 필드를 채우는 방법: 서브PC 사본 `record_env.ps1`(`bfb8c670…05c4`)은 고치지 않는다. **후속: 별도 커밋·검수 필요**(record_env 확장 또는 deploy 단계에서 manifest 생성. 근거 값은 native-lock.json과 `B\\x\\native` DLL filever·libmpv SHA).
- P0(2026-11-27)에는 manifest가 없으므로 그 로그는 UNKNOWN → 병합 안 됨(§6a A).

## 5c. 기대 ffmpeg_baseline (r5, SAA-6, 총괄 확정 2026-12-08 11:42 KST)
- 기대값 파일: `baseline/ffmpeg-baseline-expected.json`(repo 안). 값 출처: `/workspace/evidence/ki027/ffmpeg-baseline-facts-20261208/FFB-FACTS-public.md`(SHA-256 `826b882f…d81f`, 같은 폴더 `SHA256SUMS.txt` `83ea55d1…a11f`로 `sha256sum -c` 3 OK). 대상은 서브PC DIAG `0dd719d` 빌드(BLD-20261111-PHASEA-SECHEVC01-004).
  - `id` = `n7.1.1`, `ffmpeg_version` = `n7.1.1`, `release_basis` = `release-tag`, `ffmpeg_git_commit` = `NOT FOUND`(git commit 문자열 없음).
  - 라이브러리: avcodec 61.19.101, avformat 61.7.100, avutil 59.39.100, avfilter 10.4.100, swresample 5.3.100, swscale 8.3.100. `libmpv` = `v0.40.0`.
  - 출처 zip `source_zip_sha256` = `f3c7cc6b…8ff14`, DLL 7개 SHA(`dll_sha256`: avcodec-61, avfilter-10, avformat-61, avutil-59, swresample-5, swscale-8, libmpv-2), `libmpv_sha256` = libmpv-2.dll SHA.
  - 경로는 넣지 않는다. `source_zip`은 파일명·상대 위치만 적는다. 기대값 파일에 드라이브 절대 경로나 사용자 폴더 경로가 있으면 기대값 오류로 처리한다.
- 비교(r5 원문, **r7에서 §5d로 대체**): `ki027_aggregate.py`는 기본으로 이 파일을 읽고(`--ffmpeg-baseline-expected <파일>`로 바꿀 수 있음) run/results manifest의 `ffmpeg_baseline`과 **객체 전체**를 비교한다(정렬 JSON 문자열). r7부터는 관측 가능한 필드만 비교한다(§5d).
  - 기대값과 같음 → OK(병합 대상).
  - manifest 없음·필드 없음·형식 오류 → `FFMPEG_BASELINE_UNKNOWN` → 병합 안 함, BLOCKED.
  - 기대값과 다름(키 하나라도 다름, 키 빠짐, r1 최소 형식) → `FFMPEG_BASELINE_MISMATCH` → 병합 안 함, BLOCKED.
  - 알려진 기준선이 둘 이상(기대값과 다른 기준선끼리 섞여도) → `FFMPEG_BASELINE_MIXED` / `INCONCLUSIVE:MIXED_FFMPEG_BASELINE`. r5에서 이 판정을 기대값 일치 제외보다 먼저 하도록 고쳤다(r1은 기대값과 다른 run을 먼저 빼서 서로 다른 두 기준선이 섞인 경우를 MIXED로 못 잡는 경우가 있었음. BLOCKED 자체는 r1에서도 MISMATCH로 났다).
  - 기대값 파일이 없거나 필수 키가 빠지면 `FFMPEG_BASELINE_EXPECTED_FILE_ERROR` → BLOCKED(fail-closed).
  - 기존 `--ffmpeg-baseline <id>`(id만 비교)를 함께 주고 그 id가 기대값 파일의 `id`와 다르면 `FFMPEG_BASELINE_CLI_ID_DIFFERS_FROM_EXPECTED` → BLOCKED.
- record_env 대응: repo 안에는 서브PC `record_env.ps1` 대응 스크립트가 없다(서브PC 원본은 계정 경로 때문에 repo 제외, 그대로 둠). 그래서 박스 쪽 대응으로 `baseline/ki027_manifest_baseline.py`를 둔다.
  - ~~`build --results <results>`: 기대값으로 manifest를 만든다~~ → **r7에서 폐지**(기대값 입력 build는 순환이라 총괄 기각). build는 `--observed`만 받는다(§5d).
  - `check --results <results> [--manifest <파일>…]`: results/run/추가 manifest를 기대값과 비교. 0 OK / 3 BLOCKED(UNKNOWN·MISMATCH·CONFLICT) / 2 기대값 오류.
  - 영향 기록(r5): 외부 교차검증용 manifest `tests/fixtures/p0-crossval-manifest.json`은 r1 최소 형식(id·avcodec·avformat·avutil·libmpv_sha256·native_lock_sha256=null)이라 기대값 전체 비교에서는 `FFMPEG_BASELINE_MISMATCH`로 BLOCKED가 된다. 실 P0 로그는 원래 manifest가 없어 UNKNOWN → 병합 안 됨이었고, 이 외부 manifest는 교차검증 전용이었다(§6a). 따라서 새 P0 측정에서는 관측 manifest(§5d)를 써야 한다. 관측 manifest가 아니면(`source`가 `observed`가 아님) FAIL이다.
- 서브PC에서 manifest를 만드는 절차: r7에서 §5d의 관측 방식(ps1 관측 → py build)으로 정한다.
- fixture: `tests/fixture_ki027.py` E1~E15(총 EXPECTED_TOTAL 79 → 94). 변이: `tests/mutations.sh` 33 → 41.

## 5d. 관측 baseline → manifest (r7, 총괄 11:57 KST, 수석 설계: 방법 1 + 방법 2)
- 배경: §8a는 record_env manifest를 새 P0의 선행 조건으로 둔다. 서브PC 절차가 없어 P0 재실행 준비가 멈췄다(증거 `/workspace/evidence/ki027/p0-rerun-20261208/P0-RERUN-STOP-20261208.md`). 기대값으로 manifest를 만드는 방식(r5 `build`)은 순환이라 총괄이 기각했다.
- **관측값 원칙**: manifest의 `ffmpeg_baseline`은 서브PC에서 실제로 읽은 파일(zip 1개, DLL 7개)의 관측값으로만 만든다. 파일에서 직접 관측할 수 없는 값(`ffmpeg_git_commit`, `release_basis`, `build`, `facts_sha256`)은 `"not_observed"`로 적고 관측값이라고 주장하지 않는다. 기대값과의 비교는 **관측 가능한 필드에만** 한다(`id`, `ffmpeg_version`, av* 6개, `libmpv`, `source_zip`, `source_zip_sha256`, `dll_sha256.*`, `libmpv_sha256`).
  - `id`·`ffmpeg_version`은 6개 FFmpeg DLL의 VersionInfo `ProductVersion`이 모두 같을 때 그 값(서브PC 사전점검에서 `n7.1.1` 확인). 다르면 `not_observed`.
  - av* 6개·`libmpv`는 각 DLL의 `FileVersion`.
- (1) `baseline/ki027_observe_baseline.ps1`(방법 1, 서브PC 실행): PS 5.1과 7 대상. `-Root <KI-027을 담은 폴더>`(또는 환경변수 `KI027_ROOT`)와 `-OutFile <observed JSON>`을 받는다. 기본 경로·계정 경로 없음. 고정된 이름 목록(zip `KI-027\B\…DIAG-0dd719d.zip`, `KI-027\B\x\native\win-x64\` 아래 DLL 7개)을 찾아 Get-FileHash SHA256과 VersionInfo(FileVersion·ProductVersion·FileDescription·OriginalFilename)를 읽는다. 기대값 파일은 읽지 않는다.
  - 출력 observed JSON: `schema=ki027-observed-baseline/1`, `observed_at`, `host_sha256`(호스트명 SHA-256, 원문 호스트명 없음), `source="observed"`, `files[]`(`role`, `name`, `rel_path`(Root 기준 상대), `sha256`, `versioninfo`).
  - rc: 0 작성 / 2 사용법 오류·출력 파일 이미 있음(덮어쓰지 않음) / 3 필요한 파일 없음(쓰지 않음).
- (2) `baseline/ki027_manifest_baseline.py build --observed <observed.json> --results <results>`(방법 2, 박스 또는 서브PC): observed JSON만 입력으로 `<results>/KI027-MANIFEST.json`(schema `ki027-manifest/1`, `ffmpeg_baseline.source="observed"`)을 만든다.
  - rc=2 거부: `--observed` 없음, observed가 기대값 파일과 같은 경로 또는 같은 내용, `ffmpeg_baseline` 키가 있는 입력(기대값/manifest 형식), `source` ≠ `observed`, schema 불일치, 필드 누락(`observed_at`·`host_sha256`·`files`, 파일 항목 필드, VersionInfo 4개), zip 1개가 아님, DLL 누락·중복·예상 밖 DLL, SHA 형식 오류, rel_path가 절대 경로·사용자 경로.
  - rc=3: manifest가 이미 있음(덮어쓰지 않음), 또는 만든 manifest가 기대값과 MISMATCH/FAIL.
  - rc=0: 만들고 기대값과 비교해 OK.
  - `check` 모드는 그대로(관측 가능한 필드 비교).
- (3) 집계기 `ki027_aggregate.py`: run/results manifest의 `ffmpeg_baseline`을 기대값과 관측 가능한 필드로 비교한다.
  - 모두 같고 `source=observed` → OK(병합).
  - 관측 가능한 값이 기대값과 다름 → `FFMPEG_BASELINE_MISMATCH` → BLOCKED.
  - 관측 가능한 값이 빠졌거나 `not_observed`이거나 manifest의 `source`가 `observed`가 아님 → `FAIL:OBSERVED_FIELD_MISSING` → 매트릭스 `FAIL`(`FAIL_REASONS`). BLOCKED가 있으면 BLOCKED가 우선.
  - manifest 없음 → UNKNOWN → BLOCKED(기존과 같음).
- 서브PC 실행 절차(P0 전):
  1. 서브PC: `powershell -File <harness>\baseline\ki027_observe_baseline.ps1 -Root <dmp-test> -OutFile <evidence>\observed-baseline.json` (경로는 매개변수. 계정 경로는 `<사용자>`로 표기).
  2. observed JSON을 박스로 복사하고 SHA를 기록.
  3. `python3 baseline/ki027_manifest_baseline.py build --observed <observed-baseline.json> --results <results>` → `<results>/KI027-MANIFEST.json`.
  4. 측정 뒤 `ki027_aggregate.py <results> …`가 이 manifest를 기대값과 비교.
  - 서브PC `record_env.ps1` 원본은 고치지 않는다.
- fixture: `tests/fixture_ki027.py` O1~O19(총 EXPECTED_TOTAL → 115). ps1은 박스에 pwsh가 없어 **pwsh 미실행**, 정적 검사만(`tests/ps1_static_check.txt`).

## 5a. CROSSCHECK (총괄 조건부 승인 2026-12-08 11:0x · 표시 전용 · PROPOSED)
- diag_summary 창(엔진 L1205–1240: 첫 프레임에서 기준 초기화, 첫 periodic 표본에서 기준 설정, 10 s 이상마다 `(cur−prev)/wall`) 중 [t0+10, t0+40]에 완전히 포함된 창만 사용.
- 그 창들의 span에서 R_vo 표본 증가분 합 N_rvo와 N_diag = Σ(rate×window)를 비교. |N_diag − N_rvo| ≤ 2 drops(span 양끝에서 두 기록이 frame-drop-count를 따로 읽어 끝마다 최대 1건 어긋날 수 있다는 이론값) → OK, 초과 → `CROSSCHECK_MISMATCH` 표시.
- **공식 지표는 R_vo 하나다.** diag는 표시만 하고 판정(VALID/INCONCLUSIVE/조건 M/Close 기준)이나 Gate 근거로 쓰지 않는다. 50 ms·24 s·1.0/s 3회 임계값은 그대로다.
- 0이 아닌 차이는 OK여도 모두 출력·기록한다: `CROSSCHECK_DIFF_COUNT(dN=…)`, `CROSSCHECK_DIFF_RATE(diag_rate=… r_vo=…)`, `crosscheck_detail`의 `dN`·`t_diag`·`rate_diff_vs_r_vo`.
- 한계: ±2 drops는 K0처럼 30 s에 0~2 drops인 저율 조건에서는 거의 항상 OK가 되어 **감지력이 낮다**. 그래서 PROPOSED·표시 전용으로만 두며, 허용치를 판정에 쓰거나 바꾸려면 총괄 결정이 필요하다.
- 조건: 검수가 이 변경이 **소급 완화가 아님**을 확인해야 한다.
- 완화가 아닌 근거: 예전 SoT 기록에서도 CROSSCHECK_MISMATCH는 run을 INVALID로 만들지 않았다(K0 run1·run2는 MISMATCH 표시와 함께 VALID로 집계돼 M(K0)에 들어갔다, KNOWN_ISSUES L759·L762). 즉 예전에도 교차검증은 판정 입력이 아니었고, 이번 변경은 표시 규칙만 바꾼다. 판정에 쓰는 R_vo의 정의·창·제외 규칙·임계값(50 ms, 24 s, 1.0/s 3회)은 바뀌지 않았고, 차이 값은 오히려 더 많이(0이 아닌 모든 차이) 기록한다. 따라서 이 변경으로 INVALID나 INCONCLUSIVE였던 run이 VALID가 되거나 M이 바뀌는 경로가 없다.

## 6. sha_check (SoT: r1 B2, A+ 64/65)
- 64줄 = harness 29 + B zip 1 + B/x 32 + media 2; Release 포함 65줄.
- 기대 목록 자체 SHA(SoT `7249404b51298f3b1d4ba46a678b36a2507dbf303a4b3a97a01a9010a9de7d26`, 64줄), 줄 수 assert, MATCH == 기대, harness/B\x/media 포함, EXTRA·EXTRA_DIR·`.tmp`/`.part` → BLOCKED, CR 있는 목록 → BLOCKED.
- 참고(대조 아님, 서브PC 인벤토리 기준): 서브PC `KI-027\KI027-EXPECTED-SHA.txt` = `7249404b…7d26`(6396 B), `ki027_sha_check.ps1` = `4cf91a87…1d71`, `record_env.ps1` = `bfb8c670…05c4`, 두 클립 = `5a1eeb77…a2f8`/`5aedcdcc…37c5`. 모두 SoT 기록값과 같은 값.

## 6a. 실 P0 원시 로그 교차검증 (Gate 증거 아님)
- 입력 `results-afterP0.zip` `3d20ab18…fa4`(115365 B, SoT 값과 같음, box 전용·repo 미편입). 결과 `REAL-P0-CROSSVALIDATION-r1.txt`(r0 기록은 대체됨).
- **정정(r0의 "SoT 기록 출력값과 모두 같음"은 틀림):** 판정 값은 같다 — K0 R_vo 0.0351/0.0701/0.0, M(K0)=0.0351(외부 manifest를 준 경우 B), KP `INCONCLUSIVE:G8_SUM_DT=18.197<24`(RESET 1, RESUME_FIRST 1, TRANSITION 2), MATRIX BLOCKED `SHA_CHECK_UNRECEIVED(post)`, KI034 PASS. 그러나 **CROSSCHECK 표시는 다르다**: SoT KNOWN_ISSUES L762에서 K0 run1·run2는 `CROSSCHECK_MISMATCH`(0.0491 vs 0.0351, 0.0493 vs 0.0701)였고 재작성본은 `CROSSCHECK_OK`다. 이것은 **정의가 바뀌어 생긴 차이**다. 원인은 분모 차이: run1은 같은 drop 1건을 R_vo는 28.53 s, diag는 20.43 s로 나눴고, run2는 두 번째 drop이 diag span 밖(32.7–40 s)에 있었다. 재작성본은 이 차이를 `CROSSCHECK_DIFF_COUNT`·`CROSSCHECK_DIFF_RATE`로 그대로 기록한다.
- manifest 없이 돌리면(A, P0 실제 상태) 4개 run 모두 `FFMPEG_BASELINE_UNKNOWN`이라 병합되지 않고 M(K0)는 없다(§5b).
- 순환 검증 한계는 §0a를 따른다. 일치는 규칙이 옳다는 증거가 아니다.

## 8. 민감정보 스캔 (r1, S1 수정)
- `tests/sensitive_scan.sh <dir>` / `--git-objects <repo>`: 예외 계정 없이 `Users` 폴더 아래 계정 폴더 경로(백슬래시·슬래시 모두)를 모두 잡고, 출력에서 계정 구간을 `<사용자>`로 가린다. 토큰·개인키·이메일(github noreply 제외)도 검사. 개인 폴더명 같은 비공개 패턴은 저장소 밖 파일(`$KI027_SCAN_PRIVATE_PATTERNS`)에서 읽고 `PRIVATE#n` 번호로만 출력한다.
- r0 스캔 파일(`SENSITIVE-SCAN-r0*.txt`)의 계정명은 총괄 승인 이력 재작성(1회 예외)으로 처음 들어간 커밋부터 `<사용자>`로 바꿨다. 새 결과는 `SENSITIVE-SCAN-r1.txt`.

## 8a. 기록 사항 (총괄 판정 2026-12-08 11:1x KST)
- U-21(record_env 등의 Root 하드코딩 매개변수화): 별도 Atomic으로 승인됐으나 **KI-027 측정 뒤로 둔다**.
- `record_env`의 `ffmpeg_baseline` 후속 작업(manifest 생성·기록, 별도 커밋·검수): **새 P0의 선행 조건**이다. 이것이 없으면 새 P0의 실행은 UNKNOWN으로 병합되지 않는다(§5b).
  - r7 갱신: 이 선행 조건은 §5d의 관측 방식으로 채운다(서브PC `ki027_observe_baseline.ps1` → observed JSON → `ki027_manifest_baseline.py build --observed`). 기대값으로 manifest를 만드는 방식은 순환이라 쓰지 않는다. record_env.ps1 원본은 고치지 않는다. 서브PC PS 5.1에서의 ps1 실행은 NOT TESTED.
- 원격 재현(E3): 주장하지 않는다. 이 하네스 repo는 로컬 전용이며 원격에 harness 브랜치가 없다.
- 커밋 작성자: 총괄 1회 추가 예외(11:16)로 8개 커밋의 author/committer를 총괄이 지정한 GitHub noreply 주소(형식 `288264851+<계정>@users.noreply.github.com`)로 재작성(env-filter만, 트리 동일). 스캔은 이 주소 하나만 허용 커밋 이메일로 본다(`tests/sensitive_scan.sh`).

## 8b. 민감정보 스캔 r3 (검수 r2 F1·F2 반영)
- F1: `--git-objects` 모드가 `git cat-file … | scan_stream` 파이프로 scan_stream을 subshell에서 돌려 hits가 사라지던 결함(적중을 출력하고도 SCAN_HITS=0, rc=0)을 고쳤다. 입력은 모두 redirection/process substitution으로 준다. 적중이 하나라도 있으면 rc≠0. 유출 fixture(`tests/scan_fixture.sh`: 임시 repo에 가짜 `C:\User"\"s\leak"\"name\x`와 작성자 `t@exam""ple.org`)와 파이프 회귀 변이(`tests/scan_mutations.sh`)로 확인한다.
- F2(총괄 최종 확정 11:31): 계정명 검사에서 허용하는 것은 공개 GitHub 로그인 문자열(형식 `scar""lel96-design`, 스크립트 안에서 나눠 씀) 하나다. 비공개 패턴 검사 전에, 이 문자열과 정확히 같고 앞뒤가 로그인 문자(`[A-Za-z0-9_-]`)에 인접하지 않은 출현만 뺀다(대소문자 무시). noreply 주소·저장소 URL·작성자 이름 안의 경우는 통과하고, 단독 계정명·`User"\"s\` 경로·앞뒤에 문자가 붙은 로그인 변형은 FAIL이다. 커밋 이메일 허용 목록은 정확한 noreply 주소 하나로 그대로다.
- 정정: r1·r2 보고서의 '객체 스캔 0건' 주장은 F1 결함 때문에 증거로 쓸 수 없다. r3 재측정 값으로 대체한다(보고서 r3).
- 주의: 이 절을 처음 넣은 커밋 `baea18e`의 SPEC.md blob에는 가짜 유출 예시 문자열(가짜 Users 경로, 가짜 작성자 이메일)과 공개 로그인 문자열 원문이 그대로 들어 있다. 이력 재작성이 금지돼 이 blob은 남으므로, 작업 트리를 고쳐도 git 객체 모드 스캔은 계속 이 blob에서 적중한다. 처리(재작성 예외 승인 여부)는 총괄 결정.

## 8c. 민감정보 스캔 r6 (검수 r4/r5 M1·L1 반영, 총괄 지정 rc=2)
- M1(Medium, fail-open): fdc0572까지는 `KI027_SCAN_PRIVATE_PATTERNS`가 미설정이거나 파일이 없으면 비공개 패턴 검사를 조용히 건너뛰고 rc=0이었다. r6부터는 스캔을 시작하기 전에 비공개 패턴 파일을 확인하고, 쓸 수 없으면 스캔하지 않고 끝낸다(파일 모드·객체 모드 공통).
- 예외는 명시적 플래그 `--allow-no-private-patterns`뿐이다(위치 무관). 이때는 `WARN: private patterns not loaded (<사유>)`를 출력하고 비공개 패턴 검사 없이 나머지 검사만 한다.
- `PRIVATE_PATTERNS_LOADED=n`은 항상 출력한다. n은 주석(`#`으로 시작하는 줄)과 빈 줄·공백만 있는 줄을 뺀 유효 패턴 수다. n=0이면 빈 파일로 본다.
- 종료 코드 표(총괄 지정: 패턴 파일 문제는 정확히 rc=2, 적중은 rc=1로 구분):

| rc | 뜻 | 조건 |
|---|---|---|
| 0 | PASS | 스캔을 했고 SCAN_HITS=0 (플래그로 예외를 준 경우 WARN 있음) |
| 1 | 적중 | SCAN_HITS>0 (Users 경로, 토큰, 비허용 이메일, 비공개 패턴) |
| 2 | 스캔 설정 오류(M1, fail-closed) | 비공개 패턴 파일 미설정(UNSET)·없음(MISSING)·빈 파일 또는 주석/공백만(EMPTY)·읽기 불가 또는 일반 파일이 아님(UNREADABLE), 플래그 없음 |

- L1(Low): 객체 모드의 identities 출력에서 작성자·커미터 이름은 항상 `<작성자 가림>`/`<커미터 가림>`으로 바꾼다. 이메일은 허용된 noreply 주소 하나면 그대로 두고, 그 외에는 `sha256:<앞 12 hex>`로 바꾼다. 비공개 패턴 원문은 출력하지 않고 `PRIVATE#n`으로만 적는다(기존과 같음).
- fixture `tests/scan_fixture.sh`: 14 → 33. M1 19건 중 rc=2 정확 확인: 미설정·없음·빈 파일·주석만·디렉터리·읽기 불가(root가 아닐 때)·객체 모드 미설정. 플래그 예외는 rc=0과 WARN. 합성 비공개 패턴은 실행할 때 조합하고 fixture에 원문을 쓰지 않는다. L1 4건.
- 변이 `tests/scan_mutations.sh`: 7 → 17. M1 게이트 제거, 주석/빈 줄 계산, 읽기 실패 무시, 로드 수 미출력, WARN 미출력, 비공개 검사 건너뜀, rc=2→1, L1 이름·커미터 이름·이메일 마스킹 제거.

## 7. 미복구·UNVERIFIED
- B1-r2·L2·RESUME_FIRST·TRANSITION·attempts.csv 형식·SHA 결과 파일 형식 원문: UNRECOVERED(RECONSTRUCTED-PROVISIONAL로 대체).
- H1/H2/H3 판정 규칙 원문: UNRECOVERED(자동 판정 안 함).
- 예전 CROSSCHECK 정의(0.0491/0.0493 산출식): UNRECOVERED.
- 서브PC ps1 실행부: 재작성 안 함.

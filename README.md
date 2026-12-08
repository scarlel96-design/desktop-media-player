# harness-ki027-rebuild

KI-027 하네스 박스 측 재작성 r1(서브PC 사본 일부 편입, ffmpeg_baseline 채택). 명세는 `SPEC.md`. Windows NOT TESTED, PS 5.1 NOT TESTED, 서브PC NOT TESTED.

- 실행: `python3 ki027_aggregate.py <results> --display-adapter <name> --power AC [--seeds <dir>] [--ffmpeg-baseline <id>] [--manifest <file>] --out <dir>`
- 참고 SHA 체크: `python3 ki027_sha_check.py --root <Root> --expected <list> --expected-sha <SoT sha> --expected-lines 64|65`
- 검증: `python3 tests/fixture_ki027.py` (합성 로그, EXPECTED_TOTAL 고정), `bash tests/mutations.sh`, `KI027_SCAN_PRIVATE_PATTERNS=<저장소 밖 파일> bash tests/sensitive_scan.sh <dir>`
- 입력: `inputs/subpc-20261208/`(서브PC 사본, 바이트 보존. 계정 경로가 든 파일은 미편입, `INGEST-VERIFY-r1.txt` 참조), manifest 예시 `tests/fixtures/p0-crossval-manifest.json`(교차검증 전용)
- 예전 P0 결과(run-20261127-0150, 재집계 M(K0)=0.0351 포함)는 재현 불가이며 Gate 증거에서 제외(총괄 결정 2026-12-08). 이 저장소는 그 값을 재현하거나 검증하지 않는다.
- `be9974a`·`cbfa9b8`와 바이트 동등성 주장 없음.

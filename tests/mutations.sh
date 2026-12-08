#!/usr/bin/env bash
# rebuild r0 mutation check: each mutant must make the fixture fail (DETECTED).
set -u; cd "$(dirname "$0")/.."
muts=(
"ki027_aggregate.py|s/B1_MAX_PAIR_MS = 50.0/B1_MAX_PAIR_MS = 100.0/"
"ki027_aggregate.py|s/G8_MIN_SUM_DT = 24.0/G8_MIN_SUM_DT = 20.0/"
"ki027_aggregate.py|s/if b == a + 1:/if True:/"
"ki027_aggregate.py|s/tag = 'DT_NONPOS'  /tag = 'OK'  /"
"ki027_aggregate.py|s/if v != 'PASS':/if False:/"
"ki027_aggregate.py|s/i\['in'\] and i\['tag'\] == 'OK'\]/i['tag'] == 'OK']/"
"ki027_aggregate.py|s/elif n == 2:/elif n == 99:/"
"ki027_aggregate.py|s/if r\['exit_code'\] != '0' or r\['exit_class'\] != 'OK':/if False:/"
"ki027_aggregate.py|s/XC_TOL_DROPS = 2.0/XC_TOL_DROPS = 5.0/"
"ki027_aggregate.py|s/if len(ff) > 2:/if len(ff) > 3:/"
"ki027_aggregate.py|s/if len(rp_ff) != 1:/if len(rp_ff) > 2:/"
"ki027_aggregate.py|s/if l\['ev'\] not in B1R2_ALLOWED_BETWEEN:/if False:/"
"ki027_aggregate.py|s/return 'INVALID:B3_REJECTED(%s)' % key/pass/"
"ki027_aggregate.py|s/and f.get('readback') == f.get('value')//"
"ki027_aggregate.py|s/if pre:\$/if False:/"
"ki027_aggregate.py|s/for p in ('pre1', 'pre2') if p not in seen/for p in () if p not in seen/"
"ki027_aggregate.py|s/reasons.append('M2_ATTEMPT_ROW_REMOVED(%s)' % lg\[:-8\])/pass/"
"ki027_aggregate.py|s/a.power.upper() != 'AC'/False/"
"ki027_aggregate.py|s/elif tag == 'OK' and (d < 0 or/elif tag == 'OK' and (False or/"
"ki027_aggregate.py|s/    if len(keys) > 1 or len(known_keys(\[r for r in rs if r\[.status.\] == .VALID.\])) > 1:/    if False:/"
"ki027_aggregate.py|s/if k in ('UNKNOWN', 'CONFLICT'):/if False:/"
"ki027_aggregate.py|s/return 'CONFLICT', None, 'RUN_VS_RESULTS_MANIFEST_DIFFER'/return rk, ro, 'RUN_MANIFEST'/"
"ki027_aggregate.py|s/excluded.append((r\['run_dir'\], 'FFMPEG_BASELINE_MISMATCH')); continue/pass/"
"ki027_aggregate.py|s/or not HEX64.match(str(b.get('libmpv_sha256') or '').lower()) //"
"ki027_aggregate.py|s/ or str(b.get('id')).strip().upper() == 'UNKNOWN'//"
"ki027_aggregate.py|s/blocked.append('MANIFEST_SOURCE_AMBIGUOUS')/pass/"
"ki027_aggregate.py|s/    if n_unknown:/    if False:/"
"ki027_aggregate.py|s/if abs(ccd\['dN'\]) > 1e-9:/if False:/"
"ki027_aggregate.py|s/if ccd\['rate_diff_vs_r_vo'\] not in (None, 0, 0.0):/if False:/"
"ki027_sha_check.py|s/if len(ent) != a.expected_lines:/if False:/"
"ki027_sha_check.py|s/if sha(a.expected) != a.expected_sha.lower():/if False:/"
"ki027_sha_check.py|s/reasons.append('EXTRA(%s)' % rel); extra += 1/pass/"
"ki027_sha_check.py|s/if b'\\\\r' in raw:/if False:/"
"ki027_aggregate.py|s/    if len(known_keys(all_runs)) > 1:  # mixed/    if False:  # mixed/"
"ki027_aggregate.py|s/        if expected_obj is not None and FFB.canon(r.get(.ffmpeg_baseline.) or {}) != FFB.canon(expected_obj):/        if False:/"
"ki027_aggregate.py|s/    if expected_obj is not None and any(r\[.ffmpeg_baseline_key.\] not in (.UNKNOWN., .CONFLICT.) and FFB.canon/    if False and any(r['ffmpeg_baseline_key'] not in ('UNKNOWN', 'CONFLICT') and FFB.canon/"
"ki027_aggregate.py|s/blocked.append(.FFMPEG_BASELINE_EXPECTED_FILE_ERROR.)/pass/"
"ki027_aggregate.py|s/blocked.append(.FFMPEG_BASELINE_CLI_ID_DIFFERS_FROM_EXPECTED.)/pass/"
"baseline/ki027_manifest_baseline.py|s/    if len(keys) > 1:/    if False:/"
"baseline/ki027_manifest_baseline.py|s/    if a.mode == .build.:/    if False:/"
"baseline/ki027_manifest_baseline.py|s/    if missing:/    if False:/"
)
det=0; tot=0
for m in "${muts[@]}"; do
  f="${m%%|*}"; e="${m#*|}"; tot=$((tot+1))
  rm -rf /tmp/ki027mut && mkdir -p /tmp/ki027mut/tests && cp ki027_aggregate.py ki027_sha_check.py /tmp/ki027mut/ && cp tests/fixture_ki027.py /tmp/ki027mut/tests/ && cp -r baseline /tmp/ki027mut/
  sed -i "$e" "/tmp/ki027mut/$f"
  if cmp -s "$f" "/tmp/ki027mut/$f"; then echo "NOT_APPLIED $f $e"; continue; fi
  if python3 /tmp/ki027mut/tests/fixture_ki027.py >/dev/null 2>&1; then echo "SURVIVED $f $e"; else echo "DETECTED $f $e"; det=$((det+1)); fi
done
echo "MUTATIONS_TOTAL=$tot DETECTED=$det"

#!/usr/bin/env bash
# Mutations of tests/sensitive_scan.sh; each must make tests/scan_fixture.sh fail (DETECTED).
set -u; cd "$(dirname "$0")/.."
det=0; tot=0
run_mut() {  # name old new
  local name="$1" o="$2" nw="$3"; tot=$((tot+1))
  rm -rf /tmp/ki027smut && mkdir -p /tmp/ki027smut/tests && cp tests/sensitive_scan.sh tests/scan_fixture.sh /tmp/ki027smut/tests/
  O="$o" NW="$nw" python3 - <<'PY'
import os
p='/tmp/ki027smut/tests/sensitive_scan.sh'; s=open(p).read(); o=os.environ['O']; n=os.environ['NW']
if o in s: open(p,'w').write(s.replace(o,n,1))
PY
  if cmp -s tests/sensitive_scan.sh /tmp/ki027smut/tests/sensitive_scan.sh; then echo "NOT_APPLIED $name"; return; fi
  if bash /tmp/ki027smut/tests/scan_fixture.sh >/dev/null 2>&1; then echo "SURVIVED $name"; else echo "DETECTED $name"; det=$((det+1)); fi
}
run_mut pipe_regression_F1 'scan_stream "$type:${sha:0:12}" < <(git -C "$repo" cat-file "$type" "$sha")' 'git -C "$repo" cat-file "$type" "$sha" | scan_stream "$type:${sha:0:12}"'
run_mut object_rc_always_zero '[ "$hits" -eq 0 ]' 'true'
run_mut f2_no_login_removal 'perl -0pi -e' 'true -e'
run_mut f2_no_left_boundary '(?<![A-Za-z0-9_-])\Q' '\Q'
run_mut f2_no_right_boundary '\E(?![A-Za-z0-9_-])' '\E'
run_mut users_path_rule_removed '[\\/]+[^\\/"[:space:]<]+' '[\\/]+never_zz'
run_mut email_allow_all_noreply 'grep -v -x -F "$ALLOWED_EMAIL"' 'grep -v -E "@u[s]ers[.]noreply[.]github[.]com$"'
run_mut m1_skip_failclosed_gate 'if [ "$PRIV_STATE" != OK ]; then' 'if false; then'
run_mut m1_comment_blank_counted_as_pattern "/^#/d; /^$/d" ""
run_mut m1_read_failure_ignored 'if ! sed -E' 'if sed -E'
run_mut m1_loaded_count_not_printed 'echo "PRIVATE_PATTERNS_LOADED=$PRIV_N"' 'true'
run_mut m1_warn_not_printed_on_override 'echo "WARN: private patterns not loaded ($PRIV_STATE); --allow-no-private-patterns given, private-pattern check skipped"' 'true'
run_mut m1_private_check_skipped '  if [ "$PRIV_N" -gt 0 ]; then' '  if false; then'
run_mut l1_names_unmasked '% (cnt, em(ae), em(ce)))' '% (cnt, an, em(ce), "x"))'
run_mut l1_other_email_unhashed '"sha256:" + hashlib.sha256(e.encode("utf-8", "surrogateescape")).hexdigest()[:12]' 'e'
run_mut l1_committer_name_unmasked '<커미터 가림>' '%s'
run_mut m1_rc2_changed_to_1 '    exit 2' '    exit 1'
echo "SCAN_MUTATIONS_TOTAL=$tot DETECTED=$det"

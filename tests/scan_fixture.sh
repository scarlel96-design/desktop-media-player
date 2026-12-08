#!/usr/bin/env bash
# Fixture for tests/sensitive_scan.sh (F1 pipe/exit code, F2 exact public-login allowance).
# Leaks are synthetic; literal leak strings are split ('leak''name') so the scan does not flag this file.
set -u
LK='leak''name'; EX='exam''ple.org'
HERE="$(cd "$(dirname "$0")" && pwd)"; SCAN="$HERE/sensitive_scan.sh"
EXP_TOTAL_SCAN=14
R=0; F=0
ok() { R=$((R+1)); echo "PASS $1"; }
bad() { R=$((R+1)); F=$((F+1)); echo "FAIL $1"; }
W=$(mktemp -d)
BS='\'
run() { bash "$SCAN" "$@" >/dev/null 2>&1; echo $?; }
ACC=$( ( [ -n "${KI027_SCAN_PRIVATE_PATTERNS:-}" ] && sed -n '1p' "$KI027_SCAN_PRIVATE_PATTERNS" ) || true )
LOGIN="scar""lel96-design"
NOREPLY="288264851+$LOGIN@user""s.noreply.github.com"
cmt() { git -C "$1" -c user.name="$2" -c user.email="$3" add -A && git -C "$1" -c user.name="$2" -c user.email="$3" commit -q -m "$4"; }

# --- F1: object-mode leak (fake Users path in a blob + author email) ---
G="$W/leakrepo"; git init -q "$G"; printf 'C:%sUsers%s%s%sx\n' "$BS" "$BS" "$LK" "$BS" > "$G/leak.txt"
cmt "$G" t "t@$EX" leak
[ "$(run --git-objects "$G")" = 1 ] && ok OBJ_leak_rc1 || bad OBJ_leak_rc1
bash "$SCAN" --git-objects "$G" 2>/dev/null | grep -q -F "Users${BS}<사용자>" && ok OBJ_leak_line_printed || bad OBJ_leak_line_printed
# --- object mode, leak only in commit message (commit object) ---
G2="$W/leakcommit"; git init -q "$G2"; echo ok > "$G2/a.txt"
cmt "$G2" t "t@$EX" "msg C:${BS}Users${BS}${LK}"
[ "$(run --git-objects "$G2")" = 1 ] && ok OBJ_commit_msg_leak_rc1 || bad OBJ_commit_msg_leak_rc1
# --- clean object repo (allowed noreply author) ---
C="$W/cleanrepo"; git init -q "$C"; echo ok > "$C/a.txt"
cmt "$C" "수석 엔지니어 봇" "$NOREPLY" clean
[ "$(run --git-objects "$C")" = 0 ] && ok OBJ_clean_rc0 || bad OBJ_clean_rc0
# --- file-mode leak ---
D="$W/leakdir"; mkdir -p "$D"; printf 'C:%sUsers%s%s%sx\n' "$BS" "$BS" "$LK" "$BS" > "$D/f.txt"
[ "$(run "$D")" = 1 ] && ok FILE_leak_rc1 || bad FILE_leak_rc1

if [ -n "$ACC" ]; then
  t() { local d="$W/c_$1"; mkdir -p "$d"; printf '%s\n' "$3" > "$d/f.txt"
        [ "$(run "$d")" = "$2" ] && ok "$1" || bad "$1"; }
  t F2_allowed_noreply_passes 0 "author x <$NOREPLY>"
  t F2_public_login_in_repo_url_passes 0 "remote https://github.com/$LOGIN/desktop-media-player"
  t F2_public_login_alone_passes 0 "login=$LOGIN"
  t F2_account_alone_fails 1 "owner $ACC here"
  t F2_account_in_users_path_fails 1 "C:${BS}Users${BS}$ACC${BS}dmp-test"
  t F2_account_prefix_modified_login_fails 1 "x$LOGIN"
  t F2_account_suffix_modified_login_fails 1 "${LOGIN}_"
  t F2_account_prefix_modified_noreply_fails 1 "x$NOREPLY"
  t F2_account_suffix_hyphen_fails 1 "$LOGIN-fork"
else
  for k in 1 2 3 4 5 6 7 8 9; do bad "F2_skipped_no_private_patterns_$k"; done
fi
rm -rf "$W"
echo "SCAN_FIXTURE_TOTAL=$R PASS=$((R-F)) FAIL=$F EXPECTED_TOTAL_SCAN=$EXP_TOTAL_SCAN"
[ "$F" -eq 0 ] && [ "$R" -eq "$EXP_TOTAL_SCAN" ]

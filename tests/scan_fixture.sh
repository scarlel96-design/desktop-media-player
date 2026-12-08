#!/usr/bin/env bash
# Fixture for tests/sensitive_scan.sh (F1 pipe/exit code, F2 exact public-login allowance).
# Leaks are synthetic; literal leak strings are split ('leak''name') so the scan does not flag this file.
set -u
LK='leak''name'; EX='exam''ple.org'
HERE="$(cd "$(dirname "$0")" && pwd)"; SCAN="$HERE/sensitive_scan.sh"
EXP_TOTAL_SCAN=33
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

# --- r6 M1: private-pattern file fail-closed; L1: identities masking ---
# Synthetic private patterns are assembled at run time; nothing forbidden is written literally here.
M="$W/m1"; mkdir -p "$M"
SYN1='zz'"priv"'a1'; SYN2='qq'"priv"'b2'
printf '%s\n%s\n' "$SYN1" "$SYN2" > "$M/priv.txt"
printf '# only a comment\n   \n\t\n' > "$M/comment.txt"; : > "$M/empty.txt"; mkdir "$M/adir"
printf 'owner %s here\n' "$SYN1" > "$M/leak.txt"; mkdir "$M/leakdir"; cp "$M/leak.txt" "$M/leakdir/"
mkdir "$M/cleandir"; echo clean > "$M/cleandir/f.txt"
rc_of() { "$@" >"$M/out.txt" 2>&1; echo $?; }
chk() { [ "$2" = "$3" ] && ok "$1" || bad "$1(got=$2 want=$3)"; }
unset KI027_SCAN_PRIVATE_PATTERNS || true
chk M1_unset_rc2 "$(rc_of bash "$SCAN" "$M/leakdir")" 2
grep -q '^PRIVATE_PATTERNS_LOADED=0' "$M/out.txt" && ok M1_unset_loaded0_printed || bad M1_unset_loaded0_printed
grep -q 'SCAN_ERROR=PRIVATE_PATTERNS_UNSET' "$M/out.txt" && ok M1_unset_error_named || bad M1_unset_error_named
chk M1_missing_rc2 "$(rc_of env KI027_SCAN_PRIVATE_PATTERNS="$M/nope.txt" bash "$SCAN" "$M/leakdir")" 2
chk M1_empty_rc2 "$(rc_of env KI027_SCAN_PRIVATE_PATTERNS="$M/empty.txt" bash "$SCAN" "$M/leakdir")" 2
chk M1_comment_only_rc2 "$(rc_of env KI027_SCAN_PRIVATE_PATTERNS="$M/comment.txt" bash "$SCAN" "$M/leakdir")" 2
chk M1_is_directory_rc2 "$(rc_of env KI027_SCAN_PRIVATE_PATTERNS="$M/adir" bash "$SCAN" "$M/leakdir")" 2
chmod 000 "$M/priv_nr.txt" 2>/dev/null; cp "$M/priv.txt" "$M/priv_nr.txt"; chmod 000 "$M/priv_nr.txt"
if [ "$(id -u)" != 0 ] && ! [ -r "$M/priv_nr.txt" ]; then
  chk M1_unreadable_rc2 "$(rc_of env KI027_SCAN_PRIVATE_PATTERNS="$M/priv_nr.txt" bash "$SCAN" "$M/leakdir")" 2
else
  ok M1_unreadable_rc2_skipped_running_as_root
fi
chmod 600 "$M/priv_nr.txt"
chk M1_flag_override_rc0 "$(rc_of env -u KI027_SCAN_PRIVATE_PATTERNS bash "$SCAN" "$M/leakdir" --allow-no-private-patterns)" 0
grep -q '^WARN: private patterns not loaded (UNSET)' "$M/out.txt" && grep -q '^PRIVATE_PATTERNS_LOADED=0' "$M/out.txt" && ok M1_flag_override_warn_printed || bad M1_flag_override_warn_printed
chk M1_loaded_leak_detected_rc1 "$(rc_of env KI027_SCAN_PRIVATE_PATTERNS="$M/priv.txt" bash "$SCAN" "$M/leakdir")" 1
grep -q '^PRIVATE_PATTERNS_LOADED=2' "$M/out.txt" && ok M1_loaded_count2_printed || bad M1_loaded_count2_printed
chk M1_loaded_clean_rc0 "$(rc_of env KI027_SCAN_PRIVATE_PATTERNS="$M/priv.txt" bash "$SCAN" "$M/cleandir")" 0
printf '# comment\n%s\n\n' "$SYN1" > "$M/mixed.txt"
chk M1_comments_not_counted_loaded1 "$(env KI027_SCAN_PRIVATE_PATTERNS="$M/mixed.txt" bash "$SCAN" "$M/cleandir" 2>&1 | grep -c '^PRIVATE_PATTERNS_LOADED=1')" 1
# object mode M1 (fail-closed before scanning)
G3="$W/m1obj"; git init -q "$G3"; echo ok > "$G3/a.txt"; cmt "$G3" t "t@$EX" ok
chk M1_object_mode_unset_rc2 "$(rc_of env -u KI027_SCAN_PRIVATE_PATTERNS bash "$SCAN" --git-objects "$G3")" 2
# L1: identities masking in object mode
G4="$W/l1repo"; git init -q "$G4"; echo ok > "$G4/a.txt"
NAME_LEAK='zz'"author"'x9'; MAIL_LEAK='zz'"mail"'x9@'"exam""ple.net"
cmt "$G4" "$NAME_LEAK" "$MAIL_LEAK" ok
env KI027_SCAN_PRIVATE_PATTERNS="$M/priv.txt" bash "$SCAN" --git-objects "$G4" > "$M/l1.txt" 2>&1
grep -q -F "$NAME_LEAK" "$M/l1.txt" && bad L1_author_name_masked || ok L1_author_name_masked
grep -q -F "$MAIL_LEAK" "$M/l1.txt" && bad L1_other_email_hashed || ok L1_other_email_hashed
grep -q 'sha256:[0-9a-f]\{12\}' "$M/l1.txt" && ok L1_hash_placeholder_present || bad L1_hash_placeholder_present
C5="$W/l1ok"; git init -q "$C5"; echo ok > "$C5/a.txt"; cmt "$C5" "$NAME_LEAK" "$NOREPLY" ok
env KI027_SCAN_PRIVATE_PATTERNS="$M/priv.txt" bash "$SCAN" --git-objects "$C5" > "$M/l1ok.txt" 2>&1
grep -q -F "<$NOREPLY>" "$M/l1ok.txt" && ! grep -q -F "$NAME_LEAK" "$M/l1ok.txt" && ok L1_allowed_noreply_kept_name_masked || bad L1_allowed_noreply_kept_name_masked
rm -rf "$W"
echo "SCAN_FIXTURE_TOTAL=$R PASS=$((R-F)) FAIL=$F EXPECTED_TOTAL_SCAN=$EXP_TOTAL_SCAN"
[ "$F" -eq 0 ] && [ "$R" -eq "$EXP_TOTAL_SCAN" ]

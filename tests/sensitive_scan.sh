#!/usr/bin/env bash
# KI-027 harness sensitive-data scan (r3): F1 pipe fix + F2 exact public login allowance.
# - Every Windows/Unix "Users\<x>" or "Users/<x>" path is a hit (no account is exempt).
# - Output masks the account segment as <사용자>; private patterns are reported as PRIVATE#n only.
# - Private patterns (Windows account name etc.) come from $KI027_SCAN_PRIVATE_PATTERNS (never committed).
#   Before the private-pattern check, occurrences that are exactly the public GitHub login
#   PUB_LOGIN and are not adjacent to a login character (boundary-checked) are removed.
#   Any other occurrence (standalone, inside a Users path, or a modified login) is a hit.
# - Commit email: only the exact noreply address ALLOWED_EMAIL is allowed.
# - Every input is fed by redirection / process substitution (never a pipe into a function), so hits
#   cannot be lost in a subshell; exit code is non-zero if SCAN_HITS > 0.
# - M1 (fail-closed, r6): if KI027_SCAN_PRIVATE_PATTERNS is unset, missing, unreadable, or has no
#   effective pattern (blank/comment-only lines), the scan stops with rc=2 BEFORE scanning.
#   Only the explicit flag --allow-no-private-patterns allows it, and then WARN is printed.
#   PRIVATE_PATTERNS_LOADED=n is always printed.
# - L1 (r6): object-mode identities output masks author/committer names, and any email other than the
#   allowed noreply becomes sha256:<12 hex> (the allowed noreply stays as is).
# Usage: tests/sensitive_scan.sh <dir>                 # plain files
#        tests/sensitive_scan.sh --git-objects <repo>  # every object (commits, trees, blobs), reachable or not
#        [--allow-no-private-patterns] may be given anywhere (M1 exception, prints WARN)
set -u
mask() { sed -E 's#(Users[\\/]+)[^\\/"[:space:]<]+#\1<사용자>#Ig'; }
U='[Uu][Ss][Ee][Rr][Ss]'   # spelled as a class so this file does not match itself
PATS=(-e "${U}"'[\\/]+[^\\/"[:space:]<]+' -e 'ghp_[A-Za-z0-9]{20,}' -e 'github[_]pat_' -e 'gho_[A-Za-z0-9]{20,}' -e 'AKIA[0-9A-Z]{16}' -e 'BEGIN [A-Z ]*PRIVATE KEY' -e 'xox[bpas]-[A-Za-z0-9-]+')
EMAIL='[A-Za-z0-9._%+-]+(@|(^|[^A-Za-z0-9._%+-])[(]at[)])[A-Za-z0-9-]+(\.[A-Za-z0-9-]+)+'   # '@' or '(at)' form
ALLOWED_EMAIL="288264851+scar""lel96-design@user""s.noreply.github.com"
PUB_LOGIN="scar""lel96-design"
LOGIN_CHARS='[A-Za-z0-9_-]'   # GitHub login characters; adjacency = modified login = not removed
# --- M1: private-pattern file must be loaded (fail-closed) ---
ALLOW_NOPRIV=0; args=()
for a in "$@"; do
  if [ "$a" = "--allow-no-private-patterns" ]; then ALLOW_NOPRIV=1; else args+=("$a"); fi
done
set -- "${args[@]+"${args[@]}"}"
PRIV_FILE="${KI027_SCAN_PRIVATE_PATTERNS:-}"
PRIV_STATE=OK
if [ -z "$PRIV_FILE" ]; then PRIV_STATE=UNSET
elif [ ! -e "$PRIV_FILE" ]; then PRIV_STATE=MISSING
elif [ ! -f "$PRIV_FILE" ] || [ ! -r "$PRIV_FILE" ]; then PRIV_STATE=UNREADABLE
fi
PRIV_CLEAN=""
if [ "$PRIV_STATE" = OK ]; then
  PRIV_CLEAN=$(mktemp)
  if ! sed -E 's/^[[:space:]]+//; s/[[:space:]]+$//; /^#/d; /^$/d' "$PRIV_FILE" > "$PRIV_CLEAN" 2>/dev/null; then PRIV_STATE=UNREADABLE
  fi
fi
PRIV_N=0; [ -n "$PRIV_CLEAN" ] && [ -f "$PRIV_CLEAN" ] && PRIV_N=$(wc -l < "$PRIV_CLEAN" | tr -d ' ')
[ "$PRIV_STATE" = OK ] && [ "$PRIV_N" -eq 0 ] && PRIV_STATE=EMPTY
if [ "$PRIV_STATE" != OK ]; then
  if [ "$ALLOW_NOPRIV" = 1 ]; then
    echo "WARN: private patterns not loaded ($PRIV_STATE); --allow-no-private-patterns given, private-pattern check skipped"
  else
    echo "PRIVATE_PATTERNS_LOADED=0"
    echo "SCAN_ERROR=PRIVATE_PATTERNS_$PRIV_STATE (fail-closed, M1; use --allow-no-private-patterns to override)"
    [ -n "$PRIV_CLEAN" ] && rm -f "$PRIV_CLEAN"
    exit 2
  fi
fi
echo "PRIVATE_PATTERNS_LOADED=$PRIV_N"
hits=0
scan_stream() {  # $1 label; stdin content
  local label="$1" tmp; tmp=$(mktemp); cat > "$tmp"
  local h; h=$(rg -n -i "${PATS[@]}" "$tmp" | mask | sed "s#^#$label:#"); [ -n "$h" ] && { echo "$h"; hits=$((hits+$(echo "$h" | wc -l))); }
  h=$(rg -o "$EMAIL" "$tmp" | grep -v -x -F "$ALLOWED_EMAIL" | sed "s#^#$label:EMAIL:#"); [ -n "$h" ] && { echo "$h" | sed -E 's/:[^:@]+@/:<masked>@/'; hits=$((hits+$(echo "$h" | wc -l))); }
  if [ "$PRIV_N" -gt 0 ]; then
    # F2: blank out exact, boundary-checked public login occurrences (case-insensitive), then test private patterns
    perl -0pi -e 's/(?<![A-Za-z0-9_-])\Q$ENV{__PUB}\E(?![A-Za-z0-9_-])/"#" x length($&)/gie' "$tmp" 2>/dev/null || true
    local i=0; while IFS= read -r p; do i=$((i+1))
      local c; c=$(grep -c -i -F -- "$p" "$tmp"); [ "$c" != 0 ] && { echo "$label:PRIVATE#$i count=$c"; hits=$((hits+c)); }
    done < "$PRIV_CLEAN"; fi
  rm -f "$tmp"
}
export __PUB="$PUB_LOGIN"
if [ "${1:-}" = "--git-objects" ]; then
  repo="$2"; n=0
  while read -r sha type size; do n=$((n+1)); scan_stream "$type:${sha:0:12}" < <(git -C "$repo" cat-file "$type" "$sha"); done < <(git -C "$repo" cat-file --batch-all-objects --batch-check='%(objectname) %(objecttype) %(objectsize)')
  echo "SCANNED_OBJECTS=$n"
  echo "git log --all identities (L1: names masked, non-allowed emails -> sha256:<12 hex>):"
  git -C "$repo" log --all --format='%an%x1f%ae%x1f%cn%x1f%ce' | sort | uniq -c | L1_ALLOWED="$ALLOWED_EMAIL" python3 -c '
import sys, os, hashlib
ok = os.environ["L1_ALLOWED"].lower()
def em(e):
    return e if e.lower() == ok else "sha256:" + hashlib.sha256(e.encode("utf-8", "surrogateescape")).hexdigest()[:12]
for line in sys.stdin:
    line = line.rstrip("\n")
    cnt, rest = line.strip().split(" ", 1) if " " in line.strip() else ("0", line)
    f = rest.split("\x1f")
    if len(f) != 4: print("  %s <unparsed>" % cnt); continue
    an, ae, cn, ce = f
    print("  %s <작성자 가림> <%s> | <커미터 가림> <%s>" % (cnt, em(ae), em(ce)))
'
else
  dir="$1"; n=0
  while IFS= read -r -d '' f; do n=$((n+1)); scan_stream "${f#$dir/}" < "$f"; done < <(find "$dir" -type f -not -path '*/.git/*' -print0 | sort -z)
  echo "SCANNED_FILES=$n"
fi
echo "SCAN_HITS=$hits"
[ -n "$PRIV_CLEAN" ] && rm -f "$PRIV_CLEAN"
[ "$hits" -eq 0 ]

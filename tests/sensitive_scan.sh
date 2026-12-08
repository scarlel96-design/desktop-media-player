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
# Usage: tests/sensitive_scan.sh <dir>                 # plain files
#        tests/sensitive_scan.sh --git-objects <repo>  # every object (commits, trees, blobs), reachable or not
set -u
mask() { sed -E 's#(Users[\\/]+)[^\\/"[:space:]<]+#\1<사용자>#Ig'; }
U='[Uu][Ss][Ee][Rr][Ss]'   # spelled as a class so this file does not match itself
PATS=(-e "${U}"'[\\/]+[^\\/"[:space:]<]+' -e 'ghp_[A-Za-z0-9]{20,}' -e 'github[_]pat_' -e 'gho_[A-Za-z0-9]{20,}' -e 'AKIA[0-9A-Z]{16}' -e 'BEGIN [A-Z ]*PRIVATE KEY' -e 'xox[bpas]-[A-Za-z0-9-]+')
EMAIL='[A-Za-z0-9._%+-]+(@|(^|[^A-Za-z0-9._%+-])[(]at[)])[A-Za-z0-9-]+(\.[A-Za-z0-9-]+)+'   # '@' or '(at)' form
ALLOWED_EMAIL="288264851+scar""lel96-design@user""s.noreply.github.com"
PUB_LOGIN="scar""lel96-design"
LOGIN_CHARS='[A-Za-z0-9_-]'   # GitHub login characters; adjacency = modified login = not removed
hits=0
scan_stream() {  # $1 label; stdin content
  local label="$1" tmp; tmp=$(mktemp); cat > "$tmp"
  local h; h=$(rg -n -i "${PATS[@]}" "$tmp" | mask | sed "s#^#$label:#"); [ -n "$h" ] && { echo "$h"; hits=$((hits+$(echo "$h" | wc -l))); }
  h=$(rg -o "$EMAIL" "$tmp" | grep -v -x -F "$ALLOWED_EMAIL" | sed "s#^#$label:EMAIL:#"); [ -n "$h" ] && { echo "$h" | sed -E 's/:[^:@]+@/:<masked>@/'; hits=$((hits+$(echo "$h" | wc -l))); }
  if [ -n "${KI027_SCAN_PRIVATE_PATTERNS:-}" ] && [ -f "$KI027_SCAN_PRIVATE_PATTERNS" ]; then
    # F2: blank out exact, boundary-checked public login occurrences (case-insensitive), then test private patterns
    perl -0pi -e 's/(?<![A-Za-z0-9_-])\Q$ENV{__PUB}\E(?![A-Za-z0-9_-])/"#" x length($&)/gie' "$tmp" 2>/dev/null || true
    local i=0; while IFS= read -r p; do i=$((i+1)); [ -z "$p" ] && continue
      local c; c=$(grep -c -i -F -- "$p" "$tmp"); [ "$c" != 0 ] && { echo "$label:PRIVATE#$i count=$c"; hits=$((hits+c)); }
    done < "$KI027_SCAN_PRIVATE_PATTERNS"; fi
  rm -f "$tmp"
}
export __PUB="$PUB_LOGIN"
if [ "${1:-}" = "--git-objects" ]; then
  repo="$2"; n=0
  while read -r sha type size; do n=$((n+1)); scan_stream "$type:${sha:0:12}" < <(git -C "$repo" cat-file "$type" "$sha"); done < <(git -C "$repo" cat-file --batch-all-objects --batch-check='%(objectname) %(objecttype) %(objectsize)')
  echo "SCANNED_OBJECTS=$n"
  echo "git log --all identities:"; git -C "$repo" log --all --format='%an <%ae> | %cn <%ce>' | sort | uniq -c | mask
else
  dir="$1"; n=0
  while IFS= read -r -d '' f; do n=$((n+1)); scan_stream "${f#$dir/}" < "$f"; done < <(find "$dir" -type f -not -path '*/.git/*' -print0 | sort -z)
  echo "SCANNED_FILES=$n"
fi
echo "SCAN_HITS=$hits"
[ "$hits" -eq 0 ]

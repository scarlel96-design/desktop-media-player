#!/usr/bin/env python3
"""KI-027 fail-closed SHA check, box-side reference (rebuild r0).

Box/python counterpart of the sub-PC ki027_sha_check.ps1 rules (plan r1 B2):
 (1) expected line count asserted (64 without Release, 65 with) and MATCH == expected,
 (2) harness\\, B\\x\\ and media\\ are all covered,
 (3) the expected-list file itself is SHA-checked against the SoT value,
 (4) EXTRA files / EXTRA_DIR under covered roots -> BLOCKED.
Not a translation of the lost/sub-PC .ps1; no byte equivalence claimed.
List line format: <sha256><TAB or 2 spaces><relpath with \\ or />.
"""
import argparse, hashlib, os, re, sys

COVERED = ('harness', os.path.join('B', 'x'), 'media')
ROOT_FILES = ('ki027_sha_check.ps1',)  # root-level files allowed if listed


def sha(p):
    h = hashlib.sha256()
    with open(p, 'rb') as f:
        for b in iter(lambda: f.read(1 << 20), b''):
            h.update(b)
    return h.hexdigest()


def main(argv=None):
    ap = argparse.ArgumentParser()
    ap.add_argument('--root', required=True)
    ap.add_argument('--expected', required=True)
    ap.add_argument('--expected-sha', required=True, help='SoT SHA-256 of the expected list')
    ap.add_argument('--expected-lines', type=int, required=True, choices=(64, 65))
    ap.add_argument('--phase', default='pre', choices=('pre', 'post'))
    a = ap.parse_args(argv)
    reasons = []
    if sha(a.expected) != a.expected_sha.lower():
        reasons.append('EXPECTED_LIST_SHA_MISMATCH')
    raw = open(a.expected, 'rb').read()
    if b'\r' in raw:
        reasons.append('EXPECTED_LIST_HAS_CR')
    ent = {}
    for ln in raw.decode('utf-8').splitlines():
        if not ln.strip():
            continue
        m = re.match(r'^([0-9a-fA-F]{64})(?:\t|  )(.+)$', ln)
        if not m:
            reasons.append('EXPECTED_LINE_UNPARSEABLE'); continue
        rel = m.group(2).replace('\\', '/').strip()
        if rel in ent:
            reasons.append('EXPECTED_DUPLICATE(%s)' % rel)
        ent[rel] = m.group(1).lower()
    if len(ent) != a.expected_lines:
        reasons.append('EXPECTED_COUNT=%d!=%d' % (len(ent), a.expected_lines))
    for need in ('harness/', 'B/x/', 'media/'):
        if not any(k.startswith(need) for k in ent):
            reasons.append('COVERAGE_MISSING(%s)' % need)
    match = 0
    for rel, h in sorted(ent.items()):
        p = os.path.join(a.root, *rel.split('/'))
        if not os.path.isfile(p):
            reasons.append('MISSING(%s)' % rel)
        elif sha(p) != h:
            reasons.append('MISMATCH(%s)' % rel)
        else:
            match += 1
    extra = 0
    listed_dirs = {os.path.dirname(k) for k in ent}
    for c in COVERED:
        base = os.path.join(a.root, c)
        for dp, dns, fns in os.walk(base):
            reld = os.path.relpath(dp, a.root).replace(os.sep, '/')
            if not any(ld == reld or ld.startswith(reld + '/') for ld in listed_dirs):
                reasons.append('EXTRA_DIR(%s)' % reld); extra += 1
            for fn in fns:
                rel = (reld + '/' + fn)
                if rel not in ent:
                    reasons.append('EXTRA(%s)' % rel); extra += 1
    for fn in os.listdir(a.root):
        if os.path.isfile(os.path.join(a.root, fn)) and fn not in ent and fn not in ROOT_FILES \
                and not fn.startswith('KI027-EXPECTED-SHA'):
            reasons.append('EXTRA_ROOT(%s)' % fn); extra += 1
        if fn.endswith(('.tmp', '.part')):
            reasons.append('PARTIAL_FILE(%s)' % fn)
    v = 'PASS' if not reasons and match == a.expected_lines else 'BLOCKED'
    for r in reasons:
        print('REASON %s' % r)
    print('SHA_CHECK_VERDICT=%s expected=%d match=%d extra=%d phase=%s' % (v, a.expected_lines, match, extra, a.phase))
    return 0 if v == 'PASS' else 3


if __name__ == '__main__':
    sys.exit(main())

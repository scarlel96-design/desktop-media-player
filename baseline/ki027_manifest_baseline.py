#!/usr/bin/env python3
"""Build/check a KI-027 run manifest ffmpeg_baseline against the repo expected file (r5).

Box-side counterpart of the sub-PC record_env.ps1 baseline field (record_env.ps1 itself is the
sub-PC copy, excluded from the repo because it contains an account path, and is not modified).

  build  : write <results>/KI027-MANIFEST.json from the expected file (schema ki027-manifest/1)
  check  : compare a manifest's ffmpeg_baseline with the expected one (whole object, exact)

Exit codes: 0 OK / 3 BLOCKED (UNKNOWN, MISMATCH, CONFLICT) / 2 usage or expected-file error.
Paths are parameters; no user paths are embedded.
"""
import argparse, copy, re, json, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
DEFAULT_EXPECTED = os.path.join(HERE, 'ffmpeg-baseline-expected.json')
REQUIRED = ('id', 'ffmpeg_version', 'avcodec', 'avformat', 'avutil', 'avfilter', 'swresample', 'swscale',
            'libmpv', 'source_zip_sha256', 'dll_sha256', 'libmpv_sha256')


def load_expected(path):
    e = json.load(open(path, encoding='utf-8'))['ffmpeg_baseline']
    missing = [k for k in REQUIRED if k not in e]
    if missing:
        raise ValueError('expected file missing keys: %s' % ','.join(missing))
    _zip = e.get('source_zip', '')
    if ':' in _zip or _zip[:2] in ('\\', '//') or re.search(r'(?i)users[\\/]', canon(e)):
        raise ValueError('expected file contains an absolute or user path')
    return e


def canon(b):
    return json.dumps(b, sort_keys=True, ensure_ascii=False)


def read_manifest(path):
    if not path or not os.path.isfile(path):
        return 'UNKNOWN', None
    try:
        b = json.load(open(path, encoding='utf-8-sig')).get('ffmpeg_baseline')
    except (ValueError, AttributeError):
        return 'UNKNOWN', None
    if not isinstance(b, dict):
        return 'UNKNOWN', b
    return 'PRESENT', b


def compare(expected, manifests):
    """manifests: list of (label, path). Returns (verdict, reasons)."""
    reasons, present = [], {}
    for label, p in manifests:
        st, b = read_manifest(p)
        if st == 'UNKNOWN':
            reasons.append('FFMPEG_BASELINE_UNKNOWN(%s)' % label)
        else:
            present[label] = b
    keys = {canon(b) for b in present.values()}
    if len(keys) > 1:
        reasons.append('FFMPEG_BASELINE_CONFLICT(%s)' % ','.join(sorted(present)))
    for label, b in sorted(present.items()):
        if canon(b) != canon(expected):
            diff = sorted(k for k in set(expected) | set(b) if expected.get(k) != b.get(k))
            reasons.append('FFMPEG_BASELINE_MISMATCH(%s:%s)' % (label, ','.join(diff)))
    if reasons:
        v = 'BLOCKED'
    else:
        v = 'OK'
    return v, reasons


def main(argv=None):
    ap = argparse.ArgumentParser()
    ap.add_argument('mode', choices=('build', 'check'))
    ap.add_argument('--expected', default=DEFAULT_EXPECTED)
    ap.add_argument('--results', help='results folder (manifests: KI027-MANIFEST.json and <run>/manifest.json)')
    ap.add_argument('--manifest', action='append', default=[], help='additional manifest to check')
    a = ap.parse_args(argv)
    try:
        expected = load_expected(a.expected)
    except (OSError, ValueError, KeyError) as ex:
        print('EXPECTED_FILE_ERROR=%s' % type(ex).__name__); return 2
    mans = []
    if a.results:
        mans.append(('results', os.path.join(a.results, 'KI027-MANIFEST.json')))
        for d in sorted(os.listdir(a.results)):
            p = os.path.join(a.results, d, 'manifest.json')
            if os.path.isdir(os.path.join(a.results, d)) and os.path.isfile(p):
                mans.append((d, p))
    mans += [('arg%d' % i, p) for i, p in enumerate(a.manifest)]
    if a.mode == 'build':
        if not a.results:
            print('USAGE: build needs --results'); return 2
        out = os.path.join(a.results, 'KI027-MANIFEST.json')
        if os.path.exists(out):
            print('BLOCKED: manifest already exists (no overwrite)'); return 3
        doc = {'schema': 'ki027-manifest/1', 'ffmpeg_baseline': copy.deepcopy(expected),
               'expected_file': os.path.basename(a.expected)}
        os.makedirs(a.results, exist_ok=True)
        with open(out, 'w', encoding='utf-8') as f:
            json.dump(doc, f, ensure_ascii=False, indent=1, sort_keys=True)
        mans = [('results', out)]
    if not mans:
        print('FFMPEG_BASELINE_VERDICT=BLOCKED REASONS=FFMPEG_BASELINE_UNKNOWN(no_manifest)'); return 3
    v, reasons = compare(expected, mans)
    print('FFMPEG_BASELINE_VERDICT=%s REASONS=%s' % (v, ','.join(reasons) or '-'))
    return 0 if v == 'OK' else 3


if __name__ == '__main__':
    sys.exit(main())

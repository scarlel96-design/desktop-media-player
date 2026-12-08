#!/usr/bin/env python3
"""KI-027 manifest ffmpeg_baseline: build from an OBSERVED file, and check manifests against the expected file (r7).

  build --observed <observed.json> --results <results>
        Build <results>/KI027-MANIFEST.json (schema ki027-manifest/1) from the observed JSON written by
        baseline/ki027_observe_baseline.ps1 on the sub-PC. The expected file is NOT an input of build.
        rc=2 if --observed is missing, is the expected file (same path or same bytes), has source != "observed",
        lacks fields, or is malformed. rc=3 if the manifest already exists (no overwrite). Then the built
        manifest is compared with the expected file (0 OK / 3 BLOCKED).
  check [--results <results>] [--manifest <file> ...]
        Compare manifests with the expected file (observable fields only).

Observed-value principle (SPEC §5d): only values that the observed JSON actually contains are
written as observed. Values that cannot be read from files on disk (ffmpeg_git_commit, release_basis,
build, facts_sha256) are written as "not_observed" and are not compared.
Comparison verdicts: OK / MISMATCH (observable value differs -> BLOCKED) /
FAIL:OBSERVED_FIELD_MISSING (observable value absent or "not_observed" in the manifest -> FAIL) /
UNKNOWN (no manifest -> BLOCKED).

Paths are parameters; no user paths are embedded.
"""
import argparse, copy, hashlib, json, os, re, sys

HERE = os.path.dirname(os.path.abspath(__file__))
DEFAULT_EXPECTED = os.path.join(HERE, 'ffmpeg-baseline-expected.json')
NOT_OBSERVED = 'not_observed'
AV_LIBS = ('avcodec', 'avformat', 'avutil', 'avfilter', 'swresample', 'swscale')
DLL_NAMES = ('avcodec-61.dll', 'avfilter-10.dll', 'avformat-61.dll', 'avutil-59.dll',
             'swresample-5.dll', 'swscale-8.dll', 'libmpv-2.dll')
HEX64 = re.compile(r'^[0-9a-f]{64}$')
# expected-file keys that cannot be observed from files on disk
NOT_OBSERVABLE_EXPECTED = ('release_basis', 'ffmpeg_git_commit', 'build', 'facts_sha256')
REQUIRED_EXPECTED = ('id', 'ffmpeg_version') + AV_LIBS + ('libmpv', 'source_zip_sha256', 'dll_sha256', 'libmpv_sha256')


def canon(b):
    return json.dumps(b, sort_keys=True, ensure_ascii=False)


def sha_file(p):
    return hashlib.sha256(open(p, 'rb').read()).hexdigest()


def load_expected(path):
    e = json.load(open(path, encoding='utf-8'))['ffmpeg_baseline']
    missing = [k for k in REQUIRED_EXPECTED if k not in e]
    if missing:
        raise ValueError('expected file missing keys: %s' % ','.join(missing))
    _zip = e.get('source_zip', '')
    if ':' in _zip or _zip[:2] in ('\\', '//') or re.search(r'(?i)users[\\/]', canon(e)):
        raise ValueError('expected file contains an absolute or user path')
    return e


# ---------------- observed JSON -> ffmpeg_baseline ----------------
class ObservedRejected(Exception):
    pass


def load_observed(path, expected_path):
    if not path:
        raise ObservedRejected('OBSERVED_NOT_GIVEN')
    if not os.path.isfile(path):
        raise ObservedRejected('OBSERVED_NOT_FOUND')
    if os.path.realpath(path) == os.path.realpath(expected_path):
        raise ObservedRejected('OBSERVED_IS_EXPECTED_FILE(path)')
    if sha_file(path) == sha_file(expected_path):
        raise ObservedRejected('OBSERVED_IS_EXPECTED_FILE(content)')
    try:
        doc = json.load(open(path, encoding='utf-8-sig'))
    except ValueError:
        raise ObservedRejected('OBSERVED_UNPARSEABLE')
    if not isinstance(doc, dict):
        raise ObservedRejected('OBSERVED_NOT_OBJECT')
    if 'ffmpeg_baseline' in doc:
        raise ObservedRejected('OBSERVED_IS_EXPECTED_OR_MANIFEST(ffmpeg_baseline present)')
    if doc.get('source') != 'observed':
        raise ObservedRejected('OBSERVED_SOURCE_NOT_observed')
    if doc.get('schema') != 'ki027-observed-baseline/1':
        raise ObservedRejected('OBSERVED_SCHEMA_MISMATCH')
    for k in ('observed_at', 'host_sha256', 'files'):
        if k not in doc:
            raise ObservedRejected('OBSERVED_FIELD_MISSING(%s)' % k)
    if not HEX64.match(str(doc['host_sha256']).lower()):
        raise ObservedRejected('OBSERVED_HOST_HASH_MALFORMED')
    files = doc['files']
    if not isinstance(files, list):
        raise ObservedRejected('OBSERVED_FILES_NOT_LIST')
    zips, dlls = [], {}
    for f in files:
        if not isinstance(f, dict) or any(k not in f for k in ('role', 'name', 'rel_path', 'sha256')):
            raise ObservedRejected('OBSERVED_FILE_ENTRY_FIELD_MISSING')
        if not HEX64.match(str(f['sha256']).lower()):
            raise ObservedRejected('OBSERVED_SHA_MALFORMED(%s)' % f.get('name'))
        if os.path.isabs(f['rel_path']) or ':' in f['rel_path'] or re.search(r'(?i)(^|[\\/])users[\\/]', f['rel_path']):
            raise ObservedRejected('OBSERVED_REL_PATH_ABSOLUTE_OR_USER(%s)' % f.get('name'))
        if f['role'] == 'zip':
            zips.append(f)
        elif f['role'] == 'dll':
            vi = f.get('versioninfo')
            if not isinstance(vi, dict) or any(k not in vi for k in ('FileVersion', 'ProductVersion', 'FileDescription', 'OriginalFilename')):
                raise ObservedRejected('OBSERVED_VERSIONINFO_MISSING(%s)' % f.get('name'))
            if f['name'] in dlls:
                raise ObservedRejected('OBSERVED_DLL_DUPLICATE(%s)' % f['name'])
            dlls[f['name']] = f
        else:
            raise ObservedRejected('OBSERVED_ROLE_UNKNOWN')
    if len(zips) != 1:
        raise ObservedRejected('OBSERVED_ZIP_COUNT=%d' % len(zips))
    miss = [d for d in DLL_NAMES if d not in dlls]
    if miss:
        raise ObservedRejected('OBSERVED_DLL_MISSING(%s)' % ','.join(miss))
    extra = [d for d in dlls if d not in DLL_NAMES]
    if extra:
        raise ObservedRejected('OBSERVED_DLL_UNEXPECTED(%s)' % ','.join(sorted(extra)))
    return doc, zips[0], dlls


def _ver(s):
    return str(s or '').strip()


def derive_baseline(zipf, dlls):
    """Observable fields from files[]; non-observable fields = not_observed."""
    b = {'source': 'observed'}
    pvs = [_ver(dlls[d]['versioninfo'].get('ProductVersion')) for d in DLL_NAMES if d != 'libmpv-2.dll']
    ff = pvs[0] if pvs and pvs[0] and len(set(pvs)) == 1 else ''
    b['id'] = ff or NOT_OBSERVED                     # FFmpeg build string = ProductVersion of the 6 FFmpeg DLLs
    b['ffmpeg_version'] = ff or NOT_OBSERVED
    for k in NOT_OBSERVABLE_EXPECTED:
        b[k] = NOT_OBSERVED
    for lib in AV_LIBS:
        name = [d for d in DLL_NAMES if d.startswith(lib + '-')][0]
        b[lib] = _ver(dlls[name]['versioninfo'].get('FileVersion')) or NOT_OBSERVED
    b['libmpv'] = _ver(dlls['libmpv-2.dll']['versioninfo'].get('FileVersion')) or NOT_OBSERVED
    b['source_zip'] = zipf['rel_path']
    b['source_zip_sha256'] = str(zipf['sha256']).lower()
    b['dll_sha256'] = {d: str(dlls[d]['sha256']).lower() for d in DLL_NAMES}
    b['libmpv_sha256'] = b['dll_sha256']['libmpv-2.dll']
    return b


# ---------------- comparison (observable fields only) ----------------
def _flat(d, prefix=''):
    out = {}
    for k, v in d.items():
        kk = prefix + k
        if isinstance(v, dict):
            out.update(_flat(v, kk + '.'))
        else:
            out[kk] = v
    return out


OBSERVABLE_EXPECTED_KEYS = ('id', 'ffmpeg_version') + AV_LIBS + ('libmpv', 'source_zip', 'source_zip_sha256', 'dll_sha256', 'libmpv_sha256')


def compare_observed(expected, b):
    """Returns (verdict, reasons). verdict in OK / MISMATCH / FAIL_MISSING / UNKNOWN."""
    if not isinstance(b, dict):
        return 'UNKNOWN', ['FFMPEG_BASELINE_UNKNOWN']
    if b.get('source') != 'observed':
        return 'FAIL_MISSING', ['OBSERVED_SOURCE_NOT_observed(manifest)']
    exp = {k: v for k, v in expected.items() if k in OBSERVABLE_EXPECTED_KEYS}
    ef, mf = _flat(exp), _flat(b)
    missing, mism = [], []
    for k in sorted(ef):
        if k not in mf or mf[k] in (None, '', NOT_OBSERVED):
            missing.append(k)
        elif str(mf[k]).lower() != str(ef[k]).lower() if 'sha256' in k else mf[k] != ef[k]:
            mism.append(k)
    if mism:
        return 'MISMATCH', ['FFMPEG_BASELINE_MISMATCH(%s)' % ','.join(mism)] + (['FAIL:OBSERVED_FIELD_MISSING(%s)' % ','.join(missing)] if missing else [])
    if missing:
        return 'FAIL_MISSING', ['FAIL:OBSERVED_FIELD_MISSING(%s)' % ','.join(missing)]
    return 'OK', []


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
    """manifests: list of (label, path). Returns (verdict, reasons); verdict BLOCKED unless all OK."""
    reasons, kinds = [], set()
    present = {}
    for label, p in manifests:
        st, b = read_manifest(p)
        if st == 'UNKNOWN':
            reasons.append('FFMPEG_BASELINE_UNKNOWN(%s)' % label); kinds.add('UNKNOWN')
        else:
            present[label] = b
    keys = {canon(b) for b in present.values()}
    if len(keys) > 1:
        reasons.append('FFMPEG_BASELINE_CONFLICT(%s)' % ','.join(sorted(present))); kinds.add('CONFLICT')
    for label, b in sorted(present.items()):
        v, r = compare_observed(expected, b)
        if v != 'OK':
            reasons += ['%s[%s]' % (x, label) for x in r]; kinds.add(v)
    return ('OK' if not reasons else 'BLOCKED'), reasons


def main(argv=None):
    ap = argparse.ArgumentParser()
    ap.add_argument('mode', choices=('build', 'check'))
    ap.add_argument('--expected', default=DEFAULT_EXPECTED)
    ap.add_argument('--observed', default=None, help='observed JSON from ki027_observe_baseline.ps1 (build input)')
    ap.add_argument('--results', help='results folder (manifests: KI027-MANIFEST.json and <run>/manifest.json)')
    ap.add_argument('--manifest', action='append', default=[], help='additional manifest to check')
    a = ap.parse_args(argv)
    try:
        expected = load_expected(a.expected)
    except (OSError, ValueError, KeyError) as ex:
        print('EXPECTED_FILE_ERROR=%s' % type(ex).__name__); return 2
    if a.mode == 'build':
        if not a.observed:
            print('BUILD_REJECTED=OBSERVED_NOT_GIVEN (build takes only --observed; expected values are not a build input)'); return 2
        if not a.results:
            print('USAGE: build needs --results'); return 2
        try:
            doc, zipf, dlls = load_observed(a.observed, a.expected)
        except ObservedRejected as ex:
            print('BUILD_REJECTED=%s' % ex); return 2
        out = os.path.join(a.results, 'KI027-MANIFEST.json')
        if os.path.exists(out):
            print('BLOCKED: manifest already exists (no overwrite)'); return 3
        b = derive_baseline(zipf, dlls)
        m = {'schema': 'ki027-manifest/1', 'ffmpeg_baseline': b,
             'observed': {'observed_at': doc['observed_at'], 'host_sha256': doc['host_sha256'],
                          'observed_sha256': sha_file(a.observed)}}
        os.makedirs(a.results, exist_ok=True)
        with open(out, 'w', encoding='utf-8') as f:
            json.dump(m, f, ensure_ascii=False, indent=1, sort_keys=True)
        v, r = compare_observed(expected, b)
        print('BUILD_WRITTEN=%s COMPARE=%s REASONS=%s' % (os.path.basename(out), v, ','.join(r) or '-'))
        return 0 if v == 'OK' else 3
    mans = []
    if a.results:
        mans.append(('results', os.path.join(a.results, 'KI027-MANIFEST.json')))
        for d in sorted(os.listdir(a.results)):
            p = os.path.join(a.results, d, 'manifest.json')
            if os.path.isdir(os.path.join(a.results, d)) and os.path.isfile(p):
                mans.append((d, p))
    mans += [('arg%d' % i, p) for i, p in enumerate(a.manifest)]
    if not mans:
        print('FFMPEG_BASELINE_VERDICT=BLOCKED REASONS=FFMPEG_BASELINE_UNKNOWN(no_manifest)'); return 3
    v, reasons = compare(expected, mans)
    print('FFMPEG_BASELINE_VERDICT=%s REASONS=%s' % (v, ','.join(reasons) or '-'))
    return 0 if v == 'OK' else 3


if __name__ == '__main__':
    sys.exit(main())

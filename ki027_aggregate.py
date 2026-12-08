#!/usr/bin/env python3
"""KI-027 box-side aggregator, rebuild r0 (harness/ki027-rebuild).

Rebuilt from SoT records (docs/sec-builds-20261110 ~bd1c897/4ae117a) after the
original harness (be9974a) was lost. This is NOT a byte copy of the lost
ki027_aggregate.py (55471ff9...) and no equivalence is claimed. Rules whose exact
original text is unrecovered are marked RECONSTRUCTED in SPEC.md.

Metric R_vo (official, plan v0.1 / Q4): frame-drop-count increase per second of
sampled playback inside [t0+10s, t0+40s], t0 = first `first_frame ok` line.
"""
import argparse, json, os, re, statistics, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'baseline'))
import ki027_manifest_baseline as FFB
from datetime import datetime, timedelta

LINE_RE = re.compile(r'^(\d{4}-\d\d-\d\d \d\d:\d\d:\d\d\.\d{3}) ([+-]\d\d:\d\d) \[(\w+)\] (\S+) ?(.*)$')
RUN_RE = re.compile(r'^(K\d+|K1-N|KP)-([A-Z0-9]+)_([AB])_run(\d+)_try(\d+)$')
W0, W1 = 10.0, 40.0          # window offsets from t0 (s)
G8_MIN_SUM_DT = 24.0          # minimum included seconds
B1_MAX_PAIR_MS = 50.0         # first_frame pair gap
GAP_FLAG_DT = 3.0             # B5: dt>3 included but flagged
CLOSE_LIMIT = 1.0             # Q4
XC_TOL_DROPS = 2.0            # PROPOSED crosscheck tolerance (count, format-derived)
INJECT_CONDS = {'K3', 'K4', 'K5', 'K6', 'K7', 'K8'}
# B1-r2 (RECONSTRUCTED): events allowed between the two first_frame lines; they are
# exactly what MaybeFirstFrame() and the posted observer can emit in that gap.
B1R2_ALLOWED_BETWEEN = {'render_path', 'hwdec_active', 'hwdec_fallback', 'gpu_device',
                        'cscale_decision', 'mpv_event', 'state'}
B1R2_FORBIDDEN_MPV = ('start_file', 'end_file')


def parse_log(path):
    out = []
    with open(path, encoding='utf-8', errors='replace') as f:
        for n, raw in enumerate(f, 1):
            m = LINE_RE.match(raw.rstrip('\r\n'))
            if not m:
                continue
            hh, mm = int(m.group(2)[1:3]), int(m.group(2)[4:6])
            sign = -1 if m.group(2)[0] == '-' else 1
            ts = datetime.strptime(m.group(1), '%Y-%m-%d %H:%M:%S.%f') - sign * timedelta(hours=hh, minutes=mm)
            out.append({'n': n, 't': ts, 'level': m.group(3), 'ev': m.group(4), 'msg': m.group(5)})
    return out


def kv(msg):
    return dict(re.findall(r'([A-Za-z0-9_\-]+)=(\S+)', msg))


def check_b1(lines):
    """Returns (status, t0, detail). status in VALID_ADJACENT / VALID_INTERLEAVED / INVALID:*"""
    ff = [i for i, l in enumerate(lines) if l['ev'] == 'first_frame' and l['msg'].strip() == 'ok']
    rp_ff = [l for l in lines if l['ev'] == 'render_path' and kv(l['msg']).get('phase') == 'first_frame']
    if not ff:
        return 'INVALID:NO_FIRST_FRAME', None, ''
    if len(ff) > 2:
        return 'INVALID:FIRST_FRAME_COUNT=%d' % len(ff), None, ''
    if len(rp_ff) != 1:
        return 'INVALID:RENDER_PATH_FIRST_FRAME_COUNT=%d' % len(rp_ff), None, ''
    t0 = lines[ff[0]]['t']
    if len(ff) == 1:
        return 'VALID_SINGLE', t0, ''
    a, b = ff
    gap_ms = (lines[b]['t'] - lines[a]['t']).total_seconds() * 1000.0
    if gap_ms < 0 or gap_ms > B1_MAX_PAIR_MS:
        return 'INVALID:FIRST_FRAME_PAIR_GAP_MS=%.0f' % gap_ms, None, ''
    if b == a + 1:
        return 'VALID_ADJACENT', t0, 'gap_ms=%.0f' % gap_ms
    for l in lines[a + 1:b]:
        if l['ev'] not in B1R2_ALLOWED_BETWEEN:
            return 'INVALID:FIRST_FRAME_NOT_ADJACENT(foreign=%s,L%d)' % (l['ev'], l['n']), None, ''
        if l['ev'] == 'mpv_event' and kv(l['msg']).get('name') in B1R2_FORBIDDEN_MPV:
            return 'INVALID:FIRST_FRAME_NOT_ADJACENT(foreign=mpv_event:%s,L%d)' % (kv(l['msg'])['name'], l['n']), None, ''
        if l['ev'] == 'render_path' and kv(l['msg']).get('phase') != 'first_frame':
            return 'INVALID:FIRST_FRAME_NOT_ADJACENT(foreign=render_path:%s,L%d)' % (kv(l['msg']).get('phase'), l['n']), None, ''
    return 'VALID_INTERLEAVED', t0, 'gap_ms=%.0f between=%d' % (gap_ms, b - a - 1)


def read_seed_keys(seed_file):
    keys = {}
    with open(seed_file, encoding='utf-8') as f:
        for raw in f:
            s = raw.strip()
            if not s or s.startswith('#') or '=' not in s:
                continue
            k, v = s.split('=', 1)
            keys[k.strip()] = v.strip()
    return keys


def check_b3(cond, lines, seeds_dir):
    """B3 diag_opts: fail-closed for injection conditions."""
    if cond not in INJECT_CONDS:
        return None
    if not seeds_dir:
        return 'INVALID:B3_SEEDS_DIR_MISSING'
    seed = os.path.join(seeds_dir, cond, 'diag-mpv.txt')
    if not os.path.isfile(seed):
        return 'INVALID:B3_SEED_MISSING'
    expect = read_seed_keys(seed)
    dl = [l for l in lines if l['ev'] == 'diag_opts']
    if not dl:
        return 'INVALID:B3_NO_DIAG_OPTS'
    seen = {}
    for l in dl:
        m = l['msg']
        if m.strip() == 'none' or 'read_error=' in m or 'source=none' in m:
            return 'INVALID:B3_SOURCE(%s)' % m.strip()[:40]
        for part in m.split(' | '):
            p = re.match(r'^([A-Za-z0-9_\-]+)=(accepted|rejected)\b(.*)$', part.strip())
            if not p:
                continue
            key, kind, rest = p.groups()
            if kind == 'rejected':
                return 'INVALID:B3_REJECTED(%s)' % key
            f = kv(rest)
            ok = f.get('set') == 'ok' and f.get('readback') == f.get('value')
            if not ok:
                return 'INVALID:B3_READBACK(%s)' % key   # Q5: exact match only
            seen[key] = f.get('value')
    for k, v in expect.items():
        if seen.get(k) != v:
            return 'INVALID:B3_KEY_NOT_APPLIED(%s)' % k
    return 'B3_OK'


def intervals(lines, t0):
    samples = [l for l in lines if l['ev'] == 'render_path']
    states = [l for l in lines if l['ev'] == 'state']
    res, prev_tag = [], None
    for p, c in zip(samples, samples[1:]):
        s = (p['t'] - t0).total_seconds(); e = (c['t'] - t0).total_seconds(); dt = e - s
        pk, ck = kv(p['msg']), kv(c['msg'])
        tag = 'OK'
        try:
            d = int(ck.get('frame-drop')) - int(pk.get('frame-drop'))
        except (TypeError, ValueError):
            d, tag = None, 'NA'
        if tag == 'OK' and dt <= 0:
            tag = 'DT_NONPOS'                       # B5: only dt<=0 excluded
        elif tag == 'OK' and (d < 0 or ck.get('frame-drop-reset') == '1'):
            tag = 'RESET'
        elif tag == 'OK' and any(p['t'] < st['t'] <= c['t'] for st in states):
            tag = 'TRANSITION'
        elif tag == 'OK' and prev_tag == 'TRANSITION':
            tag = 'RESUME_FIRST'
        if tag != 'DT_NONPOS':
            prev_tag = tag
        # L2 (RECONSTRUCTED order): classify first, then window by full containment
        inw = s >= W0 and e <= W1
        res.append({'s': s, 'e': e, 'dt': dt, 'd': d, 'tag': tag, 'in': inw})
    return res


def r_vo(ivs):
    inc = [i for i in ivs if i['in'] and i['tag'] == 'OK']
    sdt = sum(i['dt'] for i in inc)
    sd = sum(i['d'] for i in inc)
    excl = {}
    for i in ivs:
        if i['in'] and i['tag'] != 'OK':
            excl[i['tag']] = excl.get(i['tag'], 0) + 1
    gaps = sum(1 for i in inc if i['dt'] > GAP_FLAG_DT)
    return (sd / sdt if sdt > 0 else None), sdt, sd, excl, gaps


def crosscheck(lines, t0, ivs):
    """PROPOSED (count reconciliation, flag only): diag_summary windows fully inside
    [t0+10,t0+40] vs R_vo samples over the same span. Mismatch if |dN| > 2 drops (one per span edge: render_path and diag_summary read frame-drop-count separately at each tick)."""
    wins = []
    for l in lines:
        if l['ev'] != 'diag_summary':
            continue
        f = kv(l['msg'])
        try:
            w = float(f['window'].rstrip('s')); r = float(f['vo-drop-rate'].rstrip('/s'))
        except (KeyError, ValueError):
            continue
        e = (l['t'] - t0).total_seconds(); s = e - w
        if s >= W0 and e <= W1:
            wins.append((s, e, w, r))
    if not wins:
        return 'CROSSCHECK_NA', None
    s0, e0 = min(w[0] for w in wins), max(w[1] for w in wins)
    n_diag = sum(w[2] * w[3] for w in wins)
    sub = [i for i in ivs if i['tag'] == 'OK' and i['s'] >= s0 - 1e-9 and i['e'] <= e0 + 1e-9]
    n_rvo = sum(i['d'] for i in sub)
    t_diag = sum(w[2] for w in wins)
    det = {'span': [round(s0, 3), round(e0, 3)], 'n_diag': round(n_diag, 3), 'n_rvo': n_rvo,
           'dN': round(n_diag - n_rvo, 3), 'diag_rate': round(n_diag / t_diag, 4), 't_diag': round(t_diag, 3)}
    return ('CROSSCHECK_OK' if abs(n_diag - n_rvo) <= XC_TOL_DROPS + 1e-6 else 'CROSSCHECK_MISMATCH'), det


def eval_run(cond, run_dir, seeds_dir):
    log = os.path.join(run_dir, 'data', 'spike.log')
    r = {'run_dir': os.path.basename(run_dir), 'cond': cond, 'flags': []}
    if not os.path.isfile(log):
        r['status'] = 'INVALID:NO_SPIKE_LOG'; return r
    lines = parse_log(log)
    b1, t0, det = check_b1(lines)
    r['b1'] = b1; r['b1_detail'] = det
    if not b1.startswith('VALID'):
        r['status'] = b1; return r
    b3 = check_b3(cond, lines, seeds_dir)
    if b3 is not None:
        r['b3'] = b3
        if b3 != 'B3_OK':
            r['status'] = b3; return r
    end_in = [l for l in lines if l['ev'] == 'end_file' and (l['t'] - t0).total_seconds() <= W1]
    ivs = intervals(lines, t0)
    val, sdt, sd, excl, gaps = r_vo(ivs)
    r.update({'r_vo': None if val is None else round(val, 4), 'sum_dt': round(sdt, 3), 'drops': sd, 'excluded': excl})
    gpu = sorted({l['msg'].split('name=', 1)[1].strip() for l in lines if l['ev'] == 'gpu_device' and 'name=' in l['msg']})
    r['gpu_device'] = [g for g in gpu if g]
    if gaps:
        r['flags'].append('GAP_DT>3(n=%d)' % gaps)
    cc, ccd = crosscheck(lines, t0, ivs)
    r['crosscheck'] = cc; r['crosscheck_detail'] = ccd
    if cc == 'CROSSCHECK_MISMATCH':
        r['flags'].append('CROSSCHECK_MISMATCH(%s)' % json.dumps(ccd, sort_keys=True))
    if ccd is not None:
        # display only: every non-zero difference is recorded (count and rate), never used for verdicts
        ccd['rate_diff_vs_r_vo'] = None if val is None else round(ccd['diag_rate'] - val, 4)
        if abs(ccd['dN']) > 1e-9:
            r['flags'].append('CROSSCHECK_DIFF_COUNT(dN=%s)' % ccd['dN'])
        if ccd['rate_diff_vs_r_vo'] not in (None, 0, 0.0):
            r['flags'].append('CROSSCHECK_DIFF_RATE(diag_rate=%s r_vo=%s)' % (ccd['diag_rate'], round(val, 4)))
    if end_in:
        r['status'] = 'INVALID:END_FILE_BEFORE_WINDOW_END'
    elif sdt < G8_MIN_SUM_DT:
        r['status'] = 'INCONCLUSIVE:G8_SUM_DT=%.3f<%d' % (sdt, G8_MIN_SUM_DT)
    else:
        r['status'] = 'VALID'
    return r


SHA_FILE_RE = re.compile(r'^KI027-SHA-CHECK-(pre1|pre2|post)-.*\.txt$')


def sha_checks(results):
    """Real sub-PC format (ki027_matrix.ps1 L41-49): files KI027-SHA-CHECK-<pre1|pre2|post>-*.txt in
    the results folder; the last SHA_CHECK_VERDICT= line counts; any non-PASS file -> refuse."""
    seen, bad = set(), []
    for fn in sorted(os.listdir(results)):
        if not fn.startswith('KI027-SHA-CHECK-') or not fn.endswith('.txt'):
            continue
        vs = [l.strip() for l in open(os.path.join(results, fn), encoding='utf-8-sig', errors='replace') if l.startswith('SHA_CHECK_VERDICT=')]
        v = vs[-1].split('=', 1)[1] if vs else 'NONE'
        if v != 'PASS':
            bad.append('SHA_CHECK_FAIL(%s=%s)' % (fn, v))
        m = SHA_FILE_RE.match(fn)
        if m and v == 'PASS':
            seen.add(m.group(1))
    pre = bad + ['SHA_CHECK_UNRECEIVED(%s)' % p for p in ('pre1', 'pre2') if p not in seen]
    post = [] if 'post' in seen else ['SHA_CHECK_UNRECEIVED(post)']
    return pre, post


def ki034(results):
    """any-attempt rule on the real attempts.csv (quoted; clip,build,run,try,judged,exit_code,exit_class,dir,...):
    every attempt exit_code 0 / exit_class OK with its attempt log; no silent removal (M2)."""
    import csv
    csvp = os.path.join(results, 'attempts.csv')
    if not os.path.isfile(csvp):
        return 'BLOCKED', ['ATTEMPTS_CSV_MISSING']
    with open(csvp, encoding='utf-8-sig', newline='') as f:
        rows = list(csv.DictReader(f))
    need = ('clip', 'build', 'run', 'try', 'exit_code', 'exit_class', 'dir')
    if not rows and os.path.getsize(csvp) == 0:
        return 'BLOCKED', ['ATTEMPTS_CSV_EMPTY']
    if rows and any(k not in rows[0] for k in need):
        return 'BLOCKED', ['ATTEMPTS_CSV_HEADER']
    reasons = []
    logs_dir = os.path.join(results, 'attempt_logs')
    logs = set(os.listdir(logs_dir)) if os.path.isdir(logs_dir) else set()
    names = set()
    for r in rows:
        name = r['dir']
        names.add(name)
        if r['exit_code'] != '0' or r['exit_class'] != 'OK':
            reasons.append('ATTEMPT_EXIT(%s=%s/%s)' % (name, r['exit_code'], r['exit_class']))
        if name + '.out.txt' not in logs:
            reasons.append('ATTEMPT_LOG_MISSING(%s)' % name)
    for lg in sorted(logs):
        if lg.endswith('.out.txt') and lg[:-8] not in names:
            reasons.append('M2_ATTEMPT_ROW_REMOVED(%s)' % lg[:-8])
    for d in sorted(os.listdir(results)):
        if RUN_RE.match(d) and d not in names:
            reasons.append('RUN_DIR_WITHOUT_ATTEMPT(%s)' % d)
    return ('PASS' if not reasons else 'BLOCKED'), reasons


def summarize(runs):
    valid = [r['r_vo'] for r in runs if r['status'] == 'VALID']
    n = len(valid)
    if n >= 3:
        m, how = statistics.median(valid), 'median'
    elif n == 2:
        m, how = max(valid), 'worse_of_2(L1)'
    else:
        return {'N': n, 'M': None, 'verdict': 'INCONCLUSIVE (N<2)'}
    out = {'N': n, 'M': round(m, 4), 'how': how, 'min': min(valid), 'max': max(valid), 'verdict': 'MEASURED'}
    out['all_valid_le_1.0'] = (n >= 3 and all(v <= CLOSE_LIMIT for v in valid))
    return out


MANIFEST_NAME = 'KI027-MANIFEST.json'
RUN_MANIFEST_NAME = 'manifest.json'
HEX64 = re.compile(r'^[0-9a-f]{64}$')


def load_baseline(path):
    """Returns (key, obj, reason). key is a canonical string or 'UNKNOWN'.
    Required fields: id (tag or branch@commit), avcodec, libmpv_sha256 (64 hex)."""
    if not path or not os.path.isfile(path):
        return 'UNKNOWN', None, 'ABSENT'
    try:
        b = json.load(open(path, encoding='utf-8-sig')).get('ffmpeg_baseline')
    except (ValueError, AttributeError):
        return 'UNKNOWN', None, 'UNPARSEABLE'
    if not isinstance(b, dict):
        return 'UNKNOWN', None, 'MISSING_FIELD'
    if str(b.get('id')).strip().upper() == 'UNKNOWN':
        return 'UNKNOWN', b, 'MALFORMED'
    if b.get('source') == 'observed':
        # r7: an observed manifest with missing/not_observed values stays "known" so that the expected
        # comparison reports FAIL:OBSERVED_FIELD_MISSING (not UNKNOWN)
        return json.dumps(b, sort_keys=True, ensure_ascii=False), b, 'OK'
    if not str(b.get('id') or '').strip() or not str(b.get('avcodec') or '').strip() \
            or not HEX64.match(str(b.get('libmpv_sha256') or '').lower()):
        return 'UNKNOWN', b, 'MALFORMED'
    return json.dumps(b, sort_keys=True, ensure_ascii=False), b, 'OK'


def resolve_run_baseline(run_dir, res_key, res_obj):
    rk, ro, rr = load_baseline(os.path.join(run_dir, RUN_MANIFEST_NAME))
    if rr not in ('ABSENT', 'OK'):
        return 'UNKNOWN', None, 'RUN_MANIFEST_' + rr
    if rr == 'OK' and res_key != 'UNKNOWN' and rk != res_key:
        return 'CONFLICT', None, 'RUN_VS_RESULTS_MANIFEST_DIFFER'
    if rr == 'OK':
        return rk, ro, 'RUN_MANIFEST'
    if res_key != 'UNKNOWN':
        return res_key, res_obj, 'RESULTS_MANIFEST'
    return 'UNKNOWN', None, 'NO_MANIFEST'


def known_keys(rs):
    return {r['ffmpeg_baseline_key'] for r in rs} - {'UNKNOWN', 'CONFLICT'}


def group_condition(rs, expected_id, expected_obj=None):
    """fail-closed: runs with UNKNOWN baseline or a baseline other than the expected one are not
    merged; more than one known baseline in a condition -> INCONCLUSIVE:MIXED_FFMPEG_BASELINE.
    expected_obj (repo expected file, r5): whole-object exact comparison; expected_id: id-only (legacy CLI)."""
    merged, excluded, keys = [], [], set()
    for r in rs:
        k = r.get('ffmpeg_baseline_key', 'UNKNOWN')
        if r['status'] != 'VALID':
            continue
        if k in ('UNKNOWN', 'CONFLICT'):
            excluded.append((r['run_dir'], 'FFMPEG_BASELINE_UNKNOWN')); continue
        if expected_obj is not None and FFB.compare_observed(expected_obj, r.get('ffmpeg_baseline'))[0] != 'OK':
            _v = FFB.compare_observed(expected_obj, r.get('ffmpeg_baseline'))[0]
            excluded.append((r['run_dir'], 'FFMPEG_BASELINE_MISMATCH' if _v == 'MISMATCH' else 'FAIL:OBSERVED_FIELD_MISSING')); continue
        if expected_obj is None and expected_id is not None and (r.get('ffmpeg_baseline') or {}).get('id') != expected_id:
            excluded.append((r['run_dir'], 'FFMPEG_BASELINE_MISMATCH_LEGACY_ID')); continue
        merged.append(r); keys.add(k)
    if len(keys) > 1 or len(known_keys([r for r in rs if r['status'] == 'VALID'])) > 1:
        out = {'N': len(merged), 'M': None, 'verdict': 'INCONCLUSIVE:MIXED_FFMPEG_BASELINE',
               'baselines': sorted(keys)}
    else:
        out = summarize(merged)
    out['merge_excluded'] = excluded
    return out


def main(argv=None):
    ap = argparse.ArgumentParser()
    ap.add_argument('results')
    ap.add_argument('--display-adapter', required=True)
    ap.add_argument('--power', required=True)
    ap.add_argument('--seeds')
    ap.add_argument('--ffmpeg-baseline-expected', default=None, help='expected-baseline file (default: baseline/ffmpeg-baseline-expected.json in this repo)')
    ap.add_argument('--ffmpeg-baseline', default=None, help='expected baseline id, e.g. n7.1.1 / n9.1 / n9.0.3 / release/9.1@<sha>')
    ap.add_argument('--manifest', default=None, help='results-level manifest outside the results folder (used only if results/KI027-MANIFEST.json is absent)')
    ap.add_argument('--out', required=True)
    a = ap.parse_args(argv)
    env_invalid = a.power.upper() != 'AC'
    blocked = []
    failed = []
    exp_path = a.ffmpeg_baseline_expected or FFB.DEFAULT_EXPECTED
    try:
        expected_obj = FFB.load_expected(exp_path)
    except (OSError, ValueError, KeyError):
        expected_obj = None
        blocked.append('FFMPEG_BASELINE_EXPECTED_FILE_ERROR')
    in_res = os.path.join(a.results, MANIFEST_NAME)
    if a.manifest and os.path.isfile(in_res):
        blocked.append('MANIFEST_SOURCE_AMBIGUOUS')
        res_key, res_obj, res_src = 'UNKNOWN', None, 'AMBIGUOUS'
    else:
        mpath = in_res if os.path.isfile(in_res) else a.manifest
        res_key, res_obj, res_src = load_baseline(mpath)
    runs = {}
    for d in sorted(os.listdir(a.results)):
        m = RUN_RE.match(d)
        if m and os.path.isdir(os.path.join(a.results, d)):
            rd = os.path.join(a.results, d)
            r = eval_run(m.group(1), rd, a.seeds)
            bk, bo, bsrc = resolve_run_baseline(rd, res_key, res_obj)
            r.update({'ffmpeg_baseline_key': bk, 'ffmpeg_baseline': bo, 'ffmpeg_baseline_source': bsrc})
            if bk == 'CONFLICT' and r['status'] == 'VALID':
                r['status'] = 'INVALID:FFMPEG_BASELINE_CONFLICT'
            runs.setdefault('%s-%s_%s' % (m.group(1), m.group(2), m.group(3)), []).append(r)
    conds = {}
    for k, rs in runs.items():
        conds[k] = {'INVALID_ENV': True, 'verdict': 'INVALID_ENV'} if env_invalid else group_condition(rs, a.ffmpeg_baseline, expected_obj)
    all_runs = [r for rs in runs.values() for r in rs]
    n_unknown = sum(1 for r in all_runs if r['ffmpeg_baseline_key'] in ('UNKNOWN', 'CONFLICT'))
    if n_unknown:
        blocked.append('FFMPEG_BASELINE_UNKNOWN(%d)' % n_unknown)
    if len(known_keys(all_runs)) > 1:  # mixed judged on all known run baselines, before expected-match exclusion (r5)
        blocked.append('FFMPEG_BASELINE_MIXED')
    obs_verdicts = [FFB.compare_observed(expected_obj, r.get('ffmpeg_baseline')) for r in all_runs
                    if expected_obj is not None and r['ffmpeg_baseline_key'] not in ('UNKNOWN', 'CONFLICT')]
    if any(v == 'MISMATCH' for v, _ in obs_verdicts):
        blocked.append('FFMPEG_BASELINE_MISMATCH')
    if any(v == 'FAIL_MISSING' for v, _ in obs_verdicts):
        failed.append('FAIL:OBSERVED_FIELD_MISSING')
    if expected_obj is not None and a.ffmpeg_baseline is not None and a.ffmpeg_baseline != expected_obj.get('id'):
        blocked.append('FFMPEG_BASELINE_CLI_ID_DIFFERS_FROM_EXPECTED')
    if a.ffmpeg_baseline is not None and expected_obj is None and any((r.get('ffmpeg_baseline') or {}).get('id') not in (None, a.ffmpeg_baseline) for r in all_runs):
        blocked.append('FFMPEG_BASELINE_MISMATCH')
    pre, post = sha_checks(a.results)
    blocked += pre + post
    k34, k34r = ki034(a.results)
    if k34 != 'PASS':
        blocked.append('KI034_BLOCKED')
    gpus = sorted({g for rs in runs.values() for r in rs for g in r.get('gpu_device', [])})
    xadapter = bool(gpus) and not any(a.display_adapter.lower() in g.lower() for g in gpus)
    if pre:
        verdict = 'REFUSED_PRE'                      # mirrors ki027_matrix.ps1 L41-49 (non-PASS file / missing pre -> Refuse)
    else:
        verdict = 'BLOCKED' if blocked else ('FAIL' if failed else 'COMPLETE')
    out = {'tool': 'ki027_aggregate.py rebuild r1', 'ffmpeg_baseline_expected': a.ffmpeg_baseline,
           'ffmpeg_baseline_expected_file': exp_path, 'ffmpeg_baseline_expected_obj': expected_obj,
           'results_manifest_source': res_src, 'results_manifest_path': a.manifest if res_src not in ('ABSENT', 'AMBIGUOUS') and not os.path.isfile(in_res) else (in_res if os.path.isfile(in_res) else None),
           'display_adapter': a.display_adapter, 'render_gpus': gpus, 'XADAPTER': xadapter,
           'H1': 'NOT_JUDGED', 'H2': 'NOT_TESTED(XADAPTER, B4)' if xadapter else 'NOT_JUDGED', 'H3': 'NOT_JUDGED',
           'H_rule': 'RECONSTRUCTION PENDING (SoT text unrecovered); never auto-judged in r0',
           'KI034_MATRIX_VERDICT': k34, 'KI034_REASONS': k34r,
           'MATRIX_VERDICT': verdict, 'BLOCKED_REASONS': blocked, 'FAIL_REASONS': failed, 'conditions': conds, 'runs': runs}
    os.makedirs(a.out, exist_ok=True)
    with open(os.path.join(a.out, 'KI027-RESULTS.json'), 'w', encoding='utf-8') as f:
        json.dump(out, f, ensure_ascii=False, indent=1, sort_keys=True, default=str)
    print('MATRIX_VERDICT=%s BLOCKED_REASONS=%s KI034=%s' % (verdict, ','.join(blocked) or '-', k34))
    for k, c in sorted(conds.items()):
        print('COND %s %s' % (k, json.dumps(c, sort_keys=True)))
    return 0


if __name__ == '__main__':
    sys.exit(main())

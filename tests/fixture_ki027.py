#!/usr/bin/env python3
"""Fixture for rebuild r0: synthetic logs only (no real P0 evidence)."""
import hashlib, io, json, os, shutil, sys, tempfile, contextlib
from datetime import datetime, timedelta
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.dirname(HERE))
import ki027_aggregate as A, ki027_sha_check as S

T0 = datetime(2026, 11, 27, 2, 0, 0)
def L(s, ev, msg, lvl='info'):
    t = T0 + timedelta(seconds=s)
    return '%s.%03d +09:00 [%s] %s %s' % (t.strftime('%Y-%m-%d %H:%M:%S'), t.microsecond // 1000, lvl, ev, msg)
def RP(s, fd, phase='periodic', extra=''):
    return L(s, 'render_path', 'phase=%s vo=gpu-next gpu-context=d3d11 hwdec-current=d3d11va frame-drop=%s decoder-drop=0 vo-drop=0%s' % (phase, fd, extra))
def HEAD(ff='pairI'):
    h = [L(-1, 'logger_started', 'path=x'), L(-0.9, 'open', 'x.mkv'), L(-0.5, 'render_path', 'phase=after_init vo=gpu-next frame-drop=(n/a)')]
    if ff == 'single': h += [L(0, 'first_frame', 'ok'), RP(0, 0, 'first_frame')]
    elif ff == 'pairA': h += [L(0, 'first_frame', 'ok'), L(0.005, 'first_frame', 'ok'), RP(0.006, 0, 'first_frame')]
    elif ff == 'pairI': h += [L(0, 'first_frame', 'ok'), RP(0.002, 0, 'first_frame'), L(0.003, 'hwdec_active', 'd3d11va'), L(0.004, 'gpu_device', 'name=NVIDIA GeForce RTX 3050 Laptop GPU'), L(0.010, 'first_frame', 'ok')]
    return h
def SAMPLES(upto=42, drops=None, step=2):
    drops = drops or {}; out = []; fd = 0; s = step
    while s <= upto:
        fd += drops.get(s, 0); out.append(RP(s, fd)); s += step
    return out
def mkrun(root, name, lines):
    d = os.path.join(root, name, 'data'); os.makedirs(d, exist_ok=True)
    open(os.path.join(d, 'spike.log'), 'w', encoding='utf-8').write('\n'.join(lines) + '\n')
    return os.path.join(root, name)
EXPECTED_TOTAL = 115  # fixed count of check() calls; a dropped case fails the run
R = []; FAIL = []
def check(name, cond):
    R.append(name)
    if not cond: FAIL.append(name)
def run1(lines, cond='K0', seeds=None):
    tmp = tempfile.mkdtemp(); p = mkrun(tmp, '%s-CTL1080P60_B_run1_try1' % cond, lines)
    r = A.eval_run(cond, p, seeds); shutil.rmtree(tmp); return r

# --- B1 / B1-r2 ---
check('B1_single_valid', run1(HEAD('single') + SAMPLES())['b1'] == 'VALID_SINGLE')
check('B1_adjacent_valid', run1(HEAD('pairA') + SAMPLES())['b1'] == 'VALID_ADJACENT')
check('B1r2_interleaved_valid', run1(HEAD('pairI') + SAMPLES())['b1'] == 'VALID_INTERLEAVED')
h = HEAD('single') + [L(0.080, 'first_frame', 'ok')]
check('B1_gap_80ms_invalid', run1(h + SAMPLES())['status'].startswith('INVALID:FIRST_FRAME_PAIR_GAP'))
h = HEAD('pairA') + [L(0.007, 'first_frame', 'ok')]
check('B1_three_lines_invalid', run1(h + SAMPLES())['status'] == 'INVALID:FIRST_FRAME_COUNT=3')
check('B1_none_invalid', run1(HEAD('none') + SAMPLES())['status'] == 'INVALID:NO_FIRST_FRAME')
h = [x for x in HEAD('single') if 'phase=first_frame' not in x]
check('B1_rp_ff_0_invalid', run1(h + SAMPLES())['status'] == 'INVALID:RENDER_PATH_FIRST_FRAME_COUNT=0')
check('B1_rp_ff_2_invalid', run1(HEAD('single') + [RP(0.01, 0, 'first_frame')] + SAMPLES())['status'] == 'INVALID:RENDER_PATH_FIRST_FRAME_COUNT=2')
h = [L(0, 'first_frame', 'ok'), RP(0.002, 0, 'first_frame'), L(0.003, 'open', 'y.mkv'), L(0.01, 'first_frame', 'ok')]
check('B1r2_foreign_open_invalid', run1(h + SAMPLES())['status'].startswith('INVALID:FIRST_FRAME_NOT_ADJACENT(foreign=open'))
h = [L(0, 'first_frame', 'ok'), RP(0.002, 0, 'first_frame'), L(0.003, 'mpv_event', 'id=6 name=start_file state=Opening'), L(0.01, 'first_frame', 'ok')]
check('B1r2_foreign_startfile_invalid', run1(h + SAMPLES())['status'].startswith('INVALID:FIRST_FRAME_NOT_ADJACENT(foreign=mpv_event:start_file'))
h = [L(0, 'first_frame', 'ok'), RP(0.002, 0, 'first_frame'), RP(0.003, 0, 'periodic'), L(0.01, 'first_frame', 'ok')]
check('B1r2_foreign_periodic_invalid', run1(h + SAMPLES())['status'].startswith('INVALID:FIRST_FRAME_NOT_ADJACENT(foreign=render_path:periodic'))
check('B1r2_gap_ms_boundary50_valid', run1(HEAD('single') + [L(0.050, 'first_frame', 'ok')] + SAMPLES())['b1'] == 'VALID_INTERLEAVED')
check('B1r2_gap_ms_51_invalid', run1(HEAD('single') + [L(0.051, 'first_frame', 'ok')] + SAMPLES())['status'].startswith('INVALID:FIRST_FRAME_PAIR_GAP'))

# --- metric ---
r = run1(HEAD() + SAMPLES())
check('M_zero_drop', r['status'] == 'VALID' and r['r_vo'] == 0 and abs(r['sum_dt'] - 30) < 1e-6)
r = run1(HEAD() + SAMPLES(drops={20: 1}))
check('M_one_drop', abs(r['r_vo'] - round(1 / 30, 4)) < 1e-9 and r['drops'] == 1)
r = run1(HEAD() + SAMPLES(drops={6: 5}))
check('M_drop_outside_window_ignored', r['r_vo'] == 0)
r = run1(HEAD() + SAMPLES(drops={42: 3}))
check('M_drop_after_window_ignored', r['r_vo'] == 0)
ls = HEAD() + SAMPLES(upto=20, drops={14: 2}) + [RP(22, 0, extra=' frame-drop-reset=1')] + [RP(s, 0) for s in range(24, 43, 2)]
r = run1(ls)
check('M_reset_excluded', r['excluded'].get('RESET') == 1 and r['drops'] == 2 and abs(r['sum_dt'] - 28) < 1e-6)
ls = HEAD() + SAMPLES(upto=20, drops={14: 2}) + [RP(22, 0)] + [RP(s, 0) for s in range(24, 43, 2)]
r = run1(ls)
check('M_negative_delta_without_flag_excluded', r['excluded'].get('RESET') == 1 and r['drops'] == 2)
ls = HEAD() + SAMPLES(upto=20) + [RP(20, 0)] + [RP(s, 0) for s in range(22, 43, 2)]
r = run1(ls)
check('M_dt_nonpos_excluded_not_counted', r['excluded'].get('DT_NONPOS') == 1 and abs(r['sum_dt'] - 30) < 1e-6)
ls = HEAD() + SAMPLES(upto=20) + [RP(24, 1)] + [RP(s, 1) for s in range(26, 43, 2)]
r = run1(ls)
check('M_gap_dt4_included_flagged', any(f.startswith('GAP_DT>3') for f in r['flags']) and r['drops'] == 1 and abs(r['sum_dt'] - 30) < 1e-6)
ls = HEAD() + SAMPLES(upto=20) + [L(21, 'state', 'Paused'), RP(22, 0), RP(24, 0)] + [RP(s, 0) for s in range(26, 43, 2)]
r = run1(ls)
check('M_transition_and_resume_first_excluded', r['excluded'].get('TRANSITION') == 1 and r['excluded'].get('RESUME_FIRST') == 1 and abs(r['sum_dt'] - 26) < 1e-6)
r = run1(HEAD() + SAMPLES(upto=32))
check('M_G8_inconclusive', r['status'].startswith('INCONCLUSIVE:G8_SUM_DT=22.000<24'))
r = run1(HEAD() + SAMPLES(upto=34))
check('M_G8_boundary_24_valid', r['status'] == 'VALID' and abs(r['sum_dt'] - 24) < 1e-6)
r = run1(HEAD() + SAMPLES() + [L(30, 'end_file', 'reason=eof(0) error=0 state=Playing')])
check('M_end_file_in_window_invalid', r['status'] == 'INVALID:END_FILE_BEFORE_WINDOW_END')
ls = HEAD() + SAMPLES(upto=20) + [RP(22, '(n/a)')] + [RP(s, 0) for s in range(24, 43, 2)]
r = run1(ls)
check('M_na_sample_excluded', r['excluded'].get('NA') == 2)
# duplicated log lines (every line twice) must not change the metric
ls = []
for x in HEAD('single') [:3] + SAMPLES(drops={20: 1}):
    ls += [x, x]
ls = ls[:6] + [L(0, 'first_frame', 'ok'), RP(0.002, 0, 'first_frame'), L(0.004, 'first_frame', 'ok')] + ls[6:]
r = run1(ls)
check('M_duplicated_lines_same_metric', r['status'] == 'VALID' and r['drops'] == 1 and abs(r['sum_dt'] - 30) < 1e-6)

# --- B3 ---
tmps = tempfile.mkdtemp(); os.makedirs(os.path.join(tmps, 'K3')); open(os.path.join(tmps, 'K3', 'diag-mpv.txt'), 'w').write('cscale=bilinear\n')
dok = [L(-0.8, 'diag_opts', 'source=data path=x'), L(-0.7, 'diag_opts', 'cscale=accepted value=bilinear set=ok readback=bilinear')]
check('B3_no_seeds_invalid', run1(dok + HEAD() + SAMPLES(), 'K3')['status'] == 'INVALID:B3_SEEDS_DIR_MISSING')
check('B3_ok_valid', run1(dok + HEAD() + SAMPLES(), 'K3', tmps)['status'] == 'VALID')
bad = [dok[0], L(-0.7, 'diag_opts', 'cscale=accepted value=bilinear set=ok readback=lanczos')]
check('B3_readback_mismatch_invalid', run1(bad + HEAD() + SAMPLES(), 'K3', tmps)['status'] == 'INVALID:B3_READBACK(cscale)')
bad = [dok[0], L(-0.7, 'diag_opts', 'cscale=accepted value=bilinear set=failed readback=bilinear')]
check('B3_set_failed_invalid', run1(bad + HEAD() + SAMPLES(), 'K3', tmps)['status'] == 'INVALID:B3_READBACK(cscale)')
bad = [dok[0], L(-0.7, 'diag_opts', 'cscale=rejected reason=not_allowed')]
check('B3_rejected_invalid', run1(bad + HEAD() + SAMPLES(), 'K3', tmps)['status'] == 'INVALID:B3_REJECTED(cscale)')
bad = [L(-0.8, 'diag_opts', 'source=none path=(none)')]
check('B3_source_none_invalid', run1(bad + HEAD() + SAMPLES(), 'K3', tmps)['status'].startswith('INVALID:B3_SOURCE'))
bad = [dok[0]]
check('B3_key_not_applied_invalid', run1(bad + HEAD() + SAMPLES(), 'K3', tmps)['status'] == 'INVALID:B3_KEY_NOT_APPLIED(cscale)')
bad = dok + [L(-0.6, 'diag_opts', 'cscale=accepted value=bilinear set=ok readback=spline36')]
check('B3_any_occurrence_fail_invalid(L9)', run1(bad + HEAD() + SAMPLES(), 'K3', tmps)['status'] == 'INVALID:B3_READBACK(cscale)')
check('B3_not_applied_to_K0', 'b3' not in run1(HEAD() + SAMPLES(), 'K0', tmps))

# --- crosscheck (PROPOSED, flag only) ---
diag_ok = [L(20, 'diag_summary', 'window=10.000s vo-drop-rate=0.1/s fresh-avg-ms=1'), L(30, 'diag_summary', 'window=10.000s vo-drop-rate=0/s fresh-avg-ms=1')]
r = run1(HEAD() + SAMPLES(drops={14: 1}) + diag_ok)
check('X_ok', r['crosscheck'] == 'CROSSCHECK_OK')
check('X_zero_dN_no_count_flag', not any(f.startswith('CROSSCHECK_DIFF_COUNT') for f in r['flags']))
check('X_rate_diff_recorded(denominator)', any(f.startswith('CROSSCHECK_DIFF_RATE') for f in r['flags']) and r['crosscheck_detail']['rate_diff_vs_r_vo'] is not None)
diag_bad = [L(20, 'diag_summary', 'window=10.000s vo-drop-rate=0.4/s fresh-avg-ms=1')]
r = run1(HEAD() + SAMPLES(drops={14: 1}) + diag_bad)
check('X_mismatch_flag_only', r['crosscheck'] == 'CROSSCHECK_MISMATCH' and r['status'] == 'VALID' and any(f.startswith('CROSSCHECK_MISMATCH') for f in r['flags']))
diag_edge = [L(20, 'diag_summary', 'window=10.000s vo-drop-rate=0.3/s fresh-avg-ms=1')]
r = run1(HEAD() + SAMPLES(drops={14: 1}) + diag_edge)
check('X_tolerance_2_edge_ok', r['crosscheck'] == 'CROSSCHECK_OK')
check('X_nonzero_dN_recorded_even_if_ok', any(f == 'CROSSCHECK_DIFF_COUNT(dN=2.0)' for f in r['flags']) and r['status'] == 'VALID')
r = run1(HEAD() + SAMPLES() + [L(8, 'diag_summary', 'window=8.000s vo-drop-rate=0/s')])
check('X_na_when_no_contained_window', r['crosscheck'] == 'CROSSCHECK_NA')

# --- summary ---
def V(x): return {'status': 'VALID', 'r_vo': x}
s = A.summarize([V(0.0351), V(0.0701), V(0.0)]); check('S_median3', s['M'] == 0.0351 and s['all_valid_le_1.0'] is True)
s = A.summarize([V(0.2), V(1.5), {'status': 'INVALID:X'}]); check('S_worse_of_2', s['M'] == 1.5 and s['all_valid_le_1.0'] is False)
s = A.summarize([V(0.2), {'status': 'INVALID:X'}]); check('S_N1_inconclusive', s['verdict'] == 'INCONCLUSIVE (N<2)')
s = A.summarize([V(0.2), V(0.3), V(1.01)]); check('S_close_needs_all3', s['all_valid_le_1.0'] is False)

# --- matrix / KI-034 / env ---
def mut_bl(path, val):
    b = copy.deepcopy(BL); d = b
    for k in path[:-1]:
        d = d[k]
    if val is None:
        d.pop(path[-1], None)
    else:
        d[path[-1]] = val
    return b

BL_LEGACY = {'id': 'n7.1.1', 'avcodec': '61.19.101', 'libmpv_sha256': 'ef8cbb703f38a4198c5c313c34a0c5a34c834e62886826f30d15b8dfb10748f6'}
import copy, shutil, atexit
EXPECTED_PATH = os.path.join(os.path.dirname(HERE), 'baseline', 'ffmpeg-baseline-expected.json')
BL_EXP = json.load(open(EXPECTED_PATH, encoding='utf-8'))['ffmpeg_baseline']  # expected values (comparison target only)
BL = copy.deepcopy(BL_EXP)  # r7: manifests under test are OBSERVED manifests (source=observed)
BL['source'] = 'observed'
for _k in ('release_basis', 'ffmpeg_git_commit', 'build', 'facts_sha256'):
    BL[_k] = 'not_observed'
BL9 = {'id': 'n9.1', 'avcodec': '62.0.0', 'libmpv_sha256': '1' * 64}
def matrix(pre=True, post=True, exit3=False, rm_row=False, orphan=False, fail=False, extra1=False, res_bl=BL, run_bl=None, ext_manifest=None, expect=None, exp_file=None, power='AC', disp='Intel', gpu='NVIDIA GeForce RTX 3050 Laptop GPU'):
    tmp = tempfile.mkdtemp(); res = os.path.join(tmp, 'results'); os.makedirs(os.path.join(res, 'attempt_logs'))
    rows = ['"clip","build","run","try","judged","exit_code","exit_class","dir","start","end"']
    for i in (1, 2, 3):
        n = 'K0-CTL1080P60_B_run%d_try1' % i
        mkrun(res, n, [x.replace('NVIDIA GeForce RTX 3050 Laptop GPU', gpu) for x in HEAD()] + SAMPLES())
        open(os.path.join(res, 'attempt_logs', n + '.out.txt'), 'w').write('x')
        if not (rm_row and i == 3):
            rows.append('"K0-CTL1080P60","B","%d","1","yes","%s","%s","%s","x","y"' % (i, '3' if (exit3 and i == 2) else '0', 'ABORT_RUN' if (exit3 and i == 2) else 'OK', n))
    if orphan:
        mkrun(res, 'K0-CTL1080P60_B_run4_try1', HEAD() + SAMPLES())
    open(os.path.join(res, 'attempts.csv'), 'w').write('\n'.join(rows) + '\n')
    if res_bl is not None:
        json.dump({'schema': 'ki027-manifest/1', 'ffmpeg_baseline': res_bl}, open(os.path.join(res, 'KI027-MANIFEST.json'), 'w'))
    for i, b in (run_bl or {}).items():
        json.dump({'ffmpeg_baseline': b} if b != 'RAW' else {'x': 1}, open(os.path.join(res, 'K0-CTL1080P60_B_run%d_try1' % i, 'manifest.json'), 'w'))
    args = [res, '--display-adapter', disp, '--power', power, '--out', os.path.join(tmp, 'agg')]
    if ext_manifest is not None:
        mp = os.path.join(tmp, 'ext-manifest.json'); json.dump({'ffmpeg_baseline': ext_manifest}, open(mp, 'w')); args += ['--manifest', mp]
    if expect is not None:
        args += ['--ffmpeg-baseline', expect]
    if exp_file is not None:
        args += ['--ffmpeg-baseline-expected', exp_file]
    files = []
    if pre: files += ['pre1', 'pre2']
    if post: files += ['post']
    for ph in files:
        body = 'SHA_CHECK_EXPECTED=64\nSHA_CHECK_VERDICT=%s\n' % ('PASS' if not (fail and ph == 'pre2') and not (extra1 and ph == 'pre1') else 'BLOCKED')
        open(os.path.join(res, 'KI027-SHA-CHECK-%s-20261127-015800-000.txt' % ph), 'w').write(body)
    with contextlib.redirect_stdout(io.StringIO()):
        A.main(args)
    out = json.load(open(os.path.join(tmp, 'agg', 'KI027-RESULTS.json'))); shutil.rmtree(tmp); return out
o = matrix(); check('X0_complete', o['MATRIX_VERDICT'] == 'COMPLETE' and o['KI034_MATRIX_VERDICT'] == 'PASS' and o['conditions']['K0-CTL1080P60_B']['N'] == 3)
o = matrix(pre=False); check('X1_pre_missing_refused', o['MATRIX_VERDICT'] == 'REFUSED_PRE' and 'SHA_CHECK_UNRECEIVED(pre1)' in o['BLOCKED_REASONS'])
o = matrix(post=False); check('X2_post_unreceived_blocked', o['MATRIX_VERDICT'] == 'BLOCKED' and o['BLOCKED_REASONS'] == ['SHA_CHECK_UNRECEIVED(post)'])
o = matrix(fail=True); check('X3_sha_fail_refused', o['MATRIX_VERDICT'] == 'REFUSED_PRE' and any(r.startswith('SHA_CHECK_FAIL(KI027-SHA-CHECK-pre2') for r in o['BLOCKED_REASONS']))
o = matrix(extra1=True); check('X3b_pre1_blocked_refused', o['MATRIX_VERDICT'] == 'REFUSED_PRE' and any(r.startswith('SHA_CHECK_FAIL(KI027-SHA-CHECK-pre1') for r in o['BLOCKED_REASONS']))
o = matrix(exit3=True); check('X4_any_attempt_exit_blocked', o['KI034_MATRIX_VERDICT'] == 'BLOCKED' and o['MATRIX_VERDICT'] == 'BLOCKED')
o = matrix(rm_row=True); check('X5_M2_row_removed_caught', any(r.startswith('M2_ATTEMPT_ROW_REMOVED') for r in o['KI034_REASONS']))
o = matrix(orphan=True); check('X6_run_without_attempt_caught', any(r.startswith('RUN_DIR_WITHOUT_ATTEMPT') for r in o['KI034_REASONS']))
o = matrix(power='DC'); check('X7_invalid_env_power', o['conditions']['K0-CTL1080P60_B']['verdict'] == 'INVALID_ENV')
o = matrix(); check('X8_xadapter_H2_not_tested(B4)', o['XADAPTER'] is True and o['H2'].startswith('NOT_TESTED') and o['render_gpus'] == ['NVIDIA GeForce RTX 3050 Laptop GPU'])
o = matrix(disp='RTX 3050'); check('X8b_gpu_full_name_parsed', o['XADAPTER'] is False)
o = matrix(disp='NVIDIA'); check('X9_same_adapter_H2_not_judged', o['XADAPTER'] is False and o['H2'] == 'NOT_JUDGED')
o = matrix(res_bl=None); c = o['conditions']['K0-CTL1080P60_B']
check('F1_no_manifest_unknown_not_merged', c['N'] == 0 and c['verdict'] == 'INCONCLUSIVE (N<2)' and 'FFMPEG_BASELINE_UNKNOWN(3)' in o['BLOCKED_REASONS'] and o['MATRIX_VERDICT'] == 'BLOCKED')
o = matrix(run_bl={2: BL9}); c = o['conditions']['K0-CTL1080P60_B']
check('F2_run_vs_results_conflict_invalid', any(r['status'] == 'INVALID:FFMPEG_BASELINE_CONFLICT' for r in o['runs']['K0-CTL1080P60_B']) and c['N'] == 2)
o = matrix(res_bl=None, run_bl={1: BL, 2: BL, 3: BL9}); c = o['conditions']['K0-CTL1080P60_B']
check('F3_mixed_baseline_not_merged', c['verdict'] == 'INCONCLUSIVE:MIXED_FFMPEG_BASELINE' and c['M'] is None and 'FFMPEG_BASELINE_MIXED' in o['BLOCKED_REASONS'])
o = matrix(res_bl=None, run_bl={1: BL, 2: BL}); c = o['conditions']['K0-CTL1080P60_B']
check('F4_unknown_run_excluded_others_merged', c['N'] == 2 and c['how'] == 'worse_of_2(L1)' and ['K0-CTL1080P60_B_run3_try1', 'FFMPEG_BASELINE_UNKNOWN'] in [list(x) for x in c['merge_excluded']] and 'FFMPEG_BASELINE_UNKNOWN(1)' in o['BLOCKED_REASONS'])
o = matrix(res_bl={'id': 'n7.1.1', 'avcodec': '61.19.101', 'libmpv_sha256': 'short'})
check('F5_malformed_is_unknown', 'FFMPEG_BASELINE_UNKNOWN(3)' in o['BLOCKED_REASONS'])
o = matrix(res_bl={'id': 'UNKNOWN', 'avcodec': '61', 'libmpv_sha256': '0' * 64})
check('F6_literal_UNKNOWN_is_unknown', 'FFMPEG_BASELINE_UNKNOWN(3)' in o['BLOCKED_REASONS'])
# r5: expected = repo file -> full object; a minimal legacy-shaped manifest no longer equals it
o = matrix(res_bl=mut_bl(['avcodec'], '61.19.999'), expect='n9.1'); c = o['conditions']['K0-CTL1080P60_B']
check('F7_expected_mismatch_excluded', c['N'] == 0 and 'FFMPEG_BASELINE_MISMATCH' in o['BLOCKED_REASONS'])
o = matrix(expect='n7.1.1')
check('F8_expected_match_complete', o['MATRIX_VERDICT'] == 'COMPLETE' and o['conditions']['K0-CTL1080P60_B']['N'] == 3)
o = matrix(res_bl=None, ext_manifest=BL)
check('F9_external_manifest_used', o['MATRIX_VERDICT'] == 'COMPLETE' and o['results_manifest_source'] == 'OK')
o = matrix(ext_manifest=BL)
check('F10_two_results_manifests_ambiguous', 'MANIFEST_SOURCE_AMBIGUOUS' in o['BLOCKED_REASONS'] and o['MATRIX_VERDICT'] == 'BLOCKED')
o = matrix(run_bl={1: 'RAW'})
check('F11_run_manifest_without_field_unknown', o['conditions']['K0-CTL1080P60_B']['N'] == 2 and 'FFMPEG_BASELINE_UNKNOWN(1)' in o['BLOCKED_REASONS'])


# --- r5: expected ffmpeg_baseline (baseline/ffmpeg-baseline-expected.json) ---
o = matrix(); c = o['conditions']['K0-CTL1080P60_B']
check('E1_expected_full_match_ok', o['MATRIX_VERDICT'] == 'COMPLETE' and c['N'] == 3 and 'FFMPEG_BASELINE_MISMATCH' not in o['BLOCKED_REASONS'] and o['ffmpeg_baseline_expected_obj'] == BL_EXP)
o = matrix(res_bl=mut_bl(['dll_sha256', 'avcodec-61.dll'], '0' * 64)); c = o['conditions']['K0-CTL1080P60_B']
check('E2_one_dll_sha_wrong_mismatch_blocked', o['MATRIX_VERDICT'] == 'BLOCKED' and c['N'] == 0 and 'FFMPEG_BASELINE_MISMATCH' in o['BLOCKED_REASONS'])
o = matrix(res_bl=mut_bl(['avfilter'], '10.4.99')); c = o['conditions']['K0-CTL1080P60_B']
check('E3_one_lib_version_wrong_mismatch_blocked', o['MATRIX_VERDICT'] == 'BLOCKED' and c['N'] == 0 and 'FFMPEG_BASELINE_MISMATCH' in o['BLOCKED_REASONS'])
o = matrix(res_bl=BL_LEGACY); c = o['conditions']['K0-CTL1080P60_B']
check('E4_legacy_shape_without_source_is_FAIL_observed_missing', o['MATRIX_VERDICT'] == 'FAIL' and c['N'] == 0 and 'FAIL:OBSERVED_FIELD_MISSING' in o['FAIL_REASONS'])
o = matrix(res_bl=None, run_bl={1: BL9, 2: BL9, 3: mut_bl(['swscale'], '8.3.99')})
check('E5_all_differ_two_known_is_mixed_blocked', o['MATRIX_VERDICT'] == 'BLOCKED' and 'FFMPEG_BASELINE_MIXED' in o['BLOCKED_REASONS'] and 'FFMPEG_BASELINE_MISMATCH' in o['BLOCKED_REASONS'])
o = matrix(res_bl=mut_bl(['source_zip_sha256'], None))
check('E6_missing_observable_key_in_manifest_FAIL', o['MATRIX_VERDICT'] == 'FAIL' and 'FAIL:OBSERVED_FIELD_MISSING' in o['FAIL_REASONS'])
o = matrix(res_bl=None); c = o['conditions']['K0-CTL1080P60_B']
check('E7_no_manifest_unknown_blocked', o['MATRIX_VERDICT'] == 'BLOCKED' and c['N'] == 0 and any(r.startswith('FFMPEG_BASELINE_UNKNOWN') for r in o['BLOCKED_REASONS']))
o = matrix(expect='n9.1')
check('E8_cli_id_differs_from_expected_file_blocked', o['MATRIX_VERDICT'] == 'BLOCKED' and 'FFMPEG_BASELINE_CLI_ID_DIFFERS_FROM_EXPECTED' in o['BLOCKED_REASONS'])
o = matrix(exp_file=os.path.join(tempfile.gettempdir(), 'no-such-expected-ki027.json'))
check('E9_expected_file_missing_fail_closed', o['MATRIX_VERDICT'] == 'BLOCKED' and 'FFMPEG_BASELINE_EXPECTED_FILE_ERROR' in o['BLOCKED_REASONS'])

# record_env box-side counterpart: build/check tool
sys.path.insert(0, os.path.join(os.path.dirname(HERE), 'baseline'))
import ki027_manifest_baseline as FFB
def ffb(mode, *a):
    buf = io.StringIO()
    with contextlib.redirect_stdout(buf):
        rc = FFB.main([mode] + list(a))
    return rc, buf.getvalue().strip()
OBS_DLLS = {'avcodec-61.dll': '61.19.101', 'avfilter-10.dll': '10.4.100', 'avformat-61.dll': '61.7.100',
            'avutil-59.dll': '59.39.100', 'swresample-5.dll': '5.3.100', 'swscale-8.dll': '8.3.100', 'libmpv-2.dll': 'v0.40.0'}
def observed_doc(sha_over=None, ver_over=None, drop=None, source='observed'):
    """Synthetic observed JSON in the shape written by baseline/ki027_observe_baseline.ps1 (values = expected facts)."""
    files = [{'role': 'zip', 'name': 'dmp.zip', 'rel_path': BL_EXP['source_zip'], 'sha256': BL_EXP['source_zip_sha256'], 'versioninfo': None}]
    for d, v in OBS_DLLS.items():
        if drop == d:
            continue
        pv = 'v0.40.0' if d == 'libmpv-2.dll' else 'n7.1.1'
        files.append({'role': 'dll', 'name': d, 'rel_path': 'KI-027\\B\\x\\native\\win-x64\\' + d,
                      'sha256': (sha_over or {}).get(d, BL_EXP['dll_sha256'][d]),
                      'versioninfo': {'FileVersion': (ver_over or {}).get(d, v), 'ProductVersion': pv,
                                      'FileDescription': 'x', 'OriginalFilename': d}})
    return {'schema': 'ki027-observed-baseline/1', 'observed_at': '2026-12-08T12:00:00+09:00', 'host_sha256': 'a' * 64,
            'source': source, 'files': files}
def write_obs(t, name, doc):
    p = os.path.join(t, name); json.dump(doc, open(p, 'w')); return p

_t = tempfile.mkdtemp(); _r = os.path.join(_t, 'results'); os.makedirs(_r)
_obs = write_obs(_t, 'observed.json', observed_doc())
rc, out = ffb('build', '--results', _r)
check('E10_build_without_observed_rejected_rc2', rc == 2 and 'OBSERVED_NOT_GIVEN' in out and not os.path.exists(os.path.join(_r, 'KI027-MANIFEST.json')))
rc, out = ffb('build', '--results', _r, '--observed', EXPECTED_PATH)
check('E10b_build_with_expected_file_as_input_rejected_rc2', rc == 2 and 'EXPECTED_FILE' in out)
rc, out = ffb('build', '--results', _r, '--observed', _obs)
check('E10c_build_from_observed_ok', rc == 0 and 'COMPARE=OK' in out and json.load(open(os.path.join(_r, 'KI027-MANIFEST.json')))['ffmpeg_baseline']['source'] == 'observed')
rc, out = ffb('build', '--results', _r, '--observed', _obs)
check('E11_build_no_overwrite', rc == 3 and 'no overwrite' in out)
json.dump({'ffmpeg_baseline': mut_bl(['dll_sha256', 'libmpv-2.dll'], 'f' * 64)}, open(os.path.join(_r, 'm2.json'), 'w'))
rc, out = ffb('check', '--results', _r, '--manifest', os.path.join(_r, 'm2.json'))
check('E12_check_conflict_and_mismatch_blocked', rc == 3 and 'FFMPEG_BASELINE_CONFLICT' in out and 'MISMATCH' in out)
rc, out = ffb('check', '--manifest', os.path.join(_t, 'absent.json'))
check('E13_check_absent_unknown_blocked', rc == 3 and 'FFMPEG_BASELINE_UNKNOWN' in out)
_bad = os.path.join(_t, 'bad-expected.json'); _be = copy.deepcopy(BL_EXP); _be['source_zip'] = 'C:' + chr(92) + 'Users' + chr(92) + '<x>' + chr(92) + 'z.zip'
json.dump({'ffmpeg_baseline': _be}, open(_bad, 'w'))
rc, out = ffb('check', '--expected', _bad, '--results', _r)
check('E14_expected_with_drive_path_rejected', rc == 2 and 'EXPECTED_FILE_ERROR' in out)
_inc = os.path.join(_t, 'inc-expected.json'); json.dump({'ffmpeg_baseline': mut_bl(['avutil'], None)}, open(_inc, 'w'))
rc, out = ffb('check', '--expected', _inc, '--results', _r)
check('E15_expected_missing_required_key_rejected', rc == 2)
shutil.rmtree(_t)

# --- r7: observed baseline (ps1 observed JSON -> py build -> aggregator) ---
def build_obs(doc=None, raw=None, name='observed.json'):
    t = tempfile.mkdtemp(); r = os.path.join(t, 'results'); os.makedirs(r)
    if raw is not None:
        p = os.path.join(t, name); open(p, 'wb').write(raw)
    else:
        p = write_obs(t, name, doc)
    rc, out = ffb('build', '--results', r, '--observed', p)
    mp = os.path.join(r, 'KI027-MANIFEST.json')
    man = json.load(open(mp)) if os.path.exists(mp) else None
    shutil.rmtree(t); return rc, out, man
rc, out, man = build_obs(observed_doc())
ob = man['ffmpeg_baseline']
check('O1_observed_build_ok_and_derived_versions', rc == 0 and ob['avcodec'] == '61.19.101' and ob['libmpv'] == 'v0.40.0' and ob['ffmpeg_version'] == 'n7.1.1' and ob['id'] == 'n7.1.1')
check('O2_non_observable_fields_marked_not_observed', all(ob[k] == 'not_observed' for k in ('ffmpeg_git_commit', 'release_basis', 'build', 'facts_sha256')) and man['observed']['host_sha256'] == 'a' * 64)
o = matrix(res_bl=ob); c = o['conditions']['K0-CTL1080P60_B']
check('O3_aggregator_observed_match_complete', o['MATRIX_VERDICT'] == 'COMPLETE' and c['N'] == 3)
rc, out, man = build_obs(observed_doc(sha_over={'avcodec-61.dll': '0' * 64}))
check('O4_build_sha_one_diff_mismatch', rc == 3 and 'MISMATCH' in out and 'dll_sha256.avcodec-61.dll' in out)
o = matrix(res_bl=man['ffmpeg_baseline']); c = o['conditions']['K0-CTL1080P60_B']
check('O5_aggregator_sha_one_diff_mismatch_blocked', o['MATRIX_VERDICT'] == 'BLOCKED' and c['N'] == 0 and 'FFMPEG_BASELINE_MISMATCH' in o['BLOCKED_REASONS'])
rc, out, man = build_obs(observed_doc(ver_over={'avfilter-10.dll': '10.4.99'}))
check('O6_build_version_one_diff_mismatch', rc == 3 and 'MISMATCH' in out and 'avfilter' in out)
o = matrix(res_bl=man['ffmpeg_baseline'])
check('O7_aggregator_version_one_diff_mismatch_blocked', o['MATRIX_VERDICT'] == 'BLOCKED' and 'FFMPEG_BASELINE_MISMATCH' in o['BLOCKED_REASONS'])
rc, out, man = build_obs(observed_doc(drop='swscale-8.dll'))
check('O8_observed_dll_missing_rejected_rc2_no_manifest', rc == 2 and 'OBSERVED_DLL_MISSING(swscale-8.dll)' in out and man is None)
rc, out, man = build_obs(observed_doc(source='expected'))
check('O9_source_forged_rejected_rc2', rc == 2 and 'SOURCE_NOT_observed' in out and man is None)
_d = observed_doc(); del _d['host_sha256']
rc, out, man = build_obs(_d)
check('O10_observed_field_missing_rejected_rc2', rc == 2 and 'OBSERVED_FIELD_MISSING(host_sha256)' in out)
_d = observed_doc(); _d['files'][1]['versioninfo'].pop('FileVersion')
rc, out, man = build_obs(_d)
check('O11_versioninfo_field_missing_rejected_rc2', rc == 2 and 'VERSIONINFO_MISSING' in out)
rc, out, man = build_obs(raw=open(EXPECTED_PATH, 'rb').read(), name='copy-of-expected.json')
check('O12_expected_content_copy_rejected_rc2', rc == 2 and 'EXPECTED_FILE(content)' in out)
rc, out, man = build_obs(raw=b'{"schema": "ki027-manifest/1", "ffmpeg_baseline": {}, "source": "observed"}')
check('O13_manifest_like_input_rejected_rc2', rc == 2 and 'EXPECTED_OR_MANIFEST' in out)
# aggregator: manifest observable field missing / not_observed -> FAIL
_m = copy.deepcopy(ob); _m.pop('swscale')
o = matrix(res_bl=_m)
check('O14_aggregator_observed_field_missing_FAIL', o['MATRIX_VERDICT'] == 'FAIL' and 'FAIL:OBSERVED_FIELD_MISSING' in o['FAIL_REASONS'])
_m = copy.deepcopy(ob); _m['libmpv_sha256'] = 'not_observed'
o = matrix(res_bl=_m)
check('O15_aggregator_observed_field_not_observed_FAIL', o['MATRIX_VERDICT'] == 'FAIL' and 'FAIL:OBSERVED_FIELD_MISSING' in o['FAIL_REASONS'])
_m = copy.deepcopy(ob); _m['source'] = 'expected'
o = matrix(res_bl=_m)
check('O16_aggregator_manifest_source_expected_FAIL', o['MATRIX_VERDICT'] == 'FAIL')
_m = copy.deepcopy(ob); _m['ffmpeg_git_commit'] = 'abc123'; _m['build'] = 'other'
o = matrix(res_bl=_m)
check('O17_non_observable_fields_not_compared', o['MATRIX_VERDICT'] == 'COMPLETE')

_d = observed_doc(); _d['files'][2]['versioninfo']['ProductVersion'] = 'n7.1.2'
rc, out, man = build_obs(_d)
check('O18_productversion_disagree_ffmpeg_version_not_observed', rc == 3 and man['ffmpeg_baseline']['ffmpeg_version'] == 'not_observed' and man['ffmpeg_baseline']['id'] == 'not_observed')
_cp = os.path.join(tempfile.mkdtemp(), 'expected-copy.json'); shutil.copyfile(EXPECTED_PATH, _cp); os.chmod(_cp, 0o444)
_t2 = tempfile.mkdtemp(); _r2 = os.path.join(_t2, 'results')
rc, out = ffb('build', '--results', _r2, '--observed', _cp)
check('O19_expected_copy_other_path_rejected_by_content', rc == 2 and 'EXPECTED_FILE(content)' in out)
shutil.rmtree(_t2)

# --- sha_check ---
def shatree(n_h=29, rel=False, extra=None, mutate=None, cr=False, drop_bx=False, lines=None):
    tmp = tempfile.mkdtemp(); ent = []
    def add(rp, data):
        p = os.path.join(tmp, *rp.split('/')); os.makedirs(os.path.dirname(p), exist_ok=True); open(p, 'wb').write(data)
        ent.append((hashlib.sha256(data).hexdigest(), rp.replace('/', '\\')))
    for i in range(n_h): add('harness/h%02d.ps1' % i, b'h%d' % i)
    add('B/dmp.zip', b'zip')
    if not drop_bx:
        for i in range(32): add('B/x/f%02d.dll' % i, b'x%d' % i)
    else:
        for i in range(32): add('B/y/f%02d.dll' % i, b'x%d' % i)
    add('media/av1.mkv', b'av1'); add('media/ctl.mkv', b'ctl')
    if rel: add('R/dmp-rel.zip', b'rel')
    body = '\n'.join('%s  %s' % e for e in ent) + '\n'
    if cr: body = body.replace('\n', '\r\n')
    lp = os.path.join(tmp, 'KI027-EXPECTED-SHA.txt'); open(lp, 'wb').write(body.encode())
    if extra: open(os.path.join(tmp, *extra.split('/')), 'wb').write(b'e')
    if mutate: open(os.path.join(tmp, *mutate.split('/')), 'wb').write(b'changed')
    lsha = hashlib.sha256(open(lp, 'rb').read()).hexdigest()
    buf = io.StringIO()
    with contextlib.redirect_stdout(buf):
        rc = S.main(['--root', tmp, '--expected', lp, '--expected-sha', lsha if lines != 'badsha' else '0' * 64, '--expected-lines', '65' if rel else '64'])
    shutil.rmtree(tmp); return rc, buf.getvalue()
rc, o = shatree(); check('H0_pass_64', rc == 0 and 'SHA_CHECK_VERDICT=PASS expected=64 match=64' in o)
rc, o = shatree(rel=True); check('H1_pass_65_with_release', rc == 0 and 'expected=65 match=65' in o)
rc, o = shatree(n_h=28); check('H2_count63_blocked', rc == 3 and 'EXPECTED_COUNT=63!=64' in o)
rc, o = shatree(lines='badsha'); check('H3_list_sha_mismatch', rc == 3 and 'EXPECTED_LIST_SHA_MISMATCH' in o)
rc, o = shatree(extra='media/extra.mkv'); check('H4_extra_media_blocked', rc == 3 and 'EXTRA(media/extra.mkv)' in o)
rc, o = shatree(mutate='B/x/f03.dll'); check('H5_mismatch_blocked', rc == 3 and 'MISMATCH(B/x/f03.dll)' in o)
rc, o = shatree(drop_bx=True); check('H6_coverage_bx_missing', rc == 3 and 'COVERAGE_MISSING(B/x/)' in o)
rc, o = shatree(cr=True); check('H7_cr_in_list_blocked', rc == 3 and 'EXPECTED_LIST_HAS_CR' in o)
rc, o = shatree(extra='media.part'); check('H8_partial_root_blocked', rc == 3 and 'PARTIAL_FILE(media.part)' in o)

for n in R:
    print(('FAIL ' if n in FAIL else 'PASS ') + n)
print('FIXTURE_TOTAL=%d PASS=%d FAIL=%d EXPECTED_TOTAL=%d' % (len(R), len(R) - len(FAIL), len(FAIL), EXPECTED_TOTAL))
if len(R) != EXPECTED_TOTAL:
    print('FIXTURE_COUNT_MISMATCH ran=%d expected=%d' % (len(R), EXPECTED_TOTAL))
sys.exit(1 if FAIL or len(R) != EXPECTED_TOTAL else 0)

"""
Stuck Shift - main menu loop, variation 3 ("Stuck Key Theme").
Original procedural composition. 4/4, 36 bars @ 96 BPM = exactly 90 s, seamless loop.

Form: Intro (4) | A (8) | B (8, the little 'adventure' lift) | A' (8) | C (8, winds back to the intro)

Layers: warm FM electric piano (melody + chords), mellow pads, round synth bass, rain,
and a gentle lo-fi kit made of keyboard sounds (spacebar thump, Enter clack, pitched key ticks).

The stuck key lives INSIDE the melody: one note of the motif sometimes plays normally,
sometimes repeats like a held key, sometimes hesitates before it comes in.

Usage:  python compose_menu_music_keytheme.py out.wav
"""
import sys
import numpy as np
from scipy.signal import butter, sosfilt, fftconvolve
from scipy.io import wavfile

SR = 44100
BARS = 36
LOOP_SECONDS = 90.0
BAR = LOOP_SECONDS / BARS          # 2.5 s
BEAT = BAR / 4                     # 0.625 s (96 BPM)
N = int(round(LOOP_SECONDS * SR))
TAIL = 8 * SR

rng = np.random.default_rng(31415)
L = np.zeros(N + TAIL)
R = np.zeros(N + TAIL)
VERB_L = np.zeros(N + TAIL)
VERB_R = np.zeros(N + TAIL)


def midi_hz(m):
    return 440.0 * 2 ** ((m - 69) / 12)


def t_of(bar, beat=0.0, swing=True):
    whole = np.floor(beat)
    frac = beat - whole
    if swing and abs(frac - 0.5) < 1e-6:
        frac = 0.57
    return bar * BAR + (whole + frac) * BEAT


def add(sig_l, sig_r, t, send=0.0):
    start = int(round(t * SR))
    if start < 0:
        start += N
    if start >= N:
        return
    end = min(start + len(sig_l), N + TAIL)
    seg = end - start
    L[start:end] += sig_l[:seg]
    R[start:end] += sig_r[:seg]
    if send > 0:
        VERB_L[start:end] += sig_l[:seg] * send
        VERB_R[start:end] += sig_r[:seg] * send


def pan(sig, p):
    a = (p + 1) * np.pi / 4
    return sig * np.cos(a), sig * np.sin(a)


def human(t, amount=0.007):
    return t + rng.normal(0, amount)


def bp(lo, hi):
    return butter(2, [lo, hi], 'band', fs=SR, output='sos')


# ---------------------------------------------------------------- instruments

def epiano(midi, dur, vel=0.8):
    f = midi_hz(midi)
    decay = float(np.clip(1.9 * (440 / f) ** 0.35, 0.8, 3.5))
    t = np.arange(int((dur + 1.2) * SR)) / SR
    index = 1.5 * vel * np.exp(-t / 0.3) + 0.25
    body = np.sin(2 * np.pi * f * t + index * np.sin(2 * np.pi * f * t))
    tine = 0.16 * vel * np.sin(2 * np.pi * f * 7.02 * t) * np.exp(-t / 0.035)
    env = np.exp(-t / decay) * np.minimum(1, t / 0.004)
    rel = np.clip(1 - (t - dur) / 0.3, 0, 1)
    y = (body + tine) * env * rel * vel
    trem = 0.10 * np.sin(2 * np.pi * 4.6 * t)
    return y * (1 + trem), y * (1 - trem)


def pad(midis, dur, level=0.04):
    t = np.arange(int((dur + 1.6) * SR)) / SR
    yl = np.zeros_like(t)
    yr = np.zeros_like(t)
    for m in midis:
        f0 = midi_hz(m)
        for det, side in ((-6, 'l'), (0, 'c'), (6, 'r')):
            f = f0 * 2 ** (det / 1200)
            ph = rng.uniform(0, 2 * np.pi)
            h = np.arange(1, 9)
            h = h[f * h < 5000]
            v = (np.sin(2 * np.pi * f * h[:, None] * t[None, :] + ph * h[:, None]) / h[:, None]).sum(axis=0)
            if side in ('l', 'c'):
                yl += v
            if side in ('r', 'c'):
                yr += v
    env = np.minimum(1, t / 0.8) * np.clip(1 - (t - dur) / 1.4, 0, 1)
    sos = butter(2, 1000, 'low', fs=SR, output='sos')
    return sosfilt(sos, yl) * env * level, sosfilt(sos, yr) * env * level


def synth_bass(midi, dur, vel=0.8):
    """Round, warm: sine + a little soft triangle, low-passed."""
    f = midi_hz(midi)
    t = np.arange(int((dur + 0.25) * SR)) / SR
    y = np.sin(2 * np.pi * f * t) + 0.18 * np.sin(2 * np.pi * 2 * f * t) + 0.06 * np.sin(2 * np.pi * 3 * f * t)
    env = np.minimum(1, t / 0.01) * np.exp(-t / 1.6) * np.clip(1 - (t - dur) / 0.08, 0, 1)
    return y * env * vel


def pulse_pluck(midi, dur, vel=1.0):
    f = midi_hz(midi)
    t = np.arange(int((dur + 0.3) * SR)) / SR
    h = np.arange(1, 14)
    h = h[f * h < 8000]
    amps = np.sin(np.pi * h * 0.3) / h
    y = (amps[:, None] * np.sin(2 * np.pi * f * h[:, None] * t[None, :])).sum(axis=0)
    env = np.minimum(1, t / 0.004) * np.exp(-t / 0.22)
    return sosfilt(butter(2, 2400, 'low', fs=SR, output='sos'), y) * env * vel


# keyboard kit -------------------------------------------------------
def spacebar(vel=1.0):
    """Long key, soft low thump plus a wide plastic clack."""
    t = np.arange(int(0.3 * SR)) / SR
    f = 50 + 28 * np.exp(-t / 0.025)
    thump = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.11)
    clack = sosfilt(bp(300, 1600), rng.standard_normal(len(t))) * np.exp(-t / 0.012)
    return (thump + 0.35 * clack) * np.minimum(1, t / 0.002) * vel


def enter_clack(vel=1.0):
    """Bigger key: mid clack + body thock. Stands in for a snare, very softly."""
    t = np.arange(int(0.2 * SR)) / SR
    clack = sosfilt(bp(900, 4500), rng.standard_normal(len(t))) * np.exp(-t / 0.028)
    thock = np.sin(2 * np.pi * 340 * t) * np.exp(-t / 0.035)
    return (0.7 * clack + 0.5 * thock) * np.minimum(1, t / 0.001) * vel


def key_tick(pitch_midi, vel=1.0):
    """Small key: bright tick with a tiny pitched resonance (tuned to the chord)."""
    t = np.arange(int(0.06 * SR)) / SR
    tick = sosfilt(bp(3000, 9000), rng.standard_normal(len(t))) * np.exp(-t / 0.004)
    ping = np.sin(2 * np.pi * midi_hz(pitch_midi) * t) * np.exp(-t / 0.018)
    return (0.6 * tick + 0.4 * ping) * np.minimum(1, t / 0.0005) * vel


# ---------------------------------------------------------------- harmony (D major)
# bar -> list of (beat, bass, voicing)
A_PROG = [
    [(0, 38, [54, 57, 61, 64])],                       # Dmaj9
    [(0, 35, [54, 57, 62, 64])],                       # Bm11
    [(0, 43, [54, 59, 62, 66])],                       # Gmaj7
    [(0, 45, [54, 57, 61, 64])],                       # A6
    [(0, 40, [55, 59, 62, 66])],                       # Em9
    [(0, 42, [52, 57, 61, 64])],                       # F#m7
    [(0, 43, [54, 59, 62, 66])],                       # Gmaj7
    [(0, 45, [55, 59, 62, 64]), (2, 45, [55, 61, 64, 67])],   # A9sus4 -> A7
]
B_PROG = [
    [(0, 43, [54, 59, 62, 66])],                       # Gmaj7
    [(0, 43, [57, 61, 64, 69])],                       # A/G  (the lift)
    [(0, 42, [52, 57, 61, 64])],                       # F#m7
    [(0, 47, [54, 57, 62, 66])],                       # Bm7
    [(0, 40, [55, 59, 62, 66])],                       # Em9
    [(0, 45, [57, 61, 64, 69])],                       # A
    [(0, 42, [57, 62, 66, 69])],                       # D/F#
    [(0, 43, [54, 59, 62, 66]), (2, 45, [55, 61, 64, 67])],   # Gmaj7 -> A7
]

# Melody: (bar, beat, midi, beats, stuck?)  - the 'stuck' note is the one that may repeat / hesitate
A_MEL = [
    (0, 0, 78, .5, 0), (0, .5, 81, .5, 0), (0, 1, 83, 1, 0), (0, 2, 81, 1, 1), (0, 3, 76, 1, 0),
    (1, 0, 78, 1.5, 0), (1, 1.5, 74, .5, 0), (1, 2, 76, 1, 0), (1, 3, 78, 1, 0),
    (2, 0, 78, .5, 0), (2, .5, 81, .5, 0), (2, 1, 83, 1, 0), (2, 2, 86, 1, 1), (2, 3, 85, .5, 0), (2, 3.5, 83, .5, 0),
    (3, 0, 81, 2, 0), (3, 2.5, 78, .5, 0), (3, 3, 76, 1, 0),
    (4, 0, 79, .5, 0), (4, .5, 78, .5, 0), (4, 1, 76, 1, 0), (4, 2, 71, 1, 1), (4, 3, 74, 1, 0),
    (5, 0, 73, 1.5, 0), (5, 1.5, 76, .5, 0), (5, 2, 81, 2, 0),
    (6, 0, 83, 1, 0), (6, 1, 81, .5, 0), (6, 1.5, 78, .5, 0), (6, 2, 74, 1.5, 1), (6, 3.5, 76, .5, 0),
    (7, 0, 76, 2, 0), (7, 2, 73, 2, 0),
]
B_MEL = [
    (0, 0, 83, 1, 0), (0, 1, 81, .5, 0), (0, 1.5, 83, .5, 0), (0, 2, 86, 2, 0),
    (1, 0, 85, 1, 0), (1, 1, 83, .5, 0), (1, 1.5, 81, .5, 0), (1, 2, 76, 2, 0),
    (2, 0, 81, 1.5, 0), (2, 1.5, 78, .5, 0), (2, 2, 85, 1, 1), (2, 3, 81, 1, 0),
    (3, 0, 83, 3, 0),
    (4, 0, 79, 1, 0), (4, 1, 78, .5, 0), (4, 1.5, 76, .5, 0), (4, 2, 83, 2, 0),
    (5, 0, 81, 1, 0), (5, 1, 85, 1, 0), (5, 2, 88, 1, 1), (5, 3, 85, 1, 0),
    (6, 0, 86, 2, 0), (6, 2, 81, 1, 0), (6, 3, 78, 1, 0),
    (7, 0, 79, 2, 0), (7, 2, 81, 2, 0),
]

STUCK_CYCLE = ['normal', 'repeat', 'normal', 'hesitate', 'repeat_long', 'normal', 'hesitate', 'repeat']
stuck_count = [0]


def melody_note(t, m, beats, level, stuck=False, send=0.35):
    dur = beats * BEAT
    if not stuck:
        l, r = epiano(m, dur, vel=level + rng.uniform(-0.025, 0.025))
        add(l * 0.95, r * 1.05, human(t), send=send)
        return
    mode = STUCK_CYCLE[stuck_count[0] % len(STUCK_CYCLE)]
    stuck_count[0] += 1
    t = human(t, 0.004)
    if mode == 'normal':
        l, r = epiano(m, dur, vel=level)
        add(l * 0.95, r * 1.05, t, send=send)
    elif mode in ('repeat', 'repeat_long'):
        # the key chatters: quick re-strikes with a tick each, then it finally holds
        offsets = [0, .085, .165, .24] if mode == 'repeat' else [0, .08, .155, .225, .29, .35]
        for i, o in enumerate(offsets[:-1]):
            l, r = epiano(m, 0.06, vel=level * (0.85 - 0.05 * i))
            add(l * 0.95, r * 1.05, t + o, send=send)
            add(*pan(key_tick(m - 12, 0.025), 0.3), t + o - 0.002, send=0.15)
        hold = max(0.1, dur - offsets[-1])
        l, r = epiano(m, hold, vel=level)
        add(l * 0.95, r * 1.05, t + offsets[-1], send=send)
    else:  # 'hesitate': a little key tick on time, the note itself arrives a 16th late
        add(*pan(key_tick(m - 12, 0.03), 0.3), t, send=0.15)
        late = BEAT * 0.25 + rng.uniform(0, 0.03)
        l, r = epiano(m, max(0.1, dur - late), vel=level * 1.05)
        add(l * 0.95, r * 1.05, t + late, send=send)


# ---------------------------------------------------------------- arrangement
# (section, bars) - 'I' intro, 'A', 'B', 'A2', 'C'
FORM = ['I'] * 4 + ['A'] * 8 + ['B'] * 8 + ['A2'] * 8 + ['C'] * 8

for bar in range(BARS):
    sec = FORM[bar]
    b = (bar - 4) % 8 if bar >= 4 else bar + 4          # intro uses the 2nd half of A's progression
    prog = B_PROG if sec == 'B' else A_PROG
    changes = prog[b]

    for i, (beat, root, voicing) in enumerate(changes):
        nxt = changes[i + 1][0] if i + 1 < len(changes) else 4
        dur = (nxt - beat) * BEAT
        t = t_of(bar, beat, swing=False)

        add(*pad(voicing, dur, level=0.035 if sec != 'C' else 0.042), t, send=0.5)

        # e-piano chords: rolled on 1, a light swung push on the 'and' of 2
        roll_level = 0.11 if sec in ('I', 'C') else 0.12
        for k, m in enumerate(voicing):
            l, r = epiano(m, dur * 0.85, vel=roll_level + rng.uniform(-0.015, 0.015))
            add(l, r, human(t + 0.014 * k, 0.003), send=0.3)
        if sec in ('A', 'B', 'A2') and nxt - beat >= 4:
            for m in voicing[1:]:
                l, r = epiano(m, BEAT * 0.35, vel=0.075)
                add(l, r, human(t_of(bar, 2.5), 0.004), send=0.3)

        # bass: root on 1, octave on the swung 'and' of 2, little approach on 4 (A / B sections)
        if sec != 'I':
            bv = 0.15 if sec == 'C' else 0.19
            add(*pan(synth_bass(root, dur * 0.55, vel=bv), 0), human(t, 0.003))
            if nxt - beat >= 4 and sec != 'C':
                add(*pan(synth_bass(root + 12, BEAT * 0.4, vel=bv * 0.55), 0), human(t_of(bar, 2.5), 0.004))
                add(*pan(synth_bass(root + 7, BEAT * 0.9, vel=bv * 0.7), 0), human(t_of(bar, 3), 0.004))

    # melody
    if sec in ('A', 'A2'):
        lvl = 0.30 if sec == 'A' else 0.32
        for (mb, beat, m, d, stuck) in A_MEL:
            if mb == b:
                if sec == 'A2' and mb in (5, 6) and beat == 0:
                    m += 12 if m < 80 else 0                # A': a couple of notes lift
                melody_note(t_of(bar, beat), m, d, lvl, bool(stuck))
    elif sec == 'B':
        for (mb, beat, m, d, stuck) in B_MEL:
            if mb == b:
                melody_note(t_of(bar, beat), m, d, 0.28, bool(stuck))
    elif sec == 'C':
        # winding down: the motif's first half only, softer, every other bar
        if b in (0, 2, 4):
            for (mb, beat, m, d, stuck) in A_MEL:
                if mb == b and beat <= 2:
                    melody_note(t_of(bar, beat), m, d, 0.22, bool(stuck))
    elif sec == 'I' and bar == 3:
        melody_note(t_of(bar, 2), 81, 2, 0.2, True)        # a teaser: the stuck note alone

    # 'adventure' sparkle arpeggio in B (and lightly in A2): chord tones up, 8ths, quiet
    if sec in ('B', 'A2'):
        voicing = changes[0][2]
        notes = [voicing[0] + 12, voicing[1] + 12, voicing[2] + 12, voicing[3] + 12]
        lvl = 0.030 if sec == 'B' else 0.018
        for k in range(8):
            m = notes[[0, 1, 2, 3, 2, 1, 2, 3][k]]
            add(*pan(pulse_pluck(m, BEAT * 0.4, vel=lvl), 0.45), human(t_of(bar, k * 0.5), 0.004), send=0.4)

    # keyboard kit
    chord_tone = changes[0][2][2] + 24
    for k in range(8):
        beat = k * 0.5
        v = (0.020 if k % 2 == 0 else 0.013) * (0.7 if sec in ('I', 'C') else 1.0)
        add(*pan(key_tick(chord_tone + (0 if k % 4 else 5), v), -0.35), human(t_of(bar, beat), 0.004), send=0.1)
    if sec in ('A', 'B', 'A2'):
        add(*pan(spacebar(0.16), 0), human(t_of(bar, 0, False), 0.003))
        add(*pan(spacebar(0.10), 0), human(t_of(bar, 2.5), 0.003))
        for beat in (1, 3):
            add(*pan(enter_clack(0.05), 0.15), human(t_of(bar, beat, False), 0.004), send=0.22)
    elif sec == 'C' and b < 6:
        add(*pan(spacebar(0.09), 0), human(t_of(bar, 0, False), 0.003))

# ---------------------------------------------------------------- rain (exactly periodic) + drips
def periodic_noise(lo, hi, tilt):
    spec = np.fft.rfft(rng.standard_normal(N))
    f = np.fft.rfftfreq(N, 1 / SR)
    shape = np.zeros_like(f)
    band = f > 20
    shape[band] = (f[band] / 1000.0) ** (-tilt)
    shape *= 1 / (1 + (lo / np.maximum(f, 1)) ** 4)
    shape *= 1 / (1 + (f / hi) ** 4)
    y = np.fft.irfft(spec * shape, n=N)
    return y / np.std(y)

tt = np.arange(N) / SR
drift = 1 + 0.15 * np.sin(2 * np.pi * 2 * tt / LOOP_SECONDS) + 0.07 * np.sin(2 * np.pi * 5 * tt / LOOP_SECONDS + 2.1)
L[:N] += periodic_noise(250, 6000, 0.5) * 0.020 * drift
R[:N] += periodic_noise(250, 6000, 0.5) * 0.020 * drift
for _ in range(int(LOOP_SECONDS * 2.5)):
    t = rng.uniform(0, LOOP_SECONDS - 0.05)
    f = rng.uniform(2500, 5500)
    td = np.arange(int(0.03 * SR)) / SR
    drop = np.sin(2 * np.pi * f * td * (1 + 0.6 * td / 0.03)) * np.exp(-td / 0.005)
    add(*pan(drop * rng.uniform(0.004, 0.011), rng.uniform(-0.9, 0.9)), t, send=0.3)

# ---------------------------------------------------------------- reverb
def make_ir(seed_shift):
    n = int(2.4 * SR)
    t = np.arange(n) / SR
    r = np.random.default_rng(3000 + seed_shift).standard_normal(n)
    ir = sosfilt(butter(2, 4000, 'low', fs=SR, output='sos'), r) * np.exp(-6.9 * t / 2.1)
    ir = np.concatenate([np.zeros(int(0.02 * SR)), ir])
    return ir / np.sqrt(np.sum(ir ** 2))

L += fftconvolve(VERB_L, make_ir(1))[:N + TAIL] * 0.55
R += fftconvolve(VERB_R, make_ir(2))[:N + TAIL] * 0.55

# ---------------------------------------------------------------- fold tails -> seamless loop, master
out_l = L[:N].copy()
out_r = R[:N].copy()
out_l[:TAIL] += L[N:N + TAIL]
out_r[:TAIL] += R[N:N + TAIL]

def circular_filter(x, sos):
    y = sosfilt(sos, np.concatenate([x, x]))
    return y[len(x):]

hp = butter(2, 40, 'high', fs=SR, output='sos')
lp = butter(2, 10000, 'low', fs=SR, output='sos')
out_l = circular_filter(circular_filter(out_l, hp), lp)
out_r = circular_filter(circular_filter(out_r, hp), lp)

mix = np.stack([out_l, out_r], axis=1)
mix = mix / np.max(np.abs(mix)) * 1.05
mix = np.tanh(mix) / np.tanh(1.05)
mix = mix * (10 ** (-3.0 / 20))

out_path = sys.argv[1]
wavfile.write(out_path, SR, (mix * 32767).astype(np.int16))
rms = 20 * np.log10(np.sqrt(np.mean(mix ** 2)))
print(f"wrote {out_path}: {len(mix)} samples ({len(mix)/SR:.3f}s), RMS {rms:.1f} dBFS, "
      f"seam jump {np.abs(mix[0] - mix[-1]).max():.4f}, stuck notes rendered {stuck_count[0]}")

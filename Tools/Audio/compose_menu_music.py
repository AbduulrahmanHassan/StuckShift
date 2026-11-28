"""
Stuck Shift - main menu loop ("Late Shift").
Original procedural composition. 32 bars @ 85.33 BPM = exactly 90 s, seamless loop.

Layers: FM electric piano (melody + comping), warm pad, sine bass, brushed percussion,
rain ambience, mechanical key clicks, and a "stuck key" repeated-note motif.

Seamless looping: every event starts inside [0, N). Everything that rings past N
(release tails, reverb) is folded back onto the start, so sample N-1 flows into sample 0.
"""
import sys
import numpy as np
from scipy.signal import butter, sosfilt, fftconvolve
from scipy.io import wavfile

SR = 44100
BARS = 32
LOOP_SECONDS = 90.0
BAR = LOOP_SECONDS / BARS          # 2.8125 s
BEAT = BAR / 4                     # 0.703125 s  (85.33 BPM)
N = int(round(LOOP_SECONDS * SR))  # 3,969,000 samples
TAIL = 8 * SR                      # room for tails, folded back at the end

rng = np.random.default_rng(20261127)
L = np.zeros(N + TAIL)
R = np.zeros(N + TAIL)
VERB_L = np.zeros(N + TAIL)        # reverb send bus
VERB_R = np.zeros(N + TAIL)


def midi_hz(m):
    return 440.0 * 2 ** ((m - 69) / 12)


def t_of(bar, beat=0.0, swing=True):
    """Time in seconds. Off-beat 8ths are swung (lazy lo-fi feel)."""
    whole = np.floor(beat)
    frac = beat - whole
    if swing and abs(frac - 0.5) < 1e-6:
        frac = 0.58
    return bar * BAR + (whole + frac) * BEAT


def add(sig_l, sig_r, t, send=0.0):
    start = int(round(t * SR))
    if start < 0:                  # nudged before 0 by humanising: belongs at the loop's end
        start += N
    if start >= N:                 # never start events past the loop point
        return
    n = len(sig_l)
    end = min(start + n, N + TAIL)
    seg = end - start
    L[start:end] += sig_l[:seg]
    R[start:end] += sig_r[:seg]
    if send > 0:
        VERB_L[start:end] += sig_l[:seg] * send
        VERB_R[start:end] += sig_r[:seg] * send


def pan(sig, p):
    """p: -1 left .. +1 right, constant power."""
    a = (p + 1) * np.pi / 4
    return sig * np.cos(a), sig * np.sin(a)


def human(t, amount=0.008):
    return t + rng.normal(0, amount)


# ---------------------------------------------------------------- instruments

def epiano(midi, dur, vel=0.8):
    """FM electric piano: soft bell attack, warm body, stereo tremolo."""
    f = midi_hz(midi)
    decay = float(np.clip(1.9 * (440 / f) ** 0.35, 0.8, 3.5))
    length = dur + 1.2
    t = np.arange(int(length * SR)) / SR
    index = 1.6 * vel * np.exp(-t / 0.35) + 0.25
    body = np.sin(2 * np.pi * f * t + index * np.sin(2 * np.pi * f * t))
    tine = 0.18 * vel * np.sin(2 * np.pi * f * 7.02 * t) * np.exp(-t / 0.04)
    env = np.exp(-t / decay) * np.minimum(1, t / 0.004)
    rel = np.clip(1 - (t - dur) / 0.35, 0, 1)            # key release
    y = (body + tine) * env * rel * vel
    trem = 0.12 * np.sin(2 * np.pi * 4.2 * t)
    return y * (1 + trem), y * (1 - trem)


def pad(midis, dur, level=0.05):
    """Detuned additive saws, slow attack, low-passed. Soft and wide."""
    length = dur + 1.8
    t = np.arange(int(length * SR)) / SR
    yl = np.zeros_like(t)
    yr = np.zeros_like(t)
    for m in midis:
        f0 = midi_hz(m)
        for det, side in ((-7, 'l'), (0, 'c'), (7, 'r')):
            f = f0 * 2 ** (det / 1200)
            ph = rng.uniform(0, 2 * np.pi)
            v = np.zeros_like(t)
            for h in range(1, 9):
                if f * h > 6000:
                    break
                v += np.sin(2 * np.pi * f * h * t + ph * h) / h
            if side in ('l', 'c'):
                yl += v
            if side in ('r', 'c'):
                yr += v
    env = np.minimum(1, t / 0.9) * np.clip(1 - (t - dur) / 1.6, 0, 1)
    sos = butter(2, 1100, 'low', fs=SR, output='sos')
    return sosfilt(sos, yl) * env * level, sosfilt(sos, yr) * env * level


def bass(midi, dur, vel=0.8):
    f = midi_hz(midi)
    t = np.arange(int((dur + 0.3) * SR)) / SR
    y = np.sin(2 * np.pi * f * t) + 0.25 * np.sin(4 * np.pi * f * t) * np.exp(-t / 0.3)
    env = np.minimum(1, t / 0.012) * np.exp(-t / 2.5) * np.clip(1 - (t - dur) / 0.12, 0, 1)
    return y * env * vel


def noise_burst(length, lo, hi, decay, attack=0.002):
    t = np.arange(int(length * SR)) / SR
    n = rng.standard_normal(len(t))
    sos = butter(2, [lo, hi], 'band', fs=SR, output='sos')
    return sosfilt(sos, n) * np.exp(-t / decay) * np.minimum(1, t / attack)


def brush_swish(vel=1.0):
    t = np.arange(int(0.45 * SR)) / SR
    n = rng.standard_normal(len(t))
    sos = butter(2, [1500, 7000], 'band', fs=SR, output='sos')
    env = np.sin(np.pi * np.clip(t / 0.45, 0, 1)) ** 1.5      # swells in and out
    return sosfilt(sos, n) * env * vel


def soft_kick(vel=1.0):
    t = np.arange(int(0.35 * SR)) / SR
    f = 55 + 40 * np.exp(-t / 0.03)
    ph = 2 * np.pi * np.cumsum(f) / SR
    return np.sin(ph) * np.exp(-t / 0.12) * np.minimum(1, t / 0.003) * vel


def key_click(pitch_hz=900.0, vel=1.0):
    """Mechanical keyboard: sharp top click + short body 'thock'."""
    t = np.arange(int(0.06 * SR)) / SR
    click = noise_burst(0.06, 2500, 7000, 0.004, attack=0.0004)
    thock = np.sin(2 * np.pi * pitch_hz * t) * np.exp(-t / 0.012)
    bottom = noise_burst(0.06, 600, 2000, 0.006, attack=0.0005)
    y = 0.6 * click + 0.5 * thock + 0.35 * bottom
    return y * vel


def pulse_lead(midi, dur, vel=1.0):
    """Soft, filtered 25% pulse - the little 8-bit flavour."""
    f = midi_hz(midi)
    t = np.arange(int((dur + 0.1) * SR)) / SR
    y = np.zeros_like(t)
    for h in range(1, 12):
        if f * h > 9000:
            break
        y += np.sin(np.pi * h * 0.25) / h * np.sin(2 * np.pi * f * h * t)
    vib = 1 + 0.004 * np.sin(2 * np.pi * 5 * t) * np.minimum(1, t / 0.3)
    y = y * vib
    env = np.minimum(1, t / 0.01) * np.exp(-t / 1.2) * np.clip(1 - (t - dur) / 0.08, 0, 1)
    sos = butter(2, 2600, 'low', fs=SR, output='sos')
    return sosfilt(sos, y) * env * vel


# ---------------------------------------------------------------- harmony (F major)
# Each bar: list of (beat, bass_midi, chord_voicing)
F2, G2, A2, Bb2, C3, D3, E2 = 41, 43, 45, 46, 48, 50, 40
PROG = [
    [(0, F2, [57, 60, 64, 67])],                                # Fmaj9
    [(0, E2 + 12, [55, 59, 62]), (2, A2, [55, 61, 64])],        # Em7 -> A7
    [(0, D3 - 12, [53, 57, 60, 64])],                           # Dm9
    [(0, G2, [53, 58, 62]), (2, C3 - 12, [52, 58, 62])],        # Gm7 -> C9
    [(0, Bb2, [57, 62, 65])],                                   # Bbmaj7
    [(0, Bb2, [55, 61, 65])],                                   # Bbm6 (cosy minor iv)
    [(0, A2, [55, 60, 64])],                                    # Am7
    [(0, G2, [53, 58, 60, 62]), (2, C3 - 12, [52, 58, 62])],    # Gm11 -> C9
]

# Melody: (bar_in_phrase, beat, midi, dur_beats)
MELODY = [
    (0, 0, 72, 1.5), (0, 1.5, 69, 0.5), (0, 2, 67, 1), (0, 3, 69, 1),
    (1, 0, 76, 1), (1, 1, 74, 1), (1, 2, 73, 2),
    (2, 0, 74, 1), (2, 1, 76, 0.5), (2, 1.5, 77, 1.5), (2, 3, 76, 1),
    (3, 0, 74, 2), (3, 2, 72, 1), (3, 3, 70, 1),
    (4, 0, 69, 1.5), (4, 1.5, 65, 0.5), (4, 2, 74, 2),
    (5, 0, 73, 1.5), (5, 1.5, 72, 0.5), (5, 2, 70, 1), (5, 3, 67, 1),
    (6, 0, 76, 1.5), (6, 1.5, 74, 0.5), (6, 2, 72, 2),
    (7, 0, 74, 1), (7, 1, 72, 1), (7, 2, 70, 1), (7, 3, 67, 1),
]
# Phrase-3 variation: a few notes lifted, a little turn in bar 7.
MELODY_VAR = {
    (2, 1.5): 81, (6, 0): 79, (6, 1.5): 76,
}


def stuck_key(bar, beat=3.0, note=84, reps=5, vel=0.5):
    """A key that won't let go: the same note repeating, a click on each, then a release clack."""
    t0 = t_of(bar, beat, swing=False)
    gaps = [0.0, 0.09, 0.175, 0.255, 0.335, 0.42, 0.50][:reps]
    for i, g in enumerate(gaps):
        v = vel * (1 - 0.08 * i)
        l, r = epiano(note, 0.08, vel=v * 0.55)
        l, r = l * 0.5, r * 0.5
        add(l * 0.8, r * 1.0, t0 + g, send=0.35)
        c = key_click(1150, vel=0.035 * v / vel)
        add(*pan(c, 0.35), t0 + g - 0.004, send=0.15)
    # the key finally pops back up
    c = key_click(760, vel=0.05)
    add(*pan(c, 0.35), t0 + gaps[-1] + 0.12, send=0.2)


# ---------------------------------------------------------------- arrangement
for bar in range(BARS):
    phrase, b = divmod(bar, 8)
    changes = PROG[b]

    for i, (beat, root, voicing) in enumerate(changes):
        nxt = changes[i + 1][0] if i + 1 < len(changes) else 4
        dur = (nxt - beat) * BEAT
        t = t_of(bar, beat, swing=False)

        # pad underneath everything
        add(*pad(voicing, dur, level=0.045), t, send=0.5)

        # bass: root on the chord, little walk-up pickup at the end of some bars
        bv = 0.13 if phrase == 0 else 0.17
        y = bass(root, dur * 0.95, vel=bv)
        add(*pan(y, 0.0), human(t, 0.004))

        # e-piano comping: soft rolled chord, plus a swung stab in later phrases
        for k, m in enumerate(voicing):
            v = 0.13 + rng.uniform(-0.02, 0.02)
            l, r = epiano(m, dur * 0.9, vel=v)
            add(*(np.array([l, r]) * 0.9), human(t + 0.012 * k, 0.004), send=0.35)
        if phrase > 0 and nxt - beat >= 4:
            for m in voicing[1:]:
                l, r = epiano(m, BEAT * 0.4, vel=0.09)
                add(l, r, human(t_of(bar, 2.5), 0.005), send=0.35)

    # melody
    if phrase == 0 and b < 4:
        pass                                   # intro breath: chords, rain, keys
    else:
        level = {0: 0.20, 1: 0.30, 2: 0.30, 3: 0.24}[phrase]
        for (mb, beat, m, d) in MELODY:
            if mb != b:
                continue
            if phrase == 2:
                m = MELODY_VAR.get((mb, beat), m)
            v = level + rng.uniform(-0.03, 0.03)
            l, r = epiano(m, d * BEAT, vel=v)
            t = human(t_of(bar, beat), 0.007)
            add(*(np.array([l * 0.9, r * 1.05])), t, send=0.38)
            if phrase == 2:                    # 8-bit sparkle doubling, an octave up, very quiet
                y = pulse_lead(m + 12, d * BEAT * 0.9, vel=0.035)
                add(*pan(y, -0.25), t + 0.01, send=0.4)

    # brushed percussion: soft kick on 1, swish on 2 and 4, airy ticks on swung 8ths
    if phrase > 0:
        add(*pan(soft_kick(0.13), 0), human(t_of(bar, 0, False), 0.003))
        if b % 2 == 1:
            add(*pan(soft_kick(0.08), 0), human(t_of(bar, 2.5), 0.004))
        for beat in (1, 3):
            s = brush_swish(0.05 + rng.uniform(-0.01, 0.01))
            add(*pan(s, 0.2), human(t_of(bar, beat, False) - 0.18, 0.006), send=0.15)
    for k in range(8):
        beat = k * 0.5
        v = 0.012 if phrase == 0 else 0.018
        v *= 1.0 if k % 2 == 0 else 0.7
        tick = noise_burst(0.05, 5000, 11000, 0.012) * v
        add(*pan(tick, -0.3), human(t_of(bar, beat), 0.004), send=0.1)

# the stuck-key motif, placed where the melody breathes
for bar, note in [(3, 84), (15, 84), (19, 84), (23, 84), (27, 84), (31, 84)]:
    stuck_key(bar, beat=3.0, note=note, reps=5 if bar % 8 == 7 else 4,
              vel=0.42 if bar < 8 else 0.5)

# occasional quiet "someone typing" clicks, musical: on the 16th grid
for bar in range(BARS):
    if rng.random() < 0.45:
        start = rng.integers(0, 12) * 0.25
        for k in range(rng.integers(2, 5)):
            beat = start + k * 0.25 * rng.choice([1, 1, 2])
            if beat >= 4:
                break
            c = key_click(rng.choice([820, 900, 980, 1060]), vel=0.022 + rng.uniform(0, 0.01))
            add(*pan(c, rng.uniform(-0.6, 0.6)), human(t_of(bar, beat, False), 0.006), send=0.2)

# ---------------------------------------------------------------- rain (exactly periodic)
def periodic_noise(lo, hi, tilt):
    spec = np.fft.rfft(rng.standard_normal(N))
    f = np.fft.rfftfreq(N, 1 / SR)
    shape = np.zeros_like(f)
    band = (f > 20)
    shape[band] = (f[band] / 1000.0) ** (-tilt)
    shape *= 1 / (1 + (lo / np.maximum(f, 1)) ** 4)
    shape *= 1 / (1 + (f / hi) ** 4)
    y = np.fft.irfft(spec * shape, n=N)
    return y / np.std(y)

rain_l = periodic_noise(250, 5500, 0.5)
rain_r = periodic_noise(250, 5500, 0.5)
# slow, periodic intensity drift (whole cycles over the loop)
tt = np.arange(N) / SR
drift = 1 + 0.18 * np.sin(2 * np.pi * 2 * tt / LOOP_SECONDS) + 0.08 * np.sin(2 * np.pi * 5 * tt / LOOP_SECONDS + 1.3)
L[:N] += rain_l * 0.023 * drift
R[:N] += rain_r * 0.023 * drift

# droplets on the window
for _ in range(int(LOOP_SECONDS * 3)):
    t = rng.uniform(0, LOOP_SECONDS - 0.05)
    f = rng.uniform(2500, 5500)
    tt2 = np.arange(int(0.03 * SR)) / SR
    drop = np.sin(2 * np.pi * f * tt2 * (1 + 0.6 * tt2 / 0.03)) * np.exp(-tt2 / 0.005)
    add(*pan(drop * rng.uniform(0.004, 0.012), rng.uniform(-0.9, 0.9)), t, send=0.3)

# ---------------------------------------------------------------- reverb (noise IR, decorrelated L/R)
def make_ir(seed_shift):
    n = int(2.6 * SR)
    t = np.arange(n) / SR
    r = np.random.default_rng(1000 + seed_shift).standard_normal(n)
    sos = butter(2, 4200, 'low', fs=SR, output='sos')
    ir = sosfilt(sos, r) * np.exp(-6.9 * t / 2.3)           # RT60 ~ 2.3 s
    pre = np.zeros(int(0.022 * SR))
    ir = np.concatenate([pre, ir])
    return ir / np.sqrt(np.sum(ir ** 2))

wet_l = fftconvolve(VERB_L, make_ir(1))[:N + TAIL]
wet_r = fftconvolve(VERB_R, make_ir(2))[:N + TAIL]
L += wet_l * 0.55
R += wet_r * 0.55

# ---------------------------------------------------------------- fold tails -> seamless loop
out_l = L[:N].copy()
out_r = R[:N].copy()
out_l[:TAIL] += L[N:N + TAIL]
out_r[:TAIL] += R[N:N + TAIL]

# ---------------------------------------------------------------- master: warm, soft
def circular_filter(x, sos):
    """Filter a loop without a seam: run it over two copies, keep the second."""
    y = sosfilt(sos, np.concatenate([x, x]))
    return y[len(x):]

hp = butter(2, 40, 'high', fs=SR, output='sos')
lp = butter(2, 9500, 'low', fs=SR, output='sos')
for ch in ('l', 'r'):
    x = out_l if ch == 'l' else out_r
    x = circular_filter(x, hp)
    x = circular_filter(x, lp)
    if ch == 'l':
        out_l = x
    else:
        out_r = x

mix = np.stack([out_l, out_r], axis=1)
mix = mix / np.max(np.abs(mix)) * 1.05
mix = np.tanh(mix) / np.tanh(1.05)                # gentle tape-ish saturation
mix = mix * (10 ** (-3.0 / 20))                  # -3 dBFS peak: calm menu level

out_path = sys.argv[1]
wavfile.write(out_path, SR, (mix * 32767).astype(np.int16))
rms = 20 * np.log10(np.sqrt(np.mean(mix ** 2)))
seam = np.abs(mix[0] - mix[-1]).max()
print(f"wrote {out_path}: {len(mix)} samples ({len(mix)/SR:.3f}s), RMS {rms:.1f} dBFS, seam jump {seam:.4f}")

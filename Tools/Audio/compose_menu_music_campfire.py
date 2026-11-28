"""
Stuck Shift - main menu loop, variation 2 ("Campfire").
Original procedural composition. 3/4 time, 40 bars @ 80 BPM = exactly 90 s, seamless loop.

Layers: fingerpicked acoustic guitar (modal synthesis), soft felt piano, mellow plucked bass,
music box, campfire crackle, and a "stuck key" phrase where the last note keeps repeating.

Seamless looping: every event starts inside [0, N). Everything that rings past N
(note tails, reverb) is folded back onto the start, so the end flows into the beginning.

Usage:  python compose_menu_music_campfire.py out.wav
"""
import sys
import numpy as np
from scipy.signal import butter, sosfilt, fftconvolve
from scipy.io import wavfile

SR = 44100
BEATS_PER_BAR = 3
BARS = 40
LOOP_SECONDS = 90.0
BAR = LOOP_SECONDS / BARS          # 2.25 s
BEAT = BAR / BEATS_PER_BAR         # 0.75 s  (80 BPM)
N = int(round(LOOP_SECONDS * SR))  # 3,969,000 samples
TAIL = 7 * SR

rng = np.random.default_rng(1127)
L = np.zeros(N + TAIL)
R = np.zeros(N + TAIL)
VERB_L = np.zeros(N + TAIL)
VERB_R = np.zeros(N + TAIL)


def midi_hz(m):
    return 440.0 * 2 ** ((m - 69) / 12)


def t_of(bar, beat=0.0):
    return bar * BAR + beat * BEAT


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


def human(t, amount=0.010):
    return t + rng.normal(0, amount)


# ---------------------------------------------------------------- instruments

BODY = [butter(2, [90, 130], 'band', fs=SR, output='sos'),
        butter(2, [190, 260], 'band', fs=SR, output='sos')]


def guitar(midi, ring, vel=0.8, pick_pos=0.18):
    """Nylon/steel-ish pluck via modal synthesis: harmonics with pluck-position weighting,
    higher harmonics dying faster, a soft finger-noise attack and two body resonances."""
    f = midi_hz(midi)
    length = ring + 0.4
    t = np.arange(int(length * SR)) / SR
    n = np.arange(1, int(min(7000 / f, 60)) + 1)
    freqs = f * n * np.sqrt(1 + 0.00008 * n ** 2)
    amps = np.abs(np.sin(np.pi * n * pick_pos)) / n ** 1.15 / (1 + (f * n / 2800.0) ** 4)
    tau = 2.6 * (196 / f) ** 0.35 / (1 + 0.55 * (n - 1))
    ph = rng.uniform(0, 2 * np.pi, len(n))
    partials = amps[:, None] * np.exp(-t[None, :] / tau[:, None]) * np.sin(2 * np.pi * freqs[:, None] * t[None, :] + ph[:, None])
    y = partials.sum(axis=0)
    y *= np.minimum(1, t / 0.0025)
    finger = rng.standard_normal(len(t)) * np.exp(-t / 0.006) * 0.06
    y += sosfilt(butter(2, [800, 3500], 'band', fs=SR, output='sos'), finger)
    body = sum(sosfilt(s, y) for s in BODY) * 0.5
    y = y + body
    y *= np.clip(1 - (t - ring) / 0.4, 0, 1)
    return y * vel / 4.0


def felt_piano(midi, dur, vel=0.8):
    """Soft upright with felt on the hammers: dull, round attack, gentle two-stage decay."""
    f = midi_hz(midi)
    length = dur + 1.4
    t = np.arange(int(length * SR)) / SR
    n = np.arange(1, int(min(3200 / f, 16)) + 1)
    B = 0.0003
    freqs = f * n * np.sqrt(1 + B * n ** 2)
    amps = 1 / n ** 1.9
    tau_fast = 0.35 / (1 + 0.6 * (n - 1))
    tau_slow = 3.2 * (262 / f) ** 0.4 / (1 + 0.35 * (n - 1))
    env_p = 0.55 * np.exp(-t[None, :] / tau_fast[:, None]) + 0.45 * np.exp(-t[None, :] / tau_slow[:, None])
    yl = np.zeros_like(t)
    yr = np.zeros_like(t)
    for det, side in ((-1.5, 'l'), (1.5, 'r')):           # two slightly detuned strings
        fr = freqs * 2 ** (det / 1200)
        s = (amps[:, None] * env_p * np.sin(2 * np.pi * fr[:, None] * t[None, :])).sum(axis=0)
        if side == 'l':
            yl += s
        else:
            yr += s
    attack = np.minimum(1, t / 0.008)
    thump = sosfilt(butter(2, 300, 'low', fs=SR, output='sos'),
                    rng.standard_normal(len(t))) * np.exp(-t / 0.02) * 0.15
    release = np.clip(1 - (t - dur) / 0.5, 0, 1)
    k = vel * attack * release * 0.5
    return (yl + thump) * k, (yr + thump) * k


def music_box(midi, vel=0.8):
    """Steel comb tine: fundamental + inharmonic upper modes that vanish quickly."""
    f = midi_hz(midi)
    t = np.arange(int(2.2 * SR)) / SR
    y = (np.sin(2 * np.pi * f * t) * np.exp(-t / 1.1)
         + 0.35 * np.sin(2 * np.pi * f * 2.0 * t) * np.exp(-t / 0.35)
         + 0.20 * np.sin(2 * np.pi * f * 5.4 * t) * np.exp(-t / 0.05)
         + 0.10 * np.sin(2 * np.pi * f * 8.9 * t) * np.exp(-t / 0.02))
    click = rng.standard_normal(len(t)) * np.exp(-t / 0.0015) * 0.05
    return (y * np.minimum(1, t / 0.0015) + click) * vel


def bass(midi, dur, vel=0.8):
    """Mellow plucked upright: round, short-ish, no click."""
    f = midi_hz(midi)
    t = np.arange(int((dur + 0.4) * SR)) / SR
    y = (np.sin(2 * np.pi * f * t)
         + 0.35 * np.sin(4 * np.pi * f * t) * np.exp(-t / 0.25)
         + 0.12 * np.sin(6 * np.pi * f * t) * np.exp(-t / 0.12))
    env = np.minimum(1, t / 0.015) * np.exp(-t / 1.1) * np.clip(1 - (t - dur) / 0.2, 0, 1)
    return y * env * vel


def key_click(vel=1.0, pitch_hz=950):
    t = np.arange(int(0.05 * SR)) / SR
    click = sosfilt(butter(2, [2500, 7000], 'band', fs=SR, output='sos'),
                    rng.standard_normal(len(t))) * np.exp(-t / 0.003)
    thock = np.sin(2 * np.pi * pitch_hz * t) * np.exp(-t / 0.01)
    return (0.6 * click + 0.4 * thock) * vel


# ---------------------------------------------------------------- harmony (G major, 3/4)
# (bass, guitar voicing low->high)
PROG = [
    (43, [43, 50, 55, 59, 62, 67]),     # G
    (40, [40, 47, 50, 55, 59, 62]),     # Em7
    (48, [48, 52, 55, 59, 64]),         # Cmaj7
    (50, [50, 57, 62, 67, 66]),         # Dsus4 -> D (last note F#)
    (47, [47, 50, 55, 59, 62]),         # G/B
    (48, [48, 52, 55, 60, 64]),         # C
    (45, [45, 52, 55, 60, 64]),         # Am7
    (50, [50, 57, 60, 67, 66]),         # D7sus4 -> D7
]
# fingerpicking order over six 8ths: bass, then up and down the strings
PICK = [0, 2, 4, 3, 4, 2]

# Melody (bar_in_phrase, beat, midi, beats)
MELODY = [
    (0, 0, 71, 2), (0, 2, 69, 0.5), (0, 2.5, 67, 0.5),
    (1, 0, 67, 1), (1, 1, 71, 1), (1, 2, 74, 1),
    (2, 0, 76, 2), (2, 2, 74, 1),
    (3, 0, 72, 1.5), (3, 1.5, 71, 0.5), (3, 2, 69, 1),
    (4, 0, 71, 2), (4, 2, 74, 1),
    (5, 0, 76, 1.5), (5, 1.5, 74, 0.5), (5, 2, 72, 1),
    (6, 0, 69, 1), (6, 1, 72, 1), (6, 2, 76, 1),
    (7, 0, 74, 1.5),
]
MELODY_VAR = {(2, 0): 79, (5, 0): 79, (6, 2): 79}   # phrase 4: the line lifts a little


def stuck_phrase(bar, vel=0.22, reps=4):
    """Music box: B - A - G, then the G 'sticks' and repeats, slightly uneven, then lets go to D."""
    t0 = t_of(bar, 1.5)
    seq = [(0.0, 83), (0.19, 81), (0.375, 79)]
    gap = 0.375
    for i in range(reps):
        gap += [0.12, 0.11, 0.105, 0.12, 0.10][i]
        seq.append((gap, 79))
    seq.append((gap + 0.30, 74))
    for i, (dt, m) in enumerate(seq):
        repeat = i >= 3 and m == 79
        v = vel * (0.85 if repeat else 1.0)
        y = music_box(m, vel=v)
        add(*pan(y, 0.35), t0 + dt, send=0.55)
        if repeat:                                     # the little computer-key tick on each repeat
            add(*pan(key_click(0.018), 0.4), t0 + dt - 0.003, send=0.2)


# ---------------------------------------------------------------- arrangement (5 phrases of 8 bars)
for bar in range(BARS):
    phrase, b = divmod(bar, 8)
    root, voicing = PROG[b]

    # guitar, fingerpicked 8ths; each string rings until about the end of the bar
    is_sus_bar = b in (3, 7)                           # voicing = [.., sus4 (G), 3rd (F#)]
    for k, idx in enumerate(PICK):
        idx = min(idx, len(voicing) - 1)
        ring = BAR - k * 0.5 * BEAT + 0.6
        if is_sus_bar:
            if k < 3:
                # first half of the bar: suspended G on top, damped when it resolves at beat 1.5
                m = voicing[-2] if idx >= 3 else voicing[idx]
                if idx >= 3:
                    ring = (1.5 - k * 0.5) * BEAT + 0.08
            else:
                # second half: resolved, top string F#, the next string down a plain D
                m = voicing[-1] if idx == 4 else (62 if idx == 3 else voicing[idx])
        else:
            m = voicing[idx]
        t = human(t_of(bar, k * 0.5), 0.009)
        vel = (0.95 if k == 0 else 0.62) + rng.uniform(-0.08, 0.08)
        if phrase == 4 and b >= 4:
            vel *= 0.85
        y = guitar(m, ring, vel=vel)
        add(*pan(y, -0.3 + 0.08 * idx), t, send=0.25)

    # bass: from bar 4 of the intro onward, root on 1, passing note on 3 sometimes
    if not (phrase == 0 and b < 4):
        y = bass(root - 12 if root >= 45 else root, BEAT * 1.8, vel=0.16)
        add(*pan(y, 0), human(t_of(bar, 0), 0.006), send=0.05)
        if b in (1, 5):
            y = bass(root - 12 + 2 if root >= 45 else root + 2, BEAT * 0.8, vel=0.10)
            add(*pan(y, 0), human(t_of(bar, 2), 0.006), send=0.05)

    # felt piano melody
    if phrase in (1, 2, 3) or (phrase == 4 and b < 4):
        level = {1: 0.42, 2: 0.42, 3: 0.45, 4: 0.36}[phrase]
        for (mb, beat, m, d) in MELODY:
            if mb != b:
                continue
            if phrase == 3:
                m = MELODY_VAR.get((mb, beat), m)
            l, r = felt_piano(m, d * BEAT, vel=level + rng.uniform(-0.03, 0.03))
            add(l, r, human(t_of(bar, beat), 0.012), send=0.3)
    if phrase == 4 and b >= 4:                         # piano just breathes chord tones
        for i, m in enumerate(voicing[-3:]):
            l, r = felt_piano(m + 12, BAR * 0.9, vel=0.09)
            add(l, r, human(t_of(bar, 0) + 0.03 * i, 0.008), send=0.35)

    # music box: delicate sparkles doubling a few melody notes in phrase 3
    if phrase == 2 and b in (0, 2, 4, 6):
        for (mb, beat, m, d) in MELODY:
            if mb == b and beat == 0:
                add(*pan(music_box(m + 12, vel=0.10), 0.45), human(t_of(bar, beat), 0.005), send=0.5)

# the stuck-key phrase at phrase ends (bar 8 of each phrase, plus bar 4 in the middle phrases)
for bar, v in [(7, 0.16), (15, 0.22), (19, 0.18), (23, 0.22), (27, 0.18), (31, 0.22), (39, 0.18)]:
    stuck_phrase(bar, vel=v, reps=4 if bar % 8 == 7 else 3)

# ---------------------------------------------------------------- campfire (exactly periodic bed + crackles)
def periodic_noise(lo, hi, tilt):
    spec = np.fft.rfft(rng.standard_normal(N))
    f = np.fft.rfftfreq(N, 1 / SR)
    shape = np.zeros_like(f)
    band = f > 15
    shape[band] = (f[band] / 100.0) ** (-tilt)
    shape *= 1 / (1 + (lo / np.maximum(f, 1)) ** 4)
    shape *= 1 / (1 + (f / hi) ** 4)
    y = np.fft.irfft(spec * shape, n=N)
    return y / np.std(y)

tt = np.arange(N) / SR
breath = 1 + 0.25 * np.sin(2 * np.pi * 3 * tt / LOOP_SECONDS) + 0.12 * np.sin(2 * np.pi * 7 * tt / LOOP_SECONDS + 0.7)
L[:N] += periodic_noise(60, 900, 0.9) * 0.010 * breath      # low, soft roar of the fire
R[:N] += periodic_noise(60, 900, 0.9) * 0.010 * breath

crackle_sos = butter(2, [1200, 6000], 'band', fs=SR, output='sos')
t_c = 0.0
while True:
    t_c += rng.exponential(0.22)                           # bursty, irregular
    if t_c >= LOOP_SECONDS - 0.05:
        break
    n_pops = rng.choice([1, 1, 1, 2, 3])
    for j in range(n_pops):
        dur = rng.uniform(0.001, 0.006)
        tp = np.arange(int(0.02 * SR)) / SR
        pop = sosfilt(crackle_sos, rng.standard_normal(len(tp))) * np.exp(-tp / dur)
        amp = rng.uniform(0.006, 0.026) * (1.6 if rng.random() < 0.06 else 1.0)
        add(*pan(pop * amp, rng.uniform(-0.5, 0.5)), t_c + j * rng.uniform(0.008, 0.04), send=0.08)

# ---------------------------------------------------------------- reverb: small warm room
def make_ir(seed_shift):
    n = int(2.0 * SR)
    t = np.arange(n) / SR
    r = np.random.default_rng(2000 + seed_shift).standard_normal(n)
    ir = sosfilt(butter(2, 3200, 'low', fs=SR, output='sos'), r) * np.exp(-6.9 * t / 1.6)
    ir = np.concatenate([np.zeros(int(0.015 * SR)), ir])
    return ir / np.sqrt(np.sum(ir ** 2))

L += fftconvolve(VERB_L, make_ir(1))[:N + TAIL] * 0.5
R += fftconvolve(VERB_R, make_ir(2))[:N + TAIL] * 0.5

# ---------------------------------------------------------------- fold tails -> seamless loop
out_l = L[:N].copy()
out_r = R[:N].copy()
out_l[:TAIL] += L[N:N + TAIL]
out_r[:TAIL] += R[N:N + TAIL]

def circular_filter(x, sos):
    y = sosfilt(sos, np.concatenate([x, x]))
    return y[len(x):]

hp = butter(2, 40, 'high', fs=SR, output='sos')
lp = butter(2, 11000, 'low', fs=SR, output='sos')
out_l = circular_filter(circular_filter(out_l, hp), lp)
out_r = circular_filter(circular_filter(out_r, hp), lp)

mix = np.stack([out_l, out_r], axis=1)
mix = mix / np.max(np.abs(mix)) * 1.05
mix = np.tanh(mix) / np.tanh(1.05)
mix = mix * (10 ** (-3.0 / 20))

out_path = sys.argv[1]
wavfile.write(out_path, SR, (mix * 32767).astype(np.int16))
rms = 20 * np.log10(np.sqrt(np.mean(mix ** 2)))
seam = np.abs(mix[0] - mix[-1]).max()
print(f"wrote {out_path}: {len(mix)} samples ({len(mix)/SR:.3f}s), RMS {rms:.1f} dBFS, seam jump {seam:.4f}")

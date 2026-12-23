"""Every sound and both music loops, made from scratch with numpy. Original work, no samples."""
import os, sys, wave, numpy as np
O = os.path.dirname(os.path.abspath(__file__)) + '/../../game/Assets/Art/Audio/'; os.makedirs(O, exist_ok=True); SR = 44100; R = np.random.default_rng(3)
def T(d): return np.arange(int(d * SR)) / SR
def env(t, a, d, p=1): return np.clip(t / max(a, 1e-4), 0, 1) * np.exp(-np.maximum(t - a, 0) / d) ** p
def noise(n): return R.standard_normal(n)
def band(x, lo, hi):
    f = np.fft.rfftfreq(len(x), 1 / SR); X = np.fft.rfft(x); g = 1 / (1 + (lo / np.maximum(f, 1)) ** 4) / (1 + (f / hi) ** 4); return np.fft.irfft(X * g, len(x))
def sweep(t, f0, f1, k=3): f = f1 + (f0 - f1) * np.exp(-t * k); return np.sin(2 * np.pi * np.cumsum(f) / SR)
def verb(x, d=.9, mix=.2, pre=.012):
    n = int(d * SR); ir = noise(n) * np.exp(-np.arange(n) / SR / (d / 5)); ir = band(ir, 250, 5200); ir /= np.sqrt((ir ** 2).sum()); y = np.concatenate([x, np.zeros(n)]); w = np.fft.irfft(np.fft.rfft(y, 2 * len(y)) * np.fft.rfft(ir, 2 * len(y)))[:len(y)]; p = int(pre * SR); return y + mix * np.concatenate([np.zeros(p), w[:-p]])
def out(name, x, peak=.85):
    x = np.asarray(x, float); st = x.ndim == 2; x = x / (np.abs(x).max() + 1e-9) * peak; k = 220
    if name not in ('wind', 'rumble', 'MusicMenu', 'MusicRun'): e = np.ones(len(x)); e[-k:] = np.linspace(1, 0, k); x = x * (e[:, None] if st else e)
    with wave.open(O + name + '.wav', 'wb') as w: w.setnchannels(2 if st else 1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype('<i2').tobytes())
def bell(f, d, parts=((1, 1), (2.76, .5), (5.4, .25), (8.9, .12))): t = T(d); return sum(a * np.sin(2 * np.pi * f * r * t) * np.exp(-t * (3 + r * 1.6) / d) for r, a in parts) * np.clip(t / .002, 0, 1)
def add(b, x, at, g=1): i = int(at * SR); n = min(len(x), len(b) - i); b[i:i + n] += x[:n] * g
def seq(items, d, v=.25): b = np.zeros(int(d * SR)); [add(b, x, at, g) for x, at, g in items]; return verb(b, .8, v)
def sfx():
    t = T(.22); out('swish', band(noise(len(t)), 900, 5200) * np.sin(np.pi * t / .22) ** 2)
    t = T(.30); out('jump', band(noise(len(t)), 500, 3800) * env(t, .02, .07) + .5 * sweep(t, 260, 620, 9) * env(t, .01, .07)); t = T(.26); out('land', sweep(t, 150, 55, 22) * env(t, .003, .05) + .6 * band(noise(len(t)), 700, 6000) * env(t, .003, .035))
    t = T(.7); out('slide', band(noise(len(t)), 1100, 7500) * (.6 + .4 * band(noise(len(t)), 5, 40) * 8).clip(.2, 1.4) * np.clip(t / .05, 0, 1) * np.clip((.7 - t) / .25, 0, 1))
    t = T(.9); b = band(noise(len(t)), 350, 4800) * env(t, .008, .16) + .8 * band(noise(len(t)), 120, 700) * env(t, .01, .12); [add(b, sweep(T(.07), 500 + 900 * R.random(), 1500 + 900 * R.random(), 18) * env(T(.07), .004, .02), .12 + .5 * R.random(), .22) for _ in range(12)]; out('splash', b); t = T(.6); b = band(noise(len(t)), 150, 1100) * env(t, .03, .14); [add(b, sweep(T(.09), 260 + 300 * R.random(), 700 + 500 * R.random(), 14) * env(T(.09), .01, .03), .08 + .38 * R.random(), .4) for _ in range(9)]; out('dive', b)
    t = T(.45); out('rope', band(noise(len(t)), 300, 2600) * env(t, .01, .05) + .5 * np.sign(np.sin(2 * np.pi * (62 + 20 * t) * t)) * band(noise(len(t)), 400, 1500) * env(t, .06, .12) * 2)
    def knock(f, d=.12): t = T(d); return (np.sin(2 * np.pi * f * t) + .5 * np.sin(2 * np.pi * f * 2.3 * t)) * env(t, .001, d / 5) + .5 * band(noise(len(t)), 800, 6000) * env(t, .001, .012)
    out('wood', verb(sum_at([(knock(190, .2), 0, 1), (knock(260), .035, .7), (knock(330), .08, .5), (knock(220), .13, .45), (knock(410), .19, .3)], .5), .5, .15)); out('bump', verb(sum_at([(knock(130, .22), 0, 1), (knock(95, .2), .04, .7)], .35), .4, .12))
    b = np.zeros(int(.8 * SR)); [add(b, bell(1800 + 3800 * R.random(), .18 + .2 * R.random()), .35 * R.random() ** 2, .3) for _ in range(26)]; t = T(.8); b += band(noise(len(t)), 2200, 11000) * env(t, .002, .05) * .9; out('ice', verb(b, .6, .2))
    out('shield', seq([(bell(523, .8), 0, .7), (bell(784, .8), .05, .6), (bell(1568, .9), .1, .4)], .9)); out('near', seq([(bell(1318, .25), 0, .6), (bell(1975, .3), .05, .5)], .35, .15)); out('twin', seq([(bell(988, .3), 0, .6), (bell(1480, .35), .06, .6)], .4, .2)); out('coin', seq([(bell(1568, .22), 0, .55), (bell(2349, .34), .045, .7)], .36, .10)); out('gem', seq([(bell(f, .6), i * .055, .5) for i, f in enumerate((1047, 1319, 1568, 2093, 2637))], .9))
    t = T(.7); out('power', verb(sweep(t, 330, 990, 5) * env(t, .02, .2) * .5 + np.concatenate([bell(660, .35), np.zeros(len(t) - int(.35 * SR))]) + .6 * sum_at([(bell(990, .5), .12, 1)], .7), .8, .25)); t = T(1.1); out('dash', band(noise(len(t)), 300, 5200) * np.clip(t / .12, 0, 1) * np.exp(-t * 2.4) + .8 * sweep(t, 70, 260, 2.4) * env(t, .06, .4)); t = T(1.4); h = sum(np.sin(2 * np.pi * f * t + 2 * np.sin(2 * np.pi * 5 * t) * .15) / k for k, f in ((1, 220), (2, 440), (3, 660), (4, 880), (5, 1100))); out('alarm', verb(np.tanh(h * 1.4) * np.clip(t / .15, 0, 1) * np.clip((1.4 - t) / .5, 0, 1), 1.4, .3))
    out('warn', seq([(bell(880, .12), 0, .8), (bell(880, .16), .13, .8)], .3, .1)); t = T(1.1); out('roll', band(noise(len(t)), 45, 420) * (.5 + .5 * np.sin(2 * np.pi * 9 * t)) * np.sin(np.pi * t / 1.1)); t = T(1.0); out('crash', verb(sweep(t, 170, 38, 12) * env(t, .002, .14) * 1.4 + band(noise(len(t)), 250, 6500) * env(t, .002, .10) + .5 * band(noise(len(t)), 90, 700) * env(t, .01, .22), .9, .22)); t = T(1.3); out('fall', sweep(t, 820, 120, 1.6) * env(t, .05, .6) * .5 + band(noise(len(t)), 400, 2600) * np.sin(np.pi * t / 1.3) * .5)
    def horn(f, d): t = T(d); return np.tanh(sum(np.sin(2 * np.pi * f * k * t * (1 + .0015 * np.sin(2 * np.pi * 5.3 * t))) / k ** 1.15 for k in range(1, 9)) * 1.1) * np.clip(t / .035, 0, 1) * np.clip((d - t) / (d * .45), 0, 1)
    out('go', verb(sum_at([(horn(293.7, .16), 0, .7), (horn(440, .16), .15, .7), (horn(587.3, .5), .30, .9), (horn(440, .5), .30, .4)], .85), 1.1, .3)); out('mile', seq([(bell(784, .4), 0, .5), (bell(1047, .4), .09, .5), (bell(1568, .7), .18, .6)], .9)); out('win', verb(sum_at([(horn(293.7, .2), 0, .6), (horn(370, .2), .17, .6), (horn(440, .2), .34, .6), (horn(587.3, 1.1), .51, .9), (horn(440, 1.1), .51, .5), (horn(370, 1.1), .51, .5)], 1.7), 1.6, .35)); out('revive', seq([(bell(f, .7), i * .07, .5) for i, f in enumerate((440, 554, 659, 880, 1109, 1319))], 1.1, .35)); out('level', verb(sum_at([(horn(440, .14), 0, .6), (horn(554, .14), .12, .6), (horn(659, .14), .24, .6), (horn(880, .9), .36, .8)] + [(bell(1760 * r, .8), .36 + i * .05, .25) for i, r in enumerate((1, 1.26, 1.5, 2))], 1.4), 1.3, .3)); out('chest', verb(sum_at([(knock(140, .25), 0, 1), (knock(210), .10, .5)] + [(bell(1047 * 2 ** (n / 12), .7), .22 + i * .05, .4) for i, n in enumerate((0, 4, 7, 12, 16, 19))], 1.3), 1.2, .3)); out('click', sum_at([(knock(620, .05), 0, 1), (bell(1400, .05), .004, .25)], .07), .6); out('tab', sum_at([(knock(480, .05), 0, 1)], .06), .5); out('buy', seq([(bell(1319, .3), 0, .6), (bell(1760, .3), .07, .6), (bell(2637, .5), .14, .6)], .6, .2)); out('no', sum_at([(knock(180, .12), 0, 1), (knock(150, .14), .1, 1)], .26), .6)
    for name, lo, hi, d in (('wind', 180, 1500, 8), ('rumble', 28, 210, 6)):
        n = int(d * SR); x = band(noise(n), lo, hi); m = 1 + .45 * np.sin(2 * np.pi * np.arange(n) / n * 3) + .25 * np.sin(2 * np.pi * np.arange(n) / n * 7 + 1); out(name, x * m, .7)
def sum_at(items, d): b = np.zeros(int(d * SR)); [add(b, x, at, g) for x, at, g in items]; return b
# ------------------------------------------------------------------ music
def pluck(f, d, br=.5):
    n = int(d * SR); p = SR / f; N = int(p); b = band(noise(max(N, 64)), 60, 2200 + 6500 * br)[:N]; y = np.zeros(n + N + 2); y[:N] = b / (np.abs(b).max() + 1e-9); k = .9965 if f < 300 else .992
    for i in range(N, n, N): e = min(N, n - i); a = y[i - N:i - N + e]; c = y[i - N - 1 if i > N else i - N:][:e]; y[i:i + e] = k * .5 * (a + c)
    t = np.arange(n) / SR; return y[:n] * np.clip((d - t) / .05, 0, 1)
def marim(f, d=.5): t = T(d); return (np.sin(2 * np.pi * f * t) * np.exp(-t * 9) + .35 * np.sin(2 * np.pi * f * 3.93 * t) * np.exp(-t * 26) + .10 * np.sin(2 * np.pi * f * 9.2 * t) * np.exp(-t * 60)) * np.clip(t / .002, 0, 1)
def pad(fs, d, bright=1): t = T(d + .8); x = sum(np.sin(2 * np.pi * f * k * (1 + det) * t + R.random() * 6) / k ** (2.1 - .5 * bright) for f in fs for k in (1, 2, 3, 4) for det in (-.0022, .0019)); return x * np.clip(t / .5, 0, 1) * np.clip((d + .8 - t) / .8, 0, 1) / len(fs) * .25
def taiko(f=62, d=.6, g=1): t = T(d); return g * (sweep(t, f * 2.6, f, 24) * np.exp(-t * 7) + .35 * band(noise(len(t)), 120, 1700) * np.exp(-t * 34))
def shaker(d=.07, hi=9000): t = T(d); return band(noise(len(t)), 3800, hi) * env(t, .008, .018)
def clap(): t = T(.22); return band(noise(len(t)), 900, 5200) * (env(t, .001, .03) + .5 * np.exp(-np.abs(t - .014) * 300))
def flute(f, d): t = T(d); v = 1 + .004 * np.sin(2 * np.pi * 5.1 * t) * np.clip(t / .25, 0, 1); ph = 2 * np.pi * np.cumsum(f * v) / SR; return (np.sin(ph) + .28 * np.sin(2 * ph) + .10 * np.sin(3 * ph) + .05 * band(noise(len(t)), f, f * 4)) * np.clip(t / .05, 0, 1) * np.clip((d - t) / .09, 0, 1)
def loop(b, n): x = b[:n].copy(); x[:len(b) - n] += b[n:]; return x
hz = lambda m: 440 * 2 ** ((m - 69) / 12)
def stereo(parts, n):       # parts: (mono, pan -1..1)
    L = np.zeros(n); Rr = np.zeros(n)
    for x, p in parts: L += x * np.cos((p + 1) * np.pi / 4); Rr += x * np.sin((p + 1) * np.pi / 4)
    return np.dstack([L, Rr])[0]
def space(x, d, mix): return verb(x, d, mix)[:len(x) + int(d * SR)]
def music(run):
    bpm = 126 if run else 84; q = 60 / bpm; bars = 16; n = int(bars * 4 * q * SR); N = n + 3 * SR; B = lambda: np.zeros(N); ch = [(50, 53, 57), (46, 53, 58), (48, 52, 55), (45, 52, 57), (50, 53, 57), (46, 50, 53), (43, 50, 58), (45, 49, 52)] if run else [(50, 57, 62, 65), (46, 53, 62, 65), (53, 60, 65, 69), (48, 55, 64, 67)]; ch = (ch * 4)[:bars]
    arp, bass, pd, dr, hat, mel, plk = (B() for _ in range(7)); bar = 4 * q
    for b, c in enumerate(ch):
        at = b * bar; add(pd, pad([hz(m + 12) for m in c], bar, 1 if run else .6), at, 1.0 if run else 1.3)
        if run:
            for i in range(8): add(bass, pluck(hz(c[0] - 12 + (12 if i % 4 == 3 else 0)), .30, .25), at + i * q / 2, 1.0 if i % 2 == 0 else .7)
            pat = [0, 2, 1, 2, 0, 2, 1, 2, 0, 1, 2, 1, 0, 2, 1, 2]
            for i in range(16): add(arp, marim(hz(c[pat[i]] + 24 + (12 if i % 8 == 6 else 0)), .4), at + i * q / 4, (.8 if i % 4 == 0 else .48) * (1 if b >= 4 or i % 2 == 0 else .0))
            for i, g in ((0, 1), (1.5, .6), (2, .9), (3, .55), (3.5, .7)): add(dr, taiko(58, .6, g), at + i * q)
            if b >= 4: [add(dr, clap(), at + i * q, .55) for i in (1, 3)]
            if b % 4 == 3: [add(dr, taiko(80 + 14 * i, .4, .45 + .06 * i), at + (3 + i / 4) * q) for i in range(4)]
            for i in range(16): add(hat, shaker(), at + i * q / 4, .5 if i % 4 == 2 else .26)
        else:
            for i in range(8): add(plk, pluck(hz([c[0], c[2], c[3], c[2], c[1] + 12, c[2], c[3], c[2]][i]), 1.6, .35), at + i * q / 2, .8 if i == 0 else .5)
            add(bass, flute(hz(c[0] - 12), bar * .95), at, .5); [add(hat, shaker(.09, 7000), at + i * q, .16) for i in (1, 3)]
    if run: tune = [(4, 0, 1.5, 74), (4, 1.5, .5, 72), (4, 2, 2, 69), (5, 0, 1, 70), (5, 1, 1, 69), (5, 2, 2, 65), (6, 0, 1.5, 67), (6, 1.5, .5, 69), (6, 2, 2, 72), (7, 0, 3, 69), (8, 0, 1.5, 74), (8, 1.5, .5, 77), (8, 2, 2, 76), (9, 0, 1, 74), (9, 1, 1, 72), (9, 2, 2, 70), (10, 0, 1.5, 72), (10, 1.5, .5, 74), (10, 2, 1, 76), (10, 3, 1, 72), (11, 0, 3, 73), (12, 0, 2, 77), (12, 2, 1, 76), (12, 3, 1, 74), (13, 0, 2, 74), (13, 2, 2, 70), (14, 0, 1, 70), (14, 1, 1, 72), (14, 2, 2, 74), (15, 0, 3.4, 73)]
    else: tune = [(4, 0, 2, 74), (4, 2, 1, 77), (4, 3, 1, 76), (5, 0, 3, 74), (6, 0, 2, 72), (6, 2, 2, 69), (7, 0, 3, 67), (8, 0, 1, 69), (8, 1, 1, 74), (8, 2, 2, 77), (9, 0, 3, 74), (10, 0, 2, 72), (10, 2, 1, 74), (10, 3, 1, 76), (11, 0, 3.4, 72), (12, 0, 2, 74), (12, 2, 2, 69), (13, 0, 3, 70), (14, 0, 2, 69), (14, 2, 2, 72), (15, 0, 3.4, 67)]
    for b, bt, d, m in tune: add(mel, flute(hz(m), d * q * .97), b * bar + bt * q, .55)
    w = lambda x, d, mx, g: loop(space(x, d, mx), n) * g if len(space(x[:10], d, 0)) else x
    def fit(x, d, mx): y = verb(x[:N], d, mx); y = y[:2 * n]; r = y[:n].copy(); r[:len(y) - n] += y[n:]; return r
    parts = [(fit(arp, .9, .22), .35), (fit(bass, .4, .06), 0), (fit(pd, 1.4, .3), -.15), (fit(dr, .8, .16), 0), (fit(hat, .3, .05), .25), (fit(mel, 1.5, .34), -.2), (fit(plk, 1.6, .3), .15)]; gains = (.42, .62, .50, .95, .16, .50, .0) if run else (.0, .30, .60, .0, .08, .42, .62); x = stereo([(p * g, a) for (p, a), g in zip(parts, gains)], n); out('MusicRun' if run else 'MusicMenu', np.tanh(x / np.abs(x).max() * 1.5), .8)
if __name__ == '__main__':
    k = sys.argv[1] if len(sys.argv) > 1 else 'all'
    if k in ('sfx', 'all'): sfx()
    if k in ('menu', 'all'): music(False)
    if k in ('run', 'all'): music(True)
    print(k, 'done')

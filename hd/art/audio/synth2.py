"""Sounds of the 3 km course: glider, ramp, ring, golden fish, lap. Same tools as synth.py, original work, no samples."""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from synth import *
t = T(1.3); out('glide', band(noise(len(t)), 260, 3400) * np.clip(t / .35, 0, 1) * np.exp(-t * 1.7) + .35 * sweep(t, 210, 520, 2.2) * env(t, .18, .35))
t = T(.55); boing = np.sin(2 * np.pi * np.cumsum(190 + 330 * t / .55 + 26 * np.sin(2 * np.pi * 15 * t)) / SR) * env(t, .006, .17); out('spring', verb(boing + .35 * band(noise(len(t)), 600, 5200) * env(t, .02, .10), .5, .14))
out('ring', seq([(bell(1175, .35), 0, .5), (bell(1760, .4), .05, .55), (bell(2349, .55), .10, .45)], .6, .22))
out('gold', seq([(bell(f, .8), i * .075, .55) for i, f in enumerate((784, 988, 1175, 1568, 1976))] + [(bell(2349, 1.0), .42, .5), (bell(3136, .9), .47, .28)], 1.5, .3))
def brass(f, d): t = T(d); return np.tanh(sum(np.sin(2 * np.pi * f * k * t * (1 + .0015 * np.sin(2 * np.pi * 5.3 * t))) / k ** 1.15 for k in range(1, 9)) * 1.1) * np.clip(t / .03, 0, 1) * np.clip((d - t) / (d * .45), 0, 1)
out('lap', verb(sum_at([(brass(392, .16), 0, .6), (brass(523.3, .16), .13, .6), (brass(659.3, .16), .26, .7), (brass(784, .75), .39, .9), (brass(523.3, .75), .39, .4), (bell(1568, .9), .42, .5), (bell(2093, .9), .50, .4)], 1.35), 1.1, .3))
print('sounds ok')

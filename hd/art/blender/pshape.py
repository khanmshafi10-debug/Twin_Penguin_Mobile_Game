"""Shape and feather pattern of the penguin, shared by the texture painter and the Blender modeller."""
import numpy as np
# z, centre y, half width, front depth, back depth
SEC = np.array([[.055, .015, .050, .050, .050], [.075, .015, .135, .125, .125], [.12, .010, .195, .185, .175], [.21, .000, .240, .232, .205], [.33, -.005, .256, .258, .215], [.46, -.005, .250, .250, .212], [.57, .000, .228, .215, .198], [.66, .002, .196, .172, .176], [.735, -.004, .164, .143, .155], [.80, -.016, .150, .140, .148],
                [.865, -.028, .158, .152, .158], [.93, -.036, .166, .162, .166], [.995, -.038, .160, .154, .164], [1.05, -.034, .136, .128, .142], [1.09, -.028, .098, .090, .104], [1.113, -.022, .054, .050, .058], [1.120, -.020, .004, .004, .004]])
def _cr(x, X, Y):
    m = np.gradient(Y, X, axis=0); i = np.clip(np.searchsorted(X, x) - 1, 0, len(X) - 2); h = (X[i + 1] - X[i])[..., None]; t = ((x - X[i])[..., None]) / h
    return (2 * t ** 3 - 3 * t * t + 1) * Y[i] + (t ** 3 - 2 * t * t + t) * h * m[i] + (-2 * t ** 3 + 3 * t * t) * Y[i + 1] + (t ** 3 - t * t) * h * m[i + 1]
_k = np.r_[0, np.cumsum(np.hypot(np.diff(SEC[:, 0]), np.diff(SEC[:, 2]) * 1.0))]; LEN = _k[-1]
def sec(v): return _cr(np.clip(v, 0, 1) * LEN, _k, SEC)
EYE_A, EYE_Z = np.radians(41), .978
def body(a, v):
    """a: angle round the body, 0 = front (-Y); v: 0 at the bottom, 1 at the crown."""
    a, v = np.broadcast_arrays(np.asarray(a, float), np.asarray(v, float)); q = sec(v); z, cy, rx, rf, rb = (q[..., i] for i in range(5)); c, s = np.cos(a), np.sin(a); f = .5 + .5 * np.tanh(c * 3); ry = rf * f + rb * (1 - f)
    g = lambda da, dz, wa, wz: np.exp(-((np.abs(a) - da) / wa) ** 2 - ((z - dz) / wz) ** 2)
    d = .013 * g(np.radians(48), .905, .38, .045) - .010 * g(EYE_A, EYE_Z, .17, .026) + .007 * g(np.radians(36), 1.022, .30, .016) + .022 * g(0, .935, .20, .030) + .006 * g(0, .50, .5, .16) - .007 * g(np.pi, .45, .35, .25)
    k = 1 + d / .16; return np.stack([rx * s * k, cy - ry * c * k, z], -1)
def noise(x, y, seed=0):
    xi, yi = np.floor(x).astype(np.int64), np.floor(y).astype(np.int64); xf, yf = x - xi, y - yi; h = lambda i, j: hsh(i, j, seed); u, w = xf * xf * (3 - 2 * xf), yf * yf * (3 - 2 * yf)
    return (h(xi, yi) * (1 - u) + h(xi + 1, yi) * u) * (1 - w) + (h(xi, yi + 1) * (1 - u) + h(xi + 1, yi + 1) * u) * w
def hsh(i, j, s=0):
    n = (i * 374761393 + j * 668265263 + s * 1442695041) & 0xffffffff; n = ((n ^ (n >> 13)) * 1274126177) & 0xffffffff; return ((n ^ (n >> 16)) & 0xffffff) / 0xffffff

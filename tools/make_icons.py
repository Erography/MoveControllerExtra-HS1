"""Draws the Move Controller Extra button icons (Resources/Icons/*.png).

White shapes on a transparent background; the plugin tints them with the window's text colour (greyed when a
button can't be used). Each icon is drawn 8x larger and scaled down, for smooth edges.

    python make_icons.py            (needs Pillow: pip install pillow)
"""
import math
import os
import sys

from PIL import Image, ImageDraw

SS = 8  # supersampling
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Resources', 'Icons')


class Pen:
    """Draws in 'units' (half of the final pixels: an icon w x h units is 2w x 2h pixels)."""

    def __init__(self, w, h):
        self.w, self.h = w, h
        self.k = 2 * SS
        self.img = Image.new('L', (w * self.k, h * self.k), 0)
        self.d = ImageDraw.Draw(self.img)

    def p(self, x, y):
        return (x * self.k, y * self.k)

    def dot(self, x, y, r, fill=255):
        cx, cy = self.p(x, y)
        rr = r * self.k
        self.d.ellipse((cx - rr, cy - rr, cx + rr, cy + rr), fill=fill)

    def line(self, pts, w, fill=255, caps=True):
        q = [self.p(*pt) for pt in pts]
        self.d.line(q, fill=fill, width=max(1, int(round(w * self.k))), joint='curve')
        if caps:
            for pt in (pts[0], pts[-1]):
                self.dot(pt[0], pt[1], w / 2, fill)

    def poly(self, pts, fill=255):
        self.d.polygon([self.p(*pt) for pt in pts], fill=fill)

    def circle(self, x, y, r, w, fill=255):
        cx, cy = self.p(x, y)
        rr = r * self.k
        self.d.ellipse((cx - rr, cy - rr, cx + rr, cy + rr), outline=fill, width=max(1, int(round(w * self.k))))

    def arc_pts(self, x, y, r, a0, a1, n=48):
        """Points on a circle; angles in degrees, 0 = right, counter-clockwise (screen y down)."""
        return [(x + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), y - r * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]

    def arc(self, x, y, r, a0, a1, w, fill=255):
        self.line(self.arc_pts(x, y, r, a0, a1), w, fill)

    def dashed(self, pts, w, dash, gap, fill=255):
        """Dashes along a polyline."""
        seg = []
        for i in range(len(pts) - 1):
            seg.append((pts[i], pts[i + 1], math.dist(pts[i], pts[i + 1])))
        total = sum(s[2] for s in seg)
        t = 0.0
        while t < total:
            self.line([self.at(seg, t), self.at(seg, min(total, t + dash))], w, fill)
            t += dash + gap

    @staticmethod
    def at(seg, t):
        for a, b, ln in seg:
            if t <= ln or (a, b, ln) == seg[-1]:
                f = 0 if ln == 0 else min(1.0, t / ln)
                return (a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f)
            t -= ln

    def head(self, tip, direction, size, width=None, fill=255):
        """Filled arrow head; direction in degrees (0 = right, counter-clockwise)."""
        width = size * 0.9 if width is None else width
        a = math.radians(direction)
        dx, dy = math.cos(a), -math.sin(a)
        bx, by = tip[0] - dx * size, tip[1] - dy * size
        nx, ny = -dy, dx
        self.poly([tip, (bx + nx * width / 2, by + ny * width / 2), (bx - nx * width / 2, by - ny * width / 2)], fill)

    def arrow(self, a, b, w, hs, hw=None, fill=255):
        ang = math.degrees(math.atan2(-(b[1] - a[1]), b[0] - a[0]))
        ln = math.dist(a, b)
        f = (ln - hs * 0.6) / ln
        self.line([a, (a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f)], w, fill)
        self.head(b, ang, hs, hw, fill)

    def rrect(self, x0, y0, x1, y1, r, w=None, fill=255):
        box = (*self.p(x0, y0), *self.p(x1, y1))
        if w is None:
            self.d.rounded_rectangle(box, radius=r * self.k, fill=fill)
        else:
            self.d.rounded_rectangle(box, radius=r * self.k, outline=fill, width=max(1, int(round(w * self.k))))

    def save(self, name):
        small = self.img.resize((self.w * 2, self.h * 2), Image.LANCZOS)
        rgba = Image.new('RGBA', small.size, (255, 255, 255, 0))
        rgba.putalpha(small)
        os.makedirs(OUT, exist_ok=True)
        rgba.save(os.path.join(OUT, name + '.png'))
        return rgba


W = 1.6  # usual line width (units)


def speed():
    p = Pen(24, 24)
    cx, cy, r = 12.5, 14.5, 8.5
    p.arc(cx, cy, r, 95, -40, W)                         # gauge, top to lower right
    for a in (184, 160, 136, 112):                        # speed dashes on the left end
        p.arc(cx, cy, r, a, a - 7, W)
    p.line([(cx, cy), (cx + 6 * math.cos(math.radians(50)), cy - 6 * math.sin(math.radians(50)))], W)
    p.dot(cx, cy, 2.0)
    return p.save('speed')


def size():
    p = Pen(24, 24)
    p.circle(14, 10, 7.5, W)
    p.circle(5.5, 18.5, 2.6, W)
    p.arrow((7.6, 16.4), (15.5, 8.5), W, 4.2)
    return p.save('size')


def reset():
    p = Pen(24, 24)
    p.line([(7, 3), (17, 13)], 2.2)
    p.line([(17, 3), (7, 13)], 2.2)
    p.line([(2.5, 19.5), (21.5, 19.5)], 1.6)
    p.line([(12, 16.5), (12, 22.5)], 2.4)
    return p.save('reset')


def armature(p, mirror, dashed):
    pts = [(9.5, 6), (6, 15.5), (9.5, 25)]
    if mirror:
        pts = [(32 - x, y) for x, y in pts]
    for a, b in zip(pts, pts[1:]):
        # leave the joints open
        f = 2.9 / math.dist(a, b)
        s = (a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f)
        e = (b[0] - (b[0] - a[0]) * f, b[1] - (b[1] - a[1]) * f)
        if dashed:
            p.dashed([s, e], 1.4, 1.6, 1.6)
        else:
            p.line([s, e], W)
    for x, y in pts:
        if dashed:
            for k in range(6):
                p.arc(x, y, 2.3, k * 60 + 10, k * 60 + 40, 1.2)
        else:
            p.circle(x, y, 2.3, 1.4)


def selectopp():
    p = Pen(32, 32)
    armature(p, False, False)
    armature(p, True, True)
    p.arrow((20.5, 15.5), (12, 15.5), W, 4.5)
    return p.save('selectopp')


def addopp():
    p = Pen(32, 32)
    armature(p, False, False)
    armature(p, True, False)
    p.line([(16, 11.5), (16, 19.5)], 2.0)
    p.line([(12, 15.5), (20, 15.5)], 2.0)
    return p.save('addopp')


def movie(p, filled):
    w = None if filled else W
    p.rrect(4, 14, 21, 26, 2, w)
    p.poly([(21.5, 18), (28, 14.5), (28, 25.5), (21.5, 22)]) if filled else p.line([(21.5, 18), (28, 14.5), (28, 25.5), (21.5, 22)], W)
    for x in (8.5, 16.5):
        if filled:
            p.dot(x, 9, 4.2)
        else:
            p.circle(x, 9, 3.6, W)


def copycam():
    p = Pen(32, 32)
    movie(p, False)
    return p.save('copycam')


def pastecam():
    p = Pen(32, 32)
    movie(p, True)
    return p.save('pastecam')


def counter():
    p = Pen(32, 32)
    # two thick arrows side by side, pointing opposite ways along the diagonal
    off = 3.4
    a0, a1 = (7.5, 23.5), (23.5, 7.5)
    n = (off / math.sqrt(2), off / math.sqrt(2))
    p.arrow((a0[0] - n[0], a0[1] - n[1]), (a1[0] - n[0], a1[1] - n[1]), 3.4, 8, 9)
    p.arrow((a1[0] + n[0], a1[1] + n[1]), (a0[0] + n[0], a0[1] + n[1]), 3.4, 8, 9)
    return p.save('counter')


def tilt():
    p = Pen(40, 26)
    cx, cy = 20, 14
    p.rrect(12.5, 9, 27.5, 20.5, 2.2, W)
    p.rrect(16.5, 6.2, 22.5, 9.6, 1.0)
    p.circle(cx, 14.8, 3.3, W)
    # both arcs turn the same way (counter-clockwise): the camera rolls
    r = 11.5
    p.arc(cx, cy, r, 140, 212, W)
    p.head(p.arc_pts(cx, cy, r, 212, 230, 2)[-1], 230 + 90, 4.4)
    p.arc(cx, cy, r, -40, 32, W)
    p.head(p.arc_pts(cx, cy, r, 32, 50, 2)[-1], 50 + 90, 4.4)
    return p.save('tilt')


def fov():
    p = Pen(40, 26)
    apex = (20, 23.5)
    p.line([(14.5, 3), apex, (25.5, 3)], W)
    p.dashed([apex, (3, 5)], 1.4, 2.2, 1.8)
    p.dashed([apex, (37, 5)], 1.4, 2.2, 1.8)
    return p.save('fov')


def anim():
    """Anim box: a clapperboard with a hatched top bar and a play triangle (2.0-b18, from the user's sketch)."""
    p = Pen(40, 26)
    x0, x1, y0, y1, yb = 9.5, 30.5, 1.6, 24.4, 7.4
    # hatched top bar: filled, then thin slanted gaps cut into its inside
    p.rrect(x0, y0, x1, yb, 1.4)
    gi0, gi1 = y0 + 1.15, yb - 0.75          # gap ends stay inside the bar's rim
    xl, xr = x0 + 1.1, x1 - 1.1
    slope = 0.9                              # x shift per unit of height
    h = gi1 - gi0
    x = xl - h * slope
    while x < xr:
        a = (x, gi1)
        b = (x + h * slope, gi0)
        # clip to the bar's inside horizontally
        if a[0] < xl:
            t = (xl - a[0]) / (b[0] - a[0]); a = (xl, a[1] + (b[1] - a[1]) * t)
        if b[0] > xr:
            t = (xr - a[0]) / (b[0] - a[0]); b = (xr, a[1] + (b[1] - a[1]) * t)
        if b[0] > a[0]:
            p.line([a, b], 1.25, fill=0, caps=False)
        x += 3.6
    # frame
    p.rrect(x0, y0, x1, y1, 1.6, W)
    p.line([(x0, yb), (x1, yb)], W, caps=False)
    # play triangle in the middle of the board
    cy = (yb + y1) / 2 + 0.2
    p.poly([(16.8, cy - 4.9), (16.8, cy + 4.9), (25.0, cy)])
    return p.save('anim')


def foot(p, x, y, ang, s=1.0):
    a = math.radians(ang)

    def t(u, v):
        return (x + (u * math.cos(a) - v * math.sin(a)) * s, y + (u * math.sin(a) + v * math.cos(a)) * s)

    sole = [t(2.6 * math.cos(k / 24 * 2 * math.pi), -2.4 + 3.8 * math.sin(k / 24 * 2 * math.pi)) for k in range(25)]
    p.poly(sole)
    heel = [t(2.1 * math.cos(k / 24 * 2 * math.pi), 4.4 + 1.8 * math.sin(k / 24 * 2 * math.pi)) for k in range(25)]
    p.poly(heel)


def lookwalk():
    p = Pen(44, 44)
    # eye, top left, a little lopsided
    top = [(4, 14)] + [(4 + 22 * t, 14 - 8.5 * math.sin(math.pi * t) * (1 - 0.18 * t)) for t in [i / 30 for i in range(1, 30)]] + [(26, 14.5)]
    bot = [(26, 14.5)] + [(26 - 22 * t, 14.5 + 6.5 * math.sin(math.pi * t) * (0.82 + 0.18 * t)) for t in [i / 30 for i in range(1, 30)]] + [(4, 14)]
    p.line(top + bot[1:], 1.8)
    p.dot(15, 13.6, 3.8)
    # the slash between them
    p.line([(8, 39), (39, 8)], 1.4)
    # footsteps, bottom right
    foot(p, 28, 33, 20, 1.05)
    foot(p, 36.5, 27.5, 20, 1.05)
    return p.save('lookwalk')


def wrench():
    p = Pen(24, 24)
    hx, hy, hr = 16.2, 7.8, 6.2
    p.line([(4.5, 19.5), (hx - 2, hy + 2)], 5.0)
    p.dot(hx, hy, hr)
    # open jaw towards the upper right
    a = math.radians(45)
    d = (math.cos(a), -math.sin(a))
    n = (-d[1], d[0])
    w2 = 2.0
    c0 = (hx - d[0] * 0.5, hy - d[1] * 0.5)
    c1 = (hx + d[0] * 9, hy + d[1] * 9)
    p.poly([(c0[0] + n[0] * w2, c0[1] + n[1] * w2), (c1[0] + n[0] * w2, c1[1] + n[1] * w2), (c1[0] - n[0] * w2, c1[1] - n[1] * w2), (c0[0] - n[0] * w2, c0[1] - n[1] * w2)], 0)
    p.dot(c0[0], c0[1], w2, 0)
    return p.save('wrench')


def scalearrows():
    p = Pen(44, 30)
    cx, cy = 22, 15
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.arrow((cx + sx * 9, cy + sy * 5.5), (cx + sx * 20.5, cy + sy * 13.5), 1.7, 5.2, 4.8)
    return p.save('scalearrows')


def gizmo_move():
    p = Pen(32, 32)
    p.rrect(12.5, 12.5, 19.5, 19.5, 1)
    for ang in (0, 90, 180, 270):
        a = math.radians(ang)
        d = (math.cos(a), -math.sin(a))
        p.arrow((16 + d[0] * 6, 16 + d[1] * 6), (16 + d[0] * 14, 16 + d[1] * 14), 1.8, 5, 5.5)
    return p.save('gizmo_move')


def gizmo_rotate():
    p = Pen(32, 32)
    p.rrect(12.5, 12.5, 19.5, 19.5, 1)
    p.arc(16, 16, 11, 120, -180, 2.0)
    end = p.arc_pts(16, 16, 11, -180, -195, 2)[-1]
    p.head(end, -195 - 90, 6, 6.5)
    return p.save('gizmo_rotate')


def gizmo_scale():
    p = Pen(32, 32)
    p.rrect(11.5, 11.5, 20.5, 20.5, 1, 1.8)
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.arrow((16 + sx * 7, 16 + sy * 7), (16 + sx * 14, 16 + sy * 14), 1.8, 5, 5.5)
    return p.save('gizmo_scale')


# 2.1: counter.png is the user's own drawing (counter() above is the old 64 x 64 one, no longer written)
ALL = [speed, size, reset, selectopp, addopp, copycam, pastecam, tilt, fov, anim, lookwalk, wrench, scalearrows,
       gizmo_move, gizmo_rotate, gizmo_scale]

if __name__ == '__main__':
    made = [f() for f in ALL]
    print('made %d icons in %s' % (len(made), os.path.normpath(OUT)))

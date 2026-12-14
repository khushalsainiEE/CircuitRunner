# Generates the 16x16 pixel art (Assets/Resources/Art) and Levels.cs for Circuit Runner.
# Run: python make_assets.py   (from the tools folder)
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent / "Assets"
ART = ROOT / "Resources" / "Art"
SCRIPTS = ROOT / "CircuitRunner" / "Scripts"
ART.mkdir(parents=True, exist_ok=True)
SCRIPTS.mkdir(parents=True, exist_ok=True)

T = (0, 0, 0, 0)
OUT = (18, 18, 28, 255)
SIL, SILD = (210, 214, 224, 255), (130, 136, 150, 255)


def c(r, g, b):
    return (r, g, b, 255)


def new():
    return Image.new("RGBA", (16, 16), T)


def rect(im, x0, y0, x1, y1, col):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            if 0 <= x < 16 and 0 <= y < 16:
                im.putpixel((x, y), col)


def outline(im):
    px = im.load()
    solid = {(x, y) for x in range(16) for y in range(16) if px[x, y][3] > 0}
    for x in range(16):
        for y in range(16):
            if (x, y) in solid:
                continue
            if any((x + dx, y + dy) in solid for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                px[x, y] = OUT
    return im


def save(im, name):
    im.save(ART / f"{name}.png")


# ---------- tiles ----------
BG, TRACE, PAD = c(20, 26, 46), c(28, 37, 62), c(38, 50, 80)
im = Image.new("RGBA", (16, 16), BG)
rect(im, 0, 8, 6, 8, TRACE); rect(im, 6, 8, 6, 15, TRACE); rect(im, 10, 0, 10, 4, TRACE); rect(im, 10, 4, 15, 4, TRACE)
rect(im, 5, 7, 7, 9, PAD); rect(im, 6, 8, 6, 8, BG)
save(im, "bg_2")

PCB, PCBD, PCBL = c(31, 107, 58), c(22, 80, 43), c(44, 130, 72)
SOLDER, COPPER, COPPERL, COPPERD = c(200, 200, 210), c(208, 138, 60), c(240, 180, 100), c(140, 90, 40)


def pcb():
    im = Image.new("RGBA", (16, 16), PCB)
    for x, y in ((2, 3), (12, 7), (6, 13), (14, 14), (1, 10)):
        im.putpixel((x, y), PCBD)
    for x, y in ((9, 12), (3, 6)):
        rect(im, x - 1, y - 1, x + 1, y + 1, SOLDER); im.putpixel((x, y), PCBD)
    rect(im, 0, 15, 15, 15, PCBD)
    return im


save(pcb(), "ground_2")
im = pcb()
rect(im, 0, 0, 15, 0, COPPERL); rect(im, 0, 1, 15, 2, COPPER); rect(im, 0, 3, 15, 3, COPPERD)
for x in (3, 11):
    im.putpixel((x, 1), COPPERL)
save(im, "ground_top_2")

# ---------- level themes: _1 schematic (blueprint), _2 PCB (green board), _3 solder (hot metal) ----------

BLUE, GRID, GRIDL, INK = c(22, 50, 108), c(34, 68, 132), c(52, 92, 160), c(225, 238, 255)
im = Image.new("RGBA", (16, 16), BLUE)
rect(im, 0, 0, 15, 0, GRID); rect(im, 0, 8, 15, 8, GRID); rect(im, 0, 0, 0, 15, GRID); rect(im, 8, 0, 8, 15, GRID)
im.putpixel((0, 0), GRIDL); im.putpixel((8, 8), GRIDL)
save(im, "bg_1")
im = Image.new("RGBA", (16, 16), c(40, 78, 150))
rect(im, 0, 15, 15, 15, c(28, 58, 118)); rect(im, 0, 0, 0, 15, c(60, 100, 172))
for x in range(2, 14, 4):  # dashed drafting hatch
    im.putpixel((x, 6), c(90, 130, 200)); im.putpixel((x + 1, 11), c(90, 130, 200))
save(im, "ground_1")
im2 = im.copy()
rect(im2, 0, 0, 15, 1, INK); rect(im2, 0, 2, 15, 2, c(150, 180, 230))
for x in (4, 12):  # little resistor zig-zag symbol on the edge
    im2.putpixel((x, 3), INK); im2.putpixel((x + 1, 4), INK); im2.putpixel((x + 2, 3), INK)
save(im2, "ground_top_1")

CHAR, GLOW = c(26, 20, 24), c(58, 32, 26)
im = Image.new("RGBA", (16, 16), CHAR)
rect(im, 0, 5, 9, 5, GLOW); rect(im, 9, 5, 9, 15, GLOW); rect(im, 13, 0, 13, 9, GLOW)
rect(im, 8, 4, 10, 6, c(80, 42, 30)); im.putpixel((9, 5), CHAR)
save(im, "bg_3")
METAL, METALD = c(72, 70, 80), c(48, 46, 56)
im = Image.new("RGBA", (16, 16), METAL)
rect(im, 0, 15, 15, 15, METALD); rect(im, 15, 0, 15, 15, METALD)
for x, y in ((4, 8), (11, 12)):  # solder blobs
    rect(im, x - 1, y - 1, x + 1, y + 1, c(190, 192, 200)); im.putpixel((x - 1, y - 1), c(235, 236, 240))
im.putpixel((8, 5), METALD); im.putpixel((2, 12), METALD)
save(im, "ground_3")
im2 = im.copy()
rect(im2, 0, 0, 15, 0, c(255, 230, 140)); rect(im2, 0, 1, 15, 2, c(255, 150, 40)); rect(im2, 0, 3, 15, 3, c(170, 70, 20))
for x in (2, 9, 13):
    im2.putpixel((x, 1), c(255, 230, 140))
save(im2, "ground_top_3")

# ---------- ending board pieces ----------
im = Image.new("RGBA", (16, 16), PCB)
rect(im, 0, 6, 15, 9, COPPER); rect(im, 0, 6, 15, 6, COPPERL); rect(im, 0, 9, 15, 9, COPPERD)
save(im, "trace")
im = Image.new("RGBA", (16, 16), PCB)  # corner: connects right and down (rotated in-game for the other corners)
rect(im, 6, 6, 15, 9, COPPER); rect(im, 6, 6, 15, 6, COPPERL); rect(im, 10, 9, 15, 9, COPPERD)
rect(im, 6, 6, 9, 15, COPPER); rect(im, 6, 6, 6, 15, COPPERL); rect(im, 9, 10, 9, 15, COPPERD)
save(im, "trace_corner")
for name, body, glow in (("led_off", c(110, 30, 30), None), ("led_on", c(255, 70, 70), c(255, 200, 200))):
    im = new()
    rect(im, 6, 12, 6, 15, c(170, 170, 180)); rect(im, 9, 12, 9, 15, c(170, 170, 180))
    rect(im, 4, 4, 11, 11, body); rect(im, 5, 3, 10, 3, body); rect(im, 3, 11, 12, 11, body)
    if glow:
        rect(im, 6, 5, 7, 7, glow)
    save(outline(im), name)

# ---------- power-up + projectile ----------
im = new()  # Zap Coil (tesla coil)
rect(im, 4, 13, 11, 14, c(90, 95, 110)); rect(im, 6, 5, 9, 12, COPPER)
for y in range(5, 13, 2):
    rect(im, 6, y, 9, y, COPPERD)
rect(im, 4, 1, 11, 4, SIL); rect(im, 5, 0, 10, 0, SIL); rect(im, 5, 2, 7, 2, c(255, 255, 255))
im.putpixel((2, 2), c(120, 220, 255)); im.putpixel((13, 1), c(120, 220, 255)); im.putpixel((1, 4), c(120, 220, 255))
save(outline(im), "zap")
im = new()  # energy bolt
rect(im, 3, 6, 12, 9, c(120, 220, 255)); rect(im, 5, 7, 13, 8, c(240, 255, 255)); rect(im, 1, 7, 3, 8, c(60, 140, 255))
save(im, "bolt")

# moving platform: riveted steel block
STEEL, STEELL, STEELD = c(120, 128, 146), c(180, 188, 204), c(70, 76, 92)
im = Image.new("RGBA", (16, 16), STEEL)
rect(im, 0, 0, 15, 1, STEELL); rect(im, 0, 14, 15, 15, STEELD); rect(im, 15, 0, 15, 15, STEELD)
for x, y in ((2, 4), (13, 4), (2, 11), (13, 11)):
    im.putpixel((x, y), STEELD)
rect(im, 4, 7, 11, 8, c(240, 200, 60)); rect(im, 5, 7, 5, 8, STEELD); rect(im, 8, 7, 8, 8, STEELD)
save(im, "platform")

# ---------- hazards ----------
SIL, SILD = c(210, 214, 224), c(130, 136, 150)
im = new()
for bx in (0, 8):
    for h in range(7):
        y = 15 - h
        x0, x1 = bx + h // 2, bx + 7 - h // 2
        rect(im, x0, y, x1, y, SIL)
        rect(im, (x0 + x1) // 2 + 1, y, x1, y, SILD)
save(outline(im), "spike")

for name, rays in (("enemy_a", ((7, 1), (7, 14), (1, 7), (14, 7))), ("enemy_b", ((3, 3), (12, 3), (3, 12), (12, 12)))):
    im = new()
    for x in range(16):
        for y in range(16):
            d = ((x - 7.5) ** 2 + (y - 7.5) ** 2) ** 0.5
            if d < 2.2:
                im.putpixel((x, y), c(255, 255, 240))
            elif d < 4.2:
                im.putpixel((x, y), c(255, 220, 60))
            elif d < 5.0:
                im.putpixel((x, y), c(230, 140, 30))
    for rx, ry in rays:
        rect(im, rx, ry, rx + 1, ry + 1, c(255, 240, 120))
    im.putpixel((6, 6), c(30, 30, 40)); im.putpixel((9, 6), c(30, 30, 40))
    save(outline(im), name)

# ---------- pickups ----------
im = new()  # battery
rect(im, 6, 1, 9, 2, SOLDER)
rect(im, 4, 3, 11, 14, c(45, 45, 52)); rect(im, 4, 3, 11, 6, c(235, 185, 60)); rect(im, 10, 3, 11, 14, c(30, 30, 36))
rect(im, 7, 8, 8, 12, c(90, 230, 120)); rect(im, 6, 9, 9, 10, c(90, 230, 120)); rect(im, 6, 9, 9, 9, c(90, 230, 120))
rect(im, 7, 9, 8, 11, c(90, 230, 120)); rect(im, 6, 10, 9, 10, c(90, 230, 120))
save(outline(im), "battery")

im = new()  # resistor
rect(im, 0, 7, 15, 8, c(170, 170, 180))
rect(im, 3, 5, 12, 10, c(225, 200, 150)); rect(im, 2, 6, 13, 9, c(225, 200, 150)); rect(im, 3, 10, 12, 10, c(185, 160, 115))
for x, col in ((5, c(120, 70, 30)), (7, c(20, 20, 20)), (9, c(210, 40, 40)), (11, c(230, 190, 60))):
    rect(im, x, 5, x, 10, col)
save(outline(im), "resistor")

im = new()  # capacitor
rect(im, 6, 12, 6, 15, c(170, 170, 180)); rect(im, 9, 12, 9, 15, c(170, 170, 180))
rect(im, 4, 2, 11, 11, c(60, 110, 220)); rect(im, 4, 1, 11, 2, SOLDER); rect(im, 9, 3, 10, 11, c(180, 200, 245))
rect(im, 4, 11, 11, 11, c(40, 80, 170))
save(outline(im), "capacitor")

# ---------- door ----------
for name, inner, light in (("door_closed", c(55, 60, 75), c(240, 60, 60)), ("door_open", c(10, 12, 22), c(80, 240, 120))):
    im = new()
    rect(im, 2, 0, 13, 15, c(95, 100, 116)); rect(im, 2, 0, 13, 0, c(150, 156, 172))
    rect(im, 4, 3, 11, 15, inner)
    if name == "door_closed":
        for y in (6, 9, 12):
            rect(im, 4, y, 11, y, c(75, 80, 96))
    else:
        rect(im, 5, 4, 10, 15, c(40, 160, 90)); rect(im, 6, 5, 9, 15, c(150, 255, 190))
    rect(im, 7, 1, 8, 2, light)
    save(im, name)

# ---------- player robot ----------
# One bot per EE specialization: own colors, antenna and chest emblem. Code must match Characters.cs.
BOTS = {
    #       body               shade              visor              belt               tip              antenna   emblem
    "qe": (c(196, 176, 240), c(132, 108, 190), c(255, 120, 255), c(110, 70, 190), c(255, 120, 255), "double", "atom"),
    "pe": (c(245, 172, 84), c(188, 114, 40), c(255, 240, 120), c(80, 58, 36), c(255, 230, 60), "bolt", "bolt"),
    "sc": (c(172, 222, 214), c(102, 160, 158), c(80, 255, 220), c(56, 88, 98), c(80, 255, 220), "block", "chip"),
    "ps": (c(226, 92, 82), c(160, 56, 50), c(255, 220, 80), c(58, 58, 70), c(255, 220, 80), "tower", "tower"),
    "ce": (c(150, 212, 132), c(90, 150, 80), c(120, 255, 150), c(38, 70, 40), c(120, 255, 150), "single", "grid"),
    "ss": (c(132, 202, 242), c(80, 140, 192), c(235, 255, 255), c(40, 80, 140), c(255, 255, 255), "single", "wave"),
    "cm": (c(122, 150, 242), c(70, 96, 182), c(200, 230, 255), c(220, 220, 232), c(200, 230, 255), "dish", "arcs"),
}
WHITE = c(255, 255, 255)


def antenna(im, kind, shade, tip):
    if kind == "double":
        rect(im, 6, 1, 6, 2, shade); rect(im, 9, 1, 9, 2, shade); im.putpixel((6, 0), tip); im.putpixel((9, 0), tip)
    elif kind == "bolt":
        im.putpixel((8, 2), tip); im.putpixel((9, 1), tip); im.putpixel((8, 1), tip); im.putpixel((9, 0), tip)
    elif kind == "block":
        rect(im, 7, 1, 8, 2, shade); rect(im, 7, 1, 8, 1, tip)
    elif kind == "tower":
        rect(im, 8, 0, 8, 2, shade); rect(im, 7, 1, 9, 1, shade); im.putpixel((8, 0), tip)
    elif kind == "dish":
        rect(im, 8, 2, 8, 2, shade); rect(im, 7, 1, 9, 1, shade); im.putpixel((6, 0), tip); im.putpixel((10, 0), tip)
    else:
        rect(im, 8, 1, 8, 2, shade); im.putpixel((8, 0), tip)


def emblem(im, kind, col):
    pts = {
        "atom": ((7, 9), (8, 10), (6, 10), (9, 9)),
        "bolt": ((8, 9), (7, 10), (8, 10)),
        "chip": ((7, 9), (8, 9), (7, 10), (8, 10)),
        "tower": ((7, 9), (8, 9), (7, 10), (8, 10), (6, 10), (9, 10)),
        "grid": ((6, 9), (8, 9), (7, 10), (9, 10)),
        "wave": ((6, 10), (7, 9), (8, 10), (9, 9)),
        "arcs": ((7, 10), (6, 9), (8, 9), (9, 10)),
    }[kind]
    for p in pts:
        im.putpixel(p, col)


def robot(legs, body, shade, visor, belt, tip, ant, emb):
    im = new()
    antenna(im, ant, shade, tip)
    rect(im, 4, 3, 11, 8, body); rect(im, 11, 3, 11, 8, shade); rect(im, 4, 8, 11, 8, shade)
    rect(im, 5, 5, 10, 6, visor); im.putpixel((9, 5), WHITE)
    rect(im, 5, 9, 10, 12, body); rect(im, 10, 9, 10, 12, shade); rect(im, 5, 11, 10, 11, belt)
    emblem(im, emb, tip if emb != "wave" else visor)
    for x0, y1 in legs:
        rect(im, x0, 13, x0 + 1, y1, shade)
    return outline(im)


POSES = {"idle": ((5, 15), (9, 15)), "walk": ((4, 15), (10, 14)), "jump": ((5, 14), (9, 14))}
for code, (body, shade, visor, belt, tip, ant, emb) in BOTS.items():
    for pose, legs in POSES.items():
        save(robot(legs, body, shade, visor, belt, tip, ant, emb), f"player_{pose}_{code}")
        # Zap Coil powered: visor glows yellow
        save(robot(legs, body, shade, c(255, 225, 60), belt, c(120, 220, 255), ant, emb), f"player_{pose}_{code}_zap")

# ---------- ability icons, Lab AI portrait, jetpack flame ----------
im = new()  # Overclock: speed chevrons
for x0, col in ((2, c(255, 200, 60)), (7, c(255, 140, 40))):
    for i in range(5):
        rect(im, x0 + i, 3 + i, x0 + i + 1, 3 + i, col); rect(im, x0 + i, 12 - i, x0 + i + 1, 12 - i, col)
save(outline(im), "ab_overclock")
im = new()  # Double jump: two up chevrons
for y0 in (2, 8):
    for i in range(5):
        rect(im, 7 - i, y0 + i, 7 - i, y0 + i + 1, c(120, 255, 160)); rect(im, 8 + i, y0 + i, 8 + i, y0 + i + 1, c(120, 255, 160))
save(outline(im), "ab_doublejump")
im = new()  # Multi-bolt: three bolts
for y in (2, 7, 12):
    rect(im, 2, y, 12, y + 1, c(120, 220, 255)); rect(im, 9, y, 13, y + 1, c(240, 255, 255))
save(outline(im), "ab_multibolt")
im = new()  # Phase shift: ghost
rect(im, 4, 3, 11, 13, c(190, 200, 255)); rect(im, 5, 2, 10, 2, c(190, 200, 255))
for x in (4, 7, 10):
    im.putpixel((x, 13), T)
rect(im, 6, 6, 6, 7, c(40, 40, 70)); rect(im, 9, 6, 9, 7, c(40, 40, 70))
save(outline(im), "ab_phase")
im = new()  # Jetpack
rect(im, 4, 2, 7, 10, c(150, 156, 172)); rect(im, 8, 2, 11, 10, c(120, 126, 142)); rect(im, 4, 2, 11, 3, c(200, 60, 60))
rect(im, 5, 11, 6, 13, c(255, 170, 40)); rect(im, 9, 11, 10, 13, c(255, 170, 40)); rect(im, 5, 14, 6, 14, c(255, 240, 120)); rect(im, 9, 14, 10, 14, c(255, 240, 120))
save(outline(im), "ab_jetpack")
im = new()  # Jetpack flame (drawn under the bot)
rect(im, 6, 0, 9, 3, c(255, 240, 140)); rect(im, 6, 4, 9, 6, c(255, 160, 40)); rect(im, 7, 7, 8, 9, c(230, 80, 30))
save(im, "flame")
im = new()  # Lab AI: a monitor with a face
rect(im, 1, 2, 14, 11, c(90, 96, 112)); rect(im, 2, 3, 13, 10, c(20, 40, 30))
rect(im, 5, 5, 5, 6, c(90, 255, 140)); rect(im, 10, 5, 10, 6, c(90, 255, 140)); rect(im, 5, 8, 10, 8, c(90, 255, 140))
rect(im, 6, 12, 9, 13, c(70, 76, 92)); rect(im, 4, 14, 11, 14, c(70, 76, 92))
save(outline(im), "lab_ai")

# ---------- levels ----------
# Legend: # ground, P player, B battery, R resistor, C capacitor, ^ spikes, D exit door,
#         E enemy spark, Z Zap Coil power-up, M moving platform (3 wide, moves right 5), V lift (3 wide, moves up 4)


def grid(w, h):
    return [["."] * w for _ in range(h)]


def fill(g, r0, r1, c0, c1, ch="#"):
    for r in range(r0, r1 + 1):
        for col in range(c0, c1 + 1):
            g[r][col] = ch


def put(g, r, col, ch):
    g[r][col] = ch


l1 = grid(40, 10)
fill(l1, 8, 9, 0, 13); fill(l1, 8, 9, 17, 39)
fill(l1, 6, 6, 10, 12); put(l1, 5, 11, "R")
fill(l1, 6, 6, 27, 29); put(l1, 5, 28, "C")
put(l1, 7, 25, "E")
put(l1, 7, 22, "B"); put(l1, 7, 33, "^"); put(l1, 7, 34, "^"); put(l1, 7, 39, "D"); put(l1, 7, 1, "P")

l2 = grid(48, 12)
fill(l2, 10, 11, 0, 11); fill(l2, 10, 11, 20, 47)
put(l2, 8, 12, "M"); put(l2, 6, 16, "R"); put(l2, 9, 6, "Z")
fill(l2, 8, 8, 31, 33); fill(l2, 6, 6, 36, 38); put(l2, 5, 37, "C")
put(l2, 9, 24, "E"); put(l2, 9, 28, "B"); put(l2, 9, 41, "^"); put(l2, 9, 42, "^"); put(l2, 9, 47, "D"); put(l2, 9, 1, "P")

l3 = grid(56, 12)
fill(l3, 10, 11, 0, 9); fill(l3, 10, 11, 18, 26); fill(l3, 6, 11, 30, 46); fill(l3, 6, 11, 50, 55)
put(l3, 8, 10, "M"); put(l3, 6, 14, "R"); put(l3, 9, 4, "Z")
put(l3, 9, 21, "E"); put(l3, 9, 25, "B"); put(l3, 10, 27, "V")
fill(l3, 4, 4, 39, 41); put(l3, 3, 40, "B"); put(l3, 5, 36, "E")
put(l3, 5, 43, "^"); put(l3, 5, 44, "^"); put(l3, 3, 48, "C"); put(l3, 5, 52, "E"); put(l3, 5, 55, "D"); put(l3, 9, 1, "P")

levels = [l1, l2, l3]
for i, g in enumerate(levels, 1):
    flat = "".join("".join(r) for r in g)
    assert len({len(r) for r in g}) == 1
    assert flat.count("P") == 1 and flat.count("D") == 1, f"level {i}"
    print(f"Level {i}: {len(g[0])}x{len(g)}, parts={sum(flat.count(k) for k in 'BRC')}")
    print("\n".join("".join(r) for r in g), "\n")

body = ",\n".join(
    "        new[] {\n" + ",\n".join(f'            "{"".join(r)}"' for r in g) + "\n        }" for g in levels)
(SCRIPTS / "Levels.cs").write_text(f"""// Level layouts. One character = one 1x1 tile. Generated by tools/make_assets.py, but safe to edit by hand.
// # ground   P player start   B battery   R resistor   C capacitor   ^ spikes   D exit door
// E enemy spark   Z Zap Coil power-up   M moving platform (3 wide, moves right 5)   V lift (3 wide, moves up 4)   . empty
namespace CircuitRunner
{{
    public static class Levels
    {{
        public static readonly string[][] All =
        {{
{body}
        }};
    }}
}}
""", encoding="utf-8")
print("art + Levels.cs written")

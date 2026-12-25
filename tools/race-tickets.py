"""Refresh docs/race-tickets.pdf with Python and ReportLab 4.4.10."""
from math import sin, cos, pi
from pathlib import Path

from reportlab import rl_config
from reportlab.lib.colors import HexColor
from reportlab.lib.pagesizes import letter
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.pdfgen.canvas import Canvas

ROOT = Path(__file__).resolve().parents[1]
UI = ROOT / "UnityClient/Assets/Resources/UI"
INK, SLATE, PAPER = "#101F41", "#364968", "#FFFFFF"
RACERS = [
    ("Callan", "Pip", "111111", "Fly through all six star hoops!", "#066889", "#82E5F6"),
    ("Gavin", "Twinkle", "222222", "Hold the paint button to pop a balloon in every group.", "#913C13", "#FFD163"),
    ("Brian", "Sprout", "333333", "Take a left gate, then a right. Keep switching!", "#09624C", "#86E5AB"),
    ("Nolan", "Zip", "332211", "Take two gates, pop two balloons, then fly twice!", "#A11B47", "#FF96AD"),
]


def draw(output):
    rl_config.useA85 = False  # Store compressed image bytes directly in the PDF.
    for face in ("racing-sans-one", "bungee", "barlow-condensed"):
        pdfmetrics.registerFont(TTFont(face, str(UI / (face + ".ttf"))))
    c = Canvas(str(output), pagesize=letter, pageCompression=1, invariant=True)
    c.setTitle("Paintball Party | Family race tickets")
    c.setAuthor("Sunday Service Kart")
    c.setLineJoin(1)

    def label(x, y, message, size, face="barlow-condensed", color=INK, center=False):
        c.setFillColor(HexColor(color))
        c.setFont(face, size)
        (c.drawCentredString if center else c.drawString)(x, y, message)

    def box(x, y, w, h, color):
        c.setFillColor(HexColor(color))
        c.rect(x, y, w, h, fill=1, stroke=0)

    def picture(image, x, y, size):
        c.drawImage(str(UI / (image + ".png")), x, y, size, size,
                    preserveAspectRatio=True, mask="auto")

    def outline_star(x, y, size):
        path = c.beginPath()
        for i in range(10):
            angle = i * pi / 5
            radius = size * (1 if i % 2 == 0 else .53)
            (path.moveTo if i == 0 else path.lineTo)(x + radius * sin(angle), y + radius * cos(angle))
        path.close()
        c.setStrokeColor(HexColor(INK))
        c.setLineWidth(1.45)
        c.drawPath(path, fill=0, stroke=1)

    def checks(x, y, nx, ny, size, color):
        for i in range(nx):
            for j in range(ny):
                if (i + j) % 2 == 0:
                    box(x + size * i, y + size * j, size, size, color)

    label(29, 752, "SUNDAY SERVICE KART   /   PAINTBALL PARTY", 10, "bungee", SLATE)
    label(27, 718, "Family race tickets", 37, "racing-sans-one")
    checks(529, 726, 6, 4, 9, INK)
    label(30, 695, "Cut out the tickets. In Clubhouse, choose Build a race. Type your code or match the pictures.", 14)
    label(30, 678, "Pick any course. After your lap, color in the stars you earned. Swap tickets and try a new challenge!", 14)
    for row, (name, pet, code, tip, accent, tint) in enumerate(RACERS):
        c.saveState()
        c.translate(30, 524 - row * 163)
        box(0, 0, 147, 134, tint)
        checks(0, 0, 5, 2, 9, PAPER)
        checks(120, 116, 3, 2, 9, PAPER)
        label(10, 115, "RACE  /  0" + str(row + 1), 10, "bungee", accent)
        picture("Driver" + str(6 + row), 0, 8, 103)
        picture("Buddy" + str(row), 81, 8, 64)
        label(159, 101, name + " & " + pet, 29, "racing-sans-one")
        label(160, 81, tip, 12.5, color=SLATE)
        label(161, 49, "BUILD", 11, "bungee", accent)
        label(161, 34, "CODE", 11, "bungee", accent)
        for slot, key in enumerate(code):
            x = 221 + slot * 35
            picture("Station" + str(int(key) - 1), x - 15, 37, 30)
            label(x, 12, key, 23, "bungee", INK, True)
        c.setStrokeColor(HexColor("#8291A6"))
        c.setLineWidth(1)
        c.setDash(3, 3)
        c.line(434, 3, 434, 131)
        c.setDash()
        label(493, 101, "MY STARS", 13, "bungee", accent, True)
        for n in range(6):
            outline_star(460 + n % 3 * 33, 72 - n // 3 * 34, 14)
        c.setStrokeColor(HexColor(INK))
        c.setLineWidth(1.75)
        c.rect(0, 0, 552, 134, stroke=1, fill=0)
        c.restoreState()
    c.showPage()
    c.save()


if __name__ == "__main__":
    draw(ROOT / "docs/race-tickets.pdf")

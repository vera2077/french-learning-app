"""Generate the original French Learning app icon assets.

The icon uses the app's paper/ink/teal palette: a deep-teal rounded tile,
cream open-book pages, and a restrained terracotta bookmark. It contains no
text, third-party artwork, or network-fetched assets.
"""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "assets"
ASSETS.mkdir(parents=True, exist_ok=True)

SIZE = 1024
TEAL = "#2F6B63"
TEAL_EDGE = "#3F7E75"
CREAM = "#F7F4EE"
WARM = "#A75F45"
SHADOW = "#26564F"

SVG = f"""<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024" viewBox="0 0 1024 1024">
  <rect x="64" y="64" width="896" height="896" rx="220" fill="{TEAL}"/>
  <rect x="78" y="78" width="868" height="868" rx="208" fill="none" stroke="{TEAL_EDGE}" stroke-width="10"/>
  <path d="M190 330 L500 390 L500 770 L190 700 Z" fill="{CREAM}"/>
  <path d="M524 390 L834 330 L834 700 L524 770 Z" fill="{CREAM}"/>
  <path d="M500 390 L524 390 L524 770 L500 770 Z" fill="{SHADOW}" opacity="0.28"/>
  <path d="M190 700 L500 770 L834 700 L834 742 L524 812 L500 812 L190 742 Z" fill="{SHADOW}" opacity="0.32"/>
  <path d="M720 300 L790 300 L790 600 L755 570 L720 600 Z" fill="{WARM}"/>
</svg>
"""

(ASSETS / "app-icon.svg").write_text(SVG, encoding="utf-8")

image = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
draw = ImageDraw.Draw(image)
draw.rounded_rectangle((64, 64, 960, 960), radius=220, fill=TEAL)
draw.rounded_rectangle((78, 78, 946, 946), radius=208, outline=TEAL_EDGE, width=10)
draw.polygon([(190, 330), (500, 390), (500, 770), (190, 700)], fill=CREAM)
draw.polygon([(524, 390), (834, 330), (834, 700), (524, 770)], fill=CREAM)
draw.polygon([(500, 390), (524, 390), (524, 770), (500, 770)], fill=SHADOW)
draw.polygon([(190, 700), (500, 770), (834, 700), (834, 742), (524, 812), (500, 812), (190, 742)], fill=SHADOW)
draw.polygon([(720, 300), (790, 300), (790, 600), (755, 570), (720, 600)], fill=WARM)

image.save(ASSETS / "app-icon.png", format="PNG", optimize=True)
image.save(
    ASSETS / "app-icon.ico",
    format="ICO",
    sizes=[(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)],
)

print(f"ICON_ASSETS_OK: {ASSETS}")

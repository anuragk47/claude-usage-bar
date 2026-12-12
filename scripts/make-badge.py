"""Draws the README's downloads badge: a cream pill with the app icon's dial (its needle swings up
on load; every 5 s it blinks, hops and wiggles its needle), the count, "& counting" and a twinkling sparkle.

    python3 scripts/make-badge.py 1234 > downloads.svg

Run by .github/workflows/download-stats.yml. Text widths are fixed with textLength, so the
layout is the same whatever font the viewer's system picks.
"""
import sys

INK = "#4A2A20"
TERRACOTTA = "#B85A3A"
FONT = "-apple-system, BlinkMacSystemFont, 'Segoe UI', Helvetica, Arial, sans-serif"


def label(n: int) -> str:
    return f"{n / 1000:.1f}k".replace(".0k", "k") if n >= 1000 else str(n)


def width(text: str, size: float, bold: bool = False) -> float:
    """Rough advance width in a Helvetica-like font (digits are tabular, ~0.56 em)."""
    narrow = set("ijlt.,'!:|f ")
    wide = set("mwMW&")
    em = 0.0
    for ch in text:
        if ch.isdigit():
            em += 0.56
        elif ch in narrow:
            em += 0.30
        elif ch in wide:
            em += 0.80
        else:
            em += 0.54
    return round(em * size * (1.06 if bold else 1.0), 1)


ICON = """
  <g>
  <animateTransform attributeName="transform" type="translate" dur="5s" begin="2s" repeatCount="indefinite"
    values="0 0; 0 0; 0 -2.5; 0 0.6; 0 0" keyTimes="0; 0.8; 0.86; 0.93; 1" calcMode="spline"
    keySplines="0 0 1 1; 0.3 0 0.3 1; 0.4 0 0.6 1; 0.4 0 0.6 1"/>
  <circle cx="{cx}" cy="20" r="{r_ring}" fill="#fff" stroke="#E7BFA6" stroke-width="1"/>
  <g transform="translate({ox} {oy}) scale({s}) translate(-192 -192)">
    <circle cx="512" cy="512" r="320" fill="url(#dial)"/>
    <path d="M262 527 A250 250 0 0 1 762 527" fill="none" stroke="url(#arc)" stroke-width="58" stroke-linecap="round"/>
    <g>
      <animateTransform attributeName="transform" type="rotate" dur="5s" begin="2s" repeatCount="indefinite"
        values="0 512 527; 0 512 527; -16 512 527; 12 512 527; -7 512 527; 3 512 527; 0 512 527"
        keyTimes="0; 0.8; 0.84; 0.88; 0.92; 0.96; 1"/>
    <g transform="rotate(14.4 512 527)">
      <rect x="499" y="337" width="26" height="203" rx="13" fill="#2b2233"/>
      <animateTransform attributeName="transform" type="rotate" dur="1.6s" begin="0s" fill="freeze"
        values="-80 512 527; 32 512 527; 6 512 527; 18 512 527; 14.4 512 527"
        keyTimes="0; 0.45; 0.7; 0.85; 1" calcMode="spline"
        keySplines="0.3 0 0.2 1; 0.4 0 0.6 1; 0.4 0 0.6 1; 0.4 0 0.6 1"/>
    </g>
    </g>
    <ellipse cx="362" cy="589" rx="38" ry="21" fill="#ff8fa3" fill-opacity="0.55"/>
    <ellipse cx="662" cy="589" rx="38" ry="21" fill="#ff8fa3" fill-opacity="0.55"/>
    <g fill="#2b2233">
      <ellipse cx="404" cy="521" rx="27" ry="34">{blink}</ellipse>
      <ellipse cx="620" cy="521" rx="27" ry="34">{blink}</ellipse>
    </g>
    <g fill="#fff">
      <circle cx="413" cy="508" r="10">{blink_shine}</circle>
      <circle cx="629" cy="508" r="10">{blink_shine}</circle>
    </g>
    <ellipse cx="512" cy="527" rx="34" ry="28" fill="#2b2233"/>
    <path d="M454 597 Q512 649 570 597" fill="none" stroke="#2b2233" stroke-width="15" stroke-linecap="round"/>
  </g>
  </g>"""

# Every 5 s: a blink, then the dial hops and the needle wiggles (see ICON).
BLINK = ('<animate attributeName="ry" dur="5s" begin="2s" repeatCount="indefinite" '
         'values="34;34;4;34;34" keyTimes="0;0.7;0.73;0.76;1"/>')
BLINK_SHINE = ('<animate attributeName="opacity" dur="5s" begin="2s" repeatCount="indefinite" '
               'values="1;1;0;1;1" keyTimes="0;0.7;0.73;0.76;1"/>')

SPARKLE = """
  <g transform="translate({x} 20) scale(1.3)">
    <path d="M0 -7 C0.8 -1.5 1.5 -0.8 7 0 C1.5 0.8 0.8 1.5 0 7 C-0.8 1.5 -1.5 0.8 -7 0 C-1.5 -0.8 -0.8 -1.5 0 -7Z" fill="#F2A03D">
      <animateTransform attributeName="transform" type="scale" dur="2.4s" repeatCount="indefinite"
        values="1;0.55;1" keyTimes="0;0.5;1" calcMode="spline" keySplines="0.4 0 0.6 1;0.4 0 0.6 1"/>
      <animate attributeName="opacity" dur="2.4s" repeatCount="indefinite" values="1;0.5;1"/>
    </path>
    <circle cx="8" cy="-6" r="1.6" fill="{t}">
      <animate attributeName="opacity" dur="2.4s" begin="1.2s" repeatCount="indefinite" values="0;1;0"/>
    </circle>
  </g>"""


def badge(n: int) -> str:
    num = label(n)
    word = "download" if n == 1 else "downloads"
    h = 40
    d = 28                                   # dial diameter
    cx = 9 + d / 2                           # 9 px from the pill's left edge
    x = round(cx + d / 2 + 9)                # text starts 9 px after the dial
    num_w = width(num, 19, bold=True)
    word_w = width(word, 14)
    tail = "& counting"
    tail_w = width(tail, 13)
    word_x = x + num_w + 6
    tail_x = word_x + word_w + 5
    sparkle_x = tail_x + tail_w + 14
    w = round(sparkle_x + 22)
    s = round(d / 640, 5)
    return f"""<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}" role="img" aria-label="{num} {word}">
  <title>{num} {word}</title>
  <defs>
    <linearGradient id="dial" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff"/><stop offset="1" stop-color="#fbefe4"/></linearGradient>
    <linearGradient id="arc" x1="262" y1="0" x2="762" y2="0" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="#5fcf8a"/><stop offset="0.5" stop-color="#ffd25a"/><stop offset="1" stop-color="#ff9a3c"/></linearGradient>
  </defs>
  <rect x="0.5" y="0.5" width="{w - 1}" height="{h - 1}" rx="{h / 2 - 0.5}" fill="#FFF5EC" stroke="#EBC6AF"/>{ICON.format(s=s, cx=cx, r_ring=d / 2 + 0.5, ox=cx - d / 2, oy=20 - d / 2, blink=BLINK, blink_shine=BLINK_SHINE)}
  <g font-family="{FONT}">
    <text x="{x}" y="27" font-size="19" font-weight="800" fill="{TERRACOTTA}" textLength="{num_w}" lengthAdjust="spacingAndGlyphs">{num}</text>
    <text x="{word_x}" y="26" font-size="14" font-weight="600" fill="{INK}" textLength="{word_w}" lengthAdjust="spacingAndGlyphs">{word}</text>
    <text x="{tail_x}" y="26" font-size="13" font-style="italic" fill="{INK}" fill-opacity="0.6" textLength="{tail_w}" lengthAdjust="spacingAndGlyphs">{tail.replace("&", "&amp;")}</text>
  </g>{SPARKLE.format(x=sparkle_x, t=TERRACOTTA)}
</svg>
"""


if __name__ == "__main__":
    sys.stdout.write(badge(int(sys.argv[1])))

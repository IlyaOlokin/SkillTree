"""Append the Limited Zone information glyph to a derived Rubik variable font.

Requires fontTools (see requirements.txt). The upstream font is never overwritten.
Run from any directory: python Tools/Fonts/extend_rubik_info.py
"""

from __future__ import annotations

import argparse
from copy import deepcopy
from pathlib import Path

from fontTools.pens.cu2quPen import Cu2QuPen
from fontTools.pens.transformPen import TransformPen
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.ttLib import TTFont
from fontTools.ttLib.tables.O_S_2f_2 import intersectUnicodeRanges


CODEPOINT = 0x24D8
GLYPH_NAME = "uni24D8"
CENTER_X = 350
CENTER_Y = 350
OUTER_RADIUS = 300
RING_STROKE = 20
ADVANCE = 700
I_SCALE = 0.6


def circle(pen, radius: float, clockwise: bool) -> None:
    """Draw a cubic circle; Cu2QuPen converts it to TrueType quadratics."""
    kappa = 0.5522847498307936
    direction = -1 if clockwise else 1
    cx, cy = CENTER_X, CENTER_Y
    pen.moveTo((cx + radius, cy))
    for x1, y1, x2, y2, x3, y3 in (
        (radius, kappa * radius, kappa * radius, radius, 0, radius),
        (-kappa * radius, radius, -radius, kappa * radius, -radius, 0),
        (-radius, -kappa * radius, -kappa * radius, -radius, 0, -radius),
        (kappa * radius, -radius, radius, -kappa * radius, radius, 0),
    ):
        pen.curveTo(
            (cx + x1, cy + direction * y1),
            (cx + x2, cy + direction * y2),
            (cx + x3, cy + direction * y3),
        )
    pen.closePath()


def build_glyph(font: TTFont):
    pen = TTGlyphPen(None)
    curves = Cu2QuPen(pen, max_err=0.5, all_quadratic=True)
    circle(curves, OUTER_RADIUS, clockwise=True)
    circle(curves, OUTER_RADIUS - RING_STROKE, clockwise=False)

    source_name = font.getBestCmap()[ord("i")]
    source = font["glyf"][source_name]
    tx = CENTER_X - I_SCALE * (source.xMin + source.xMax) / 2
    ty = CENTER_Y - I_SCALE * (source.yMin + source.yMax) / 2
    transformed = TransformPen(pen, (I_SCALE, 0, 0, I_SCALE, tx, ty))
    font.getGlyphSet()[source_name].draw(transformed)
    return pen.glyph()


def neutral_advance_index(font: TTFont) -> int:
    """Find an existing all-zero variation item, or append one explicitly."""
    store = font["HVAR"].table.VarStore
    for outer, data in enumerate(store.VarData):
        for inner, item in enumerate(data.Item):
            if not any(item):
                return (outer << 16) | inner

    data = store.VarData[0]
    inner = len(data.Item)
    data.Item.append([0] * data.VarRegionCount)
    data.ItemCount = len(data.Item)
    return inner


def rename_derivative(font: TTFont) -> None:
    for record in font["name"].names:
        if record.nameID in {1, 3, 4, 6, 16, 25}:
            value = record.toUnicode().replace("Rubik", "SkillTreeRubik")
            record.string = value.encode(record.getEncoding())


def snapshot(font: TTFont) -> dict:
    glyf = font["glyf"]
    return {
        "order": list(font.getGlyphOrder()),
        "glyphs": {name: glyf[name].compile(glyf) for name in font.getGlyphOrder()},
        "metrics": dict(font["hmtx"].metrics),
        "cmap": deepcopy(font.getBestCmap()),
        "variation": deepcopy(font["gvar"].variations),
        "advances": deepcopy(font["HVAR"].table.AdvWidthMap.mapping),
        "stable_tables": {
            tag: font.getTableData(tag)
            for tag in ("GDEF", "GPOS", "GSUB", "fvar", "avar", "MVAR", "STAT")
        },
    }


def verify(original: dict, font: TTFont) -> None:
    """Check generation invariants, including original glyphs and variable data."""
    assert font.getGlyphOrder() == original["order"] + [GLYPH_NAME]
    glyf = font["glyf"]
    for name in original["order"]:
        assert glyf[name].compile(glyf) == original["glyphs"][name], name
        assert font["hmtx"][name] == original["metrics"][name], name
        assert font["gvar"].variations[name] == original["variation"][name], name
        assert font["HVAR"].table.AdvWidthMap.mapping[name] == original["advances"][name], name
    for codepoint, name in original["cmap"].items():
        assert font.getBestCmap()[codepoint] == name, hex(codepoint)
    for tag, data in original["stable_tables"].items():
        assert font.getTableData(tag) == data, tag
    assert font.getBestCmap()[CODEPOINT] == GLYPH_NAME
    glyph = glyf[GLYPH_NAME]
    assert (glyph.xMin, glyph.yMin, glyph.xMax, glyph.yMax) == (50, 50, 650, 650)
    assert (glyph.yMin + glyph.yMax) / 2 == CENTER_Y
    assert font["hmtx"][GLYPH_NAME] == (ADVANCE, 50)
    assert not font["gvar"].variations[GLYPH_NAME]
    index = font["HVAR"].table.AdvWidthMap.mapping[GLYPH_NAME]
    assert not any(font["HVAR"].table.VarStore.VarData[index >> 16].Item[index & 0xFFFF])


def main() -> None:
    root = Path(__file__).resolve().parents[2]
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path,
                        default=root / "Assets/Sprites/Fonts/Rubik-VariableFont_wght.ttf")
    parser.add_argument("--output", type=Path,
                        default=root / "Assets/Sprites/Fonts/SkillTreeRubik-VariableFont_wght.ttf")
    args = parser.parse_args()
    if args.source.resolve() == args.output.resolve():
        raise ValueError("The upstream font cannot be the output path.")

    font = TTFont(args.source, recalcBBoxes=False, recalcTimestamp=False)
    if CODEPOINT in font.getBestCmap() or GLYPH_NAME in font.getGlyphOrder():
        raise ValueError("The source already contains the information glyph.")
    assert font["head"].unitsPerEm == 1000
    original = snapshot(font)
    glyph = build_glyph(font)
    font.setGlyphOrder(original["order"] + [GLYPH_NAME])
    font["glyf"][GLYPH_NAME] = glyph
    glyph.recalcBounds(font["glyf"])
    font["hmtx"].metrics[GLYPH_NAME] = (ADVANCE, glyph.xMin)
    font["maxp"].numGlyphs = len(font.getGlyphOrder())
    font["maxp"].maxPoints = max(font["maxp"].maxPoints, len(glyph.coordinates))
    font["maxp"].maxContours = max(font["maxp"].maxContours, glyph.numberOfContours)
    font["gvar"].variations[GLYPH_NAME] = []
    font["HVAR"].table.AdvWidthMap.mapping[GLYPH_NAME] = neutral_advance_index(font)
    for table in font["cmap"].tables:
        if table.isUnicode():
            table.cmap[CODEPOINT] = GLYPH_NAME
    for bit in intersectUnicodeRanges({CODEPOINT}):
        field = f"ulUnicodeRange{bit // 32 + 1}"
        setattr(font["OS/2"], field, getattr(font["OS/2"], field) | (1 << (bit % 32)))
    rename_derivative(font)

    args.output.parent.mkdir(parents=True, exist_ok=True)
    font.save(args.output)
    generated = TTFont(args.output, recalcBBoxes=False, recalcTimestamp=False)
    verify(original, generated)
    print(f"Saved {args.output}")
    print(f"Verified {len(original['order'])} original glyphs, metrics, cmaps and variations unchanged.")
    print("Added U+24D8: bbox=(50,50,650,650), center=(350,350), advance=700, ring stroke=20.")


if __name__ == "__main__":
    main()

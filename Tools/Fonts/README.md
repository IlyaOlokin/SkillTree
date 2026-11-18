# Rubik information glyph

`extend_rubik_info.py` creates the project's SkillTreeRubik derivative from
`Assets/Sprites/Fonts/Rubik-VariableFont_wght.ttf`. It appends U+24D8 (ⓘ) for the
Limited Zone counter and does not overwrite the upstream font.

Install the pinned dependency in a Python environment, then run:

```powershell
python -m pip install -r Tools/Fonts/requirements.txt
python Tools/Fonts/extend_rubik_info.py
```

The default output is
`Assets/Sprites/Fonts/SkillTreeRubik-VariableFont_wght.ttf`. Optional `--source`
and `--output` arguments accept other paths. Regeneration replaces the derived
output and checks the saved font's original outlines, metrics, character map,
kerning/shaping tables and variable-font data against its source.

The added mark uses a thin ring and the original `i` outline. In the source's
1,000-unit em its visible bounds are `(50, 50, 650, 650)`, its advance is 700,
and its ring stroke is 20. Its vertical center is 350, matching both `0` and `1`.
The original 1,154 glyphs retain their IDs and metrics. The new glyph has no
weight deltas and an explicit neutral HVAR advance mapping; existing weight-axis
behavior is preserved.

The derivative has a distinct SkillTreeRubik family/PostScript identity and
retains the source's copyright/license records. Rubik is copyright 2015 The
Rubik Project Authors. [The included SIL Open Font License](OFL-Rubik.txt) was
obtained from the [upstream Rubik repository](https://github.com/googlefonts/rubik/blob/main/OFL.txt).

After generation, Unity must import the TTF and the existing Rubik TMP font
asset must use it as its source and populate U+24D8. That Editor wiring is
separate from this font-generation tool.

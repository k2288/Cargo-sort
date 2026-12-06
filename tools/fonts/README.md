# Persian display font

`Assets/Resources/Fonts/BalooBhaijaan2-ExtraBold.ttf` is Baloo Bhaijaan 2 (OFL, Google Fonts) at weight 800,
made from the variable font with fontTools, plus the Arabic presentation-form characters that
`PersianShaper` writes (Unity's legacy Text cannot join letters). Each pre-joined character points at the
font's own joined glyph from its `init` / `medi` / `fina` / `rlig` tables.

    python3 -c "from fontTools.ttLib import TTFont; from fontTools.varLib import instancer; \
      instancer.instantiateVariableFont(TTFont('BalooBhaijaan2[wght].ttf'), {'wght': 800}).save('BalooBhaijaan2-ExtraBold.ttf')"
    python3 add_presentation_forms.py BalooBhaijaan2-ExtraBold.ttf BalooBhaijaan2-ExtraBold-fa.ttf

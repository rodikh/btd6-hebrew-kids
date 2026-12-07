#!/bin/sh
# Validates all translations, bakes the Hebrew font atlas + render-ready translations into mod/Resources.
# usage: tools/build_resources.sh   (from anywhere)
set -e
HERE="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(dirname "$HERE")"
PY="$HERE/.venv/bin/python"
FONT="${FONT:-$ROOT/fonts/Rubik[wght].ttf}"
WEIGHT="${WEIGHT:-600}"
# translation files = everything in mod/translations except UPPERCASE docs/examples
FILES=$(ls "$ROOT"/mod/translations/*.json | grep -v '/[A-Z][A-Z_]*\.json$')
"$PY" "$HERE/validate.py" $FILES | tail -1
"$PY" "$HERE/build_font.py" --font "$FONT" --weight "$WEIGHT" --translations $FILES --out "$ROOT/mod/Resources"

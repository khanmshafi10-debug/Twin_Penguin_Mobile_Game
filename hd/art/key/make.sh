#!/bin/bash
# make.sh: renders both loading pictures and the name again (about 4 minutes) and puts them into the game. Works in C:/tmp/key.
# dawn.py = "First light" (start of the game), isle.py = the real Penguin Island (isle.npz/isle.json come from Island.bytes), comp.py/icomp.py = air, light and colour, word.py = the letters
H="$(cd "$(dirname "$0")" && pwd)"; G="$(cygpath -m "$H/../../game/Assets/UI/app")"; PY="${PYTHON:-$LOCALAPPDATA/Programs/Python/Python312/python.exe}"; export TWIN_PENGUIN_HOME="$(cygpath -m "$H/../..")"; mkdir -p /c/tmp/key; cp "$H"/* /c/tmp/key/; cd /c/tmp/key
r() { /d/blender/blender.exe -b --factory-startup -noaudio -P $1 -- $2 2560 $3 2>&1 | grep -E "SHOT|Error"; }
r dawn.py bg 56; r dawn.py fg 64; "$PY" comp.py C:/tmp/key/full.png 1.12 title; r isle.py bg 48; r isle.py fg 56; "$PY" icomp.py C:/tmp/key/isle_full.png .95; "$PY" mark.py "$G/wordmark.png"
"$PY" -c "from PIL import Image; import sys; [Image.open('C:/tmp/key/'+a).convert('RGB').save(sys.argv[1]+'/'+b,optimize=True) for a,b in (('full.png','loading.png'),('isle_full.png','loading_isle.png'))]" "$G"

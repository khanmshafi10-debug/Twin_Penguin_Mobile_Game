#!/bin/bash
# run.sh w samples part...   (first: export TWIN_PENGUIN_HOME=folder that holds art/ and game/)
cd /c/tmp/key; w=$1; s=$2; shift 2; for p in $*; do timeout 110 /d/blender/blender.exe -b --factory-startup -noaudio -P ${SC:-dawn.py} -- $p $w $s 2>&1 | grep -E "SHOT|Error|line|trees" | grep -v HIP; done

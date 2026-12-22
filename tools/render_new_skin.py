"""Render the 36-frame turntable for one skin with the project's own Blender
turntable script, then centre the frames like the other skins.

  blender -b --python tools/render_new_skin.py -- character_aurora Aurora_Penguin.glb

Run from the project root. Afterwards run (with normal Python + Pillow):
  python tools/render_new_skin.py --process character_aurora
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))


def run_turntable(skin_id, glb):
    src = open(os.path.join(HERE, 'render_turntable_36_frames.py'), encoding='utf-8').read()
    start = src.index('SKIN_MODELS = {')
    end = src.index('}', start) + 1
    src = src[:start] + f'SKIN_MODELS = {{{skin_id!r}: {glb!r}}}' + src[end:]
    exec(compile(src, 'render_turntable_36_frames.py', 'exec'), {'__name__': '__main__'})


def process(skin_id):
    src = open(os.path.join(HERE, 'process_turntable_36_frames.py'), encoding='utf-8').read()
    start = src.index('SKIN_IDS = [')
    end = src.index(']', start) + 1
    src = src[:start] + f'SKIN_IDS = [{skin_id!r}]' + src[end:]
    exec(compile(src, 'process_turntable_36_frames.py', 'exec'), {'__name__': '__main__'})


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]
    if args and args[0] == '--process':
        process(args[1])
    else:
        run_turntable(args[0], args[1])

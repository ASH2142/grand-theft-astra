#!/bin/sh
cd "$(dirname "$0")" && /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python-exit-code 1 -P street.py

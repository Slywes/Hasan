#!/bin/bash
# Sinematik kareleri render eder; kesilirse kaldığı yerden sürer (var olan kareler atlanır).
# kullanım: sinematik_render.sh <sahne.blend>
blender -b --factory-startup "$1" --python-expr "
import bpy; sc=bpy.context.scene; sc.render.use_overwrite=False; sc.render.use_placeholder=True" -a

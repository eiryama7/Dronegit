"""Rebuild only the generated export scene from the current authoring scene."""
import bpy, math, json, os
from mathutils import Matrix, Vector
BASE='/Users/eiryama7/Unity/DroneGit'
sc=bpy.data.scenes['ALPINE_EXPRESS'];bpy.context.window.scene=sc
out=BASE+'/Assets/Stages/SnowPeakResort'
terrain=bpy.data.objects['SAFE_ContinuousSnow']
old=bpy.data.scenes.get('ALPINE_EXPRESS_EXPORT')
if old:
    assert all(o.name.startswith('EX_') for o in old.objects)
    for o in list(old.objects):bpy.data.objects.remove(o,do_unlink=True)
    bpy.data.scenes.remove(old)
ns={};p=BASE+'/Tools/SnowPeak/validate_resort.py';exec(compile(open(p).read(),p,'exec'),ns)
report=ns['result']
assert not report['goal_issues'] and not report['random_spawn_misses']
script_path=BASE+'/Tools/SnowPeak/finalize_resort.py'
source=open(script_path,encoding='utf8').read()
# Share the tested exporter implementation without reapplying terrain edits.
exec(compile(source[source.index('# Build an independent export scene:'):],script_path,'exec'))

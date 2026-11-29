import bpy,json
from pathlib import Path
root=Path(__file__).resolve().parents[1]
src=root/'SourceDownloads/Phase6/Butterfly'
bpy.ops.wm.open_mainfile(filepath=str(src/'butterfly.blend'),load_ui=False)
report={'objects':[{'name':o.name,'type':o.type,'dimensions':list(o.dimensions)} for o in bpy.data.objects],'actions':[{'name':a.name,'range':list(a.frame_range)} for a in bpy.data.actions]}
(root/'Reports/SerenityPeaks/Phase6/butterfly-source.json').write_text(json.dumps(report,indent=2))
dest=root/'Assets/SerenityPeaks/Phase6/Wildlife';dest.mkdir(exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(dest/'Butterfly.fbx'),object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim=True,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=True,axis_forward='-Z',axis_up='Y')
(dest/'butterfly-skin.png').write_bytes((src/'butterfly-skin.png').read_bytes())
(dest/'LICENSE.txt').write_bytes((src/'license.txt').read_bytes())
print('Butterfly model, native wing animation and photograph-derived texture exported.')

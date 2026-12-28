import bpy as b,os
b.ops.wm.read_factory_settings(use_empty=True)
b.ops.import_scene.fbx(filepath=os.path.abspath('asstra/Assets/MendeleevHero/Hero.fbx'))
for o in b.context.scene.objects:print(o.name,o.dimensions,len(o.vertex_groups))
print(list(b.data.images),list(b.data.actions))

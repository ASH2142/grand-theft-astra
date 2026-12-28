import bpy as b,os,math
from mathutils import Euler,Vector
rig=b.data.objects['HeroRig']
rig.hide_set(True)
o=b.data.objects['HeroMesh'];b.context.view_layer.objects.active=o
o.select_set(True)
for area in b.context.screen.areas:
 if area.type=='VIEW_3D':
  s=area.spaces.active
  s.overlay.show_overlays=False
  s.shading.type='SOLID';s.shading.color_type='TEXTURE';s.shading.light='STUDIO';s.shading.show_specular_highlight=False
  v=s.region_3d;v.view_distance=3.2;v.view_location=Vector((0,0,.92));v.view_rotation=Euler((math.pi/2,0,.22)).to_quaternion();v.view_perspective='ORTHO'
b.context.scene.view_settings.view_transform='Standard'
print('check',len(o.data.vertices),len(o.vertex_groups),o.active_material.node_tree.nodes.get('Image Texture').image.packed_file)
b.ops.wm.save_as_mainfile(filepath=os.path.abspath('Hero.blend'))

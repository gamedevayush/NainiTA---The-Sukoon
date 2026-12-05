"""blender -b -P goan_prep.py -- <in.fbx> <out.fbx> <height m> [back]
The G.O.A.N. villagers (Mixamo rig, a Tripo mesh 1 m tall, its own node name) made ready for add_mouth_shapes.py:
the mesh named "Body" and the whole model scaled to its real height. With "back": the reverse (scaled down to 1 m again,
the mesh's own name kept as Body), so Unity gets the model at its old size."""
import bpy, sys
a = sys.argv[sys.argv.index("--") + 1:]
IN, OUT, H = a[0], a[1], float(a[2]); back = len(a) > 3
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=IN, automatic_bone_orientation=False)
for x in list(bpy.data.actions): bpy.data.actions.remove(x)
arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
arm.animation_data_clear()
for pb in arm.pose.bones: pb.matrix_basis.identity()   # the pack leaves the idle's last frame on: back to the rest (= bind) pose
body = next(o for o in bpy.context.scene.objects if o.type == "MESH")
body.name = "Body"
bpy.context.view_layer.update()
ws = [body.matrix_world @ v.co for v in body.data.vertices]
h = max(w.z for w in ws) - min(w.z for w in ws)
k = (1.0 if back else H) / h
arm.scale = arm.scale * k
# the pack faces +x in Blender; the mouth script looks from -y: turn it a quarter (and back again)
import math
from mathutils import Matrix
turn = Matrix.Rotation(math.radians(90 if back else -90), 4, "Z")
arm.matrix_world = turn @ arm.matrix_world
if not back:   # feet on the floor (z 0), as the town's own characters
    arm.location.z -= min(w.z for w in ws) * k
else:
    arm.location.z -= min(w.z for w in ws) * k + 0.5   # centred again, as the pack had it
print("PREP height", round(h, 3), "x", round(k, 3))
bpy.ops.object.select_all(action="SELECT")
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, object_types={"ARMATURE", "MESH"}, mesh_smooth_type="FACE",
    add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X", armature_nodetype="NULL", bake_anim=False,
    path_mode="STRIP", embed_textures=False, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
    use_armature_deform_only=True)

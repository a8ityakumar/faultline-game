"""
FAULTLINE - Headless Blender Hero Key-Art Renderer
Stages the real FAULTLINE .glb assets in Blender Z-up space with strong
sodium-amber key light, cyan rim light, and crimson anomaly glow.
"""
import bpy
import math
import mathutils
import os

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
MODEL_DIR = os.path.join(PROJECT_ROOT, "Assets", "_Project", "Art", "Models")
OUT_PATH = os.path.join(PROJECT_ROOT, "website", "assets", "faultline_hero.png")
os.makedirs(os.path.dirname(OUT_PATH), exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def hex_to_linear(hex_str):
    h = hex_str.lstrip("#")
    return (
        (int(h[0:2], 16) / 255.0) ** 2.2,
        (int(h[2:4], 16) / 255.0) ** 2.2,
        (int(h[4:6], 16) / 255.0) ** 2.2,
        1.0,
    )


def import_model_zup(filename, loc=(0, 0, 0), yaw=0.0, scale=1.0):
    path = os.path.join(MODEL_DIR, filename)
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    new_objs = [o for o in bpy.data.objects if o not in before]
    pivot = bpy.data.objects.new(filename + "_pivot", None)
    bpy.context.collection.objects.link(pivot)
    pivot.location = loc
    # Models were authored with +Y up, so rotate +90° around X into Blender Z-up
    pivot.rotation_euler = (math.pi / 2.0, 0.0, yaw)
    pivot.scale = (scale, scale, scale)
    for o in new_objs:
        if o.parent is None:
            o.parent = pivot
    return pivot


def build_stage():
    clear_scene()
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 24
    scene.cycles.use_denoising = False
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.render.filepath = OUT_PATH

    # Atmospheric dark brutalist world
    world = bpy.data.worlds.new("FaultlineWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = hex_to_linear("#1A212C")
        bg.inputs["Strength"].default_value = 1.6

    # Cast concrete atrium floor at z = 0
    bpy.ops.mesh.primitive_plane_add(size=90, location=(0, 0, 0))
    floor = bpy.context.active_object
    fmat = bpy.data.materials.new("AtriumFloor")
    fmat.use_nodes = True
    bsdf = fmat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = hex_to_linear("#2E3542")
        bsdf.inputs["Roughness"].default_value = 0.48
        bsdf.inputs["Metallic"].default_value = 0.25
    floor.data.materials.append(fmat)

    # Compose all 7 FAULTLINE assets in Blender Z-up space (Y is depth away from camera)
    import_model_zup("kestrel_runner.glb", loc=(-0.4, 0.0, 0.0), yaw=0.38, scale=1.15)
    import_model_zup("kinetic_cube.glb", loc=(-1.95, 1.3, 1.15), yaw=0.7, scale=0.85)
    import_model_zup("fault_anchor.glb", loc=(0.9, 6.2, 0.0), yaw=-0.4, scale=1.15)
    import_model_zup("sentinel_drone.glb", loc=(-3.2, 4.4, 3.3), yaw=-0.45, scale=1.0)
    import_model_zup("rift_stalker.glb", loc=(3.2, 3.6, 0.0), yaw=0.7, scale=1.05)
    import_model_zup("brutalist_monolith.glb", loc=(-6.2, 8.6, 0.0), yaw=0.1, scale=1.8)
    import_model_zup("brutalist_monolith.glb", loc=(6.5, 9.0, 0.0), yaw=-0.15, scale=2.1)
    import_model_zup("skybridge_module.glb", loc=(0.2, 10.5, 4.6), yaw=0.0, scale=1.5)

    # Warm sodium-amber sun + front-left area fill
    bpy.ops.object.light_add(type='SUN', location=(0, 0, 12))
    sun = bpy.context.active_object
    sun.data.energy = 3.2
    sun.data.color = hex_to_linear("#F2A65A")[:3]
    sun.rotation_euler = (math.radians(52), math.radians(15), math.radians(-38))

    bpy.ops.object.light_add(type='AREA', location=(-5.5, -5.0, 5.5))
    key = bpy.context.active_object
    key.data.energy = 1200
    key.data.size = 5.0
    key.data.color = hex_to_linear("#F7C58E")[:3]
    vec_k = mathutils.Vector((0.0, 2.5, 1.5)) - key.location
    key.rotation_euler = vec_k.to_track_quat('-Z', 'Y').to_euler()

    # Cyan harness rim light behind Kestrel
    bpy.ops.object.light_add(type='POINT', location=(-1.8, 2.1, 2.2))
    rim = bpy.context.active_object
    rim.data.energy = 420
    rim.data.color = hex_to_linear("#38BDF8")[:3]

    # Crimson anomaly glow at Fault Anchor
    bpy.ops.object.light_add(type='POINT', location=(0.9, 5.4, 2.8))
    anom = bpy.context.active_object
    anom.data.energy = 750
    anom.data.color = hex_to_linear("#E63946")[:3]

    # Dramatic hero camera in front of Kestrel looking slightly up into the Atrium
    bpy.ops.object.camera_add(location=(-3.4, -6.2, 2.35))
    cam = bpy.context.active_object
    target = mathutils.Vector((0.4, 3.8, 1.75))
    cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler()
    cam.data.lens = 32
    scene.camera = cam

    bpy.ops.render.render(write_still=True)
    print(f"[FAULTLINE] Rendered hero image: {OUT_PATH} ({os.path.getsize(OUT_PATH):,} bytes)")


if __name__ == "__main__":
    build_stage()

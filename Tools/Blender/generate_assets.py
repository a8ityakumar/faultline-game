"""
FAULTLINE - Headless Blender 3D Asset Generator
Generates game-ready GLB assets with brutalist sci-fi silhouettes and PBR materials.
Run:
  /Applications/Blender.app/Contents/MacOS/Blender --background --python Tools/Blender/generate_assets.py
"""
import bpy
import math
import os

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
OUT_DIR = os.path.join(PROJECT_ROOT, "Assets", "_Project", "Art", "Models")
os.makedirs(OUT_DIR, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def hex_to_rgba(hex_str, alpha=1.0):
    hex_str = hex_str.lstrip("#")
    r = int(hex_str[0:2], 16) / 255.0
    g = int(hex_str[2:4], 16) / 255.0
    b = int(hex_str[4:6], 16) / 255.0
    # sRGB to linear approximation
    return (r ** 2.2, g ** 2.2, b ** 2.2, alpha)


def make_mat(name, hex_color, metallic=0.1, roughness=0.75, emission_hex=None, emission_strength=0.0):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = hex_to_rgba(hex_color)
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
        if emission_hex and "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = hex_to_rgba(emission_hex)
            bsdf.inputs["Emission Strength"].default_value = emission_strength
    return mat


def add_box(name, loc, scale, mat, bevel=0.02, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    if bevel > 0:
        mod = obj.modifiers.new(name="Bevel", type='BEVEL')
        mod.width = bevel
        mod.segments = 1
        bpy.ops.object.modifier_apply(modifier="Bevel")
    obj.data.materials.append(mat)
    return obj


def add_cylinder(name, loc, radius, depth, mat, verts=12, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    obj.data.materials.append(mat)
    return obj


def export_glb(filename):
    path = os.path.join(OUT_DIR, filename)
    bpy.ops.export_scene.gltf(
        filepath=path,
        export_format='GLB',
        export_apply=True,
        export_texcoords=True,
        export_normals=True,
        export_materials='EXPORT',
        export_yup=True,
    )
    print(f"[FAULTLINE] Exported {path} ({os.path.getsize(path):,} bytes)")

    fbx_path = os.path.join(OUT_DIR, os.path.splitext(filename)[0] + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=fbx_path,
        use_selection=False,
        apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',
        axis_up='Y',
        bake_space_transform=True,
        path_mode='AUTO',
    )
    print(f"[FAULTLINE] Exported {fbx_path} ({os.path.getsize(fbx_path):,} bytes)")


def build_kestrel_runner():
    clear_scene()
    suit = make_mat("Kestrel_Suit", "#242A35", metallic=0.25, roughness=0.55)
    trim = make_mat("Kestrel_Trim", "#4A5260", metallic=0.45, roughness=0.4)
    skin = make_mat("Kestrel_Visor", "#14181F", metallic=0.85, roughness=0.15)
    cyan = make_mat("Conduit_Cyan", "#38BDF8", metallic=0.1, roughness=0.2, emission_hex="#38BDF8", emission_strength=4.0)

    # Feet & Legs
    for side in (-1, 1):
        add_box(f"Boot_{side}", (side * 0.14, 0.08, 0.03), (0.14, 0.16, 0.28), trim, 0.02)
        add_box(f"Shin_{side}", (side * 0.14, 0.34, 0.0), (0.12, 0.38, 0.13), suit, 0.02)
        add_box(f"Thigh_{side}", (side * 0.14, 0.68, 0.0), (0.15, 0.38, 0.16), suit, 0.025)
    # Pelvis & Torso
    add_box("Pelvis", (0, 0.90, 0), (0.36, 0.18, 0.22), trim, 0.03)
    add_box("Torso", (0, 1.24, 0), (0.44, 0.52, 0.26), suit, 0.04)
    add_box("ChestPlate", (0, 1.32, 0.04), (0.38, 0.32, 0.24), trim, 0.03)
    # Resonance Harness (back)
    add_box("HarnessCore", (0, 1.30, -0.17), (0.24, 0.34, 0.12), trim, 0.025)
    add_cylinder("HarnessRing", (0, 1.30, -0.24), 0.08, 0.04, cyan, verts=16, rot=(math.pi / 2, 0, 0))
    add_box("ChestStrip", (0, 1.32, 0.165), (0.04, 0.22, 0.02), cyan, 0.005)
    # Shoulders & Arms
    for side in (-1, 1):
        add_box(f"Shoulder_{side}", (side * 0.30, 1.44, 0), (0.17, 0.17, 0.20), trim, 0.03)
        add_box(f"UpperArm_{side}", (side * 0.32, 1.20, 0), (0.12, 0.34, 0.13), suit, 0.02)
        add_box(f"Forearm_{side}", (side * 0.34, 0.92, 0.04), (0.10, 0.30, 0.11), trim, 0.02)
    # Neck & Head
    add_cylinder("Neck", (0, 1.54, 0), 0.07, 0.10, skin, verts=10)
    add_box("Helmet", (0, 1.70, 0.01), (0.24, 0.27, 0.26), suit, 0.05)
    add_box("Visor", (0, 1.71, 0.13), (0.20, 0.09, 0.05), skin, 0.015)
    add_box("VisorLine", (0, 1.71, 0.158), (0.16, 0.02, 0.01), cyan, 0.002)

    export_glb("kestrel_runner.glb")


def build_sentinel_drone():
    clear_scene()
    hull = make_mat("Drone_Hull", "#2A303B", metallic=0.6, roughness=0.35)
    dark = make_mat("Drone_Dark", "#14181F", metallic=0.7, roughness=0.3)
    crimson = make_mat("Fault_Crimson", "#E63946", metallic=0.1, roughness=0.2, emission_hex="#E63946", emission_strength=6.0)

    add_box("CoreBody", (0, 0, 0), (0.90, 0.55, 0.95), hull, 0.06)
    add_box("TopCap", (0, 0.33, -0.05), (0.65, 0.18, 0.72), dark, 0.03)
    add_cylinder("EyeSocket", (0, -0.02, 0.48), 0.22, 0.14, dark, verts=16, rot=(math.pi / 2, 0, 0))
    add_cylinder("EyeLens", (0, -0.02, 0.54), 0.14, 0.05, crimson, verts=16, rot=(math.pi / 2, 0, 0))
    for side in (-1, 1):
        add_box(f"Wing_{side}", (side * 0.72, 0.05, -0.08), (0.58, 0.14, 0.68), hull, 0.03, rot=(0, 0, side * 0.18))
        add_cylinder(f"Thruster_{side}", (side * 0.75, -0.16, -0.12), 0.16, 0.22, dark, verts=12)
        add_cylinder(f"ThrusterGlow_{side}", (side * 0.75, -0.26, -0.12), 0.11, 0.03, crimson, verts=12)
    add_box("LowerSensor", (0, -0.35, 0.10), (0.30, 0.18, 0.38), dark, 0.02)

    export_glb("sentinel_drone.glb")


def build_rift_stalker():
    clear_scene()
    shell = make_mat("Stalker_Shell", "#1C2029", metallic=0.35, roughness=0.45)
    crimson = make_mat("Stalker_Crimson", "#E63946", metallic=0.1, roughness=0.25, emission_hex="#E63946", emission_strength=4.5)

    for side in (-1, 1):
        add_box(f"Leg_{side}", (side * 0.22, 0.45, -0.06), (0.14, 0.90, 0.16), shell, 0.02, rot=(0.12, 0, 0))
        add_box(f"Arm_{side}", (side * 0.40, 0.95, 0.24), (0.13, 0.78, 0.15), shell, 0.02, rot=(-0.45, 0, side * -0.12))
    add_box("Torso", (0, 1.12, 0.08), (0.52, 0.68, 0.40), shell, 0.04, rot=(0.25, 0, 0))
    add_box("Head", (0, 1.56, 0.28), (0.28, 0.26, 0.36), shell, 0.03, rot=(0.2, 0, 0))
    add_box("EyeBar", (0, 1.58, 0.46), (0.20, 0.05, 0.04), crimson, 0.005)
    for i in range(4):
        add_box(f"SpineShard_{i}", (0, 1.05 + i * 0.14, -0.16 + i * 0.05), (0.09, 0.22, 0.12), crimson, 0.01, rot=(-0.35, 0, 0))

    export_glb("rift_stalker.glb")


def build_fault_anchor():
    clear_scene()
    concrete = make_mat("Anchor_Concrete", "#2A303B", metallic=0.1, roughness=0.85)
    ash = make_mat("Anchor_Ash", "#4A5260", metallic=0.2, roughness=0.7)
    crimson = make_mat("Anchor_Core", "#E63946", metallic=0.1, roughness=0.15, emission_hex="#E63946", emission_strength=6.5)

    add_box("BasePlinth", (0, 0.25, 0), (2.8, 0.5, 2.8), concrete, 0.06)
    add_box("MidStep", (0, 0.65, 0), (2.0, 0.35, 2.0), ash, 0.04)
    for angle_i in range(4):
        ang = angle_i * math.pi / 2 + math.pi / 4
        x = math.cos(ang) * 0.85
        z = math.sin(ang) * 0.85
        add_box(f"Pylon_{angle_i}", (x, 2.2, z), (0.36, 3.2, 0.36), concrete, 0.03, rot=(0, -ang, 0))
    add_box("CoreCrystal", (0, 2.55, 0), (0.72, 1.55, 0.72), crimson, 0.04, rot=(0.25, 0.785, 0.18))
    add_box("CrownRing", (0, 4.05, 0), (2.2, 0.24, 2.2), ash, 0.03)

    export_glb("fault_anchor.glb")


def build_brutalist_monolith():
    clear_scene()
    concrete = make_mat("Monolith_Concrete", "#2A303B", metallic=0.05, roughness=0.88)
    amber = make_mat("Parkour_Amber", "#F2A65A", metallic=0.1, roughness=0.35, emission_hex="#F2A65A", emission_strength=1.8)

    add_box("MainBlock", (0, 2.0, 0), (2.2, 4.0, 2.2), concrete, 0.05)
    add_box("TopCap", (0, 4.08, 0), (2.36, 0.18, 2.36), concrete, 0.02)
    add_box("AmberStripe_F", (0, 3.65, 1.11), (1.9, 0.16, 0.04), amber, 0.005)
    add_box("AmberStripe_B", (0, 3.65, -1.11), (1.9, 0.16, 0.04), amber, 0.005)

    export_glb("brutalist_monolith.glb")


def build_skybridge_module():
    clear_scene()
    deck = make_mat("Bridge_Deck", "#4A5260", metallic=0.15, roughness=0.8)
    truss = make_mat("Bridge_Truss", "#2A303B", metallic=0.45, roughness=0.55)
    amber = make_mat("Bridge_Guide", "#F2A65A", metallic=0.1, roughness=0.3, emission_hex="#F2A65A", emission_strength=1.5)

    add_box("DeckSlab", (0, 0.15, 0), (3.4, 0.30, 8.0), deck, 0.03)
    add_box("UnderSpine", (0, -0.25, 0), (1.8, 0.50, 7.8), truss, 0.02)
    for side in (-1, 1):
        add_box(f"Rail_{side}", (side * 1.62, 0.72, 0), (0.14, 0.85, 8.0), truss, 0.02)
        add_box(f"GuideStrip_{side}", (side * 1.54, 0.34, 0), (0.06, 0.06, 7.6), amber, 0.005)

    export_glb("skybridge_module.glb")


def build_kinetic_cube():
    clear_scene()
    body = make_mat("Cube_Body", "#2A303B", metallic=0.35, roughness=0.5)
    cyan = make_mat("Cube_Cyan", "#38BDF8", metallic=0.2, roughness=0.25, emission_hex="#38BDF8", emission_strength=3.0)

    add_box("Core", (0, 0.5, 0), (0.92, 0.92, 0.92), body, 0.05)
    add_box("BandX", (0, 0.5, 0), (1.02, 0.12, 1.02), cyan, 0.01)
    add_box("BandY", (0, 0.5, 0), (0.12, 1.02, 1.02), cyan, 0.01)

    export_glb("kinetic_cube.glb")


if __name__ == "__main__":
    print("[FAULTLINE] Generating procedural 3D GLB assets...")
    build_kestrel_runner()
    build_sentinel_drone()
    build_rift_stalker()
    build_fault_anchor()
    build_brutalist_monolith()
    build_skybridge_module()
    build_kinetic_cube()
    print("[FAULTLINE] Asset generation complete!")

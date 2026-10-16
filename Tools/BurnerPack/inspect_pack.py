import bpy, json, sys
from pathlib import Path
from mathutils import Vector

root = Path(sys.argv[sys.argv.index("--source-root")+1]).resolve() if "--source-root" in sys.argv else Path(__file__).resolve().parent
sources = {'AKM': 'source/Unpacked/AK ANIMACION.fbx', 'Beretta': 'source/Unpacked/pistolanim.fbx', 'ButterflyKnife': 'source/mariposa.fbx', 'Syringe': 'source/Unpacked/BRAZO.fbx'}
reports = {}
for key, source in sources.items():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(root / key / source))
    report = {'fps': bpy.context.scene.render.fps, 'actions': [{'name': a.name, 'range': list(a.frame_range)} for a in bpy.data.actions], 'objects': []}
    for obj in bpy.context.scene.objects:
        entry = {'name': obj.name, 'type': obj.type, 'matrix': [list(row) for row in obj.matrix_world]}
        if obj.type == 'ARMATURE':
            entry['bones'] = [{'name': b.name, 'head': list(obj.matrix_world @ b.head_local)} for b in obj.data.bones]
        elif obj.type == 'MESH':
            entry.update(vertices=len(obj.data.vertices), groups=[g.name for g in obj.vertex_groups], materials=[m.name if m else '' for m in obj.data.materials])
        elif obj.type == 'CAMERA':
            entry['lens'] = obj.data.lens
        report['objects'].append(entry)
    report['materials'] = [{'name': m.name, 'images': [n.image.name for n in m.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image]} for m in bpy.data.materials if m.use_nodes]
    reports[key] = report
    bpy.ops.wm.save_as_mainfile(filepath=str(root / key / 'inspection.blend'))
    print('BURNER_INSPECT', key, json.dumps({'actions': report['actions'], 'objects': [(o['name'], o['type']) for o in report['objects']]}))
(root / 'inspection.json').write_text(json.dumps(reports, indent=2), encoding='utf-8')

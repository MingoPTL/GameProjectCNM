import bpy, json, math, struct, difflib, sys
from pathlib import Path
from mathutils import Matrix, Vector

root=Path(sys.argv[sys.argv.index("--source-root")+1]).resolve() if "--source-root" in sys.argv else Path(__file__).resolve().parent
project=Path(sys.argv[sys.argv.index("--project-root")+1]).resolve() if "--project-root" in sys.argv else Path(__file__).resolve().parents[2]
output=project/'Assets/Resources/BurnerPack'
reports=json.loads((root/'inspection.json').read_text())
reference=Matrix(next(o['matrix'] for o in reports['AKM']['objects'] if o['type']=='CAMERA')).normalized()
specs={
 'AKM':dict(idle=[190,190],aimPosition=[-.06313,.026,.06],shoot=[384,412],reload1=[212,382],reload2=[450,642],draw=[2,30]),
 'Beretta':dict(idle=[335,335],aimPosition=[-.03944,.024,.04],shoot=[341,355],shootDuration=.2,reload1=[216,330],reload2=[382,486],draw=[2,30]),
 'ButterflyKnife':dict(idle=[700,700],attack=[758,792],attack2=[798,824],attackHitFrame=772,attack2HitFrame=805,draw=[2,362],inspect=[392,632],holster=[392,662],bladeTipLocal=[0,.124548,-.00504],deflectFrame=768),
 'Syringe':dict(idle=[40,41],heal=[2,173])}

def ints(file,*values):file.write(struct.pack('<'+'i'*len(values),*values))
def floats(file,values):file.write(struct.pack('<'+'f'*len(values),*values))
def string(file,value):data=value.encode('utf-8');ints(file,len(data));file.write(data)
def flattened(matrix):return [matrix[r][c] for r in range(4) for c in range(4)]
def image_file(directory,name):
 candidates=list((directory/'textures').glob('*'))+list((directory/'source/Unpacked').glob('*'))
 candidates=[p for p in candidates if p.suffix.lower() in ['.png','.jpg','.jpeg']]
 basename=Path(name.replace('\\','/')).name
 for suffix in ['.001','.002']:
  if basename.endswith(suffix):basename=basename[:-4]
 exact=next((p for p in candidates if p.name.lower()==basename.lower()),None)
 if exact:return exact
 names={p.name.lower():p for p in candidates};match=difflib.get_close_matches(basename.lower(),names,n=1,cutoff=.72)
 return names[match[0]] if match else None

for key,clips in specs.items():
 if '--only-syringe' in sys.argv and key!='Syringe':continue
 bpy.ops.wm.open_mainfile(filepath=str(root/key/'inspection.blend'))
 scene=bpy.context.scene;directory=output/key;directory.mkdir(parents=True,exist_ok=True)
 rigs=[o for o in scene.objects if o.type=='ARMATURE'];meshes=[o for o in scene.objects if o.type=='MESH']
 for rig in rigs:rig.animation_data.action=next(a for a in bpy.data.actions if a.name==rig.name+'|Scene')
 camera=next((o for o in scene.objects if o.type=='CAMERA'),None)
 camera_world=camera.matrix_world.normalized() if camera else reference
 # Blender camera is right/up/backward; Unity camera is right/up/forward.
 C=Matrix.Diagonal((1,1,-1,1))@camera_world.inverted();F=Matrix.Diagonal((-1,1,1,1))
 nodes=[(rig,bone) for rig in rigs for bone in rig.data.bones]
 lookup={(rig.name,bone.name):i for i,(rig,bone) in enumerate(nodes)}
 parents=[lookup[(rig.name,bone.parent.name)] if bone.parent else -1 for rig,bone in nodes]
 rest=[C@rig.matrix_world@bone.matrix_local@F for rig,bone in nodes]
 mesh_bind={obj.name:C@obj.matrix_world.copy() for obj in meshes}
 materials=list(dict.fromkeys(m for obj in meshes for m in obj.data.materials if m))
 mat_index={m.name:i for i,m in enumerate(materials)};mat_report=[]
 for i,mat in enumerate(materials):
  entry={'name':mat.name,'base':'','normal':'','metallic':'','metal':0.05,'smoothness':.3}
  image_names=[n.image.filepath or n.image.name for n in mat.node_tree.nodes if n.type=='TEX_IMAGE' and n.image] if mat.use_nodes else []
  arms=mat.name.lower() in ['textura','ch21_hair']
  if arms:image_names=['Textura.png','Textura_Normal.png']
  normal=next((n for n in image_names if any(t in n.lower() for t in ['normal','_norm','_n.png'])),None)
  rough=next((n for n in image_names if any(t in n.lower() for t in ['rough','roug','_r.png'])),None)
  metal=next((n for n in image_names if any(t in n.lower() for t in ['metall','_meta','_m.png'])),None)
  base=next((n for n in image_names if n not in [normal,rough,metal] and not any(t in n.lower() for t in ['_ao','occlusion'])),None)
  for kind,name in [('base',base),('normal',normal)]:
   path=image_file(root/key,name) if name else None
   if path:
    image=bpy.data.images.load(str(path),check_existing=False);image.colorspace_settings.name='Non-Color' if kind=='normal' else 'sRGB'
    if max(image.size)>2048:image.scale(max(1,round(image.size[0]*2048/max(image.size))),max(1,round(image.size[1]*2048/max(image.size))))
    filename=f'M{i}_{kind}.png';image.filepath_raw=str(directory/filename);image.file_format='PNG';image.save()
    entry[kind]=f'BurnerPack/{key}/M{i}_{kind}';bpy.data.images.remove(image)
  # Pack Standard's metallic RGB and smoothness alpha; source maps are linear data.
  rough_path=image_file(root/key,rough) if rough else None;metal_path=image_file(root/key,metal) if metal else None
  if rough_path or metal_path:
   size=1024;loaded=[]
   for path in [metal_path,rough_path]:
    if path:
     image=bpy.data.images.load(str(path),check_existing=False);image.colorspace_settings.name='Non-Color';image.scale(size,size);loaded.append(image)
    else:loaded.append(None)
   m=list(loaded[0].pixels) if loaded[0] else None;r=list(loaded[1].pixels) if loaded[1] else None
   pixels=[0.0]*(size*size*4)
   for p in range(size*size):
    v=m[p*4] if m else (0 if arms else .5);smooth=1-r[p*4] if r else .3;pixels[p*4:p*4+4]=[v,v,v,smooth]
   packed=bpy.data.images.new('MetalSmooth',size,size,alpha=True);packed.colorspace_settings.name='Non-Color';packed.pixels=pixels;packed.filepath_raw=str(directory/f'M{i}_metallic.png');packed.file_format='PNG';packed.save();bpy.data.images.remove(packed)
   for image in loaded:
    if image:bpy.data.images.remove(image)
   entry['metallic']=f'BurnerPack/{key}/M{i}_metallic'
  if not entry['base']:raise RuntimeError('Missing base texture '+key+' '+mat.name+' '+str(image_names))
  mat_report.append(entry)

 def geometry(obj,posed=False,anchor=None):
  rig=obj.find_armature();source=obj.evaluated_get(bpy.context.evaluated_depsgraph_get()) if posed else obj
  mesh=source.to_mesh() if posed else obj.data;mesh.calc_loop_triangles();transform=C@obj.matrix_world if posed else mesh_bind[obj.name]
  normal_matrix=transform.to_3x3().inverted().transposed();vertices=[];indices=[[] for _ in mesh.materials];dedup={};uv=mesh.uv_layers.active
  for tri in mesh.loop_triangles:
   for li in reversed(tri.loops):
    vi=mesh.loops[li].vertex_index;normal=mesh.corner_normals[li].vector;tex=uv.data[li].uv if uv else Vector((0,0))
    token=(vi,tuple(round(v,6) for v in normal),tuple(round(v,6) for v in tex))
    if token not in dedup:
     point=transform@mesh.vertices[vi].co
     if anchor is not None:point-=anchor
     n=(normal_matrix@normal).normalized();weights=[]
     if not posed:
      for group in obj.data.vertices[vi].groups:
       name=obj.vertex_groups[group.group].name;index=lookup.get((rig.name,name))
       if index is not None and group.weight>0:weights.append((index,group.weight))
     weights=sorted(weights,key=lambda w:w[1],reverse=True)[:4];total=sum(w[1] for w in weights)
     weights=[(index,weight/total) for index,weight in weights] if total else [(0,1)]
     weights+= [(0,0)]*(4-len(weights));dedup[token]=len(vertices)
     vertices.append((list(point),list(n),list(tex),weights))
    indices[tri.material_index].append(dedup[token])
  data=(obj.name,vertices,[(mat_index[m.name],indices[i]) for i,m in enumerate(mesh.materials) if m and indices[i]])
  if posed:source.to_mesh_clear()
  return data

 start=2;end=int(max(a.frame_range[1] for a in bpy.data.actions));frames=[]
 for frame in range(start,end+1):
  scene.frame_set(frame);world=[C@rig.matrix_world@rig.pose.bones[bone.name].matrix@F for rig,bone in nodes];local=[]
  for i,matrix in enumerate(world):
   m=world[parents[i]].inverted()@matrix if parents[i]>=0 else matrix;p,q,s=m.decompose();local.extend([*p,q.x,q.y,q.z,q.w,*s])
  frames.append(local)
 scene.frame_set(clips['idle'][0]);world=[C@rig.matrix_world@rig.pose.bones[bone.name].matrix@F for rig,bone in nodes]
 hand_index=next(i for i,(rig,bone) in enumerate(nodes) if bone.name.endswith('RightHand'))
 left_index=next(i for i,(rig,bone) in enumerate(nodes) if bone.name.endswith('LeftHand'))
 anchor=world[hand_index].translation
 weapon=next(o for o in meshes if o.find_armature()==rigs[1]);static=geometry(weapon,True,anchor)
 points=[Vector(v[0])+anchor for v in static[1]];front=max(p.z for p in points);tips=[p for p in points if p.z>front-.008];tip=sum(tips,Vector())/len(tips)
 muzzle_index=next((i for i,(rig,bone) in enumerate(nodes) if rig==rigs[1] and bone.parent is None),hand_index)
 muzzle_local=world[muzzle_index].inverted()@tip
 def write(path,models,animated):
  with path.open('wb') as file:
   file.write(b'BWV1');ints(file,len(nodes) if animated else 0,len(frames) if animated else 0,len(models))
   if animated:
    for i,(rig,bone) in enumerate(nodes):string(file,bone.name);ints(file,parents[i]);floats(file,flattened(rest[i].inverted()))
    for frame in frames:floats(file,frame)
   for name,verts,submeshes in models:
    string(file,name);ints(file,len(verts),len(submeshes))
    for pos,normal,uv,weights in verts:
     floats(file,pos+normal+uv);ints(file,*[w[0] for w in weights]);floats(file,[w[1] for w in weights])
    for material,indices in submeshes:ints(file,material,len(indices));ints(file,*indices)
 write(directory/'View.bytes',[geometry(o) for o in meshes],True);write(directory/'World.bytes',[static],False)
 metadata={'key':key,'firstFrame':start,'fps':scene.render.fps,'idle':clips['idle'],'shoot':clips.get('shoot',[0,0]),'reload1':clips.get('reload1',[0,0]),'reload2':clips.get('reload2',[0,0]),'draw':clips.get('draw',[0,0]),'attack':clips.get('attack',[0,0]),'heal':clips.get('heal',[0,0]),'materials':mat_report,'muzzleNode':muzzle_index,'muzzleLocal':list(muzzle_local),'worldMuzzle':list(tip-anchor),'support':list(world[left_index].translation-anchor),'grip':[0,0,0]}
 metadata['attack2']=clips.get('attack2',[0,0]);metadata['attackHitFrame']=clips.get('attackHitFrame',0);metadata['attack2HitFrame']=clips.get('attack2HitFrame',0)
 metadata['inspect']=clips.get('inspect',[0,0]);metadata['holster']=clips.get('holster',[0,0]);metadata['aimPosition']=clips.get('aimPosition',[0,0,0])
 if 'shootDuration' in clips:metadata['shootDuration']=clips['shootDuration']
 if 'bladeTipLocal' in clips:metadata['bladeTipLocal']=clips['bladeTipLocal']
 if 'deflectFrame' in clips:metadata['deflectFrame']=clips['deflectFrame']
 (directory/'Definition.json').write_text(json.dumps(metadata,indent=2),encoding='utf-8')
 print('BURNER_EXPORT',key,len(nodes),len(frames),'world vertices',len(static[1]),'materials',len(materials))

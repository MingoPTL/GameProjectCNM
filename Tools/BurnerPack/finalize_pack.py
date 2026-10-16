import json, struct, uuid, re, math, sys
from pathlib import Path
import numpy as np
root=Path(sys.argv[sys.argv.index("--source-root")+1]).resolve() if "--source-root" in sys.argv else Path(__file__).resolve().parent
project=Path(sys.argv[sys.argv.index("--project-root")+1]).resolve() if "--project-root" in sys.argv else Path(__file__).resolve().parents[2]
assets=project/'Assets/Resources/BurnerPack'
color_meta=(project/'Assets/Art/AK74U/Textures/Magazine_Color.png.meta').read_text()
normal_meta=(project/'Assets/Art/AK74U/Textures/Magazine_NRM.png.meta').read_text()
vertex_type=np.dtype([('position','<f4',(3,)),('normal','<f4',(3,)),('uv','<f4',(2,)),('bones','<i4',(4,)),('weights','<f4',(4,))])
def parse(path):
 data=path.read_bytes();offset=4
 assert data[:4]==b'BWV1'
 def integer():
  nonlocal offset
  n=struct.unpack_from('<i',data,offset)[0];offset+=4;return n
 def string():
  nonlocal offset
  n=integer();s=data[offset:offset+n].decode();offset+=n;return s
 n=integer();frames=integer();mesh_count=integer();nodes=[]
 for i in range(n):
  name=string();parent=integer();matrix=np.frombuffer(data,dtype='<f4',count=16,offset=offset).copy().reshape(4,4);offset+=64
  assert -1<=parent<i and np.isfinite(matrix).all();nodes.append((name,parent,matrix))
 animation=np.frombuffer(data,dtype='<f4',count=n*frames*10,offset=offset).copy().reshape(frames,n,10);offset+=n*frames*40
 assert np.isfinite(animation).all()
 if n:
  assert np.allclose(np.linalg.norm(animation[:,:,3:7],axis=2),1,atol=.001)
  assert (np.abs(animation[:,:,7:10])>.00001).all()
 meshes=[]
 for _ in range(mesh_count):
  name=string();count=integer();submeshes=integer();vertices=np.frombuffer(data,dtype=vertex_type,count=count,offset=offset).copy();offset+=count*64
  assert np.isfinite(vertices['position']).all() and np.isfinite(vertices['normal']).all()
  assert np.allclose(vertices['weights'].sum(axis=1),1,atol=.001)
  if n:assert (vertices['bones']>=0).all() and (vertices['bones']<n).all()
  faces=[]
  for _ in range(submeshes):
   material=integer();length=integer();triangles=np.frombuffer(data,dtype='<i4',count=length,offset=offset).copy();offset+=length*4
   assert length%3==0 and (triangles>=0).all() and (triangles<count).all();faces.append((material,triangles))
  meshes.append((name,vertices,faces))
 assert offset==len(data)
 return nodes,animation,meshes

report={}
for directory in sorted(p for p in assets.iterdir() if p.is_dir()):
 definition=json.loads((directory/'Definition.json').read_text());nodes,frames,view=parse(directory/'View.bytes');_,_,world=parse(directory/'World.bytes')
 points=world[0][1]['position'];front=points[:,2].max();tip=points[points[:,2]>front-.008].mean(axis=0)
 definition['worldMuzzle']=tip.tolist();definition['weaponMesh']=world[0][0];(directory/'Definition.json').write_text(json.dumps(definition,indent=2),encoding='utf-8')
 for name in ['idle','shoot','reload1','reload2','draw','attack','heal']:
  first,last=definition[name]
  if last:assert definition['firstFrame']<=first<=last<definition['firstFrame']+len(frames)
 for surface in definition['materials']:
  for key in ['base','normal','metallic']:
   if surface[key]:assert (project/'Assets/Resources'/Path(surface[key]+'.png')).is_file(),surface
 report[directory.name]={'bones':len(nodes),'frames':len(frames),'vertices':sum(len(m[1]) for m in view),'triangles':sum(len(t)//3 for m in view for _,t in m[2]),'world_vertices':len(points),'world_muzzle':definition['worldMuzzle']}

for path in [assets,*assets.rglob('*'),*(project/'Assets/Scripts').glob('Burner*.cs')]:
 if path.suffix=='.meta':continue
 meta=Path(str(path)+'.meta')
 if meta.exists():continue
 guid=uuid.uuid4().hex
 if path.is_dir():text=f'fileFormatVersion: 2\nguid: {guid}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n'
 elif path.suffix=='.png':
  text=normal_meta if '_normal' in path.stem else color_meta
  text=re.sub(r'guid: [0-9a-f]+','guid: '+guid,text,count=1)
  if '_metallic' in path.stem:text=text.replace('sRGBTexture: 1','sRGBTexture: 0')
 elif path.suffix=='.cs':text=f'fileFormatVersion: 2\nguid: {guid}\nMonoImporter:\n  externalObjects: {{}}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {{instanceID: 0}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n'
 else:text=f'fileFormatVersion: 2\nguid: {guid}\nTextScriptImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n'
 meta.write_text(text,encoding='utf-8')
(root/'asset_validation.json').write_text(json.dumps(report,indent=2))
print('BURNER_ASSET_VALIDATION_PASS',json.dumps(report))

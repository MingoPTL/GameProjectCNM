from pathlib import Path
import json,struct,hashlib,io,argparse
import numpy as np
from PIL import Image
ap=argparse.ArgumentParser();ap.add_argument('source');args=ap.parse_args()
out=Path('Assets/Art/SpiderBoss');out.mkdir(parents=True,exist_ok=True)
b=Path(args.source).read_bytes();n=struct.unpack_from('<I',b,12)[0];j=json.loads(b[20:20+n]);buf=b[n+28:]
def acc(i):
 a=j['accessors'][i];v=j['bufferViews'][a['bufferView']];return np.frombuffer(buf,dtype={5126:'<f4',5125:'<u4'}[a['componentType']],count=a['count']*{'VEC3':3,'VEC2':2,'SCALAR':1}[a['type']],offset=v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(a['count'],-1)
p=acc(0);p=np.stack([-p[:,0],-p[:,2],p[:,1]],1);p-=np.array([(p[:,0].min()+p[:,0].max())/2,p[:,1].min(),(p[:,2].min()+p[:,2].max())/2]);p*=4/p[:,1].max()
norm=acc(1);norm=np.stack([-norm[:,0],-norm[:,2],norm[:,1]],1);uv=acc(2).copy();uv[:,1]=1-uv[:,1];tri=acc(3).reshape(-1,3)[:,[0,2,1]]
# Unity normal map importer handles conversion from the original tangent-space map.
for name,idx in [('Albedo',1),('Normal',0)]:
 v=j['bufferViews'][j['images'][idx]['bufferView']];(out/(name+'.png')).write_bytes(buf[v['byteOffset']:v['byteOffset']+v['byteLength']])
# Restrained emission only where the supplied albedo is green, never over the whole body.
im=np.array(Image.open(out/'Albedo.png').convert('RGB'));a=im.astype(float)/255;green=np.clip((a[:,:,1]-np.maximum(a[:,:,0],a[:,:,2])*.95)*3,0,1);e=(a*green[:,:,None]*255).astype('uint8');Image.fromarray(e).save(out/'Emission.png')
v=j['bufferViews'][j['images'][2]['bufferView']];mr=np.array(Image.open(io.BytesIO(buf[v['byteOffset']:v['byteOffset']+v['byteLength']])).convert('RGB'));metal=np.zeros((*mr.shape[:2],4),np.uint8);metal[:,:,0]=(mr[:,:,2]*.08).astype('uint8');metal[:,:,3]=((255-mr[:,:,1])*.55).astype('uint8');Image.fromarray(metal).save(out/'MetallicSmoothness.png')
names=['Root','Thorax','Abdomen','SpiderHead','MandibleL','MandibleR','RemnantSpine','RemnantNeck','RemnantSkull','RemnantUpperArm','RemnantForearm','RemnantHand']
parents=[-1,0,1,1,3,3,2,6,7,6,9,10]
joints=[[0,0,0],[0,2.4,0],[0,2.85,-.3],[0,2.28,.65],[-.3,2.15,.88],[.3,2.15,.88],[-.32,3.2,-.1],[-.62,3.62,.12],[-.7,3.85,.18],[-.85,3.2,.25],[-1.25,2.55,.8],[-1.5,2.1,1.12]]
legs=[
 [[-.55,2.45,.48],[-.95,2.65,1.02],[-1.48,2.55,1.65],[-.82,.07,1.76]],
 [[.5,2.55,.5],[.9,3.1,1.02],[1.32,2.58,1.5],[1.03,.07,1.72]],
 [[-.6,2.5,.03],[-1.22,2.68,-.02],[-1.9,2.25,-.12],[-1.7,.035,-.17]],
 [[.55,2.45,-.08],[1.35,2.5,-.2],[2,2.12,-.33],[1.72,.03,-.45]],
 [[-.42,2.35,-.55],[-.67,2.45,-1.12],[-.96,2.1,-1.6],[-.66,.035,-1.48]],
 [[.38,2.3,-.56],[.52,2.45,-.98],[.72,2.22,-1.32],[.72,2.12,-1.42]]]
for i,chain in enumerate(legs):
 if i<5:
  foot=np.array(chain[3]);near=(np.linalg.norm(p[:,[0,2]]-foot[[0,2]],axis=1)<.45)&(p[:,1]<.4)
  q=p[near];chain[3]=q[q[:,1]<q[:,1].min()+.035].mean(0).tolist()
 start=len(joints)
 for k,pt in enumerate(chain):names.append(['FrontL','FrontR','MiddleL','MiddleR','RearL','RearR'][i]+'_'+['Coxa','Femur','Tibia','Tip'][k]);parents.append(1 if k==0 else start+k-1);joints.append(pt)
J=np.array(joints)
(out/'Rig.json').write_text(json.dumps(dict(names=names,parents=parents,joints=[dict(x=x,y=y,z=z) for x,y,z in joints],sourceSha256=hashlib.sha256(b).hexdigest(),sourceTriangles=len(tri),supportLegs=[True,True,True,True,True,False]),indent=2))
def seg(q,a,b):
 v=b-a;t=np.clip(((q-a)*v).sum(1)/(v*v).sum(),0,1);return np.linalg.norm(q-(a+t[:,None]*v),axis=1),t

def skin(q):
 N=len(q);ids=np.zeros((N,4),np.int32);w=np.zeros((N,4),np.float32)
 # Competing anatomical envelopes, then smooth only within the selected chain.
 score=np.full(N,1e5);first=np.ones(N,np.int32);second=first.copy();blend=np.zeros(N)
 def offer(d,i,k,t):
  nonlocal score,first,second,blend
  m=d<score;score[m]=d[m];first[m]=i;second[m]=k;blend[m]=t[m] if np.ndim(t) else t
 ell=np.sqrt((q[:,0]/.79)**2+((q[:,1]-2.92)/.95)**2+((q[:,2]+.1)/1.05)**2)
 offer(ell,1,2,np.clip((q[:,1]-2.45)/.8,0,1))
 head=np.linalg.norm((q-[0,2.2,.7])/[.58,.55,.6],axis=1);offer(head,3,3,0)
 # Hanging green strands remain attached to the mouth/body, away from supporting legs.
 slime=(abs(q[:,0])<.7)&(q[:,1]<2.15)&(q[:,2]>-.8)&(q[:,2]<1.3)
 offer(np.where(slime,.05,1e5),3,3,0)
 jaw=(q[:,2]>.82)&(q[:,1]<2.3)&(q[:,1]>1.85)&(abs(q[:,0])>.16)&(abs(q[:,0])<.5)
 offer(np.where(jaw&(q[:,0]<0),.01,1e5),3,4,.65)
 offer(np.where(jaw&(q[:,0]>0),.01,1e5),3,5,.65)
 for i,k,r in [(6,7,.37),(7,8,.33),(9,10,.24),(10,11,.22)]:
  d,t=seg(q,J[i],J[k]);offer(d/r,i,k,np.clip((t-.65)/.35,0,1))
 for l in range(6):
  start=12+l*4
  for k in range(3):
   i=start+k;d,t=seg(q,J[i],J[i+1]);s=d/[.27,.30,.26][k]
   # Keep belly/vines bound to axial joints; only blend each leg into its own socket.
   s=np.where(ell<.88,s+2,s)
   if k==0:
    offer(s,1,i,np.clip(t*2,0,1))
   else:
    offer(s,i-1,i,np.clip(t/.20,0,1))
 ids[:,0]=first;ids[:,1]=second;w[:,0]=1-blend;w[:,1]=blend
 return ids,w
for lod,cell in [(0,.024),(1,.055)]:
 spatial=np.floor(p/cell).astype(np.int32);keys=np.column_stack([spatial,np.floor(uv*32).astype(np.int32)]);_,rev=np.unique(keys,axis=0,return_inverse=True);count=np.bincount(rev);nv=len(count)
 def avg(a):return np.column_stack([np.bincount(rev,weights=a[:,i])/count for i in range(a.shape[1])]).astype('<f4')
 _,sprev=np.unique(spatial,axis=0,return_inverse=True);spcount=np.bincount(sprev);spavg=np.column_stack([np.bincount(sprev,weights=p[:,k])/spcount for k in range(3)]);pp=avg(spavg[sprev]);nn=avg(norm);nn/=np.maximum(np.linalg.norm(nn,axis=1)[:,None],1e-9);tt=avg(uv);tr=rev[tri];tr=tr[(tr[:,0]!=tr[:,1])&(tr[:,1]!=tr[:,2])&(tr[:,2]!=tr[:,0])];tr=np.unique(tr,axis=0).astype('<i4');ids,w=skin(pp)
 # Diffuse envelope transitions along mesh edges, not through empty space between limbs.
 dense=np.zeros((nv,36),np.float32)
 for k in range(4):np.add.at(dense,(np.arange(nv),ids[:,k]),w[:,k])
 edges=np.concatenate([tr[:,[0,1]],tr[:,[1,2]],tr[:,[2,0]]]);edges=np.concatenate([edges,edges[:,::-1]])
 deg=np.bincount(edges[:,0],minlength=nv);safe=np.maximum(deg,1)
 for iteration in range(5):
  smooth=np.column_stack([np.bincount(edges[:,0],weights=dense[edges[:,1],bone],minlength=nv)/safe for bone in range(36)]).astype(np.float32)
  dense=np.where((deg>0)[:,None],dense*.55+smooth*.45,dense)
 ids=np.argsort(-dense,axis=1)[:,:4].astype('<i4');w=np.take_along_axis(dense,ids,axis=1);w/=w.sum(1)[:,None]
 with open(out/f'MeshLOD{lod}.bytes','wb') as f:
  f.write(struct.pack('<4sii',b'SPR1',nv,len(tr)*3))
  for a in [pp,nn,tt,ids.astype('<i4'),w.astype('<f4'),tr]:f.write(a.tobytes())
 print('LOD',lod,'vertices',nv,'triangles',len(tr),'bone counts',np.bincount(ids[:,0],minlength=36).tolist())

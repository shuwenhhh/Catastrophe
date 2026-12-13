import bpy, json, numpy as np
from mathutils import Matrix
BASE='/Users/shuwen/Desktop/CatChaosUnity'
bpy.ops.wm.open_mainfile(filepath=BASE+'/ArtSource/SmoothKitten3D_HighTuck_B.blend')
mesh=next(o for o in bpy.data.objects if o.type=='MESH')
edges=np.array([e.vertices[:] for e in mesh.data.edges]);rest=np.array([v.co[:] for v in mesh.data.vertices])
length=np.linalg.norm(rest[edges[:,0]]-rest[edges[:,1]],axis=1)
report={}
for frame in (1,20,59,109):
 bpy.context.scene.frame_set(frame);bpy.context.view_layer.update()
 evaluated=mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())
 data=evaluated.to_mesh();vs=np.array([v.co[:] for v in data.vertices]);evaluated.to_mesh_clear()
 ratios=np.linalg.norm(vs[edges[:,0]]-vs[edges[:,1]],axis=1)/np.maximum(length,1e-5)
 worst=[]
 for e in np.argsort(ratios)[-12:]:
  a,b=edges[e];v=mesh.data.vertices[int(a)]
  worst.append({'ratio':float(ratios[e]),'edge_length':float(length[e]),'position':rest[a].tolist(),'weights':{mesh.vertex_groups[g.group].name:round(g.weight,3) for g in v.groups if g.weight>.01}})
 report[str(frame)]={'p95':float(np.percentile(ratios,95)),'p99':float(np.percentile(ratios,99)),'worst':worst}
with open(BASE+'/catastrophe/Validation/HighTuckJump/skin-audit.json','w') as f:json.dump(report,f,indent=2)
print(json.dumps(report,indent=2))

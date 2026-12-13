import bpy, json, os
from mathutils import Matrix
BASE='/Users/shuwen/Desktop/CatChaosUnity'
bpy.ops.wm.open_mainfile(filepath=BASE+'/ArtSource/SmoothKitten3D_RumpRepair.blend')
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE')
mesh=next(o for o in bpy.data.objects if o.type=='MESH')
arm.animation_data.action=None
for p in arm.pose.bones:p.matrix_basis=Matrix.Identity(4)
bpy.context.view_layer.update()
report={'source':bpy.data.filepath,'armature':arm.name,'mesh':mesh.name,
 'mesh_transform':str(mesh.matrix_world),'armature_transform':str(arm.matrix_world),
 'vertices':len(mesh.data.vertices),'dimensions':list(mesh.dimensions),
 'bounds':[list(v) for v in mesh.bound_box],
 'materials':[m.name for m in mesh.data.materials],
 'uv_layers':[l.name for l in mesh.data.uv_layers],
 'actions':[(a.name,a.frame_range[:]) for a in bpy.data.actions],
 'bones':[{'name':b.name,'parent':b.parent.name if b.parent else None,'head':list(b.head_local),'tail':list(b.tail_local),'length':b.length} for b in arm.data.bones],
 'groups':{g.name:sum(1 for v in mesh.data.vertices if any(w.group==g.index and w.weight>.1 for w in v.groups)) for g in mesh.vertex_groups}}
out=BASE+'/catastrophe/Validation/NaturalJump';os.makedirs(out,exist_ok=True)
with open(out+'/source-audit.json','w') as f:json.dump(report,f,indent=2)
print(json.dumps(report,indent=2))
for z in (-.42,-.38,-.33,-.28,-.22):
    print('SLICE',z)
    for name in ['Back_R_Upper','Back_R_Lower','Back_L_Upper','Back_L_Lower']:
        g=mesh.vertex_groups[name].index
        vs=[v.co for v in mesh.data.vertices if abs(v.co.z-z)<.01 and any(w.group==g and w.weight>.5 for w in v.groups)]
        if vs:print(name,len(vs),'center',tuple(sum(v[i] for v in vs)/len(vs) for i in range(3)), 'x', min(v.x for v in vs),max(v.x for v in vs),'y',min(v.y for v in vs),max(v.y for v in vs))

"""Repair only the UV-corrupt tail-removal cap; preserve source, rig and curl."""
import bpy, bmesh, os, json, numpy as np
from mathutils import Matrix
BASE='/Users/shuwen/Desktop/CatChaosUnity'
bpy.ops.wm.open_mainfile(filepath=BASE+'/ArtSource/SmoothKitten3D_FixedCurl.blend')
mesh=next(o for o in bpy.data.objects if o.type=='MESH')
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE')
arm.animation_data.action=None
for p in arm.pose.bones:p.matrix_basis=Matrix.Identity(4)
bm=bmesh.new();bm.from_mesh(mesh.data)
caps=[f for f in bm.faces if len(f.verts)>50 and .245<f.calc_center_median().y<.26 and f.material_index==0]
assert len(caps)==1, 'Unexpected cap topology; inspect before changing'
cap=caps[0]
report={'source':bpy.data.filepath,'vertices_before':len(bm.verts),'cap_vertices':len(cap.verts),'cap_area':cap.calc_area(),
        'reason':'139-sided concave tail-removal cap is missing after FBX import; explicit triangulation closes the gap.'}
# This cap belongs to the solid charcoal rump/tail, not the atlas islands.
# Keep the identical rim, vertex skin weights, silhouette and surrounding UVs.
# Use a real dark-coat atlas sample near the rim, matching the body material.
uv=bm.loops.layers.uv.active
image=next(n.image for n in mesh.data.materials[0].node_tree.nodes if n.type=='TEX_IMAGE' and 'BaseColor' in n.image.filepath)
pixels=np.array(image.pixels[:]).reshape(image.size[1],image.size[0],4)
samples=[]
for v in cap.verts:
    for f in v.link_faces:
        if f==cap:continue
        for loop in f.loops:
            u,w=loop[uv].uv
            rgb=pixels[min(image.size[1]-1,int(w*image.size[1])),min(image.size[0]-1,int(u*image.size[0])),:3]
            lum=float(rgb.mean())
            if .02<lum<.22:samples.append((lum,(float(u),float(w))))
assert samples,'No local dark-coat sample found'
samples.sort();coat_uv=samples[len(samples)//2][1]
cap.material_index=0
for loop in cap.loops:loop[uv].uv=coat_uv
repaired=bmesh.ops.triangulate(bm,faces=caps,quad_method='BEAUTY',ngon_method='BEAUTY')['faces']
for f in repaired:f.material_index=0;f.smooth=True
bm.to_mesh(mesh.data);bm.free();mesh.data.update()
report['cap_triangles']=len(repaired);report['vertices_after']=len(mesh.data.vertices)
assert report['vertices_before']==report['vertices_after']
folder=BASE+'/catastrophe/Assets/Art/SmoothKitten3D/RumpRepair';os.makedirs(folder,exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=BASE+'/ArtSource/SmoothKitten3D_RumpRepair.blend')
bpy.ops.object.select_all(action='DESELECT');mesh.select_set(True);arm.select_set(True);bpy.context.view_layer.objects.active=arm
bpy.ops.export_scene.fbx(filepath=folder+'/SmoothKitten3D_RumpRepair.fbx',use_selection=True,object_types={'ARMATURE','MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',add_leaf_bones=False,use_armature_deform_only=True,bake_anim=False,path_mode='AUTO')
reportdir=BASE+'/catastrophe/Validation/RumpRepair';os.makedirs(reportdir,exist_ok=True)
with open(reportdir+'/source-repair.json','w') as f:json.dump(report,f,indent=2)
print('RUMP_REPAIR',json.dumps(report))

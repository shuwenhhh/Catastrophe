import bpy, bmesh, json
from mathutils import Matrix
bpy.ops.wm.open_mainfile(filepath='/Users/shuwen/Desktop/CatChaosUnity/ArtSource/SmoothKitten3D_FixedCurl.blend')
for ob in bpy.data.objects:
    if ob.type!='MESH': continue
    bm=bmesh.new();bm.from_mesh(ob.data)
    boundary=[e for e in bm.edges if e.is_boundary]
    tailfaces=[f for f in bm.faces if len(f.verts)>4]
    print('RUMP_INSPECT',ob.name,'verts',len(bm.verts),'faces',len(bm.faces),'boundary',len(boundary),'materials',[m.name for m in ob.data.materials])
    print('BOUNDS',[(min(v.co[i] for v in bm.verts),max(v.co[i] for v in bm.verts)) for i in range(3)])
    uv=bm.loops.layers.uv.active
    for f in tailfaces:
        if len(f.verts)>50:
            print('CAP',len(f.verts),'uvs',list(set(tuple(l[uv].uv) for l in f.loops))[:10],'area',f.calc_area(),'bounds',[(min(v.co[i] for v in f.verts),max(v.co[i] for v in f.verts)) for i in range(3)])
    print('NGONS',[(len(f.verts),tuple(f.calc_center_median()),tuple(f.normal),f.material_index) for f in tailfaces])
    for m in ob.data.materials:
        print('MAT',m.name,[(n.name,n.image.filepath if n.image else '') for n in m.node_tree.nodes if n.type=='TEX_IMAGE'] if m.use_nodes else '')
    bm.free()

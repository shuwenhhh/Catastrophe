"""Author A step-up or B high tuck on the approved kitten; --high-tuck selects B."""
import bpy, math, os, json, sys
from mathutils import Matrix, Vector, Quaternion
BASE='/Users/shuwen/Desktop/CatChaosUnity'
HIGH_TUCK='--high-tuck' in sys.argv
VARIANT='HighTuckJump' if HIGH_TUCK else 'NaturalJump'
CLIP='Cat_Jump_HighTuck_B' if HIGH_TUCK else 'Cat_Jump_Natural_A'
OUT=BASE+'/catastrophe/Assets/Art/SmoothKitten3D/'+VARIANT
os.makedirs(OUT,exist_ok=True)
REPORT=BASE+'/catastrophe/Validation/'+VARIANT
os.makedirs(REPORT,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=BASE+'/ArtSource/SmoothKitten3D_RumpRepair.blend')
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE')
mesh=next(o for o in bpy.data.objects if o.type=='MESH')
arm.animation_data.action=None
for p in arm.pose.bones:p.matrix_basis=Matrix.Identity(4)
original=[v.co.copy() for v in mesh.data.vertices]

def smooth(t):
    t=max(0,min(1,t));return t*t*t*(t*(t*6-15)+10)

# Independent hind paws keep toe pads level while the knees bend.
bpy.context.view_layer.objects.active=arm
bpy.ops.object.mode_set(mode='EDIT')
for side in ('R','L'):
    lower=arm.data.edit_bones['Back_'+side+'_Lower']
    paw=arm.data.edit_bones.new('Back_'+side+'_Paw')
    paw.head=lower.tail+Vector((0,0,.025))
    paw.tail=paw.head+Vector((0,-.050,-.012))
    paw.parent=lower;paw.use_connect=False
# The existing curl is retained exactly; align its three deform bones to it.
points=[Vector((-.04,.235,-.085)),Vector((-.04,.53,-.015)),Vector((-.04,.50,.34)),Vector((-.04,.28,.19))]
def tail_curve(t):return (1-t)**3*points[0]+3*(1-t)**2*t*points[1]+3*(1-t)*t*t*points[2]+t**3*points[3]
for i in range(3):
    bone=arm.data.edit_bones[f'Tail_0{i+1}']
    bone.head=tail_curve(i/3);bone.tail=tail_curve((i+1)/3);bone.roll=0
bpy.ops.object.mode_set(mode='OBJECT')
for side in ('R','L'):
    lower=mesh.vertex_groups['Back_'+side+'_Lower']
    upper=mesh.vertex_groups['Back_'+side+'_Upper']
    paw=mesh.vertex_groups.new(name='Back_'+side+'_Paw')
    for v in mesh.data.vertices:
        weight=next((g.weight for g in v.groups if g.group==lower.index),0)
        upper_weight=next((g.weight for g in v.groups if g.group==upper.index),0) if HIGH_TUCK else 0
        amount=smooth(((-.342 if HIGH_TUCK else -.392)-v.co.z)/(.045 if HIGH_TUCK else .035))
        if weight*amount>.00001:
            lower.add([v.index],weight*(1-amount),'REPLACE')
            if HIGH_TUCK:upper.add([v.index],upper_weight*(1-amount),'REPLACE')
            paw.add([v.index],(weight+upper_weight)*amount,'REPLACE')
tail_vertices=set(v for p in mesh.data.polygons if p.material_index==1 for v in p.vertices)
centers=[tail_curve(i/64) for i in range(65)]
for idx in tail_vertices:
    v=mesh.data.vertices[idx]
    t=min(range(65),key=lambda i:(v.co-centers[i]).length_squared)/64
    for group in mesh.vertex_groups:group.remove([idx])
    # Smooth, overlapping influences; the base remains welded to the rump visually.
    a=smooth((t-.04)/.26);b=smooth((t-.30)/.34);c=smooth((t-.64)/.32)
    weights={'Root':1-a,'Tail_01':a*(1-b),'Tail_02':a*b*(1-c),'Tail_03':a*b*c}
    for name,w in weights.items():
        if w>0:mesh.vertex_groups[name].add([idx],w,'REPLACE')

if HIGH_TUCK:
    # The source weights have abrupt bands at the shoulder and hock. Diffuse
    # influences over connected surface edges so a deep bend keeps a soft
    # outline. Geometry, UVs, face and tail are preserved. Four influences
    # match the game's skinning budget, avoiding an import-time truncation.
    import numpy as np
    n=len(mesh.data.vertices);groups=list(mesh.vertex_groups)
    weights=np.zeros((n,len(groups)),dtype=np.float64)
    for v in mesh.data.vertices:
        for g in v.groups:weights[v.index,g.group]=g.weight
        # Keep the abdominal bridge with the torso. The legacy scan's broad
        # leg groups cross the belly, pulling inverted folds between legs.
        for prefix,centre,torso in [('Front_',-.26,'Spine'),('Back_',.15,'Root')]:
            support=smooth((.175-abs(v.co.y-centre))/.075)*smooth((-.14-v.co.z)/.105)
            for g in groups:
                if g.name.startswith(prefix):
                    removed=weights[v.index,g.index]*(1-support)
                    weights[v.index,g.index]-=removed
                    weights[v.index,mesh.vertex_groups[torso].index]+=removed
    from mathutils.kdtree import KDTree
    tree=KDTree(n)
    for v in mesh.data.vertices:tree.insert(v.co,v.index)
    tree.balance()
    connections={tuple(sorted(e.vertices[:])) for e in mesh.data.edges}
    # Imported UV islands can have separate near-coincident vertices. Connect
    # those for weight diffusion only; keep the authored topology/UVs intact.
    for v in mesh.data.vertices:
        if v.index in tail_vertices:continue
        for _,j,distance in tree.find_n(v.co,9):
            if j!=v.index and distance<.009 and j not in tail_vertices:
                connections.add(tuple(sorted((v.index,j))))
    edges=np.array(sorted(connections),dtype=np.int32)
    a,b=edges[:,0],edges[:,1]
    degree=np.bincount(edges.ravel(),minlength=n).clip(1)[:,None]
    strength=np.array([.62*smooth((-.12-v.co.z)/.08) if v.index not in tail_vertices else 0 for v in mesh.data.vertices])[:,None]
    for _ in range(20):
        neighbours=np.zeros_like(weights)
        np.add.at(neighbours,a,weights[b]);np.add.at(neighbours,b,weights[a])
        weights=weights*(1-strength)+neighbours/degree*strength
    for v in mesh.data.vertices:
        if strength[v.index,0]==0:continue
        row=weights[v.index];keep=np.argsort(row)[-4:];total=row[keep].sum()
        for index in [g.group for g in v.groups]:groups[index].remove([v.index])
        for j in keep:
            if row[j]>.00001:groups[j].add([v.index],float(row[j]/total),'REPLACE')

action=bpy.data.actions.new(CLIP);action.use_fake_user=True
action.use_frame_range=True;action.frame_start=1;action.frame_end=121
arm.animation_data.action=action
# phase, hip drop, pitch, front forward/lift, hind forward/lift, front toe curl, tail
# World translation belongs to Unity. Only the compression/extension is local.
poses=[
 (0,     0,    0,    0,     0,    0,     0,    0,   0),
 (.09, -.040,  2,   .005,   0,   .002,   0,    0,  -2),
 (.17, -.058, -1,   .008,  .008, .004,   0,    6,  -4),
 (.24, -.008,-11,  -.030,  .105, .010,  .005,  30,  -1),
 (.35,  0,   -9,   .006,  .140, .050,  .055,  38,   4),
 (.50,  0,   -3,  -.004,  .135, .050,  .075,  30,   7),
 (.65,  0,    3,  -.080,  .075, .030,  .065,   8,   4),
 (.78,  0,    2,  -.030,  .003, .020,  .048,   0,   1),
 (.84, -.026,  3,  -.018,  0,   .005,  .024,   0,  -2),
 (.90, -.048,  0,  -.006,  0,   0,      0,    0,  -4),
 (.96, -.010, -1,   0,     0,   0,      0,    0,  -1),
 (1,    0,    0,    0,     0,   0,      0,    0,   0)]
if HIGH_TUCK:
    # Negative Y is forward. Fold the hind feet beneath the belly, rather than
    # trailing behind the pelvis. Forepaws open before hind paws on approach.
    poses=[
      (0,     0,     0,      0,     0,      0,     0,     0,   0),
      (.08, -.052,   2,     .004,   0,     .001,   0,     0,  -3),
      (.16, -.082,   0,     .006,  .004,   .002,   0,     4,  -6),
      (.24, -.006, -18,    -.024,  .128,   .012,  .006,  34,  -3),
      (.34,  0,    -14,     .016,  .174,  -.058,  .128,  48,   4),
      (.48,  0,     -7,     .020,  .180,  -.082,  .155,  44,   7),
      (.58,  0,     -2,    -.015,  .152,  -.072,  .145,  28,   6),
      (.69,  0,      3,    -.086,  .070,  -.030,  .110,   6,   3),
      (.78,  0,      3,    -.036,  .003,  -.012,  .062,   0,   0),
      (.84, -.040,   3,    -.018,   0,    -.006,  .030,   0,  -4),
      (.90, -.062,   0,    -.005,   0,      0,     0,     0,  -6),
      (.96, -.012,  -1,      0,     0,      0,     0,     0,  -2),
      (1,    0,      0,      0,     0,      0,     0,     0,   0)]

def values(phase):
    a,b=next(((a,b) for a,b in zip(poses,poses[1:]) if a[0]<=phase<=b[0]),(poses[-2],poses[-1]))
    t=smooth((phase-a[0])/(b[0]-a[0]))
    return [a[i]+(b[i]-a[i])*t for i in range(1,len(a))]

def world_rotation(name,degrees):
    p=arm.pose.bones[name];rest=p.bone
    inherited=p.parent.matrix@p.parent.bone.matrix_local.inverted()@rest.matrix_local if p.parent else rest.matrix_local.copy()
    head=inherited.translation.copy()
    p.matrix=Matrix.Translation(head)@Matrix.Rotation(math.radians(degrees),4,'X')@Matrix.Translation(-head)@inherited
    bpy.context.view_layer.update()

def segment(name,head,tail):
    rest=arm.data.bones[name]
    q=(rest.tail_local-rest.head_local).rotation_difference(tail-head)
    arm.pose.bones[name].matrix=Matrix.Translation(head)@q.to_matrix().to_4x4()@rest.matrix_local.to_3x3().to_4x4()
    bpy.context.view_layer.update()

def limb(prefix,target,pole,toe_angle):
    upper,lower=(arm.data.bones[prefix+s] for s in ('_Upper','_Lower'))
    parent=arm.pose.bones[prefix+'_Upper'].parent
    root=parent.matrix@parent.bone.matrix_local.inverted()@upper.head_local
    delta=target-root;d=max(abs(upper.length-lower.length)+.0001,min(delta.length,upper.length+lower.length-.0001))
    direction=delta.normalized();target=root+direction*d
    along=(upper.length**2-lower.length**2+d*d)/(2*d)
    bend=(pole-direction*pole.dot(direction)).normalized()
    elbow=root+direction*along+bend*math.sqrt(max(0,upper.length**2-along**2))
    segment(prefix+'_Upper',root,elbow);segment(prefix+'_Lower',elbow,target)
    paw=arm.pose.bones[prefix+'_Paw']
    head=target+(paw.bone.head_local-lower.tail_local)
    direction=paw.bone.tail_local-paw.bone.head_local
    direction=Matrix.Rotation(math.radians(toe_angle),3,'X')@direction
    segment(paw.name,head,head+direction)

def hind_limb(side,forward,height,toe_angle):
    # The legacy hind bones sit outside the actual scanned legs. Keep those
    # bind transforms (and the existing walk clips) intact, but solve the jump
    # around each leg's measured anatomical centres instead of that offset axis.
    x,y=(-.200,.155) if side=='R' else (.065,.120)
    a=Vector((x,y+.025,-.190));b=Vector((x,y+.060,-.310));c=Vector((x,y,-.414))
    root_delta=arm.pose.bones['Root'].matrix@arm.data.bones['Root'].matrix_local.inverted()
    start=root_delta@a;target=c+Vector((0,forward,height))
    l1=(b-a).length;l2=(c-b).length;delta=target-start
    d=max(abs(l1-l2)+.0001,min(delta.length,l1+l2-.0001));direction=delta.normalized()
    target=start+direction*d;along=(l1*l1-l2*l2+d*d)/(2*d)
    pole=Vector((0,1,0));bend=(pole-direction*pole.dot(direction)).normalized()
    joint=start+direction*along+bend*math.sqrt(max(0,l1*l1-along*along))
    def deform(name,oldhead,oldtail,newhead,newtail):
        q=(oldtail-oldhead).rotation_difference(newtail-newhead)
        arm.pose.bones[name].matrix=Matrix.Translation(newhead)@q.to_matrix().to_4x4()@Matrix.Translation(-oldhead)@arm.data.bones[name].matrix_local
        bpy.context.view_layer.update()
    prefix='Back_'+side
    deform(prefix+'_Upper',a,b,start,joint)
    deform(prefix+'_Lower',b,c,joint,target)
    pawhead=c+Vector((0,0,.015));toe=Vector((0,-.05,-.012))
    posedtoe=Matrix.Rotation(math.radians(toe_angle),3,'X')@toe
    deform(prefix+'_Paw',pawhead,pawhead+toe,target+Vector((0,0,.015)),target+Vector((0,0,.015))+posedtoe)

for frame in range(1,122):
    bpy.context.scene.frame_set(frame)
    for p in arm.pose.bones:p.rotation_mode='QUATERNION';p.matrix_basis=Matrix.Identity(4)
    phase=(frame-1)/120
    drop,pitch,front_f,front_h,back_f,back_h,curl,tail=values(phase)
    root=arm.pose.bones['Root'];pivot=root.bone.head_local.copy()
    root.matrix=Matrix.Translation((0,0,drop))@Matrix.Translation(pivot)@Matrix.Rotation(math.radians(pitch),4,'X')@Matrix.Translation(-pivot)@root.bone.matrix_local
    bpy.context.view_layer.update()
    # Spine and head overlap the hip motion, keeping the gaze on the destination.
    world_rotation('Spine',(-2.6 if HIGH_TUCK else -1.8)*math.sin(math.pi*phase)**2)
    world_rotation('Head',-pitch*.72)
    activity=smooth(phase/.09)*smooth((1-phase)/.05)
    for side in ('R','L'):
        # Tiny phase overlap reads as a living animal without turning into a run.
        offset=.004*math.sin(math.pi*max(0,(phase-.24)/.54)) if .24<phase<.78 and side=='L' else 0
        for prefix,forward,height,pole,toes in (
            ('Front_'+side,front_f,front_h+offset,Vector((0,1,0)),curl),
            ('Back_'+side,back_f,back_h-offset,Vector((0,1,0)),curl*.20)):
            if prefix.startswith('Back'):
                hind_limb(side,forward,height,toes)
            else:
                target=arm.data.bones[prefix+'_Lower'].tail_local+Vector((0,forward,height))
                limb(prefix,target,pole,toes)
            for suffix in ('_Upper','_Lower','_Paw'):
                p=arm.pose.bones[prefix+suffix]
                p.rotation_quaternion=Quaternion().slerp(p.rotation_quaternion,activity)
                p.location*=activity
    for i in range(1,4):
        follow=values(max(0,phase-.018*i))[-1] if HIGH_TUCK else tail
        world_rotation(f'Tail_0{i}',follow*(.48 if i==1 else .26))
    # Exact neutral boundary, with no pop into the existing idle/walk actions.
    if frame in (1,121):
        for p in arm.pose.bones:p.matrix_basis=Matrix.Identity(4)
    for p in arm.pose.bones:
        for prop in ('location','rotation_quaternion','scale'):p.keyframe_insert(prop,frame=frame)
for layer in action.layers:
    for strip in layer.strips:
        for bag in strip.channelbags:
            for fc in bag.fcurves:
                for k in fc.keyframe_points:k.interpolation='LINEAR'
bpy.context.scene.render.fps=120;bpy.context.scene.frame_start=1;bpy.context.scene.frame_end=121
bpy.context.scene.frame_set(1)
assert max((v.co-original[i]).length for i,v in enumerate(mesh.data.vertices))==0
bpy.ops.wm.save_as_mainfile(filepath=BASE+'/ArtSource/SmoothKitten3D_'+('HighTuck_B' if HIGH_TUCK else 'NaturalJump_A')+'.blend')
bpy.ops.object.select_all(action='DESELECT');mesh.select_set(True);arm.select_set(True);bpy.context.view_layer.objects.active=arm
options=dict(use_selection=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,use_armature_deform_only=True,apply_scale_options='FBX_SCALE_ALL',path_mode='AUTO',use_triangles=True)
bpy.ops.export_scene.fbx(filepath=OUT+'/'+VARIANT+'Kitten.fbx',object_types={'MESH','ARMATURE'},bake_anim=False,**options)
mesh.select_set(False)
bpy.ops.export_scene.fbx(filepath=OUT+'/'+VARIANT+'Animation.fbx',object_types={'ARMATURE'},bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,**options)
with open(REPORT+'/authoring.json','w') as f:
    json.dump({'source':'SmoothKitten3D_RumpRepair.blend','vertices':len(original),'geometry_change':0,'tail_vertices_reweighted':len(tail_vertices),'action':action.name,'poses':poses},f,indent=2)
print('NATURAL_JUMP_AUTHORED',OUT)

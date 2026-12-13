"""Editable, metre-scale lifestyle props. Run with Blender --background --python.
All visible surfaces are geometry; no single-sided food or hollow undersides.
"""
import bpy, math, json, random, sys
from pathlib import Path
from mathutils import Vector

PROJECT=Path(__file__).resolve().parents[1]
OUT=PROJECT/'Assets/Art/Props/CatLifestyle/Refined'
SOURCE=PROJECT.parent/'Blender/CatLifestyleRefined'
OUT.mkdir(parents=True,exist_ok=True); SOURCE.mkdir(parents=True,exist_ok=True)
palette={}; stats={}; parts=[]
ONLY=set(sys.argv[sys.argv.index('--')+1:]) if '--' in sys.argv else set()

def mat(name,c,rough=.45,alpha=1):
    m=bpy.data.materials.new('Lifestyle_'+name);m.diffuse_color=(*c,alpha)
    m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value=(*c,alpha);p.inputs['Roughness'].default_value=rough
    palette[m.name]=dict(name=m.name,color=list(c),smoothness=1-rough,alpha=alpha)
    return m

cream=mat('IvoryGlaze',(.88,.82,.69),.24)
blue=mat('BlueGlaze',(.12,.42,.55),.22)
sage=mat('Sage',(.39,.49,.29),.55)
paper=mat('Paper',(.96,.93,.84),.88)
kraft=mat('Kraft',(.65,.43,.24),.75)
rust=mat('Terracotta',(.65,.22,.12),.65)
oak=mat('Oak',(.48,.27,.12),.37)
dark=mat('Ink',(.10,.075,.055),.68)
kibble=mat('BakedTreat',(.34,.15,.055),.75)
golden=mat('GoldenTreat',(.53,.28,.10),.7)
glass=mat('Glass',(.79,.88,.87),.16,.18)
water=mat('Water',(.29,.60,.69),.12)
grey=mat('Linen',(.43,.43,.40),.94)
pink=mat('PinkLinen',(.72,.38,.36),.87)
photo=mat('Photo',(.97,.97,.97),.66)

def reset():
    global parts
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False);parts=[]

def finish(o,name,m,smooth=True):
    o.name=name;o.data.materials.append(m)
    if o.type=='MESH':
        for p in o.data.polygons:p.use_smooth=smooth
    parts.append(o);return o

def box(name,p,s,m,b=.003):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.dimensions=s
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    mod=o.modifiers.new('Soft manufactured edges','BEVEL');mod.width=b;mod.segments=4
    bpy.ops.object.modifier_apply(modifier=mod.name);o.modifiers.new('Weighted surface normals','WEIGHTED_NORMAL')
    return finish(o,name,m)

def sphere(name,p,s,m,segments=16,rings=10):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments,ring_count=rings,location=p);o=bpy.context.object;o.scale=s
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    return finish(o,name,m)

def mesh(name,v,f,m,smooth=True):
    me=bpy.data.meshes.new(name);me.from_pydata(v,[],f);me.update();o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o)
    finish(o,name,m,smooth)
    bpy.context.view_layer.objects.active=o;o.select_set(True)
    # Explicitly recalculate outward normals for every closed hand-authored surface.
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');o.select_set(False)
    return o

def lathe(name,profile,m,n=64):
    v=[(r*math.cos(i*math.tau/n),r*math.sin(i*math.tau/n),z) for r,z in profile for i in range(n)]
    f=[]
    for j in range(len(profile)-1):
        for i in range(n):a=j*n+i;b=j*n+(i+1)%n;f.append((a,b,b+n,a+n))
    return mesh(name,v,f,m)

def cord(name,points,r,m,closed=False):
    cu=bpy.data.curves.new(name,'CURVE');cu.dimensions='3D';cu.resolution_u=2;cu.bevel_depth=r;cu.bevel_resolution=2;cu.use_fill_caps=True
    sp=cu.splines.new('POLY');sp.points.add(len(points)-1)
    for p,c in zip(sp.points,points):p.co=(*c,1)
    sp.use_cyclic_u=closed;o=bpy.data.objects.new(name,cu);bpy.context.collection.objects.link(o);return finish(o,name,m)

def circle(name,r,z,t,m):
    return cord(name,[(r*math.cos(i*math.tau/64),r*math.sin(i*math.tau/64),z) for i in range(64)],t,m,True)

def text(name,words,p,size,m):
    cu=bpy.data.curves.new(name,'FONT');cu.body=words;cu.align_x='CENTER';cu.size=size;cu.extrude=.0001;cu.resolution_u=4
    o=bpy.data.objects.new(name,cu);bpy.context.collection.objects.link(o);o.location=p;o.rotation_euler=(math.pi/2,0,0);return finish(o,name,m)

def paw(p,size,m):
    x,y,z=p
    sphere('Embossed paw pad',p,(size*.55,.0008,size*.43),m)
    for i in range(4):
        a=(-58+i*116/3)*math.pi/180
        sphere('Paw toe',(x+math.sin(a)*size*.65,y,z+math.cos(a)*size*.65),(size*.19,.0008,size*.24),m)

def export(id):
    if ONLY and id not in ONLY:return
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts:o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0]
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/(id+'.blend')))
    bpy.ops.object.convert(target='MESH')
    # Join by material so each runtime renderer is a predictable single batch.
    current=list(bpy.context.selected_objects)
    groups=[[o for o in current if o.data.materials[0]==m] for m in set(o.data.materials[0] for o in current)]
    for group in groups:
        m=group[0].data.materials[0]
        bpy.ops.object.select_all(action='DESELECT')
        for o in group:o.select_set(True)
        bpy.context.view_layer.objects.active=group[0];bpy.ops.object.join();o=bpy.context.object;o.name=m.name
        bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
        bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    bpy.ops.object.select_all(action='SELECT')
    tris=0
    for o in bpy.context.selected_objects:o.data.calc_loop_triangles();tris+=len(o.data.loop_triangles)
    stats[id]=dict(triangles=tris,materials=len(bpy.context.selected_objects))
    bpy.ops.export_scene.fbx(filepath=str(OUT/(id+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False)

def bowl(name,m):
    lathe(name,[(0,0),(.095,0),(.104,.003),(.114,.014),(.132,.048),(.133,.054),(.130,.059),(.124,.061),(.119,.058),(.117,.052),(.101,.020),(.094,.014),(0,.014)],m)
    circle('Glazed foot ring',.093,.003,.002,m)

reset();bowl('Thick ceramic food bowl',cream)
random.seed(23)
for row,r in enumerate([0,.025,.05,.075,.094]):
    count=1 if row==0 else row*7
    for i in range(count):
        a=i*math.tau/count+row*.6+random.uniform(-.13,.13);z=.022+random.random()*.008
        o=sphere('Small baked kibble',(r*math.cos(a),r*math.sin(a),z),(.009,.007,.005),kibble if i%3 else golden,10,6);o.rotation_euler.z=a
for i in range(30):
    a=random.random()*math.tau;r=.075*math.sqrt(random.random())
    sphere('Kibble upper layer',(r*math.cos(a),r*math.sin(a),.036+random.random()*.004),(.009,.007,.005),kibble if i%3 else golden,10,6)
export('CatFoodBowl')

reset();bowl('Thick blue ceramic water bowl',blue)
lathe('Water meniscus',[(0,.034),(.106,.034),(.108,.035),(.107,.036),(0,.036)],water)
circle('Fine water rim',.107,.035,.0008,water);export('WaterBowl')

reset()
# Soft gusseted pouch: a full rounded rectangular perimeter, tapered sealed top.
v=[];f=[];n=48
for z,rx,ry in [(0,.072,.044),(.008,.086,.049),(.035,.092,.050),(.15,.088,.045),(.245,.079,.026),(.283,.075,.006),(.292,.075,.006)]:
    for i in range(n):
        a=i*math.tau/n;c=math.cos(a);s=math.sin(a)
        x=rx*math.copysign(abs(c)**.4,c);y=ry*math.copysign(abs(s)**.4,s)
        y+=.0015*math.sin(a*7+z*25)*math.sin(z/.292*math.pi)
        v.append((x,y,z))
for j in range(6):
    for i in range(n):a=j*n+i;b=j*n+(i+1)%n;f.append((a,b,b+n,a+n))
f += [tuple(reversed(range(n))),tuple(range(6*n,7*n))]
mesh('Gusseted kraft food pouch',v,f,kraft)
box('Crimped top seal',(0,0,.286),(.156,.014,.015),kraft,.003)
for x in [-.067+i*.006 for i in range(23)]:box('Seal emboss',(x,-.0074,.286),(.001,.001,.009),cream,.0004)
box('Paper brand label',(0,-.048,.151),(.117,.004,.135),paper,.009)
box('Rust label footer',(0,-.051,.098),(.111,.002,.024),rust,.003)
paw((0,-.051,.179),.022,rust)
text('Food brand','PURR & CO.',(0,-.052,.142),.015,dark)
text('Food type','DAILY KIBBLE',(0,-.052,.122),.009,dark)
text('Bag weight','500 g',(0,-.053,.095),.009,paper)
for x in [-.082,.082]:cord('Folded side seam',[(x*.88,.013,0),(x,.017,.08),(x*.95,.013,.20),(x*.90,0,.285)],.0012,kraft)
export('CatFoodBag')

reset()
lathe('Glass jar with closed thick base',[(0,0),(.066,0),(.073,.004),(.076,.014),(.076,.164),(.073,.180),(.068,.188),(.068,.197),(.064,.197),(.064,.186),(.069,.173),(.070,.014),(.065,.008),(0,.008)],glass)
circle('Glass bottom rim',.071,.008,.0025,glass);circle('Glass neck rim',.067,.191,.002,glass)
lathe('Rounded oak lid',[(0,.195),(.070,.195),(.077,.199),(.079,.204),(.078,.214),(.074,.220),(0,.220)],oak)
circle('Lid seal',.069,.197,.0015,dark)
lathe('Turned lid knob',[(0,.219),(.015,.219),(.019,.226),(.019,.235),(.015,.240),(0,.242)],oak,40)
random.seed(12)
# Settle the biscuits with Blender rigid-body physics instead of drawing stacks.
# Temporary tall walls keep the pour inside the jar; none are exported.
walls=[];biscuits=[]
for i in range(20):
    a=i*math.tau/20
    bpy.ops.mesh.primitive_cube_add(size=1,location=(.074*math.cos(a),.074*math.sin(a),.55))
    o=bpy.context.object;o.dimensions=(.020,.028,1.1);o.rotation_euler.z=a
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    bpy.ops.rigidbody.object_add();o.rigid_body.type='PASSIVE';o.rigid_body.collision_shape='BOX';o.rigid_body.use_margin=True;o.rigid_body.collision_margin=.0002;walls.append(o)
bpy.ops.mesh.primitive_cube_add(size=1,location=(0,0,.003));o=bpy.context.object;o.dimensions=(.2,.2,.010)
bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
bpy.ops.rigidbody.object_add();o.rigid_body.type='PASSIVE';o.rigid_body.collision_shape='BOX';walls.append(o)
for layer in range(24):
    for i in range(6):
        a=i*math.tau/5+random.uniform(-.2,.2);r=.040 if i<5 else .004
        o=sphere('Naturally settled biscuit',(r*math.cos(a),r*math.sin(a),.035+layer*.030),(.016,.011,.0065),golden if (i+layer)%3==0 else kibble,10,6)
        o.rotation_euler=(random.uniform(-.5,.5),random.uniform(-.5,.5),random.random()*math.tau)
        bpy.context.view_layer.objects.active=o
        bpy.ops.rigidbody.object_add();o.rigid_body.collision_shape='CONVEX_HULL';o.rigid_body.mass=.004;o.rigid_body.friction=.55
        o.rigid_body.use_margin=True;o.rigid_body.collision_margin=.0002;biscuits.append(o)
world=bpy.context.scene.rigidbody_world;world.substeps_per_frame=8;world.solver_iterations=25;world.point_cache.frame_end=200
for frame in range(1,201):bpy.context.scene.frame_set(frame)
deps=bpy.context.evaluated_depsgraph_get();poses=[o.evaluated_get(deps).matrix_world.copy() for o in biscuits]
for o,pose in zip(biscuits,poses):
    bpy.context.view_layer.objects.active=o;bpy.ops.rigidbody.object_remove();o.matrix_world=pose
for o in walls:bpy.data.objects.remove(o,do_unlink=True)
bpy.context.scene.frame_set(1)
box('Cream jar label',(0,-.077,.105),(.083,.002,.056),paper,.007)
text('Jar text','TREATS',(0,-.079,.108),.013,dark)
paw((0,-.079,.092),.009,rust)
export('TreatJar')

reset()
box('Sage rounded tissue cover',(0,0,.061),(.245,.139,.118),sage,.013)
box('Oak inset base',(0,0,.008),(.239,.134,.016),oak,.005)
box('Lid seam',(0,0,.117),(.237,.133,.002),cream,.001)
box('Rounded inset tissue slot',(0,0,.121),(.128,.027,.003),dark,.012)
# True paper thickness, gently ruffled fan; base emerges from slot, no mirrored normals.
v=[];f=[];nx=20;ny=16
for j in range(ny+1):
    t=j/ny
    for i in range(nx+1):
        u=i/nx-.5;x=u*(.095+t*.047);y=t*.030+math.sin(u*13)*.008*t
        z=.121+t*.072+.007*math.sin(u*11+1)*t
        v.append((x,y,z))
for j in range(ny):
    for i in range(nx):a=j*(nx+1)+i;f.append((a,a+1,a+nx+2,a+nx+1))
o=mesh('Soft folded tissue',v,f,paper);mod=o.modifiers.new('Paper thickness','SOLIDIFY');mod.thickness=.0004
for x in [-.073,-.051,-.029,.029,.051,.073]:
    cord('Botanical stem',[(x,-.070,.041),(x+.007,-.070,.057),(x+.003,-.070,.075)],.0006,cream)
    for dx,z in [(-.002,.052),(.009,.065)]:
        o=sphere('Embossed leaf',(x+dx,-.0705,z),(.0045,.0006,.008),cream);o.rotation_euler.y=-.5 if dx<0 else .5
export('TissueBox')

reset()
box('Frame back',(0,.007,.136),(.178,.012,.258),oak,.004)
for name,p,s in [('top',(0,0,.260),(.202,.025,.020)),('bottom',(0,0,.012),(.202,.025,.022)),('left',(-.092,0,.136),(.020,.025,.230)),('right',(.092,0,.136),(.020,.025,.230))]:box('Oak frame '+name,p,s,oak,.004)
box('Cream mat board',(0,-.004,.136),(.167,.008,.230),paper,.001)
# Real UV photograph panel. Unity reuses the existing game kitten icon texture.
mesh('Kitten portrait',[(-.071,-.009,.065),(.071,-.009,.065),(.071,-.009,.207),(-.071,-.009,.207)],[(0,1,2,3)],photo,False)
o=parts[-1];uv=o.data.uv_layers.new(name='UVMap')
for loop,co in zip(o.data.loops,[(0,0),(1,0),(1,1),(0,1)]):uv.data[loop.index].uv=co
o=box('Hinged rear easel',(0,.055,.102),(.075,.010,.206),oak,.002);o.rotation_euler.x=math.radians(24)
box('Easel hinge',(0,.018,.195),(.044,.013,.013),dark,.003)
export('CatPhotoFrame')

reset()
sphere('Linen mouse body',(0,0,.027),(.061,.033,.027),grey)
sphere('Tapered muzzle',(-.049,0,.023),(.031,.024,.021),grey)
for sign in [-1,1]:
    o=sphere('Fabric ear',(-.032,sign*.025,.051),(.018,.006,.022),grey);o.rotation_euler.x=sign*.3
    o=sphere('Pink ear inset',(-.034,sign*.028,.051),(.013,.003,.016),pink);o.rotation_euler.x=sign*.3
    sphere('Stitched bead eye',(-.063,sign*.018,.032),(.003,.002,.003),dark)
sphere('Pink nose',(-.079,0,.023),(.004,.005,.004),pink)
cord('Soft curved cord tail',[(.054+t*.100,.012*math.sin(t*math.pi*1.5),.006+.014*(1-t)**2) for t in [i/30 for i in range(31)]],.0025,pink)
cord('Central fabric seam',[(.058*math.cos(a),0,.027+.027*math.sin(a)) for a in [i*math.pi/40 for i in range(41)]],.0006,paper)
export('ToyMouse')

(OUT/'materials.json').write_text(json.dumps({'materials':list(palette.values())},indent=2))
(SOURCE/'mesh-report.json').write_text(json.dumps(stats,indent=2))
print('REFINED_LIFESTYLE_COMPLETE '+json.dumps(stats))

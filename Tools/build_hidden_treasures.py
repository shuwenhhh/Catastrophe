"""Author the three reference treasures as real, small game meshes. Blender 4/5.
Run with Blender --background --python Tools/build_hidden_treasures.py.
Editable .blend sources stay outside Unity; FBX and a material manifest go into Assets.
"""
import bpy
import math
import json
import sys
from pathlib import Path
from mathutils import Vector, Matrix

PROJECT = Path(__file__).resolve().parents[1]
OUT = PROJECT / 'Assets/Art/HiddenTreasures/Models'
SOURCE = PROJECT.parent / 'Blender/HiddenTreasures'
OUT.mkdir(parents=True, exist_ok=True)
SOURCE.mkdir(parents=True, exist_ok=True)
MATERIALS = {}
STATS = {}
parts = []
ONLY = set(sys.argv[sys.argv.index('--')+1:]) if '--' in sys.argv else set()

def material(name, color, metal=0, rough=.3):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*color, 1)
    m.use_nodes = True
    p = m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value = (*color, 1)
    p.inputs['Metallic'].default_value = metal
    p.inputs['Roughness'].default_value = rough
    MATERIALS[name] = dict(name=name, color=list(color), metallic=metal, smoothness=1-rough)
    return m

def reset():
    global parts
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete(use_global=False)
    parts = []

def finish(o, name, mat, smooth=True):
    o.name = name
    o.data.materials.append(mat)
    if o.type == 'MESH':
        for p in o.data.polygons: p.use_smooth = smooth
    parts.append(o)
    return o

def mesh(name, verts, faces, mats, smooth=False):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    for m in mats: me.materials.append(m)
    for p in me.polygons: p.use_smooth = smooth
    parts.append(o)
    return o

def box(name, pos, size, mat, bevel=.002, rotation=None):
    bpy.ops.mesh.primitive_cube_add(size=1, location=pos)
    o = bpy.context.object
    o.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel:
        b = o.modifiers.new('Machined soft edge', 'BEVEL')
        b.width = bevel; b.segments = 3
        bpy.ops.object.modifier_apply(modifier=b.name)
    if rotation is not None: o.rotation_euler = rotation
    o.modifiers.new('Surface normals', 'WEIGHTED_NORMAL')
    return finish(o, name, mat)

def cylinder(name, pos, radius, depth, mat, vertices=64):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=pos)
    o = bpy.context.object
    b=o.modifiers.new('Polished rim','BEVEL'); b.width=min(depth*.18,.0012); b.segments=3
    bpy.ops.object.modifier_apply(modifier=b.name)
    o.modifiers.new('Surface normals', 'WEIGHTED_NORMAL')
    return finish(o,name,mat)

def sphere(name, pos, scale, mat, seg=20, rings=12):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings, location=pos)
    o=bpy.context.object; o.scale=scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(o,name,mat)

def tube(name, points, radius, mat, closed=False, sides=8):
    # Parallel-ish frames along a polyline; all links are closed real geometry.
    ps=[Vector(p) for p in points]; vs=[]; fs=[]; n=len(ps)
    for i,p in enumerate(ps):
        tangent=(ps[(i+1)%n]-ps[(i-1)%n]).normalized() if closed else (ps[min(i+1,n-1)]-ps[max(i-1,0)]).normalized()
        ref=Vector((0,0,1)) if abs(tangent.z)<.95 else Vector((1,0,0))
        u=tangent.cross(ref).normalized(); v=tangent.cross(u).normalized()
        for j in range(sides):
            a=j*math.tau/sides; vs.append(p+radius*(u*math.cos(a)+v*math.sin(a)))
    for i in range(n if closed else n-1):
        for j in range(sides): fs.append((i*sides+j,i*sides+(j+1)%sides,((i+1)%n)*sides+(j+1)%sides,((i+1)%n)*sides+j))
    if not closed:
        fs.extend([tuple(reversed(range(sides))),tuple((n-1)*sides+j for j in range(sides))])
    return mesh(name,vs,fs,[mat],True)

def ring(name, center, rx, ry, r, mat, n=64, tilt=0):
    cx,cy,cz=center
    return tube(name,[(cx+rx*math.cos(i*math.tau/n),cy+ry*math.sin(i*math.tau/n)*math.cos(tilt),cz+ry*math.sin(i*math.tau/n)*math.sin(tilt)) for i in range(n)],r,mat,True)

def gem(name, center, radius, height, palette, n=16, outline=None):
    # Table / star facets / crown / thin girdle / pavilion / culet.
    # Flat normals and deliberate cool/cream faces keep facets legible on phones.
    cx,cy,cz=center
    rings=[(.48,.97),(.72,.81),(1,.55),(1,.51),(.51,.22),(.035,0)]
    vs=[]
    for ri,(scale,z) in enumerate(rings):
        for i in range(n):
            a=i*math.tau/n
            if outline is None: x,y=math.cos(a),math.sin(a)
            else: x,y=outline(a)
            vs.append((cx+x*radius*scale,cy+y*radius*scale,cz+z*height))
    fs=[tuple(range(n))]
    for k in range(len(rings)-1):
        for i in range(n):
            a=k*n+i;b=k*n+(i+1)%n;c=(k+1)*n+(i+1)%n;d=(k+1)*n+i
            if k==2: fs.append((a,d,c,b))
            elif (i+k)%2: fs.extend([(a,d,b),(b,d,c)])
            else: fs.extend([(a,d,c),(a,c,b)])
    fs.append(tuple(reversed(range((len(rings)-1)*n,len(rings)*n))))
    o=mesh(name,vs,fs,palette)
    # Top fan is brightest; alternating side facets avoid a single flat grey blob.
    for p in o.data.polygons: p.material_index=(p.index*3+p.index//n)%len(palette)
    o.data.polygons[0].material_index=0
    return o

def aim(o, p): o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()

def export(name, camera, target, ortho):
    if ONLY and name not in ONLY: return
    # Save all editable parts in Blender, export a single joined draw object.
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts: o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0]
    bpy.ops.object.convert(target='MESH')
    copies=[]
    for o in list(bpy.context.selected_objects):
        c=o.copy();c.data=o.data.copy();bpy.context.collection.objects.link(c); copies.append(c)
    bpy.ops.object.select_all(action='DESELECT')
    for c in copies:c.select_set(True)
    bpy.context.view_layer.objects.active=copies[0];bpy.ops.object.join()
    joined=bpy.context.object;joined.name=name
    bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    # Apply transforms to keep metres and a useful bottom-centred pivot.
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    joined.data.calc_loop_triangles()
    STATS[name]=dict(triangles=len(joined.data.loop_triangles),vertices=len(joined.data.vertices),materials=len(joined.data.materials),dimensions=list(joined.dimensions))
    bpy.ops.export_scene.fbx(filepath=str(OUT/(name+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False,use_mesh_modifiers=True)
    bpy.data.objects.remove(joined,do_unlink=True)
    # Studio render: geometry, no generated bitmap substitutions.
    floor=material('StudioCream',(.78,.74,.64),0,.8)
    bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.003));bpy.context.object.data.materials.append(floor)
    for pos,power,size in [((-.7,-.8,1.5),75,1.0),((.8,.5,1),55,.7),((-.2,1,.4),35,.5)]:
        bpy.ops.object.light_add(type='AREA',location=pos);l=bpy.context.object;l.data.energy=power;l.data.shape='DISK';l.data.size=size;aim(l,target)
    bpy.ops.object.camera_add(location=camera);cam=bpy.context.object;aim(cam,target);cam.data.type='ORTHO';cam.data.ortho_scale=ortho
    sc=bpy.context.scene;sc.camera=cam;sc.render.engine='CYCLES';sc.cycles.samples=32;sc.cycles.use_denoising=True
    sc.world.color=(.20,.20,.20);sc.view_settings.view_transform='AgX';sc.view_settings.exposure=-.55
    sc.render.resolution_x=1100;sc.render.resolution_y=1100;sc.render.resolution_percentage=100
    sc.render.image_settings.file_format='PNG';sc.render.filepath=str(SOURCE/(name+'_preview.png'))
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/(name+'.blend')))
    bpy.ops.render.render(write_still=True)

reset()
gold=material('TreasureGold',(.93,.58,.145),.72,.23)
satin=material('TreasureSatinGold',(.69,.39,.085),.65,.36)
edge=material('TreasurePaleGold', (1,.76,.30),.62,.20)
ivory=material('TreasureIvoryEnamel',(.96,.87,.66),.08,.28)
ink=material('TreasureDialInk',(.16,.075,.025),.1,.32)
blue=[material('DiamondFacet'+str(i),c,.28,.12) for i,c in enumerate([(.82,.94,1),(.27,.53,.93),(.50,.77,1),(.98,.92,.72),(.25,.36,.73),(.68,.61,.95)])]
ruby=[material('RubyFacet'+str(i),c,.25,.16) for i,c in enumerate([(.80,.025,.10),(.42,.005,.035),(.68,.010,.060),(.22,.002,.022),(.95,.14,.22)])]

# 16 radial sectors with a low octagonal-ish table and pointed pavilion.
gem('Brilliant cut diamond',(0,0,0),.085,.115,blue)
export('Diamond',(.28,-.40,.26),(0,0,.054),.245)

reset()
# Watch: continuous articulated bracelet with an open wrist volume, three rows.
cy=0;cz=.061;ry=.099;rz=.050
for i in range(32):
    a=math.tau*i/32
    # Upper central opening receives the case, so links do not pierce the dial.
    if math.sin(a)>.82: continue
    y=ry*math.cos(a);z=cz+rz*math.sin(a)
    tangent=Vector((0,-ry*math.sin(a),rz*math.cos(a))).normalized()
    angle=math.atan2(tangent.z,tangent.y)
    for row in [-1,0,1]:
        width=.032 if row==0 else .017
        x=0 if row==0 else row*.026
        box('Articulated bracelet link',(x,y,z),(width,.018,.011),gold if row==0 else satin,.003, (angle,0,0))
    if i%2==0:
        pin=cylinder('Bracelet pin',(0,y,z),.002,.071,edge,16);pin.rotation_euler[1]=math.pi/2
# A two-stage domed case and inset dial; actual hands and hour batons.
casez=.113
cylinder('Rounded case',(0,0,casez),.066,.018,gold,96)
cylinder('Case back',(0,0,casez-.011),.061,.006,satin,64)
cylinder('Recessed ivory dial',(0,0,casez+.011),.056,.004,ivory,96)
ring('Raised rolled bezel',(0,0,casez+.012),.060,.060,.0045,edge,96)
ring('Fine inner dial ring',(0,0,casez+.014),.053,.053,.0007,gold,96)
for i in range(60):
    a=i*math.tau/60
    if i%5==0:
        if i==0:continue
        o=box('Applied hour baton',(.045*math.sin(a),.045*math.cos(a),casez+.015),(.0034,.011,.0028),gold,.001)
    else:
        o=box('Minute tick',(.050*math.sin(a),.050*math.cos(a),casez+.0135),(.00065,.0026,.0006),satin,.00015)
    o.rotation_euler[2]=-a
# Paw seal at twelve: compact pad and four toe inlays.
sphere('Paw dial pad',(0,.034,casez+.015),(.0056,.0045,.0014),gold)
for x,y in [(-.007,.041),(-.0027,.045),(.0027,.045),(.007,.041)]:sphere('Paw dial toe',(x,y,casez+.015),(.0021,.0027,.0013),gold,16,10)
for label,angle,length,width,z in [('Hour hand',-.90,.031,.0048,.018),('Minute hand',1.10,.044,.0033,.020),('Seconds hand',2.62,.047,.0010,.022)]:
    a=angle
    x=math.sin(a)*length*.43;y=math.cos(a)*length*.43
    hand=box(label,(x,y,casez+z),(width,length,.0015),gold if label!='Seconds hand' else satin,min(.001,width*.3));hand.rotation_euler[2]=-a
    if label!='Seconds hand':
        tube(label+' highlight',[(math.sin(a)*.006,math.cos(a)*.006,casez+z+.001),(math.sin(a)*length*.8,math.cos(a)*length*.8,casez+z+.001)],.00042,edge)
cylinder('Hands centre boss',(0,0,casez+.023),.005,.0035,edge,32)
for y in [-.058,.058]:
    for x in [-.034,.034]:box('Case lug',(x,y,casez-.002),(.015,.028,.015),gold,.004)
crown=cylinder('Fluted crown',(.071,0,casez),.008,.012,gold,32);crown.rotation_euler[1]=math.pi/2
for i in range(16):
    a=i*math.tau/16
    box('Crown flute',(.072,.008*math.cos(a),casez+.008*math.sin(a)),(.011,.0014,.0014),edge,.0004)
box('Clasp centre',(0,-.010,.010),(.042,.032,.009),gold,.003)
export('GoldWatch',(.32,-.42,.48),(0,0,.070),.29)

reset()
# A relaxed oval chain laid flat, individual interlocked oval links.
rx=.132;ry=.145
for i in range(44):
    a=i*math.tau/44
    # Small front arc reserved for the stones and pendant bail.
    if 26<=i<=39: continue
    c=Vector((rx*math.cos(a),ry*math.sin(a),.014))
    tangent=Vector((-rx*math.sin(a),ry*math.cos(a),0)).normalized()
    radial=Vector((tangent.y,-tangent.x,0))
    tilt=(.24 if i%2==0 else 1.03)
    across=radial*math.cos(tilt)+Vector((0,0,1))*math.sin(tilt)
    ps=[c+tangent*(.0125*math.cos(k*math.tau/24))+across*(.008*math.sin(k*math.tau/24)) for k in range(24)]
    tube('Interlocked oval gold link',ps,.0031,gold,True,8)
# Four round diamond stations on the lower arc, separated by gold beads.
for a in [3.94,4.28,5.14,5.48]:
    x=rx*math.cos(a);y=ry*math.sin(a)
    cylinder('Diamond bezel setting',(x,y,.014),.016,.014,gold,40)
    gem('Round brilliant station',(x,y,.014),.0125,.014,blue,12)
    ring('Polished station rim',(x,y,.022),.0135,.0135,.0018,edge,40)
for a in [3.77,4.11,4.46,4.96,5.31,5.65]:sphere('Gold separator bead',(rx*math.cos(a),ry*math.sin(a),.015),(.006,.006,.006),edge)
# Continuous articulated setting rail: all stations join the chain and bail.
tube('Connected front station rail',[(rx*math.cos(3.54+i*(5.76-3.54)/64),ry*math.sin(3.54+i*(5.76-3.54)/64),.012) for i in range(65)],.0032,gold)
# Pear-shaped open setting with a raised ruby crown. Point toward the chain.
def pear(a):
    # smooth teardrop: positive Y tip, broad rounded negative Y belly
    y=math.cos(a);x=math.sin(a)*(.72-.30*y)
    return x,y
pc=(0,-.199,.009)
outline=[(pc[0]+pear(i*math.tau/64)[0]*.045,pc[1]+pear(i*math.tau/64)[1]*.059,pc[2]+.012) for i in range(64)]
tube('Pear pendant gold bezel',outline,.0045,gold,True,10)
# Closed back follows the same pear, three concentric rings of faceted ruby.
gem('Faceted red ruby',pc,.052,.030,ruby,20,lambda a:(pear(a)[0]*.84,pear(a)[1]*1.10))
ring('Pendant bail',(0,-.141,.015),.007,.013,.0035,gold,32,math.pi/2)
ring('Pendant joining ring',(0,-.155,.019),.005,.006,.0022,edge,24)
for x,y,r in [(-.029,-.246,.0115),(0,-.260,.015),(.029,-.246,.0115)]:
    cylinder('Pendant diamond gold cup',(x,y,.014),r+.003,.013,gold,40)
    gem('Pendant accent diamond',(x,y,.016),r,.015,blue,12)
    ring('Accent rolled rim',(x,y,.024),r+.0006,r+.0006,.0017,edge,36)
# Discreet heart clasp at the back, with a visible connector rather than fused chain.
heart=[]
for i in range(48):
    a=i*math.tau/48
    heart.append((.001*16*math.sin(a)**3,.145+.001*(13*math.cos(a)-5*math.cos(2*a)-2*math.cos(3*a)-math.cos(4*a)),.019))
tube('Heart clasp outline',heart,.0026,edge,True)
verts=[(0,.145,.019)]+heart
clasp=mesh('Heart clasp gold face',verts,[(0,1+i,1+(i+1)%len(heart)) for i in range(len(heart))],[gold])
export('RubyNecklace',(.35,-.52,.73),(0,-.05,.015),.49)

reset()
sage=material('TreasureSageLinen',(.46,.59,.31),0,.86)
seam=material('TreasureCreamPiping',(.88,.83,.66),0,.78)
# A stuffed cushion, not a scaled sphere: rounded-square perimeter and pinched seam.
vs=[];fs=[];nx=32;ny=28
for side in [-1,1]:
    for j in range(ny+1):
        v=-1+2*j/ny
        for i in range(nx+1):
            u=-1+2*i/nx
            x=.205*u*(1-.10*abs(v)**8)
            y=.175*v*(1-.10*abs(u)**8)
            puff=max(0,(1-u*u)*(1-v*v))**.5
            z=side*(.014+.055*puff)
            # Small fabric folds stop before the centre and stay subtle at game scale.
            z+=side*.002*math.sin(u*28)*abs(v)**6*puff
            vs.append((x,y,z+.070))
stride=(nx+1)*(ny+1)
for side in range(2):
    for j in range(ny):
        for i in range(nx):
            a=side*stride+j*(nx+1)+i
            f=(a,a+1,a+nx+2,a+nx+1)
            fs.append(f if side==1 else tuple(reversed(f)))
edgeids=list(range(nx+1))+[j*(nx+1)+nx for j in range(1,ny+1)]+[ny*(nx+1)+i for i in range(nx-1,-1,-1)]+[j*(nx+1) for j in range(ny-1,0,-1)]
for i,a in enumerate(edgeids):
    b=edgeids[(i+1)%len(edgeids)];fs.append((a,b,b+stride,a+stride))
mesh('Soft stuffed sage pillow',vs,fs,[sage],True)
tube('Cream stitched pillow piping',[(vs[i][0],vs[i][1],.070) for i in edgeids],.0028,seam,True,6)
export('SagePillow',(.55,-.7,.8),(0,0,.07),.58)

(OUT/'materials.json').write_text(json.dumps(dict(materials=[v for k,v in MATERIALS.items() if not k.startswith('Studio')]),indent=2))
prior=json.loads((SOURCE/'mesh-report.json').read_text()) if (SOURCE/'mesh-report.json').exists() else {}
prior.update(STATS)
(SOURCE/'mesh-report.json').write_text(json.dumps(prior,indent=2))
print('HIDDEN_TREASURES_COMPLETE '+json.dumps(STATS))

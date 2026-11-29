"""One shared river/terrain coordinate model drives water, banks, trails and validation."""
import numpy as np
from scipy.interpolate import PchipInterpolator
from scipy.spatial import cKDTree
from scipy.ndimage import gaussian_filter1d
from phase2_assets import mesh, grid_indices, normals

Z=np.linspace(-76,25,405)
CX=PchipInterpolator([-76,-55,-38,-22,-6,3,11,18,25],[-29,-22,-18,-14,-9,-10,-16,-23,-29])
WIDTH=PchipInterpolator([-76,-40,-15,5,11,25],[8.2,7.2,8.0,6.3,6.0,4.8])
CENTER=np.column_stack((CX(Z),Z))
TANGENT=np.column_stack((CX.derivative()(Z),np.ones_like(Z)))
TANGENT/=np.linalg.norm(TANGENT,axis=1)[:,None]
NORMAL=np.column_stack((TANGENT[:,1],-TANGENT[:,0]))
TREE=cKDTree(CENTER)
ROUTES={}


def smooth(a,b,x):
    t=np.clip((x-a)/(b-a),0,1)
    return t*t*(3-2*t)


def river_query(x,z):
    shape=np.broadcast_arrays(x,z)[0].shape
    q=np.column_stack((np.broadcast_to(x,shape).ravel(),np.broadcast_to(z,shape).ravel()))
    d,i=TREE.query(q)
    sign=np.sign(np.sum((q-CENTER[i])*NORMAL[i],axis=1))
    return (d*sign).reshape(shape),WIDTH(Z[i]).reshape(shape),Z[i].reshape(shape)


def level(z):
    return -.65+.0025*(np.asarray(z)-11)


def land(x,z):
    x,z=np.broadcast_arrays(x,z)
    base=.10+.08*np.sin(x*.09)*np.sin(z*.08)
    # Keep established entrance/gazebo floors and the viewpoint supported.
    entrance=np.exp(-(x/5)**4-((z+18)/14)**4)
    garden=np.exp(-((x-24)/6)**4-((z+12)/5.5)**4)
    base*=1-np.maximum(entrance,garden)
    base=np.maximum(base,1.34*np.exp(-((x-2)/9)**4-((z-35.7)/10)**4))
    outside=np.maximum(np.abs(x)/47,np.abs(z-4)/55)
    hills=smooth(.7,1.8,outside)*(3+2*np.sin(x*.042+z*.06)**2+4*np.cos(x*.02-z*.03)**2)
    return base+hills


def height(x,z):
    x,z=np.broadcast_arrays(x,z)
    base=land(x,z)
    distance,width,rz=river_query(x,z)
    r=np.abs(distance)
    water=level(rz)
    half=width*.5
    bed=water-1.15+.17*np.sin(x*.47)*np.cos(z*.31)
    slope=smooth(half-1.4,half+.8,r)
    channel=bed+(base-bed)*slope
    base=np.where(r<half+.8,channel,base)
    # Retain the existing lake as a quiet side basin with a carved shore.
    nx,nz=(x-24)/8.2,(z-18)/6.1
    angle=np.arctan2(nz,nx)
    radius=np.hypot(nx,nz)/(1+.025*np.sin(3*angle)+.015*np.sin(7*angle))
    lake=-1.05+(.13+1.05)*smooth(.78,1,radius)
    lake=np.where(radius>1,.13+(base-.13)*smooth(1,1.12,radius),lake)
    return np.where(radius<1.12,lake,base)


def grid_surface(name,xs,zs):
    x,z=np.meshgrid(xs,zs)
    h=height(x,z)
    v=np.column_stack((x.ravel(),h.ravel(),z.ravel()))
    t=grid_indices(len(xs),len(zs))
    centers=v[t].mean(axis=1)
    d,w,_=river_query(centers[:,0],centers[:,2])
    slope=normals(v,t)[t].mean(axis=1)[:,1]
    layer=np.where(np.abs(d)<w/2+1.4,1,0)
    layer=np.where((slope<.76)&(np.abs(d)>w/2+1.4),2,layer)
    if not np.any(layer==2): layer[0]=2
    return mesh(name,v,t,materials=layer)


def river_surface():
    fractions=np.linspace(-1,1,17)
    offset=WIDTH(Z)[:,None]*.5*fractions
    x=CENTER[:,0,None]+NORMAL[:,0,None]*offset
    z=CENTER[:,1,None]+NORMAL[:,1,None]*offset
    y=level(z)
    v=np.column_stack((x.ravel(),y.ravel(),z.ravel()))
    distance=np.r_[0,np.cumsum(np.linalg.norm(np.diff(CENTER,axis=0),axis=1))]
    uv=np.column_stack((np.tile((fractions+1)*.8,len(Z)),np.repeat(distance/3,len(fractions))))
    return mesh("AlpineRiver",v,grid_indices(len(fractions),len(Z)),uv)


def lake_surface():
    angles=np.linspace(0,2*np.pi,129)
    radii=np.linspace(0,1,20)
    a,r=np.meshgrid(angles,radii)
    shape=(1+.025*np.sin(3*a)+.015*np.sin(7*a))*r
    x=np.cos(a)*8.2*shape
    z=np.sin(a)*6.1*shape
    v=np.column_stack((x.ravel(),np.zeros(x.size),z.ravel()))
    tris=grid_indices(len(angles),len(radii))
    # Degenerate centre fan triangles are removed.
    p=v[tris]
    tris=tris[np.linalg.norm(np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0]),axis=1)>1e-9]
    # Radial rows / angle columns have the opposite winding to a Cartesian grid.
    tris=tris[:,[0,2,1]]
    return mesh("SideLake",v,tris)


def bank_points(side,zs):
    zs=np.asarray(zs)
    derivative=CX.derivative()(zs)
    n=np.column_stack((np.ones_like(zs),-derivative))
    n/=np.linalg.norm(n,axis=1)[:,None]
    offset=WIDTH(zs)*.5+2.7+2.5*np.exp(-((zs-11)/6)**2)
    return np.column_stack((CX(zs),zs))+side*n*offset[:,None]


def ribbon(name,points,width=2.6, elevations=None):
    p=np.asarray(points,float)
    if len(p)>=30:
        first,last=p[0].copy(),p[-1].copy()
        p=gaussian_filter1d(p,3,axis=0,mode="nearest")
        p[0],p[-1]=first,last
    if len(p)<30:
        # Interpolate along chord length; PCHIP avoids excursions past bridge landings.
        distances=np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]
        distances=distances+np.arange(len(distances))*1e-7
        sample=np.linspace(0,distances[-1],max(8,int(distances[-1]/.4)+1))
        p=np.column_stack((PchipInterpolator(distances,p[:,0])(sample),PchipInterpolator(distances,p[:,1])(sample)))
        if elevations is not None:
            elevations=PchipInterpolator(distances,np.asarray(elevations))(sample)
    tangent=np.gradient(p,axis=0)
    tangent/=np.linalg.norm(tangent,axis=1)[:,None]
    n=np.column_stack((tangent[:,1],-tangent[:,0]))
    cross=np.linspace(-width/2,width/2,7)
    x=p[:,0,None]+n[:,0,None]*cross
    z=p[:,1,None]+n[:,1,None]*cross
    y=height(x,z)+.055
    if elevations is not None:
        y=np.repeat(np.asarray(elevations)[:,None],len(cross),axis=1)
    v=np.column_stack((x.ravel(),y.ravel(),z.ravel()))
    t=grid_indices(len(cross),len(p))
    # Orient upward for all path directions.
    fn=np.cross(v[t[:,1]]-v[t[:,0]],v[t[:,2]]-v[t[:,0]])
    flip=fn[:,1]<0
    t[flip]=t[flip][:,[0,2,1]]
    ROUTES[name]={"points":p.tolist(),"width":width,"heights":(height(p[:,0],p[:,1])+.055).tolist()
                  if elevations is None else np.asarray(elevations).tolist()}
    return mesh(name,v,t,v[:,[0,2]]/1.8)


def mountain(name,radius,peak,seed,resolution=97):
    # Asymmetric ridged heightfield with several shoulders rather than a single cone.
    axis=np.linspace(-1,1,resolution)
    u,v=np.meshgrid(axis,axis)
    rng=np.random.default_rng(seed)
    broad=np.zeros_like(u)
    for cx,cz,weight,spread in [(-.19,.08,1,.43),(.24,-.10,.67,.33),(-.45,-.21,.47,.24),(.47,.3,.44,.26)]:
        broad=np.maximum(broad,weight*np.exp(-((u-cx)**2+(v-cz)**2)/spread**2))
    ridge=np.zeros_like(u)
    for k in range(1,5):
        phase=rng.uniform(0,6.28,2)
        frequency=4*2**k
        ridge+=(1-np.abs(np.sin(u*frequency+phase[0])*np.cos(v*frequency*.81+phase[1])))*(.5**k)
    edge=(np.maximum(0,1-u*u)*np.maximum(0,1-v*v))**1.5
    h=(broad*.8+ridge*.26*edge)
    h*=peak/h.max()
    x,z=u*radius,v*radius*.81
    vertices=np.column_stack((x.ravel(),h.ravel(),z.ravel()))
    triangles=grid_indices(resolution,resolution)
    c=vertices[triangles].mean(axis=1)
    n=normals(vertices,triangles)[triangles].mean(axis=1)
    snowline=peak*(.49+.075*np.sin(c[:,0]/radius*14)+.045*np.sin(c[:,2]/radius*23))
    coverage=(c[:,1]-snowline)/peak + (n[:,1]-.65)*.26
    layer=np.where(coverage>.045,2,np.where(coverage>-.04,1,0))
    return mesh(name,vertices,triangles,vertices[:,[0,2]]/8,layer)


def safety_boundary():
    verts,tris=[],[]
    for side in (-1,1):
        for i in range(len(Z)-1):
            # Open only the space covered by the bridge deck, never its approach routes.
            if abs(Z[i]-11)<3: continue
            for j in (i,i+1):
                p=CENTER[j]+side*NORMAL[j]*(WIDTH(Z[j])*.5+.45)
                ground=float(height(p[0],p[1]))
                verts.extend([[p[0],level(Z[j])-.4,p[1]],[p[0],max(ground+.6,.45),p[1]]])
            b=len(verts)-4
            tris.extend([[b,b+1,b+2],[b+2,b+1,b+3],[b+2,b+1,b],[b+3,b+1,b+2]])
    return mesh("RiverEdgeSafetyCollider",verts,tris)


def perimeter_boundary():
    corners=np.array([[-83,-74],[83,-74],[83,108],[-83,108],[-83,-74]],float)
    vertices,triangles=[],[]
    for a,b in zip(corners[:-1],corners[1:]):
        line=np.linspace(a,b,120)
        for p in line:
            ground=float(height(*p))
            vertices.extend([[p[0],ground-3,p[1]],[p[0],ground+3,p[1]]])
        start=len(vertices)-240
        for j in range(119):
            i=start+j*2
            triangles.extend([[i,i+1,i+2],[i+2,i+1,i+3],[i+2,i+1,i],[i+3,i+1,i+2]])
    return mesh("ParkExtentCollider",vertices,triangles)

"""Local mathematical texture authoring. These are procedural textures, not scans."""
import re
import numpy as np
from PIL import Image
from phase2_assets import ASSETS, ROOT, meta, reference
from serenity_phase1_migrate import write_text


def noise(size, seed, scale):
    rng=np.random.default_rng(seed)
    raw=rng.normal(size=(size,size))
    f=np.fft.fftfreq(size)
    radius=np.hypot(f[:,None],f[None,:])
    filtered=np.fft.ifft2(np.fft.fft2(raw)*np.exp(-(radius*scale)**2)).real
    return (filtered-filtered.mean())/max(filtered.std(),1e-8)


def texture(name, pixels, normal=False, linear=False):
    path=ASSETS/"Textures"/(name+".png")
    Image.fromarray(np.uint8(np.clip(pixels,0,1)*255)).save(path)
    extra=("TextureImporter:\n  serializedVersion: 13\n  internalIDToNameTable: []\n  externalObjects: {}\n"
           "  mipmaps:\n    mipMapMode: 0\n    enableMipMap: 1\n"
           f"    sRGBTexture: {0 if linear or normal else 1}\n"
           "  bumpmap:\n    convertToNormalMap: 0\n    externalNormalMap: 0\n    heightScale: 0.25\n    normalMapFilter: 0\n"
           "    flipGreenChannel: 0\n  isReadable: 0\n  textureFormat: 1\n  maxTextureSize: 1024\n"
           "  textureSettings:\n    serializedVersion: 2\n    filterMode: 2\n    aniso: 4\n    mipBias: 0\n    wrapU: 0\n    wrapV: 0\n    wrapW: 0\n"
           "  nPOTScale: 0\n  lightmap: 0\n  compressionQuality: 50\n  spriteMode: 0\n"
           f"  textureType: {1 if normal else 0}\n"
           "  textureShape: 1\n  alphaSource: 1\n  alphaIsTransparency: 0\n  userData: Procedural Phase 2 texture; not a photograph\n"
           "  assetBundleName: \n  assetBundleVariant: \n")
    return meta(path,extra=extra)


def make_material(name, texture_name, base, roughness=.8, mode="stone", seed=1, alpha=1):
    n=512
    yy,xx=np.mgrid[0:n,0:n]/n
    coarse=noise(n,seed,38)
    medium=noise(n,seed+13,12)
    fine=noise(n,seed+5,2.0)
    height=.55*coarse+.26*medium+.10*fine
    modulation=height*.065
    if mode=="wood":
        grain=np.sin(xx*np.pi*100+coarse*.7+np.sin(yy*np.pi*4)*1.2)
        height=.6*grain+.25*medium+.08*fine
        modulation=grain*.09+coarse*.045
    elif mode=="gravel":
        pebbles=np.maximum(medium,0)**.45
        height=pebbles+.16*fine+.1*coarse
        modulation=pebbles*.11+fine*.025-.07
    elif mode=="grass":
        blades=np.sin(xx*np.pi*220+medium)*np.sin(yy*np.pi*150+coarse)
        height=.28*blades+.3*medium+.25*fine
        modulation=medium*.045+blades*.024+fine*.015
    elif mode=="water":
        height=np.sin(yy*np.pi*28+np.sin(xx*np.pi*6))*.2+medium*.06
        modulation=np.maximum(height-.14,0)*.7
    elif mode=="snow":
        modulation=medium*.018+fine*.006
        height=medium*.08+fine*.045
    color=np.clip(np.array(base)[None,None,:]+modulation[:,:,None],.015,.99)
    alpha_pixels=np.ones((n,n,1))*alpha
    albedo=texture(texture_name+"_Albedo",np.concatenate((color,alpha_pixels),axis=2))
    dx=(np.roll(height,-1,axis=1)-np.roll(height,1,axis=1))*1.1
    dy=(np.roll(height,-1,axis=0)-np.roll(height,1,axis=0))*1.1
    normals=np.dstack((-dx,-dy,np.ones_like(dx)))
    normals/=np.linalg.norm(normals,axis=2)[:,:,None]
    normal=texture(texture_name+"_Normal",normals*.5+.5,normal=True)
    smooth=np.clip(1-roughness+medium*.035,.01,.98)
    packed=texture(texture_name+"_MetalSmooth",np.dstack((np.zeros((n,n,3)),smooth)),linear=True)
    text=(ROOT/"Assets/SerenityPeaks/Materials/SerenitySlate.mat").read_text()
    # The imported URP version subasset is retained from the existing material template.
    text=re.sub(r"  m_Name: SerenitySlate","  m_Name: "+name,text)
    text=text.replace("  m_ValidKeywords: []","  m_ValidKeywords:\n  - _NORMALMAP\n  - _METALLICSPECGLOSSMAP")
    text=text.replace("  m_EnableInstancingVariants: 0","  m_EnableInstancingVariants: 1")
    for prop,tex in [("_BaseMap",albedo),("_BumpMap",normal),("_MetallicGlossMap",packed),("_MainTex",albedo)]:
        text=re.sub(r"(- "+prop+r":\n        m_Texture: )\{fileID: 0\}",
                    r"\g<1>{fileID: 2800000, guid: "+tex+", type: 3}",text)
    for prop,number in [("_Smoothness",1),("_Metallic",0),("_BumpScale",.75)]:
        text=re.sub(r"(- "+prop+r": )[\d.]+",r"\g<1>"+str(number),text)
    for prop in ("_BaseColor","_Color"):
        text=re.sub(r"(- "+prop+r": )\{[^}]+\}",r"\g<1>{r: 1, g: 1, b: 1, a: 1}",text)
    if alpha<1:
        text=text.replace("  - _METALLICSPECGLOSSMAP","  - _METALLICSPECGLOSSMAP\n  - _SURFACE_TYPE_TRANSPARENT")
        text=text.replace("RenderType: Opaque","RenderType: Transparent")
        text=text.replace("m_CustomRenderQueue: -1","m_CustomRenderQueue: 3000")
        for prop,number in [("_Surface",1),("_SrcBlend",5),("_DstBlend",10),("_SrcBlendAlpha",1),("_DstBlendAlpha",10),("_ZWrite",0),("_Cull",2)]:
            text=re.sub(r"(- "+prop+r": )[\d.]+",r"\g<1>"+str(number),text)
    path=ASSETS/"Materials"/(name+".mat")
    write_text(path,text)
    meta(path,2100000)
    return reference(path,2100000)


def create_materials():
    specifications=[
        ("Rock",(.31,.33,.32),.83,"stone",11),
        ("SnowRock",(.56,.57,.55),.8,"stone",11),
        ("Snow",(.87,.9,.91),.68,"snow",12),
        ("Meadow",(.25,.28,.17),.94,"grass",30),
        ("Gravel",(.40,.38,.32),.91,"gravel",24),
        ("Bank",(.32,.32,.27),.92,"gravel",25),
        ("Timber",(.31,.22,.14),.76,"wood",40),
        ("Bark",(.20,.16,.12),.98,"wood",41),
        ("Pine",(.13,.20,.12),.92,"grass",32),
        ("Water",(.13,.30,.28),.10,"water",60),
    ]
    return {name:make_material("Phase2_"+name,name,color,roughness,mode,seed,.68 if name=="Water" else 1)
            for name,color,roughness,mode,seed in specifications}

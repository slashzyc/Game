"""Original tiled PBR surface maps for the six-room chapter. Deterministic and editable."""
from pathlib import Path
from PIL import Image,ImageFilter
import numpy as np,json
ROOT=Path(__file__).resolve().parents[2];ART=ROOT/'Assets/SecondPerson/Art';D=ART/'Textures';D.mkdir(parents=True,exist_ok=True)
rng=np.random.default_rng(20411201);n=512;x,y=np.meshgrid(np.arange(n)/n,np.arange(n)/n)
specs=[('CH_Wall',(.56,.60,.56),.85),('CH_WarmWall',(.65,.61,.52),.86),('CH_Terrazzo',(.27,.31,.30),.62),('CH_Oak',(.36,.25,.15),.52),('CH_Carpet',(.16,.21,.22),.95),('CH_Cork',(.43,.28,.15),.95),('CH_Fabric',(.13,.22,.23),.93),('CH_Cardboard',(.49,.39,.25),.94)]
records=[]
for name,base,rough in specs:
    noise=rng.normal(0,1,(n,n));h=noise*.015
    if 'Wall' in name:h+=.007*np.sin(x*64*np.pi)*np.sin(y*64*np.pi)
    elif name=='CH_Oak':h=.06*np.sin(x*144*np.pi+3*np.sin(y*8*np.pi))+.02*np.sin(x*446*np.pi+np.sin(y*12*np.pi))+noise*.008
    elif name=='CH_Terrazzo':
        h*=.45
        for i in range(1500):
            cx,cy=rng.integers(0,n,2);r=int(rng.integers(1,4));value=rng.uniform(-.11,.14)
            for dx in range(-r,r+1):
                for dy in range(-r,r+1):
                    if dx*dx+dy*dy<r*r:h[(cy+dy)%n,(cx+dx)%n]+=value
    elif name in ['CH_Carpet','CH_Fabric']:h=.025*np.sin(x*128*np.pi)*np.sin(y*128*np.pi)+noise*.012
    elif name=='CH_Cork':h=noise*.047
    else:h=noise*.012+.012*np.sin(y*256*np.pi)
    color=np.stack([np.clip(c+h,0,1) for c in base],axis=-1)
    Image.fromarray((color*255).astype('uint8')).save(D/(name+'_BaseColor.png'))
    gy=(np.roll(h,-1,0)-np.roll(h,1,0))*.6;gx=(np.roll(h,-1,1)-np.roll(h,1,1))*.6
    normal=np.stack([-gx,-gy,np.ones_like(h)],axis=-1);normal/=np.linalg.norm(normal,axis=-1,keepdims=True)
    Image.fromarray(((normal*.5+.5)*255).astype('uint8')).save(D/(name+'_Normal.png'))
    records.append(dict(name=name,baseColor=[1,1,1,1],metallic=0,roughness=rough,baseColorTexture=name+'_BaseColor.png',normalTexture=name+'_Normal.png',alphaClip=False,emission=0))
(ART/'Source'/'ChapterMaterials.json').write_text(json.dumps({'materials':records},indent=2),encoding='utf8')
print('Original surface maps:',len(records)*2)

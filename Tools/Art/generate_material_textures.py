"""Deterministic original subtle material maps. Not a concept-art image generator."""
from PIL import Image
import numpy as np
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];dest=ROOT/'Assets/SecondPerson/Art/Textures';dest.mkdir(parents=True,exist_ok=True)
rng=np.random.default_rng(2041);n=1024
x,y=np.meshgrid(np.arange(n)/n,np.arange(n)/n)
wood=np.sin(y*170+5*np.sin(x*10)+2*np.sin(x*21))+.35*np.sin(y*540+np.sin(x*23)*6)+rng.normal(0,.10,(n,n))
value=.78+wood*.075
rgb=np.stack([value*.48,value*.29,value*.16],axis=-1)
Image.fromarray((np.clip(rgb,0,1)*255).astype('uint8')).save(dest/'SP_Wood_BaseColor.png')
for name,base,noise in [('SP_BrushedSteel',.34,.025),('SP_Powdercoat',.55,.025),('SP_Paper',.88,.018)]:
    image=np.clip(base+rng.normal(0,noise,(n,n)),0,1)
    if name=='SP_BrushedSteel':image+=rng.normal(0,.018,(n,1))
    Image.fromarray((np.clip(image,0,1)*255).astype('uint8')).save(dest/(name+'_Roughness.png'))

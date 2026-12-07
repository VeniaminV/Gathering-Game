from PIL import Image
import numpy as np
def hue_shift(im, dh, ds=1.0, dv=1.0, tint=None):
    a=np.asarray(im.convert('RGB')).astype(np.float32)/255
    r,g,b=a[...,0],a[...,1],a[...,2]
    mx=a.max(-1); mn=a.min(-1); d=mx-mn+1e-6
    h=np.where(mx==r,((g-b)/d)%6,np.where(mx==g,(b-r)/d+2,(r-g)/d+4))/6
    s=np.where(mx>0,d/(mx+1e-6),0); v=mx
    h=(h+dh)%1; s=np.clip(s*ds,0,1); v=np.clip(v*dv,0,1)
    i=np.floor(h*6); f=h*6-i; p=v*(1-s); q=v*(1-f*s); t=v*(1-(1-f)*s); i=i.astype(int)%6
    out=np.stack([np.choose(i,[v,q,p,p,t,v]),np.choose(i,[t,v,v,q,p,p]),np.choose(i,[p,p,t,v,v,q])],-1)
    if tint is not None: out=out*np.array(tint)
    return Image.fromarray((np.clip(out,0,1)*255).astype('uint8'))
jobs={
 'ScrapPile':[(0.45,0.9,1.0,None),(0.12,0.6,0.95,None)],
 'StoneNode':[(0.0,0.6,1.1,(1.05,0.95,0.8)),(0.0,0.5,0.8,(0.85,0.9,1.0))],
 'RockCluster':[(0.0,0.6,1.1,(1.05,0.95,0.8))],
 'FiberBush':[(0.06,1.1,1.0,None)],
 'BerryBush':[(-0.04,1.0,0.95,None)],
 'PineTree':[(0.05,0.9,0.92,None)],
 'Rubble':[(0.0,0.7,1.05,(1.05,0.97,0.85))],
}
for k,vs in jobs.items():
    base=Image.open(f'tex3/{k}.jpg')
    for i,(dh,ds,dv,tint) in enumerate(vs,1):
        hue_shift(base,dh,ds,dv,tint).save(f'/home/claude/gathering-game/Assets/Resources/Models/Textures/{k}_{i}.jpg',quality=85)

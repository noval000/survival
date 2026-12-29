"""Seamless scalar fields for the six terrain paints, in terrain layer order. Requires NumPy."""
from pathlib import Path
import numpy as np

OUT = Path(__file__).resolve().parents[1] / "IslandSurvival/Assets/_Game/Resources/CoastGround.bytes"
N=256


def build():
    rng=np.random.default_rng(39071)
    y,x=np.mgrid[:N,:N]
    fy,fx=np.meshgrid(np.fft.fftfreq(N),np.fft.fftfreq(N),indexing="ij")

    def noise(s,t=1):
        field=np.fft.fft2(rng.normal(size=(N,N)))
        a=np.fft.ifft2(field*np.exp(-s*s*(fx**2+t*t*fy**2))).real
        return (a-a.mean())/a.std()

    def chips(amount,length,width):
        z=np.zeros((N,N))
        for _ in range(amount):
            u,v=rng.integers(0,N,2)
            a=rng.uniform(-np.pi,np.pi)
            r=length*rng.uniform(.25,1)
            w=max(.55,width*rng.uniform(.33,1))
            k=int(r+w)+1
            j,i=np.mgrid[-k:k+1,-k:k+1]
            d=((i*np.cos(a)+j*np.sin(a))/r)**2+((i*np.sin(a)-j*np.cos(a))/w)**2
            z[(v+j)%N,(u+i)%N]+=np.maximum(0,1-d)**.45*rng.uniform(-.84,1.3)
        return z

    fine=noise(1)
    grass=.53+.10*noise(36)+.083*noise(7)+.06*fine+.23*chips(4500,5,.9)
    sand=.53+.044*fine+.042*noise(20)+.079*np.sin(2*np.pi*y/16+.6*noise(32))+.12*chips(380,3,2)
    seams=np.exp(-np.abs(noise(39,.58)+noise(9)*.13)*9)
    rock=.59+.093*noise(16,.54)+.072*noise(6)+.041*fine-.32*seams+.17*chips(940,5,3)
    dry=.52+.09*noise(16)+.058*fine+.24*chips(3300,6,.83)
    mud=.51+.11*noise(29)+.077*noise(7)+.048*fine+.18*chips(1530,6,2)
    snow=.54+.063*noise(19,3)+.043*noise(6,.5)+.028*fine
    return np.clip(np.stack([grass,sand,rock,dry,mud,snow])*255,0,255).astype("u1").tobytes()


if __name__=="__main__":
    OUT.write_bytes(build())

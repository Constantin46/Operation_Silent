"""Simula trayectos a 30 Hz sobre los JSON. No sustituye a la física del editor."""
from verificar import root, read, xy, rect, clear, scenes
import math
import json

class Vigilante:
    def __init__(self, data):
        self.data=data
        self.points=list(map(xy,data['points']))
        self.pos=self.points[0]
        self.index=1%len(self.points)
        self.t=0
        self.extra=[]
        self.wait=0
        self.facing=0

    def radio(self,path):
        assert not self.extra and not self.wait
        self.extra=path+[None]+path[-2::-1]+[self.pos]

    def step(self,dt):
        if self.wait>0:
            self.wait-=dt
            return
        if not self.extra and len(self.points)==1:
            self.t+=dt*self.data['speed']
            self.facing=math.radians(self.data['heading']+self.data['sweep']*math.sin(self.t))
            return
        p=self.extra[0] if self.extra else self.points[self.index]
        dist=math.dist(self.pos,p)
        if dist>1e-6:
            self.facing=math.atan2(p[1]-self.pos[1],p[0]-self.pos[0])
        if dist<=dt*1.5+1e-6:
            self.pos=p
            if self.extra:
                self.extra.pop(0)
                if self.extra and self.extra[0] is None:
                    self.wait=2
                    self.extra.pop(0)
            else:
                self.index=(self.index+1)%len(self.points)
        else:
            self.pos=tuple(a+(b-a)*dt*1.5/dist for a,b in zip(self.pos,p))

    def sees(self,pos,walls):
        d=math.dist(pos,self.pos)
        if d>self.data['range']:return False
        dx,dy=(a-b for a,b in zip(pos,self.pos))
        return dx*math.cos(self.facing)+dy*math.sin(self.facing)>=d*math.cos(math.radians(self.data['angle']*.5)) and clear(pos,self.pos,walls)

def simulate(n,path):
    data=json.loads(read(root/'Assets/_Project/Settings/Levels'/(scenes[n]+'.json')))
    blocks=data['blocks']
    walls=[rect(b,0) for b in blocks]
    solid=[rect(b,.32) for b in blocks]
    pos=xy(data['spawn'])
    guards=list(map(Vigilante,data['patrols']))
    hidden=off=taken=won=False
    elapsed=exposure=peak=0
    dt=1/30
    for i,action in enumerate(path):
        if isinstance(action,str):
            station=min(data['stations'],key=lambda s:math.dist(pos,xy(s['position'])))
            assert station['type']==action and math.dist(pos,xy(station['position']))<=1.35 and clear(pos,xy(station['position']),walls),(n,i,pos,station)
            if action=='radio':guards[station['guard']].radio(list(map(xy,station['route'])))
            if action=='hide':hidden=not hidden
            if action=='switch':
                off=True
                blocks=[b for b in blocks if b['type']!='gate']
                walls=[rect(b,0) for b in blocks]
                solid=[rect(b,.32) for b in blocks]
            if action==data['requiredItem']:
                assert n!=3 or off
                taken=True
            if action=='exit':won=taken
            continue
        if isinstance(action,tuple):
            assert not hidden
            assert clear(pos,action,solid),('choque',n,i,pos,action)
            steps=math.ceil(math.dist(pos,action)/(3*dt))
            goal=action
        else:
            steps=round(action/dt)
            goal=pos
        start=pos
        for frame in range(1,steps+1):
            elapsed+=dt
            pos=tuple(a+(b-a)*frame/steps for a,b in zip(start,goal))
            for g in guards:g.step(dt)
            seen=any(g.sees(pos,walls) for g in guards if not (off and g.data['camera'])) and not hidden
            exposure=exposure+dt if seen else 0
            peak=max(peak,exposure)
            if exposure>=.9999:return False,i,pos,round(elapsed,2)
    assert won and elapsed<data['limit']
    return True,round(elapsed,2),round(peak,3)

routes=[
[(7,3),(7,10),(8,10),(8,16),(11.5,16),'radio',(12,14),'hide',4,'hide',(12,12.8),(17,12.8),(17,4),(21,4),'card',(25.5,4),(25.5,10),(32,10),(32,17),'exit'],
[(6.5,21),(6.5,14),(2,14),(2,8),(6.5,8),(6.5,3),4.5,(13.5,3),(13.5,14),(10.5,14),(10.5,18.5),(17.3,18.5),'radio',(16.8,18.5),'hide',9.3,'hide',(16.8,20.5),(26.5,20.5),'card',(34.5,20.5),(34.5,11),(40.5,11),(40.5,5),(40,2.5),'exit'],
[(6,3),(6,13),(2.5,13),(2.5,20.8),(7,20.8),(7,22),'hide',3,'hide',(10.5,22),'radio',(15.5,22),(15.5,20),(20.5,20),(20.5,13.5),(19,13.5),(19,3),(21,3),'switch',(19,3),(19,13.5),(25,13.5),(25,16),(29,16),(29,22.5),(34.5,22.5),(34.5,16),'docs',(42,16),(42,10.5),(38,10.5),(38,5),(44,5),(44,2),'exit']]
if __name__=='__main__':
    for i,route in enumerate(routes,1):
        result=simulate(i,route)
        print(scenes[i],result)
        assert result[0]

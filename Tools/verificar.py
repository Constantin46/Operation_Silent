"""Comprobación de estructura, capas, recorridos y accesibilidad. Solo Python 3."""
import json, math, re
from collections import deque
from pathlib import Path

root = Path(__file__).resolve().parents[1]
assets = root / 'Assets'
scenes = ['MainMenu', 'Level1_Patio', 'Level2_Almacen', 'Level3_CentroControl']

def read(p):
    return p.read_text(encoding='utf-8')

def xy(p):
    return p['x'], p['y']

def interpolate(a,b):
    n = max(1,math.ceil(math.dist(a,b)*12))
    for i in range(n+1):
        yield tuple(x + (y-x)*i/n for x,y in zip(a,b))

def rect(block,margin):
    x,y=xy(block['center'])
    w,h=xy(block['size'])
    return x-w/2-margin, y-h/2-margin, x+w/2+margin, y+h/2+margin

def clear(a,b,walls):
    # Recorte exacto del segmento contra cada rectángulo dilatado.
    for x,y,X,Y in walls:
        low,high=0,1
        for start,end,minimum,maximum in zip(a,b,(x,y),(X,Y)):
            if start==end:
                if not minimum<=start<=maximum:
                    low,high=1,0
                    break
            else:
                u,v=(minimum-start)/(end-start),(maximum-start)/(end-start)
                low,high=max(low,min(u,v)),min(high,max(u,v))
        if low<=high: return False
    return True

def access(start,goals,blocks):
    walls=[rect(b,.34) for b in blocks]
    distances={start:0}
    queue=deque([start])
    while queue:
        x,y=here=queue.popleft()
        for p in ((x+.5,y),(x-.5,y),(x,y+.5),(x,y-.5)):
            if p not in distances and clear(here,p,walls):
                distances[p]=distances[here]+.5
                queue.append(p)
    for goal in goals:
        assert goal in distances, ('Objeto inaccesible',start,goal)
    return distances

def check(data):
    guards=data['patrols']
    walls=[rect(b,.34) for b in data['blocks']]
    places={s['type']:xy(s['position']) for s in data['stations']}
    assert {'exit','hide','radio',data['requiredItem']} <= set(places)
    paths=[]
    for g in guards:
        pts=[xy(p) for p in g['points']]
        edges=list(zip(pts,pts[1:]+pts[:1]))
        for a,b in edges: assert clear(a,b,walls),('Patrulla',a,b)
        paths.append(edges)
    for radio in (s for s in data['stations'] if s['type']=='radio'):
        idx=radio['guard']
        assert 0<=idx<len(guards) and not guards[idx]['camera']
        r=[xy(p) for p in radio['route']]
        for a,b in paths[idx]:
            for p in interpolate(a,b):
                assert clear(p,r[0],walls),('Desvío',p,r[0])
        for a,b in zip(r,r[1:]): assert clear(a,b,walls),('Radio',a,b)
        assert math.dist(r[-1],xy(radio['position']))<=3
    targets=[xy(s['position']) for s in data['stations']]
    start=xy(data['spawn'])
    length=0
    if 'switch' in places:
        assert any(g['camera'] for g in guards)
        # Excluir incluso la circunferencia completa, mayor que el cono real.
        cameras=[g for g in guards if g['camera']]
        safe=data['blocks']+[dict(center=g['points'][0],size=dict(x=2*g['range'],y=2*g['range'])) for g in cameras]
        length=access(start,[places['switch']],safe)[places['switch']]
        start=places['switch']
    blocks=[b for b in data['blocks'] if b['type']!='gate']
    item=places[data['requiredItem']]
    length+=access(start,targets,blocks)[item]
    length+=access(item,[places['exit']],blocks)[places['exit']]
    assert length/3 < data['limit']
    print(data['title'],': ruta geométrica',length,'m; patrullas y radios sin colisiones.')

def main():
    guids={}
    for p in assets.rglob('*'):
        if p.suffix=='.meta' or p.name.startswith('.'): continue
        meta=Path(str(p)+'.meta')
        guid=re.search('guid: ([a-f0-9]{32})',read(meta))[1]
        assert guid not in guids
        guids[guid]=p
    build=read(root/'ProjectSettings/EditorBuildSettings.asset')
    listing=re.findall(r'path: (.+)\n    guid: (\w+)',build)
    assert [Path(p).stem for p,g in listing]==scenes
    for p,g in listing:
        assert guids[g]==root/p
        text=read(root/p)
        refs=[guids[ref].name for ref in re.findall(r'guid: (\w+)',text)]
        assert 'Operation.cs' in refs and 'Plano.shader' in refs
        if Path(p).stem!='MainMenu':
            name=Path(p).stem+'.json'
            assert name in refs
            check(json.loads(read(assets/'_Project/Settings/Levels'/name)))
    print('Referencias de las cuatro escenas y',len(guids),'GUID correctos.')
if __name__=='__main__': main()

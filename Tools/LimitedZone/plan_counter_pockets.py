"""Offline B1 counter placement from the read-only Unity geometry snapshot.

This writes authoring data, never changes a Unity asset. Requires Shapely.
"""
from __future__ import annotations

import argparse
import json
import math
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'output/LimitedZone/B11Integration/python'))
from shapely.geometry import Point, Polygon, LineString, box
from shapely.geometry.polygon import orient


def body_polygon(zone):
    if zone['source'] == 'spline':
        if any(p['mode'] != 'Linear' for p in zone['points']):
            raise ValueError('Snapshot requires sampled curved geometry')
        return Polygon([(p['x'], p['y']) for p in zone['points']])
    x0, y0, x1, y1 = (zone[k] for k in ('minx', 'miny', 'maxx', 'maxy'))
    c = min(.08, min(x1-x0, y1-y0)*.1)
    return Polygon([(x0+c,y0),(x1-c,y0),(x1,y0+c),(x1,y1-c),
                    (x1-c,y1),(x0+c,y1),(x0,y1-c),(x0,y0+c)])


def right_edge(body, y):
    cut = body.intersection(LineString([(-10000,y),(10000,y)]))
    return None if cut.is_empty else cut.bounds[2]


def make_ear(body, y, scale, width_scale=1.0, height_scale=1.0):
    half_height=.30*scale*height_scale
    shoulder=.09*scale*height_scale
    miny,maxy=body.bounds[1],body.bounds[3]
    if y < miny+.08 or y > maxy-.08:
        return None
    xs=[right_edge(body,max(miny+.00001,min(maxy-.00001,y+d*(half_height+shoulder)))) for d in (-1,-.5,0,.5,1)]
    if any(x is None for x in xs):
        return None
    base=max(xs)
    left=min(xs)-.18*scale
    right=base+.92*scale*width_scale
    cut=.10*scale
    h=half_height
    s=shoulder
    ear=Polygon([(left,y-h-s),(base,y-h-s),(base+s,y-h),
                 (right-cut,y-h),(right,y-h+cut),(right,y+h-cut),
                 (right-cut,y+h),(base+s,y+h),(base,y+h+s),(left,y+h+s)])
    shape=body.union(ear)
    if shape.geom_type != 'Polygon' or not shape.is_valid or shape.interiors:
        return None
    # A calm central face, entirely inside the outer chamfers.
    cx=base+.52*scale*width_scale
    width=.62*scale*width_scale
    height=.30*scale*height_scale
    usable=box(cx-width/2,y-height/2,cx+width/2,y+height/2)
    if not shape.contains(usable):
        return None
    return shape,usable,cx,base,right


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('--input',type=Path,default=ROOT/'output/LimitedZone/B11Integration/before.json')
    parser.add_argument('--output',type=Path,default=ROOT/'output/LimitedZone/B11Integration/placements.json')
    args=parser.parse_args()
    snapshot=json.loads(args.input.read_text())
    art_path=args.input.with_name('nodes-art.json')
    if art_path.exists():
        art=json.loads(art_path.read_text())
        print('Using actual node-border radii from',art_path.name)
        snapshot['nodes']=art['nodes'] if isinstance(art,dict) else art
    nodes=[(Point(n['x'],n['y']),n['radius']) for n in snapshot['nodes']]
    edges=[LineString([(e['ax'],e['ay']),(e['bx'],e['by'])]) for e in snapshot['edges']]
    result=[]
    for zone in snapshot['zones']:
        body=body_polygon(zone)
        if not body.is_valid:
            raise ValueError('Invalid original body '+zone['id'])
        minx,miny,maxx,maxy=body.bounds
        center=(miny+maxy)/2
        scale=1.0
        width_scale=1.1 if zone['id']=='105782' else 1.0
        height_scale=.75 if zone['id'] in ('105782','89094') else 1.0
        # Large square keeps a slightly larger but still subordinate counter.
        if zone['id']=='92390': scale=1.12
        # Only nearby objects can intersect a candidate ear.
        nearby_nodes=[(p,r) for p,r in nodes if minx-1<p.x<maxx+3 and miny-2<p.y<maxy+2]
        nearby_edges=[e for e in edges if e.bounds[2]>minx-1 and e.bounds[0]<maxx+3 and e.bounds[3]>miny-2 and e.bounds[1]<maxy+2]
        # Existing connections already inside the old slab/rim are not a new
        # obstruction. Check all links against text, and only their previously
        # exposed portions against newly added stone (the internal union seam
        # is not a rendered border).
        exposed_edges=[e.difference(body.buffer(.12)) for e in nearby_edges]
        exposed_edges=[e for e in exposed_edges if not e.is_empty]
        ys=[center]
        # Keep center as first choice. Nonrectangular/dense zones may shift up/down.
        for i in range(1,181):
            ys.extend((center+.025*i,center-.025*i))
        candidates=[]
        for y in ys:
            made=make_ear(body,y,scale,width_scale,height_scale)
            if made is None: continue
            shape,usable,cx,base,right=made
            node_clear=min((usable.distance(p)-r for p,r in nearby_nodes),default=100)
            edge_clear=min((usable.distance(e)-.02 for e in nearby_edges),default=100)
            if node_clear<.065 or edge_clear<.055: continue
            new_area=shape.difference(body)
            new_node_clear=min((new_area.distance(p)-r for p,r in nearby_nodes if not body.intersects(p.buffer(r))),default=100)
            new_edge_clear=min((new_area.distance(e)-.02 for e in exposed_edges),default=100)
            if new_node_clear < .115 or new_edge_clear < .105: continue
            score=abs(y-center)*8
            candidates.append((score,y,shape,usable,cx,base,right,node_clear,edge_clear,new_node_clear,new_edge_clear))
        if not candidates:
            raise ValueError('No safe right pocket found: '+zone['id'])
        choice=min(candidates,key=lambda t:t[0])
        _,y,shape,usable,cx,base,right,nc,ec,newnc,newec=choice
        shape=orient(shape,sign=1.0)
        points=list(shape.exterior.coords)[:-1]
        if len(points)>128: raise ValueError('Contour exceeds shader capacity')
        result.append({
            'id':zone['id'],'name':zone['name'],'zoneX':zone['x'],'zoneY':zone['y'],
            'source':zone['source'],'points':[{'x':round(x,7),'y':round(yy,7)} for x,yy in points],
            'center':{'x':round(cx,7),'y':round(y,7)},
            'faceWidth':round(.70*scale*width_scale,7),'faceHeight':round(.42*scale*height_scale,7),
            'emSizeWorld':.21 if zone['id'] in ('105782','92390') else .1656,
            'pocket':{'x':round(cx,7),'y':round(y,7),'width':round(.70*scale*width_scale,7),'height':round(.42*scale*height_scale,7),
                      'usableWidth':round(.62*scale*width_scale,7),'usableHeight':round(.30*scale*height_scale,7),
                      'earRight':round(right,7),'attachmentX':round(base,7)},
            'text':{'fontWorldEm':round(.165*scale,7),'nextLevelWorldEm':round(.11*scale,7),
                    'lineHeight':round(.17*scale,7),'lineSpacing':round(.025*scale,7)},
            'clearance':{'nodes':round(nc,6),'connections':round(ec,6),'newEarToExternalNodes':round(newnc,6),'newEarToConnections':round(newec,6)},
            'centerOffsetY':round(y-center,7),
            'reason':'Right side, vertical center.' if abs(y-center)<.001 else 'Right side; shifted from vertical center to clear nodes/connections.',
            'originalBodyArea':round(body.area,6),'addedArea':round(shape.area-body.area,6)
        })
    args.output.parent.mkdir(parents=True,exist_ok=True)
    args.output.write_text(json.dumps({'coordinateFrame':'worldXY','placements':result},indent=2)+'\n')
    for p in result:
        po=p['pocket'];cl=p['clearance']
        print(f"{p['id']:>6} ({p['zoneX']:6.2f},{p['zoneY']:6.2f}) {p['source']:9} pocket=({po['x']:.3f},{po['y']:.3f}) dy={p['centerOffsetY']:+.3f} clearance node={cl['nodes']:.3f} edge={cl['connections']:.3f} points={len(p['points'])}")


if __name__=='__main__':
    main()

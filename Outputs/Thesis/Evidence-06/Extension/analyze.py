from pathlib import Path
from statistics import median
from collections import defaultdict
import csv, random
d=Path(__file__).resolve().parent
groups=defaultdict(list)
for r in csv.DictReader((d/'scale.csv').open()):
 groups[r['layout'],int(r['n']),int(r['budget']),r['mode'],int(r['round'])].append(r)
assert len(groups)==576
a=defaultdict(list)
for (layout,n,b,m,i),rows in sorted(groups.items()):
 assert int(rows[-1]['pending'])==0 and sum(int(r['new_paths']) for r in rows)==n
 assert len(rows)==(n+b-1)//b
 ms=[float(r['ms']) for r in rows]
 a[layout,n,b,m].append((sum(ms),max(ms),sum(int(r['direct']) for r in rows),sum(int(r['searches']) for r in rows)))
def ci(v):
 rng=random.Random(42)
 boot=sorted(median(rng.choices(v,k=len(v))) for _ in range(10000))
 return [round(x,4) for x in (median(v),boot[249],boot[9749])]
for layout,n,b,m in sorted(a):
 if m!='B':continue
 A,C=a[layout,n,b,'B'],a[layout,n,b,'C']
 delta=[x[0]-y[0] for x,y in zip(A,C)]
 print(layout,n,b,[round(median(c),5) for c in zip(*A)][:2],[round(median(c),5) for c in zip(*C)],sum(x>0 for x in delta),ci(delta) if b==16 or n==128 else '')
import base64
from collections import deque,Counter
from functools import lru_cache
maps={r['seed']:base64.b64decode(r['terrain']) for r in csv.DictReader((d/'atlas.csv').open())}
@lru_cache(None)
def bfs(seed,start):
 grid=maps[seed];dist={start:0};queue=deque([start])
 while queue:
  u=queue.popleft()
  for v in [u-1,u+1,u-128,u+128]:
   if 0<=v<len(grid) and abs(u%128-v%128)<=1 and grid[v] and v not in dist:
    dist[v]=dist[u]+1;queue.append(v)
 return dist
data=list(csv.DictReader((d/'routes.csv').open()))
assert len(data)==512
scores=defaultdict(list);used=Counter()
for row in data:
 seed=row['seed'];mode=row['mode'];start=int(row['start']);goal=int(row['goal']);path=[start]+list(map(int,row['path'].split()))
 assert path[-1]==goal and all(maps[seed][x] for x in path)
 steps=[abs(x//128-y//128)+abs(x%128-y%128) for x,y in zip(path,path[1:])]
 assert max(steps)<=1
 opt=bfs(seed,start)[goal]
 scores[seed,mode].append((opt,sum(steps)-opt))
 if row['unit']=='0':used[seed,mode]+=int(row['direct'])
for k,vals in scores.items():
 print(k,len(vals),min(vals),max(vals),Counter(y for x,y in vals),used[k],max(y/x for x,y in vals))
print('rows',sum(map(len,groups.values())),'requests',sum(k[1] for k in groups))

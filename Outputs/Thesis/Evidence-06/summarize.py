from pathlib import Path
import csv,statistics as st, math
from collections import Counter
d=Path(__file__).resolve().parent
def read(name):
 with (d/name).open(encoding='utf-8-sig') as f:return list(csv.DictReader(f))
def med(rows,col):return st.median(float(r[col]) for r in rows)
def p95(rows,col):return sorted(float(r[col]) for r in rows)[math.ceil(len(rows)*.95)-1]
t=read('timings.csv')
assert len(t)==900
for s,n in sorted(set((r['scenario'],int(r['units'])) for r in t)):
 a=[r for r in t if r['scenario']==s and int(r['units'])==n]
 groups=[[r for r in a if r['mode']==m] for m in ('reset','stamp','shared')]
 assert all(len(g)==30 for g in groups)
 print(s,n,[(round(med(g,'ms'),6),p95(g,'ms'),sum(float(r['ms'])>16.67 for r in g)) for g in groups], [med(groups[2],k) for k in ('fields','direct','searches')])
print('max allocation',max(int(r['allocated_main_bytes']) for r in t))
r=read('routes.csv')
assert len(r)==3200
sol=[v for v in r if int(v['reference_steps'])>=0]
assert all((v['reached']=='True')==(int(v['reference_steps'])>=0) for v in r)
print('solvable',len(sol),'direct per batch summed',sum(int(v['direct_in_batch']) for v in r if v['unit']=='0'))
print('exceptions',[(v['map'],v['unit'],v['reference_steps'],v['actual_steps']) for v in sol if v['reference_steps']!=v['actual_steps']])
f=read('march.csv')
assert len(f)==120
for s in ('Open','Bridge','Block'):
 g=[v for v in f if v['layout']==s]
 for mode in ('stamp','shared'):
  b=[v for v in g if v['mode']==mode]
  assert len(b)==20 and all(int(v['arrived'])==16 for v in b)
  print(s,mode, [med(b,x) for x in ('ticks','order_ms','replan_ms','p95_ms','searches','fields','direct')],set(v['ticks'] for v in b))
 for col in ['order_ms']+(['replan_ms'] if s=='Block' else []):
  pairs={int(v['pair']):{} for v in g}
  for v in g:pairs[int(v['pair'])][v['mode']]=float(v[col])
  delta=[p['stamp']-p['shared'] for p in pairs.values()]
  print(col, 'faster',sum(x>0 for x in delta),'paired median ms',st.median(delta))

maps=read('maps.csv')
assert len(maps)==100 and all(r['valid']==r['same']=='True' for r in maps)
print('Attempts, zero based:',Counter(r['attempt'] for r in maps))
for col in ['grass','water','max_path','trees','gold','sheep','gateways']:
 vals=[int(r[col]) for r in maps]
 print(col,min(vals),st.median(vals),max(vals))
tests=read('tests.csv')
print('Edit Mode:',Counter((r['suite'],r['status']) for r in tests))
assert len(tests)==398 and all(r['status']=='Passed' for r in tests)
for s in ('short','open','wall','split'):
 a=[r for r in t if r['scenario']==s and r['units']=='16']
 A,B,C=[med([r for r in a if r['mode']==m],'ms') for m in ('reset','stamp','shared')]
 print(s,'C vs A, C vs B (%)',100*(1-C/A),100*(1-C/B))

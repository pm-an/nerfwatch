import sys,random
sys.path.insert(0,'runner')
from verdict import verdict
def series(seed,drop,sd,per,days=24):
    r=random.Random(seed); return [{"day":f"d{d:02}","stage":"5","correctness":.987-(drop if d>=10 else 0)+r.gauss(0,sd),"findings":max(0,r.gauss(1.5,.8))} for d in range(days) for _ in range(per)]
for sd in (.006,.012):
    for per in (1,2):
        for drop in (0,.01,.015,.045):
            got=[verdict(series(i,drop,sd,per),series(900+i,0,sd,per)) for i in range(12)]
            print('sd',sd,'runs a day',per,'drop',drop,'drift',got.count('drift'),'watch',got.count('watch'),'of 12')

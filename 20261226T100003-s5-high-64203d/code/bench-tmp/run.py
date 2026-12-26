import subprocess,sys,os
os.chdir(os.path.dirname(os.path.abspath(__file__)))
a=sys.argv[1:]; P=4
ps=[subprocess.Popen(["dotnet",f"bin/{a[0]}/net10.0/bench.dll",*a[1:]],stdout=subprocess.PIPE,text=True,env={**os.environ,"SH":str(i),"OF":str(P)}) for i in range(P)]
known={};res=[];base={};t=0
if os.path.exists("best.txt"):
  for l in open("best.txt"): k,r=map(int,l.split()); known[k]=r
for p in ps:
  for l in p.communicate()[0].splitlines():
    f=l.split()
    if f[0]=="B": base[int(f[1])]=int(f[2])
    elif f[0]=="R": k,c=int(f[1]),int(f[2]); res.append((k,c)); known[k]=min(c,known.get(k,c))
    elif f[0]=="T": t=max(t,float(f[1]))
  assert p.returncode==0
open("best.txt","w").write("".join(f"{k} {r}\n" for k,r in sorted(known.items())))
sc=[(k,1 if base[k]==known[k] else (base[k]-c)/(base[k]-known[k])) for k,c in res]
m=lambda x:sum(x)/max(1,len(x))
print(" ".join(a),"mean %.4f"%m([s for _,s in sc]),["%.4f"%m([s for k,s in sc if k%3==j]) for j in range(3)],"worst %.3f"%min(s for _,s in sc),"opt %d/%d"%(sum(s==1 for _,s in sc),len(sc)),"maxT %.1f"%t,flush=True)

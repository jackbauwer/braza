# Compila uma folha de compassos no mapa do BRASA e confere.  uso: python testes/gera_mapa.py folha.txt saida.guitarra.txt [conferencia.txt]
import io, sys
from fractions import Fraction as Fr
def num(s): return Fr(s) if s else Fr(1)
folha, saida = sys.argv[1], sys.argv[2]
tit='?'; tempos=[]; sigs=[]; taps=[]; marco=None; inicio=None; aj=[]; B={}; erros=[]; avisos=[]; secs=[]
for ln,l in enumerate(io.open(folha,encoding='utf-8-sig'),1):
    l=l.split('#')[0].strip()
    if not l: continue
    a=l.split(None,1); k=a[0]; r=a[1] if len(a)>1 else ''
    try:
        if k=='titulo': tit=r
        elif k=='tempo': p,b=r.split(); n,_,o=p.partition('@'); tempos.append((int(n),Fr(o or 0),Fr(b)))
        elif k=='compasso': n,s=r.split(); x,y=s.split('/'); sigs.append((int(n),int(x),int(y)))
        elif k=='inicio': inicio=float(r)
        elif k=='toque': n,s=r.split(); taps.append((int(n),Fr(s)))
        elif k=='marco': n,t=r.split(None,1); marco=(int(n),t)
        elif k=='ajustes': aj=[int(x) for x in r.split()]
        elif k=='parte': n,t=r.split(None,1); secs.append((int(n),t))
        elif k=='b':
            h,t=r.split(':',1); x,_,y=h.strip().partition('-')
            for n in range(int(x),int(y or x)+1):
                if n in B: erros.append('linha %d: compasso %d repetido'%(ln,n))
                B[n]=t.strip()
        else: erros.append('linha %d: nao entendi "%s"'%(ln,k))
    except Exception as e: erros.append('linha %d: %s'%(ln,e))
def cur(L,n):
    v=None
    for x in sorted(L):
        if x[0]<=n: v=x
    return v
tempos.sort(); N=max(B) if B else 0
for n in range(1,N+1):
    if n not in B: erros.append('falta o compasso %d'%n)
if erros or not tempos or not sigs: print('\n'.join(erros) or 'faltam tempo/compasso'); sys.exit(1)
def res(n,d=0):
    t=B[n]
    if t.startswith('='): return res(int(t[1:]),d+1) if d<20 else ''
    return t
T=0.0; ini={}; beats=[]; notes=[]; bi={}; at={}; perAt=[]; bpm=None; ant=None
for n in range(1,N+1):
    _,x,y=cur(sigs,n); want=Fr(16*x,y); peso=6 if y==8 and x%3==0 else 4; tp=cur(taps,n); tp=tp[1] if tp else Fr(peso)
    ini[n]=T; seg=[(o,b) for (m,o,b) in tempos if m==n]
    if seg and seg[0][0]==0: bpm=seg.pop(0)[1]
    if bpm is None: print('sem andamento no compasso 1'); sys.exit(1)
    pts=[(Fr(0),T,bpm)]
    for o,b in seg: q=pts[-1]; pts.append((o,q[1]+float((o-q[0])*15/q[2]),b)); bpm=b
    def sec(p):
        q=[z for z in pts if z[0]<=p][-1]; return q[1]+float((p-q[0])*15/q[2])
    p=Fr(0); c=0; g=0
    for tk in res(n).split():
        try:
            if tk[0]=='.': p+=num(tk[1:]); g=0; continue
            if tk[0]=='~':
                d=num(tk[1:])
                if not ant: erros.append('compasso %d: "~" sem nota antes'%n)
                else:
                    for z in ant: z[1]+=sec(p+d)-sec(p)
                p+=d; continue
            curta=tk.endswith('!'); t,_,d=tk.rstrip('!').partition(':'); d=num(d)
            if not t or any(z not in '12345' for z in t) or len(set(t))!=len(t) or len(t)>3: raise ValueError('trilhas')
            w=(2 if p%peso==0 else 1 if p%2==0 else .5 if p%1==0 else 0)+(1 if p==0 else 0); ant=[]
            for z in t: q=[sec(p),sec(p+d)-sec(p),int(z)-1,w,curta]; notes.append(q); ant.append(q)
            p+=d; c+=1
        except Exception as e: erros.append('compasso %d: "%s" invalido (%s)'%(n,tk,e))
    if p!=want: erros.append('compasso %d: soma %s, esperado %s'%(n,p,want))
    at[n]=c; k=Fr(0); bi[n]=len(beats)
    while k<want: beats.append(sec(k)); k+=tp
    T=sec(want)
if marco is None: erros.append('falta marco')
else:
    m=bi.get(marco[0],0); g=[beats[i+1]-beats[i] for i in range(m)]
    if m<12: erros.append('marco cedo demais: so %d toques antes dele, minimo 12'%m)
    if g and max(g)-min(g)>.002: avisos.append('toques antes do marco nao sao regulares: %.3f a %.3f s'%(min(g),max(g)))
if len(aj)!=5: erros.append('ajustes precisa de 5 compassos')
for n in aj:
    if n not in bi: erros.append('ajuste fora da musica'); continue
    g=[beats[i+1]-beats[i] for i in range(bi[n],min(len(beats)-1,bi[n]+15))]
    if len(g)<14 or max(g)-min(g)>.002: erros.append('ajuste no compasso %d: precisa de 15 toques regulares depois dele'%n)
ts=sorted({round(z[0],4) for z in notes})
for a,b in zip(ts,ts[1:]):
    if b-a<.045: avisos.append('notas a %.0f ms em %.2f s'%((b-a)*1000,a))
if len(sys.argv)>3:
    C={}
    for l in io.open(sys.argv[3],encoding='utf-8-sig'):
        l=l.split('#')[0].split()
        if l: C[int(l[0])]=int(l[1])
    for n in range(1,N+1):
        if n not in C: erros.append('conferencia: falta o compasso %d'%n)
        elif C[n]!=at[n]: erros.append('conferencia: compasso %d tem %d ataques na releitura e %d na folha'%(n,C[n],at[n]))
print('\n'.join(erros)); print('\n'.join('aviso: '+a for a in avisos[:40]))
print('compassos %d, fim %.2f s, ataques %d, notas %d, longas %d'%(N,T,len(ts),len(notes),sum(1 for z in notes if z[1]>=.4 and not z[4])))
for n,t in secs: print('  c.%d  %d:%05.2f  %s'%(n,ini[n]//60,ini[n]%60,t))
vz=[]; a=0.0
for x in ts+[T]:
    if x-a>4: vz.append('%.1f-%.1f s'%(a,x))
    a=x
print('vazios acima de 4 s:',', '.join(vz) or 'nenhum')
if erros: print('ERROS: %d. Mapa nao gravado.'%len(erros)); sys.exit(1)
o=['BRASA guitarra','titulo '+tit,'fim %.4f'%T,'ajustes '+' '.join('%.4f'%ini[n] for n in aj),'marco %d %s'%(bi[marco[0]],marco[1])]+['bpm %.4f'%float(tempos[0][2])]+(['inicio %.4f'%inicio] if inicio is not None else [])+['batida %.5f'%b for b in beats]
notes.sort(key=lambda z:(z[0],z[2]))
o+=['nota %.5f %.3f %d %.1f'%(t,d*.85 if d>=.4 and not s else 0,l,w) for t,d,l,w,s in notes]
io.open(saida,'w',encoding='utf-8',newline='\n').write('\n'.join(o)+'\n'); print('mapa gravado em',saida)

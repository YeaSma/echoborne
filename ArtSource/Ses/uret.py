"""Echoborne sesleri: hepsi burada sentezlenir (numpy), indirilen örnek yok. python -B uret.py <çıktı klasörü>
Efektler mono 44,1 kHz 16 bit WAV; müzik stereo, dikişsiz döngü (ffmpeg ile ogg'ye çevrilir)."""
import sys, os, wave
import numpy as np
SR = 44100
def n(sn): return int(sn*SR)
def ekse(sn): return np.arange(n(sn))/SR
def gurultu(sn, t): return np.random.default_rng(t).standard_normal(n(sn))
def suz(x, f1, f2, egim=2.0):   # FFT ile bant; kenarlar yumuşak
    X = np.fft.rfft(x, axis=-1); f = np.fft.rfftfreq(x.shape[-1], 1/SR)+1e-6; g = np.ones_like(f)
    if f1: g /= np.sqrt(1+(f1/f)**(2*egim))
    if f2: g /= np.sqrt(1+(f/f2)**(2*egim))
    return np.fft.irfft(X*g, x.shape[-1], axis=-1)
def gezen(x, fc, q=1.2):        # merkez frekansı zamanla değişen bant süzgeci (durum değişkenli)
    y = np.empty_like(x); lo = bd = 0.0; k = 2*np.sin(np.pi*np.minimum(np.broadcast_to(fc, x.shape), 7000)/SR)
    for i in range(len(x)):
        lo += k[i]*bd; hi = x[i]-lo-bd/q; bd += k[i]*hi; y[i] = bd
    return y
def zarf(t, yuksel, sonum): return np.minimum(1, t/yuksel)*np.exp(-np.maximum(0, t-yuksel)/sonum)
def kapan(x, sn=.01): k = n(sn); x = x.copy(); x[-k:] *= np.linspace(1, 0, k); return x
def kayan(t, f0, f1, tau): f = f1+(f0-f1)*np.exp(-t/tau); return np.sin(2*np.pi*np.cumsum(f)/SR)
def doyur(x, k): return np.tanh(x*k)/np.tanh(k)
def ekle(hedef, x, at, g=1.0):
    i = n(at); m = min(len(x), len(hedef)-i)
    if m > 0: hedef[i:i+m] += x[:m]*g
def oda(x, sn, kar, t, koyu=2500):   # taş oda yankısı: sönen gürültüyle evrişim
    h = suz(gurultu(sn, t), 150, koyu)*np.exp(-ekse(sn)/(sn/5)); h /= np.sqrt((h**2).sum()); L = len(x)+len(h)
    y = np.fft.irfft(np.fft.rfft(x, L)*np.fft.rfft(h, L), L); y[:len(x)] += x/kar if kar else 0; return y*(kar or 1)

def tas(t, f, sn=.25, sert=1.0):   # tek taş çarpması: kısa kırık gürültü + uyumsuz çınlamalar
    e = ekse(sn); r = np.random.default_rng(t); y = suz(r.standard_normal(len(e)), f*.8, f*6)*np.exp(-e/.012)*sert
    for k, g in ((1, 1), (1.83, .6), (2.71, .4), (4.1, .2)): y += g*np.sin(2*np.pi*f*k*(1+r.uniform(-.03, .03))*e+r.uniform(0, 6))*np.exp(-e/(.045/k**.5))*.7
    return y
def tas_yagmuru(sn, adet, t, yogun, f1=140, f2=600, kal=.0):
    r = np.random.default_rng(t); y = np.zeros(n(sn+.4))
    for i in range(adet):
        u = yogun(r.random()); f = np.exp(r.uniform(np.log(f1), np.log(f2))); ekle(y, tas(t*97+i, f), u*sn, r.uniform(.25, 1)*(300/f)**.4)
    return y
def kizgin(sn, t, yogun=30):       # lav: koyu uğultu + cızırtı + patlayan kabarcıklar
    e = ekse(sn); r = np.random.default_rng(t); y = suz(r.standard_normal(len(e)), 60, 380)*1.0+suz(r.standard_normal(len(e)), 2000, 6000, 3)*.09*(1+.6*suz(r.standard_normal(len(e)), 1, 12)/.03*.05)
    for _ in range(int(yogun*sn)):
        f = r.uniform(120, 420); k = ekse(.07); ekle(y, np.sin(2*np.pi*(f*k+f*4*k*k))*np.exp(-k/.018), r.uniform(0, max(.01, sn-.07)), r.uniform(.2, .9))
    return y

def savurma(t, sn, a, b, guc):
    e = ekse(sn); u = e/sn; can = np.sin(np.pi*np.clip(u, 0, 1)**.7)**2; fc = a+(b-a)*np.sin(np.pi*u**.8)
    y = gezen(gurultu(sn, t), fc, 2.2)*can*guc+gezen(gurultu(sn, t+50), fc*2.3, 3)*can*.35
    y = suz(y, 180, 2600, 3)*1.5
    return y+np.sin(2*np.pi*np.cumsum(1650+500*np.sin(np.pi*u))/SR)*can**3*.05   # ruh kılıcının ince tınısı
def isabet(t):                     # çelik taşa değer
    e = ekse(.42); r = np.random.default_rng(t); y = tas(t, 260, .42, 1.5)*1.1+kayan(e, 190, 70, .03)*np.exp(-e/.06)
    for f, g, s in ((2130, .28, .07), (3370, .2, .05), (5210, .13, .035), (1240, .16, .09)): y += g*np.sin(2*np.pi*f*(1+r.uniform(-.02, .02))*e)*np.exp(-e/s)
    return doyur(y, 1.3)
def adim(t):
    e = ekse(.16); r = np.random.default_rng(t); return suz(r.standard_normal(len(e)), 350, 1500, 3)*zarf(e, .004, .018)*.5+kayan(e, 130, 70, .02)*np.exp(-e/.03)*.8+suz(r.standard_normal(len(e)), 900, 3000, 3)*zarf(np.maximum(e-.03, 0), .01, .02)*.22
def yuvarlan():
    e = ekse(.45); y = suz(gezen(gurultu(.45, 5), 350+500*np.sin(np.pi*e/.45), 1.2), 120, 1400, 3)*1.4*np.sin(np.pi*e/.45)**1.5*1.2; ekle(y, adim(91), .07, .9); ekle(y, adim(92), .28, .8); return y
def darbe(t):
    e = ekse(.3); return doyur(kayan(e, 170, 55, .035)*np.exp(-e/.08)*1.2+suz(gurultu(.3, t), 300, 1800)*zarf(e, .002, .03)*.8, 1.6)
def olum():
    e = ekse(2.2); y = kayan(e, 110, 38, .5)*np.exp(-e/.7)
    for i, f in enumerate((440, 415.3, 329.6, 220)): y += .22*np.sin(2*np.pi*f*e*(1-.02*e))*zarf(e, .02+.1*i, .7)
    return oda(y+darbe(7).tolist()[0]*0, 1.6, .9, 8)
def vurma():                       # golem yumruğu yere iner
    e = ekse(1.1); y = kayan(e, 120, 34, .07)*np.exp(-e/.28)*1.7+suz(gurultu(1.1, 11), 40, 260)*np.exp(-e/.16)*1.3; ekle(y, tas_yagmuru(.5, 16, 12, lambda u: u**2), .01, .5)
    return oda(doyur(y, 1.5), .9, 1.0, 13)
def agir_savur():
    e = ekse(.6); u = e/.6; return suz(gezen(gurultu(.6, 21), 120+420*np.sin(np.pi*u), 1.5), 50, 700, 3)*np.sin(np.pi*u)**2*2+np.resize(tas_yagmuru(.5, 8, 22, lambda u: u, 120, 300), len(e))*.18
def toplan(): y = tas_yagmuru(1.5, 46, 31, lambda u: u**.5); e = np.arange(len(y))/SR; y += suz(np.random.default_rng(32).standard_normal(len(y)), 30, 130)*np.clip(e/1.5, 0, 1)**2*np.exp(-np.maximum(e-1.5, 0)/.08)*1.1; ekle(y, tas(33, 110, .4, 1.6), 1.46, 1.6); return oda(y, .7, 1.1, 34)
def dagil(): y = tas_yagmuru(1.3, 48, 41, lambda u: u**1.9); ekle(y, vurma(), 0, .55); return oda(y, .8, 1.1, 42)
def firlat(): e = ekse(.5); return suz(gezen(gurultu(.5, 51), 900*np.exp(-e/.2)+180, 1.3), 80, 1500, 3)*zarf(e, .02, .14)*2+kayan(e, 240, 80, .08)*np.exp(-e/.1)*.8
def dusus(t): e = ekse(1.0); y = kayan(e, 150, 45, .05)*np.exp(-e/.13)*1.4+kizgin(1.0, t, 45)*np.exp(-e/.28)*.9; return doyur(y, 1.3)
def huzme():                       # göz lavı: dikişsiz 2 sn döngü
    y = kizgin(2.5, 61, 55)*.8; e = ekse(2.5); y += doyur(np.sin(2*np.pi*55*e)+.6*np.sin(2*np.pi*82.5*e+np.sin(2*np.pi*6*e)), 2)*.5; return dongu(y, 2.0)
def sarj(): e = ekse(1.0); return suz(gezen(gurultu(1.0, 71), 200+1500*e**2, 4), 100, 2500, 3)*e**2*1.2+np.sin(2*np.pi*np.cumsum(90+260*e**2)/SR)*e**1.5*.5
def sandik(): y = np.zeros(n(1.5)); e = ekse(.55); ekle(y, np.sign(np.sin(2*np.pi*np.cumsum(38+22*e)/SR))*.25*np.sin(np.pi*e/.55)+0, .05); y = suz(y, 180, 2200)*1.8; ekle(y, tas(81, 200, .3), .58, .8); [ekle(y, np.sin(2*np.pi*f*ekse(.7))*np.exp(-ekse(.7)/.22), .62+.09*i, .3) for i, f in enumerate((1318.5, 1568, 2093))]; return oda(y, .6, 1.4, 82)
def kapi(): e = ekse(2.1); y = suz(gurultu(2.1, 91), 50, 420)*np.sin(np.pi*np.clip(e/2.0, 0, 1))**.5*(1+.5*np.sign(np.sin(2*np.pi*9*e)))*.9; [ekle(y, tas(92+i, 620, .3, .7), .1+i*.21, .4) for i in range(9)]; ekle(y, tas(99, 90, .5, 1.5), 1.9, 1.6); return oda(y[:n(2.1)], .9, 1.0, 93)
def kaya(): y = tas_yagmuru(1.1, 30, 101, lambda u: .55+u*.45, 70, 260); ekle(y, vurma(), .6, .8); return oda(y, 1.0, 1.0, 102)

def dongu(x, sn):                  # fazlalık başa karıştırılır, son örnek ilk örneğe akar
    L = n(sn); k = x.shape[-1]-L; y = x[..., :L].copy(); w = np.linspace(0, 1, k); y[..., :k] = y[..., :k]*np.sqrt(w)+x[..., L:]*np.sqrt(1-w); return y

# --- müzik: re minör, 84 vuruş/dk, 16 ölçü. Üç katman aynı uzunlukta, aynı anda çalınır, oyunda kısılıp açılır.
VUR = 60/84; BOY = 64*VUR
def sarkma(x): L = n(BOY); y = x[..., :L].copy(); k = x.shape[-1]-L; y[..., :k] += x[..., L:]; return y   # kuyruk başa sarar
def nota(m): return 440*2**((m-69)/12)
def ped(m, sn, t, parlak):         # hafif akortsuz yaylı benzeri ped
    e = ekse(sn+2.5); r = np.random.default_rng(t); z = np.minimum(1, e/1.6)*np.minimum(1, np.maximum(0, (sn+2.4-e)/2.4)); o = []
    for _ in range(2):
        y = 0
        for c in (-7, 0, 6):
            f = nota(m)*2**((c+r.uniform(-2, 2))/1200); fi = r.uniform(0, 6)
            for h in range(1, 9): y = y+np.sin(2*np.pi*f*h*e+fi*h)/h**(2.1-parlak)
        o.append(y*z)
    return np.array(o)
AKOR = [(38, 45, 53, 57), (34, 46, 53, 58), (43, 46, 50, 58), (33, 45, 49, 57)]   # Dm, Bb, Gm, A
def ortam():
    x = np.zeros((2, n(BOY+6)))
    for i in range(4):
        for k, m in enumerate(AKOR[i]):
            p = ped(m, 16*VUR, 200+i*9+k, .1); a = n(i*16*VUR); L = min(p.shape[1], x.shape[1]-a); x[:, a:a+L] += p[:, :L]*(.5 if k == 0 else .22)
    r = np.random.default_rng(300)   # uzak, seyrek çan: yankı fikri
    for b, m in ((6, 74), (7.5, 77), (22, 74), (23.5, 70), (38, 70), (39.5, 74), (54, 73), (55.5, 69)):
        for q in range(4):
            e = ekse(3.2); g = .16*.5**q; y = (np.sin(2*np.pi*nota(m)*e)+.4*np.sin(2*np.pi*nota(m)*2.76*e)*np.exp(-e/.3))*zarf(e, .005, .9)*g; s = .5+.35*(-1)**q; a = n(b*VUR+q*.42); L = min(len(y), x.shape[1]-a); x[0, a:a+L] += y[:L]*s; x[1, a:a+L] += y[:L]*(1-s)
    w = np.stack([suz(np.random.default_rng(310+c).standard_normal(x.shape[1]), 90, 420, 3) for c in (0, 1)]); e = np.arange(x.shape[1])/SR
    return sarkma(x)*.8+(w*(.10+.05*np.sin(2*np.pi*e*4/BOY)))[:, :n(BOY)]
def davul(f, sn, t, g): e = ekse(sn); return (kayan(e, f*2.2, f, .03)*np.exp(-e/(sn/4))+suz(gurultu(sn, t), 80, 900)*np.exp(-e/.03)*.5)*g
def savas():
    x = np.zeros((2, n(BOY+3)))
    def koy(y, b, pan=.5):
        a = n(b*VUR); L = min(len(y), x.shape[1]-a); x[0, a:a+L] += y[:L]*(1-pan)*1.4; x[1, a:a+L] += y[:L]*pan*1.4
    for bar in range(16):
        for b, g in ((0, 1), (.75, .55), (1.5, .8), (2, .9), (2.75, .5), (3.5, .7)): koy(davul(52, .7, 400+bar, g), bar*4+b)
        for b in (1, 3): koy(davul(96, .35, 430+bar, .55), bar*4+b, .62)
        for s in range(8): koy(tas(440+s, 900+60*(s % 3), .08)*(.10+.06*(s % 2)), bar*4+s*.5, .3+.4*(s % 2))
        if bar % 4 == 3: [koy(davul(70+9*i, .3, 460+i, .6), bar*4+3+i*.25, .3+.13*i) for i in range(4)]
        kok = AKOR[bar//4][0]+(12 if AKOR[bar//4][0] < 36 else 0)   # sekizlik bas
        for s, d in enumerate((0, 0, 12, 0, 0, 7, 0, 3 if bar % 2 else 10)):
            e = ekse(.34); f = nota(kok+d); y = sum(np.sin(2*np.pi*f*h*e)/h for h in range(1, 10))*zarf(e, .006, .12); koy(suz(y, 0, 900)*.42, bar*4+s*.5)
    return sarkma(x)
def boss():
    x = np.zeros((2, n(BOY+6)))
    for i in range(4):
        for yar in range(2):
            for k, m in enumerate((AKOR[i][0]+12, AKOR[i][1]+(1 if yar else 0)+12, AKOR[i][0]+24)):   # ikinci yarıda yarım ses gerilim
                p = doyur(ped(m, 7*VUR, 500+i*9+k+yar*40, .75)*.7, 1.5); a = n((i*16+yar*8)*VUR); L = min(p.shape[1], x.shape[1]-a); x[:, a:a+L] += p[:, :L]*.22
        for b in range(0, 16, 4): y = davul(38, 1.6, 600+i*4+b, 1.1); a = n((i*16+b)*VUR); L = min(len(y), x.shape[1]-a); x[:, a:a+L] += y[:L]
    return sarkma(x)

def yaz(yol, x, tepe):
    x = np.atleast_2d(x); x = x-x.mean(axis=1, keepdims=True); x = x/np.abs(x).max()*tepe
    if x.shape[0] == 1 and 'Huzme' not in yol: x[:, :44] *= np.linspace(0, 1, 44)   # 1 ms: ilk örnekte çıt olmasın
    with wave.open(yol, 'wb') as w: w.setnchannels(x.shape[0]); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x.T*32767).astype('<i2').tobytes())
    kare = x[0][:len(x[0])//2048*2048].reshape(-1, 2048); rms = np.sqrt((x**2).mean()); F = np.abs(np.fft.rfft(x[0])); f = np.fft.rfftfreq(len(x[0]), 1/SR)
    print('%-14s %5.2f sn  rms %5.1f dB  en gür kare %5.1f dB  ağırlık merkezi %5.0f Hz  baş-son fark %.3f' % (os.path.basename(yol)[:-4], x.shape[1]/SR, 20*np.log10(rms), 20*np.log10(np.sqrt((kare**2).mean(1)).max()+1e-9), (F**2*f).sum()/(F**2).sum(), abs(x[0, 0]-x[0, -1])))
SES = {**{'Savur%d' % (i+1): (lambda i=i: savurma(100+i, (.24, .24, .32)[i], (500, 600, 380)[i], (2300, 2700, 2000)[i], (1, 1, 1.3)[i])) for i in range(3)},
 'Don': lambda: savurma(110, .5, 400, 2400, 1.3), 'Isabet1': lambda: isabet(120), 'Isabet2': lambda: isabet(121), 'Isabet3': lambda: isabet(122),
 **{'Adim%d' % (i+1): (lambda i=i: adim(130+i)) for i in range(4)}, 'Yuvarlan': yuvarlan, 'Darbe1': lambda: darbe(140), 'Darbe2': lambda: darbe(141), 'Olum': olum,
 'GolemVur': vurma, 'GolemSavur': agir_savur, 'GolemToplan': toplan, 'GolemDagil': dagil, 'LavFirlat': firlat, 'LavDus1': lambda: dusus(150), 'LavDus2': lambda: dusus(151),
 'LavHuzme': huzme, 'LavSarj': sarj, 'Sandik': sandik, 'Kapi': kapi, 'Kaya': kaya}
if __name__ == '__main__':
    o = sys.argv[1]; os.makedirs(o, exist_ok=True); istek = sys.argv[2:]
    for ad, f in SES.items():
        if not istek or ad in istek: x = f(); yaz(os.path.join(o, ad+'.wav'), x if ad == 'LavHuzme' else kapan(x, .02), .85)
    for ad, f in (('MuzikOrtam', ortam), ('MuzikSavas', savas), ('MuzikBoss', boss)):
        if not istek or ad in istek: yaz(os.path.join(o, ad+'.wav'), f(), .8)

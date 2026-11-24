"""Original procedural horror finale cues. Python/NumPy/SciPy source. No external sample files.
Output: 44.1 kHz mono 16-bit PCM WAV for Unity Resources/HauntedFinales.
"""
from pathlib import Path
import numpy as np
from scipy.signal import butter, sosfilt, fftconvolve
from scipy.io.wavfile import write

FS=44100
rng=np.random.default_rng(2435)
BASE=Path(__file__).resolve().parents[1]/'Assets/Resources/HauntedFinales'
BASE.mkdir(parents=True,exist_ok=True)

def add(a,part,at):
    i=int(at*FS); end=min(len(a),i+len(part));
    if end>i:a[i:end]+=part[:end-i]

def env(n, attack=.04,release=.4):
    t=np.arange(n)/FS; d=n/FS
    return np.clip(t/max(attack,.0001),0,1)**1.2*np.clip((d-t)/max(release,.0001),0,1)**1.25

def drone_note(f,d,amp=.2,detune=.004,attack=.09,release=.6):
    n=int(FS*d);t=np.arange(n)/FS
    x=np.zeros(n)
    for k,w in ((1,1),(2,.51),(3,.24),(4,.14),(5,.08),(6,.055)):
        x+=w*(.55*np.sin(2*np.pi*f*k*t) + .225*np.sin(2*np.pi*f*k*(1+detune)*t+.15*k)+.225*np.sin(2*np.pi*f*k*(1-detune)*t-.17*k))
    x+=.08*np.sin(2*np.pi*f*.5*t)*np.sin(2*np.pi*f*2*t)
    trem=.84+.16*np.sin(2*np.pi*4.3*t)**2
    return (x*env(n,attack,release)*trem*amp).astype(np.float64)

def bell(f,d,amp=.20,detune=1.):
    n=int(d*FS);t=np.arange(n)/FS
    partials=((1,1.,2.1),(2.01,.52,3.4),(2.68,.20,5.5),(4.08,.13,9.4),(5.47,.06,14))
    x=sum(a*np.sin(2*np.pi*f*r*t+ r*.31)*np.exp(-t*dec/detune) for r,a,dec in partials)
    impact=np.exp(-t*110)*rng.uniform(-1,1,n)*.11
    return (x+impact)*np.clip(t/.008,0,1)*amp

def thunder_impulse(d=3.1,amp=.48,bright=.4):
    n=int(FS*d);t=np.arange(n)/FS
    raw=rng.standard_normal(n)
    low=sosfilt(butter(3,180,fs=FS,output='sos'),raw)
    low/=max(np.std(low),1e-7)
    high=sosfilt(butter(2,330,fs=FS,btype='highpass',output='sos'),raw)
    high/=max(np.std(high),1e-7)
    env1=np.exp(-t*1.4)*(1-np.exp(-t*100))
    env2=.25*np.exp(-np.maximum(t-.39,0)*2.7)*(t>.39)
    pulse=np.sin(2*np.pi*(64*t-30*t*t/d)) *np.exp(-t*3.1)
    return amp*(.39*low+bright*.085*high)*np.maximum(env1+env2,0)+amp*.33*pulse

def spectral_swipe(d,amp=.18,low=520,high=90):
    n=int(FS*d);t=np.arange(n)/FS
    # pitched unstable spectral sweep, not a duck-like voice
    f=low*np.exp(np.log(high/low)*(t/max(d,1e-5))**.72)
    phase=2*np.pi*np.cumsum(f)/FS
    x=(np.sin(phase)+.20*np.sin(2.01*phase)) *np.exp(-t*2.5)
    return amp*x*env(n,.02,.4)

def reverb(x,delay=.107,decay=.31,steps=5):
    y=x.copy()
    for k in range(1,steps+1):
        shift=int(FS*(delay*k*(1.0+.06*k)))
        if shift<len(x):
            y[shift:]+=x[:-shift]*(decay**k)
    return y

def save(name,x):
    x=sosfilt(butter(2,37,fs=FS,btype='highpass',output='sos'),x)
    x=reverb(x)
    x=np.tanh(x*.95)
    x=x/max(np.max(np.abs(x)),1e-9)*.88
    write(BASE/name,FS,(x*32767).astype(np.int16))
    rms=float(np.sqrt(np.mean(x*x)));print(name,'seconds',round(len(x)/FS,2),'rms',round(rms,3),'peak',round(np.max(np.abs(x)),3))

# WIN: door finally unlocked; cautious rising notes then a haunted major-ish resolution.
x=np.zeros(int(FS*6.4),np.float64)
add(x,thunder_impulse(2.5,.16,.10),0.0)
add(x,bell(523.25,2.3,.13),.13)
add(x,bell(783.99,1.9,.11),.42)
for f,at,d,a in [ (261.63,.48,1.15,.12),(311.13,.99,1.12,.15),(392.00,1.51,1.15,.15),(523.25,2.08,1.7,.17) ]:
    add(x,drone_note(f,d,a,.004,.05,.55),at)
# fading layered organ chord: F minor with one picardy tone for ambiguous relief
for f,a in [(174.61,.14),(261.63,.17),(349.23,.13),(440.0,.09),(523.25,.09)]:
    add(x,drone_note(f,3.9,a,.003,.20,1.7),2.62)
add(x,bell(1046.5,2.0,.08),3.15)
add(x,bell(698.46,2.2,.075),3.65)
save('HauntedWin.wav',x)

# LOSE: shock + dissonant fall + dark organ and unanswered bell.
y=np.zeros(int(FS*5.8),np.float64)
add(y,thunder_impulse(3.7,.64,.36),0.0)
add(y,spectral_swipe(1.45,.31,715,84),.08)
for f,at,d,a in [(493.88,.15,1.4,.12),(369.99,.55,1.55,.16),(261.63,.96,2.35,.17),(174.61,1.45,3.25,.20)]:
    add(y,drone_note(f,d,a,.008,.015,.8),at)
# Dissonant pedal tritone low sustained, no goofy voices
for f,a in [(87.31,.19),(123.47,.12),(185.0,.10)]:
    add(y,drone_note(f,3.7,a,.007,.08,1.5),1.55)
add(y,bell(185.,3.4,.14),2.08)
add(y,bell(130.81,2.0,.08),3.23)
save('HauntedGameOver.wav',y)

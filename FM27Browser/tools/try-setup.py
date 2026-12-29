"""Tries the setup program on a made-up game folder: every way, changing between them, removing, an update of the game, an unknown game. Nothing of the real game is changed.
   try-setup.py <setup program>    Needs FMWindowsBackup in the real game folder (install.py install); FM27_DIR if that is somewhere else."""
import glob, hashlib, os, shutil, subprocess, sys, tempfile, zlib
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'FM27Native'))
from bundle import Bundle
from patch import WORK, build, file
EXE = os.path.abspath(sys.argv[1]); REAL = os.environ.get('FM27_DIR') or r'C:\Program Files (x86)\Steam\steamapps\common\Football Manager 27'
KEEP = max(glob.glob(REAL + r'\FMWindowsBackup\*'), key=os.path.getmtime); SP = tempfile.mkdtemp(prefix='fmw-try-'); MADE = SP + r'\made'; os.makedirs(MADE); build(KEEP, MADE)
F = SP + r'\fake'; G = F + r'\steamapps\common\Football Manager 27'; SK = F + r'\skins'; AA = G + r'\fm_Data\StreamingAssets\aa'; B = AA + r'\StandaloneWindows64'
os.makedirs(B); os.makedirs(G+r'\BepInEx\core'); os.makedirs(G+r'\BepInEx\plugins\Other'); open(G+r'\BepInEx\plugins\Other\x.dll','w').write('x'); open(G+r'\fm.exe','w'); open(G+r'\BepInEx\core\BepInEx.Unity.IL2CPP.dll','w'); open(G+r'\GameAssembly.dll','wb').write(open(REAL+r'\GameAssembly.dll','rb').read(8192))
def man(b): open(F+r'\steamapps\appmanifest_4530370.acf','w').write('"AppState"{ "appid" "4530370" "installdir" "Football Manager 27" "buildid" "%s" }'%b)
man(1000)
for k in WORK: shutil.copy(KEEP+'\\'+file(k),B)
cat=bytearray(open(KEEP+r'\catalog.bin','rb').read())
C={k:zlib.crc32(Bundle(KEEP+'\\'+file(k)).d).to_bytes(4,'little') for k in WORK}; print('already in the catalog:',[k for k in WORK if C[k] in cat])
for k in WORK:
    if C[k] not in cat: cat+=C[k]+b'\xEE'*4   # as in an untouched game: the check is on
open(AA+r'\catalog.bin','wb').write(cat)
h=lambda p: hashlib.sha256(open(p,'rb').read()).hexdigest()
orig={k:h(B+'\\'+file(k)) for k in WORK}; want={k:h(MADE+'\\'+file(k)) for k in WORK}; cat0=h(AA+r'\catalog.bin')
env=dict(os.environ,__COMPAT_LAYER='RunAsInvoker')
def run(*a): return subprocess.run([EXE,*a,'/dir='+G,'/skins='+SK],env=env).returncode
def st():
    s=''.join('O' if h(B+'\\'+file(k))==orig[k] else 'P' if h(B+'\\'+file(k))==want[k] else '?' for k in WORK); c='cat0' if h(AA+r'\catalog.bin')==cat0 else 'catZ' if not any(c in open(AA+r'\catalog.bin','rb').read() for c in C.values()) else 'cat?'
    d=glob.glob(G+r'\BepInEx\plugins\FM27Browser\*'); n=sorted(os.listdir(SK)) if os.path.isdir(SK) else []; left=[x for x in glob.glob(F+'/**/*.fmw',recursive=True)+glob.glob(F+'/**/fmw-*',recursive=True)]; return s,c,'plugin files %d'%len(d),'skins %d'%len(n),'other ok' if os.path.exists(G+r'\BepInEx\plugins\Other\x.dll') else 'OTHER LOST',left or ''
def t(what,exp,*a): r=run(*a); s=st(); ok=(r,)+(s[0],s[1],int(s[2].split()[-1]),int(s[3].split()[-1]))==exp and not s[5]; print('ok  ' if ok else 'FAIL',what,r,*s)
t('resource only',(0,'PPPP','catZ',0,3),'/install','/parts=Resource','/theme=Light')
t('again',(0,'PPPP','catZ',0,3),'/install','/parts=Resource','/theme=Light')
t('to both',(0,'PPPP','catZ',6,3),'/install','/parts=Both','/theme=Dark','/edition=Full')
t('both, light edition',(0,'PPPP','catZ',4,3),'/install','/parts=Both','/edition=Light')
t('to plugin',(0,'OOOO','cat0',6,0),'/install','/parts=Plugin','/edition=Full','/theme=Blue')
t('to both, no other choice',(0,'PPPP','catZ',6,3),'/install','/parts=Both','/theme=Blue')
t('uninstall',(0,'OOOO','cat0',0,0),'/uninstall')
t('uninstall again: nothing there',(1,'OOOO','cat0',0,0),'/uninstall')
t('resource',(0,'PPPP','catZ',0,3),'/install','/parts=Resource','/theme=Blue')
man(2000); shutil.copy(KEEP+'\\'+file('gameworld'),B); open(AA+r'\catalog.bin','wb').write(cat)
t('game updated, three of our files left there',(0,'PPPP','catZ',0,3),'/install','/parts=Resource','/theme=Blue')
t('uninstall after it',(0,'OOOO','cat0',0,0),'/uninstall')
open(B+'\\'+file('global'),'wb').write(b'other format'); bad=h(B+'\\'+file('global'))
r=run('/install','/parts=Both','/theme=Blue'); s=st(); print('ok  ' if r==3 and h(B+'\\'+file('global'))==bad and s[0][0]+s[0][2:]=='OOO' and s[1]=='cat0' else 'FAIL','unknown game file: rest installed',r,*s)
r=run('/uninstall'); s=st(); print('ok  ' if r==0 and s[2].endswith(' 0') else 'FAIL','and removed',r,*s)
shutil.copy(KEEP+'\\'+file('global'),B); os.remove(F+r'\steamapps\appmanifest_4530370.acf')
t('no Steam',(0,'PPPP','catZ',0,3),'/install','/parts=Resource','/theme=Blue'); print('   copies in',os.listdir(G+r'\FMWindowsBackup'))
t('no Steam, uninstall',(0,'OOOO','cat0',0,0),'/uninstall')
shutil.rmtree(SP, ignore_errors=True)

"""원본 CC0/CC BY 발소리에서 지면별 마스터를 재생성한다. Git 원본을 읽어 재인코딩 누적을 막는다."""
from pathlib import Path
import subprocess
import numpy as np
from scipy.signal import butter, sosfilt
ROOT = Path(__file__).resolve().parents[1]
REVISION = "9f44594"
FOLDER = ROOT / "Assets/_Game/Resources/Footsteps"

def master(path):
    source = subprocess.check_output(["git","show",REVISION+":"+path.relative_to(ROOT).as_posix()],cwd=ROOT)
    raw = subprocess.run(["ffmpeg","-loglevel","error","-i","pipe:0","-ac","1","-ar","44100","-f","f32le","pipe:1"],input=source,capture_output=True,check=True).stdout
    wave = np.frombuffer(raw,dtype="<f4").astype(float)
    # 돌의 접촉음, 흙의 뒤꿈치, 풀의 마찰, 마루의 저역 공명을 각각 보존한다.
    hi,lo,presence = next((cfg for key,cfg in [
        ("grass",(95,10500,.21)),("dirt",(52,6000,.08)),("wood",(45,7200,.14))]
        if key in path.stem),(75,9200,.25))
    signal=sosfilt(butter(2,[hi,lo],btype="bandpass",fs=44100,output="sos"),wave)
    detail=sosfilt(butter(2,[1300,3800],btype="bandpass",fs=44100,output="sos"),signal)
    signal+=presence*detail
    if "wood" in path.stem:
        delay=round(.013*44100)
        signal[delay:]+=.14*signal[:-delay].copy()
    level=np.sqrt(np.mean(signal**2))
    signal=np.tanh(signal*min(.115/max(level,1e-8),4))
    signal*=min(1,.80/max(abs(signal)))
    signal[:32]*=np.linspace(0,1,32)
    signal[-128:]*=np.linspace(1,0,128)
    subprocess.run(["ffmpeg","-loglevel","error","-y","-f","f32le","-ar","44100","-ac","1","-i","pipe:0","-c:a","libvorbis","-q:a","7",str(path)],input=signal.astype("<f4").tobytes(),check=True)

if __name__=="__main__":
    for clip in sorted(FOLDER.glob("*.ogg")):
        master(clip)

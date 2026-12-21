"""검은 강 나루 원음 합성기. 외부 표본 없이 NumPy만 사용한다."""
import wave
from pathlib import Path

import numpy as np

OUT = Path(__file__).resolve().parents[1] / "Assets/_Game/Resources/BlackriverSound"
RATE = 24000
TAU = np.pi * 2


def time(seconds):
    return np.arange(round(RATE * seconds)) / RATE


def write(name, signal, peak):
    """루프에는 끝점 페이드를 넣지 않는다. 고정 헤드룸으로 여러 소리를 겹친다."""
    data = np.rint(signal * (32767 * peak / np.max(np.abs(signal)))).astype("<i2")
    with wave.open(str(OUT / (name + ".wav")), "wb") as fp:
        fp.setparams((1, 2, RATE, len(data), "NONE", "PCM"))
        fp.writeframes(data.tobytes())


def main():
    OUT.mkdir(exist_ok=True)
    rng = np.random.default_rng(64067)

    def noise(t, low, high):
        # 주파수 영역에서 대역을 제한해 루프 양끝의 파형도 자연스럽게 연결한다.
        freq = np.fft.rfftfreq(len(t), 1 / RATE)
        power = (1 - np.exp(-(freq / low)**4)) * np.exp(-(freq / high)**4)
        signal = np.fft.irfft(np.fft.rfft(rng.normal(size=len(t))) * power, n=len(t))
        return signal / signal.std()

    t = time(16)
    cycle = TAU * t / 16
    gust = .72 + .2*np.sin(cycle*3) + .08*np.sin(cycle*7)
    breeze = noise(t, 50, 255) + .2*noise(t, 330, 980) + .06*noise(t, 1350, 4300)
    # 작은 5도 화음과 돛대가 삐걱대는 배음. 모든 발진은 16초의 정수 주기를 사용한다.
    breeze += .28*np.sin(cycle*1568) + .18*np.sin(cycle*2352 + .3*np.sin(cycle*2))
    for center in (3.1, 11.8):
        breeze += .34*np.exp(-((t-center)/.65)**2)*np.sin(TAU*389*t+12*np.sin(22*t))
    write("wind", breeze * gust, .31)

    tide = .68 + .18*np.sin(cycle*6) + .09*np.cos(cycle*11)
    river = tide * (noise(t, 85, 470)+.46*noise(t, 400, 1600)+.2*noise(t, 1050, 6600))
    for _ in range(480):
        start = rng.integers(len(t))
        s = time(.12)
        indices = (start+np.arange(len(s))) % len(t)
        f = rng.uniform(420, 2700)
        river[indices] += rng.uniform(.15, 1.5)*np.sin(TAU*f*(s+1.9*s*s))*np.exp(-66*s)*np.minimum(1, s*1200)
    write("river", river, .4)

    def note(t, pitch, decay):
        # 청동 종의 맥놀이와 비정수 배음. 고역부터 먼저 감쇠한다.
        y = np.zeros_like(t)
        for ratio, gain in ((.5,.37),(1,1),(1.003,.39),(1.19,.21),(1.5,.31),(2.05,.17),(2.76,.14),(4.11,.12),(6.04,.06)):
            y += gain*np.sin(TAU*pitch*ratio*t)*np.exp(-decay*(1+ratio*.5)*t)
        return y * np.minimum(1,t*500)

    for name, notes, seconds, decay, peak in [
            ("bell", [(0,196)], 7, .91, .64),
            ("inspect", [(0,392),(.08,588)], 1.3, 5.6, .38)]:
        t = time(seconds)
        y = sum(note(np.maximum(0,t-at),pitch,decay) for at,pitch in notes)
        y += .25*noise(t,180,2350)*np.exp(-65*t)*np.minimum(1,t*600)
        for offset in (.109,.197,.273,.389):
            n = round(offset*RATE)
            y[n:] += y[:-n]*.13
        write(name, y*np.clip((seconds-t)*5,0,1), peak)

    # 장면 전환 아래에서 24초 단위로 이어지는 저현악. 모든 지속음은 루프의 정수 주기에 맞춘다.
    t = time(24)
    cycle = TAU*t/24
    music = np.zeros_like(t)
    for pitch, volume, phase in [(73.416,.54,0),(110,.24,2),(146.83,.18,3),(164.81,.13,4)]:
        motion=.65+.32*np.sin(cycle+phase)
        for harmonic in range(1,9):
            music += volume*motion*np.sin(round(pitch*24)*cycle*harmonic+.15*np.sin(5*cycle+phase))/harmonic**1.7
    music += .036*noise(t,130,650)*(.5+.45*np.cos(cycle))
    write("strings", music,.43)
    t=time(9)
    fire=noise(t,65,750)*(.38+.12*np.sin(2*t))
    for _ in range(110):
        start=rng.integers(0,len(t)-2400)
        burst=time(.09)
        fire[start:start+len(burst)] += rng.uniform(.4,2)*rng.normal(size=len(burst))*np.exp(-burst*rng.uniform(85,220))
    write("embers",fire*np.minimum(1,t*8)*np.minimum(1,(9-t)*4),.62)


if __name__ == "__main__":
    main()

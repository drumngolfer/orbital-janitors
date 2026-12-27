"""Turns the films the Recorder made into files to put online, in "Recordings/<version>/To post".
Cuts each one to exactly its music (so a clip loops without a blink), brings the sound to -14 LUFS, which is what the
apps aim for, and keeps the clips under 30 MB. The trailer also gets a small copy for a phone. Needs ffmpeg and ffprobe.
  python Tools/ready_to_post.py [version] [name ...]      (0.3.1, and all of them, if you leave them out)
"""
import os, re, subprocess, sys, tempfile, wave

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, "..")
FPS = 60

def ffmpeg(*args): return subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-y", *args], capture_output=True, text=True, check=True).stderr

def loudness(film, seconds):
    return float(re.findall(r"I:\s+(-?[\d.]+) LUFS", ffmpeg("-t", str(seconds), "-i", film, "-vn", "-af", "ebur128", "-f", "null", "-"))[-1])

def first(film, frames):
    """Which picture the film starts with. The Recorder nearly always takes one from before it, but now and then it doesn't."""
    small = ["ffmpeg", "-v", "error", "-ss", f"{(frames - 1.5) / FPS:.4f}", "-i", film, "-frames:v", "2", "-vf", "scale=16:16,format=gray", "-f", "rawvideo", "-"]
    end = subprocess.run(small, capture_output=True, check=True).stdout
    return 0 if max(end[:256]) > 24 and max(end[256:512], default=0) <= 24 else 1 # it's black as soon as the film is over

def make(film, music, out, most, best, scale=None):
    with wave.open(music) as w: seconds = w.getnframes() / w.getframerate()
    frames = round(seconds * FPS); rate = min(best, most * 8 / seconds - 0.25)
    gain = -14 - loudness(film, seconds)
    start = first(film, frames) # the pictures after the end are black
    look = f"trim=start_frame={start}:end_frame={frames},setpts=PTS-STARTPTS,tpad=stop=1:stop_mode=clone" + (f",scale={scale}:flags=lanczos" if scale else "")
    sound = f"atrim=0:{seconds},volume={gain:.2f}dB,alimiter=limit=0.84:level=false:attack=2:release=60,aresample=48000"
    code = ["-c:v", "libx264", "-preset", "slow", "-profile:v", "high", "-pix_fmt", "yuv420p", "-b:v", f"{rate:.2f}M", "-maxrate", f"{rate * 1.6:.2f}M", "-bufsize", f"{rate * 2:.2f}M", "-g", "60",
            "-color_primaries", "bt709", "-color_trc", "bt709", "-colorspace", "bt709"]
    with tempfile.TemporaryDirectory() as tmp:
        log = os.path.join(tmp, "pass")
        ffmpeg("-i", film, "-vf", look, "-frames:v", str(frames), "-an", *code, "-pass", "1", "-passlogfile", log, "-f", "null", "-")
        ffmpeg("-i", film, "-vf", look, "-af", sound, "-frames:v", str(frames), *code, "-pass", "2", "-passlogfile", log, "-c:a", "aac", "-b:a", "256k" if not scale else "160k", "-movflags", "+faststart", out)
    print(f"{os.path.basename(out)}: {seconds:.1f} s, {os.path.getsize(out) / 1e6:.1f} MB, sound {gain:+.1f} dB", flush=True)

if __name__ == "__main__":
    version = sys.argv[1] if len(sys.argv) > 1 else "0.3.1"
    folder = os.path.join(ROOT, "Recordings", version); to = os.path.join(folder, "To post"); art = os.path.join(ROOT, "Assets", "Trailer")
    os.makedirs(to, exist_ok=True)
    names = sys.argv[2:] or ["Trailer"] + sorted(f[16:-4] for f in os.listdir(os.path.join(folder, "Shorts")) if f.endswith(".mp4"))
    for n in names:
        f = f"OrbitalJanitors_{n}.mp4"
        if n == "Trailer":
            make(os.path.join(folder, f), os.path.join(art, "TrailerMusic.wav"), os.path.join(to, f), 140, 14)
            make(os.path.join(folder, f), os.path.join(art, "TrailerMusic.wav"), os.path.join(to, "OrbitalJanitors_Trailer_phone.mp4"), 27.5, 14, "1280:720")
        else: make(os.path.join(folder, "Shorts", f), os.path.join(art, "Shorts", n + ".wav"), os.path.join(to, f), 27.5, 14)

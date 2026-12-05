"""Render the desktop pet's timed cues from the two games' original recordings."""
import runpy
import subprocess
import sys
import wave
from pathlib import Path

audio = Path(__file__).resolve().parent.parent / "音频"
limbus_tracks = {p.stem: p for p in (audio / "边狱公司").rglob("*.ogg")}
effects = {p.stem.removeprefix("MagicalGirl_"): p for p in (audio / "脑叶公司/人形").glob("*.wav")}
snake = audio / "脑叶公司/蛇形"
sources = {**limbus_tracks, **effects, "Snake_CastLoop": snake / "MagicalGirl_Snake_CastLoop.wav"}
output = Path(sys.argv[1])
output.mkdir(parents=True, exist_ok=True)
rate = 44100


def write_track(name, pcm):
    # The runtime seeks and scales this canonical 16-bit mono PCM layout.
    with wave.open(str(output / (name + ".wav")), "wb") as track:
        track.setparams((1, 2, rate, 0, "NONE", "not compressed"))
        track.writeframes(pcm)
    print(name + ".wav")


def mix(name, duration, *cues, save=True, align_cast_fade=False, loop_cue=None):
    # Optional fade times are relative to the source, before its onset delay.
    args = ["ffmpeg", "-nostdin", "-v", "error"]
    filters = []
    for i, (source, start, gain, *fade) in enumerate(cues):
        args.extend(["-i", str(sources[source])])
        fade_out = f"afade=t=out:st={fade[0]}:d={fade[1]}," if fade else ""
        filters.append(f"[{i}:a]aresample={rate},aformat=channel_layouts=mono,"
                       f"volume={gain},{fade_out}adelay={round(start * 1000)}[c{i}]")
    if loop_cue:
        source, start, length, gain, fade_in, fade_out = loop_cue
        i = len(cues)
        args.extend(["-stream_loop", "-1", "-i", str(sources[source])])
        filters.append(f"[{i}:a]aresample={rate},aformat=channel_layouts=mono,atrim=duration={length},"
                       f"volume={gain},afade=t=in:d={fade_in},afade=t=out:st={length-fade_out}:d={fade_out},"
                       f"adelay={round(start * 1000)}[c{i}]")
    count = len(filters)
    inputs = "".join(f"[c{i}]" for i in range(count))
    # In the voice-free mix the last active input can change near the end.
    # Count output samples so input packet timestamps cannot shift the fade.
    sample_clock = f"asettb=1/{rate},asetpts=N," if align_cast_fade else ""
    filters.append(f"{inputs}amix=inputs={count}:normalize=0,"
                   "alimiter=limit=0.89:level=false:latency=true,apad,"
                   f"atrim=end_sample={round(duration * rate)},{sample_clock}afade=t=out:st={duration-.12}:d=0.12")
    pcm = subprocess.check_output(args + ["-filter_complex", ";".join(filters), "-f", "s16le", "-"])
    if save:
        write_track(name, pcm)
    return pcm


def trim_cue(name, source, start, duration, fade_out, gain, fade_in=.004, repeat=False):
    # The short default fade-in keeps the attack of the star cues.
    loop = ""
    if repeat:
        with wave.open(str(source), "rb") as recording:
            frames = round(recording.getnframes() * rate / recording.getframerate())
        loop = (f"afade=t=in:d=0.008,afade=t=out:st={frames/rate-.018}:d=0.018,"
                f"aloop=loop=-1:size={frames},asetpts=N/SR/TB,")
    filters = (f"aresample={rate},aformat=channel_layouts=mono,{loop}volume={gain},"
               f"afade=t=in:d={fade_in},afade=t=out:st={duration-fade_out:.3f}:d={fade_out}")
    pcm = subprocess.check_output([
        "ffmpeg", "-nostdin", "-v", "error", "-ss", str(start), "-i", str(source),
        "-af", filters, "-t", str(duration), "-f", "s16le", "-"
    ])
    write_track(name, pcm)


trim_cue("MoodMagicCircle", effects["CastPortal1"], 0, 4, fade_out=.65, gain=.74 * 10 ** (-10 / 20), fade_in=.45)
trim_cue("MoodStarAppears", effects["Atk"], .018, .99, .15, .48)
magical_girl_hit = audio / "脑叶公司/E.G.O武器/magicalGirl.wav"
trim_cue("MoodStarCollected", magical_girl_hit, 0, .62, .12, .32)
trim_cue("MoodCorrosionHit", magical_girl_hit, 0, .701, .025, .50)
trim_cue("CorrosionCry", effects["PanicLoop"], 0, 20, .75, .85, .55, repeat=True)
trim_cue("CorrosionReveal", effects["PanicDown"], 0, 1.48, .10, .55)
trim_cue("SerpentRecovery", snake / "MagicalGirl_Snake_DeadEnd.wav", 0, 6.64, .72, .54, .38)
trim_cue("SerpentBite", snake / "MagicalGirl_Snake_Cast1.wav", 0, 1.80, .18, .74)


# At the palm opening and the heart burst in TouchReaction.
mix("BlowKiss", 2.86, ("kiss1", .71, .54), ("kiss2", 1.89, .62))
mix("MoodInsightComplete", 4.11, ("Magicdon_2_1-1", 0, .68 * 10 ** (-8 / 20)))
mix("Entrance", 8.40, ("6SV-021", 1.05, .8), ("Up", 1.50, .12),
    ("Transform3", 4.65, .09), ("kiss1", 6.25, .19))
for name, intro, call in [("RhythmLove", "6SV-019-003", "6SV-020-001"),
                         ("RhythmJustice", "6SV-019-004", "6SV-020-001-01")]:
    mix(name, 7.20, (intro, .55, .77), ("Up", 1.85, .14, .88, .38),
        (call, 3.20, .78), ("Gun", 5.25, .28))

# Stage, duration, character-only cues, shared effects. Keep the kiss cue
# with the character-only material so the weapon has no possible mouth sounds.
cast_stages = (
    ("Chant", 3.20, (), (("CastStart", .20, .29, 2.25, .65),)),
    ("ChargeOne", 8.90, (("6SV-023", .80, .8),),
     (("PortalOn", .02, .14), ("CastPortal1", .25, .11, 6.40, 1.20))),
    ("ChargeTwo", 10.40, (("6SV-024", .80, .8),),
     (("PortalOn", .02, .15), ("CastPortal2", .25, .10, 6.40, 1.20))),
    ("ChargeThree", 12.10, (("6SV-025", .80, .8),),
     (("PortalOn", .02, .16), ("CastLoop", .25, .08, 6.60, 1.25))),
    ("HeartPose", 3.80, (("kiss1", .24, .19),), (("Up", 1.55, .18),)),
    ("Fire", 8.40, (("6SV-026", .45, .8),),
     (("Gun", 2.80, .28), ("CastLoop", 2.87, .15, 3.48, .95), ("CastEnd", 6.35, .23))),
)
character_score = []
ego_score = []
for stage, duration, character_only, shared in cast_stages:
    character_score.append(mix(stage, duration, *character_only, *shared, align_cast_fade=True))
    ego_score.append(mix(stage, duration, *shared, save=False, align_cast_fade=True))
mix("ChargeHold", 7.92, ("CastPortal1", 0, .17))
write_track("LoveHate", b"".join(character_score))
write_track("EgoLoveHate", b"".join(ego_score))
runpy.run_path(str(Path(__file__).with_name("mix-serpent-ray.py")))["mix_serpent_ray"](mix)

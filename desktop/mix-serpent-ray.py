"""Build the serpent ray with the desktop action-audio mixer."""


def mix_serpent_ray(mix):
    """Write SerpentRay.wav using mix(name, duration, *cues)."""
    mix("SerpentRay", 16.80,
        ("CastPortal1", 0, .16, 4.35, .65),
        ("Up", 5.00, .18, .72, .33),
        ("CastPortal2", 6.05, .15, 4.30, .70),
        ("Gun", 11.05, .28),
        ("CastLoop", 11.12, .15, 4.23, .70),
        ("CastEnd", 16.05, .23, .40, .35),
        loop_cue=("Snake_CastLoop", 11.05, 5.00, .27, .20, .30),
        align_cast_fade=True)

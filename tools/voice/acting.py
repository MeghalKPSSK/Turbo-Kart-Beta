"""How each line of script.py is performed. One letter a line, in the order of the script:

x excited   a angry    s hurt      w warm       m teasing    t urgent
c cold      h shouting announcer   q shaken     d dry, deadpan
"""
SCENES = {
    "car-prologue": "saqtw", "car1-open": "hmmt", "car1-boss": "mxt", "car1-win": "aqtq", "car1-loss": "m",
    "car2-open": "hamw", "car2-boss": "mta", "car2-win": "xqta", "car2-loss": "x",
    "car3-open": "cctt", "car3-boss": "csw", "car3-win": "qcta", "car3-loss": "c",
    "car4-open": "hmmx", "car4-boss": "hawcx", "car4-win": "hscww", "car4-loss": "c",
    "bike-prologue": "wsstw", "bike1-open": "hwms", "bike1-boss": "wt", "bike1-win": "xqas", "bike1-loss": "w",
    "bike2-open": "hmas", "bike2-boss": "ctm", "bike2-win": "xqas", "bike2-loss": "m",
    "bike3-open": "ccw", "bike3-boss": "qct", "bike3-win": "qstw", "bike3-loss": "c",
    "bike4-open": "hmat", "bike4-boss": "haat", "bike4-win": "hsawx", "bike4-loss": "m",
}
BRIEFS = {"car1": "wtxwtm", "car2": "atdttd", "car3": "txdwtm", "car4": "tatdwx", "bike1": "wwtxtt", "bike2": "mawwtt", "bike3": "tatwmt", "bike4": "tatasx"}
RADIO = {"start": "xt", "lead": "xwd", "lost": "at", "final": "tx", "takedown": "xmx", "wreck": "tw", "win": "xx", "lose": "sw", "air": "t", "nitro": "x", "drift": "x", "last": "a",
         "pursuit": "ta", "busted": "w", "escaped": "a"}

# What the speaker is saying while the model picks up the mood, and how that sample is shaped:
# text, speed, pitch range (1 = as read), pitch shift in semitones, loudness of the finished line.
MOODS = {
    "x": ("Yes! Yes, that's it! Oh, that was brilliant! Did you see that? I can't believe you just did that!", 1.12, 1.75, 2.6, -15.5),
    "a": ("No! You don't get to say that to me. Not today, not ever! I gave everything for this, and you took it!", 1.08, 1.6, 1.6, -15.5),
    "s": ("I waited for you. All night, I waited. And nobody came. I still think about it, you know. Every single day.", 0.84, 1.3, -0.6, -18),
    "w": ("Hey, look at me. You're going to be fine. I'm right here, and honestly, I'm so proud of you.", 0.95, 1.5, 0.4, -17),
    "m": ("Oh, really? Is that the best you've got? Aww, that's so sweet. Go on then, show me. I could use a laugh.", 1.0, 1.85, 0.9, -16.5),
    "t": ("Listen, listen to me! We don't have much time. Stay close, keep moving, and whatever happens, do not stop!", 1.16, 1.5, 1.4, -16),
    "c": ("You should have stayed at home. I don't get angry. I don't need to. I simply win, and you simply lose.", 0.88, 1.1, -1.2, -17),
    "h": ("Ladies and gentlemen, are you ready? Make some noise! This is it, the biggest night of the year!", 1.02, 1.8, 2.2, -15.5),
    "q": ("Wait. Wait, no. That can't be right. I was there. I saw it, and I never told anyone. I should have told someone.", 0.93, 1.45, 0.5, -17.5),
    "d": ("Well. That went exactly as badly as I said it would. Wonderful. I'll put the kettle on, shall I?", 0.96, 1.55, -0.3, -17),
}


# Lines the acting model kept slurring or clipping. The character's own voice reads these, with the
# mood's pace and melody, so every word is there.
READ = set("""
car-prologue-4 car1-open-4 car1-boss-2 car2-open-2 car2-open-3 car2-boss-2 car2-boss-3 car2-win-1 car2-loss-1
car3-boss-2 car3-win-3 car4-open-2 car4-open-3 car4-boss-3 bike1-open-1 bike2-open-2 bike2-win-1 bike2-win-4
bike3-open-1 bike3-open-2 bike3-win-3 bike3-loss-1 bike4-open-3 bike4-boss-3 bike4-win-3 bike4-win-5
brief-car1-2 brief-car2-1 brief-car2-2 brief-car2-4 brief-car2-5 brief-car3-5 brief-car4-1 brief-car4-3
brief-car4-4 brief-bike3-1 brief-bike3-5 brief-bike4-5 brief-bike4-6 radio-dell-start-2 radio-dell-lead-2
radio-dell-lost-2 radio-dell-final-1 radio-dell-takedown-1 radio-dell-wreck-1 radio-dell-wreck-2
radio-dell-last-1 radio-wren-start-1 radio-wren-lead-1 radio-wren-lost-2 radio-wren-takedown-1
radio-wren-takedown-3 radio-wren-lose-2 radio-wren-nitro-1
""".split())


def mood(key):
    part = key.split("-")
    if part[0] == "radio":
        line = RADIO[part[2]]
        return line[min(int(part[3]), len(line)) - 1]
    if part[0] == "brief":
        return BRIEFS[part[1]][int(part[2]) - 1]
    return SCENES["-".join(part[:-1])][int(part[-1]) - 1]

"""The spoken script of the game: every line, who says it and where the camera is.

Run by record.py, which records the lines and writes src/game/data/script.json for the game.
`say` overrides how a line is read aloud (pronunciation), never how it is shown.

Shots (src/game/systems/director.js): grid, rival, player, face, faceplayer, low, orbit,
crane, track, chase, two, wheel, sky.
"""

CAST = {
    # name shown, role, voice (Kokoro speaker), speed, pitch, effect
    "announcer": ("LEAGUE CONTROL", "", 6, 1.08, 1.0, "tannoy"),
    "dell": ("DELL OKAFOR", "Okafor Motors", 10, 0.94, 0.9, "clean"),
    "juniper": ("JUNIPER FLUX", "Night Shift", 4, 1.12, 1.03, "clean"),
    "rex": ("REX DANNET", "The Breakers", 5, 1.0, 0.98, "clean"),
    "ivy": ("IVY STRAKE", "Iron Circuit", 8, 0.98, 1.0, "clean"),
    "niko": ("NIKO VOSS", "Crown Syndicate", 9, 0.95, 0.97, "clean"),
    "wren": ("WREN CALLOWAY", "Crew chief", 7, 1.0, 1.0, "clean"),
    "mara": ("MARA VALE", "Dockside Drifters", 3, 1.0, 0.98, "clean"),
    "brass": ("BRASS CALDER", "Wildlines", 5, 0.9, 0.86, "clean"),
    "sable": ("SABLE FROST", "Frostline", 1, 0.93, 0.95, "clean"),
    "kade": ("KADE ROOK", "The Summit", 10, 1.02, 1.04, "clean"),
    "police": ("DISPATCH", "Meridian Police", 0, 1.06, 1.0, "radio"),
}

S = {}      # scene id -> list of (who, text, shot[, say])

# ============================================================================ CARS
S["car-prologue"] = [
    ("dell", "Forty years I built cars in this shop. By spring it belongs to the Crown Syndicate.", "crane"),
    ("dell", "They hold my debt, they hold the League licence, and Niko Voss holds the trophy. Five seasons running.", "orbit", "They hold my debt, they hold the League lye-sence, and Neeko Voss holds the trophy. Five seasons running."),
    ("dell", "This is the last car I ever finished. The Apex. Nobody has raced it. Nobody I trusted.", "low"),
    ("dell", "Three crews stand between you and Voss. Beat them, and he has to race you. League rules.", "player"),
    ("dell", "So. Bring me a win, or bring me my car back in one piece. Ideally both.", "faceplayer"),
]
S["car1-open"] = [
    ("announcer", "Downtown is closed to traffic tonight. Night Shift territory, ladies and gentlemen.", "sky"),
    ("juniper", "Dell Okafor sent a car? That's adorable. Does it run on steam?", "rival"),
    ("juniper", "House rules, new blood. We race after dark, we burn everything in the tank, and we never, ever lift.", "face"),
    ("dell", "Let her talk. Boost is a loan. She always spends it before the last corner.", "faceplayer"),
]
S["car1-boss"] = [
    ("juniper", "You again. I moved my bedtime for this.", "face"),
    ("juniper", "Harbour Grand Prix. Ten corners, wet paint, glass towers. If you brake, you lose.", "track", "Harbour Grawn Pree. Ten corners, wet paint, glass towers. If you brake, you lose."),
    ("dell", "She is wrong about that. Brake once, brake properly, and pass her while she is sliding.", "two"),
]
S["car1-win"] = [
    ("juniper", "Out-boosted. On my own streets. Fine. The Vector's yours, treat her badly.", "face"),
    ("juniper", "Hey. A tip, for free. My engine went flat on the last lap. It always goes flat when a race matters.", "two"),
    ("dell", "Flat how?", "faceplayer"),
    ("juniper", "Like somebody turned a key. Watch yourself up there, new blood.", "rival"),
]
S["car1-loss"] = [("juniper", "Told you. Never lift. Same time tomorrow?", "face")]

S["car2-open"] = [
    ("announcer", "Welcome to the foundry district. Medical teams are on standby, which tells you who is racing.", "sky"),
    ("rex", "Rex Dannet. The Breakers. We don't overtake. We subtract.", "face"),
    ("rex", "Voss pays us by the wreck. You are worth double, you know that? I am honestly flattered for you.", "rival"),
    ("dell", "He's a hammer. Hammers miss when the nail moves. Keep moving.", "faceplayer"),
]
S["car2-boss"] = [
    ("rex", "I have a spot on my wall for your front bumper. I measured it and everything.", "face"),
    ("dell", "He will come at your rear wheel into the first corner. Be somewhere else.", "two"),
    ("rex", "Bring spare parts!", "rival"),
]
S["car2-win"] = [
    ("rex", "Nobody's put me in a wall in years. I kind of missed it.", "face"),
    ("rex", "Listen. Voss sends us a list before every race. Who to hit. And who is going to slow down on their own.", "two"),
    ("dell", "Slow down on their own? Rex, how would he know that?", "faceplayer"),
    ("rex", "Ask the League's little black box, old man. The one bolted under every dashboard. Take the money. I'm done working for him.", "face"),
]
S["car2-loss"] = [("rex", "Subtracted! Go on, sweep yourself up. We'll go again.", "face")]

S["car3-open"] = [
    ("ivy", "I am Ivy Strake. You may choose any line you like, provided it is behind me.", "face"),
    ("ivy", "The ring road is mine. No one has passed me here twice. Most have not managed once.", "track"),
    ("police", "All units, all units. Illegal event on the Orbital. Box them in at the interchange.", "sky"),
    ("dell", "I opened up the black box last night. There is a receiver inside. Somebody can choke your engine from a phone.", "faceplayer"),
]
S["car3-boss"] = [
    ("ivy", "Voss has told me to end this today. By any means.", "face"),
    ("ivy", "I have blocked for that man for five years. Do you know how many of those wins were real? Neither do I.", "rival"),
    ("dell", "I cut the wire on your box this morning. Whatever happens out there now is only you.", "two"),
]
S["car3-win"] = [
    ("ivy", "You found the gap. Nobody finds the gap.", "face"),
    ("ivy", "Take the Emberline. And take this. Five seasons of his signal logs. Every engine he ever switched off.", "two"),
    ("dell", "With this we could go to the stewards. Finish him with paperwork.", "faceplayer"),
    ("ivy", "You could. Or you could take it away from him on the track, in front of everyone, where he can't lie about it.", "face"),
]
S["car3-loss"] = [("ivy", "The door was never open. You only thought it was.", "face")]

S["car4-open"] = [
    ("announcer", "Championship month at last. The Crown Syndicate against a car nobody has heard of, from a garage nobody remembers.", "sky"),
    ("niko", "Ah. Okafor's orphan. I own that car, you know. As of the first of the month.", "face"),
    ("niko", "Everyone gets this far once. It is a lovely view. Do take a photograph.", "rival"),
    ("dell", "Every black box in the paddock had a small accident last night. Whole grid is running free. First honest race in five years.", "faceplayer"),
]
S["car4-boss"] = [
    ("announcer", "Meridian International. Sixty thousand in the stands. One lap record. One crown.", "crane"),
    ("niko", "Something is wrong with the telemetry. I have no signal. What have you done?", "face"),
    ("dell", "Fixed it. That's what I do, Niko. I fix cars.", "faceplayer", "Fixed it. That's what I do, Neeko. I fix cars."),
    ("niko", "Then I shall simply have to beat you.", "rival"),
    ("dell", "First time for everything. Go get my shop back, kid.", "low"),
]
S["car4-win"] = [
    ("announcer", "The crown changes hands! After five seasons, the crown changes hands!", "crane"),
    ("niko", "I had forgotten what it feels like. Not knowing. It was rather wonderful, actually. Until the end.", "face"),
    ("ivy", "The stewards have the logs, Niko. All of them.", "rival", "The stewards have the logs, Neeko. All of them."),
    ("dell", "They tore up the debt this morning. The sign over the door still says Okafor. I had them add a name underneath.", "faceplayer"),
    ("dell", "Yours. Now go park it. Gently. She's a champion.", "orbit"),
]
S["car4-loss"] = [("niko", "Nobody gets further. But you did make me look over my shoulder. Come again.", "face")]

# ============================================================================ BIKES
S["bike-prologue"] = [
    ("wren", "There's a road above the city called the Kestrel. Fifteen corners, no forgiveness. They used to race it every summer.", "crane"),
    ("wren", "Five years ago I went off at the ninth. A marshal's flag was in the wrong place. They said I missed it. They said it was my fault.", "track"),
    ("wren", "They closed the Kestrel. I haven't sat on a bike since.", "orbit"),
    ("wren", "Win the League on two wheels, and the winner gets to name the final course. That is the rule. One name. Any road.", "player"),
    ("wren", "So here is a Nightjar, here are my notes, and you know which name I want.", "faceplayer"),
]
S["bike1-open"] = [
    ("announcer", "Saltgate Docks at sundown. Mind the cranes, mind the cobbles, and mind Mara Vale.", "sky"),
    ("mara", "You're the one Wren sent. She used to be the best of us. I hope she told you that.", "face"),
    ("mara", "The Dockside Drifters ride clean. No shoving, no shortcuts. Show me tidy and I'll give you a start.", "rival"),
    ("wren", "Mara was there that day. She sent flowers. She never asked me what happened.", "faceplayer"),
]
S["bike1-boss"] = [
    ("mara", "You've earned the start. Now earn the finish. Elmwood, two laps, just us.", "face"),
    ("wren", "She's smooth, so she's predictable. Late on the brakes at the park gates. That is your pass.", "two"),
]
S["bike1-win"] = [
    ("mara", "Clean lap. The docks will remember that. The Scrambler's yours, you earned it.", "face"),
    ("mara", "Tell Wren something for me. I walked the ninth corner the morning after. The flag post had fresh scratches on it.", "two"),
    ("wren", "Fresh scratches. Somebody moved it.", "faceplayer"),
    ("mara", "I should have said so five years ago. I am saying it now.", "face"),
]
S["bike1-loss"] = [("mara", "Close. Close isn't tidy. Come back when it is.", "face")]

S["bike2-open"] = [
    ("announcer", "Out of the city now, and into Wildline country. If it has two wheels and no manners, it lives up here.", "sky"),
    ("brass", "Calloway's rider. Huh. Smaller than I pictured.", "face"),
    ("brass", "Up here we lean on each other. Hard. You fall off, you walk home. It's about nine miles.", "rival"),
    ("wren", "Brass rode behind me on that lap. He was the closest thing to a witness, and he's never said one word about it.", "faceplayer"),
]
S["bike2-boss"] = [
    ("brass", "Serpent Pass. My road. I know every stone on it by its first name.", "face"),
    ("wren", "He'll try to run you wide on the switchbacks. Let him go wide. Stay tight and wait.", "two"),
    ("brass", "Ride well, little one. I won't slow down for you.", "rival"),
]
S["bike2-win"] = [
    ("brass", "Ha! Straight up the inside. That is a Calloway move, that is.", "face"),
    ("brass", "All right. All right. I saw him. Kade Rook, at the ninth, with his hands on that flag.", "two"),
    ("wren", "You knew. Five years, Brass, and you knew.", "faceplayer"),
    ("brass", "I had a sponsor and a family and no spine. Take the Trackbike. It's the only sorry I've got that's worth anything.", "face"),
]
S["bike2-loss"] = [("brass", "Off you go. Nine miles. Lovely evening for it.", "face")]

S["bike3-open"] = [
    ("sable", "Cold tyres. Black ice. Long bends. Frostline does not race the others. We race the road.", "face"),
    ("sable", "Kade Rook says you are asking questions about the Kestrel. He asked me to make sure you stop.", "rival"),
    ("wren", "Sable's careful. Careful people don't like being used. Beat her honestly and see what she does.", "faceplayer"),
]
S["bike3-boss"] = [
    ("sable", "He offered me the season if I put you in the harbour.", "face"),
    ("sable", "I declined. I would rather put you in second place.", "rival"),
    ("wren", "Same corner speed as her, then drive out harder. She is saving the tyre, and you're not.", "two"),
]
S["bike3-win"] = [
    ("sable", "That was perfect. I do not say that word.", "face"),
    ("sable", "I run a camera on every ride. I have since I was sixteen. I was at the Kestrel that day.", "two"),
    ("wren", "Sable. Do you still have the film?", "faceplayer"),
    ("sable", "The Solstice is yours. So is the film. He is on it, clear as ice.", "face"),
]
S["bike3-loss"] = [("sable", "You braked twice for the last bend. The road noticed. So did I.", "face")]

S["bike4-open"] = [
    ("announcer", "Four crews, one summit, and the oldest question in the League. Can anybody catch Kade Rook?", "sky"),
    ("kade", "Look at that. Wren found somebody to do her falling for her.", "face"),
    ("kade", "The record on the Kestrel is mine. It's going to stay mine, because nobody's ever riding that road again.", "rival"),
    ("wren", "He doesn't know about the film. Don't tell him. Just win, and then say the name.", "faceplayer"),
]
S["bike4-boss"] = [
    ("announcer", "By right of the League champion elect, the final course is the Kestrel. Open again, after five long years.", "crane"),
    ("kade", "You have got to be joking. This road's a graveyard.", "face"),
    ("wren", "Only for liars, Kade. Everybody here has seen the film. They all came to watch you ride it.", "faceplayer"),
    ("wren", "I'm standing at the ninth corner. The flag is where it should be. Go past me flat out.", "low"),
]
S["bike4-win"] = [
    ("announcer", "Across the line! A new champion, and a new Kestrel record!", "crane"),
    ("kade", "It was only a flag. I only moved it a yard. I never thought she'd be going that fast.", "face"),
    ("mara", "She was always going that fast, Kade.", "rival"),
    ("wren", "You went past the ninth so quick I forgot to be afraid of it.", "faceplayer"),
    ("wren", "Is there petrol left in that thing? Good. Shift up. I am riding it down.", "orbit"),
]
S["bike4-loss"] = [("kade", "Record stands. Tell Wren I said hello.", "face")]

# ============================================================================ BRIEFINGS (one per event)
B = {
    "car1-1": "Your first start. Stay out of trouble and finish in the top three. I will do the worrying.",
    "car1-2": "Empty road, one clock. Learn how she turns before somebody is hitting you.",
    "car1-3": "It's wet, and she will slide whether you like it or not. So like it. Hold the handbrake and score.",
    "car1-4": "Long straight past the warehouses, then a big sweep. Carry your speed and tuck in behind them.",
    "car1-5": "Every twenty seconds the last car is out. You do not need to lead. You need to not be last.",
    "car1-6": "One on one with Juniper. She will spend her boost early. Keep yours.",
    "car2-1": "The Breakers want a fight. Hit them square in the side and let the wall do the rest.",
    "car2-2": "Fast canyon sweepers. If you are braking hard out there, you have already made a mistake.",
    "car2-3": "Blind crests on Larkhill. The road is still there, even when you cannot see it.",
    "car2-4": "Knockout in the foundry. Rex will be hunting. Let the others keep him busy.",
    "car2-5": "The police have your plate. Three wrecks and you are done. Drive like you are late, not like you are scared.",
    "car2-6": "Rex Dannet, head to head. He weighs the same as you do. He just doesn't mind the bill.",
    "car3-1": "Open road, flat out. Sit in their slipstream, swing out late, and watch for traffic.",
    "car3-2": "Volcanic grit and long bends. Start the slide early and keep your foot in.",
    "car3-3": "The clock again, over the hills. Brake late. Not never.",
    "car3-4": "Every unit in the city is on the ring road tonight. Keep it moving and keep it clean.",
    "car3-5": "Right across the city, in the rain, with people driving home. No corner comes twice, so read the road.",
    "car3-6": "Ivy Strake covers the inside. Every time. So show her the inside, and take the outside.",
    "car4-1": "Under the floodlights with the Syndicate. The walls are close. So is the money.",
    "car4-2": "Clear the mountain. The more of them you put out now, the fewer he has later.",
    "car4-3": "Eight of the best, and one of them goes every twenty seconds. No second chances today.",
    "car4-4": "Ashfall. The hardest circuit in the League with the fastest field on it. I packed a flask.",
    "car4-5": "Meridian International, alone, against his lap record. Go and learn the place. You will need it.",
    "car4-6": "This is it. Two laps. Nobody can touch your engine but you.",
    "bike1-1": "Your first ride with a number on. Top three will do. Look where you want to go, not where you're afraid of.",
    "bike1-2": "Just you and the clock along the breakwater. Smooth hands. The bike knows how to turn.",
    "bike1-3": "Out along the coast. Hit the ramp straight and level, and don't you dare touch the brakes in the air.",
    "bike1-4": "Mara likes style. Slide it through the square corners and hold it as long as you can.",
    "bike1-5": "Last bike goes home, every twenty seconds. Start quickly and stay awake.",
    "bike1-6": "Mara Vale, just the two of you. She won't make a mistake. You have to be better, not luckier.",
    "bike2-1": "Eight corners over the hills with people who use their elbows. Give a little back.",
    "bike2-2": "They want to put you on the floor. A bike weighs nothing, so hit them when they're leaning.",
    "bike2-3": "Rainforest, in the rain. Shiny means slippery. Pick the dull bits.",
    "bike2-4": "Two ramps above the valley and nobody to chase. Trust the crest and stay on the power.",
    "bike2-5": "Long fast bends by the river, and somebody goes out every twenty seconds. Don't let it be us.",
    "bike2-6": "Brass on his own mountain. Stay patient, stay tight. Everybody runs wide eventually.",
    "bike3-1": "Glacier road. The shade is colder than the sun. Brake in the light, turn in the dark.",
    "bike3-2": "Black rock and big sweepers. Slide it like you mean it.",
    "bike3-3": "Somebody called the police on us, and I can guess who. Get across the city in one piece.",
    "bike3-4": "Serpent Pass, full grid, and the road's open, so expect cars. Rhythm. Left, right, left. Don't fight it.",
    "bike3-5": "Knockout on ice. Let the brave ones go first, and thank them as you pass.",
    "bike3-6": "Sable Frost never wastes anything. Make her waste one lap thinking about you.",
    "bike4-1": "One long run down the river road against the Summit crew, traffic and all. They're quick, but they've never been chased.",
    "bike4-2": "Rook's friends would like you off this mountain. Return the feeling.",
    "bike4-3": "Ring road, midnight, rain, police. I'd say be careful, but we're a bit past that.",
    "bike4-4": "Ashfall Ring. If you can win here, you can name the final. So win here.",
    "bike4-5": "The Kestrel. They've let us in for one morning. Fifteen corners. I'll talk you round.",
    "bike4-6": "Kade Rook, on the Kestrel. Everything I know is already in your hands.",
}

# ============================================================================ RADIO (during a race)
R = {
    "dell": {
        "start": ["And they're away. Nice and easy.", "Go go go. Mind the first corner."],
        "lead": ["That's the lead. Now keep it dull.", "You're in front. Clear road ahead.", "First place. Don't look back, it only slows you down."],
        "lost": ["They're past. Get back in the slipstream.", "Lost a place. Plenty of road left."],
        "final": ["Last lap. Bring her home.", "One lap to go. Spend whatever you've saved."],
        "takedown": ["Ha! I felt that from here.", "That is one way to pass.", "Somebody's paying for that panel, and it's not us."],
        "wreck": ["Talk to me. You all right? Good. Back in it.", "That'll buff out. Go again."],
        "win": ["Yes! That's how you build a car!", "Beautiful. Just beautiful."],
        "lose": ["Not today. The car's fine, and so are you.", "We'll go again. I've seen worse. I've driven worse."],
        "air": ["Four wheels, please. All of them, on the ground."],
        "nitro": ["Your boost is full. Straight road, then hit it."],
        "drift": ["Now that is a slide."],
        "last": ["You're running last. Move!"],
    },
    "wren": {
        "start": ["Clean start. Find your space.", "Right, off you go. Remember to breathe."],
        "lead": ["You're leading. Ride your own race now.", "First. Eyes up, look through the corner.", "Clear track. This is the good bit."],
        "lost": ["They got you. Get it back on the brakes.", "Place lost. Stay close, stay calm."],
        "final": ["Final lap. Everything you've got.", "Last lap. No heroics until the last corner."],
        "takedown": ["Ouch. Are they all right? Good. Keep going.", "Elbows out, I see.", "They'll remember that one."],
        "wreck": ["You're down. Get up, get up. The bike's fine.", "I've had worse before breakfast. Back on."],
        "win": ["You did it! You actually did it!", "That's how it's done. Oh, that was lovely."],
        "lose": ["Fine. We learned the road. Next time we take it.", "That hurts. Good. Now use it."],
        "air": ["Lovely. Now land it straight."],
        "nitro": ["Tank's full. Wait until the bike's upright, then go."],
        "drift": ["Look at you, sideways."],
        "last": ["Last on the road. Come on, wake up."],
    },
    "police": {"pursuit": ["Suspect vehicle in sight. Moving to intercept.", "This one is quick. All units, close the gap."], "busted": ["Suspect stopped. Good work, everyone."], "escaped": ["We've lost them. Stand down."]},
}

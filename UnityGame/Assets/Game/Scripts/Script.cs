namespace PMW
{
    /// The words of the story, as written in the script. One line, one voice: NAME: what they say.
    public static class Script
    {
        public const string Opening = @"MEERA: Four years, Arjun. The police closed it. Vikram is gone.
ARJUN: Brakes don't cut themselves, Amma.
MEERA: And sons don't come back from the dead. Eat something.
MESSAGE: Win tonight. Dockside. Clue about Rajan. N.
ARJUN: One more race. One more clue.";
        public const string FirstTip = @"DELL: Port Vardhan, wake up! There's a purple and white Northstar on my streets. Ten names on the harbour wall, Rebel. Win races, run jobs, make the police hate you, and Pip has to answer.";
        public const string Pip = @"PIP: Rebel? More like rebel without a clue, am I right, chat? Watch me humble a legacy!
ARJUN: Legacy's about to lap you.";
        public const string Nightjar = @"PIP: Clip that. No. DELETE that.
DEV: Nightjar. Dev Rao. I lost a brother to The Lift too. Difference? Yours might still be breathing.
ARJUN: Clue. Now.
DEV: Your father's telemetry was edited, bro. By someone with team access. Win races, I get fragments. Lose... well. Don't.
ARJUN: Why help me?
DEV: Same syndicate. Same bill. I want a receipt.
DEV: And bikes are mine. Find me at Nightjar Bikes when there's a bike race on.";
        public const string Sana = @"SANA: Closed circuit, Rebel. No traffic, no police, no excuses. Just lines. Show me yours.";
        public const string Salim = @"SANA: You drive like your father. Angry, but honest.
SALIM: Cut, beta. Not worn. Not failed. Cut. With a pit tool.
ARJUN: Who had access?
SALIM: Only team hands touch that line. Only family codes open that garage.
SALIM: I checked your father's brakes twice that morning. Twice. Someone checked them a third time.
SALIM: Take this bottle. Nitro. It was his. Shift, beta, and hold on.";
        public const string Marco = @"MARCO: Your little two-tone toy against this? Bring a priest, Rebel.
ARJUN: Bring brakes, Marco.";
        public const string Board = @"MARCO: She's yours. Treat her loud.
MEERA: You're hunting a ghost with a race car.
ARJUN: Then I'll outrun the ghost.
MEERA: Ghosts don't get tired, Arjun. Sons do.
RIA: VLIFT. Vardhan Lift. Cute. Your family name is on the crime, Rebel.
ARJUN: Or framed on it.
RIA: Framed men don't vanish, sweetheart. Guilty ones do.";
        public const string Yuki = @"YUKI: Pink slip, Rebel. My car, your car. Falling beautifully, one of us stops.
ARJUN: You sure?
YUKI: The Lift told me to race you. Nobody tells me how to lose.";
        public const string YukiTake = @"YUKI: Take her. She likes you. Traitor.";
        public const string YukiLeave = @"ARJUN: Keep her. I wanted the race, not the keys.
YUKI: Then borrow her whenever you like. That's not losing. That's respect.";
        public const string Call = @"VOICE: Stop digging, little rebel.
ARJUN: Say that again.
VOICE: Never lift. Remember?
ARJUN: Vikram? VIKRAM!";
        public const string Prince = @"PRINCE: I don't race for money, Vardhan. I race so people like you remember their place.
ARJUN: Mine's in front.";
        public const string PrinceAfter = @"PRINCE: You scratched... do you know what this car...
ARJUN: Now it looks raced. You're welcome.
PRINCE: This suit costs more than your garage.
ARJUN: Then bleed in it quietly.
DELL: Port Vardhan, wake up! The Rebel is ON the wall! This is not a racing season, this is a reckoning with a soundtrack!";
        public const string Tomas = @"TOMAS: Rajan owed me a rematch, boy. You'll pay his debt. In full. At speed.
ARJUN: He'd have beaten you again.
TOMAS: Probably. That's why I liked him.";
        public const string TomasAfter = @"TOMAS: Your father checked his brakes twice. Every race. Every time. Remember that, when they tell you it was failure.
TOMAS: Adrian Vale signed the telemetry order. I signed nothing. Your father was my rival, boy. Not my target.";
        public const string Lena = @"LENA: I fixed races for money. Your brother fixes them for religion. Which of us scares you more?
ARJUN: My brother is missing.
LENA: Is he.";
        public const string LenaAfter = @"LENA: Ask Adrian who signed the telemetry order. Then ask who signed his.";
        public const string Adrian = @"ADRIAN: I fix races, boy. Your father's was just... fixed permanently.
ARJUN: Say his name.";
        public const string AdrianAfter = @"ADRIAN: RAJAN! Rajan Vardhan! The order came from VLIFT, the code was family, that's all I know, that's ALL!
DEV: Arjun. I'm bringing the last papers over. Ten minutes, bro. Put the tea on.
ARJUN: Dev? There are headlights behind you. Dev!";
        public const string Ambush = @"KAVYA: We have a rider down at the docks. Purple and white motorcycle.
ARJUN: I can reach him. Or I can catch the car that did it.";
        public const string Saved = @"DEV: Clue first. Heroics later. Funeral never. You came anyway.
ARJUN: Shut up and hold on.
DEV: My brother owed them money. Yours... Arjun. What if yours owns them?
ARJUN: Don't.
DEV: I'm not saying it. I'm just not not saying it.";
        public const string Chased = @"ARJUN: Got you. Who sent you?
VOICE: The family did, little Vardhan.
DEV: Clue first, heroics later. Right, bro?
DEV: My brother owed them money. What if yours owns them?
ARJUN: He's my brother.
DEV: So was mine.";
        public const string Route = @"SALIM: This is his last lap. The telemetry they buried. Follow his line, beta.
RAJAN: Boys. Never lift your foot. Never lift your hand against your own. Never lift your eyes from the truth.";
        public static readonly string[] Lap = { "RAJAN: Patience here, boys. The road gives it back.", "RAJAN: Never lift your eyes from the truth.", "RAJAN: Vikram, stop adding words to my mantra." };
        public const string RouteEnd = @"ARJUN: I know, Appa. I know.
SALIM: The code used that night was Vikram's. Hands... we don't know whose hands.
ARJUN: He called me. He warned me. Killers don't warn.
DEV: Owners do. When the property gets loud.";
        public const string Ghost = @"DEV: Arjun... the way he takes turn four. My brother took turn four like that.
GHOST: ...";
        public const string GhostAfter = @"DEV: Bhai? You're alive? You let us... Amma still keeps your plate!
GHOST: Debt doesn't die, Dev. It drives.
DEV: Then stop driving! Come home!
ARJUN: Vikram owns it. Doesn't he.
GHOST: He owns everything, little Vardhan. Including the truth you're chasing.";
        public const string GhostSpared = @"ARJUN: Go home. Your debt is paid.
GHOST: Then on the last night, little Vardhan, I keep the police off you.
DEV: Bro. I will never make a joke about your driving again. For a week.";
        public const string GhostShamed = @"ARJUN: The car. The name. All of it.
GHOST: Then you are ready to meet him.
DEV: He was my brother, Arjun.";
        public const string Reveal = @"VIKRAM: Hello, little brother.
ARJUN: You let us grieve you.
VIKRAM: I let you live. There's a difference. The Lift wanted the whole bloodline gone that night. I negotiated.
ARJUN: Negotiated. With father's brakes.
VIKRAM: Father was going to expose everything. He chose honour over family. So I chose empire over blood.
ARJUN: He died with no brakes, Vikram!
VIKRAM: He LIFTED! At the end, with the wall coming, he lifted. And he still died. The mantra is a lie. I just stopped pretending.
VIKRAM: Final race. Dawn. Harbour to the island. Win, and take me to Kavya. Crash me, and take my throne. Either way, never lift.";
        public const string Gauntlet = @"DELL: Everybody who ever lost to the Rebel is on this grid. Last one through each lap goes home!
YUKI: Show them how to fall, Rebel.";
        public const string GauntletEnd = @"YUKI: Beat him, Rebel. Falling beautifully is wasted on tyrants.
TOMAS: For Rajan.
SANA: Clean line, Arjun. Whatever happens, clean line.
MEERA: Find your brother, I said. You found him. Now don't lose yourself. That's the whole instruction.
DEV: Whatever you choose at that last corner, bro, I ride with you. Even if it's stupid. Especially if it's stupid.";
        public const string Vikram = @"KAVYA: All units, hold position. Let the brothers talk.
DELL: Port Vardhan... the Rebel is going to the island. Whatever happens at dawn, remember where you were.
VIKRAM: You still drive his car. I drive his city.
ARJUN: You can have the city. I came for the truth.";
        public static readonly string[] Duel = { "VIKRAM: Father's mantra, Arjun! Say it!", "ARJUN: Never lift your foot...", "VIKRAM: NEVER LIFT!", "ARJUN: ...never lift your hand against your own!", "VIKRAM: He added that part for you. The soft one.", "ARJUN: He added it because of you." };
        public const string LastCorner = @"DEV: Last stretch, bro. He's yours to pass. Or to crash. Your call.";
        public const string Clean = @"VIKRAM: You never lifted. He'd be proud. That's the worst part.
ARJUN: Tell Amma yourself. You'll have time.
KAVYA: Vikram Vardhan. Hands where I can see them.
MEERA: I have moved your father's tools. It was time. Eat something, both of you.
DELL: The wall's been painted over, Port Vardhan. Number one: Arjun Vardhan. And under it: never lift your hand against your own.";
        public const string Crash = @"DEV: Arjun... what did you do?
ARJUN: Never lift. Never lose. Never forgive.
DEV: That's HIS line, bro.
DELL: The wall says number one: Rebel. I had a joke for this. I don't any more.
MEERA: Both my sons. One grave, one throne, one truth. Eat something, Arjun.";
        public const string Free = @"DEV: So. City's yours. Cars for you, bikes for me. Pick who's driving at any safe house.";
        public static readonly string[] DevStart = { "DEV: Bike race. My department. Hold my tea, Arjun.", "DEV: I don't do revenge. I do directions. Mostly forwards.", "DEV: Brothers by paint, bro. Watch this.", "DEV: Left! LEFT! ...my left. Warming up.", "DEV: The Nightjar's in a mood. So am I.", "DEV: Arm's fine. Ego's fine. Let's ride.", "DEV: One more. For bhai." };
        public static readonly string[] DevWin = { "DEV: And that's why you never race a man with nothing in his wallet.", "DEV: Did you see that? Tell me you saw that.", "DEV: New bike, same genius." };
        public static readonly string[] Won = { "ARJUN: One more clue.", "DELL: REBEL TAKES IT! Somewhere, a traffic cop just felt a disturbance!", "DEV: Bro. BRO. That was illegal in three districts." }, Lost = { "ARJUN: Again. Faster.", "DEV: That shortcut was a wall, sorry." }, Heat = { "KAVYA: Purple and white Northstar, pull over. This is Inspector Nair.", "KAVYA: Pull over, Vardhan. Your father would have.", "KAVYA: I know that car. I know that family.", "KAVYA: Heat rising. So is my patience." }, Away = { "ARJUN: Not today, Kavya.", "DEV: RUN, hero. Oh. You did." };
    }
}

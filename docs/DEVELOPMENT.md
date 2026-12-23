# Orbital Janitors: developer notes

The front page for players is [README.md](../README.md). Paths here start from the project folder.

A silly space cleaning game, single player first, with optional co-op. You are the janitor of a filthy
space station with a broken ship. Explore it, wash everything in it, get paid, fix the ship and fly to
the next one. Moves on a low-gravity jetpack.

## The loop

1. **New game** plays the story, then drops you in a dark, dirty station.
2. **Mission 1: turn on the power.** You start without a gun and can't clean yet. Find 3 fuses, put them in
   the power panel in the generator room, wipe the start-up chart (E) and throw the breakers in its order.
   The fuse spots and the order change with every new game.
3. **Open the janitor's closet.** The power opens its electric lock. On Bay 7 a small squirt gun is inside. Every
   later station has a closet too, with a gun add-on or something for the ship.
4. **Wash anything.** Walls, floors, ceilings, furniture, props and the ship each pay when spotless.
5. **Find the upgrade terminal and wash it.** With the power on, it opens the upgrade shop (E): better guns, upgrades for
   each gun, and an alternative fire for each. The more you clean, the more it is willing to sell you.
   Every station has its own terminal, power, fuses and closet.
6. **Find the ship's missing parts and repair it** (E at the ship, no power needed). Three repairs per station, each with
   two parts to find and a bill to pay, then you can fly on.
   You can come back later: what you finished stays clean.

| Station | Rooms | Things to wash | Pays about | Repairs |
|---|---|---|---|---|
| Bay 7 Station | 7 | 315 | 6,120 cr + 500 bonus | 600 / 900 / 1,300 cr |
| The Greasy Spoon | 8, bigger, tougher grime (x1.4) | 354 | 9,600 cr + 900 bonus | 1,300 / 1,700 / 2,200 cr |

A test robot that never rests or gets lost, and that shops sensibly on the way, washes them in about 43 and 31 minutes.
Expect a person to take a good deal longer. It can finish every single thing. The `career` command (see the tests below)
prints what it bought and when, which is the quickest way to check a change to the prices.

The Greasy Spoon is the last station so far. All numbers live in
`Assets/Scripts/Game/CrewData.cs` (stations, repairs, pay) and `Armory.cs` (guns, upgrades, ranks).

## Guns, upgrades and ranks

One gun in hand at a time. The spray button fires it and the alternative fire button fires its other mode, once bought.

| Gun | Where | Alternative fire |
|---|---|---|
| **Squirt Gun** | Closet on Bay 7 | **Water Balloon**, 150 cr, rank 1: washes a patch as wide as a chair |
| **Sudslinger** | 500 cr, rank 2 | **Floor Sweeper**, 400 cr, rank 4: a fan as wide as a broom |
| **Geyser** | 2,200 cr, rank 9 | **Pinpoint Jet**, 1,000 cr, rank 11: a thin jet that reaches 15 m |
| **Suds Cannon** | Closet at The Greasy Spoon | **Bubble Barrage**, 900 cr, rank 12: three bubbles at once |

Each has 4 or 5 upgrades of its own with 3 to 8 small levels (5 to 10% each), and the suit has three more: 124 levels in
all, for about 40,500 cr. One station pays for a fraction of that.

**Cleaning rank:** one rank for every tenth of a station the crew has ever cleaned, so 0 to 20 so far. Guns, alternative
fire and the higher levels each need a rank. It's shared by the crew and can't be lost.

**Nobody can get stuck.** The terminal won't sell anything that would leave the crew short for the ship, even if they only
clean four fifths of what is still dirty (`FreeToSpend` in `CrewState.cs`). From 95% clean, head office pays whatever is
still missing, so nobody has to hunt for the last speck to get away. Every hiding place and pile of trash is checked for being reachable from the floor
(`everywhere` in the tests).

## Ship parts, trash and the box monsters

**Ship parts:** six per station. The new game's seed picks which of the 12 or 13 hiding places they end up in, and the
ship's screen says which room each one is in.

**Trash:** 46 or 47 piles per station, worth 1 to 3 pieces each. New piles turn up slowly once 40% are gone. It's yours, not
the crew's. Two things take it:

- **The box monster** (Gulp on Bay 7, Burp at The Greasy Spoon) trades it for costumes, characters and emotes. It works
  without power. What you buy is kept on your own PC and comes along to every crew. Prices are in `Wardrobe.cs`.
- **The incinerator** pays the crew 8 cr a piece, five at a time. It needs power.

## Missions, secrets and gear

**Missions** show in the box at the top left and in the notebook (**Tab**): Turn On the Power, Tools of the
Trade (or Something in the Closet), Open for Business, Fixer-Upper, then Moving On (or Spotless on the last
station). The first four pay a little. The list is in `Assets/Scripts/Game/Missions.cs`.

**Every room hides one secret.** The notebook has a hint for each. Finding all of them on a station gives the
crew a permanent buff. Spoilers:

| Bay 7 Station | Secret |
|---|---|
| Hangar | Wash the humming crate |
| Corridor | Shut the three dripping valves |
| Canteen | Gnome on the vending machine |
| Supply Office | Gnome under the desk |
| Generator Room | **Turbo Pump** on the high shelf: jetpack refills 50% faster |
| Crew Quarters | **Spring Heels** under a bunk: higher jump |
| Janitor's Closet | Gnome in the corner |
| *All seven* | **Gnome Luck:** cleaning pays 15% more, on every station |

| The Greasy Spoon | Secret |
|---|---|
| Ship Dock | Golden teaspoon on top of the big dock doors (fly) |
| Diner | Play three songs on the jukebox |
| Kitchen | Wash the extractor hood |
| Cold Store | **Thermal Tank Cover** behind the snowman: 1 more second of jetpack |
| Washrooms | Golden ladle in the last toilet |
| Manager's Office | Golden soup spoon behind the picture |
| Generator Room | Golden ice cream spoon on the exhaust |
| Janitor's Closet | **Extra Long Gloves:** spray reaches 1.5 m further |
| *All eight* | **The Golden Spoon Club:** upgrades and repairs cost 15% less, on every station |

**Closet gear:** Bay 7 has the Squirt Gun. The Greasy Spoon has the **Suds Cannon** and the **Ship's Duck**, which rides
on the ship's nose from then on.
Names, hints, perks and buffs are in `Finds.cs` and `CrewData.cs`; where things are hidden is in
`Assets/Editor/StationSecrets.cs`.

**Closet gear and upgrades are personal; money and secrets are shared.** Everybody takes their own gun from the
closet and buys their own upgrades out of the crew's bank. Secrets, their suit upgrades, the buffs and the Ship's
Duck count for the whole crew.

**Saving:** saved on the **host's** PC after every finished thing, purchase and repair, in
`%USERPROFILE%\AppData\LocalLow\DefaultCompany\Orbital Janitors\crew.json`. Something half-washed starts
dirty again next time. Saves from the old one-room demo don't fit: they are copied to `crew.json.old` and
you start fresh. Saves from version 0.1 keep everything that's clean, get the Sudslinger, and are paid back what their old
upgrades cost. Settings and what you bought from a box monster are kept per PC.

## Solo and co-op

**Solo** runs the same game as a private one-player session that only this PC can reach: no network
setup, no port, nobody can join, and **Esc really pauses** (job clock included). **Play with friends**
opens the host/join panel. Both use the same save, so you can carry a solo game into co-op by hosting.
The solo start is `StartSolo` in `GameUI.cs`; `GameUI.Solo` is true while playing alone.

**Co-op is for up to six.** The host turns a seventh janitor away with a message. Everyone gets their own suit colour
and a name tag floating over their head: larger up close, faint behind walls. Crewmates aren't solid, but they nudge
each other aside, so nobody can block a doorway.

**Your janitor:** pick one on the title screen (Gus, Dot, Pip, Moe, Beep the robot, Zib the alien, Nan and Finn the
goldfish). The box monsters sell four more (Spike the cactus, Mitzi the cat, Crispin the toast and Gloop the jelly), eight
costumes and six emotes. If a crewmate already has the one you picked, you get the next free one. If you don't type a name, you go by
your janitor's name.

The host's save remembers what every friend owns, by a random ID their PC made up, so it is waiting for them next time.
Somebody who joins late gets the gear from the closets of earlier stations, so nobody is without a gun.
Joining, places, colours and faces are in `Assets/Scripts/Game/CrewDoor.cs`; `MaxCrew` there is the limit.

## The story

Nine short camera shots around the real station with typed captions, ending on a title card. It plays only
when you start a new game (Esc skips, click or Space moves on). The words, cameras and timing are the
`Shots` list at the top of `Assets/Scripts/Game/IntroDirector.cs`.

## Look and theme

Bay 7 Station is a 1970s-style orbital freight station: cream panels, orange/yellow/teal stripes,
chunky machinery, bad jokes stencilled on everything. The artwork is painted **on the washable
surfaces, under the grime**, so cleaning is what reveals the theme. Each surface has its own grime:
oily floor, sooty walls, space moss on cargo, moon dust on the solar panel.

| To change | Edit | Then |
|---|---|---|
| Murals, labels, posters, planet, the paint colours | `Tools/make_textures.py` (palette at the top) | `python Tools/make_textures.py`, then **Orbital Janitors > Rebuild Prototype Scene** |
| Bay 7 Station: rooms, props, fuse spots | `Assets/Editor/StationOne.cs` | Rebuild Prototype Scene |
| The Greasy Spoon | `Assets/Editor/StationTwo.cs` | Rebuild Prototype Scene |
| Closets, locks, gear and secrets | `Assets/Editor/StationSecrets.cs` | Rebuild Prototype Scene |
| Furniture and other shared props | `Assets/Editor/StationProps.cs`, `StationDetails.cs` | Rebuild Prototype Scene |
| The ship and its broken parts | `Assets/Editor/StationShip.cs` | Rebuild Prototype Scene |
| How walls, lights, grime and washable props are made | `Assets/Editor/StationKit.cs` | Rebuild Prototype Scene |
| Janitors (see `Cast` in `Wardrobe.cs`) | `Assets/Editor/JanitorArt.cs`, `JanitorFaces.cs` (the four you buy) | Rebuild Prototype Scene |
| Guns | `Assets/Editor/JanitorGuns.cs` | Rebuild Prototype Scene |
| Costumes | `Assets/Editor/JanitorCostumes.cs` | Rebuild Prototype Scene |
| Box monsters, incinerators, trash and ship parts | `Assets/Editor/StationLitter.cs` | Rebuild Prototype Scene |
| How janitors walk, aim, blink and perform emotes | `Assets/Scripts/Visuals/JanitorRig.cs` | nothing, it's live |
| Glow, exposure, vignette | `Assets/Scripts/Visuals/StationPost.cs` | Rebuild Prototype Scene |

Everything is generated by these scripts; there are no bought or downloaded assets. The Python step
needs `pillow`, `numpy` and `scipy`, and uses the Bahnschrift font that ships with Windows.
Rebuilding **replaces the scene**, so hand edits in `Station.unity` are lost.

The rebuild works out which spots a sprayer can really reach, and only those count, so nothing can become
impossible to finish. It prints a summary per station and an error if something can't be reached at all.

## Controls

| Action | Keyboard and mouse | PlayStation | Xbox / Steam |
|---|---|---|---|
| Move | WASD | Left stick | Left stick |
| Look | Mouse | Right stick | Right stick |
| Spray (once you have the gun and the power is on) | Hold left mouse button | R2 | Right trigger |
| Alternative fire (once bought) | Right mouse button | L2 | Left trigger |
| Change gun | Mouse wheel or 1 to 4 | D-pad left and right | D-pad left and right |
| Emotes | G | D-pad up | D-pad up |
| Jump / jetpack (hold in the air to fly) | Space | Cross or R1 | A or right bumper |
| Use: fuses, chart, breakers, gear, secrets, terminal, ship | E | Square | X |
| Notebook: missions and secrets | Tab | Create or touchpad | View |
| Show remaining dirt | Hold Q | Hold L1 | Hold left bumper |
| Talk to your crew (co-op) | Hold V | Hold Triangle | Hold Y |
| Pause menu / settings | Esc | Options | Menu |
| In menus: choose, go back, flip tabs | Mouse | Cross, Circle, L1 and R1 | A, B, bumpers |

### Text and screen size

Menus, the display and the story captions grow and shrink with the window by themselves. In **Settings** (main menu
or pause menu) there is also:

- **Text and menu size:** Small, Normal, Large or Largest. Large and Largest are meant for a TV across the room.
- **Screen:** fullscreen or window, and the resolution or window size. These only do something in the built game, not
  in the Unity editor.

A page that gets too tall for the screen scrolls with the mouse wheel or the right stick.

### Controllers

- **PS5, PS4 and Xbox:** connect it by cable or Bluetooth and press a button. The prompts change to that
  controller and change back when you touch the keyboard or mouse. PS5 vibration only works over a cable.
- **Steam Controller:** in Steam choose **Games > Add a Non-Steam Game to My Library**, pick
  `Builds\Windows\OrbitalJanitors.exe`, and start the game from Steam. Steam then presents the controller to
  the game as an Xbox one. If the names on screen are wrong, set **Button names** in Settings.
- Settings has stick speed, invert stick, vibration and button names.
- Code: `Assets/Scripts/Input/Controls.cs` (buttons), `Ui.cs` (menus and button pictures). It uses Unity's free
  Input System package next to the old input. If the editor ignores a controller in Play mode, restart it once.
- Not yet tried with a real controller, only with simulated ones.

## Play it in the Unity editor

1. Open the project in Unity Hub (**Add > Add project from disk**, pick this folder).
2. Open `Assets/Scenes/Station.unity`.
3. Press **Play**, then click **New game**.

### Live view

Double-click **`Open in Unity.cmd`** and leave the editor open: changes made by Claude show up in the Scene
view a few seconds after each step, with a note saying what changed. If you're in Play mode the update
waits until you stop. Switch it off with **Orbital Janitors > Live Updates**; **Orbital Janitors > Stand
Inside the Hangar** puts the Scene camera back in the bay. Each update rebuilds the scene, so hand edits to
`Station.unity` are lost.

Unity can't open one project twice, so builds and tests run in a second copy,
`E:\ClaudeCode\orbital-janitors-test`. It is overwritten from this folder every time: never edit it.
`Tools/live.sh` has the commands (`push`, `sync`, `build`, `release`).

If the scene is missing or broken, use the menu **Orbital Janitors > Rebuild Prototype Scene**.
It rebuilds the scene, materials and player prefab from code (`Assets/Editor/PrototypeSetup.cs`).

## The trailer and the short clips

The 71-second demo trailer and the seven tall clips for social media are made inside Unity: **Timeline** is the script,
**Cinemachine** moves the cameras and **Recorder** films them. The stations, grime, spray and menus are the real game.
The janitors follow the Timeline instead of players, and each shot sets its own dirt, money, guns and costumes.

- **Watch the trailer:** **Orbital Janitors > Trailer > Open the Trailer**, then press **Play**. It stops by itself.
  To watch a clip, open its scene in `Assets/Trailer/Shorts`.
- **Change it:** drag the blocks in the Timeline window, or click one and edit it in the Inspector (captions,
  who walks where, what's dirty, camera moves). A camera move always lasts as long as its block. While you
  scrub without pressing Play you see the cameras and captions; the janitors and the dirt only appear in Play.
- **Film it:** **Orbital Janitors > Trailer > Record the Trailer** or **Record the Short Clips**. The videos (60 frames a
  second, 1920x1080 or 1080x1920) go in a folder for this version of the game: `Recordings/0.2.0`, clips in `Shorts`.
- **Post it:** `python Tools/ready_to_post.py` turns those into files for the apps in `Recordings/0.2.0/To post`: cut to
  exactly the length of the music, with even sound, and every clip under 30 MB.
- The shot lists are written out in `Assets/Trailer/Editor/TrailerFilm.cs` and `ShortFilms.cs`. **Rebuild the Trailer** and
  **Rebuild the Short Clips** in the same menu lay them out again from there and lose changes made by hand in the Timeline.
- The music and the logo are made by `Tools/make_trailer_music.py` (the tunes; the instruments are in `Tools/band.py`)
  and `Tools/make_trailer_logo.py`. A beat is 28 frames, and the shot lists count in beats, so every cut is on one.
- In a tall picture the words stay away from the bottom and the right edge, where the apps put their own buttons.
- From the command line, in the test copy: `-executeMethod OrbitalJanitors.EditorTools.TrailerRecorder.FromCommandLine
  -trailerBuild -trailerFilm Shorts` (or names with commas: `Trailer,HiddenSunset`). Add `-trailerSize 360 -trailerFps 30`
  for a quick draft. The editor window must be open and not minimized.

The films have their own save file while they run, so your game is never touched. The films, their music and their logo
are left out of the finished game; the three packages only add about 1 MB to it.

## Test co-op on one PC

Unity's **Multiplayer Play Mode** runs a second player in the editor:

1. **Window > Multiplayer > Multiplayer Play Mode**.
2. Tick **Player 2**. Wait for it to start (a second window opens).
3. Press **Play**. Open **Play with friends** in both, click **Host** in the main window and **Join** in the Player 2 window
   (IP `127.0.0.1`, port `7777`).

## Play with a friend

- **Same house:** host, open the pause menu and press **Copy my home address**. Your friend presses **Paste** next to
  *Host's address* and joins.
- **Over the internet:** tick **Let friends join over the internet** (before hosting, or in the pause menu). The game asks
  the router to open its port (UPnP) and closes it again when the session ends. Then **Copy my internet address**. The
  address is copied but never shown, in case you're streaming. It lives in `Assets/Scripts/Game/PortOpener.cs`.
- **If the router says no:** forward **UDP port 7777** by hand, or put everyone on a free Tailscale network and use the
  host's Tailscale address. (Later: Steam's own networking.)
- Everyone needs the same version. The host turns other versions away with a message (`CrewDoor.cs`).
- What the game sends, voices included, isn't encrypted, as in most games you host yourself.

## Voice chat

Six people talking needs no account and no outside service: it goes through the host like everything else.

- **Settings > Voice chat** (or the pause menu): Off, Hold to talk (the default) or Open mic, which microphone, a volume
  bar, hearing yourself, how loud the others are, and a tick per crewmate to stop hearing them.
- The microphone is only on during co-op or while that page is open. Playing alone never touches it.
- `Assets/Scripts/Voice/`: `VoiceChat.cs` (microphone, when to send, evening out the volume), `VoiceCodec.cs` (16,000 samples
  a second at 4 bits, about 75 kbit/s per person talking, 40 ms packets), `VoiceEar.cs` (waits 70 to 240 ms so late packets
  still fit, covers up lost ones, and plays it from the speaker's helmet).
- Tested with synthetic voices through a virtual microphone, on a simulated bad connection too (5% lost). Not yet with real people.

## Releases

1. Raise `Version` in `Assets/Editor/PrototypeSetup.cs`.
2. `bash Tools/live.sh build`, test it, then `bash Tools/live.sh release`.
3. `bash Tools/publish.sh "What's new"` zips the game (without Unity's do-not-ship folder) and puts it on GitHub.

`Assets/Meshes` and `Assets/Scenes/Station.unity` are generated and big (about 60 MB each time they change), so only commit
them when a station really changed.

## Automated tests (for development)

`career` washes the whole station and shops on the way, `career greedy` wastes every credit it is allowed to and then checks
that the ship can still fly, `everywhere` checks that every part and pile of trash can be reached, and `gallery FOLDER`
takes line-up pictures of every character, costume, gun and emote.

Pretend controllers: `pad ps5|xbox|steam|off`, `press south`, `stick left 0 1 1`, `trigger right 2`, `key`.
Sizes: `text 1.5` (text and menu size), `window 1280 720 [full]`.
Voice: `voice hold`, `talk 1`, `mute 2 1`, `ear 1` and the flags `-voicefile`, `-mic`, `-badnet`, `-quiet`. Tests never open a real microphone unless told to.

Launch copies with `-autotest`; `-do` is a little timed script. Every command is listed at the top of
`Assets/Scripts/Dev/AutoTest.cs`. Tests use their own save, never yours. This one washes the whole first
station the way a player would, 20 times faster, and reports pay per minute and anything unfinishable:

```powershell
.\Builds\Windows\OrbitalJanitors.exe -batchmode -nographics -autotest solo -freshsave -seconds 280 -logFile Logs\wash.log -do "2 speed 20; 2 kit; 6 wash"
```

**Played by typing.** `Tools/play.sh` lets a tester (or an AI) play the real game with typed commands such as `go canteen` or
`wash hangar 120`. It walks, aims and flies at a person's speed, and the clock only runs while everyone is doing
something. The commands and the clock are in `Assets/Scripts/Dev/AgentPlayer.cs`.

### Six-player playtest, 22 December 2026 (version 0.1, before the prices went up)

Six AI players shared one shift on Bay 7 Station from a new game. Times are game time: their thinking time is not
counted, and they always know the way, so expect real people to be slower.

| What | When |
|---|---|
| Chart read / all three fuses found / **power on** | 0:10 / 0:33 / **0:38** |
| Guns picked up | 0:42 to 0:47 for four players, then 0:57 and 1:23 |
| Upgrade terminal washed | 0:53 |
| First upgrade, per player | 1:55, 2:28, 2:40, 2:53, 3:16, 3:23 |
| First level II upgrade | 4:36 (one player never bought one) |
| Ship ready to fly | 6:21 |
| **Station 100% clean** | **7:40** |
| All seven secrets | 8:15 |

A single AI player got the power on at 1:48 and was at 36% after about 20 minutes. The crew had 1,305 cr left over.

## How it works

| Piece | File |
|---|---|
| Dirt mask per surface, painting, progress | `Assets/Scripts/Cleaning/DirtMaskSurface.cs` |
| Everything washable on the station, progress and pay | `Assets/Scripts/Cleaning/CleaningJob.cs` |
| Six players at most, places, colours, faces; what each player owns | `Assets/Scripts/Game/CrewDoor.cs` |
| Bank, upgrades, power, repairs, travel (host-owned, networked) | `Assets/Scripts/Game/CrewState.cs` |
| Missions; secrets, gear and buffs | `Assets/Scripts/Game/Missions.cs`, `Finds.cs`, `SecretSpot.cs` |
| Station and repair definitions (tuning) | `Assets/Scripts/Game/CrewData.cs` |
| Guns, alternative fire, upgrades, ranks and prices (tuning) | `Assets/Scripts/Game/Armory.cs` |
| Characters, costumes and emotes for trash | `Assets/Scripts/Game/Wardrobe.cs`, `Visuals/Mannequin.cs` (the mirror) |
| Save file / settings | `Assets/Scripts/Game/CrewSave.cs`, `GameSettings.cs` |
| Grime look (flat walls and floors; 3D props) | `Assets/Shaders/Dirtable.shader`, `Prop.shader` |
| Player: movement, jetpack, sprayer, networking | `Assets/Scripts/Player/JanitorPlayer.cs` |
| Opening story | `Assets/Scripts/Game/IntroDirector.cs` |
| Solo/co-op start, menus, HUD, crew terminal, name tags (temporary IMGUI) | `Assets/Scripts/Game/GameUI.cs` |
| Builds the scene, prefabs and game | `Assets/Editor/PrototypeSetup.cs` |
| Station look, janitor look, mesh toolbox | `Assets/Editor/Station*.cs`, `JanitorArt.cs`, `MeshKit.cs` |
| Picture effects, moving set pieces, walk animation | `Assets/Scripts/Visuals/` |
| Splashes, grime flecks, completion sparkle/bell, one-shot sounds, station hum | `Assets/Scripts/Juice/JuiceDirector.cs` |
| All sound effects, synthesized in code (no audio files) | `Assets/Scripts/Juice/ProceduralAudio.cs` |

**Feel / juice:** spray hiss + a gritty scrub sound that gets louder the more dirt is coming off,
water mist and grime-coloured flecks bouncing off the surface, slight camera shake and sprayer
recoil, jetpack flame + rumble + FOV kick, landing thud. When a surface hits 98.5% the last specks
vanish, it flashes, a bell rings and "+credits" floats up. Finishing the whole job plays a fanfare.
The HUD shows what you're aiming at and its % clean, and credits count up.

**Networking:** Netcode for GameObjects. Each player owns their own movement. Spraying sends
tiny "stroke" messages (which surface, where, how big); every PC paints the same strokes, so
the grime stays in sync without sending images. Late joiners get the current masks from the host.
Progress is worked out on each PC from the same data. The bank, upgrades, power, repairs and current station
live on a host-owned `CrewState` object: anyone can ask, the host checks it and applies it for everyone.
Travelling sends just the station number and a dirt seed, so every PC generates the same grime.

## Known prototype limits

- Two stations. After repairing the ship at The Greasy Spoon there is nowhere further to go yet.
- Placeholder synthesized sounds and IMGUI menus.
- Joining over the internet needs a router that lets games open ports, until Steam networking is added.

## Next steps (roadmap)

1. Play it by hand; tune prices, pay and grime toughness in `Armory.cs` and `CrewData.cs`.
2. More stations, and a different kind of puzzle on each.
3. Real UI (uGUI/UI Toolkit) and real sound to replace the placeholders.
4. Steam integration (lobbies + P2P) for release.

### Ideas for later (not built)

**Station events.** Now and then something goes wrong while you're cleaning:

- **The power goes out.** The lights and the water pumps stop, and somebody has to go back to the generator and restart it.
- **The gravity shuts off** for a short while. Everything that isn't bolted down floats, janitors included.
- Other trouble with the station itself, in the same spirit.

To settle first: how often, a warning beforehand, a setting to switch them off for people who want a quiet wash, and what
happens to somebody who is up near the ceiling when the gravity comes back.

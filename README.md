# Orbital Janitors

![Orbital Janitors: space won't clean itself](docs/images/logo.jpg)

In the year 2974, humanity finally reached the stars. Within a week, the stars needed a wash. That is where you come in.

Orbital Janitors is a silly space cleaning game for one to six players. Turn the power back on, find your squirt gun, wash
every wall, floor and ceiling of a filthy space station, work your way up to bigger guns, find the missing parts of your
ship and fly to the next station. Trash you pick up can be burned for money, or fed to the box monster, who sells hats.

**[Download the demo for Windows](https://github.com/drumngolfer/orbital-janitors/releases/latest)** | [Watch the trailer](https://github.com/drumngolfer/orbital-janitors/releases/latest/download/OrbitalJanitors_Trailer.mp4)

| | |
|---|---|
| ![Washing the hangar wall](docs/images/washing.jpg) | ![Talking to your crew](docs/images/crew.jpg) |
| ![The four guns](docs/images/guns.jpg) | ![Costumes from the box monsters](docs/images/costumes.jpg) |

## Install it

1. Download **OrbitalJanitors-demo-windows.zip** from the [latest release](https://github.com/drumngolfer/orbital-janitors/releases/latest).
2. Right-click it, choose **Extract All**, and open the new folder.
3. Run **OrbitalJanitors.exe**. Windows may say it doesn't know the publisher, because this is a small home-made demo that
   isn't signed. Choose **More info > Run anyway** if you're happy to go on.

It needs 64-bit Windows 10 or 11 and about 1 GB of space. A mouse and keyboard or a PlayStation, Xbox or Steam controller all work.

**If it doesn't run smoothly,** open **Settings** and pick a lower **Picture quality**. The same page can show an **FPS counter**,
and it names the graphics card the game is using. On a laptop with two of them, make sure that it is the fast one. If it isn't,
open Windows **Settings > System > Display > Graphics**, add the game and choose **High performance**.

## Play together

Up to six janitors. One person hosts and the others join. **Everyone needs the same version of the game.**

**If you're hosting**
1. Choose **Play with friends**, tick **Let friends join over the internet**, and press **Host**.
2. If Windows asks about the firewall, allow it.
3. Press **Esc**, then **Copy my internet address**, and send it to your friends in a private message. It is your home's
   internet address, so don't post it in public.

**If you're joining**
1. Choose **Play with friends**, press **Paste** next to *Host's address*, and press **Join**.

**If nobody can get in,** the host's router may not let games open ports. Let someone else host, forward UDP port 7777 to the
host's PC, or put everybody on a free [Tailscale](https://tailscale.com) network and join with the host's Tailscale address.

### Voice chat

Hold **V** (Triangle or Y on a controller) to talk. The names of whoever is speaking light up over their heads and in the top
right corner. **Esc > Voice chat** has an open microphone, a different microphone, volumes, and a way to stop hearing somebody.
Wear headphones so your friends don't hear themselves.

Your microphone is only on while you're playing with friends or looking at that page. Voices go straight through the host's
game and are never recorded. Like the rest of the game's traffic, they aren't encrypted.

## Controls

| | Keyboard and mouse | PlayStation | Xbox |
|---|---|---|---|
| Move and look | WASD and mouse | Sticks | Sticks |
| Spray | Left mouse button | R2 | RT |
| Alternative fire, once you have bought it | Right mouse button | L2 | LT |
| Change gun | Mouse wheel | D-pad left and right | D-pad left and right |
| Use | E | Square | X |
| Jump, then hold in the air to fly | Space | Cross | A |
| Show what is still dirty | Q | L1 | LB |
| Notebook: missions and secrets | Tab | Create | View |
| Emotes | G | D-pad up | D-pad up |
| Talk to your crew | V | Triangle | Y |
| Menu | Esc | Options | Menu |

## This is a demo

There are three stations, the sounds are placeholders, and something will probably go wrong. If it does, please
[write it down here](https://github.com/drumngolfer/orbital-janitors/issues) with what you were doing at the time. If you're
asked for `Player.log` (in `%USERPROFILE%\AppData\LocalLow\Lost Mop Games\Orbital Janitors`), send it privately, because it
contains your Windows user name.

## For developers

Made in Unity 6000.7.1f1. Open the folder in Unity Hub, open `Assets/Scenes/Station.unity` and press Play.
Everything else is in the [developer notes](docs/DEVELOPMENT.md).

There is no open-source licence: you're welcome to play the demo and read the code, but please ask before reusing any of it.

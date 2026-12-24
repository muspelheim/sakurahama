<p align="center">
  <img src="docs/img/banner.jpg" alt="Mio raises two frozen tuna under the sakura on the shopping street of Sakurahama" width="100%">
</p>

<p align="center">
  <b>A third-person shooter that seriously thinks it is an anime.</b><br>
  A Japanese shopping street, sakura, zombies with office problems,<br>
  and secret techniques named after the Tuesday sale.
</p>

<p align="center">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-GPL--3.0-db1a6b" alt="License: GPL-3.0"></a>
  <img src="https://img.shields.io/badge/Unity-6000.3-222222?logo=unity" alt="Unity 6000.3">
  <img src="https://img.shields.io/badge/platform-Windows-0078d4" alt="Platform: Windows">
  <img src="https://img.shields.io/badge/purchased%20assets-0-ff9ec7" alt="Purchased assets: 0">
</p>

<p align="center">
  <b>English</b> · <a href="README.ru.md">Русский</a>
</p>

<p align="center">
  <img src="docs/demo.gif" alt="Sword strike, the frozen tuna, the express train and a rage technique" width="720">
</p>

<p align="center"><b>▶ Half a minute with sound</b></p>

https://github.com/user-attachments/assets/4096ae1c-28d5-417d-9930-5a7aaa69237f

<p align="center">
  <a href="docs/demo.mp4?raw=true">Download the full demo: 55 seconds, 1080p, 44 MB</a>
</p>

> [!WARNING]
> Cartoon blood, flying limbs and bright flashes.

## What is going on

Mio went out for a melonpan. The street had other plans.

**By day** there are five waves, a manager at the shrine and a way out up the stairs. **By night** there is a festival that never ends and a record to beat.

|  |  |
|---|---|
| <img src="docs/img/slash.jpg" alt="Sword strike"> | <img src="docs/img/rage.jpg" alt="Rage technique"> |
| **Fight.** A pistol plus one heavy weapon: shotgun, rifle or twin swords. Tanto, dodge, slide, finishers. | **Rage.** A full bar buys one strike: the eyes, the name of the technique, silence, and then everybody falls apart. |
| <img src="docs/img/market.jpg" alt="Zip line to the market"> | <img src="docs/img/train.jpg" alt="The express train"> |
| **The town.** Back lanes, a market, a station, roofs, ladders and zip lines. | **The express.** Pull the lever on the platform. It hits everyone on the tracks, Mio included. |
| <img src="docs/img/tuna.jpg" alt="Two frozen tuna"> | <img src="docs/img/cards.jpg" alt="Three cards"> |
| **Evolution.** A maxed-out weapon turns into something else. The swords turn into two frozen tuna. | **Cards.** One of three between the waves, and every one has a catch. |
| <img src="docs/img/karaoke.jpg" alt="Karaoke boss"> | <img src="docs/img/director.jpg" alt="The director in a robot of vending machines"> |
| **Hamada, legend of karaoke,** attacks on the beat of the music. | **Director Tokugawa** sits in a robot made of vending machines. It comes apart. |
| <img src="docs/img/granny.jpg" alt="Granny hits with her bag"> | <img src="docs/img/shrine.jpg" alt="The walking shrine"> |
| **Errands.** See grandma to the station. She fights with her bag. | **More errands.** The bearers are ill, so the shrine walks home by itself. |
| <img src="docs/img/cart.jpg" alt="Ramming with a shopping cart"> | <img src="docs/img/night.jpg" alt="Night festival"> |
| **Useful junk.** Shopping carts, spilled ramen, crates of fireworks, somebody's leg. | **The night festival** with a vending machine for a friend. |

Also inside:

- **Wounds matter.** A shot knee limps, a lost leg crawls, a flying body knocks down its neighbours. Bosses too.
- **Onigiri grenades:** tuna explodes, wasabi blinds, mochi glues, a lucky cat gathers a crowd.
- **Fifteen events** in the middle of a wave: rush hour, a pigeon conspiracy, zero gravity, the tax office, a kaiju foot.
- **A shiba** on the payroll. It brings parts and trips zombies. You can pet it.
- **A work record** between runs: the higher the position, the better the start.

## Controls

| Key | Action |
|---|---|
| WASD, Shift, Space | walk, run, jump. A double tap on W also runs |
| Left / right mouse button | shoot or slash / aim or guard |
| Ctrl | dodge |
| C, Shift + C | crouch behind cover, slide |
| X | rage technique |
| V | tanto, or a finisher over a fallen enemy |
| G, wheel | hold and let go to throw an onigiri, choose the filling |
| T | pick up what lies near, throw it |
| E | everything else: ladder, wire, cart, lever, part, vending machine, dog |
| 1, 2, Q | pistol, heavy weapon, swap |
| R, F, Tab | reload, turn to the nearest threat, upgrades |
| N, M, Esc | next wave (map on the title screen), sound, pause |

The story lines in the game are in Russian, the shouts are in Japanese, the short labels are in English.

## Build it

You need Windows and Unity 6000.3.12f1 with any licence, the free Personal one is enough. The download is about 320 MB.

```powershell
git clone https://github.com/muspelheim/sakurahama.git
cd sakurahama
powershell -ExecutionPolicy Bypass -File Tools\build.ps1 -Only Build
```

The game appears in `Build\Sakurahama.exe`. If Unity is installed elsewhere, add `-Unity "path\to\Unity.exe"`. Keep the folder path short: Windows does not start programs whose path is longer than 260 characters.

`-mute` starts the game without sound, the first M brings it back.

## How it is made

There are no hand-placed scenes. The street, the shops, the weapons, the bosses' costumes and most props are generated by C# in `Assets/Editor`, sound effects are synthesised at start-up. Scenes can still be edited by hand, and a rebuild keeps the edits.

| `Assets/Scripts` | What is inside |
|---|---|
| `Core` | flow of the game, clocks, controls, texts, saves |
| `Heroine` | Mio: movement, camera, rage, finishers, evolution |
| `Guns` | weapons, grenades, throwing, parts |
| `Enemies` | zombies, wounds, moods, bosses |
| `Perks` | the effects layer: cards and strange parts |
| `Events` | mid-wave events and errands |
| `World` | the town, train, ladders, wires, traps, cart, buddy |
| `Screen`, `Show` | everything over the picture; particles, blood, sound, music |
| `Tests` | a bot that plays the game, staged shots, the film camera |

Adding things is short work:

- **A card or a strange part:** one entry in `Perks/Cards.cs` or `Perks/Quirks.cs`.
- **An event:** a class derived from `Mess` and a line in `Events/Trouble.cs`.
- **An errand:** a class derived from `Errand` in `Events/Errand.cs`.
- **A zombie or a boss:** an entry in `Enemies/Breed.cs` or `Enemies/Role.cs`.

The bot plays without a window and writes a log and pictures:

```powershell
.\Build\Sakurahama.exe -batchmode -autotest AutoTest 240 -healed
```

The demo above was also played by the bot. [Tools/trailer.txt](Tools/trailer.txt) lists the cuts, `Assets/Editor/Trailer.cs` puts them on the beat.

## Credits

Characters are VRoid samples by pixiv, animations are by Quaternius, `.vrm` loading is UniVRM, the font is M PLUS Rounded 1c. Music by HydroGene, playgb.com, ISAo (airyluvs.com) and David McKee (ViRiX). Links and licences are in [CREDITS.md](CREDITS.md).

The idea and the mood come from a video by AmirMushich. None of that game's code, models or textures are used here.

The code was written together with [Claude Code](https://claude.com/claude-code).

## License

The code and everything made for this project are under [GPL-3.0](LICENSE). Third-party assets keep their own licences, see [CREDITS.md](CREDITS.md).

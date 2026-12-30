# Grunt Work

Grunt Work is a cooperative siege game for one to six local players. You keep the army fighting by hauling supplies, not by swinging a sword.

**Campaign:** Hold three fortresses across 20 waves. Defeat the Ram on wave 5 and the Troll on wave 10 to open the two northbound expeditions. At the last fortress, survive the Captain on wave 15 and defeat the King on wave 20. Allow about half an hour for a clean run. [Campaign design and pacing](CAMPAIGN.md)

**Playable today:** Load the archers, patch the gate and pour boiling oil in a one-screen fortress workshop. Movement does all the essential work. Use the confirm button to throw cargo.

## Play on Windows x64

**Shipping on Steam?** Use the [Steam release checklist](STEAM_RELEASE.md) for store approval, SteamPipe uploads, hardware testing and launch day.

**Quick Steam Link testing:** With the .NET 10 SDK installed, double-click [publish.cmd](publish.cmd) or run `./publish.cmd` from Git Bash. In Steam, choose **Games → Add a Non-Steam Game to My Library → Browse** and select `artifacts/win-x64/GruntWork.exe`. For each update, close the game, rerun the script and launch the same shortcut. This builds locally; it doesn't upload to Steamworks.

Keep the **entire** `artifacts/win-x64` folder together. Open `GruntWork.exe`, or run this from the repository root in Git Bash.

```bash
./artifacts/win-x64/GruntWork.exe
```

**Non-Steam library artwork:** Steam doesn't automatically import custom artwork from a local build. Right-click the portrait tile in your library and choose **Manage → Set custom artwork** with [cover.png](Steam/cover.png). After launching, repeat on the wide Recent Games tile with [wide.png](Steam/wide.png). Right-click the game details banner to set the [custom background](Steam/hero.png) and [custom logo](Steam/logo.png) separately. The Windows executable embeds the [icon](Steam/GruntWork.ico); if an existing shortcut still shows a blank icon, click its icon in **Properties → Shortcut** and select that file.

The published build runs offline. No SDK, editor, Steam account or installed font is needed. Choose **Endless** to chase a high score on one base, **Full Siege** for twenty waves on one base, or **Campaign** for the three-fortress journey.

**Campaign expeditions:** Walk or throw supplies to the cart near the bottom center of the first courtyard. It holds 24 arrow bundles, six logs and six repair kits. Try eight arrow bundles for one or two players, or 14 for a larger crew. Pack two logs for the bridge and another four for the next gate. After waves 5 and 10, take as long as you need to pack. Stand at the cart empty-handed and press confirm to take everyone north.

**The Canyon Pass:** The route marker follows the wagon, not a countdown. Stop at the tail for arrows, the left rail for logs or the right rail for kits. The load shrinks as you take supplies. Walk arrows to an archer with two shots or fewer. Confirm at the wagon to stow unwanted cargo.

- **Keep moving.** On the first trip, stop by the fallen tree to chop. The crew automatically packs up to two logs. More hands chop faster. On the second trip, dodge the marked rockfalls to avoid being stunned. Enemies keep coming while you're stopped.
- **Watch the flanks.** The guards brace against knights, hounds and, for larger crews, shield troops. A log patches one shield hit; a kit restores a whole shield. Each unblocked hit costs the wagon 10 health. Bring a kit to the center of a damaged wagon to repair it.
- **Look for the tent.** Stop at the passing camp to scavenge up to three arrow bundles and a kit. During the cliff ambush, keep both archers firing at the lookouts.
- **Fix the bridge.** Deliver two logs to the gap. If you've run out, stop at the scrap pile by the crossing to chop more.

**Arriving at a fortress:** Survive the canyon and go straight into the new courtyard. Up to four packed logs automatically repair the gate from 40 to 100 health. If you're short, bring more logs or kits to finish the job. At 100 the gate returns to full strength. Spare supplies unload at the usual pickup stations. The cart returns when wave 10 starts so you can load it before the Troll falls.

**Retreat:** Losing the cart returns you to packing. Losing a forward gate sends you back one fortress to defend its last wave again. Your perks and XP travel with you; replaying cleared waves doesn't grant extra XP. Only the starting gate's destruction ends the run in defeat.

| Device | Move or navigate | Join or confirm | Leave or back | Ready, begin or pause |
| --- | --- | --- | --- | --- |
| Gamepad | Left stick or D-pad | A / south | B / east | Start |
| Keyboard 1 | WASD | Space, E or F | Q or G | Left Shift or T |
| Keyboard 2 | Arrows | Enter | Right Shift | Backspace |
| Keyboard 3 | IJKL | U | O | P |

Escape pauses or backs out of menus. In the lobby it closes the captain's editor or edits a ready captain. From character browsing it returns the crew to the tavern, where it drops the captain. Multiple keyboard seats share the keyboard's simultaneous key limit.

### Endless and achievements

Endless awards 10 points per ordinary enemy defeated, 250 per boss and 1,000 per wave cleared. Surviving enemies that withdraw score nothing. The 20-wave roster repeats with increasing pressure (up to 5×), retaining your upgrades. Overtime keeps XP and personal picks going after level 20. Standard and Relaxed have separate local team records, saved on wave clears and defeat. There is no online submission.

Open **Achievements** from the title screen to see all 20 medals, their cheat rewards and which cheats are on. Move up/down to browse and left/right to switch columns. Highlight a medal to see its goal and effect. Confirm toggles an unlocked cheat, Start clears all, and Back returns to mode selection. You can combine effects; selecting a conflicting rule replaces the old one. Earned medals persist, but active cheats reset when you close the game.

Goals are checked on wave clears using the current crew's run totals. Old best waves count toward wave milestones. Each new medal gets its own notification showing the achievement and unlocked cheat. Reduced Motion removes the slide animation.

**Any active cheat disables high scores**, including cosmetics, on both Standard and Relaxed. Your run score is still visible. Cosmetic-only runs can still unlock medals, hats and recruits. Gameplay cheats disable those rewards as well. Clear all cheats before starting a ranked run.

The board shows **Local** for standalone saves, **Steam** for synced medals or **Sync pending** while the game waits to sync. Steam builds use separate saves per Steam account. Scores stay local. See [Steam setup and verification](STEAM_RELEASE.md#steam-achievements).

**Try everything now:** Double-click [preview-cheats.cmd](preview-cheats.cmd) with the .NET 10 SDK installed, or launch the executable with `--preview-cheats`. Open Achievements and toggle any modifiers. Preview never writes to your save.

### Music

The game includes six music tracks across four scenes, recorded effects, recruit voices and supply calls. Music and any ambience soften while recruits or station callers speak and recover over 0.4 seconds. See the [audio production checklist](AUDIO_CHECKLIST.md) for the release inventory and listening checks.

Drop tracks directly into any of these folders under `src/GruntWork.Game/Music/` and rebuild, or edit the same folders under `Music/` beside the executable and restart:

- `menu/` — title, Hiring Hall and Controller Check
- `gameplay/` — preparation, waves, overstock collection and perk choices, without restarting between them
- `victory/` and `defeat/` — the corresponding results screen

The build copies the music tree. At startup the desktop game scans each folder (not subfolders) for MP3, OGG Vorbis and WAV, ignoring extension case. Use mono or stereo at 44.1 or 48 kHz, preferably 16-bit PCM for WAV. MP3 and Vorbis stream; WAV loads into memory. No tracks or manifest are required. Missing or empty folders are silent; unreadable tracks are skipped. Each folder shuffles without replacement and tracks crossfade for up to 1.5 seconds. Settings saves SFX and music levels independently; Mute silences both. Phones only send input and never request browser audio playback.

### Local audio manager (Windows development only)

Double-click [audio.cmd](audio.cmd) with the .NET 10 SDK installed. Select **Music** or **Ambience** to edit a scene's shuffled playlist, or **Effects** to audition and replace individual cues. Use **Level** to trim or mute the selected scene or cue. **Play** previews one clip per channel together.

**Edits save directly to [the game project](src/GruntWork.Game/).** Picking, generating, removing or replacing clips updates that playlist or cue. Level changes update [AudioLevels.json](src/GruntWork.Game/AudioLevels.json). Close the game and run [publish.cmd](publish.cmd) to update your usual executable. No export or manual copy is needed. Review the changed audio before distributing a build.

The picker copies music, ambience, voices and WAV effects into `%LOCALAPPDATA%\GruntWork\AudioManager\Library`. **Effects → Set WAV/MP3** converts MP3 effects to mono 16-bit PCM WAVs in the adjacent `ImportedEffects` folder. Preview, test play and export use the managed copies. Originals are untouched; select a revised file again to import it.

On startup, Audio Manager copies existing external assignments into the library. Missing files stay listed for repair. After a successful import, you can remove the originals from Downloads. Back up the Audio Manager folder, not just the mix JSON.

For character dialogue, select **Voices**, choose a recruit and a moment, then **Add lines**. Select one or more WAV, MP3 or OGG Vorbis files. Each playlist shuffles without replacement. Empty playlists are silent. Voices follow SFX volume and mute.

- **Selection (Ready)** plays on confirmation, not browsing. Simultaneous picks take turns through preparation.
- **Level up** picks one recruit receiving cards. **Victory** picks one crew member on a win, never a defeat.
- **Field chatter** picks a crew member every 18–28 seconds during active waves. Wave and supply calls take priority; chatter waits at least five seconds after a supply call.

**Launch test game** runs the local mix with separate game saves. Relaunch after edits. Ambience plays alongside music and follows the game's music volume. The manager stores file paths and levels in `%LOCALAPPDATA%\GruntWork\AudioManager\mix-v2.json`. Removing a track removes the project copy, not the library copy or download.

**Reset to game** restores the clips and level from before the first edit to that cue in this checkout. Those backups live in the ignored `tools/AudioManager/Originals/` folder. Normal launches and publish read only game content, never the private mix, backups, profiles or key.

**Export mix** optionally writes a separate review snapshot to an empty folder. This includes unmuted game defaults and local selections, not just changes. Use unique filenames within each playlist. Muting keeps the project file at zero volume; remove a clip to exclude it from the build.

- `Music/<scene>/` and `Ambience/<scene>/` use the same four lowercase scene names.
- `Voices/<ROSTER NAME>/<moment>/` uses Selection, LevelUp, Victory or Field, e.g. `Voices/PIP/Selection/hello.wav`.
- **Effects → Add calls** adds one or more WAVs or MP3s to a supply or WaveStart playlist. **Remove** takes out the selected line. Export keeps the WAVs under `Calls/<item>/` or `Calls/WaveStart/`. A single uncaptioned override still exports as `Calls/<item>.wav` or `Calls/WaveStart.wav`.
- `Effects/<cue>.wav` overrides other synthesized effects, including Reward. **Remove** clears a local WAV override; **Reset to game** also restores the level.
- `AudioLevels.json` carries level changes, including muted built-ins. Clips at zero level are omitted from export.

#### Generate dialogue with ElevenLabs

1. Create a private key in [ElevenLabs developer settings](https://elevenlabs.io/app/developers/api-keys) with **Voices: Read** and **Text to Speech** access. Consider setting a spending limit. Never paste the key into source files, notes or dialogue.
2. In [audio.cmd](audio.cmd), choose **Voices → recruit → ElevenLabs… → API key…**. Paste it into the masked field and click **Save key**. This loads your account voices without generating speech. Use **Load voices** to refresh the list, or **API key… → Forget key** to remove the saved key.
3. **Choose recruit…** shows all 30 portraits in game order. Each shows a suggested voice from the loaded account, or a style if no match is available. Suggestions use the recruit's casting brief and voice names, labels and descriptions; multiple recruits can share a voice. In ElevenLabs, click a linked **Suggested voice** or choose by name and ID. **Preview example (free)** plays the existing ElevenLabs sample, not your script. It is disabled when no sample is available and never falls back to synthesis. **Save profile** remembers your choice, model, notes and script locally. Notes are not spoken.
4. Enter one spoken take per row. Click a script line or choose it from the dropdown, then **Review one line…**. For more, choose a **Batch** entry for one moment, all moments for this recruit, or all assigned recruits. Review saves the profile and shows new requests, character count and cached takes. Only **Generate** sends selected lines for paid synthesis. Text character counts are not credit quotes.
5. **Stop** finishes the current paid line before stopping. Completed MP3s are added to the local playlists immediately. Close the editor, select a clip and click **Play**. Review again to resume: unchanged text with the same voice ID, model, recruit and moment reuses an existing file. Removed takes may appear as **Reuse**; uncheck those you don't want restored. Changes add new takes without deleting older ones. If a request times out, check ElevenLabs history before retrying as it may have been billed.

The manager stores the key encrypted for your Windows user (DPAPI) in `%LOCALAPPDATA%\GruntWork\AudioManager\elevenlabs.key`. Profiles are separate local JSON files under `Profiles\`; **Open takes folder** opens `Generated-v2\Voices\<ROSTER NAME>\` under the same manager directory. Remove rejected takes from the playlist before publishing. The game never needs an ElevenLabs key or connection.

### Hiring Hall

**New crew?** Choose Relaxed in the captain setup and pause during play for the workshop recipes.

**Join with Phone:** The QR code appears automatically on **Assemble Your Crew**. In Controller Check, press **RB** or **F2** to toggle it. Scan the same QR on each phone using the PC's trusted private network (not isolated guest Wi-Fi). Use a regular browser tab. Scanning connects a controller; tap **A · Join** to take a seat. The code rotates in under two minutes. The local HTTP/WebSocket listener starts when the QR screen opens and stops on exit. Traffic is not encrypted.

**If scanning times out:** Open the address shown under the QR in the phone browser to check reachability. If the page fails to load, check that both devices share a trusted LAN and allow local network access in the browser. On Windows, set only your trusted home network to Private in Network & Internet settings. In Windows Defender Firewall, allow the exact executable you launch (for Steam, `artifacts/win-x64/GruntWork.exe`) on Private networks. Debug and published builds have separate rules. A matching inbound TCP block overrides an allow rule. Leave public networks blocked. Scan the QR again to pair.

Drag anywhere on the stick pad to steer; tap **A · Throw** with another finger while aiming. Watch the TV for menus. When the browser reports a screen lock or hidden tab, controls go neutral and the game holds your seat for five minutes. Unlock and return to the same tab to reconnect automatically. The game keeps running, so pause first for a break.

If the connection fails without a sleep notification, controls go neutral after 250 ms and the normal disconnect rules apply after three seconds. In Recovery, select a missing orc and press A to reclaim it. After the reconnect token expires, scan again in the hall or check.

Everyone browses the same three-row roster of 30 orcs independently. Your player badge follows your selection. Locked portraits show the required wave on your card. Confirm to ready up, or open Customize to change skin and coat colours. Up/down selects a row, left/right changes it. Choose a profile first to save colours, or stay a guest. Confirm saves; Back cancels. Each recruit keeps their signature gear.

| Layout | Customize | Captain setup | More info |
| --- | --- | --- | --- |
| Gamepad / phone | Y / north | X / west | LB / Info |
| WASD | C | R | V |
| Arrows | Delete | End | Insert |
| IJKL | M | N | H |

Toggle **More info** to inspect an unlocked recruit or the highlighted upgrade. You can browse with details open until you reach a locked recruit or ready up. Locked cards show only the name and wave to beat. Only your own panel changes; the card timer keeps running. Use the same button from pause for **My Build**. Browse skills, trade progress and crew upgrades. Back closes the sheet. Y / Customize also opens details on cards and pause, but still edits colours on character selection.

Four recruits start unlocked. Pip adds one free item to the supply at its source every 15 seconds. Zip moves 18% faster and has a one-in-three chance of stumbling every six seconds of movement. Brick carries an extra item at a slower pace. Grunt has standard handling. Clearing waves unlocks another 26 recruits through wave 20. Your saved best wave counts automatically. The gold chests show earned rewards without an extra confirmation.

### Trades and Masteries

Learn all four skills in a trade to see its Mastery on the next hand. A recruit's free trade skill counts without spending a level. Special talents like Coal's five-second smelt are weaker starting abilities, not free Masteries. Passing on a Mastery keeps it eligible. Each grunt can master two trades and still learn other skills. Hands favour a trade already in progress, another path and a wildcard where possible.

| Trade | Skills | Mastery | Endless evolution |
| --- | --- | --- | --- |
| Runner | Quick Boots, Long Reach, Hot Feet, Light Load | Long Toss: double throw range and sprint on passes | Cannon Arm |
| Blacksmith | Deep Vein, Pickaxe, Bellows, Iron Grip | Hot Pocket: carried ore becomes iron in 3 seconds | Living Furnace |
| Lumberjack | Lumberjack, Sharp Axe, Timber Arms, Resourceful | Lucky Find: doubled harvests can overflow into reserve | Mother Lode |
| Quartermaster | Strong Back, Busy Hands, Well Stocked, Double Stitch | Bottomless Bag: two slots and instant pallet pickup | Warehouse |
| Defender | Patch Expert, Broadheads, Firestarter, Reinforced | Spiked Kit: six retaliation charges per gate repair | Iron Fortress |
| Foreman | Helping Hand, Relay, Motivator, Second Wind | War Chief: rally also boosts crew movement and gathering | Warlord |

Broadheads adds one piercing volley shot per bundle, rising to two and three at two and four Defender skills. Workshop bonuses travel with supplied ingredients; the highest speed bonus applies once per batch. Solo players receive their own nearby-ally boosts and trigger Relay by throwing to a bin.

**Endless Overtime:** From level 21, improve veteran stats or finish a trade you started. The XP price rises by one per peak player every five additional levels, beginning at level 25. At levels 25, 30, 35 and every fifth level thereafter, look for evolutions of your own Masteries and legendary choices: Chain Fire supplies both towers, Echo Forge doubles iron, Phoenix rescues a falling gate and Night Shift banks a wave of double production. After permanent upgrades run out, supplies and temporary bonuses keep appearing.

**Fortress votes** are separate from levels. After wave 25 and every fifth wave thereafter, vote on shared defenses, storage, repairs or supplies until all fortress ranks are earned. The most votes wins, with the captain's choice breaking ties among leaders. The winning upgrade starts next wave. Nothing carries to a new run.

### Courtyards and teamwork

The captain can change Mudwall to Frostfang or Bogkeep above the difficulty row. Frostfang mirrors production and adds slippery ice. In Bogkeep the rack and repair bench move and mud slows runners. The directions below describe Mudwall.

While carrying goods, tap confirm to throw to a nearby teammate with space for the same cargo. If nobody qualifies, the throw goes to an accepting destination. Hold a direction to limit targets to that direction. Excess stays in your hands. Long Toss doubles throw range.

Workshop signs show **stock / needed per batch** beside each ingredient. Green means there's enough of that ingredient; red means it's missing. The product banner marks the pickup side, and the green bar shows batch progress. The oil lift, catapult and cart show **loaded / capacity** instead.

The upper road connects both towers and the gate.

**Rally drum:** Once per wave, stop at the bandstand for two seconds (one with Motivator). The whole crew moves 20% faster, workshops run 50% faster and enemy drummers lose their flank speed bonus for ten seconds. Leave as soon as the horn sounds. Time it for a rush, or get the workshops stocked first so the extra speed pays off.

**Encore:** While the rally is live, deliver arrows to a tower to add three seconds. Each tower counts once, for up to 16 seconds total. Walk-ins and throws count; Chain Fire's free copy doesn't. The rally timer shows which tower still offers an encore. War Chief and Warlord bonuses last through both extensions.

**Bucket marker: bring water.** Enemy arrows start a fire that slows a tower's ordinary shots. A second hit shuts it down. Stop beside the well to fill a bucket alongside your cargo, then stop beside the burning tower to put out the fire.

**Hammer marker: bring a repair kit.** From wave two, dodge the catapult's red circle. A hit cracks a workshop and halves production speed without losing stock or progress. Stop beside it with a kit to restore full speed, or stop at a damaged gate to restore 30 HP plus any Patch Expert bonus. Each stop uses one kit. Move and stop again for another patch. You can't throw kits into the gate or bank them as armor. Fires and damage persist between waves.

Watch for mid-wave supplies, speed boosts and overtime from wave two. From wave three, a break between formations gives you time to restock if you clear the first push. Check the preparation banner and the next-wave preview before committing supplies.

Confirm the mode, release the buttons, then each player presses Join on their own device. The first player is captain and confirms **Choose Characters** when everyone has joined. Open captain setup to change the courtyard or difficulty with left/right, or confirm Pass Crown. Back reopens a ready card. Once everyone is ready, the captain confirms Begin. To switch modes without losing seats, the captain can press Setup in the tavern or select **Back to Menu** in character select's Setup panel. Everyone keeps their orc and readies up again.

### Read the attack

All three weapons aim themselves. Deliver by walking or throwing as usual. The choice is where to send the next load:

| Threat | Crew response |
| --- | --- |
| Knights, hounds and sappers | Keep arrows in both towers. A sapper at the gate jams the forge or arrow rack for two seconds. |
| War drummer and a crowd | Rally to cancel the drummer's speed bonus, or bank oil at the lift to burn the whole rank in range. |
| Shieldbearers and heavy infantry | Blue pips are armour. Intact shields screen troops behind them. Armour halves normal arrow and oil damage; arrows chip it away, Broadheads bypass it and ore breaks it in one hit. |
| Giants and siege engines | Load ore first. Giants stagger workers near the gate. Siege engineers stop to build engines that repeatedly bombard workshops. Arrows can kill the builder before it finishes. |
| Fire archers | Supply the threatened lane before the shot, or get water ready. Once launched, an attack still lands even if the attacker dies. |

**Catapult:** From wave 4 in Full Siege and Endless, or immediately in Campaign and Practice, bring raw ore straight up from the mine to the catapult on the same side. It banks four shots, spending one ore per launch, and reloads in three seconds. It ignores light targets and prioritizes boss windups, engines and armour. Living Furnace users can mine at the top of the pile for raw ore or at the front for instant iron.

The first five waves teach fire and repairs with timed attacks. After that, enemy fire comes from the units on the field. Stop them before their windup bars fill to avoid the repair trip.

**Boss warnings:** A horn signals the boss entrance. Watch the phase and countdown beneath the timer. A catapult hit during the three-second warning interrupts the attack. The Ram breaches the gate, the Troll shakes the gate and jams the forge, and the Captain charges with surviving shieldbearers. The King calls a fire volley, then jams the arrow rack with a final heavy strike. Bosses stay after the horn and eventually enrage.

Threat jokes appear as captions; the existing spoken supply calls can also direct ore to the catapult. Set Shake to Off, Low or High. Reduced Motion overrides shake and keeps target and countdown indicators visible.

### First shift

1. Stop at the pallet beside the arrow rack. Walk near either tower to toss the bundle up to its archer automatically, or aim and press confirm to throw from farther away. The four pips bank a burst until enemies arrive. The number shows ordinary shots.
2. Bring logs from the chopping block to the rack. Bring ore from the minecart to the forge, then carry the blue iron bars to the rack. Stocked machines run automatically, so you can leave to collect the next load.
3. Walk past a receiving bin to deliver. Stop briefly at a stocked pallet to take goods. A full delivery gives you a short sprint. If a destination fills, keep the excess. Settle on another stocked source to return your old stack. Reclaim returned items from their original source.
4. From wave 2, logs and bars can also become repair kits at the right bench. From wave 3, tar and logs make oil at the left kettle. Carry it to the gatehouse and it will pour when a worthwhile target arrives. Pause for the recipe pictures.
5. Last until the horn. Bosses have to fall even after the horn. At the horn, spare stock flies into the crew's XP bar. Each full bar earns everyone a perk before the next wave. You can earn several picks or none. Unspent XP carries over. Each player picks independently, with the highlighted card chosen after 20 seconds. New players can join during choices and catch up. XP and perks reset on replay.

**What counts as overstock?** Keep one of each ingredient per input bin and one item per pickup point, including returns. Extras earn 1 XP per log, ore, tar, iron bar or arrow bundle, and 2 XP per kit or oil. A log and an iron bar make two arrow bundles, so each bundle counts for half the batch. Carried goods, tower ammo, loaded oil, catapult stones and packed caravan supplies stay put. Each level initially costs 3 XP per player, based on the largest crew so far. Full Siege and Campaign stop at level 20 (19 picks) and then keep all remaining stock. Endless continues collecting the surplus.

Each wave opens with a spoken warning and a timer caption. Caravan departures use the horn instead. Orcs request at most two different supplies per wave, at least 20 seconds apart. Each supply and the wave warning have independent shuffled playlists that play every line before repeating, with no consecutive repeats when multiple lines are available. Recorded calls share the effects volume and briefly lower the music.

Valf's 29 calls are in [Calls](src/GruntWork.Game/Calls). Name each mono PCM WAV like `Calls/Ore/01 - Ore for the forge!.wav`. The two-digit prefix and separator mark the remaining filename as the caption (1–32 printable ASCII characters). Captions follow the selected take even on mute. Uncaptioned or missing recordings use the standard cue text. Without a playable take, supplies are caption-only and WaveStart sounds the horn.

### Changing the voices

For the optional single-file MP3 importer, supply a commercially cleared MP3 in [Recordings](tools/Recordings) using the filename mapped in [Calls.psd1](tools/Calls.psd1). Run `dotnet build -c Release` once to make the game's NLayer decoder available. The importer trims quiet edges, mixes to mono and matches peak levels without applying the synthetic growl.

For speech synthesis instead, clear that line's `Recording` and set `Voice` or use `DefaultVoice`. Rate, pitch, growl and SAPI text only affect synthesized lines. Update shortage captions separately in [Effects.cs](src/GruntWork.Game/Effects.cs).

From the repository root in Windows PowerShell:

```powershell
.\tools\Calls.ps1 -List                   # Installed voices and planned assignments
.\tools\Calls.ps1 -Preview -Call Ore      # Play a temporary clip; omit -Call Ore for all
.\tools\Calls.ps1 -Call Ore               # Replace only Ore.wav
.\tools\Calls.ps1                         # Replace all eight WAVs
```

Rebuild after replacing clips. A legacy single WAV such as `Calls/Ore.wav` overrides its entire playlist. The importer overwrites that single WAV, not the numbered takes. Remove the override from the source and output folders to restore the playlist.

Look for smoke and a small fire on a damaged tower. Multiple flames mark a disabled tower or workshop. The bucket and small bar at its base show where to stand and how much integrity has been restored.

Any player can pause. The captain navigates shared decisions. **To leave a multiplayer run**, press Start, release it, then press X on your own pad or phone (R, End or N on keyboards 1–3). Confirm with your own A or equivalent, or cancel with Back. Your cargo goes to reserve, your personal upgrades are lost, and the game stays paused. If the captain leaves, another player takes the crown. The last player can use Lobby instead.

When a controller disconnects, select a reserved orc with an unassigned device and confirm, or have a remaining player press Start to continue with fewer. Abandoned cargo goes to the reserve.

## Build and verify

Use Windows x64, the .NET 10 SDK and Git Bash in this folder. Restore needs NuGet access on a new machine. MonoGame.Framework.DesktopGL is pinned to 3.8.6.1. Close each game window before the next launch or publish.

```bash
dotnet restore
dotnet build -c Release
dotnet test -c Release
dotnet run --project src/GruntWork.Game -- --input-test
dotnet run --project src/GruntWork.Game
./publish.cmd
```

Use `--capture --trades` for solo, two-, three- and six-player character selection and level-up screens. It covers all 30 recruit summaries, locked and ready cards, details, the multiplayer countdown, and solo and six-player upgrades through the wave 25 vote. It writes `grunt-Trade-*.png` in Windows Temp without loading a save or connecting to Steam.

For a repeatable rendering check, pass `--capture` to the executable. It plays a five-seat script, accelerates most of the run, renders a normal-speed sample in wave 4 and exits. Look in Windows Temp for `grunt-*.png` and `grunt-fps.log`. Add `--campaign` for a full run including the fallen tree (`grunt-Canyon.png`), camp, cliff ambush, bridge repair, crossing, rockslide and arrival at the next fortress. Look for `grunt-Overstock.png` and `grunt-LevelUp.png` during settlement. It also captures each secured courtyard at 2560x1440. Use `--capture --preview-cheats` for the medal board and a sample of stacked cosmetic effects. Adding `--input-test` captures only the real diagnostic screen. Capture runs use temporary preferences. TV-sized images are offscreen render targets. FPS is measured at the actual backbuffer resolution.

### Project map

- `src/GruntWork.Core` contains no MonoGame dependency. Controls and Session own device snapshots, bindings and screen transitions. Siege is split between Workshop and Combat. Catalog defines waves and upgrade data. Overstock converts spare inventory to shared XP. Choices handles independent perk picks, catch-up and timeouts. Preferences contains versioned data and SaveFile handles atomic replacement and backup recovery.
- `src/GruntWork.Game` owns the host (54 Hz in the yard and 60 Hz in menus), hardware polling, save location and aspect-preserving 1280 by 720 layout. Ink renders to a 2560 by 1440 surface and filters the drawings at smaller sizes. Picture and its partial files draw the menus, terrain, characters, machines and effects. Costumes builds the skin and coat palettes at load time. Foley creates PCM sounds locally.
- `src/GruntWork.Game/Art` ships beside the executable. Keep this folder intact. See [illustration sources](tools/Illustrations.md) for the scene and sprite sheets. Lettering uses bundled glyph atlases from [Alegreya SC Black](https://github.com/google/fonts/tree/main/ofl/alegreyasc) and [Alegreya Sans ExtraBold](https://github.com/google/fonts/tree/main/ofl/alegreyasans). To regenerate them, place the two TTFs listed in `tools/Lettering.ps1` in `artifacts` and run the script in Windows PowerShell. Normal builds use the checked-in atlases.
- `tests/GruntWork.Tests` exercises the real core without graphics. The graphical capture and tests share the Playback input script. SoloTests runs another route with a single keyboard seat. See PROGRESS.md for evidence and limitations.
- `notices` contains redistribution notices. The publish task adds the .NET notices.

To add a recipe, update the typed Siege.Recipes table in Workshop.cs. Pick an unlock wave and center with room for two side docks and a front work tool. The machine loop handles one or two ingredients. For a new item, extend Item, its stock storage, the delivery sink and Goods artwork together. Add a reachability and conservation test. To add a perk, append a Perk and define its card in [Trades.cs](src/GruntWork.Core/Trades.cs). Set its trade, tier, effect, cap and earliest wave. Apply the effect at the relevant action and update the card emblem, preview and tests.

### Troubleshooting

- Open **Controller Check** from the title or use `--input-test`. Device numbers can have gaps. A stick marker, button state and seat symbol identify each input. Start clears seats and exits the check. Release controls between screens. Adjust dead zone in Settings if the stick drifts.
- Alt+Enter toggles windowed mode. Focus loss pauses a siege. Settings include volume, mute, reduced motion and shake. All critical cues are visible. If no audio hardware is available the game can run silently.
- Preferences and profiles live at `%LOCALAPPDATA%\GruntWork\save.json`. A damaged file falls back to `save.json.bak` and then defaults. A save warning means to check write access and free space there. Keep the game folder intact if relocating. If startup fails, check that the graphics driver supports desktop OpenGL and that SDL2.dll, openal.dll and the runtime files are present.

### Owner checklist for the TV

- [ ] Start the published EXE directly. Check the real pads in Controller Check, including five independent orcs moving together.
- [ ] Add that same executable to Steam as a non-Steam shortcut, keeping its whole folder. Launch through Steam Link. Compare names, indices and active buttons with the direct run.
- [ ] If only four pads reach the host, try a fifth seat on a keyboard reaching the host. Record whether a device disappears locally or only while streaming. The game can only bind devices exposed by the host.
- [ ] Check picture margins, sound, focus loss, pause, unplug and reclaim while carrying goods, simultaneous choices, a full wave, replay and exit back to Steam.

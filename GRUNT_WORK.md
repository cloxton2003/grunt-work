# Grunt Work

Build this original couch co-op game in the current repository. You are responsible for the design details, implementation, testing, art, sound and playable Windows build. Start by inspecting the repo, applicable instructions, Git status and installed .NET tooling. Preserve unrelated work. Briefly state your plan, then write the game. Continue through the milestones in this document without waiting for approval between them. A plan, mockup or engine scaffold alone is incomplete.

If this is a continuation, run the existing build and tests, inspect what works and resume at the first incomplete milestone. Keep this brief intact. Build and package locally. Do not push, upload a release, change system settings or configure the user's Steam account.

## The promise

The knights have catapults. The monsters have a battering ram. You have a stack of logs and about eight seconds.

You are the underpaid orcs who keep a fortress alive while the archers upstairs get all the glory. Play takes place in a busy courtyard on one shared TV. Everyone can gather, move goods, work machines, repair the gate and trigger defensive attacks. Nobody directly aims, fights, manages a spreadsheet or waits for a turn.

Design for a family of five, from a four-year-old who cannot read to adults who enjoy optimizing builds. A player who loves hauling arrows all night should be a hero. A player who notices that the last two iron bars could save the gate should feel clever. Give both of them choices that matter. Keep the tone mischievous, tough and a little absurd. Aim for the energy of a loud fantasy workshop on the brink of disaster. Use original characters, environments, sound and interface.

**The signature moment** is an empty tower, a crowd at the gate, a grunt tearing across the yard with a giant bundle of arrows, then the thump of a delivery and a volley that sweeps the wall clear. Land that moment before adding more systems.

## Technical decisions

- Use C# with .NET 10, MonoGame.Framework.DesktopGL and a self-contained Windows x64 release folder. Pin the stable MonoGame 3.8.6.1 package if available. If the feed or cache requires a different compatible stable release, pin it and record the version. Use the .NET CLI. If the SDK is missing, check for an existing local install, then use an official repo-local SDK install if possible. No separate editor or global game template should be needed.
- Run offline after build. No server, accounts, analytics, Steamworks dependency, external launcher, browser or online asset requests. Support a normal Windows launch and a non-Steam shortcut to the same executable.
- Create a small solution at the repo root with src/GruntWork.Core for game rules, src/GruntWork.Game for the MonoGame host and tests/GruntWork.Tests for automated tests. Name the executable GruntWork.exe. Keep the core independent of graphics, audio, wall time and connected hardware. Use a fixed 60 Hz simulation with per-seat input snapshots and seeded randomness. Keep cosmetic randomness separate.
- Keep balance values, recipes, encounter definitions and upgrades in small typed tables or validated data files. Use simple modules with clear ownership. Avoid a custom engine, complex service framework, general-purpose crafting editor or a single giant Game class.
- Draw at a logical 16:9 resolution with aspect-preserving scaling, safe margins, large icons and readable text at 720p, 1080p and 4K. Default to borderless fullscreen on Windows with a windowed setting and Alt+Enter. Handle focus changes, pause on focus loss during play and avoid catching up elapsed time after a pause.
- All art, fonts and sound required to play must ship with the build. Use authored original sprites or layered procedural artwork rendered to cached textures. Include a readable bundled font with a valid redistribution license or author a bitmap font. Avoid reliance on a particular installed font. Load from the app's base directory even when launched from another working directory. Include third-party notices where relevant.

## Milestone 1 — Get five people moving

Build a controller-first join screen and a small playable courtyard first. Provide a Controller Check screen from the title menu and a direct `--input-test` launch option. Use the real production input path. Make this build publishable immediately, then continue with the game.

- Support 1–6 simultaneous local players. The main use case is five people on a couch. A gamepad can join without a keyboard player. A or the south button joins, B or east backs out, left stick or D-pad navigates, Start begins or pauses. The first joined player is the captain for shared menu decisions. Allow reassignment.
- Scan all valid indices below GamePad.MaximumGamePadCount with the integer GetState overload. Track connected devices across missing indices. Separate device identity, player seat and saved outfit. Never assume devices are contiguous or permanently identified by index. No hard-coded four-pad loop. One button press claims one seat. Use rising edges, menu repeat delay and a neutral/release guard between screens. Avoid double dead zones and invert vertical input where screen coordinates require it.
- Provide two optional independent keyboard seats. Use WASD / F / G / T and arrows / Enter / Right Shift / Backspace for move, confirm or join, back and start or pause. Support four pads and one or two keyboard seats. Do not autojoin keyboard users. Allow either keyboard layout to play solo. All menus, settings, restart and exit must also work entirely by controller.
- Controller Check shows the platform gamepad limit, connected indices, available device names, live stick markers, button activity and the mapping to six labelled player seats. Let each joined player move a distinct little orc simultaneously. Show keyboard bindings and allow clearing bindings. Keep inactive devices from driving menus.
- On disconnect, pause and reserve that orc's build and cargo. Offer explicit reclaim from an unassigned device or continue with fewer players. Never let a disconnected player block a vote. Return abandoned cargo to team storage, transfer captaincy if necessary and adjust pressure at the next wave. Rebinding cannot steal another active seat. Allow joining at the next intermission when a free seat exists, with catch-up choices for missed upgrades.
- Verify input routing with simulated devices even if no controllers are available. Treat actual five-controller support through Steam Link as a hardware check. No game code can recover a device the host never receives. Keep the diagnostic available in release builds.

## Milestone 2 — Make one siege feel great

Build a complete first wave with real movement, collection, processing, delivery, tower combat, damage, a win, a loss and a restart. Get this playable before expanding the recipe list.

### One courtyard

Face the battlefield toward the top of the screen. Reserve about the upper third for enemy approach lanes, a single fortified gate flanked by two archer towers, and the defenders on the wall. The rest is the orcs' yard. Put the forest to the lower left, mine to the lower right, smelter on the ore route and fletcher within a short run of both towers. Leave a wide central crossroad for runners. Give future stations their own distinctive places. No scrolling or split screen.

Orcs pass through one another. Keep solid footprints smaller than the artwork, round off snag points, draw characters correctly in front of scenery and fade anything hiding a player. Aim for roughly three seconds to cross the yard horizontally at base speed. Adjacent jobs should take only a second or two to reach.

### One stick during a siege

- Movement is the only required in-world control. No tap, hold, aim, interact, inventory or recipe button. Apply a tunable radial stick dead zone and clamp diagonals. Preserve analog movement. Releasing the stick stops promptly.
- Walk onto a marked gathering spot to start chopping or mining. Show an immediate tool swing, progress and a visible stack in the orc's arms. Nodes replenish. An orc starts with capacity for two units of one kind. Keep additional capacity visible.
- Walk across a matching input pad to unload what fits. Stand briefly on a distinct output pad to take goods. Stand on the painted work mat to speed up processing. A loaded workshop runs by itself at a modest speed. One operator brings it to about 3× its unattended rate. Allow helpers with diminishing returns. Operating a machine never locks movement.
- Separate input, output and work zones visually and spatially. A quick pass through a source must not replace cargo. Prefer a valid deposit over a pickup, allow one transfer decision per tick, and require leaving or deliberately settling on a different pad before reversing a transfer. Use a short dwell indicator and hysteresis to prevent accidental pickups and ping-pong.
- Make a wrong pickup easy to undo. Deliberately dwelling at a different stocked pickup point returns the old stack to an accessible shared reserve and loads the new item. Make returned stock available again at its matching source or output, drawing from the reserve first even if normal production buffers are full. Keep it separate from production capacity to avoid a jam. Transfers must preserve quantities.
- Give every item a silhouette repeated on its source, cargo, destination and shortage indicator. When carrying something, show compatible destinations with the carrier's small personal symbol. Prioritize urgent orders. Avoid six overlapping path lines. When empty, highlight a useful next action. Show what a blocked station lacks directly above it.

### First production chain

Use these initial batch sizes, tuning after testing.

| Place | Input | Output or effect |
| --- | --- | --- |
| Grove | Stand and chop | 1 log per swing |
| Mine | Stand and mine | 1 ore per swing |
| Smelter | 1 ore | 1 iron bar |
| Fletcher | 1 log + 1 iron bar | 2 arrow bundles |
| Either tower | 1 arrow bundle | A burst volley and a reserve of normal shots |

Every intermediate good travels physically. Workers can pre-stock a station and leave. Use visibly bounded buffers with room for several batches, separate from carried stacks. Pause production safely if output is full. Resolve simultaneous transfers deterministically and fairly. Reward bringing a full stack without creating infinite resources.

On the first launch, have a bundle waiting by the fletcher, visible archers calling for arrows, a few ingredients already staged and a small group approaching after a safe preparation period. The first delivery should take seconds. Then let the stock run low so players learn the full chain. Show a short animated, wordless example in the yard. Skip long instructions. Include a replayable no-loss practice mode using the same mechanics.

A delivery should launch a visible arc of projectiles within a fraction of a second if a target exists. If the lane is empty, bank the burst for first contact. Towers fire ordinary shots automatically while supplied. Excess deliveries charge a stronger volley up to a visible cap. If all storage and charge are full, keep surplus in the orc's hands and highlight another useful destination. Avoid wasting a delivery on dead or absent enemies.

## Milestone 3 — Finish a five-wave Quick Siege

Ship Quick Siege as a permanent short mode. The entire family should be able to play a complete run in about six minutes. Keep a small number of connected systems, each with a clear purpose.

### Choices under pressure

- Wave 1 teaches the arrows route against human foot soldiers. Introduce simultaneous left and right pressure. Each tower favours its own side but can cover the centre.
- Wave 2 opens a repair bench. A log and an iron bar produce a repair kit. Stop with a kit to restore 30 HP to a damaged gate or restore a catapult-damaged workshop to full speed. Water is for fires started by enemy archers. A stronger archer volley and a last-second repair compete for the same ingredients.
- Wave 3 opens a tar spring and oil kettle. One tar and one log produce a hot oil cauldron. Carry it to the gatehouse. Pour immediately on a crowd or heavy enemy in range. Otherwise arm the trap to fire automatically when a worthwhile group arrives or a lone attacker reaches the gate. Show the danger area, the armed state and the splash. This is the short route for someone who loves big explosions.
- Wave 4 mixes fast monster packs, human shield bearers resistant to arrows and slow ogres with clearly telegraphed heavy hits. Introduce no absolute immunities or mandatory class. The best job should change as the battle unfolds.
- Wave 5 brings the Iron Ram, a huge siege machine with an escort and a readable wind-up. Supplies and repairs can turn the fight at the last second. Give it a satisfying break-apart animation.

Use a shared gate health bar. Attackers advance down simple visible lanes and damage the gate when in range. The orcs remain active throughout. No personal deaths, friendly fire, trapping teammates or spending another player's upgrades.

Give a 10-second preparation window before the opening wave and a shorter one thereafter, then 45–60 seconds of combat. When the horn sounds, regular attackers retreat. A boss must be defeated to finish its wave. If time runs out with a boss alive, stop spawning escorts and escalate the boss's attacks after a short grace period so the fight resolves. A broken gate ends the run. Keep remaining health, stock, cargo and production progress between waves. Freeze the world during choices. Celebrate victory and show a funny defeat, then offer immediate replay with the same seats or a return to the lobby.

Scale wave pressure sublinearly from one to six players. Give solo and duo runs larger starting buffers and faster passive processing. For five or six players, keep supplies flowing through parallel pickups and larger buffers. Extra players should help even if one only likes bringing logs. Avoid tuning for six perfect workers. Include Relaxed and Standard difficulty for the whole group. Relaxed changes pacing and recovery, with the same mechanics and rewards.

### Fast, independent upgrades

After each non-final wave, every player simultaneously chooses one of three distinct personal upgrades. Use large illustrated cards, short names and obvious before/after indicators. Show each seat's choices and lock-in state in its own panel. Keep navigation independent. Choose a sensible highlighted default so a single confirm works. Advance promptly when everyone is ready. After about 20 seconds, choose the highlighted card for anyone still undecided. Pause must freeze that timer too.

Make upgrades stack in ways that change routes. Start with at least twelve working effects drawn from these ideas.

| Upgrade | Effect |
| --- | --- |
| Strong Back | Carry one more unit |
| Quick Boots | Faster movement |
| Lumberjack | Gain extra logs per swing |
| Deep Vein | Gain extra ore per swing |
| Bellows | Greatly accelerate an attended smelter |
| Busy Hands | Speed up any workstation you operate |
| Long Reach | Extend delivery reach without accidental pickup |
| Double Stitch | Extra arrow bundles from an attended fletcher |
| Hot Feet | Gain a short sprint after a delivery |
| Patch Expert | Each kit used on a damaged gate restores more health |
| Firestarter | Wider, longer oil splash |
| Broadheads | Deliveries add piercing arrows to the next volley |
| Helping Hand | Boost nearby teammates' work rate |
| Second Wind | Faster work when the gate is badly damaged |

Only offer relevant, uncapped choices. Keep a useful general option in every trio. Put caps and stacking rules in data. Bind production bonuses to actual work contributed and delivery bonuses to the delivered batch. Show that an upgrade changed something on the very next relevant action.

Offer a quick shared choice of three fortress improvements after waves 2, 5, 8, 11, 14 and 17 whenever another wave remains. Everyone votes with their own device. Show vote markers and resolve ties with the captain's vote if it is tied for first, otherwise use a seeded tiebreak. Include stronger gates, deeper magazines, quicker workshops and a short visible ore chute that carries an occasional load to the smelter. Automation should free someone for a new job while leaving manual hauling useful.

## Milestone 4 — Finish the full family game

- Add a 20-wave Full Siege using the same working rules and data. Aim for a 20–25 minute run. Add boss encounters at waves 5, 10, 15 and 20. Use distinct patterns such as a ram charge, a troll's repeated ground slam, a siege captain rallying shield troops and a final multi-phase assault. Change enemy mixes, lane timing, supply bottlenecks and telegraphs. Give a clear icon preview of the next threat. Avoid twenty identical waves with increasing health.
- Let each player select and dress a persistent orc in the lobby with the controller. Provide at least six local portrait-based profiles plus guest play. Start with a real choice of skin tones, hair or helmets, work outfits and accessories. Include a ridiculous option and an intimidating one. Outfits appear during work and remain distinct from seat markers. Award cosmetic unlocks for finishing waves even in defeat. Keep combat perks temporary. Never require a typed name, login or text entry.
- Show positive, accurate contribution highlights such as logs chopped, batches worked, volleys triggered or gate health restored. Give every player a moment. Avoid a leaderboard that penalizes support work.
- Store versioned preferences, outfits and unlocks in the user's local application data under GruntWork. Save safely with a backup. Recover gracefully from missing or damaged data. Never write to the installation folder. Prevent duplicate rewards on retry or replay.
- Keep scope focused. Leave freeform construction, a campaign map, complex automation networks, further production chains and online multiplayer for later. Do not add dice mechanics, direct player combat, pet systems or unrelated minigames.

## Presentation is part of the build

Make the first playable build look like an illustrated fantasy arcade game. Use chunky silhouettes, inked outlines, strong highlights, battered timber, hammered metal, warm forge light and a cooler, darker field beyond the wall. Give the orcs expressive brows, tusks, broad shoulders, exaggerated work animations and oversized carried goods. Give every building a readable silhouette and moving parts. Reserve bright colours for people, opportunities and danger. Keep the screen readable at couch distance.

Use a distinctive high-contrast colour AND a shape per player, a ground ring and a matching marker visible above tall cargo. Give the tower an archer, a bow draw, a volley and recoil. Add foot dust, wood chips, forge sparks, little impact pauses in animations, smoke and debris. Never pause everyone's controls for an effect. Keep screen shake restrained and optional. Avoid flashing, tiny status text, emoji as shipped art, placeholder rectangles and panels covering the yard.

Create original local sounds for chopping, mining, picking up, smelting, crafting, unloading, arrow volleys, oil, gate hits, upgrade confirmation, bosses and the horn. Layer simple percussion or workshop ambience if it improves the rhythm. Rate-limit repeated sounds when six workers are active. Include volume controls, mute and reduced motion. The game must remain understandable with sound off and playable if no sound device exists.

## Evidence and delivery

Keep the project runnable after each milestone. Exercise the actual game, repair defects and retest. Do not wait for physical controllers to continue. If a tool, display, package feed or target host is unavailable, do all independent work possible and identify exactly what remains unverified. Never describe a simulated input test as a hardware test.

1. Add fast headless tests of the real core. Cover the whole ore-to-volley chain, ingredient consumption, full buffers, partial unloads, wrong pickup recovery, concurrent claims on the last bundle, transfer loops, idle versus attended work, damage, repairs, delayed oil triggers, upgrade stacks and caps, voting, boss resolution, pause, replay resets and save recovery. Validate that no stock becomes negative and no item appears or disappears without an accounted source, recipe, perk or sink.
2. Simulate 1, 4, 5 and 6 seats. Include sparse pad indices, five independent pads, four pads plus keyboard, six simultaneous upgrade choices, disconnect while carrying cargo, reassignment and no duplicate joins. Test a no-input defeat. Drive at least one Quick Siege win with a scripted player or team using movement and menu commands through the production rules, without granting resources, damage or invulnerability. Check reachability of every pad. Simulate the full wave sequence and verify all boss transitions. Record what was actually tested.
3. Launch the graphical build where possible. Inspect real frames of the lobby, crowded five-player yard, upgrades, boss and results at TV resolutions. Correct clipped labels, hidden characters and hard-to-read indicators. Check the target of 60 fps during a crowded siege. Do not claim measurements without running them.
4. Keep a root README with short, tested Git Bash commands, controls, architecture map, how to add a recipe or upgrade, troubleshooting and the Windows publish steps. Include a .gitignore for build outputs, generated captures, saves and local files. Verify these commands, adapting paths only if necessary.

```bash
dotnet restore
dotnet build -c Release
dotnet test -c Release
dotnet run --project src/GruntWork.Game -- --input-test
dotnet run --project src/GruntWork.Game
dotnet publish src/GruntWork.Game -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o artifacts/win-x64
```

5. Produce the release folder with GruntWork.exe, native libraries and assets together. Confirm the executable can find its content from a different working directory on Windows when available. Include a short manual checklist in the README for the owner to run on the actual TV and controllers.

   - Test the executable directly first. Add it to Steam as a non-Steam game, keep the entire publish folder together, then launch it through Steam Link.
   - Compare Controller Check locally and streamed. Verify separate seat movement, simultaneous menu selection, sound, focus, reconnect, a full wave, replay and exit back to Steam.
   - If the host sees only four pads, check that a fifth player can join from a keyboard reaching the host. Record where devices disappear. Do not promise a specific Steam Link or controller configuration.

6. Finish with a concise handoff listing what is playable, the exact launch command and release path, tests run and their results, remaining hardware checks and any missing work. If execution stops early, keep the last working game intact and record the next concrete task in the repo. Prioritize the playable five-wave game over extra content if constrained.

Start now. Make it possible for five players to run around the courtyard together, then make the first last-second delivery worth cheering for.

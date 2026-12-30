# Grunt Work audio checklist

**Release candidate: 6 music tracks, 25 recorded effects, 5 synthesized siege effects, 29 Valf calls and 240 recruit lines.**
All four music scenes are populated. Separate ambience beds are optional and currently empty.

Use [Audio Manager](audio.cmd) to assign, audition and export clips. Check a box after a fresh, commercially cleared recording has been reviewed in context. Keep the creation date, source or generation ID, applicable plan, voice permissions and license evidence with the production records. Do not reuse pre-switch takes, provider preview samples or old masters.

## In-game review

### Siege effects

These use the game's built-in synthesis unless replaced in Audio Manager. Enemy reactions are text, not new voice recordings.

- [ ] Launch and Whistle — check the catapult release and the flight cue under a spoken supply call.
- [ ] Crush and Shatter — check an armoured hit when both sounds play together.
- [ ] Stomp — check several heavy enemies marching together without drowning out the warning horn.

### Music → Gameplay

Both tracks share one shuffled playlist. Check the transition between them during a siege, including through cards and pause.

- [ ] Bellows and Boots — steady workshop rhythm under gathering, crafting and preparation.
- [ ] The Supply Run — contrasting siege rhythm that leaves the calls intelligible.

### Effects → Add calls

29 Valf recordings are bundled in [Calls](src/GruntWork.Game/Calls). Check the variations in context before release. Each folder shuffles independently; the numbered filenames supply the captions. Test the gate warning against the music and check that an empty supply playlist still shows its standard caption.

- [ ] WaveStart — 6 warnings; check the caravan horn separately.
- [ ] Call: Log — 3 lines.
- [ ] Call: Ore — 4 lines.
- [ ] Call: Iron — 3 lines; distinguish bars from ore.
- [ ] Call: Arrows — 4 lines; check both towers.
- [ ] Call: Kit — 3 lines.
- [ ] Call: Tar — 3 lines for the kettle.
- [ ] Call: Oil — 3 lines for the gate.

## Menu and results

Main menu → **Effects → Set WAV/MP3**. Use short, matched shouts with no leading silence. The first move plays Heave, the next Ho, in either direction. A single enabled clip repeats on every move.

- [ ] Menu Heave — "Heave!" → `Effects/Menu Heave.wav`
- [ ] Menu Ho — "Ho!" → `Effects/Menu Ho.wav`

- [ ] Music → Menu — Lute Carousel and Orcish Hearth Menu; check both against the chants.
- [ ] Music → Victory — Kettles On; listen under the reward and victory line.
- [ ] Music → Defeat — Bent Hinges; check the return to the title screen.

### Optional ambience

- [ ] Ambience → Menu — tavern room tone.
- [ ] Ambience → Gameplay — distant siege and courtyard activity.
- [ ] Ambience → Victory — crowd celebration.
- [ ] Ambience → Defeat — quiet battlefield aftermath.

Music and ambience are separate playlists. Short results clips repeat while the screen stays open. Audition each bed with the corresponding music and dialogue.

## Recruit voices

**30 recruits × 4 moments = 120 playlists.** Each has two takes. Compare both alternates with the [default scripts](tools/AudioManager/VoiceScripts.cs) or the editor's current script for customized profiles. Check ASH's selection and GRUNT's level-up lines for consistent levels.

- [ ] **GRUNT** — Selection / LevelUp / Victory / Field
- [ ] **PIP** — Selection / LevelUp / Victory / Field
- [ ] **ZIP** — Selection / LevelUp / Victory / Field
- [ ] **BRICK** — Selection / LevelUp / Victory / Field
- [ ] **CINDER** — Selection / LevelUp / Victory / Field
- [ ] **DOC** — Selection / LevelUp / Victory / Field
- [ ] **REED** — Selection / LevelUp / Victory / Field
- [ ] **STUMP** — Selection / LevelUp / Victory / Field
- [ ] **FLINT** — Selection / LevelUp / Victory / Field
- [ ] **SIZZLE** — Selection / LevelUp / Victory / Field
- [ ] **QUILL** — Selection / LevelUp / Victory / Field
- [ ] **SKIP** — Selection / LevelUp / Victory / Field
- [ ] **BARB** — Selection / LevelUp / Victory / Field
- [ ] **BOSS** — Selection / LevelUp / Victory / Field
- [ ] **LOB** — Selection / LevelUp / Victory / Field
- [ ] **COAL** — Selection / LevelUp / Victory / Field
- [ ] **DICE** — Selection / LevelUp / Victory / Field
- [ ] **CHIEF** — Selection / LevelUp / Victory / Field
- [ ] **SPIKE** — Selection / LevelUp / Victory / Field
- [ ] **DUKE** — Selection / LevelUp / Victory / Field
- [ ] **DASH** — Selection / LevelUp / Victory / Field
- [ ] **MORTAR** — Selection / LevelUp / Victory / Field
- [ ] **FERN** — Selection / LevelUp / Victory / Field
- [ ] **ASH** — Selection / LevelUp / Victory / Field
- [ ] **SLATE** — Selection / LevelUp / Victory / Field
- [ ] **ANVIL** — Selection / LevelUp / Victory / Field
- [ ] **FIZZ** — Selection / LevelUp / Victory / Field
- [ ] **BOW** — Selection / LevelUp / Victory / Field
- [ ] **ROAR** — Selection / LevelUp / Victory / Field
- [ ] **BASALT** — Selection / LevelUp / Victory / Field

## Effects

The [25 mono WAVs](src/GruntWork.Game/Effects) include the two menu shouts above. The remaining cues have synthesized fallbacks in [Foley](src/GruntWork.Game/Foley.cs) and [StationSounds](src/GruntWork.Game/StationSounds.cs). WaveStart uses its own call bank and fallback horn.

- Gathering and hauling: Chop, Mine, Pickup, Unload, Scoop.
- Workshop and repairs: Forge, Craft, Hammer, Bind, Stir, Splash, Quench, GatePatch.
- Siege: Volley, Oil, Hit, Impact, Boss, Horn, Break, Drum.
- Interface and rewards: Lock, Reward.

## Before release

2026-12-29 production pass: OpenAI Sound supplied the new gameplay and results scores and new Foley layers. The menu tracks, chants, bow release, crafting chime and recruit performances use the project's existing recordings. No live generation runs in the game.

- [ ] Verify rights for each selected file and voice. Check AI disclosures against the [Steam checklist](STEAM_RELEASE.md).
- [ ] Test the mix, including captions on mute, overlapping effects, call priority and all four scene changes.
- [ ] Listen for “ore”, “tar” and “bows” under heavy combat; check the paired splash/hiss and the last-push warning against volleys.
- [ ] Review the project's audio content. Audio Manager edits it directly; remove unapproved clips rather than just muting them. **Export mix** is an optional unmuted review copy.
- [ ] Publish into a fresh directory, compare it to the approved inventory and listen to the standalone game offline.

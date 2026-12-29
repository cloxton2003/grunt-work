# Grunt Work audio checklist

**To restore the previously shipped audio: 2 gameplay tracks and 8 call recordings.**
The other playlists below are optional coverage, not lost recordings. Nothing needs to be generated just to run the game.

Use [Audio Manager](audio.cmd) to assign, audition and export clips. Check a box after a fresh, commercially cleared recording has been reviewed in context. Keep the creation date, source or generation ID, applicable plan, voice permissions and license evidence with the production records. Do not reuse pre-switch takes, provider preview samples or old masters.

## Replace first

### Music → Gameplay

Both tracks share one shuffled playlist. Use new compositions, not edits of the removed tracks. Check the transition between them during a siege.

- [ ] Gameplay track 1 — steady workshop rhythm under gathering, crafting and preparation.
- [ ] Gameplay track 2 — contrasting siege rhythm that leaves the calls intelligible.

### Effects → Set WAV/MP3

Use one short, clear MP3 or mono PCM WAV per row. Audio Manager converts MP3s to mono WAVs automatically. Keep the wording aligned with the captions. WaveStart currently plays a synthesized horn; the seven supply calls are caption-only until assigned.

- [ ] WaveStart — "Enemies at the gate!" → `Calls/WaveStart.wav`
- [ ] Call: Log — "Need more wood!" → `Calls/Log.wav`
- [ ] Call: Ore — "More ore!" → `Calls/Ore.wav`
- [ ] Call: Iron — "Where's the iron?" → `Calls/Iron.wav`
- [ ] Call: Arrows — "Quivers empty!" → `Calls/Arrows.wav`
- [ ] Call: Kit — "Patch the gate!" → `Calls/Kit.wav`
- [ ] Call: Tar — "Fetch the tar!" → `Calls/Tar.wav`
- [ ] Call: Oil — "Bring the oil!" → `Calls/Oil.wav`

## Optional scene coverage

Main menu → **Effects → Set WAV/MP3**. Use short, matched shouts with no leading silence. The first move plays Heave, the next Ho, in either direction. A single enabled clip repeats on every move.

- [ ] Menu Heave — "Heave!" → `Effects/Menu Heave.wav`
- [ ] Menu Ho — "Ho!" → `Effects/Menu Ho.wav`

- [ ] Music → Menu — title, tavern and lobby theme. Replace the old local preview track.
- [ ] Music → Victory — winning results.
- [ ] Music → Defeat — losing results.
- [ ] Ambience → Menu — tavern room tone.
- [ ] Ambience → Gameplay — distant siege and courtyard activity.
- [ ] Ambience → Victory — crowd celebration.
- [ ] Ambience → Defeat — quiet battlefield aftermath.

Music and ambience are separate playlists. Short results clips repeat while the screen stays open. Audition each bed with the corresponding music and dialogue.

## Optional recruit voices

**30 recruits × 4 moments = 120 playlists.** The [default scripts](tools/AudioManager/VoiceScripts.cs) suggest two lines per moment (240 takes for full coverage). One take is enough to enable a moment. Use the editor's current script if a profile has been customized. Record GRUNT afresh, including Selection.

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

## Retained effects — no recording needed

These are synthesized in [Foley](src/GruntWork.Game/Foley.cs) and [StationSounds](src/GruntWork.Game/StationSounds.cs), not sampled from the removed files. Each has its own Effects selector, WAV or MP3 replacement and level, including the separate WaveStart fallback above.

- Gathering and hauling: Chop, Mine, Pickup, Unload, Scoop.
- Workshop and repairs: Forge, Craft, Hammer, Bind, Stir, Splash, Quench, GatePatch.
- Siege: Volley, Oil, Hit, Impact, Boss, Horn, Break, Drum.
- Interface and rewards: Lock, Reward.

## Before release

- [ ] Verify rights for each selected file and voice. Check AI disclosures against the [Steam checklist](STEAM_RELEASE.md).
- [ ] Test the mix, including captions on mute, overlapping effects, call priority and all four scene changes.
- [ ] **Export mix** to an empty staging folder. Review every file; replace the project's audio content with the approved set, not a merge with old playlists.
- [ ] Publish into a fresh directory, compare it to the approved inventory and listen to the standalone game offline.

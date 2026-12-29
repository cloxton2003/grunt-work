# Grunt Work: the siege campaign

This is the design direction for future development. [The original brief](GRUNT_WORK.md) describes the stationary game. Where they differ, use this document for campaign decisions, especially the scope of the courtyard and what ends a run. See the [README](README.md) for what is playable now.

**The army moves. Your job stays the same.** The archers get the glory; the players make sure they have something to shoot. Judge each new feature by the useful work it creates for a grunt, not the combat power it gives the player.

## From one fortress to the next

1. **Defend and prepare.** Start in the existing courtyard. Develop the base, run the workshop and hold off waves while loading arrows, wood and other supplies into a central caravan cart. The last bundle of arrows can save a tower now or keep the escort firing later.
2. **Set out north.** The crew decides when to leave. Make the cart's contents and the decision to depart clear on the shared screen. Finishing a wave alone should not send the caravan away.
3. **Keep the column moving.** Archers travel with the cart. Shield bearers change formation with the terrain and brace for contact. During attacks, players haul ammunition to the archers, repair defenses and keep the army supplied. An empty quiver and a broken shield should be as easy to spot as an idle tower and a damaged gate.
4. **Rebuild a fortress.** A successful crossing takes the crew directly to a damaged courtyard. The caravan unloads and uses its packed lumber to repair the gate. Once rebuilt, it becomes the operating base for the next expedition. Repeat across distinct environments, varying routes and supply pressure without making players relearn their jobs.
5. **Win the campaign.** Sustain the army through a major final boss encounter. Aim for roughly **20 waves in 30 minutes across the whole campaign**, not per fortress. That averages 90 seconds per wave including preparation, travel, choices and rebuilding. Time a full run before fixing the number of bases.

**Playable campaign:** The three sites rotate from the selected starting map through Mudwall, Frostfang and Bogkeep. The first holds waves 1–5, the second 6–10 and the last 11–20. After the Ram and Troll, combat pauses for packing. Any empty-handed player can confirm at the cart to depart. The cart holds 24 arrow bundles, six logs and six kits. No minimum load is required.

The column advances by distance rather than a survival timer. On the first trip, stop and chop a fallen tree for up to two logs. On the second, dodge the rockslide after the ambush. Both routes pass an optional camp, a pair of cliff lookouts and a broken bridge. Haul two logs to cross, salvaging wood nearby if needed. The crew can work together while mixed packs attack from the front, flanks and rear every five seconds, even when the wagon stops.

Take stock directly from the cart. Supply the archers, patch a shield with a log, or spend a kit to restore a shield or repair the wagon. A new gate starts at 40 health and automatically uses up to four packed logs at 15 health each. Deliver logs or kits to cover any shortfall. Reaching 100 restores full defenses. Workers, personal perks and shared XP travel together. Packed cargo is excluded from overstock collection. Each held yard retains its own gate, workshop and reserves. Unused cart stock unloads at each new fortress; the cart returns at the second site at the start of wave 10. Defeat the King and finish wave 20 to win.

## Losing ground

An expedition that fails before securing a new base falls back to its launch fortress. Losing an established forward fortress cedes that territory and returns the crew to the previous held base. The crew can regroup and push north again. **Only the fall of the starting fortress ends the campaign.** Failing the first expedition is not the same as losing the starting gate.

For example, after rebuilding B north of A, a failed push toward C returns the crew to B. If B then falls, they defend A. Losing A ends the run. A retreat must not silently reset the whole party or count the lost site as held.

## Incremental development

Build one playable loop before adding environments or tuning the full wave roster. Keep Endless and Full Siege working while campaign rules take shape.

| Slice | Playable change | Evidence to move on |
| --- | --- | --- |
| 1. Stock the cart | Add a central delivery point in a courtyard prototype. Start with existing arrows, logs and repair kits. Show separate counts using familiar cargo icons. | A crew can stock the cart while continuing to supply towers and repair the gate. Test carried and thrown deliveries, rejected goods, simultaneous deposits and disconnects. Each item has exactly one owner. |
| 2. Depart and resupply | Let the crew initiate departure and escort the boar-drawn cart with mobile archers and guards. | The same stock arrives on the road. Archers run dry and resume after delivery. Players can repair a damaged shield and get a stranded column moving again. A failed push returns to the starting base. |
| 3. Close the loop | Add one enemy fortress, capture, reconstruction, a second departure and territorial fallback. | Play through the A/B/C example above, including recapture. Verify that only losing A produces campaign defeat. |
| 4. Extend and balance | Add environments, tune wave distribution and build the final boss encounter. | Time complete runs with solo and couch crews, including a retreat. Verify boss victory, shared-screen readability and useful work for every seat. |

## Architecture guidance

- Keep campaign progression in [Core](src/GruntWork.Core). Distinguish held territory, current activity and wave progress. A wave number alone cannot tell the game where to retreat. Treat local encounter outcomes as inputs to campaign rules before [Session](src/GruntWork.Core/Session.cs) selects a results screen.
- Reuse [workshop cargo and delivery rules](src/GruntWork.Core/Workshop.cs). Cart stock travels with the crew; machine stock and local reserves are not automatically caravan supplies. Route walking and throwing through the same acceptance rules. Keep inventory authoritative in the simulation, not the HUD.
- Reuse [combat](src/GruntWork.Core/Combat.cs), [wave data](src/GruntWork.Core/Catalog.cs) and [upgrade choices](src/GruntWork.Core/Choices.cs) where they fit. Separate moving recipients from fixed courtyard coordinates when the road slice needs it. Keep simulation deterministic and test transitions in [the core tests](tests/GruntWork.Tests).
- Preserve movement-first controls, shared-screen cooperation and the existing join, pause and reconnect flows. Introduce state and abstractions with the slice that exercises them, not as an up-front campaign framework.

**Balance checks:** Smaller crews face reduced pressure and their archers can cover either lane. After a forward defeat, defend the previous site's final wave and retake the lost site; repeated waves grant no extra XP. Scripted clean runs take about 25 minutes with near-instant choices. Measure live couch timing, including discussion and retries, against the 30-minute target.

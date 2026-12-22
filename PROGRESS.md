# Grunt Work development record

## Current handoff

The [campaign](CAMPAIGN.md) is playable through wave 20. The crew departs after waves 5 and 10, carries upgrades between sites and faces the King at the third fortress. Release checks passed (71 tests), including solo and five-seat simulated victories in 24.94 and 24.59 minutes, failed assault, fallback, recapture and home defeat. Use `--capture --campaign` for a scripted run through victory; `--capture --expedition` covers Practice. Live couch pacing and controller hardware still need human testing. The milestones below describe the original stationary game.

The four implementation milestones are complete. The playable Windows x64 folder is `artifacts/win-x64`. Start `GruntWork.exe` with the other published files beside it. See README.md for Git Bash commands, controls, development notes and the TV checklist. GRUNT_WORK.md is intact. The working folder originally contained only the brief and has no Git metadata. No commit, push, upload or Steam configuration was performed.

## Ink and watercolor revision

Replaced the procedural scenery, character shapes, workshop drawings, enemy units and pixel lettering with illustrated assets and proportional type. The 1280 by 720 layout now renders at 2560 by 1440. Crew movement, input, recipes, pad locations, combat rules and saved outfit IDs are unchanged. The new picture of the road determines where approaching units and their impact effects are drawn. See [illustration sources](tools/Illustrations.md) and the project map in README.md.

The Release build succeeded without warnings or errors, all 30 core tests passed, and the self-contained Windows x64 build was republished. Running the published EXE from Windows Temp with both capture commands returned 0. Checked title, controller diagnostics, lobby, workshop, pause, choices, vote, boss and results. The final scripted five-seat wave 4 sample ran at 60.00 fps over 360 draws in 6.000 seconds at 2560 by 1440. The 720p, 1080p and 2160p images are scaled offscreen captures. Selected frames are in `artifacts/previews`. The hardware checks below still apply.

## Milestones and decisions

1. **Local crew.** Created a .NET 10 solution with Core, Game and xUnit tests. SDK 10.0.403 and runtime 10.0.14 were available. Restored MonoGame.Framework.DesktopGL 3.8.6.1 through NuGet. Published the movement build and launched Controller Check. It reported a platform limit of 16 slots, two keyboard layouts and no physical pads. Device samples feed edge and repeat handling separately from seats and saved portraits.
2. **One siege.** Implemented the fixed 60 Hz courtyard, movement, automatic pad transactions, bounded machines, reserve recovery, volley banking, gate combat, defeat, replay and no-loss drills. The initial six tests passed. Separate cosmetic randomness, cached scenery, a custom bitmap font and synthesized PCM keep assets local. Delivery grants a short sprint for a full stack. Arrows reserve incoming damage and resolve after 14 ticks to match the arc.
3. **Quick Siege.** Added repairs, reinforcement, tar and oil, mixed attack groups, the Iron Ram, both difficulties, independent timed upgrade cards, late joins and fortress votes. Tested five scripted workers and a single keyboard runner. The replay driver uses the same input snapshots and rules as play.
4. **Full Siege and progression.** Added twenty wave plans, four boss encounters, twelve stackable perks and four fortress improvements. Six independent saved looks plus guest outfits, profile selection, best-wave cosmetic unlocks, contributions and versioned backup saves are implemented. The first five-player Standard Full script lost in wave 20 when always choosing defaults. A script prioritizing workshop speed, boots and piercing shots completed it. Further balance work should use feedback from human groups.

## Verification completed on Windows

- Git Bash restore, Release build, tests, both documented dotnet run commands, self-contained publish and both direct release launches succeeded. The normal and Controller Check windows responded and closed with exit code 0. The final Release build produced zero warnings and errors. Verified the presence of GruntWork.exe, SDL2.dll, openal.dll, coreclr.dll and the notices folder.
- **30 tests passed** after formatting and final gameplay changes. Coverage includes 1, 4, 5 and 6 simulated seats, sparse indices, five virtual pads, mixed keyboard layouts, pause, reclaim and abandonment, captain transfer, simultaneous choices, catch-up, voting, caps and replay. Tests exercise pad reachability, staged mine-to-volley production, buffer limits, work rates, wrong cargo, last-bundle contention, tower surplus, armor, oil, boss overtime, practice, idle loss and save recovery. A seeded six-worker check reconciles inventory to gathered units, starting stock, production and deliveries over 250 rounds.
- Movement-only scripted wins with menu inputs include solo Quick on Standard and Relaxed, five-player Standard Quick, and five-player Full on both difficulties through all four boss waves and six votes. Those playthroughs do not grant resources, damage or protection.
- Ran the published executable with `--input-test --capture` and `--capture` from Windows Temp, a different working directory. Both exited 0. Inspected actual title, diagnostic, lobby, crowded courtyard, pause guide, choices, vote, ram and result frames. Rendered 720p, 1080p and 2160p captures using the 1280 by 720 layout. Moved the gate bar away from the boss, exposed helmeted eyes, spaced markers and card text, and added pad chevrons and a hammer icon.
- The final normal-speed wave 4 sample measured **360 draws in 5.999 seconds, 60.01 fps at 2560 by 1440**. Other parts of capture mode are accelerated. Larger TV frames were rendered offscreen. The measurement covers this machine and sample only.

## Remaining hands-on checks

Run the README checklist on the intended TV, host and Steam Link. Check five real controllers, fallback keyboard routing, actual reconnect behavior, simultaneous local choices, speaker volume and sound quality, focus and stream latency, overscan, replay and exit. No physical pad, listening test, disconnected audio-device test or Steam Link session was available for verification. No functional code task is known to block local play.

Grunt Work — Phone gamepad, first playable version
Implement one feature in the current checkout. I want to play Quick Siege on the TV through Steam Link with two Xbox controllers and three phones. Each phone is an independent gamepad. Everyone watches the existing TV interface.

Read the repo instructions and check Git status first. These references are from main at 7f65724. Adapt to local changes and preserve unrelated work. Implement, test, and build locally. Do not commit, push, change Steam settings, or modify firewall rules.
First prove the input path
Run Controller Check with dotnet run --project src/GruntWork.Game -- --input-test. Get one browser and one physical or simulated pad moving separate orcs there, then use the same path for normal play.
- In src/GruntWork.Game/Hardware.cs, append one Reading per connected phone to Devices every poll, before Escape handling. Use a stable, host-assigned device ID and short display name. Include neutral readings for idle phones. Missing devices trigger a disconnect.
- Keep Workshop.Update and Step feeding Session.Tick at their existing rates. Leave capture playback alone. Network callbacks only update bounded input buffers. Consume them on the game thread.
- Reuse GruntWork.Core/Controls.cs, Session.cs, and Choices.cs for dead zone, button edges, guards, six seats, captain permissions, choices, and recovery. Never assign seats from the socket handler. Preserve short taps that start and finish between polls, including a release frame between presses.
Pair from the couch
Add one Join with Phone QR panel shared by the Hiring Hall (Gallery.cs) and Controller Check (Picture.cs). Use an unused binding such as RB or F2 and show the hint. Open it without occupying a seat. Closing it leaves paired devices connected.

On first request, start an optional in-process Kestrel WebSocket host on the PC's private LAN interface. Bundle a small HTML/CSS/JS page and generate the QR locally using the actual address and port. No external services, install, or separate launch command. Keep offline play working if unavailable. Never start a listener during normal controller-only play or capture. Stop it on exit.

Use a random short-lived QR invitation valid for multiple phones, validate Host, Origin and bounded input values, and give each phone a private reconnect token. Scanning alone never joins. Join sends one A press. Derive the displayed player number from Team.Find(id) and Seat.Number + 1. Handle full parties and refresh without duplicate seats.
One touch layout
- Large floating stick with positive Y down, plus A, B, Start, Y (Customize), and X (Setup). Match the TV prompts. Show player number and connection status.
- In Page.Yard, emphasize A · Throw. Support steering and tapping Throw simultaneously with separate fingers. The host already calls Toss(worker, input.Move). Never throw on stick release.
- Refresh held input around 30 Hz. Clear on release, cancellation, or backgrounding. Neutralize stale input after 250 ms. On brief reconnect retain the device ID and require fresh input. On sustained loss remove its reading and use the existing drop or Recovery flow. Never reclaim a reassigned seat automatically.
Keep character selection, customization, perk cards, votes and results on the TV. No mirrored mobile menus, new lobby design, public networking, or changes to game rules.
Finish and stop
Add focused tests for independent seats, quick taps, held movement plus one throw, stale input, and reconnect without duplicate joins. Use tests/GruntWork.Tests/SeatTests.cs as a reference. Exercise the real WebSocket path with browser or simulated clients. Check mixed play through ready, movement, throw, a perk choice, and recovery.
dotnet test -c Release
dotnet publish src/GruntWork.Game -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o artifacts/win-x64
Verify the phone page ships with the build. Report what passed, what was simulated, and the exact steps to test artifacts/win-x64/GruntWork.exe through Steam Link. Stop after this playable version.
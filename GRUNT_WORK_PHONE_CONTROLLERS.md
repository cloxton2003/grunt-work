# Grunt Work — Play with your phone

Implement phone controllers end to end in the current Grunt Work repository. Start by reading applicable instructions, checking Git status, and tracing the actual input, lobby, game state, and Windows publish paths. Work on the current branch, preserve unrelated edits, and keep going through implementation, testing, and a local playable build. Do not push, publish externally, edit Steam settings, or change firewall or router settings.

## The experience to deliver

I launch Grunt Work on my Windows PC and play on the living room TV through Steam Link with Xbox controllers. Two players are already browsing orcs. I choose **Join with Phone** on the TV. Three family members scan the same QR code, tap **Join**, and immediately see their own player number, colour, symbol, and orc. The sixth player can still join with any supported device. Everyone can choose and customize at the same time. When the siege begins, each phone becomes a one-thumb joystick. Players can watch the TV the entire wave.

Make the first playable test **one phone moving one orc alongside a gamepad in Controller Check**. Prove this path before polishing the phone screens. Then complete the whole loop through replay without waiting for approval between milestones.

## Fit the existing game

- Keep the PC authoritative. Steam Link continues to handle the TV stream and existing controller input. Phones talk directly to the game on the PC over the home network. No video streaming to phones, virtual Xbox drivers, Steam account, app install, cloud service, or internet requirement.
- This prompt explicitly permits a narrow exception to the original no-server and no-browser rules. Host an optional local controller page inside the game process. Only phone users open a browser. With the feature off, open no network listener and preserve fully offline keyboard and gamepad play.
- Target the existing C#/.NET 10 MonoGame DesktopGL project. Prefer embedded ASP.NET Core Kestrel, WebSockets, and small bundled HTML, CSS, and JavaScript files. Keep networking outside the deterministic simulation. Use the actual repository structure and existing abstractions. Preserve the self-contained Windows x64 release and launch from arbitrary working directories. No separate server command, SDK, or web development server should be needed to play.
- Extend the existing device-to-seat mapping. Keep device identity, player seat, and saved profile separate. Allow 1–6 players total in any supported mix, including six phones or a phone as first player and captain. Preserve existing bindings, captain permissions, saves, balance, unlocks, and physical device discovery. Use the current game's rules if they differ from older design notes.
- Scope this work to phone play and the TV changes it needs. Keep the current character screen, art, and roster. If the shared grid and player cards are already present, update them live. Do not make a broader lobby redesign a prerequisite.

## Join from the couch

1. Add **Join with Phone** to the lobby and Controller Check, reachable with a controller or keyboard. Use a compact TV prompt that expands to a high-contrast scannable QR code, short local address, fallback pairing code, available seats, and a plain instruction to use the same home network. Keep the roster usable for other players. Dismissing the QR panel must leave connected phones working.
2. Generate the QR locally from the actual bound LAN address and port. Support an Ethernet PC with Wi-Fi phones. Offer an adapter choice if several addresses are plausible. Avoid advertising loopback, VPNs, or virtual adapters by default. Handle a busy port, no usable network, and server startup failure without breaking local play. Give practical help for Windows private-network access or guest Wi-Fi isolation.
3. Scanning opens the page without typing. Allocate a seat only on a deliberate **Join** tap. Make joining atomic and idempotent. A camera preview, refresh, repeated tap, or reconnect must never create a second player. Show useful full, expired, or waiting-for-intermission states. Respect existing mid-run join rules.
4. Limit the listener to the chosen local interface on a trusted home LAN. Serve only bundled controller assets and the required endpoints. Validate Host and browser Origin, use expiring random pairing credentials, rate-limit manual attempts, and issue separate opaque reconnect credentials per seat. Keep secrets out of logs and diagnostics. Validate message size, rate, values, seat ownership, phase, and permissions on the host. Never trust a client-supplied player number. Allow the host to close joining, remove a phone, and stop the listener. Revoke stale access on removal or session end. No port forwarding, public relay, or external requests.

## Design the phone around the current game phase

Use large touch targets, the game's illustrated orcs, high contrast, and the same player number, colour, and shape as the TV. Design for Android Chrome and iPhone Safari in portrait and landscape, including small screens and safe areas. No login or typed name. Use local assets and keep the interface usable without fullscreen, vibration, wake lock, or other optional browser features.

| Game phase | What the phone does |
| --- | --- |
| Character select | Tap an orc portrait to preview it on the phone and TV. Show the real perk name, effective bonus, what it affects, and any unlock condition. Support Ready and Unready. |
| Customize | Show a live preview with the existing cosmetic choices, Save and Cancel. Change only that player's appearance. |
| Match setup | Show captain controls only to the authorized player. Give everyone else clear waiting or ready feedback. |
| Playing | Turn almost the entire screen into a floating analog stick. Keep a small player identifier visible. Keep any pause control outside the movement area. |
| Upgrades and votes | Show the real available cards with icons and effects. Send a deliberate choice through the existing selection rules and show host confirmation. |
| Results | Show that player's actual contributions and valid replay or lobby actions. Preserve seats across replay. |

Source all options, stats, locks, and allowed actions from game state. Reuse the same validated actions as the TV UI. Avoid separate copies of gameplay formulas or fictional stats. Handle pause, reconnect, waiting, and other existing screens so a phone player can always continue.

## Make movement feel good

- Touch down anywhere in the play area to establish the stick centre. Drag for continuous direction and speed, clamp diagonals to unit length, and stop on release. Draw a subtle base and thumb marker. Track one pointer with capture, ignore extra fingers, and suppress scrolling and gestures in the play area. Keep scrolling usable in menus.
- Apply the dead zone and vertical-axis conversion once. Send changed movement promptly, target 30–60 updates per second while moving, and refresh held input so the host can detect stale motion. Send neutral immediately on release, cancellation, lost capture, page hiding, blur, or orientation change. Handle abrupt loss even when the phone sends nothing.
- Sample the freshest valid input at the existing fixed game tick. Never block the game thread on network I/O. Bound queues, coalesce movement, and preserve one-shot menu actions. Reject stale connections and delayed actions from an earlier phase. Require a fresh touch after transitions so movement cannot select an upgrade.
- Start with a tunable 250 ms host-side movement timeout. Zero stale input independently of the longer disconnect decision. Avoid pausing the team for one late packet. On confirmed disconnect, follow existing pause, reservation, reclaim, captain transfer, voting, and cargo rules. Reconnect automatically to the same seat with a fresh state snapshot. A replaced connection must lose control immediately. Never resume old movement.

## Verify before handing back

Run existing tests, add focused automated coverage, and exercise the actual hosted page and game input path. Use independent browser contexts or WebSocket clients when physical devices are unavailable. Include these checks.

- Feature off, normal offline launch, existing gamepads and keyboards, and clean server start, stop, and restart.
- Two gamepads plus four phones, six phones, and a keyboard mixed with phones. Simulate missing hardware explicitly. Check concurrent joins, seventh-player rejection, duplicate tabs, reconnect at capacity, and one seat per player.
- Independent simultaneous selection and customization, locked choices, ready states, captain-only actions, a full wave, upgrade selection, voting, results, and replay.
- Release, a stationary held thumb, dropped traffic, a backgrounded or locked phone, Wi-Fi loss, resuming after refresh, stale input after reassignment, and no accidental vote across a phase change. Verify the timeout with a controlled clock.
- Invalid or expired pairing, unauthorized seat actions, malformed messages, and rate limits. Verify the game stays responsive.
- Inspect the TV join panel at 720p and 1080p and phone layouts at small portrait and landscape sizes. Decode a rendered QR and verify its target when tooling permits. Extend Controller Check and the existing --input-test entry point with phone seat, connection state, live stick, and input age. Show measured round-trip time only if actually measured.
- Build and smoke-test the self-contained Windows x64 output, including bundled phone assets and QR generation. Check that starting from another directory works. If the environment lacks Windows, real phones, Steam Link, or controllers, complete every available check and identify precisely what still needs hardware.

Finish with the files changed, exact build and launch commands, executable path, test results, and a short living-room checklist for two Xbox controllers plus three phones through Steam Link. Include how to recover a disconnected phone and troubleshoot a QR page that won't open. Distinguish real-device observations from simulations. The deliverable is a working game feature and a locally packaged build.

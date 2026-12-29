# Grunt Work — Steam release checklist

**Target:** Windows x64, solo and shared-screen co-op for up to six local players. [publish.cmd](publish.cmd) makes a local build. A non-Steam shortcut is useful for TV tests, but it does not test what a customer downloads.

Start with the account and store page. Work on the build in parallel. Use the app's live Steamworks checklists for approval status and the earliest permitted release date.

## 1. Start the Steamworks clock

- [ ] Complete [partner onboarding](https://partner.steamgames.com/doc/gettingstarted/onboarding): agreements, identity, bank and tax verification. Pay the US$100 Steam Direct fee or local equivalent and record the AppID.
- [ ] Record the fee date and earliest release date. Valve lists a **21-day wait** after fee payment for the first few titles. The **14 days publicly Coming Soon** can overlap that wait. Both must be satisfied where applicable.
- [ ] Confirm the person posting the page and releasing the game has both **Publish app changes to Steam** and **Manage pricing and discounts** permissions.

## 2. Get the store page live

- [ ] Set the developer, publisher, support contact, planned release date, base price and regional prices. Check pricing approval and decide whether to offer a launch discount.
- [ ] Write the short and long descriptions. Show how hauling supplies keeps the siege going. List modes, languages, tags and supported inputs accurately. Phones are optional controllers on a trusted local network, not online multiplayer.
- [ ] Measure minimum Windows version, CPU, RAM, graphics/OpenGL support and disk space on a clean test PC. List only configurations that work.
- [ ] Confirm commercial rights to the name, art and references, music, recordings, voices and fonts. Keep license and consent records. Check bundled dependencies against [redistribution notices](notices/).
- [ ] Complete the [Content Survey and age ratings](https://partner.steamgames.com/doc/gettingstarted/contentsurvey), including fantasy violence and pre-generated AI [illustrations](tools/Illustrations.md). Check the final audio and marketing assets for other disclosures. Distinguish shipped clips from live generation.
- [ ] Prepare [store capsules](https://partner.steamgames.com/doc/store/assets/standard): header 920×430, small 462×174, main 1232×706 and vertical 748×896. Review [wide.png](Steam/wide.png) for the header. Check title legibility at thumbnail size.
- [ ] Upload and preview the [library artwork](https://partner.steamgames.com/doc/store/assets/libraryassets) and icons from [Steam/](Steam/). Check hero cropping and transparent logo placement in the client.
- [ ] Upload at least five 16:9 gameplay screenshots at 1920×1080 or higher. Show the workshop, co-op, a boss, North Road and a fortress assault. Tag gameplay and age suitability accurately.
- [ ] Upload a [gameplay trailer](https://partner.steamgames.com/doc/store/trailer), mark it as gameplay and verify it plays in the store preview. Show gathering, throwing and resupplying under pressure at normal speed.
- [ ] Submit **Store Presence** for [review](https://partner.steamgames.com/doc/store/review_process) at least **7 business days before the desired page date** to allow for revisions. Submit the store page before submitting the build.
- [ ] After approval, **Post as Coming Soon**. Check the public page and wishlist button while signed out or on a non-developer account. Record the actual public date, not the submission date.

## 3. Deliver the Windows build through Steam

- [ ] From a clean checkout with the .NET 10 SDK, run the [Release build and tests](README.md#build-and-verify), then `./publish.cmd`. Record the commit. Use fresh output so removed files cannot ship by accident.
- [ ] Check `artifacts/win-x64` for the executable, runtime, SDL2, OpenAL, art, calls, approved music/voices, `phone.html` and notices. Exclude developer tools, keys, test saves and unapproved takes. Listen to the published mix, not the Audio Manager preview.
- [ ] Configure the install directory, Windows launch target `GruntWork.exe` without test flags, and any required redistributables. Attach the same Windows depot to the store and Developer Comp packages. Publish the configuration.
- [ ] Set up [SteamPipe](https://partner.steamgames.com/doc/sdk/uploading) to upload the **contents** of the publish folder. Test a private branch, then put the near-final build on **default** for review. Record the BuildID.
- [ ] Install through Steam on a clean PC without the SDK. Launch with Steam's **Play** button and play for at least **five minutes** within the week before submission. Verify exit, relaunch, offline play and an update from the previous build.
- [ ] Complete **Game Build** and mark it ready for review. Include reviewer instructions for joining, phone pairing and reaching later content. Resolve feedback and confirm both approvals.

## 4. Test the release candidate with real players

These are our playability checks, not additional Valve forms. Record the BuildID, hardware, player count and any failures. Retest fixes through Steam.

- [ ] Run `--capture` and `--capture --campaign` separately. Check the frames and FPS log, then play at normal speed. Scripted wins don't establish couch pacing or hardware support.
- [ ] Have a new player learn in Practice without coaching. Finish a solo and a group Campaign through wave 20. Test both expeditions, retreat, defeat, replay, Full Siege and Endless on Standard and Relaxed.
- [ ] Test 1, 2, 4, 5 and 6 seats. Use real pads and mixed keyboards/phones. Compare Steam Input on and off. Run the [TV and Steam Link checks](README.md#owner-checklist-for-the-tv) with the Steam install and document any four-pad limit.
- [ ] Unplug a loaded player's controller, reclaim the seat, transfer captain, join late and pick perks simultaneously. Verify no stuck input, duplicated seats or lost shared supplies.
- [ ] Pair iOS and Android phones on private Wi-Fi. Test QR expiry, sleep, reconnect and firewall denial. Confirm local play still works without networking. Explain private-network access in support instructions.
- [ ] Check TV margins, text, audio balance, muted captions, reduced motion, missing audio devices, Alt+Tab, Steam overlay, pause and return to desktop.
- [ ] Test a fresh profile and an existing save across updates. Verify settings, unlocks, records, cheat restrictions and backup recovery using a disposable copy of [the local save](README.md#troubleshooting).

**Optional Steam features:** Local medals and high scores are not Steam Achievements or leaderboards. Leave those, Steam Cloud, Remote Play Together and Steam Input API support unlisted unless configured and tested. Verify any full controller support claim from launch through exit without a keyboard or mouse.

## 5. Release and verify

- [ ] Prepare launch notes, a support channel and known-issue guidance. Assign someone to monitor reports. Record a tested fallback BuildID and verify it can read current saves before relying on rollback.
- [ ] **Go/no-go:** Check both Steamworks approvals, elapsed waits, pricing, default BuildID and store claims. Hold for startup failures, save loss, progression blockers or broken advertised player counts.
- [ ] At launch time, use [Release App → Publish Now → Release Now](https://partner.steamgames.com/doc/store/releasing). **Approval does not release the game automatically.**
- [ ] Verify the public price and purchase button, then install and play with a retail license. Post the announcement, watch support and discussions, and retest any hotfix before promoting it to default.

# Grunt Work illustration sources

These original illustrations were generated with the built-in image generation tool using the supplied style references. Files live in `src/GruntWork.Game/Art`. The published game loads the local PNGs offline. Scenes are opaque and sprite sheets have transparent backgrounds.

If replacing a drawing, check the source rectangles in Courtyard.cs, Orcs.cs, Costumes.cs and Yard.cs against the new gutters. Run the published game with `--capture` and inspect the same frames at TV sizes. Lettering is generated separately with Lettering.ps1.

## Generation prompts

### keep.png and stations.png

Based on the supplied courtyard concept. The keep is the empty 16:9 courtyard with bastions at 27% and 73% and the wall foot one third down. The transparent three-column sheet contains kettle, arrow rack, bench; tar vat, well, mine; logs, rally stage, forge; chopping stump, ore boulder, blank nameplate. Each building includes its own stone footing and grass. Keep lettering and recipe indicators separate from the artwork.

### canyon.png and caravan.png

Based on the supplied North Road concept. A high overhead view of a wide sandy track with twin wheel ruts and orange sandstone cliffs. Keep the middle clear of props, characters and lettering. Allow for the vertical camera pan. The transparent sheet has the north-facing wagon on the left, an intact palisade above a splintered one on the right. Keep the tow bar pointing up and the tailgate facing the viewer. Check the source rectangles in NorthRoad.cs with `--capture --campaign`.

### docks.png

Square transparent 3 by 3 sheet of separate hand-painted medieval workshop props, viewed from the front and 30 degrees above. Honey brown wood grain, dark iron studs, dark ink contours, highlights from the upper left. Pallet, open receiving bin, empty barrel; minecart, chopping block, anvil; upright wood axe facing right, pickaxe and stirring paddle. No text or ground shadows. Source rectangles and handle pivots are in Docks.cs and WorkingOrc.cs.

### oil-lift.png

Transparent gate-side oil lift based on the supplied courtyard concept. A timber mast, rope and bronze winch support a tipping iron cauldron above an open receiving box. Docks.cs aligns the box with the oil delivery pad and adds the lettering and stock indicators.

### courtyard.png

Original high quality game environment background. Very wide 16:9 ratio, full bleed, entire screen is a playable medieval fantasy fortress courtyard, viewed from steeply overhead like a hand drawn isometric strategy map, parallel projection, NO horizon. Match the references' fine expressive black India ink contours, angular hand hatching, charcoal wash shadows, subtle paper texture, highly skilled graphic novel landscape drawing, mostly pale warm ivory stone and faded light muted moss greens, blue grey slate, touches of rust red cloth. No pixels. Strict composition required for play: A single STRAIGHT HORIZONTAL crenelated stone wall runs from left edge to right edge at the UPPER QUARTER of image. Wall is low, only 12% of image high, its foot is at 33% from top. The only gate is directly centered in this wall, big closed timber double doors with iron hinges, short red banners to either side. Two squat circular flat-topped crenellated bastions built into this wall at 29% and 71% of image width. Beyond wall in top fifth is open darker blue grey earth battlefield road leading up and out of the frame at top center, fringed by pine trees on far edges. BELOW the wall the entire lower TWO THIRDS of frame is wide open EMPTY pale sunlit creamy parchment cobbled paving, very subtle large irregular diagonal isometric diamond flagstone grid with sparse cracks, scattered small tufts of grass, subtle cast shadows below wall, low contrast loose wash, worn away in centre. Only at the VERY LEFT EDGE, at 74% from top, small cluster of firs and a tiny pile of cut logs for woodcutters. At VERY RIGHT EDGE mirroring it, at 74% from top, small rocky outcrop with tiny dark timber mine entrance. Keep everything else EMPTY so game pieces can be placed later. At the extreme bottom edge a few broken stones, tiny tufts and ivy as natural framing. No other buildings, no characters, no text, no UI, no icons or circles, no watermarks, no game pieces. Delicate line art and subtle limited color watercolor wash.

### cover.png

Widescreen 16:9 full bleed exquisite illustrated fantasy game book cover, WITHOUT any text or lettering. The references are style references for hand drawn ink and wash fantasy environments and little orc workers. Finely hatched pen and ink, lively slightly scratchy black outlines, richly detailed soft watercolor wash, worn ivory paper showing through, pale desaturated blue-grey and sage greens and touches of vermilion and ochre. Whimsical European graphic novel. Strong symmetrical composition designed as a title screen with VERY LARGE BLANK PALE PARCHMENT SPACE in central 44% top to bottom and across the top center two thirds for the title and menu, open sunlit pale ivory sky with very faint clouds. Two chunky expressive orc workers as heroic full figure characters flanking either side in the foreground, in jaunty motion facing inward. At x=15% of image width left a short burly green orc with big pointy ears and white tusks in a steel horned helmet and red tunic, brown leather work apron and heavy boots struggling to carry a gigantic bundle of arrows. At x=85% of image width on right a funny determined teal-green orc worker with tusks and a red bandana wearing steel pauldrons, blue tunic, brown leather belt and boots carrying cut timber over his shoulder, hammer in belt. Feet at 84% from top. On the extreme sides behind them is a detailed medieval stone fortress with pennants flying, timber scaffolds, pines, and distant rolling hills fading into empty cream paper at center, a few wood chips and pieces of tools along the ground at the bottom. The center MUST be empty, light and very pale. No letters, logos, menus, borders, signatures, no pixels, no UI.

### recruits.png

Transparent atlas of isolated front-facing orc heads, with ink contours, expressive features and chartreuse skin for runtime dye. The two generated sheets were packed into six columns of 192 px cells with a 10 px transparent inset. Cells 0–29 are the original roster in reading order; 30–34 are the five additional red-haired starting Grunts. Cell 35 is spare. Keep facial hair, hats, tusks and jewellery in the head drawing; use neutral ivory for white hair and avoid chartreuse accessories.

[RecruitArt.cs](../src/GruntWork.Game/RecruitArt.cs) maps talents to cells, builds and motion. [RecruitSprites.cs](../src/GruntWork.Game/RecruitSprites.cs) uses the same art for portraits and gameplay, with clothes and limbs from the crew sheet. Check the skin mask in [Costumes.cs](../src/GruntWork.Game/Costumes.cs) against blue and teal dyes, especially white beards and gold trim.

### crew.png

Square game asset sheet. EXACTLY 16 separate parts for a cartoon fantasy orc builder character customization game spaced evenly on a 4 column by 4 row grid on transparent background. All facing directly FRONT toward viewer. No touching. Each object fits neatly within its own quarter-width cell. Whimsical and tough, fine black ink outlines with loose short hatching and watercolor wash, graphic novel fantasy art, bold silhouettes designed to read at a small size, no pixel art. No ground, no shadows, no text, no borders. 
First row 4 separate items: 1 a large cheerful fierce bald moss green orc HEAD ONLY with wide pointed ears, huge lower jaw, two ivory tusks, big nose, big expressive bushy dark eyebrows and determined eyes, no hair, no neck. 2 a headless and armless short chunky worker's red TUNIC TORSO with leather shoulder straps, broad belt, big gold buckle, NO arms or legs. 3 a single disembodied muscular green arm with brown wrist cuff and clenched green fist hanging down, red shoulder pauldron. 4 one single chunky brown leather work boot with brass buckle facing slightly right.
Second row 4 separate hats only, no heads, front view, wearable: 1 spiky red mohawk hairstyle. 2 domed iron viking helmet with two large curved ivory horns. 3 knotted red bandana headscarf with tails on left. 4 silly yellow rubber duck hat.
Third row 4 separate hats only, no heads, front view: 1 tall white chef's hat. 2 intimidating dark spiked war helmet with red gemstone and black horns. 3 black top hat with red ribbon. 4 ornate regal gold crown with rubies.
Fourth row four separate accessories: 1 gold armored shoulder pauldron. 2 black leather eyepatch with strap. 3 small golden bull nose ring. 4 wooden archery longbow with taut string.
Distinct items separated by transparent gutters.

### workshop.png

Square sprite atlas of exactly SIXTEEN distinct small illustrated medieval fantasy strategy game objects, equally spaced precisely arranged on a regular four column four row invisible grid, transparent background. One item per cell. Equal size with clear empty gutters. No touching, no cropped items. Beautiful original traditional dip pen black ink contour hand drawing with clear strong silhouettes and highlights, a few short hatches, watercolor washes of warm oak, grey blue steel, cream and bright vermilion, mossy greens, pale ochre. Like storybook tactical RPG miniatures seen from slightly above in 3/4 isometric view, legible at very small sizes. Match supplied fantasy ink sketch references. NO pixels. 
Row one left to right, four detailed workshop stations: 1 stone domed smelting furnace with glowing mouth, iron chimney and bellows. 2 wooden fletcher's workbench laden with upright arrows with red feathers, bow leaning on side. 3 Carpenter's wooden repair bench with big mallet, red toolbox marked with ivory plus. 4 bubbling cast iron oil cauldron over a campfire on a tripod.
Row two four simple isolated resource icons: 1 single chunky log with circular cut face. 2 rough ore rock with bright blue crystals. 3 one shiny light blue steel ingot. 4 bundle of three large long arrows tied in the middle with red cloth and red feathers.
Row three four simple isolated icons: 1 red repair toolbox marked with a bold white plus. 2 single dark glossy purple liquid droplet. 3 black round pot of flaming orange oil. 4 single iron work hammer at a diagonal with brown handle.
Row four four separate enemy game units facing the viewer: 1 squat medieval knight with oversized silver helmet with red plume blue tabard and sword. 2 same squat knight with huge blue shield with gold chevron. 3 snarling armored grey wolf with open jaws and red collar. 4 large wooden wheeled siege battering ram with carved iron ram's head on front.
No ground, no shadows, no text, no frames, no labels, no decorations.

### tools.png

A square 3 by 3 sprite sheet, exactly 9 completely separate isolated inventory icons for an original medieval fantasy game. Match the illustrated workshop assets: black ink outlines, delicate hand crosshatching, watercolor wash on parchment within each object, warm oak wood, silver grey and ochre, highlights on metal, highly legible simple chunky silhouettes. Transparent background. Invisible perfectly regular 3 column by 3 row grid with ONE object centered in each cell. Equal spacing and transparent gutters all around each icon. No text, shadows, borders, background or labels. No pixel art.
Top row: one rugged brown buckled leather backpack, one green orc hand in a strong clenched fist with brown bracer, one winged leather work boot with little ivory wings.
Middle row: one woodcutter's hand axe with handle down-left and blade upper right, one miner's pickaxe with handle down-left and steel head upper right, one wooden ladle dripping purple tar with handle down-left.
Bottom row: one heavy spiky ogre mace with handle down-left and head up right, one massive double bladed red steel war axe with handle down left, one single bright golden-orange stylized ink-drawn tongue of campfire flame with no logs beneath it.

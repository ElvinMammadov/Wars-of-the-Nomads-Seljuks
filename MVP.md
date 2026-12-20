# Wars of the Nomads: Seljuks

## MVP: Before Nishapur

Spring, 1035. The player looks down on a camp in Khorasan. Sheep graze near the river, horses stand at a tether line, and felt yurts mark the households that depend on the player. The question is not “Which button gives the biggest bonus?” It is **“Can I feed these people through winter, and what am I willing to risk for pasture?”**

Build a single-player, landscape strategy game for iOS and Android. The campaign advances in three-month turns. Battles run in real time and return their results to the same campaign. The first chapter ends when gaining a city changes what the camp can do. Baghdad and further periods belong to later chapters.

## What exists today

| Working prototype | Not yet delivered |
|---|---|
| A 3D camp with original yurt, sheep, tether and mounted rider meshes. Inspect a yurt, select the five-rider formation, pan, zoom and give ground orders. | Physical touch and readability sign-off for the valley; richer household activity, polished animation and bringing pasture decisions into the 3D world. |
| Four seasons of grain, herd condition, travel and shortages. Four camp yurts that earn dinars or herd, lower winter rations or raise riders, one per season. | Yurts as buildings in the 3D camp; balancing of the placeholder costs and outputs. |
| A mounted banner contest at Dry Pass, a one-time summer pasture dispute, and one caravan raid a year. Results, plunder and surviving squads carry into the same season. | Device playtest of the linked encounters; a caravan on the field; interruption recovery and weapon-specific animation. |
| A regional map as 3D relief from real elevation and satellite colour, baked per pixel with smooth coastlines and woodland, about 113 regions with a city each, and the borders of 24 realms as of May 1035, each country in its own colour. A prototype capture rule: win a Dry Pass battle to take a region in reach. | Rivers and roads; income from held regions and for the other realms; saving; balancing capture costs and rewards; touch sign-off for pan, zoom and hold. |
| Deterministic rule checks for all 81 seasonal routes, yurts, recruiting and raids (the region-contest checks are written but not yet run); a Unity batch compile; an iPhone 16 build installed and launched; an iPhone 18 Pro simulator build launched. | A signed-off physical touch playtest, Android device verification, Nishapur, save/resume, and a complete chapter build. |

The seasonal panel and formation markers are prototypes for testing rules. **They do not meet the visual acceptance criteria for the MVP.** The regional map and the 3D camp are the first screens built toward them; neither has passed a device playtest.

## Player journey and acceptance checks

### 1. Know the camp before reading a menu

Build one stylized 3D river valley. Use a small coherent asset set: household yurts, a horse tether, a flock, a market stop, pasture and a crossing. Make the yurt and horse line usable before adding more buildings. A player can tap a yurt to inspect household supplies and the tether to select riders. Keep these mobile camp facilities distinct from the fixed buildings in the later city.

**Pass on a phone:** From the opening view, a new player can find the camp, pan to the river, zoom in on a mounted rider, then select a formation and watch it cross the valley. Horses and riders turn and move together, and the selected group remains identifiable without relying on colour alone. Camera gestures must not issue accidental orders. If this scene does not read as a living camp, stop here and improve it before adding territory.

### 2. Make one year of decisions

Start without a city. Compare the market and two pastures. Show the effect on grain and the flock before the player commits. Spring establishes the camp; summer rewards staying or moving for better grazing; autumn shows the coming winter requirement; winter settles rations exactly once. A shortfall weakens the flock rather than breaking progression. The camp grows by raising yurts that work on their own each season; the player does not trade by hand. Coin is counted in dinars.

**Pass:** Finish the year by two different routes. Switching a preview spends nothing. The camp moves to the chosen site and the receipt explains the result. The destination on the map, the forecast and the final stores agree after every turn.

### 3. Play a battle with a campaign consequence

One fictional pasture dispute is enough. Pay for access, leave for another site, or contest the pasture. On the battlefield, select visible mounted formations, issue ground orders, pause and withdraw. Make movement, engagement and loss of morale legible at the normal camera distance. Limit the first encounter to a few formations: recognizable riders and reliable touch orders matter more than the displayed army count.

**Pass:** The player can select a second formation while the first follows its order. Victory changes grazing access; defeat or withdrawal leaves another route. Survivors return to the campaign. Combat does not consume a second season, charge twice, or replay the reward after resume.

### 4. Gain an existing city

Use an explicit narrative jump from the 1035 playable year to Nishapur in 1038. The city is already inhabited. Show its gate, market and homes; give its notables a voice in the player's entry. Offer one investment: repair the market for income, or fund a garrison so the mobile camp is free to leave. Show the cost and completion time before confirmation.

**Pass:** After one more city turn, the player can point to what changed, explain its value, and still find and move the camp. Finish with a short chapter recap that also lists any regions the following has taken. The player may take regions by the rule in step 5, but the chapter does not promise a conquest of the whole map.

### 5. Take a region

From the regional map, open the menu of a city within a march of the camp or of land already held and choose **Contest this region**. Show the cost (grain and the one march a season) and why it is unavailable when it is. A battle at Dry Pass decides it. Victory joins the region to the following, repaints it in the Seljuk colour and gives the city its own local account; defeat costs the lost squads and the grain and leaves the region foreign.

**Pass:** Take one region and lose one fight. The map shows the new owner at once, the grain and squads match the receipt, a second march in the same season is refused with a reason, and a pending pasture dispute blocks marching. Close and reopen mid-battle without duplicating or losing the result. Saving taken regions is required before the mobile release candidate. Other realms do not act on their own in this MVP.

## Build order

| Milestone | Evidence required to move on |
|---|---|
| **Next: camp + mounted formation** | One real-device recording: pan past yurts, inspect a household, select riders at the tether, order them across the valley. No campaign expansion needed for this test. |
| **Seasonal map + pasture encounter** | The same terrain supports an economic choice and a dispute. Play both a peaceful route and a battle route; return to the correct season with the expected stores and access. |
| **Nishapur + interruption recovery** | Complete both investment branches. Close and reopen after a turn, after combat, and during an unfinished encounter without losing or duplicating outcomes. |
| **Mobile release candidate** | Install a test build on a named iPhone and Android phone. Record device, OS and build; check touch, safe areas, camera, readability and frame pacing in the busiest scene. Have a new player finish unaided and explain one choice they would change. |

Existing work: [setup #2](https://github.com/ElvinMammadov/Wars-of-the-Nomads-Seljuks/issues/2), [history #3](https://github.com/ElvinMammadov/Wars-of-the-Nomads-Seljuks/issues/3), [first turn #1](https://github.com/ElvinMammadov/Wars-of-the-Nomads-Seljuks/issues/1), [seasons #4](https://github.com/ElvinMammadov/Wars-of-the-Nomads-Seljuks/issues/4), [practice battle #5](https://github.com/ElvinMammadov/Wars-of-the-Nomads-Seljuks/issues/5), [linked encounter #6](https://github.com/ElvinMammadov/Wars-of-the-Nomads-Seljuks/issues/6), [city #7](https://github.com/ElvinMammadov/Wars-of-the-Nomads-Seljuks/issues/7), [saves #8](https://github.com/ElvinMammadov/Wars-of-the-Nomads-Seljuks/issues/8), [visuals #9](https://github.com/ElvinMammadov/Wars-of-the-Nomads-Seljuks/issues/9), [playtest #10](https://github.com/ElvinMammadov/Wars-of-the-Nomads-Seljuks/issues/10). The 3D scene is the next design gate; passing the marker-based battle tests does not pass it.

## History, art and limits

Anchor the opening in the Seljuk leaders’ search for pasture in 1035. Distinguish the reported entries into Nishapur in 1038 from the change in provincial power at Dandanqan in 1040. The player’s household, the dispute, prices and quarterly turns are inventions for play. See [Peacock on the early Seljuks](https://doi.org/10.1515/9780748638277-007) and [Iranica on Dandanqan](https://www.iranicaonline.org/articles/dandanqan/). Record place, date, uncertainty and usage rights for art references. A later court image is not a uniform for an ordinary rider in 1035.

Use original or cleared assets, with matching scale, lighting and animation. Get approval before buying a pack. The regional map shows the lands from Baghdad to Bukhara for orientation; the playable chapter stays in Khorasan. Out of scope: multiplayer, real-time construction timers, other realms that act on their own, take regions from the player or from each other, or form alliances, later dynasties, siege simulation, thousands of independently simulated soldiers, monetization and public store launch.

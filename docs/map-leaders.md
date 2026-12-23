# Leaders on the regional map

A leader is a person, not a place. Places are pins (a city icon with a cream caption, the camp with a teal one); a leader must never be read as one, and must never hide or crowd one. The code is `MapLeaders.cs` and the leader methods in `RealmMap.cs`; who the leaders are is in [seljuk-dynasty-and-leaders.md](seljuk-dynasty-and-leaders.md).

## Look and placement

1. **Look different from places.** A leader is a small mounted figure with a warm-brown name tag edged in gold. Pins use cream or teal captions, so the two never share a style. The figure has no base; a thin gold ring appears under it only while it is selected.
2. **Small at the normal view.** A figure keeps a steady size on screen at every zoom, small enough not to crowd the pins. It is shown larger only while its details are open.
3. **Stand beside a place, never on it.** A leader's anchor is a city, the camp or a point on the land, but the figure is set off from the anchor. Its box (figure plus name tag) may not overlap any pin that is showing.
4. **Search for room in a fixed order.** Try eight directions at three distances, nearest first. Keep the previous spot while it is still clear, so a leader does not jump as the map pans or zooms. If no spot is clear, use the farthest one.
5. **Pins win.** Pins never move or hide for a leader. If a minor city appears at a zoom level where it would sit on a leader, the leader moves on the next frame.
6. **Leaders do not overlap each other.** They are placed in list order, so earlier (senior) leaders keep the nearest spots and later ones fan out.
7. **Where they are.** By place name (the camp's name follows the camp when it moves) or by longitude and latitude. If the place is unknown the leader is hidden.

## Touch

8. **Tap selects.** A short tap on a leader selects them: the tag turns red and reads "tap a place to send", and the gold ring shows. Tapping the leader again, or an empty part of the map, deselects.
9. **Tap a place to send them.** With a leader selected, a tap on any pin (a city or the camp) sets that place as their location. They ride there at a steady pace, facing the way they travel and using the gallop animation, then stand beside the place. Sending costs nothing yet.
10. **Hold opens details.** Holding a leader for half a second centres the map on them, zooms in, shows them larger and opens a card with their facts. Moving the finger more than a few points cancels the hold, so the map can still be panned from a leader. **Close** puts the figure back at its normal size.
11. **Taps go to places otherwise.** The figure and its tag are the only parts that take a leader's tap; a place's tap and long-press menu work as before, and a pinch or a drag anywhere else pans and zooms. While a place menu is open, leaders ignore touch.

## Limits

- Overlap is tested on screen rectangles, not exact outlines, so a figure may sit a little further from a pin than it needs to.
- Realm names (the faint letter-spaced labels) are not obstacles; leaders are drawn over them.
- A leader's location is not saved, so it resets when the app restarts. Sending a leader is free and unrestricted, unlike the camp's marches; costs and reach need a decision.
- A leader can only be sent to a pin, not to a bare point on the land.
- Only one leader exists so far, so the rules for several leaders (3, 4 and 6) are written but untested.

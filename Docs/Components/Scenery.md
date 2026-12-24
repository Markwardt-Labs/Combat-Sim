# Scenery

How the arena is shown. The fight only knows the arena as a height field and a list of solid props; everything here is built from that and from the seed.

## Building without a stall

A client that stops for seconds stops talking to its host, which then drops it, so the arena is never built in one frame. `ArenaView` shows the weather at once, works out the ground mesh and the ground painting on another thread (`TerrainShape`, `GroundPainter`), and then puts up everything else over the following frames, a part in each. That thread handles plain numbers only (`TerrainSurface`) and the mesh and the picture are made from them on the main thread: an engine object in use on another thread crashes the game when the player quits in that moment. `ArenaView.IsReady` tells the interface when the loading screen may go.

## Props and decoration

Every solid `Prop` of the arena gets the model that fits its kind and size, sunk so that its top is where the fight has it, whatever the ground does underneath. Some models stand for several props: a gate for its two posts, the hall of the shrine for its columns. A prop without a model is shown as a plain block rather than not at all, so that nothing solid is ever invisible.

What stops nobody (torches and banners on walls, rubble, stepping stones, prayer flags, hanging lanterns) is a `Decor` of the arena and is shown the same way. Ways and yards are shared with the fight too (`ArenaBuilder.Lanes`, `ArenaBuilder.Yards`), so that the paths painted on the ground are exactly where no tree was scattered.

## Vegetation

`Vegetation` plants the trees of the arena's props and scatters what nobody collides with: grass, ferns and shrubs in patches by a slow noise, stones, stumps, and the woods on the hills outside the arena. Scattering reads the ground painting, so nothing grows on paving or on a path, and a grid of the props keeps it off what is built.

## Weather and light

`Atmosphere` holds the overcast sky, a dim sun with long soft shadows, a second light from above without shadows for what seeps through the crowns, fog that thickens with distance and in the hollows, the rain with its splashes, and the grading of the picture. It follows the camera, so the rain is always where the player looks. The graphics quality decides how much of this is on.

Fires (`Fire`) are a card of flame that turns to the camera, sparks, and a light that flickers; only the braziers throw shadows, and only of solid scenery.

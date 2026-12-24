# Interface

Everything in `Source/Interface/` is built in code, without scenes, on the canvas above the 3D picture. The layout is made for 1600x900 and stretched with the window, so a screen is never smaller than that in its own units and nothing has to be laid out twice.

## Look

`UiKit` holds the palette, the fonts and the one `Theme` every screen uses, and shortcuts for building rows, panels and fields out of them. Cinzel sets headings and Alegreya Sans everything else, with lining figures switched on so that numbers that change keep their height.

A window smaller than the layout scales everything down, and a line one unit wide then falls between two pixels in places and is lost. So the theme draws its boxes with `FrameBox` and the painter its frames with `UiPainter.Hair`, which make every thin line a whole number of screen pixels wide, and the theme has everything drawn anew when the window changes its size.

Pictures are not files. `UiIcons` paints the small textures the theme needs, `GlyphBook` holds every sign as strokes in a unit square, and `UiPainter` draws the gauges, plates, sweeps and shades of the parts that paint themselves. The sign of a move is picked from what the move does, so new content needs no drawing.

## Menus

`MainMenu` and `PauseMenu` are the same thing over different pictures: a list of `NavButton` entries, and a `PageSheet` that shows one `MenuPage` at a time with its heading and the way back. The fighter, the settings and the controls are the same pages in both. Backing out (`ui_cancel`) always goes one step: out of a `MenuDialog`, out of a page, out of the pause menu. A page gives the keyboard to its `Entry` when it opens and a dialog keeps it until it closes, which is what makes a gamepad enough. The keys named at the foot of a menu (`HintBar`) follow whatever the player last used, keyboard or gamepad.

A page keeps what is chosen on it in the settings at once (`ISettingsStore`), so there is nothing to apply or discard. `Main` reports a game that could not be started through `MainMenu.Notify`, which leaves the player on the page the attempt was made from, and hands the reason a game ended to the next menu, which opens with it.

The picture behind the main menu is the valley itself. `MenuBackdrop` builds an `Arena` and shows it through `ArenaView` from a camera that drifts between landmarks, and `MenuShade` hides it until it stands and darkens the side the words are on. The menu does not begin the picture in its first half second, so that a menu that is skipped at once need not pay for it.

`FighterPreview` renders the chosen fighter in a viewport with a world of its own, at the size of the window rather than of the layout, and only while it is visible.

## Loading

`GameScreen` keeps a `LoadingScreen` over everything until the client has an arena, `ArenaView.IsReady` holds and the first snapshot has arrived, and for a second at least so that it never just flashes by. Input is held back for that long, and Esc turns back to the menu. The fighter is in the game from the moment the host accepts it, but its protection after arriving only begins to run out with its first input, which the cover holds back.

## Screen display

`Hud` owns one `HudPart` for each thing on the screen and hands every frame to them through `HudMoment`: the fighters as shown, the player's predicted state and tick, the target, and what all parts need worked out once, such as the health every fighter had a moment ago and the name of the key an action is on. A part covers the whole screen, lets the mouse through, moves its own animations on in `Advance` and draws itself anew every frame. A gauge shows a loss as a pale piece that holds for a moment and then drains (`GaugeTrail`). The pictures of keys follow whatever the player last used, keyboard or gamepad.

The fight reports what happened in words by its kind: a death with its killer and victim (`Hud.ReportDeath`) makes an entry in the list of kills, and what someone said (`Hud.Say`) or a coming and going (`Hud.Tell`) goes to the lines above the gauges. Whether the player took part in a kill comes from the fighters of the event, not from their names, which two players may share.

The display is hidden while the pause menu is open, since it would show through it.

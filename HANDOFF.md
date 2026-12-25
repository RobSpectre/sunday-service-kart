# Paintball Party development notes

The `kid-friendly` branch starts at `fd61962`. Keep its player archives, settings and distribution separate from the original game. The Unity product name is Sunday Service Kart Paintball and the standalone identifier is `com.sundayservice.kart.paintball`. The paintball packages launch directly without the original game's updater.

The standalone HTML and generated Unity imports are ignored by Git. When switching editions in one checkout, run `npm run build` and `npm run unity:prepare` on the destination branch before playing or building from source. Separate worktrees keep each edition's generated files independent.

## Shared art

- The six original driver IDs stay at 0–5. Callan, Gavin, Brian and Nolan occupy 6–9 in photo order. The reference photo is private and is not required to build the game.
- Edit outfits in `costumes.js`. The models feed both the browser and the Unity export. Run `npm run unity:prepare` before rebuilding Unity. Commit driver portrait changes in `UnityClient/Assets/Resources/UI` since the browser also uses them.
- The browser assigns a kart to each driver. The desktop version lets every driver choose any kart. In the Unity garage the starter choices are in `Selection.cs`.

## Races

- In the browser, `main.js` handles the picker and local setup, `race.js` runs the race and `paintballs.js` handles splashes and boosts. Use the checks in the [browser guide](README.md).
- On desktop, `SimRace.cs` advances at 60 Hz. `SimRounds.cs` handles paint trajectories and tags. `RacePaint.cs` draws the result for each camera. See the [desktop guide](UnityClient/README.md) for build and test commands.
- Both games use six karts, one lap and a 0.45 second paint cooldown. A tag helps the painter. Keep it free of damage, lost turns or eliminations.
- The original recordings, unused item art and retired browser modules stay outside the playable builds. Unity excludes `LegacyAudio` and `LegacyArt` because both are outside `Assets`. The browser loads only the local game and its sound effects. The original online service and installers are outside the Paintball Party release process.

## The Clubhouse

- Browser menus use `localCups` for 14 tracks with stable route IDs 0–11, 20 and 21. The desktop export uses `localDesktopCups` for all 22. Cloud Carnival is the default. Regenerate the two bonus course pictures with `node tools/cloud-carnival-card.mjs` and `node tools/pumpkin-parade-card.mjs`.
- `block-party.js` and `SimParty.cs` place six activities on clear intervals, using the shared routes and pad positions. A build code records the activities in order. Classic laps omit the stations. Lap records include the layout, while each star book entry takes the maximum across layouts and individual local racers.
- `party-profile.js` and `PartyProfile.cs` store steering help by seat and buddies by driver. Keep auto gas working independently from steering help. Shared celebration timing lives in `VictoryMoves.json`.
- The Paintball Party GitHub workflow tests the web game and saves a downloadable offline archive. It has read-only repository access. Publishing to Pages and signing installers are separate workflows.

## Sharing one controller

`turns.js` and `TakeTurns.cs` run independent solo laps with the same course and CPU pace choices for each family member. Seat numbers refer to the person playing, even though only one controller slot is active. Finishing a lap advances the round. A restart gives the same player another try. Turn results are kept in memory and discarded when the family returns to the menu.

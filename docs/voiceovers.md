# Offline Suno voiceovers

[The recording sheet](voiceovers.csv) covers 33 takes for 25 game clips. Each row gives the spoken line, role, filename stem, start time within the assembled clip and maximum take length in milliseconds. The importer reads this sheet directly. It runs locally and requires Python 3.8+ and FFmpeg with libmp3lame. It has no Suno connection.

## Record and review

Export each approved voice-only take to one directory as `<stem>.wav`, `<stem>.flac` or `<stem>.mp3`. Prefer lossless exports. Trim the lead-in close to the first consonant and keep the entire release inside `max_ms`. Each file begins at its own first word. The importer adds the offsets in `start_ms`.

A starting direction for individual takes is “Speak only the supplied line, once. Dry close microphone, crisp natural speech, no singing, music, effects or extra words.” Add the role and delivery for the line.

- Give the narrator a measured introduction. Pronounce “presents” as a verb. Let the host build energy on “Sunday” and “Service”. Export the host and crowd shouting “Kart!” together in one take.
- Use one brisk, wry voice for Carry. Give the four fans distinct voices and play the complaints for laughs.
- Keep the rally leaders clear above the crowd. Use a group take for each reply and two independent shouts for the picket.

Listen to each take before import. Check the exact words, vocal consistency, timing and absence of musical bleed. The tool checks audio and timing. It cannot verify the performance or transcribe the words.

## Preview and install

From the repository root, validate a single complete cue, validate the full set, then install the approved batch. Repeat `--only` to select multiple cues for either operation.

```sh
python3 tools/import-voiceovers.py /path/to/takes --only call
python3 tools/import-voiceovers.py /path/to/takes
python3 tools/import-voiceovers.py /path/to/takes --apply
```

All requested clips are rendered and decoded in temporary storage before installation. Missing, ambiguous, unreadable, very short, quiet or overlong takes fail validation. The tool checks for duplicate Carry outputs and leaves Unity metadata in place. Each replacement is atomic. Keep a clean copy of the previous clips before applying a batch.

The `resource` column is relative to `UnityClient/Assets/Resources`. The ten `Ported/` MP3s also update the matching browser paths at the repository root, so `tools/unity-routes.mjs` can refresh those mirrors later. Opening WAVs are stereo, other voices mono. Music and the opening sound effects remain untouched.

## Timing and checks

- The browser title plays for 2.12 seconds inside the 2.18-second reveal window. Carry's lines fit the 2.1-second caption in `temperance.js`.
- The Unity credits and call retain the 4.50- and 3.20-second timelines from `tools/unity-title-call.py`. The title lands on “Kart!” at 1.46 seconds.
- The two-beat chants follow `tools/unity-picket.py`. The other rally calls use fixed lead windows with at least 100 ms before the response, based on `tools/unity-rally.py`. The 3.2-second limits for these exchanges and the fans in `tools/unity-hecklers.py` are editorial targets.

Run `python3 tools/voiceovers-test.py` for a smoke test using temporary copies of the existing speech. After a real install, run `node temperance.test.mjs` and listen in both builds. Check that the credits, title impact and captions line up and that the crowd remains audible over an engine.

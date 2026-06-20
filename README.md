Important Features:

**BPM**: Reliably change the BPM to anything you'd like.
**Time Signature**: Reliably change the time signature to anything between 1/1 and 32/32.
**Rhythm Mode**: Toggle between Normal, Triplets and Swing for ease of customizability.
**Swing Amount**: How much swing is applied to the chorus. Recommended to use between the integers of 0-100%.
**Start Position on Timeline**: Where you want the chorus to appear when generated. Can be measured in eighth, fourth, half, and whole notes.

HOW THIS WORKS
----------------
IMPORTANT: Before using this script, pre-organize your chorus,
especially if you use a plucking method. The script is NOT able
to reliably keep the pluck sound. Render it all as an mp4, then
open that mp4 and chop up the chorus again so that it is organized.
It is recommended to use 1 as your first chorus sample and 2 as
your second chorus sample to make things easier. It would also be
recommended to use 3 for the third epicness chorus sample.

If you would like to use 32nd notes BEYOND the beginning of one
sample, they will require a different audio clip than the one
previously specified, along with a different number. An example
of this notation would be:
  "1+4+4+4+_-1+4+4+4+332+5+5+5+1_1+4+4+4+11"

1. Place your numbered clips anywhere on the timeline, then rename
   each one's ACTIVE TAKE (on the VIDEO event) to "1", "2", "3"...
   up to "10" (double-click the take name label on the event).
   Only clip numbers actually used in your pattern need to exist.
   You only rename the video event -- the script automatically finds
   its linked audio event(s) for you, keeping them grouped together
   in the copies it places, with each clip's original fade-in/
   fade-out length and curve preserved exactly.

2. Turn OFF "Quantize to Frames" (Options menu) before running, for
   sample-accurate sync instead of frame-snapped timing.

PATTERN NOTATION
----------------
Each token = <digit 1-10 or _><optional suffix><optional <><optional ~><optional (N%)>
  1-10 = play clip with that take name for this slot
  _    = rest (silence) for this slot
Suffix sets the note length for that token only:
  --     = 4th note    1--  (or _--)
  -      = 8th note    1-   (or _-)
  (none) = 16th note   1    (or _)
  +      = 32nd note   1+   (or _+)
  ++     = 64th note   1++  (or _++)
Triplet mode (Rhythm mode dropdown = "Triplets"): all notes become 2/3 their
  normal duration; 3 notes fill the space of 2 normal notes. Time signature stays the same.
Swing (Rhythm mode dropdown = "Swing", plus the Swing amount % box): shifts every
  other 16th note later. At 0% notes are straight (equal 16ths). At 100% the first
  16th of each pair is a dotted-8th and the second is a 32nd (75/25 split). Matches
  FL Studio swing behavior. Total time per 8th-note pair is always preserved.
  32nd and 64th notes are handled correctly: they accumulate fractional grid
  progress, so two 32nds span the same time as one swung 16th, and crossing
  a slot boundary is interpolated proportionally.
Vibrato (~) -- applies [Sys] Vibrato 2 to the audio:
  1~     = clip 1, 16th note, with vibrato
  1--~   = clip 1, 4th note, with vibrato
Opacity/loudness (0-100%, default 100%):
  1(25%)   = clip 1, 16th note, 25% volume/opacity
  1~(50%)  = clip 1, 16th note, vibrato, 50% volume/opacity

Example: "1-1-2++2++1" = clip1(8th), clip1(8th), clip2(64th), clip2(64th), clip1(16th)

REVERSE PATTERN
----------------
Click "Reverse pattern" below the pattern box to flip the token order
(a staple Sparta remix technique). Each token's own suffix/vibrato/
opacity travels with it -- only the ORDER of notes is reversed, not
their individual notation.

RANDOM GENERATOR (separate tab)
----------------
Builds a pattern out of independent 4-beat phrases (matching the
classic chorus structure, e.g. "11_11_111_1_1_11" is one 4-beat
phrase). Check which clip numbers are allowed in the pool, set how
many phrases to generate, and tune four sliders:
  Note length bias: 0% favors 16th notes (classic style), 100% favors
    8th notes. (4th notes are excluded entirely.)
  Rest density: chance (0-50%) that any given slot is a silent rest.
    Rests are always 16th or 32nd notes (never 8th), and consecutive
    rests are capped at one 16th note's worth, so the chorus never
    has a large silent gap no matter how this is set.
  Vibrato chance / Opacity change chance (0-20% each): rare random
    flourishes sprinkled onto live notes -- vibrato (~) and/or a
    fixed 50%/75% opacity dip. Both are independent per note and
    deliberately capped low so they read as occasional accents, not
    a constant effect. Never applied to rests, and never applied to
    the lead-in note (the "1" before a 4-burst, or "2" before a
    5-burst) -- only the burst notes themselves are eligible.

Clip choice also isn't independently randomized note-to-note: gathered
from how the built-in presets actually behave (each one sticks to one
clip for a stretch before switching, rather than scattering clips
note-by-note), the generator has a 65% chance to reuse the last-played
clip on each new pick, giving results the same "blocky" feel.
GUARANTEES the generator always enforces, regardless of slider settings:
  - The same clip number never plays more than 4 consecutive 16th
    notes in a row, whether from one repeat-run move or several
    independent picks happening to land on the same clip back to back.
  - Clip numbers 4 and 5 ONLY ever appear as 32nd notes (via their
    lead-in stutter burst) -- never as an 8th, 16th, 4th, or 64th
    note, and never as a plain single note.

To keep results sounding rhythmic instead of arbitrarily random, each
phrase is built from a few real chorus-writing idioms rather than
independent per-note rolls:
  Repeat runs: the same clip repeated 2-4x as 16th notes ("111",
    "3333") -- a moderate boost over what pure chance would produce.
  Alternating bursts (any clip): "X+_+X+_+" (1 eighth note) or
    "X+_+X+_+X+_+X+_+" (1 quarter note), open to any clip in the pool.
  4/5 stutter burst: "1+4+4+4+" or "2+5+5+5+" -- a 3-note 32nd burst
    of clip 4 or 5, always preceded by a lead-in note of clip 1 (for
    a clip-4 burst) or clip 2 (for clip 5). Exclusive to 4/5; no other
    clip uses this exact lead-in shape, and 4/5 never appear any
    other way.
Click Generate to preview, then "Use this pattern" to send it to
the Settings tab.

SAVED PRESETS
----------------
Click "Save as..." next to the Pattern preset dropdown to save your
current pattern + BPM + time signature + rhythm mode under a name of
your choosing. Saved presets show up in the dropdown below a
"---- Saved presets ----" divider, and selecting one restores ALL of
those fields, not just the pattern. They are stored in a text file
next to this script (SpartaChorusBuilder.presets.txt), so they stick
around between VEGAS sessions. Saving under a name that already
exists asks before overwriting it.

Select a saved preset and click "Delete preset" to remove it for good
(asks for confirmation first). Built-in presets can't be deleted.

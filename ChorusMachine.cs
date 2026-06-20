/**
Created by Priscilla Duvall, 2026©
 */

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class EntryPoint
{
    private const int MaxClips = 10;

    // Suffixes: -- = 4th, - = 8th, (none) = 16th, + = 32nd, ++ = 64th
    // Subdivision = how many of that note per whole note (4/4 bar = 16 sixteenth notes, etc.)
    // We keep subdivision as the divisor relative to a quarter note:
    //   4th = 1 beat, 8th = 2 subdivisions, 16th = 4, 32nd = 8, 64th = 16
    // NoteSeconds uses: secondsPerBeat / (subdivision / 4.0)
    // So: subdivision value = (note_denom / 4)
    //   4th  -> subdivision = 4
    //   8th  -> subdivision = 8
    //   16th -> subdivision = 16
    //   32nd -> subdivision = 32
    //   64th -> subdivision = 64

    private static readonly string InstructionsText =
        "HOW THIS WORKS\r\n" +
        "----------------\r\n" +
        "IMPORTANT: Before using this script, pre-organize your chorus,\r\n" +
        "especially if you use a plucking method. The script is NOT able\r\n" +
        "to reliably keep the pluck sound. Render it all as an mp4, then\r\n" +
        "open that mp4 and chop up the chorus again so that it is organized.\r\n" +
        "It is recommended to use 1 as your first chorus sample and 2 as\r\n" +
        "your second chorus sample to make things easier. It would also be\r\n" +
        "recommended to use 3 for the third epicness chorus sample.\r\n" +
        "\r\n" +
        "If you would like to use 32nd notes BEYOND the beginning of one\r\n" +
        "sample, they will require a different audio clip than the one\r\n" +
        "previously specified, along with a different number. An example\r\n" +
        "of this notation would be:\r\n" +
        "  \"1+4+4+4+_-1+4+4+4+332+5+5+5+1_1+4+4+4+11\"\r\n" +
        "\r\n" +
        "1. Place your numbered clips anywhere on the timeline, then rename\r\n" +
        "   each one's ACTIVE TAKE (on the VIDEO event) to \"1\", \"2\", \"3\"...\r\n" +
        "   up to \"10\" (double-click the take name label on the event).\r\n" +
        "   Only clip numbers actually used in your pattern need to exist.\r\n" +
        "   You only rename the video event -- the script automatically finds\r\n" +
        "   its linked audio event(s) for you, keeping them grouped together\r\n" +
        "   in the copies it places, with each clip's original fade-in/\r\n" +
        "   fade-out length and curve preserved exactly.\r\n" +
        "\r\n" +
        "2. Turn OFF \"Quantize to Frames\" (Options menu) before running, for\r\n" +
        "   sample-accurate sync instead of frame-snapped timing.\r\n" +
        "\r\n" +
        "PATTERN NOTATION\r\n" +
        "----------------\r\n" +
        "Each token = <digit 1-10 or _><optional suffix><optional <><optional ~><optional (N%)>\r\n" +
        "  1-10 = play clip with that take name for this slot\r\n" +
        "  _    = rest (silence) for this slot\r\n" +
        "Suffix sets the note length for that token only:\r\n" +
        "  --     = 4th note    1--  (or _--)\r\n" +
        "  -      = 8th note    1-   (or _-)\r\n" +
        "  (none) = 16th note   1    (or _)\r\n" +
        "  +      = 32nd note   1+   (or _+)\r\n" +
        "  ++     = 64th note   1++  (or _++)\r\n" +
        "Triplet mode (Rhythm mode dropdown = \"Triplets\"): all notes become 2/3 their\r\n" +
        "  normal duration; 3 notes fill the space of 2 normal notes. Time signature stays the same.\r\n" +
        "Swing (Rhythm mode dropdown = \"Swing\", plus the Swing amount % box): shifts every\r\n" +
        "  other 16th note later. At 0% notes are straight (equal 16ths). At 100% the first\r\n" +
        "  16th of each pair is a dotted-8th and the second is a 32nd (75/25 split). Matches\r\n" +
        "  FL Studio swing behavior. Total time per 8th-note pair is always preserved.\r\n" +
        "  32nd and 64th notes are handled correctly: they accumulate fractional grid\r\n" +
        "  progress, so two 32nds span the same time as one swung 16th, and crossing\r\n" +
        "  a slot boundary is interpolated proportionally.\r\n" +
        "Vibrato (~) -- applies [Sys] Vibrato 2 to the audio:\r\n" +
        "  1~     = clip 1, 16th note, with vibrato\r\n" +
        "  1--~   = clip 1, 4th note, with vibrato\r\n" +
        "Opacity/loudness (0-100%, default 100%):\r\n" +
        "  1(25%)   = clip 1, 16th note, 25% volume/opacity\r\n" +
        "  1~(50%)  = clip 1, 16th note, vibrato, 50% volume/opacity\r\n" +
        "\r\n" +
        "Example: \"1-1-2++2++1\" = clip1(8th), clip1(8th), clip2(64th), clip2(64th), clip1(16th)\r\n" +
        "\r\n" +
        "REVERSE PATTERN\r\n" +
        "----------------\r\n" +
        "Click \"Reverse pattern\" below the pattern box to flip the token order\r\n" +
        "(a staple Sparta remix technique). Each token's own suffix/vibrato/\r\n" +
        "opacity travels with it -- only the ORDER of notes is reversed, not\r\n" +
        "their individual notation.\r\n" +
        "\r\n" +
        "RANDOM GENERATOR (separate tab)\r\n" +
        "----------------\r\n" +
        "Builds a pattern out of independent 4-beat phrases (matching the\r\n" +
        "classic chorus structure, e.g. \"11_11_111_1_1_11\" is one 4-beat\r\n" +
        "phrase). Check which clip numbers are allowed in the pool, set how\r\n" +
        "many phrases to generate, and tune four sliders:\r\n" +
        "  Note length bias: 0% favors 16th notes (classic style), 100% favors\r\n" +
        "    8th notes. (4th notes are excluded entirely.)\r\n" +
        "  Rest density: chance (0-50%) that any given slot is a silent rest.\r\n" +
        "    Rests are always 16th or 32nd notes (never 8th), and consecutive\r\n" +
        "    rests are capped at one 16th note's worth, so the chorus never\r\n" +
        "    has a large silent gap no matter how this is set.\r\n" +
        "  Vibrato chance / Opacity change chance (0-20% each): rare random\r\n" +
        "    flourishes sprinkled onto live notes -- vibrato (~) and/or a\r\n" +
        "    fixed 50%/75% opacity dip. Both are independent per note and\r\n" +
        "    deliberately capped low so they read as occasional accents, not\r\n" +
        "    a constant effect. Never applied to rests, and never applied to\r\n" +
        "    the lead-in note (the \"1\" before a 4-burst, or \"2\" before a\r\n" +
        "    5-burst) -- only the burst notes themselves are eligible.\r\n" +
        "\r\n" +
        "Clip choice also isn't independently randomized note-to-note: gathered\r\n" +
        "from how the built-in presets actually behave (each one sticks to one\r\n" +
        "clip for a stretch before switching, rather than scattering clips\r\n" +
        "note-by-note), the generator has a 65% chance to reuse the last-played\r\n" +
        "clip on each new pick, giving results the same \"blocky\" feel.\r\n" +
        "GUARANTEES the generator always enforces, regardless of slider settings:\r\n" +
        "  - The same clip number never plays more than 4 consecutive 16th\r\n" +
        "    notes in a row, whether from one repeat-run move or several\r\n" +
        "    independent picks happening to land on the same clip back to back.\r\n" +
        "  - Clip numbers 4 and 5 ONLY ever appear as 32nd notes (via their\r\n" +
        "    lead-in stutter burst) -- never as an 8th, 16th, 4th, or 64th\r\n" +
        "    note, and never as a plain single note.\r\n" +
        "\r\n" +
        "To keep results sounding rhythmic instead of arbitrarily random, each\r\n" +
        "phrase is built from a few real chorus-writing idioms rather than\r\n" +
        "independent per-note rolls:\r\n" +
        "  Repeat runs: the same clip repeated 2-4x as 16th notes (\"111\",\r\n" +
        "    \"3333\") -- a moderate boost over what pure chance would produce.\r\n" +
        "  Alternating bursts (any clip): \"X+_+X+_+\" (1 eighth note) or\r\n" +
        "    \"X+_+X+_+X+_+X+_+\" (1 quarter note), open to any clip in the pool.\r\n" +
        "  4/5 stutter burst: \"1+4+4+4+\" or \"2+5+5+5+\" -- a 3-note 32nd burst\r\n" +
        "    of clip 4 or 5, always preceded by a lead-in note of clip 1 (for\r\n" +
        "    a clip-4 burst) or clip 2 (for clip 5). Exclusive to 4/5; no other\r\n" +
        "    clip uses this exact lead-in shape, and 4/5 never appear any\r\n" +
        "    other way.\r\n" +
        "Click Generate to preview, then \"Use this pattern\" to send it to\r\n" +
        "the Settings tab.\r\n" +
        "\r\n" +
        "SAVED PRESETS\r\n" +
        "----------------\r\n" +
        "Click \"Save as...\" next to the Pattern preset dropdown to save your\r\n" +
        "current pattern + BPM + time signature + rhythm mode under a name of\r\n" +
        "your choosing. Saved presets show up in the dropdown below a\r\n" +
        "\"---- Saved presets ----\" divider, and selecting one restores ALL of\r\n" +
        "those fields, not just the pattern. They are stored in a text file\r\n" +
        "next to this script (SpartaChorusBuilder.presets.txt), so they stick\r\n" +
        "around between VEGAS sessions. Saving under a name that already\r\n" +
        "exists asks before overwriting it.\r\n" +
        "\r\n" +
        "Select a saved preset and click \"Delete preset\" to remove it for good\r\n" +
        "(asks for confirmation first). Built-in presets can't be deleted.\r\n" +
        "\r\n" +
        "AUTO-SAVED LAST SESSION\r\n" +
        "----------------\r\n" +
        "Separately from named presets, this dialog automatically remembers\r\n" +
        "whatever was in the fields when you last closed it (Build Chorus OR\r\n" +
        "Cancel), and restores it automatically next time you open the dialog.\r\n" +
        "Stored in its own file (SpartaChorusBuilder.lastsession.txt) -- it\r\n" +
        "never shows up in the preset dropdown.\r\n" +
        "\r\n" ;
   private static readonly string[] PresetPatternNames = new string[]
    {
        "(Custom -- type your own below)",
        "Basic Intro Chorus",
        "Basic Chorus",
        "Reversed Basic Chorus",
        "Basic Triplet Chorus",
        "Buildup Chorus",
        "Epicness Chorus",
        "Epicness Chorus Accompaniment",
        "Commonly Used Freestyle 1",
        "Commonly Used Freestyle 2",
        "Commonly Used Freestyle 3",
        "Custom Freestyle 1",
        "Custom Freestyle 2",
        "Custom Freestyle 3",
        "Custom Freestyle 4",
        "Custom Freestyle 5",
    };

    private static readonly Dictionary<string, string> PresetPatterns = new Dictionary<string, string>
    {
        { "Basic Intro Chorus", "1--_--3--_--2--2--2-2-1111" },
        { "Basic Chorus", "11_11_111_1_1_11222_2_222_222_2_" },
        { "Reversed Basic Chorus", "111_1_111_111_1_22_22_222_2_2_22" },
        { "Basic Triplet Chorus", "1-1-1-1--1-1--1-1-1-1-2-2-2-2--2-2--2-2--2-" },
        { "Buildup Chorus", "1--3--2--22221--3--2--2222" },
        { "Epicness Chorus", "1+4+4+4+_-1+4+4+4+332+5+5+5+1_1+4+4+4+11_-1_1+4+4+4+113_3_22221+4+4+4+331+4+4+4+332+5+5+5+1_1+4+4+4+11_1(25%)1(50%)1(75%)111111111111" },
        { "Epicness Chorus Accompaniment", "_--_--_--_--_--_--_--_--_--_--_--2-2_2-_-2-_2-2222_22" },
        { "Commonly Used Freestyle 1", "1-_-1-_-11111-_-1-_-1_1-1-111-_-1111333322223333111111113_3_2222" },
        { "Commonly Used Freestyle 2", "1-3-2--1-3-2--1-1-11111-3-2--1-3-2--1-3-2--1-11-1111-3+3+3-222" },
        { "Commonly Used Freestyle 3", "1-1-1-11+1+4+_+4+_+4+_+4+_+4+_+4+_+4+_+4+_+2-2-2-22+2+5+_+5+_+5+_+5+_+5+_+5+_+5+_+5+_+" },
        { "Custom Freestyle 1", "1-111-11333-22221-31-3132-2-2222111133332+_+2+_+5+5+5+5+3-331-1-1111333-2-22" },
        { "Custom Freestyle 2", "1-4+_+4+_+1-113_3_22-21-11-111-3332+_+5+_+5+5+5+5+11-13+_+3+_+3-23-23-23111-333-2-223333" },
        { "Custom Freestyle 3", "1-_1-_111-1_1-1_11113332-22233331+_+4+_+1_11_13-3-22221-32-3-1-3132-22" },
        { "Custom Freestyle 4", "1+_+4+_+1+4+4+4+1-113-3-2-22111-1+_+4+_+1+4+4+4+334+_+5+_+222-1-11323-1+_+4+_+1+_+4+_+33221-1131-3-13-2-22" },
        { "Custom Freestyle 5", "1-31-31-31-31-312-32-32-32-32-32131-3-331_112-22111+_+4+_+2233222+_+5+_+3-22" },
    };

    private class Token
    {
        public string Symbol;      // "1"-"10" or "_"
        public int Subdivision;    // 4, 8, 16, 32, 64
        public double Opacity;     // 0.0 - 1.0, default 1.0
        public bool Vibrato;       // true = apply [Sys] Vibrato 2 to audio
    }

    private class ClipPair
    {
        public TrackEvent VideoEvent;
        public List<TrackEvent> AudioEvents = new List<TrackEvent>(); // 0, 1, or more grouped audio layers
    }

    private class Settings
    {
        public double Bpm;
        public int DestTrackIndex;
        public double StartQuarterNotes; // start position, measured in quarter notes at Bpm
        public string Pattern;
        public int TimeSigNumerator   = 4;     // beats per measure (1-32)
        public int TimeSigDenominator = 4;     // beat unit (1,2,4,8,16,32)
        public bool TripletMode       = false; // when true, all notes are 2/3 normal duration
        public double SwingAmount     = 0.0;   // 0.0-1.0; shifts every other 16th note later
    }

    // A user-saved preset: pattern + the musical settings that go with it.
    // Deliberately excludes DestTrackIndex/StartQuarterNotes, since those are
    // per-run placement choices, not properties of the pattern itself.
    private class SavedPreset
    {
        public string Name;
        public string Pattern;
        public double Bpm;
        public int TimeSigNumerator;
        public int TimeSigDenominator;
        public bool TripletMode;
        public double SwingAmount;
    }

    // Saved presets live in a plain-text file sitting next to this script,
    // e.g. "SpartaChorusBuilder.presets.txt". One preset per line, pipe-delimited.
    // Pattern syntax never contains "|", so this is safe without needing a JSON library.
    private string GetPresetsFilePath()
    {
        string scriptDir = "";
        try
        {
            scriptDir = Path.GetDirectoryName(ScriptPortal.Vegas.Script.File);
        }
        catch
        {
            scriptDir = "";
        }
        if (string.IsNullOrEmpty(scriptDir))
        {
            // Fallback: user's Documents folder, if the script path couldn't be resolved.
            scriptDir = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }
        return Path.Combine(scriptDir, "SpartaChorusBuilder.presets.txt");
    }

    private List<SavedPreset> LoadSavedPresets()
    {
        List<SavedPreset> result = new List<SavedPreset>();
        string path = GetPresetsFilePath();
        if (!File.Exists(path))
        {
            return result;
        }

        string[] lines = File.ReadAllLines(path);
        foreach (string line in lines)
        {
            string trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith("#"))
            {
                continue; // skip blank lines and comments
            }

            string[] parts = trimmed.Split('|');
            if (parts.Length != 7)
            {
                continue; // skip malformed lines rather than crash the whole load
            }

            try
            {
                SavedPreset preset = new SavedPreset();
                preset.Name = parts[0];
                preset.Pattern = parts[1];
                preset.Bpm = double.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture);
                preset.TimeSigNumerator = int.Parse(parts[3]);
                preset.TimeSigDenominator = int.Parse(parts[4]);
                preset.TripletMode = parts[5] == "1";
                preset.SwingAmount = double.Parse(parts[6], System.Globalization.CultureInfo.InvariantCulture);
                result.Add(preset);
            }
            catch
            {
                continue; // skip any line that fails to parse instead of aborting the load
            }
        }
        return result;
    }

    private void SaveSavedPresets(List<SavedPreset> presets)
    {
        string path = GetPresetsFilePath();
        List<string> lines = new List<string>();
        lines.Add("# Chorus Machine saved presets");
        lines.Add("# Format: Name|Pattern|Bpm|TimeSigNumerator|TimeSigDenominator|TripletMode(1/0)|SwingAmount");
        foreach (SavedPreset preset in presets)
        {
            lines.Add(
                preset.Name + "|" +
                preset.Pattern + "|" +
                preset.Bpm.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" +
                preset.TimeSigNumerator + "|" +
                preset.TimeSigDenominator + "|" +
                (preset.TripletMode ? "1" : "0") + "|" +
                preset.SwingAmount.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
        File.WriteAllLines(path, lines.ToArray());
    }

    // ---------------------------------------------------------------------
    // "Last session" auto-save/restore: a single, unnamed snapshot of the
    // dialog's fields, separate from named presets, saved automatically
    // whenever the dialog closes and restored automatically next time it
    // opens. Lives in its own file so it never shows up in the preset list.
    // ---------------------------------------------------------------------
    private string GetLastSessionFilePath()
    {
        string scriptDir = "";
        try
        {
            scriptDir = Path.GetDirectoryName(ScriptPortal.Vegas.Script.File);
        }
        catch
        {
            scriptDir = "";
        }
        if (string.IsNullOrEmpty(scriptDir))
        {
            scriptDir = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }
        return Path.Combine(scriptDir, "SpartaChorusBuilder.lastsession.txt");
    }

    // Returns null if no last-session file exists yet (e.g. first ever run)
    // or if it fails to parse for any reason.
    private SavedPreset LoadLastSession()
    {
        string path = GetLastSessionFilePath();
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            string[] lines = File.ReadAllLines(path);
            foreach (string line in lines)
            {
                string trimmed = line.Trim();
                if (trimmed.Length == 0 || trimmed.StartsWith("#"))
                {
                    continue;
                }
                string[] parts = trimmed.Split('|');
                if (parts.Length != 6)
                {
                    continue;
                }
                SavedPreset session = new SavedPreset();
                session.Name = "(last session)";
                session.Pattern = parts[0];
                session.Bpm = double.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
                session.TimeSigNumerator = int.Parse(parts[2]);
                session.TimeSigDenominator = int.Parse(parts[3]);
                session.TripletMode = parts[4] == "1";
                session.SwingAmount = double.Parse(parts[5], System.Globalization.CultureInfo.InvariantCulture);
                return session;
            }
        }
        catch
        {
            return null; // any parse failure: just fall back to normal defaults
        }
        return null;
    }

    private void SaveLastSession(SavedPreset session)
    {
        string path = GetLastSessionFilePath();
        List<string> lines = new List<string>();
        lines.Add("# ChorusMachine -- auto-saved last session state (do not name presets this way)");
        lines.Add("# Format: Pattern|Bpm|TimeSigNumerator|TimeSigDenominator|TripletMode(1/0)|SwingAmount");
        lines.Add(
            session.Pattern + "|" +
            session.Bpm.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" +
            session.TimeSigNumerator + "|" +
            session.TimeSigDenominator + "|" +
            (session.TripletMode ? "1" : "0") + "|" +
            session.SwingAmount.ToString(System.Globalization.CultureInfo.InvariantCulture));
        try
        {
            File.WriteAllLines(path, lines.ToArray());
        }
        catch
        {
            // Auto-save is a convenience, not critical: if it fails (e.g. read-only
            // folder), silently skip rather than interrupting the user with an error
            // on every dialog close.
        }
    }

    public void FromVegas(Vegas vegas)
    {
        try
        {
            BuildChorus(vegas);
        }
        catch (Exception e)
        {
            MessageBox.Show("Script error: " + e.Message, "ChorusMachine",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ---------------------------------------------------------------------
    // Core build logic
    // ---------------------------------------------------------------------
    private void BuildChorus(Vegas vegas)
    {
        Settings settings = ShowSetupDialog();
        if (settings == null)
        {
            return; // user cancelled
        }

        if (double.IsNaN(settings.Bpm) || settings.Bpm <= 0)
        {
            MessageBox.Show("Invalid BPM value.", "ChorusMachine",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        List<Token> tokens;
        try
        {
            tokens = ParsePattern(settings.Pattern);
        }
        catch (Exception e)
        {
            MessageBox.Show("Pattern error: " + e.Message, "ChorusMachine",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        if (tokens.Count == 0)
        {
            MessageBox.Show("Pattern is empty.", "ChorusMachine",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        // Find which clip numbers the pattern actually uses.
        Dictionary<string, bool> usedClipNumbers = new Dictionary<string, bool>();
        foreach (Token token in tokens)
        {
            if (token.Symbol != "_" && !usedClipNumbers.ContainsKey(token.Symbol))
            {
                usedClipNumbers.Add(token.Symbol, true);
            }
        }

        // Scan the whole project for events whose active take is named "1".."16".
        Dictionary<string, ClipPair> clipMap = FindClipsByTakeName(vegas);

        // Detect whether a destination video+audio track pair was already created
        // at the top of the project (by a previous run of this script): Track 1 is
        // a video track, Track 2 is an audio track, and both are named "Chorus"
        // (exactly how this script creates them). If so, reuse that existing pair
        // instead of inserting yet another one on top.
        bool destTracksAlreadyExist =
            vegas.Project.Tracks.Count >= 2 &&
            (vegas.Project.Tracks[0] is VideoTrack) &&
            (vegas.Project.Tracks[1] is AudioTrack) &&
            vegas.Project.Tracks[0].Name == "Chorus" &&
            vegas.Project.Tracks[1].Name == "Chorus";

        // Validate against where tracks WILL be: if we still need to create the
        // pair, account for the 2 new tracks; if we're reusing an existing pair,
        // the track count won't change. Validating before creating anything means
        // if validation fails, we haven't left orphan empty tracks behind.
        int projectedDestTrackIndex = 0;
        int projectedTrackCount = vegas.Project.Tracks.Count + (destTracksAlreadyExist ? 0 : 2);

        List<string> missing = new List<string>();
        List<string> missingAudio = new List<string>();
        List<string> audioOutOfRange = new List<string>();
        foreach (string clipNum in usedClipNumbers.Keys)
        {
            if (!clipMap.ContainsKey(clipNum))
            {
                missing.Add(clipNum);
                continue;
            }

            ClipPair pair = clipMap[clipNum];
            if (pair.AudioEvents.Count == 0)
            {
                missingAudio.Add(clipNum);
                continue;
            }

            int sourceVideoTrackIdx = TrackIndexOf(vegas, pair.VideoEvent.Track);
            foreach (TrackEvent audioEvt in pair.AudioEvents)
            {
                int sourceAudioTrackIdx = TrackIndexOf(vegas, audioEvt.Track);
                int offset = sourceAudioTrackIdx - sourceVideoTrackIdx;
                int destIdx = projectedDestTrackIndex + offset;
                if (destIdx < 0 || destIdx >= projectedTrackCount)
                {
                    if (!audioOutOfRange.Contains(clipNum))
                    {
                        audioOutOfRange.Add(clipNum);
                    }
                }
            }
        }
        if (missing.Count > 0)
        {
            MessageBox.Show(
                "Could not find a clip for the following number(s): " + string.Join(", ", missing.ToArray()) + ".\n\n" +
                "Make sure an event's Active Take is renamed to exactly that number " +
                "(e.g. \"1\", \"2\") somewhere in your project.",
                "ChorusMachine", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        if (missingAudio.Count > 0)
        {
            DialogResult proceed = MessageBox.Show(
                "No linked audio event(s) were found for clip number(s): " + string.Join(", ", missingAudio.ToArray()) + ".\n\n" +
                "Those slots will be pasted as VIDEO ONLY (silent). Continue anyway?",
                "ChorusMachine", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (proceed != DialogResult.Yes)
            {
                return;
            }
        }
        if (audioOutOfRange.Count > 0)
        {
            MessageBox.Show(
                "Clip number(s) " + string.Join(", ", audioOutOfRange.ToArray()) +
                " have grouped audio layer(s) that would land outside the project's track list " +
                "once the new destination tracks are created. Add more tracks below where the new " +
                "destination audio track will land (Track 2) so the same relative layout as " +
                "the source clips exists, then run again.",
                "ChorusMachine", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        // Validation passed -- create a new VIDEO track and a new AUDIO track at
        // the very top of the project (Track 1 and Track 2 in Vegas's 1-based UI
        // numbering, i.e. indices 0 and 1) to build the chorus into, UNLESS a
        // matching pair already exists there (e.g. from a previous run of this
        // script), in which case we reuse it instead of creating another one.
        if (!destTracksAlreadyExist)
        {
            VideoTrack newVideoTrack = new VideoTrack(vegas.Project, 0, "Chorus");
            vegas.Project.Tracks.Add(newVideoTrack);
            AudioTrack newAudioTrack = new AudioTrack(vegas.Project, 1, "Chorus");
            vegas.Project.Tracks.Add(newAudioTrack);
        }

        settings.DestTrackIndex = 0; // Track 1 (video) -- created fresh, or reused if already present
        Track destTrack = vegas.Project.Tracks[settings.DestTrackIndex];

        // Start position is specified in quarter notes (beats) at the chosen BPM,
        // so convert to seconds here: seconds = quarterNotes * (60 / bpm).
        double startSeconds = settings.StartQuarterNotes * (60.0 / settings.Bpm);
        Timecode cursor = Timecode.FromSeconds(startSeconds);
        int placedCount = 0;

        // Count beats for the summary (1 beat = 1 quarter note)
        double totalBeats = 0.0;

        // ---------------------------------------------------------------
        // Swing implementation
        // ---------------------------------------------------------------
        // Swing reshuffles time within each pair of 16th notes that share
        // an 8th-note slot.  The two 16ths always sum to exactly one 8th;
        // swing just shifts where the boundary falls:
        //
        //   swing = 0.0  =>  50 / 50  (straight, equal 16ths)
        //   swing = 1.0  =>  75 / 25  (dotted-8th + 32nd)
        //
        // firstFraction  = 0.5 + swing * 0.25   (fraction of an 8th)
        // secondFraction = 0.5 - swing * 0.25
        //
        // For notes larger than a 16th we sum however many swung 16th
        // slots the note covers.  For notes smaller than a 16th (32nd,
        // 64th) we scale proportionally inside whichever swung slot they
        // fall in.  Total time is always conserved, matching FL Studio.
        //
        // Triplet mode is applied first (compresses all subdivisions by
        // 2/3), then swing operates on the resulting grid.
        // ---------------------------------------------------------------

        double eighthSeconds = NoteSeconds(settings.Bpm, 8);  // one straight 8th note
        if (settings.TripletMode)
            eighthSeconds *= (2.0 / 3.0);  // triplet 8th

        double swing = settings.SwingAmount; // 0.0 – 1.0
        // Duration of the 1st and 2nd 16th within each 8th pair
        double swingFirst  = eighthSeconds * (0.5 + swing * 0.25);
        double swingSecond = eighthSeconds * (0.5 - swing * 0.25);

        // Helper: return the swung duration in seconds for a token whose
        // nominal subdivision is 'sub' (4=quarter, 8=eighth, 16=sixteenth,
        // 32=32nd, 64=64th), starting at 16th-note grid position 'grid16Pos'
        // (0-based count of 16th notes elapsed so far).
        // 'grid16Pos' tells us whether each 16th we sum is odd (long) or even (short).

        using (UndoBlock undo = new UndoBlock("Build Sparta Chorus Pattern"))
        {
            // Track which 16th-note slot we are currently at (0-based).
            // This drives odd/even swing alternation.
            // We use a fractional accumulator so that sub-16th notes (32nd,
            // 64th) correctly advance through slots: two 32nds cross the same
            // boundary as one 16th, four 64ths likewise.
            int grid16Pos = 0;
            double grid16Frac = 0.0; // fractional 16th-note progress within the current slot

            foreach (Token token in tokens)
            {
                // Apply triplet compression to the nominal subdivision.
                double effectiveSub = settings.TripletMode
                    ? token.Subdivision * 1.5
                    : (double)token.Subdivision;

                // How many straight 16th-note slots does this token span?
                // sub=16 -> 1 slot, sub=8 -> 2 slots, sub=4 -> 4 slots,
                // sub=32 -> 0.5 slots, sub=64 -> 0.25 slots.
                double slots16 = 16.0 / effectiveSub;

                double slotSeconds;

                if (swing <= 0.0)
                {
                    // No swing: just use exact duration.
                    if (settings.TripletMode)
                        slotSeconds = NoteSeconds(settings.Bpm, (double)token.Subdivision) * (2.0 / 3.0);
                    else
                        slotSeconds = NoteSeconds(settings.Bpm, effectiveSub);
                }
                else if (slots16 >= 1.0)
                {
                    // Note covers one or more full 16th slots -- sum them up.
                    int fullSlots = (int)Math.Round(slots16); // should always be integer for std notes
                    slotSeconds = 0.0;
                    for (int s = 0; s < fullSlots; s++)
                    {
                        slotSeconds += ((grid16Pos + s) % 2 == 0) ? swingFirst : swingSecond;
                    }
                }
                else
                {
                    // Sub-16th note (32nd = 0.5 slots, 64th = 0.25 slots).
                    // It may span the boundary between a swingFirst and swingSecond slot,
                    // so we walk through it piece by piece.
                    slotSeconds = 0.0;
                    double remaining = slots16;  // in 16th-note units
                    double frac = grid16Frac;    // where we are within the current slot (0.0-1.0)
                    int pos = grid16Pos;

                    while (remaining > 1e-12)
                    {
                        double spaceInSlot = 1.0 - frac;   // how much of this slot is left
                        double consume = Math.Min(remaining, spaceInSlot);
                        double slotDur = (pos % 2 == 0) ? swingFirst : swingSecond;
                        slotSeconds += slotDur * consume; // proportional share of this slot
                        remaining -= consume;
                        frac += consume;
                        if (frac >= 1.0 - 1e-12)
                        {
                            pos++;
                            frac = 0.0;
                        }
                    }
                }

                Timecode slotTimecode = Timecode.FromSeconds(slotSeconds);

                // Accumulate beats (quarter note = 1 beat).
                totalBeats += 4.0 / effectiveSub;

                if (token.Symbol != "_")
                {
                    ClipPair sourcePair = clipMap[token.Symbol];
                    List<TrackEvent> newGroupEvents = new List<TrackEvent>();

                    // Copy the source video event onto the destination video track at
                    // the cursor position, then trim its length to exactly one grid slot.
                    TrackEvent newVideoEvent = sourcePair.VideoEvent.Copy(destTrack, cursor);
                    newVideoEvent.Length = slotTimecode;
                    PreserveFades(sourcePair.VideoEvent, newVideoEvent);
                    ApplyOpacity(newVideoEvent, token.Opacity);
                    newGroupEvents.Add(newVideoEvent);

                    // Copy every grouped audio layer found for this clip
                    // onto a track at the SAME relative offset from the destination
                    // video track as it had from the source video track.
                    int sourceVideoTrackIdx = TrackIndexOf(vegas, sourcePair.VideoEvent.Track);
                    foreach (TrackEvent sourceAudioEvent in sourcePair.AudioEvents)
                    {
                        int sourceAudioTrackIdx = TrackIndexOf(vegas, sourceAudioEvent.Track);
                        int destAudioIdx = settings.DestTrackIndex + (sourceAudioTrackIdx - sourceVideoTrackIdx);
                        Track destAudioTrack = vegas.Project.Tracks[destAudioIdx];

                        TrackEvent newAudioEvent = sourceAudioEvent.Copy(destAudioTrack, cursor);
                        newAudioEvent.Length = slotTimecode;
                        PreserveFades(sourceAudioEvent, newAudioEvent);
                        ApplyOpacity(newAudioEvent, token.Opacity);
                        newGroupEvents.Add(newAudioEvent);
                    }

                    // Apply vibrato to every audio event in this slot.
                    if (token.Vibrato)
                    {
                        foreach (TrackEvent evt in newGroupEvents)
                        {
                            ApplyVibrato(vegas, evt);
                        }
                    }

                    // Re-group the new copies together.
                    GroupEventsTogether(vegas, newGroupEvents);

                    placedCount++;
                }
                // '_' = rest: no event created, cursor still advances below.

                cursor = cursor + slotTimecode;

                // Advance the 16th-note grid counter using the fractional accumulator.
                // This correctly handles sub-16th notes: two 32nds advance by 0.5+0.5=1
                // slot total, four 64ths advance by 0.25*4=1 slot total, etc.
                grid16Frac += slots16;
                int fullAdvance = (int)Math.Floor(grid16Frac + 1e-12);
                grid16Pos += fullAdvance;
                grid16Frac -= fullAdvance;
                if (grid16Frac < 0) grid16Frac = 0; // floating point safety
            }
        }

        // Calculate measures using the selected time signature
        double beatsPerMeasure = settings.TimeSigNumerator * (4.0 / settings.TimeSigDenominator);
        double measures = totalBeats / beatsPerMeasure;
        string timeSigStr = settings.TimeSigNumerator + "/" + settings.TimeSigDenominator;
        string modesStr = "";
        if (settings.TripletMode) modesStr += "  Triplet mode ON\n";
        if (settings.SwingAmount > 0.0) modesStr += "  Swing: " + (settings.SwingAmount * 100.0).ToString("0") + "%\n";

        MessageBox.Show(
            "Chorus pattern built.\n\n" +
            "Tokens processed: " + tokens.Count + "\n" +
            "Events placed: " + placedCount + "\n" +
            "Destination video track: " + settings.DestTrackIndex + "\n" +
            "(Grouped audio layers were placed at the same relative track offsets as the source clips.)\n" +
            "Start position: " + settings.StartQuarterNotes.ToString("0.##") + " quarter notes" +
            " = " + startSeconds.ToString("0.###") + " sec\n" +
            "BPM: " + settings.Bpm + "  |  Time signature: " + timeSigStr + "\n" +
            (modesStr.Length > 0 ? modesStr : "") +
            "\nBeat counter: " + totalBeats.ToString("0.##") + " quarter-note beats" +
            " = " + measures.ToString("0.##") + " measures (" + timeSigStr + ")",
            "ChorusMachine", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    // ---------------------------------------------------------------------
    // Pattern parsing
    // ---------------------------------------------------------------------
    // Notation:
    //   symbol: 1-10 or _
    //   suffix: -- (4th), - (8th), (none = 16th), + (32nd), ++ (64th)
    //   opacity: (N%) e.g. (25%) -- optional, default 100%
    //   Triplet mode is a dialog checkbox, not a per-token suffix.
    private List<Token> ParsePattern(string pattern)
    {
        List<Token> tokens = new List<Token>();
        int i = 0;
        while (i < pattern.Length)
        {
            char ch = pattern[i];

            // Skip whitespace
            if (ch == ' ' || ch == '\t' || ch == '\r' || ch == '\n')
            {
                i++;
                continue;
            }

            // -- symbol --
            string symbol;
            if (ch == '_')
            {
                symbol = "_";
                i++;
            }
            else if (ch == '(')
            {
                // Bare (N%) with no preceding symbol -- treat as _(N%) (rest with opacity)
                symbol = "_";
                // do NOT advance i; the opacity parser below will consume the '('
            }
            else if (ch >= '1' && ch <= '9')
            {
                i++;
                // Only treat as two-digit if the next char forms exactly "10"
                if (ch == '1' && i < pattern.Length && pattern[i] == '0')
                {
                    symbol = "10";
                    i++;
                }
                else
                {
                    symbol = ch.ToString();
                }
            }
            else
            {
                throw new Exception("Invalid character '" + ch + "' in pattern at position " + i +
                    ". Expected a digit 1-9, \"10\", '_', or a duration suffix.");
            }

            // -- suffix (duration) --
            int subdivision = 16; // default: 16th note
            if (i < pattern.Length)
            {
                if (i + 1 < pattern.Length && pattern[i] == '-' && pattern[i + 1] == '-')
                {
                    subdivision = 4;  // 4th note
                    i += 2;
                }
                else if (pattern[i] == '-')
                {
                    subdivision = 8;  // 8th note
                    i++;
                }
                else if (i + 1 < pattern.Length && pattern[i] == '+' && pattern[i + 1] == '+')
                {
                    subdivision = 64; // 64th note
                    i += 2;
                }
                else if (pattern[i] == '+')
                {
                    subdivision = 32; // 32nd note
                    i++;
                }
                // else: no suffix -> 16th note (default)
            }

            // -- vibrato (~) --
            bool vibrato = false;
            if (i < pattern.Length && pattern[i] == '~')
            {
                vibrato = true;
                i++;
            }

            // -- opacity (N%) --
            double opacity = 1.0; // default 100%
            if (i < pattern.Length && pattern[i] == '(')
            {
                int closePos = pattern.IndexOf(')', i);
                if (closePos < 0)
                {
                    throw new Exception("Unclosed '(' for opacity at position " + i + ".");
                }
                string inner = pattern.Substring(i + 1, closePos - i - 1).Trim();
                if (!inner.EndsWith("%"))
                {
                    throw new Exception("Opacity value must end with '%', e.g. '(25%)'. Got: '(" + inner + ")'.");
                }
                string numStr = inner.Substring(0, inner.Length - 1).Trim();
                double pct;
                if (!double.TryParse(numStr, out pct) || pct < 0 || pct > 100)
                {
                    throw new Exception("Opacity value must be a number 0-100, e.g. '(25%)'. Got: '(" + inner + ")'.");
                }
                opacity = pct / 100.0;
                i = closePos + 1;
            }

            tokens.Add(new Token { Symbol = symbol, Subdivision = subdivision, Opacity = opacity, Vibrato = vibrato });
        }
        return tokens;
    }

    // Converts a single Token back into its exact pattern notation (the
    // inverse of ParsePattern's parsing). Used by Reverse Pattern and by
    // the random generator to build a pattern string from generated tokens.
    private string SerializeToken(Token token)
    {
        string result = token.Symbol;

        switch (token.Subdivision)
        {
            case 4: result += "--"; break;
            case 8: result += "-"; break;
            case 16: break; // default, no suffix
            case 32: result += "+"; break;
            case 64: result += "++"; break;
            default: break; // unexpected value: omit suffix rather than guess
        }

        if (token.Vibrato)
        {
            result += "~";
        }

        if (token.Opacity < 1.0)
        {
            double pct = Math.Round(token.Opacity * 100.0);
            result += "(" + pct.ToString("0") + "%)";
        }

        return result;
    }

    // Reverses a pattern string by parsing it into tokens, reversing the
    // token order, then re-serializing each token back to its exact notation.
    private string ReversePattern(string pattern)
    {
        List<Token> tokens = ParsePattern(pattern); // throws on invalid syntax -- let caller handle it
        StringBuilder sb = new StringBuilder();
        for (int i = tokens.Count - 1; i >= 0; i--)
        {
            sb.Append(SerializeToken(tokens[i]));
        }
        return sb.ToString();
    }

    // ---------------------------------------------------------------------
    // Random pattern generator
    // ---------------------------------------------------------------------
    //
    // Generates a pattern made of independent 4-beat (16 sixteenth-note-
    // equivalent) phrases, matching the standard Sparta chorus structure
    // (e.g. "11_11_111_1_1_11" is one 4-beat phrase built from 16th notes
    // and rests).
    //
    // To keep the result actually rhythmic rather than arbitrarily random,
    // each phrase is built from a small set of higher-level "moves" instead
    // of picking an independent subdivision per token -- modeled directly on
    // patterns found in real hand-written chorus examples:
    //
    //   Single note   - one clip, 16th or 8th (bias-driven)
    //   Repeat run    - the SAME clip repeated 2-4 times as 16th notes
    //                   (e.g. "111", "3333") -- real choruses lean on this
    //                   much more than independent random picks would.
    //   Alternating burst (any clip) - "X+_+X+_+" (1 eighth note) or
    //                   "X+_+X+_+X+_+X+_+" (1 quarter note), open to ANY
    //                   clip in the pool, not just 4/5 -- this is the
    //                   generalized version of the classic riser idiom.
    //   4/5 stutter burst - "<lead-in>+4+4+4+" or "<lead-in>+5+5+5+", a
    //                   3-note 32nd burst always preceded by a lead-in note
    //                   of a DIFFERENT clip (clip "1" for a clip-4 burst,
    //                   clip "2" for a clip-5 burst). Exclusive to clips 4/5,
    //                   since that's the only way they appear in real usage.
    //   Rest          - capped so consecutive silence never exceeds one
    //                   8th note's worth, regardless of the rest slider.
    //
    // No 4th notes and no 64th notes are ever generated.
    //
    // Available slot lengths in "16th-note units" (1.0 = one 16th note):
    //   8th = 2.0, 16th = 1.0, 32nd = 0.5
    private static readonly int[] GeneratorSubdivisions = new int[] { 8, 16 };
    private static readonly double[] GeneratorSlots16 = new double[] { 2.0, 1.0 };

    // Picks a random subdivision for an ordinary single-note move (8/16),
    // weighted by the bias slider. bias=0.0 -> almost always 16th (matches
    // the classic chorus style). bias=1.0 -> heavily weighted toward 8th notes.
    private int PickRandomSubdivision(Random rng, double bias)
    {
        double wEighth  = 0.10 + bias * 0.80;   // 8th
        double wSixteenth = 0.90 - bias * 0.80; // 16th

        if (wSixteenth < 0.10) wSixteenth = 0.10;

        double total = wEighth + wSixteenth;
        double roll = rng.NextDouble() * total;

        if ((roll -= wEighth) < 0) return 8;
        return 16;
    }

    // Picks a random REST length, restricted to 16th or 32nd only (rests
    // never get as long as an 8th note). Weighted toward 16th, with 32nd
    // as the shorter alternative -- independent of the note-length bias
    // slider, since that slider only governs live note length, not rests.
    private int PickRandomRestSubdivision(Random rng)
    {
        return (rng.NextDouble() < 0.65) ? 16 : 32;
    }

    private double Slots16For(int subdivision)
    {
        if (subdivision == 32) return 0.5;
        for (int i = 0; i < GeneratorSubdivisions.Length; i++)
        {
            if (GeneratorSubdivisions[i] == subdivision) return GeneratorSlots16[i];
        }
        return 1.0;
    }

    // Builds the generalized alternating 32nd-note burst for ANY clip:
    // "X+_+X+_+" (1 eighth note) or "X+_+X+_+X+_+X+_+" (1 quarter note).
    private List<Token> BuildAlternatingBurst(string clip, bool fullQuarter, out double totalSlots16)
    {
        List<Token> cell = new List<Token>();
        int repeats = fullQuarter ? 4 : 2;
        for (int i = 0; i < repeats; i++)
        {
            cell.Add(new Token { Symbol = clip, Subdivision = 32, Opacity = 1.0, Vibrato = false });
            cell.Add(new Token { Symbol = "_", Subdivision = 32, Opacity = 1.0, Vibrato = false });
        }
        totalSlots16 = fullQuarter ? 4.0 : 2.0;
        return cell;
    }

    // Builds the 4/5-exclusive lead-in stutter burst: "<lead-in>+4+4+4+" or
    // "<lead-in>+5+5+5+" (always 1 eighth note, no trailing rest). The lead-in
    // note itself (index 0 of the returned cell) is never given vibrato or
    // opacity by the caller -- only the burst notes after it are eligible.
    private List<Token> BuildStutterBurst(string burstClip, string leadInClip, out double totalSlots16)
    {
        List<Token> cell = new List<Token>();
        cell.Add(new Token { Symbol = leadInClip, Subdivision = 32, Opacity = 1.0, Vibrato = false });
        for (int i = 0; i < 3; i++)
        {
            cell.Add(new Token { Symbol = burstClip, Subdivision = 32, Opacity = 1.0, Vibrato = false });
        }
        totalSlots16 = 2.0; // 1 eighth note
        return cell;
    }

    // Generates one 4-beat (16 sixteenth-note-equivalent) phrase as a list
    // of Tokens, built from the move palette described above so the result
    // stays musically coherent rather than independently randomized per token.
    // burstClips lists which of "4"/"5" are actually in the pool (possibly
    // both, one, or neither); ordinary clips come from clipPool.
    // Gathered from the built-in presets: none of them pick a clip independently
    // at random for every note. Instead they stay on ONE clip for a stretch
    // ("Basic Chorus" runs a block of 1's, then a block of 2's; "Buildup Chorus"
    // ends on a sustained block of 2's; the "Freestyle" presets all lean on long
    // same-clip stretches before switching) and only occasionally move on to a
    // different clip. This models that "blocky" feel: most of the time stick
    // with the last-used clip, occasionally roll a fresh pick from the pool.
    private string PickClipSticky(Random rng, List<string> clipPool, string preferredClip)
    {
        const double stickiness = 0.65; // chance to stay on the same clip as last time
        if (preferredClip != null && clipPool.Contains(preferredClip) && rng.NextDouble() < stickiness)
        {
            return preferredClip;
        }
        return clipPool[rng.Next(clipPool.Count)];
    }

    private List<Token> GeneratePhrase(Random rng, List<string> clipPool, List<string> burstClips, double bias, double restChance, double repeatChance, double vibratoChance, double opacityChance)
    {
        List<Token> phrase = new List<Token>();
        double remaining16 = 16.0; // 4 beats = 16 sixteenth-note units

        // Tracks how much silent rest has accumulated immediately before the
        // current position (resets to 0 the moment a real note plays). Capped
        // at one 8th note's worth (2.0 in 16th-units) so the chorus never has
        // a large silent gap, regardless of how the rest density slider is set.
        double consecutiveRest16 = 0.0;
        const double maxConsecutiveRest16 = 1.0; // one 16th note worth of silence, at most

        // Tracks the most recent live (non-rest) clip symbol, so "repeat run"
        // moves know what to repeat and don't trigger right after a rest.
        string lastSymbol = null;

        // Tracks the subdivision of the most recently placed live (non-rest) note.
        // Used to enforce the rule: a 32nd-note rest may never follow an 8th or 16th
        // note (it would sound like a stutter/glitch rather than a rhythmic gap).
        // Updated only when a real note is placed; rests leave it unchanged.
        int lastNoteSubdivision = 0; // 0 = no note placed yet

        // Tracks the trailing run of consecutive SAME-CLIP 16th notes (any
        // non-16th token, a rest, or a different clip resets this to 0/null).
        // Hard-capped at 4 -- the same clip is never allowed to play more
        // than 4 sixteenth notes in a row, whether from one repeat-run move
        // or several independent picks landing on the same clip back to back.
        string currentRunSymbol = null;
        int currentRunLength = 0;
        const int maxRun16 = 4;

        // Move probabilities (rolled in order; first match wins). Kept modest
        // so the chorus leans rhythmic without becoming repetitive/boring.
        const double pStutterBurst = 0.10;      // 4/5 lead-in burst (only if 4/5 in pool)
        const double pAlternatingBurst = 0.10;  // generalized X+_+X+_+ burst (any clip)
        // pRepeatRun (same clip repeated 2-4x as 16ths) now comes from the
        // Repetition chance slider via the repeatChance parameter, instead
        // of being a fixed constant.

        while (remaining16 > 0.0001)
        {
            // --- Move 1: 4/5 lead-in stutter burst ---
            if (burstClips.Count > 0 && rng.NextDouble() < pStutterBurst && remaining16 >= 2.0 - 0.0001)
            {
                string burstClip = burstClips[rng.Next(burstClips.Count)];
                string leadInClip = (burstClip == "5") ? "2" : "1";
                double cellSlots16;
                List<Token> cell = BuildStutterBurst(burstClip, leadInClip, out cellSlots16);
                // cell[0] is the lead-in note (the "1" before a 4-burst, or "2"
                // before a 5-burst) -- per request, that lead-in note must NEVER
                // get vibrato or opacity, only the burst notes after it can.
                ApplyEmbellishments(rng, cell.GetRange(1, cell.Count - 1), vibratoChance, opacityChance);
                phrase.AddRange(cell);
                remaining16 -= cellSlots16;
                UpdateRunState(cell, ref currentRunSymbol, ref currentRunLength);
                // Set the rest counter to the cap, not 0, so Move 4 cannot
                // immediately roll a rest right after the burst and create a
                // visible/audible gap. The burst ends on a live note so no
                // silence has actually accumulated -- but treating it as "at
                // the cap" prevents the very next slot from being a rest,
                // matching the intent of the consecutive-rest guard.
                consecutiveRest16 = maxConsecutiveRest16;
                lastSymbol = burstClip;
                lastNoteSubdivision = 32; // burst ends on a 32nd note
                continue;
            }

            // --- Move 2: generalized alternating 32nd-note burst (any clip) ---
            if (rng.NextDouble() < pAlternatingBurst && remaining16 >= 2.0 - 0.0001)
            {
                string clip = PickClipSticky(rng, clipPool, lastSymbol);
                bool fullQuarter = remaining16 >= 4.0 - 0.0001 && rng.NextDouble() < 0.4;
                double cellSlots16;
                List<Token> cell = BuildAlternatingBurst(clip, fullQuarter, out cellSlots16);
                ApplyEmbellishments(rng, cell, vibratoChance, opacityChance);
                phrase.AddRange(cell);
                remaining16 -= cellSlots16;
                // The cell always ends on a trailing 32nd rest ("...X+_+"), so
                // the consecutive-rest counter must reflect that -- NOT reset
                // to 0 -- otherwise Move 4 can immediately roll an extra
                // independent rest right after, which reads as a double rest.
                consecutiveRest16 = 0.5;
                lastSymbol = clip;
                lastNoteSubdivision = 32; // alternating burst ends on a 32nd note
                UpdateRunState(cell, ref currentRunSymbol, ref currentRunLength);
                continue;
            }

            // --- Move 3: repeat run (same clip 2-4x as 16th notes) ---
            // Only allowed if the trailing run for this clip isn't already at
            // (or past) the 4-note cap, and the repeat count itself is capped
            // so the run never exceeds 4 total, even counting notes already
            // played before this move started. Never fires for clip 4/5 --
            // this move hardcodes 16th notes, which would violate the rule
            // that 4/5 can only ever appear as 32nd notes.
            bool lastSymbolIsBurstClip = (lastSymbol == "4" || lastSymbol == "5");
            int runHeadroom = (lastSymbol != null && lastSymbol == currentRunSymbol)
                ? (maxRun16 - currentRunLength) : maxRun16;
            if (lastSymbol != null && !lastSymbolIsBurstClip && runHeadroom >= 2 && rng.NextDouble() < repeatChance && remaining16 >= 2.0 - 0.0001)
            {
                int maxRepeats = (int)Math.Min(Math.Min(4.0, (double)runHeadroom), Math.Floor(remaining16 + 0.0001));
                if (maxRepeats >= 2)
                {
                    int repeatCount = 2 + rng.Next(maxRepeats - 1); // 2..maxRepeats
                    List<Token> cell = new List<Token>();
                    for (int i = 0; i < repeatCount; i++)
                    {
                        cell.Add(new Token { Symbol = lastSymbol, Subdivision = 16, Opacity = 1.0, Vibrato = false });
                    }
                    ApplyEmbellishments(rng, cell, vibratoChance, opacityChance);
                    phrase.AddRange(cell);
                    remaining16 -= repeatCount;
                    consecutiveRest16 = 0.0;
                    lastNoteSubdivision = 16; // repeat run always places 16th notes
                    UpdateRunState(cell, ref currentRunSymbol, ref currentRunLength);
                    continue;
                }
            }

            // --- Move 4: ordinary single note or rest ---
            // Once accumulated consecutive rest hits the cap, force a real
            // note this slot instead of rolling for another rest.
            bool restAllowed = consecutiveRest16 < maxConsecutiveRest16 - 0.0001;
            bool isRest = restAllowed && rng.NextDouble() < restChance;
            string symbol = isRest ? "_" : PickClipSticky(rng, clipPool, lastSymbol);
            int subdivision = isRest ? PickRandomRestSubdivision(rng) : PickRandomSubdivision(rng, bias);
            double slots16 = Slots16For(subdivision);

            // Rest-length constraints based on the last live note placed:
            //   After an 8th or 16th note: a 32nd rest is forbidden (glitch).
            //     A rolled 32nd rest is bumped up to a 16th.
            //   After a 32nd note: an 8th or 16th rest is forbidden (jarring).
            //     A rolled 8th/16th rest is shrunk down to a 32nd.
            bool lastNoteIsLong  = (lastNoteSubdivision == 8 || lastNoteSubdivision == 16);
            bool lastNoteIsShort = (lastNoteSubdivision == 32);
            if (isRest)
            {
                if (subdivision == 32 && lastNoteIsLong)
                {
                    // 32nd rest after 8th/16th note: bump up to 16th.
                    subdivision = 16;
                    slots16 = Slots16For(subdivision);
                }
                else if ((subdivision == 8 || subdivision == 16) && lastNoteIsShort)
                {
                    // 8th/16th rest after 32nd note: shrink down to 32nd.
                    subdivision = 32;
                    slots16 = Slots16For(subdivision);
                }
            }

            // If a rolled rest would push accumulated silence past the cap,
            // shrink it to exactly however much room is left under the cap,
            // subject to the same constraints above:
            //   - After an 8th/16th note, 32nd rests are forbidden, so if only
            //     a 32nd would fit under the cap, skip the rest entirely and
            //     place a live note instead.
            //   - After a 32nd note, 8th/16th rests are forbidden, so force the
            //     rest down to a 32nd regardless of how much room is available.
            if (isRest)
            {
                double roomUnderCap = maxConsecutiveRest16 - consecutiveRest16;
                if (slots16 > roomUnderCap)
                {
                    if (lastNoteIsShort)
                    {
                        // After a 32nd note only a 32nd rest is allowed: force it
                        // down (and if it still doesn't fit under the cap, skip to a live note).
                        subdivision = 32;
                        slots16 = Slots16For(subdivision);
                        if (slots16 > roomUnderCap)
                        {
                            isRest = false;
                            symbol = PickClipSticky(rng, clipPool, lastSymbol);
                            subdivision = PickRandomSubdivision(rng, bias);
                            slots16 = Slots16For(subdivision);
                        }
                    }
                    else if (roomUnderCap >= 1.0 - 0.0001)
                    {
                        // Room for a 16th: use it (always legal after any note).
                        subdivision = 16;
                        slots16 = Slots16For(subdivision);
                    }
                    else if (!lastNoteIsLong)
                    {
                        // Room only for a 32nd, and last note allows it
                        // (not 8th/16th, not 32nd -- i.e. no prior note yet): fine.
                        subdivision = 32;
                        slots16 = Slots16For(subdivision);
                    }
                    else
                    {
                        // Room only for a 32nd, but last note was 8th/16th so
                        // a 32nd rest is forbidden: skip to a live note instead.
                        isRest = false;
                        symbol = PickClipSticky(rng, clipPool, lastSymbol);
                        subdivision = PickRandomSubdivision(rng, bias);
                        slots16 = Slots16For(subdivision);
                    }
                }
            }

            // If this note would overshoot the remaining space in the phrase,
            // shrink it to the largest standard subdivision that still fits.
            if (slots16 > remaining16)
            {
                int fitIndex = -1;
                for (int i = 0; i < GeneratorSlots16.Length; i++)
                {
                    if (GeneratorSlots16[i] <= remaining16 + 0.0001)
                    {
                        fitIndex = i;
                        break; // GeneratorSlots16 is ordered largest-to-smallest
                    }
                }
                if (fitIndex < 0)
                {
                    // remaining space is smaller than even a 16th note (a lone
                    // 0.5-unit / 32nd-note-sized sliver). Fill it with a 32nd
                    // to prevent the phrase from coming up short -- but if the
                    // last note was an 8th or 16th, a 32nd REST is forbidden,
                    // so place a 32nd NOTE instead (any clip is fine here since
                    // this is the very last slot of the phrase).
                    // Note: a 32nd rest after a 32nd note is always fine here
                    // (the "no long rest after a short note" rule only blocks
                    // 8th/16th rests, not 32nd rests, after a 32nd note).
                    subdivision = 32;
                    slots16 = Slots16For(subdivision);
                    if (lastNoteIsLong)
                    {
                        // 32nd rest forbidden after 8th/16th: use a live note.
                        isRest = false;
                        symbol = PickClipSticky(rng, clipPool, lastSymbol);
                    }
                    else
                    {
                        isRest = true;
                        symbol = "_";
                    }
                }
                else
                {
                    subdivision = GeneratorSubdivisions[fitIndex];
                    slots16 = GeneratorSlots16[fitIndex];
                }
            }

            // Enforce the same 4-consecutive-16th cap for an independently
            // picked single note: if it landed as a 16th note matching the
            // clip already at the cap, swap to a different clip (if the pool
            // has one) so the run can never silently exceed 4 by chance.
            if (!isRest && subdivision == 16 && symbol == currentRunSymbol && currentRunLength >= maxRun16 && clipPool.Count > 1)
            {
                int safety = 0;
                string original = symbol;
                while (symbol == original && safety < 10)
                {
                    symbol = clipPool[rng.Next(clipPool.Count)];
                    safety++;
                }
            }

            Token singleToken = new Token { Symbol = symbol, Subdivision = subdivision, Opacity = 1.0, Vibrato = false };
            if (!isRest)
            {
                List<Token> singleCell = new List<Token> { singleToken };
                ApplyEmbellishments(rng, singleCell, vibratoChance, opacityChance);
            }
            phrase.Add(singleToken);
            remaining16 -= slots16;

            if (isRest)
            {
                consecutiveRest16 += slots16;
            }
            else
            {
                consecutiveRest16 = 0.0;
                lastSymbol = symbol;
                lastNoteSubdivision = subdivision;
            }
            UpdateRunState(new List<Token> { singleToken }, ref currentRunSymbol, ref currentRunLength);
        }


        // Final safety net: scan the completed phrase and forcibly break up
        // any run of more than 4 consecutive same-clip 16th notes, regardless
        // of how it got there. The move-selection logic above is designed to
        // prevent this already, but a dedicated repair pass guarantees the
        // hard cap holds even if an edge case in that logic is missed.
        EnforceMaxRunLength(phrase, clipPool, rng);

        return phrase;
    }

    // Scans a finished phrase in place and swaps the symbol of any token that
    // would extend a same-clip run of 16th notes past maxRun16, picking a
    // different clip from clipPool. Tokens that aren't a live 16th note
    // (rests, bursts, 8ths) reset the run the same way UpdateRunState does.
    private void EnforceMaxRunLength(List<Token> phrase, List<string> clipPool, Random rng)
    {
        const int maxRun16 = 4;
        string runSymbol = null;
        int runLength = 0;

        for (int i = 0; i < phrase.Count; i++)
        {
            Token t = phrase[i];
            bool isLiveSixteenth = (t.Symbol != "_" && t.Subdivision == 16);

            if (!isLiveSixteenth)
            {
                runSymbol = null;
                runLength = 0;
                continue;
            }

            if (t.Symbol == runSymbol)
            {
                runLength++;
                if (runLength > maxRun16 && clipPool.Count > 1)
                {
                    string original = t.Symbol;
                    string replacement = original;
                    int safety = 0;
                    while (replacement == original && safety < 10)
                    {
                        replacement = clipPool[rng.Next(clipPool.Count)];
                        safety++;
                    }
                    t.Symbol = replacement;
                    runSymbol = replacement;
                    runLength = 1;
                }
            }
            else
            {
                runSymbol = t.Symbol;
                runLength = 1;
            }
        }
    }

    // Updates the trailing "same clip, consecutive 16th notes" run counter as
    // tokens are appended: a 16th-note token of the same symbol extends the
    // run; anything else (rest, different clip, or non-16th subdivision)
    // resets it. Used to enforce the hard cap of 4 consecutive 16ths.
    private void UpdateRunState(List<Token> addedTokens, ref string runSymbol, ref int runLength)
    {
        foreach (Token t in addedTokens)
        {
            if (t.Symbol != "_" && t.Subdivision == 16)
            {
                if (t.Symbol == runSymbol)
                {
                    runLength++;
                }
                else
                {
                    runSymbol = t.Symbol;
                    runLength = 1;
                }
            }
            else
            {
                runSymbol = null;
                runLength = 0;
            }
        }
    }

    // Rarely sprinkles vibrato and/or one of the three fixed opacity levels
    // (50%/75%) onto live (non-rest) tokens in a freshly-built cell, per
    // the independent vibratoChance/opacityChance slider values. Both checks
    // are independent, so a token could get vibrato, opacity, both, or neither.
    private void ApplyEmbellishments(Random rng, List<Token> cell, double vibratoChance, double opacityChance)
    {
        double[] opacityChoices = new double[] { 0.50, 0.75 };
        foreach (Token t in cell)
        {
            if (t.Symbol == "_")
            {
                continue; // never embellish rests
            }
            if (vibratoChance > 0.0 && rng.NextDouble() < vibratoChance)
            {
                t.Vibrato = true;
            }
            if (opacityChance > 0.0 && rng.NextDouble() < opacityChance)
            {
                t.Opacity = opacityChoices[rng.Next(opacityChoices.Length)];
            }
        }
    }

    // Generates a full pattern string made of phraseCount independent
    // 4-beat phrases concatenated together, using the given clip pool,
    // length bias (0.0-1.0), and rest density (0.0-0.5). Clip numbers "4"
    // and "5", if present in clipPool, are pulled out and ONLY ever used
    // via the fixed 32nd-note burst-cell form -- they are never treated as
    // ordinary notes, even as a fallback, so they can never appear as
    // anything other than a 32nd note.
    private string GenerateRandomPattern(int phraseCount, List<string> clipPool, double bias, double restChance, double repeatChance, double vibratoChance, double opacityChance)
    {
        List<string> ordinaryClips = new List<string>();
        List<string> burstClips = new List<string>();
        foreach (string clip in clipPool)
        {
            if (clip == "4" || clip == "5")
            {
                burstClips.Add(clip);
            }
            else
            {
                ordinaryClips.Add(clip);
            }
        }

        if (ordinaryClips.Count == 0 && burstClips.Count == 0)
        {
            throw new Exception("Select at least one clip number for the pool before generating.");
        }
        if (ordinaryClips.Count == 0)
        {
            // Only 4/5 selected: they can never play as ordinary notes (32nd
            // notes only), and the burst lead-in needs a non-4/5 clip too --
            // so this can't be generated without at least one other clip.
            throw new Exception(
                "Clip numbers 4 and 5 can only ever appear as 32nd notes (via the " +
                "lead-in burst), so select at least one OTHER clip number too.");
        }

        Random rng = new Random();
        StringBuilder sb = new StringBuilder();
        for (int p = 0; p < phraseCount; p++)
        {
            List<Token> phrase = GeneratePhrase(rng, ordinaryClips, burstClips, bias, restChance, repeatChance, vibratoChance, opacityChance);
            foreach (Token t in phrase)
            {
                sb.Append(SerializeToken(t));
            }
        }
        return sb.ToString();
    }

    // ---------------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------------

    // Scan every track/event in the project and build a map of
    // take-name ("1".."10") -> ClipPair (video event + ALL its linked/grouped audio events).
    private Dictionary<string, ClipPair> FindClipsByTakeName(Vegas vegas)
    {
        Dictionary<string, ClipPair> clipMap = new Dictionary<string, ClipPair>();

        foreach (Track track in vegas.Project.Tracks)
        {
            foreach (TrackEvent evnt in track.Events)
            {
                if (evnt.ActiveTake == null)
                {
                    continue;
                }
                string takeName = evnt.ActiveTake.Name;
                if (takeName == null)
                {
                    continue;
                }
                takeName = takeName.Trim();

                // Accept "1" through "16"
                int clipNum;
                if (int.TryParse(takeName, out clipNum) && clipNum >= 1 && clipNum <= MaxClips)
                {
                    if (!clipMap.ContainsKey(takeName))
                    {
						if (!(evnt is VideoEvent))
{
    continue;
}
                        ClipPair pair = new ClipPair();
                        pair.VideoEvent = evnt;
                        pair.AudioEvents = FindLinkedAudioEvents(evnt);
                        clipMap[takeName] = pair;
                    }
                }
            }
        }
        return clipMap;
    }

    // A clip can have its audio set up as ONE video event plus TWO (or more)
    // separate audio events layered on their own audio tracks, all joined into a single Group.
    private List<TrackEvent> FindLinkedAudioEvents(TrackEvent videoEvent)
    {
        List<TrackEvent> result = new List<TrackEvent>();
        if (videoEvent == null || videoEvent.Group == null)
        {
            return result;
        }

        foreach (TrackEvent groupedEvent in videoEvent.Group)
        {
            if (groupedEvent == videoEvent)
            {
                continue;
            }
            if (groupedEvent.Track != null && groupedEvent.Track.IsAudio())
            {
                result.Add(groupedEvent);
            }
        }
        return result;
    }

    // Returns the index of the given track within the project, or -1 if not found.
    private int TrackIndexOf(Vegas vegas, Track track)
    {
        for (int i = 0; i < vegas.Project.Tracks.Count; i++)
        {
            if (vegas.Project.Tracks[i] == track)
            {
                return i;
            }
        }
        return -1;
    }

    // Copies the fade-in/fade-out length AND curve shape from source to dest.
    private void PreserveFades(TrackEvent source, TrackEvent dest)
    {
        if (source == null || dest == null)
        {
            return;
        }
        if (source.FadeIn != null && dest.FadeIn != null)
        {
            dest.FadeIn.Length = source.FadeIn.Length;
            dest.FadeIn.Curve = source.FadeIn.Curve;
        }
        if (source.FadeOut != null && dest.FadeOut != null)
        {
            dest.FadeOut.Length = source.FadeOut.Length;
            dest.FadeOut.Curve = source.FadeOut.Curve;
        }
    }

    // Applies opacity/loudness (0.0-1.0) to an event.
    //
    // VEGAS scripting API does not expose CompositeLevel on VideoEvent or Volume
    // on AudioEvent directly. The correct approach per the official FAQ is:
    //   - Video opacity  -> VideoEvent.FadeIn.Gain  (linear 0.0-1.0, controls the
    //                       event's overall "opacity" trim in the compositor)
    //   - Audio loudness -> AudioEvent.FadeIn.Gain  (linear 0.0-1.0 = 0-100%)
    //
    // FadeIn.Gain is the event-level gain/opacity trim, distinct from the fade
    // length. Setting it to 0.5 gives 50% opacity (video) or -6 dB (audio).
    private void ApplyOpacity(TrackEvent evt, double opacity)
    {
        if (opacity >= 1.0)
        {
            return; // default 100% -- no change needed
        }
        try
        {
            if (evt.FadeIn != null)
            {
                evt.FadeIn.Gain = (float)opacity;
            }
        }
        catch
        {
            // If the SDK build doesn't support Gain on this event type, skip silently.
        }
    }

    // Groups a freshly-placed set of events (1 video + N audio layers) together.
    //
    // IMPORTANT: TrackEvent.Copy() causes the new event to automatically inherit
    // the source event's TrackEventGroup (if it had one). Creating a brand-new
    // TrackEventGroup and calling group.Add() on an event that already belongs to
    // a different group silently fails or throws -- leaving the events ungrouped
    // (or worse, still bound to the SOURCE clip's group, which corrupts it).
    //
    // The correct pattern (per the VEGAS scripting API) is:
    //   - Find any event in the list that is already grouped (from the Copy).
    //   - If found, use that existing group and add the rest into it.
    //   - If none are grouped yet, create a new group and add all of them.
    // This ensures every copied event ends up in exactly one shared group.
    private void GroupEventsTogether(Vegas vegas, List<TrackEvent> events)
    {
        if (events == null || events.Count < 2)
        {
            return;
        }
        try
        {
            // Find the group inherited from the Copy(), if any.
            TrackEventGroup group = null;
            foreach (TrackEvent evt in events)
            {
                if (evt.IsGrouped)
                {
                    group = evt.Group;
                    break;
                }
            }

            // No inherited group: create a fresh one.
            if (group == null)
            {
                group = new TrackEventGroup();
                vegas.Project.Groups.Add(group);
            }

            // Add every event that isn't already in this group.
            foreach (TrackEvent evt in events)
            {
                if (!evt.IsGrouped || evt.Group != group)
                {
                    group.Add(evt);
                }
            }
        }
        catch
        {
            // If this SDK build's grouping API differs slightly, don't let that
            // abort the whole build -- video/audio sync and fades are unaffected.
        }
    }

    // Duration in seconds of one note at the given subdivision, at given BPM.
    // subdivision = note denominator relative to a whole note (may be fractional for triplets)
    //   e.g. 4=quarter, 8=eighth, 16=sixteenth, 24=eighth-triplet, 32=32nd, 64=64th
    private double NoteSeconds(double bpm, double subdivision)
    {
        double secondsPerBeat = 60.0 / bpm; // quarter note
        double unitsPerBeat = subdivision / 4.0;
        return secondsPerBeat / unitsPerBeat;
    }

    // Applies the "[Sys] Vibrato 2" audio FX preset to the given audio event.
    // The plug-in must appear in Vegas's AudioFX tree under that exact name.
    // If the plug-in cannot be found, the method silently skips rather than
    // aborting the entire build.
    private void ApplyVibrato(Vegas vegas, TrackEvent evt)
{
    AudioEvent audioEvt = evt as AudioEvent;
    if (audioEvt == null)
        return;

    try
    {
        PlugInNode audioFX = vegas.AudioFX;
        if (audioFX == null)
            return;

        PlugInNode vibrato = audioFX.GetChildByName("Vibrato");

        if (vibrato == null)
        {
            MessageBox.Show(
                "Could not find the Vibrato audio FX plugin.",
                "ChorusMachine");
            return;
        }

        Effect effect = new Effect(vibrato);
        audioEvt.Effects.Add(effect);

        effect.Preset = "[Sys] Vibrato 2";
    }
    catch (Exception ex)
    {
        MessageBox.Show(
            "Vibrato error:\n\n" + ex.ToString(),
            "ChorusMachine");
    }
}

    // ---------------------------------------------------------------------
    // Setup dialog (settings + built-in instructions)
    // ---------------------------------------------------------------------
    private Settings ShowSetupDialog()
    {
        SavedPreset lastSession = LoadLastSession(); // null on first-ever run

        Form form = new Form();
        form.Text = "ChorusMachine";
        form.Width = 575;
        form.Height = 920;
        form.FormBorderStyle = FormBorderStyle.Sizable;
        form.MaximizeBox = true;
        form.MinimizeBox = false;
        form.StartPosition = FormStartPosition.CenterScreen;
        form.AutoScroll = true;
        form.MinimumSize = new Size(575, 500);

        TabControl tabs = new TabControl();
        tabs.Left = 10;
        tabs.Top = 10;
        tabs.Width = 540;
        tabs.Height = 810;
        tabs.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        form.Controls.Add(tabs);

        // ---------------- Settings tab ----------------
        TabPage settingsTab = new TabPage();
        settingsTab.Text = "Settings";
        settingsTab.AutoScroll = true; // overflow content gets its own scrollbar instead of being cut off
        tabs.TabPages.Add(settingsTab);

        int y = 15;
        int inputX = 230;
        int inputW = 260;
        int rowH = 30;

        Label bpmLabel = new Label();
        bpmLabel.Text = "Base BPM:";
        bpmLabel.Left = 15; bpmLabel.Top = y + 3; bpmLabel.Width = 210;
        settingsTab.Controls.Add(bpmLabel);

        TextBox bpmBox = new TextBox();
        bpmBox.Left = inputX; bpmBox.Top = y; bpmBox.Width = inputW;
        bpmBox.Text = (lastSession != null) ? lastSession.Bpm.ToString() : "140";
        settingsTab.Controls.Add(bpmBox);
        y += rowH;

        // ---- Time signature row ----
        Label timeSigLabel = new Label();
        timeSigLabel.Text = "Time signature:";
        timeSigLabel.Left = 15; timeSigLabel.Top = y + 3; timeSigLabel.Width = 210;
        settingsTab.Controls.Add(timeSigLabel);

        // Numerator: 1-32
        NumericUpDown timeSigNumer = new NumericUpDown();
        timeSigNumer.Minimum = 1; timeSigNumer.Maximum = 32;
        timeSigNumer.Value = (lastSession != null && lastSession.TimeSigNumerator >= 1 && lastSession.TimeSigNumerator <= 32)
            ? lastSession.TimeSigNumerator : 4;
        timeSigNumer.Width = 55;
        timeSigNumer.Left = inputX; timeSigNumer.Top = y;
        settingsTab.Controls.Add(timeSigNumer);

        Label slashLabel = new Label();
        slashLabel.Text = "/";
        slashLabel.Left = inputX + 60; slashLabel.Top = y + 3; slashLabel.Width = 12;
        settingsTab.Controls.Add(slashLabel);

        // Denominator: 1, 2, 4, 8, 16, 32
        ComboBox timeSigDenom = new ComboBox();
        timeSigDenom.DropDownStyle = ComboBoxStyle.DropDownList;
        timeSigDenom.Items.AddRange(new object[] { "1", "2", "4", "8", "16", "32" });
        if (lastSession != null)
        {
            int lastDenomIdx = timeSigDenom.Items.IndexOf(lastSession.TimeSigDenominator.ToString());
            timeSigDenom.SelectedIndex = (lastDenomIdx >= 0) ? lastDenomIdx : 2;
        }
        else
        {
            timeSigDenom.SelectedIndex = 2; // default = 4
        }
        timeSigDenom.Width = 60;
        timeSigDenom.Left = inputX + 74; timeSigDenom.Top = y;
        settingsTab.Controls.Add(timeSigDenom);
        y += rowH;

        // ---- Rhythm mode row (Normal / Triplets / Swing) ----
        Label rhythmModeLabel = new Label();
        rhythmModeLabel.Text = "Rhythm mode:";
        rhythmModeLabel.Left = 15; rhythmModeLabel.Top = y + 3; rhythmModeLabel.Width = 210;
        settingsTab.Controls.Add(rhythmModeLabel);

        ComboBox rhythmModeCombo = new ComboBox();
        rhythmModeCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        rhythmModeCombo.Items.AddRange(new object[] { "Normal", "Triplets", "Swing" });
        string lastRhythmMode = "Normal";
        if (lastSession != null)
        {
            lastRhythmMode = lastSession.TripletMode ? "Triplets" : (lastSession.SwingAmount > 0.0 ? "Swing" : "Normal");
        }
        rhythmModeCombo.SelectedItem = lastRhythmMode;
        if (rhythmModeCombo.SelectedIndex < 0) rhythmModeCombo.SelectedIndex = 0; // safety fallback
        rhythmModeCombo.Left = inputX; rhythmModeCombo.Top = y; rhythmModeCombo.Width = 150;
        settingsTab.Controls.Add(rhythmModeCombo);
        y += rowH;

        // ---- Swing amount row (textbox, only relevant/enabled when mode = Swing) ----
        Label swingAmountLabel = new Label();
        swingAmountLabel.Text = "Swing amount:";
        swingAmountLabel.Left = 15; swingAmountLabel.Top = y + 3; swingAmountLabel.Width = 210;
        settingsTab.Controls.Add(swingAmountLabel);

        TextBox swingAmountBox = new TextBox();
        swingAmountBox.Left = inputX; swingAmountBox.Top = y; swingAmountBox.Width = 80;
        swingAmountBox.Text = (lastSession != null) ? (lastSession.SwingAmount * 100.0).ToString("0.#") : "0";
        swingAmountBox.Enabled = (lastRhythmMode == "Swing");
        swingAmountBox.TextAlign = HorizontalAlignment.Right;
        settingsTab.Controls.Add(swingAmountBox);

        // Always keep the box's visible text ending in "%": strip any trailing
        // "%" before validating/storing, then re-append it on display.
        EventHandler enforceSwingSuffix = delegate(object s2, EventArgs e3)
        {
            string raw = swingAmountBox.Text.Replace("%", "");
            int caretPos = swingAmountBox.SelectionStart;
            swingAmountBox.Text = raw + "%";
            swingAmountBox.SelectionStart = Math.Min(caretPos, raw.Length);
        };
        swingAmountBox.TextChanged += enforceSwingSuffix;
        swingAmountBox.Text = swingAmountBox.Text + "%";

        rhythmModeCombo.SelectedIndexChanged += delegate(object s2, EventArgs e3)
        {
            bool isSwing = rhythmModeCombo.SelectedItem.ToString() == "Swing";
            swingAmountBox.Enabled = isSwing;
        };
        y += rowH;
        y += rowH;

        Label startLabel = new Label();
        startLabel.Text = "Start position on timeline:";
        startLabel.Left = 15; startLabel.Top = y + 3; startLabel.Width = 210;
        settingsTab.Controls.Add(startLabel);

        TextBox startBox = new TextBox();
        startBox.Left = inputX; startBox.Top = y; startBox.Width = 90;
        startBox.Text = "0";
        settingsTab.Controls.Add(startBox);

        ComboBox startUnitCombo = new ComboBox();
        startUnitCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        startUnitCombo.Items.AddRange(new object[] { "Eighth Notes", "Quarter Notes", "Half Notes", "Whole Notes" });
        startUnitCombo.SelectedIndex = 1; // default: Quarter Notes
        startUnitCombo.Left = inputX + 95; startUnitCombo.Top = y; startUnitCombo.Width = 150;
        settingsTab.Controls.Add(startUnitCombo);
        y += rowH + 10;

        Label noteLabel = new Label();
        noteLabel.Text = "Clips are matched automatically by Active Take Name (\"1\"-\"10\").\nGrouped audio layers auto-place at the same relative track\noffsets as your source clips -- see Instructions tab.";
        noteLabel.Left = 15; noteLabel.Top = y; noteLabel.Width = 480; noteLabel.Height = 50;
        noteLabel.Font = new Font(noteLabel.Font.FontFamily, 8, FontStyle.Italic);
        settingsTab.Controls.Add(noteLabel);
        y += 60;

        Label patternHeader = new Label();
        patternHeader.Text = "Custom chorus pattern:";
        patternHeader.Left = 15; patternHeader.Top = y; patternHeader.Width = 300;
        patternHeader.Font = new Font(patternHeader.Font, FontStyle.Bold);
        settingsTab.Controls.Add(patternHeader);
        y += 25;

        // ---- Preset pattern dropdown (built-in presets + user-saved presets) ----
        Label presetLabel = new Label();
        presetLabel.Text = "Pattern preset:";
        presetLabel.Left = 15; presetLabel.Top = y + 3; presetLabel.Width = 100;
        settingsTab.Controls.Add(presetLabel);

        List<SavedPreset> savedPresets = LoadSavedPresets();
        Dictionary<string, SavedPreset> savedPresetMap = new Dictionary<string, SavedPreset>();
        foreach (SavedPreset sp in savedPresets)
        {
            // Later entries with a duplicate name overwrite earlier ones in the lookup,
            // matching "last save wins" if a name was saved more than once.
            savedPresetMap[sp.Name] = sp;
        }

        ComboBox presetCombo = new ComboBox();
        presetCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        presetCombo.Items.AddRange(PresetPatternNames);
        if (savedPresets.Count > 0)
        {
            presetCombo.Items.Add("---- Saved presets ----");
            foreach (SavedPreset sp in savedPresets)
            {
                presetCombo.Items.Add(sp.Name);
            }
        }
        presetCombo.SelectedIndex = 0;
        presetCombo.Left = inputX; presetCombo.Top = y; presetCombo.Width = inputW - 95;
        settingsTab.Controls.Add(presetCombo);

        Button savePresetButton = new Button();
        savePresetButton.Text = "Save as...";
        savePresetButton.Left = inputX + inputW - 90;
        savePresetButton.Top = y - 1;
        savePresetButton.Width = 90;
        savePresetButton.Height = 23;
        settingsTab.Controls.Add(savePresetButton);
        y += rowH;

        Button deletePresetButton = new Button();
        deletePresetButton.Text = "Delete preset";
        deletePresetButton.Left = inputX;
        deletePresetButton.Top = y - 4;
        deletePresetButton.Width = inputW;
        deletePresetButton.Height = 23;
        settingsTab.Controls.Add(deletePresetButton);
        y += rowH;

        TextBox patternBox = new TextBox();
        patternBox.Left = 15; patternBox.Top = y; patternBox.Width = 490; patternBox.Height = 80;
        patternBox.Multiline = true;
        patternBox.ScrollBars = ScrollBars.Vertical;
        patternBox.Font = new Font("Consolas", 9);
        patternBox.Text = (lastSession != null) ? lastSession.Pattern : "";
        settingsTab.Controls.Add(patternBox);
        y += 85;

        Button reversePatternButton = new Button();
        reversePatternButton.Text = "Reverse pattern";
        reversePatternButton.Left = 15; reversePatternButton.Top = y; reversePatternButton.Width = 140; reversePatternButton.Height = 23;
        settingsTab.Controls.Add(reversePatternButton);
        y += rowH;

        reversePatternButton.Click += delegate(object s2, EventArgs e3)
        {
            try
            {
                patternBox.Text = ReversePattern(patternBox.Text.Trim());
            }
            catch (Exception revEx)
            {
                MessageBox.Show("Can't reverse -- pattern has an error:\n\n" + revEx.Message,
                    "ChorusMachine", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        };

        presetCombo.SelectedIndexChanged += delegate(object s2, EventArgs e3)
        {
            string chosen = presetCombo.SelectedItem.ToString();
            if (chosen == "---- Saved presets ----")
            {
                // Separator selected accidentally (e.g. via keyboard) -- do nothing.
                return;
            }
            if (PresetPatterns.ContainsKey(chosen))
            {
                patternBox.Text = PresetPatterns[chosen];
            }
            else if (savedPresetMap.ContainsKey(chosen))
            {
                SavedPreset sp = savedPresetMap[chosen];
                patternBox.Text = sp.Pattern;
                bpmBox.Text = sp.Bpm.ToString();
                timeSigNumer.Value = sp.TimeSigNumerator;
                // Select the matching denominator item if present in the combo list.
                int denomIdx = timeSigDenom.Items.IndexOf(sp.TimeSigDenominator.ToString());
                if (denomIdx >= 0)
                {
                    timeSigDenom.SelectedIndex = denomIdx;
                }
                rhythmModeCombo.SelectedItem = sp.TripletMode ? "Triplets" : (sp.SwingAmount > 0.0 ? "Swing" : "Normal");
                swingAmountBox.Text = (sp.SwingAmount * 100.0).ToString("0.#") + "%";
            }
            else
            {
                // "(Custom -- type your own below)" selected: clear any
                // leftover preset text so it doesn't look like it's still active.
                patternBox.Text = "";
            }
        };

        deletePresetButton.Click += delegate(object s2, EventArgs e3)
        {
            string chosen = presetCombo.SelectedItem == null ? "" : presetCombo.SelectedItem.ToString();

            if (!savedPresetMap.ContainsKey(chosen))
            {
                MessageBox.Show(
                    "Select a saved preset from the dropdown first.\n\n" +
                    "(Built-in presets can't be deleted -- only ones you've saved yourself.)",
                    "ChorusMachine", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult confirm = MessageBox.Show(
                "Delete the saved preset \"" + chosen + "\"? This can't be undone.",
                "ChorusMachine", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes)
            {
                return;
            }

            savedPresetMap.Remove(chosen);
            for (int spi = savedPresets.Count - 1; spi >= 0; spi--)
            {
                if (savedPresets[spi].Name == chosen)
                {
                    savedPresets.RemoveAt(spi);
                }
            }

            try
            {
                SaveSavedPresets(new List<SavedPreset>(savedPresetMap.Values));
            }
            catch (Exception delEx)
            {
                MessageBox.Show("Could not update the presets file:\n\n" + delEx.Message,
                    "ChorusMachine", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            presetCombo.Items.Remove(chosen);
            if (savedPresets.Count == 0)
            {
                presetCombo.Items.Remove("---- Saved presets ----");
            }
            presetCombo.SelectedIndex = 0; // fall back to "(Custom -- type your own below)"

            MessageBox.Show("Preset \"" + chosen + "\" deleted.",
                "ChorusMachine", MessageBoxButtons.OK, MessageBoxIcon.Information);
        };

        savePresetButton.Click += delegate(object s2, EventArgs e3)
        {
            string patternToSave = patternBox.Text.Trim();
            if (patternToSave.Length == 0)
            {
                MessageBox.Show("Type or load a pattern before saving it as a preset.",
                    "ChorusMachine", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Validate the pattern compiles before letting it be saved.
            try
            {
                ParsePattern(patternToSave);
            }
            catch (Exception parseEx)
            {
                MessageBox.Show("This pattern has an error and can't be saved:\n\n" + parseEx.Message,
                    "ChorusMachine", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string presetName = PromptForText("Save Preset", "Preset name:", "");
            if (presetName == null)
            {
                return; // user cancelled the name prompt
            }
            presetName = presetName.Trim();
            if (presetName.Length == 0)
            {
                MessageBox.Show("Preset name can't be empty.", "ChorusMachine",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (presetName == "---- Saved presets ----" || PresetPatterns.ContainsKey(presetName))
            {
                MessageBox.Show("That name is reserved. Please choose a different preset name.",
                    "ChorusMachine", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (savedPresetMap.ContainsKey(presetName))
            {
                DialogResult overwrite = MessageBox.Show(
                    "A saved preset named \"" + presetName + "\" already exists. Overwrite it?",
                    "ChorusMachine", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (overwrite != DialogResult.Yes)
                {
                    return;
                }
            }

            SavedPreset newPreset = new SavedPreset();
            newPreset.Name = presetName;
            newPreset.Pattern = patternToSave;
            newPreset.Bpm = ParseDoubleSafe(bpmBox.Text);
            newPreset.TimeSigNumerator = (int)timeSigNumer.Value;
            newPreset.TimeSigDenominator = int.Parse(timeSigDenom.SelectedItem.ToString());
            newPreset.TripletMode = rhythmModeCombo.SelectedItem.ToString() == "Triplets";
            double swingPctForSave = 0;
            if (rhythmModeCombo.SelectedItem.ToString() == "Swing")
            {
                double.TryParse(swingAmountBox.Text.Replace("%", "").Trim(),
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out swingPctForSave);
            }
            newPreset.SwingAmount = swingPctForSave / 100.0;

            bool isNewName = !savedPresetMap.ContainsKey(presetName);
            savedPresetMap[presetName] = newPreset;

            List<SavedPreset> toWrite = new List<SavedPreset>(savedPresetMap.Values);
            try
            {
                SaveSavedPresets(toWrite);
            }
            catch (Exception saveEx)
            {
                MessageBox.Show("Could not save preset to disk:\n\n" + saveEx.Message,
                    "ChorusMachine", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (isNewName)
            {
                if (savedPresets.Count == 0)
                {
                    presetCombo.Items.Add("---- Saved presets ----");
                }
                presetCombo.Items.Add(presetName);
                savedPresets.Add(newPreset);
            }
            else
            {
                // Update the existing entry in our in-memory list to keep it in sync.
                for (int spi = 0; spi < savedPresets.Count; spi++)
                {
                    if (savedPresets[spi].Name == presetName)
                    {
                        savedPresets[spi] = newPreset;
                        break;
                    }
                }
            }

            MessageBox.Show("Preset \"" + presetName + "\" saved.",
                "ChorusMachine", MessageBoxButtons.OK, MessageBoxIcon.Information);
        };


        // Beat counter label (live update)
        Label beatCountLabel = new Label();
        beatCountLabel.Text = "Beat counter: (enter a pattern above)";
        beatCountLabel.Left = 15; beatCountLabel.Top = y; beatCountLabel.Width = 490; beatCountLabel.Height = 30;
        beatCountLabel.Font = new Font("Consolas", 8f, FontStyle.Bold);
        settingsTab.Controls.Add(beatCountLabel);
        y += 35;

        // Hook pattern box changes to update beat counter
        EventHandler updateBeatCounter = delegate(object sender, EventArgs e2)
        {
            try
            {
                int denomVal = int.Parse(timeSigDenom.SelectedItem.ToString());
                int numerVal = (int)timeSigNumer.Value;
                bool triplet = rhythmModeCombo.SelectedItem.ToString() == "Triplets";
                bool swingOn = rhythmModeCombo.SelectedItem.ToString() == "Swing";
                double swingPct = 0;
                if (swingOn)
                {
                    double.TryParse(swingAmountBox.Text.Replace("%", "").Trim(),
                        System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out swingPct);
                }
                List<Token> previewTokens = ParsePattern(patternBox.Text.Trim());
                double beats = 0;
                foreach (Token t in previewTokens)
                {
                    double effectiveSub = triplet ? t.Subdivision * 1.5 : t.Subdivision;
                    beats += 4.0 / effectiveSub;
                }
                double beatsPerMeasure = numerVal * (4.0 / denomVal);
                double measures = beats / beatsPerMeasure;
                string modeTag = "";
                if (triplet) modeTag += " [TRIPLET]";
                if (swingOn && swingPct > 0)
                    modeTag += " [SWING " + swingPct.ToString("0.#") + "%]";
                beatCountLabel.Text = "Beat counter: " + beats.ToString("0.##") + " quarter-note beats"
                    + " = " + measures.ToString("0.##") + " measures (" + numerVal + "/" + denomVal + ")" + modeTag;
                bool anyMode = triplet || (swingOn && swingPct > 0);
                beatCountLabel.ForeColor = anyMode ? Color.DarkOrange : Color.DarkGreen;
            }
            catch
            {
                beatCountLabel.Text = "Beat counter: (invalid pattern)";
                beatCountLabel.ForeColor = Color.Red;
            }
        };
        patternBox.TextChanged += updateBeatCounter;
        timeSigNumer.ValueChanged += updateBeatCounter;
        timeSigDenom.SelectedIndexChanged += updateBeatCounter;
        rhythmModeCombo.SelectedIndexChanged += updateBeatCounter;
        swingAmountBox.TextChanged += updateBeatCounter;
        // Fire once to initialize
        patternBox.Text = patternBox.Text;

        Label legendHeader = new Label();
        legendHeader.Text = "Note type legend (suffix goes right after the digit/_, e.g. \"1--\", \"1(25%)\"):";
        legendHeader.Left = 15; legendHeader.Top = y; legendHeader.Width = 490; legendHeader.Height = 16;
        legendHeader.Font = new Font(legendHeader.Font.FontFamily, 7.5f, FontStyle.Bold);
        settingsTab.Controls.Add(legendHeader);
        y += 18;

        Label legendLabel = new Label();
        legendLabel.Text =
            "1-10   = clip name to play      _  = rest (silence)\r\n" +
            "--     = 4th note    e.g. \"1--\"  (or \"_--\")\r\n" +
            "-      = 8th note    e.g. \"1-\"   (or \"_-\")\r\n" +
            "(none) = 16th note   e.g. \"1\"    (or \"_\")   [default]\r\n" +
            "+      = 32nd note   e.g. \"1+\"   (or \"_+\")\r\n" +
            "++     = 64th note   e.g. \"1++\"  (or \"_++\")\r\n" +
            "~      = [Sys] Vibrato 2 on audio  e.g. \"1~\", \"1--~\"\r\n" +
            "(N%)   = opacity/loudness 0-100%, e.g. \"1(25%)\", \"1~(50%)\"\r\n" +
            "Triplet / Swing: use the Rhythm mode dropdown above, not per-note suffixes.";
        legendLabel.Left = 15; legendLabel.Top = y; legendLabel.Width = 490; legendLabel.Height = 140;
        legendLabel.Font = new Font("Consolas", 8f);
        settingsTab.Controls.Add(legendLabel);

        // ---------------- Random Generator tab ----------------
        TabPage randomTab = new TabPage();
        randomTab.Text = "Random Generator";
        randomTab.AutoScroll = true;
        tabs.TabPages.Add(randomTab);

        int ry = 15;

        Label poolHeader = new Label();
        poolHeader.Text = "Clip pool (check which clip numbers can be used):";
        poolHeader.Left = 15; poolHeader.Top = ry; poolHeader.Width = 460;
        poolHeader.Font = new Font(poolHeader.Font, FontStyle.Bold);
        randomTab.Controls.Add(poolHeader);
        ry += 22;

        CheckBox[] clipPoolBoxes = new CheckBox[10];
        for (int c = 0; c < 10; c++)
        {
            CheckBox cb = new CheckBox();
            cb.Text = (c + 1).ToString();
            cb.Left = 15 + (c % 5) * 60;
            cb.Top = ry + (c / 5) * 26;
            cb.Width = 55;
            cb.Checked = (c < 5); 
            randomTab.Controls.Add(cb);
            clipPoolBoxes[c] = cb;
        }
        ry += 26 * 2 + 10;

        Label noteAbout45 = new Label();
        noteAbout45.Text = "Note: clips 4/5 only ever appear in a lead-in stutter burst (e.g. \"1+4+4+4+\"),\nnever as a plain note. Any clip can also do an alternating 32nd-note burst (\"X+_+X+_+\").";
        noteAbout45.Left = 15; noteAbout45.Top = ry; noteAbout45.Width = 460; noteAbout45.Height = 32;
        noteAbout45.Font = new Font(noteAbout45.Font.FontFamily, 7.5f, FontStyle.Italic);
        randomTab.Controls.Add(noteAbout45);
        ry += 40;

        Label phraseCountLabel = new Label();
        phraseCountLabel.Text = "Number of phrases (each phrase = 4 beats):";
        phraseCountLabel.Left = 15; phraseCountLabel.Top = ry + 3; phraseCountLabel.Width = 280;
        randomTab.Controls.Add(phraseCountLabel);

        TextBox phraseCountBox = new TextBox();
        phraseCountBox.Left = 300; phraseCountBox.Top = ry; phraseCountBox.Width = 60;
        phraseCountBox.Text = "8";
        randomTab.Controls.Add(phraseCountBox);
        ry += 34;

        Label biasLabel = new Label();
        biasLabel.Text = "Note length bias:";
        biasLabel.Left = 15; biasLabel.Top = ry + 3; biasLabel.Width = 150;
        randomTab.Controls.Add(biasLabel);

        TrackBar biasSlider = new TrackBar();
        biasSlider.Minimum = 0; biasSlider.Maximum = 100; biasSlider.Value = 50;
        biasSlider.TickFrequency = 10;
        biasSlider.AutoSize = false;
        biasSlider.Left = 165; biasSlider.Top = ry - 5; biasSlider.Width = 250; biasSlider.Height = 30;
        randomTab.Controls.Add(biasSlider);

        Label biasValueLabel = new Label();
        biasValueLabel.Text = "50% (mixed)";
        biasValueLabel.Left = 420; biasValueLabel.Top = ry + 3; biasValueLabel.Width = 130;
        randomTab.Controls.Add(biasValueLabel);
        ry += 34;

        Label biasHint = new Label();
        biasHint.Text = "0% = mostly 16th notes (classic chorus style).\n100% = mostly 8th notes.";
        biasHint.Left = 15; biasHint.Top = ry; biasHint.Width = 430; biasHint.Height = 32;
        biasHint.Font = new Font(biasHint.Font.FontFamily, 7.5f, FontStyle.Italic);
        randomTab.Controls.Add(biasHint);
        ry += 38;

        Label restLabel = new Label();
        restLabel.Text = "Rest density:";
        restLabel.Left = 15; restLabel.Top = ry + 3; restLabel.Width = 150;
        randomTab.Controls.Add(restLabel);

        TrackBar restSlider = new TrackBar();
        restSlider.Minimum = 0; restSlider.Maximum = 50; restSlider.Value = 5;
        restSlider.TickFrequency = 5;
        restSlider.AutoSize = false;
        restSlider.Left = 165; restSlider.Top = ry - 5; restSlider.Width = 250; restSlider.Height = 30;
        randomTab.Controls.Add(restSlider);

        Label restValueLabel = new Label();
        restValueLabel.Text = "5%";
        restValueLabel.Left = 420; restValueLabel.Top = ry + 3; restValueLabel.Width = 130;
        randomTab.Controls.Add(restValueLabel);
        ry += 34;

        Label restHint = new Label();
        restHint.Text = "Chance that any slot is a silent rest (max 50%). Rests are always 16th or\n32nd notes, capped at one 16th note's worth of consecutive silence.";
        restHint.Left = 15; restHint.Top = ry; restHint.Width = 460; restHint.Height = 32;
        restHint.Font = new Font(restHint.Font.FontFamily, 7.5f, FontStyle.Italic);
        randomTab.Controls.Add(restHint);
        ry += 38;

        Label repeatChanceLabel = new Label();
        repeatChanceLabel.Text = "Repetition chance:";
        repeatChanceLabel.Left = 15; repeatChanceLabel.Top = ry + 3; repeatChanceLabel.Width = 150;
        randomTab.Controls.Add(repeatChanceLabel);

        TrackBar repeatChanceSlider = new TrackBar();
        repeatChanceSlider.Minimum = 0; repeatChanceSlider.Maximum = 50; repeatChanceSlider.Value = 5;
        repeatChanceSlider.TickFrequency = 5;
        repeatChanceSlider.AutoSize = false;
        repeatChanceSlider.Left = 165; repeatChanceSlider.Top = ry - 5; repeatChanceSlider.Width = 250; repeatChanceSlider.Height = 30;
        randomTab.Controls.Add(repeatChanceSlider);

        Label repeatChanceValueLabel = new Label();
        repeatChanceValueLabel.Text = "5%";
        repeatChanceValueLabel.Left = 420; repeatChanceValueLabel.Top = ry + 3; repeatChanceValueLabel.Width = 130;
        randomTab.Controls.Add(repeatChanceValueLabel);
        ry += 34;

        Label repeatChanceHint = new Label();
        repeatChanceHint.Text = "Chance of repeating the same clip as a run of 2-4 consecutive 16th notes\n(e.g. \"111\", \"3333\"). Same clip is never allowed more than 4 in a row\nregardless of this setting.";
        repeatChanceHint.Left = 15; repeatChanceHint.Top = ry; repeatChanceHint.Width = 460; repeatChanceHint.Height = 44;
        repeatChanceHint.Font = new Font(repeatChanceHint.Font.FontFamily, 7.5f, FontStyle.Italic);
        randomTab.Controls.Add(repeatChanceHint);
        ry += 50;

        Label vibratoChanceLabel = new Label();
        vibratoChanceLabel.Text = "Vibrato chance:";
        vibratoChanceLabel.Left = 15; vibratoChanceLabel.Top = ry + 3; vibratoChanceLabel.Width = 150;
        randomTab.Controls.Add(vibratoChanceLabel);

        TrackBar vibratoChanceSlider = new TrackBar();
        vibratoChanceSlider.Minimum = 0; vibratoChanceSlider.Maximum = 20; vibratoChanceSlider.Value = 3;
        vibratoChanceSlider.TickFrequency = 1;
        vibratoChanceSlider.AutoSize = false;
        vibratoChanceSlider.Left = 165; vibratoChanceSlider.Top = ry - 5; vibratoChanceSlider.Width = 250; vibratoChanceSlider.Height = 30;
        randomTab.Controls.Add(vibratoChanceSlider);

        Label vibratoChanceValueLabel = new Label();
        vibratoChanceValueLabel.Text = "3%";
        vibratoChanceValueLabel.Left = 420; vibratoChanceValueLabel.Top = ry + 3; vibratoChanceValueLabel.Width = 130;
        randomTab.Controls.Add(vibratoChanceValueLabel);
        ry += 34;

        Label vibratoChanceHint = new Label();
        vibratoChanceHint.Text = "Chance any single live note gets vibrato (~). Kept low (max 20%) so it\nstays a rare flourish, not a constant effect.";
        vibratoChanceHint.Left = 15; vibratoChanceHint.Top = ry; vibratoChanceHint.Width = 460; vibratoChanceHint.Height = 32;
        vibratoChanceHint.Font = new Font(vibratoChanceHint.Font.FontFamily, 7.5f, FontStyle.Italic);
        randomTab.Controls.Add(vibratoChanceHint);
        ry += 38;

        Label opacityChanceLabel = new Label();
        opacityChanceLabel.Text = "Opacity change chance:";
        opacityChanceLabel.Left = 15; opacityChanceLabel.Top = ry + 3; opacityChanceLabel.Width = 150;
        randomTab.Controls.Add(opacityChanceLabel);

        TrackBar opacityChanceSlider = new TrackBar();
        opacityChanceSlider.Minimum = 0; opacityChanceSlider.Maximum = 20; opacityChanceSlider.Value = 3;
        opacityChanceSlider.TickFrequency = 1;
        opacityChanceSlider.AutoSize = false;
        opacityChanceSlider.Left = 165; opacityChanceSlider.Top = ry - 5; opacityChanceSlider.Width = 250; opacityChanceSlider.Height = 30;
        randomTab.Controls.Add(opacityChanceSlider);

        Label opacityChanceValueLabel = new Label();
        opacityChanceValueLabel.Text = "3%";
        opacityChanceValueLabel.Left = 420; opacityChanceValueLabel.Top = ry + 3; opacityChanceValueLabel.Width = 130;
        randomTab.Controls.Add(opacityChanceValueLabel);
        ry += 34;

        Label opacityChanceHint = new Label();
        opacityChanceHint.Text = "Chance any single live note gets a random opacity/loudness dip --\nalways exactly 50% or 75% (never anything else). Kept low\n(max 20%) so it stays a rare flourish, not a constant effect.";
        opacityChanceHint.Left = 15; opacityChanceHint.Top = ry; opacityChanceHint.Width = 460; opacityChanceHint.Height = 44;
        opacityChanceHint.Font = new Font(opacityChanceHint.Font.FontFamily, 7.5f, FontStyle.Italic);
        randomTab.Controls.Add(opacityChanceHint);
        ry += 50;

        biasSlider.ValueChanged += delegate(object s2, EventArgs e3)
        {
            string descriptor = (biasSlider.Value < 25) ? "short notes" : (biasSlider.Value < 75) ? "mixed" : "long notes";
            biasValueLabel.Text = biasSlider.Value + "% (" + descriptor + ")";
        };
        restSlider.ValueChanged += delegate(object s2, EventArgs e3)
        {
            restValueLabel.Text = restSlider.Value + "%";
        };
        repeatChanceSlider.ValueChanged += delegate(object s2, EventArgs e3)
        {
            repeatChanceValueLabel.Text = repeatChanceSlider.Value + "%";
        };
        vibratoChanceSlider.ValueChanged += delegate(object s2, EventArgs e3)
        {
            vibratoChanceValueLabel.Text = vibratoChanceSlider.Value + "%";
        };
        opacityChanceSlider.ValueChanged += delegate(object s2, EventArgs e3)
        {
            opacityChanceValueLabel.Text = opacityChanceSlider.Value + "%";
        };

        TextBox generatedPreviewBox = new TextBox();
        generatedPreviewBox.Left = 15; generatedPreviewBox.Top = ry; generatedPreviewBox.Width = 460; generatedPreviewBox.Height = 80;
        generatedPreviewBox.Multiline = true;
        generatedPreviewBox.ScrollBars = ScrollBars.Vertical;
        generatedPreviewBox.Font = new Font("Consolas", 9);
        generatedPreviewBox.ReadOnly = true;
        generatedPreviewBox.Text = "(click Generate to create a pattern)";
        randomTab.Controls.Add(generatedPreviewBox);
        ry += 90;

        Button generateButton = new Button();
        generateButton.Text = "Generate";
        generateButton.Left = 15; generateButton.Top = ry; generateButton.Width = 110; generateButton.Height = 26;
        randomTab.Controls.Add(generateButton);

        Button useThisPatternButton = new Button();
        useThisPatternButton.Text = "Use this pattern";
        useThisPatternButton.Left = 135; useThisPatternButton.Top = ry; useThisPatternButton.Width = 130; useThisPatternButton.Height = 26;
        useThisPatternButton.Enabled = false;
        randomTab.Controls.Add(useThisPatternButton);

        string lastGeneratedPattern = null;

        generateButton.Click += delegate(object s2, EventArgs e3)
        {
            List<string> pool = new List<string>();
            for (int c = 0; c < 10; c++)
            {
                if (clipPoolBoxes[c].Checked)
                {
                    pool.Add((c + 1).ToString());
                }
            }

            int phraseCount;
            if (!int.TryParse(phraseCountBox.Text, out phraseCount) || phraseCount < 1)
            {
                MessageBox.Show("Number of phrases must be a positive whole number.",
                    "ChorusMachine", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                double bias = biasSlider.Value / 100.0;
                double restChance = restSlider.Value / 100.0;
                double repeatChance = repeatChanceSlider.Value / 100.0;
                double vibratoChance = vibratoChanceSlider.Value / 100.0;
                double opacityChance = opacityChanceSlider.Value / 100.0;
                lastGeneratedPattern = GenerateRandomPattern(phraseCount, pool, bias, restChance, repeatChance, vibratoChance, opacityChance);
                generatedPreviewBox.Text = lastGeneratedPattern;
                useThisPatternButton.Enabled = true;
            }
            catch (Exception genEx)
            {
                MessageBox.Show(genEx.Message, "ChorusMachine", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                useThisPatternButton.Enabled = false;
            }
        };

        useThisPatternButton.Click += delegate(object s2, EventArgs e3)
        {
            if (lastGeneratedPattern != null)
            {
                patternBox.Text = lastGeneratedPattern;
                presetCombo.SelectedIndex = 0; // fall back to "(Custom -- type your own below)"
                tabs.SelectedTab = settingsTab;
            }
        };

        // ---------------- Instructions tab ----------------
        TabPage instructionsTab = new TabPage();
        instructionsTab.Text = "Instructions";
        tabs.TabPages.Add(instructionsTab);

        TextBox instructionsBox = new TextBox();
        instructionsBox.Left = 10;
        instructionsBox.Top = 10;
        instructionsBox.Width = 500;
        instructionsBox.Height = 640;
        instructionsBox.Multiline = true;
        instructionsBox.ReadOnly = true;
        instructionsBox.ScrollBars = ScrollBars.Vertical;
        instructionsBox.Font = new Font("Consolas", 8.5f);
        instructionsBox.Text = InstructionsText;
        instructionsTab.Controls.Add(instructionsBox);

        // ---------------- OK / Cancel ----------------
        int buttonY = 830; // just below the tab control (tabs.Top=10 + tabs.Height=810 + margin)

        Button okButton = new Button();
        okButton.Text = "Build Chorus";
        okButton.Left = 160;
        okButton.Top = buttonY;
        okButton.Width = 120;
        okButton.DialogResult = DialogResult.OK;
        okButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        form.Controls.Add(okButton);
        form.AcceptButton = okButton;

        Button cancelButton = new Button();
        cancelButton.Text = "Cancel";
        cancelButton.Left = 290;
        cancelButton.Top = buttonY;
        cancelButton.Width = 100;
        cancelButton.DialogResult = DialogResult.Cancel;
        cancelButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        form.Controls.Add(cancelButton);
        form.CancelButton = cancelButton;

        DialogResult result = form.ShowDialog();

        // Auto-save current field values as the "last session" snapshot
        // regardless of whether the user clicked Build Chorus or Cancel --
        // this is a convenience restore for next time, not the actual build settings.
        {
            SavedPreset sessionSnapshot = new SavedPreset();
            sessionSnapshot.Name = "(last session)";
            sessionSnapshot.Pattern = patternBox.Text.Trim();
            sessionSnapshot.Bpm = ParseDoubleSafe(bpmBox.Text);
            sessionSnapshot.TimeSigNumerator = (int)timeSigNumer.Value;
            sessionSnapshot.TimeSigDenominator = int.Parse(timeSigDenom.SelectedItem.ToString());
            sessionSnapshot.TripletMode = rhythmModeCombo.SelectedItem.ToString() == "Triplets";
            double sessionSwingPct = 0;
            if (rhythmModeCombo.SelectedItem.ToString() == "Swing")
            {
                double.TryParse(swingAmountBox.Text.Replace("%", "").Trim(),
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out sessionSwingPct);
            }
            sessionSnapshot.SwingAmount = sessionSwingPct / 100.0;
            SaveLastSession(sessionSnapshot);
        }

        if (result != DialogResult.OK)
        {
            return null;
        }

        Settings settings = new Settings();
        settings.Bpm = ParseDoubleSafe(bpmBox.Text);
        // DestTrackIndex is no longer read from a dialog field -- BuildChorus
        // creates fresh video/audio tracks at the top and sets it automatically.
        {
            double startValue = ParseDoubleSafe(startBox.Text);
            // Items were added in this exact order: 0=Eighth, 1=Quarter, 2=Half, 3=Whole.
            double[] unitMultipliers = new double[] { 0.5, 1.0, 2.0, 4.0 };
            int unitIdx = startUnitCombo.SelectedIndex;
            double startUnitMultiplier = (unitIdx >= 0 && unitIdx < unitMultipliers.Length)
                ? unitMultipliers[unitIdx] : 1.0; // fall back to Quarter Notes if nothing selected
            settings.StartQuarterNotes = startValue * startUnitMultiplier;
        }
        settings.Pattern = patternBox.Text.Trim();
        settings.TimeSigNumerator = (int)timeSigNumer.Value;
        settings.TimeSigDenominator = int.Parse(timeSigDenom.SelectedItem.ToString());
        settings.TripletMode = rhythmModeCombo.SelectedItem.ToString() == "Triplets";
        {
            double swingPct = 0;
            if (rhythmModeCombo.SelectedItem.ToString() == "Swing")
            {
                double.TryParse(swingAmountBox.Text.Replace("%", "").Trim(),
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out swingPct);
            }
            settings.SwingAmount = swingPct / 100.0;
        }

        return settings;
    }

    private double ParseDoubleSafe(string text)
    {
        double result;
        if (double.TryParse(text, out result))
        {
            return result;
        }
        return double.NaN;
    }

    private int ParseIntSafe(string text)
    {
        int result;
        if (int.TryParse(text, out result))
        {
            return result;
        }
        return -1;
    }

    // Small reusable "type a name" dialog -- WinForms has no built-in InputBox.
    // Returns the entered text, or null if the user cancelled.
    private string PromptForText(string title, string prompt, string defaultValue)
    {
        Form promptForm = new Form();
        promptForm.Text = title;
        promptForm.Width = 380;
        promptForm.Height = 150;
        promptForm.FormBorderStyle = FormBorderStyle.FixedDialog;
        promptForm.StartPosition = FormStartPosition.CenterScreen;
        promptForm.MaximizeBox = false;
        promptForm.MinimizeBox = false;

        Label promptLabel = new Label();
        promptLabel.Text = prompt;
        promptLabel.Left = 15; promptLabel.Top = 15; promptLabel.Width = 340;
        promptForm.Controls.Add(promptLabel);

        TextBox inputBox = new TextBox();
        inputBox.Left = 15; inputBox.Top = 40; inputBox.Width = 340;
        inputBox.Text = defaultValue;
        promptForm.Controls.Add(inputBox);

        Button okBtn = new Button();
        okBtn.Text = "OK";
        okBtn.Left = 175; okBtn.Top = 75; okBtn.Width = 85;
        okBtn.DialogResult = DialogResult.OK;
        promptForm.Controls.Add(okBtn);
        promptForm.AcceptButton = okBtn;

        Button cancelBtn = new Button();
        cancelBtn.Text = "Cancel";
        cancelBtn.Left = 270; cancelBtn.Top = 75; cancelBtn.Width = 85;
        cancelBtn.DialogResult = DialogResult.Cancel;
        promptForm.Controls.Add(cancelBtn);
        promptForm.CancelButton = cancelBtn;

        DialogResult result = promptForm.ShowDialog();
        if (result != DialogResult.OK)
        {
            return null;
        }
        return inputBox.Text;
    }
}

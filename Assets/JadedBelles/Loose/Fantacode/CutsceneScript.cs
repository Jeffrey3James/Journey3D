using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>
/// Reads a cutscene script file (see CUTSCENE-SCRIPT-TEMPLATE.md). Plain C#: no Unity types, so it can be tested anywhere.
/// </summary>
public sealed class CutsceneScript
{
    public sealed class Actor { public string name, prefab; }
    public sealed class Box { public string name, colour; public float[] centre, size; }
    public sealed class Mark { public string name; public float[] position; public float yaw; }
    public sealed class Shot { public string name; public float[] position, lookAt; }

    /// <summary>One @ command. It runs as the line after it starts.</summary>
    public sealed class Command { public string verb, a, b; public int row; }

    public sealed class Line
    {
        public string speaker;                 // "" for narration
        public string text;
        public readonly List<Command> commands = new List<Command>();
    }

    public static readonly string[] Gestures = { "NodSmall", "ShakeSmall", "Point", "ChinScratch" };

    public string id, scene;
    public readonly List<Actor> actors = new List<Actor>();
    public readonly List<Box> boxes = new List<Box>();
    public readonly List<Mark> marks = new List<Mark>();
    public readonly List<Shot> cameras = new List<Shot>();
    public readonly List<Line> lines = new List<Line>();
    public readonly List<string> errors = new List<string>();

    public static CutsceneScript Parse(string source)
    {
        var script = new CutsceneScript();
        var pending = new List<Command>();
        bool body = false;
        var rows = (source ?? "").Replace("\r", "").Split('\n');
        for (int i = 0; i < rows.Length; i++)
        {
            var row = rows[i].Trim();
            if (row.Length == 0 || row[0] == '#') continue;
            if (row == "---") { body = true; continue; }
            if (!body) script.Header(row, i + 1);
            else if (row[0] == '@') pending.Add(script.ReadCommand(row, i + 1));
            else script.ReadLine(row, i + 1, pending);
        }

        if (string.IsNullOrEmpty(script.id)) script.errors.Add("The header needs  id: your_cutscene_id");
        if (string.IsNullOrEmpty(script.scene)) script.errors.Add("The header needs  scene: Assets/Scenes/....unity");
        if (script.lines.Count == 0) script.errors.Add("There are no lines after ---");
        if (pending.Count > 0) script.errors.Add("Row " + pending[0].row + ": @ commands need a line after them.");
        foreach (var line in script.lines)
            foreach (var command in line.commands) script.Check(command);
        return script;
    }

    void Header(string row, int number)
    {
        int colon = row.IndexOf(':');
        if (colon < 0) { Error(number, "expected  key: value  (did you forget the --- line?)"); return; }
        var key = row.Substring(0, colon).Trim();
        var parts = row.Substring(colon + 1).Split('|');
        for (int i = 0; i < parts.Length; i++) parts[i] = parts[i].Trim();

        if (key == "id") id = parts[0];
        else if (key == "scene") scene = parts[0];
        else if (key == "actor" && parts.Length == 2) actors.Add(new Actor { name = parts[0], prefab = parts[1] });
        else if (key == "box" && parts.Length == 4)
            boxes.Add(new Box { name = parts[0], centre = Three(parts[1], number), size = Three(parts[2], number), colour = parts[3] });
        else if (key == "mark" && parts.Length == 3)
            marks.Add(new Mark { name = parts[0], position = Three(parts[1], number), yaw = Number(parts[2], number) });
        else if (key == "camera" && parts.Length == 3)
            cameras.Add(new Shot { name = parts[0], position = Three(parts[1], number), lookAt = Three(parts[2], number) });
        else Error(number, "don't understand this header row");
    }

    Command ReadCommand(string row, int number)
    {
        var words = row.Substring(1).Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        return new Command
        {
            verb = words.Length > 0 ? words[0] : "",
            a = words.Length > 1 ? words[1] : "",
            b = words.Length > 2 ? words[2] : "",
            row = number
        };
    }

    void ReadLine(string row, int number, List<Command> pending)
    {
        var line = new Line();
        if (row[0] == '>') { line.speaker = ""; line.text = row.Substring(1).Trim(); }
        else
        {
            int colon = row.IndexOf(':');
            if (colon <= 0) { Error(number, "a line is  Name: words  or  > narration"); return; }
            line.speaker = row.Substring(0, colon).Trim();
            line.text = row.Substring(colon + 1).Trim();
            if (!actors.Exists(a => a.name == line.speaker)) Error(number, "'" + line.speaker + "' is not an actor in the header");
        }
        if (line.text.Length == 0) Error(number, "the line is empty");
        line.commands.AddRange(pending);
        pending.Clear();
        lines.Add(line);
    }

    void Check(Command c)
    {
        bool actor = actors.Exists(x => x.name == c.a);
        bool ok;
        switch (c.verb)
        {
            case "black": ok = c.a == "on" || c.a == "off"; break;
            case "cam": ok = cameras.Exists(x => x.name == c.a); break;
            case "show":
            case "walk": ok = actor && marks.Exists(x => x.name == c.b); break;
            case "hide": ok = actor; break;
            case "face": ok = actor && actors.Exists(x => x.name == c.b); break;
            case "gesture": ok = actor && Array.IndexOf(Gestures, c.b) >= 0; break;
            default: ok = false; break;
        }
        if (!ok) Error(c.row, "bad command  @" + c.verb + " " + c.a + " " + c.b + "  (check the spelling of names)");
    }

    float[] Three(string text, int number)
    {
        var words = text.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length != 3) { Error(number, "expected three numbers, got '" + text + "'"); return new float[3]; }
        return new[] { Number(words[0], number), Number(words[1], number), Number(words[2], number) };
    }

    float Number(string text, int number)
    {
        float value;
        if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)) Error(number, "'" + text + "' is not a number");
        return value;
    }

    void Error(int number, string message) { errors.Add("Row " + number + ": " + message); }
}

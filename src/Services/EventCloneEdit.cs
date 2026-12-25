using System;
using System.Text.RegularExpressions;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Copies a cloned event and replaces only the stage, music, match toggles, and fighter rows the form still shows.
    /// </summary>
    public static class EventCloneEdit
    {
        public static string Apply(string source, EventRecipe before, EventRecipe after)
        {
            if (string.IsNullOrEmpty(source) || before == null || after == null)
                return source ?? "";
            var text = source;
            text = ReplaceQuoted(text, "levelData.stage", before.Stage, after.Stage);
            text = ReplaceQuoted(text, "stageOverride", before.Stage, after.Stage);
            if (before.Stage == "random" && after.Stage.Length > 0 && after.Stage != "random")
            {
                text = Regex.Replace(
                    text,
                    @"(levelData\.stage\s*=\s*)SSF2API\.getRandomStageID\(\s*\)",
                    "$1\"" + after.Stage.Replace("\\", "\\\\").Replace("$", "$$") + "\"");
            }
            text = ReplaceMusic(text, before.Music, after.Music);
            text = ReplaceBool(text, "usingLives", before.UsingLives, after.UsingLives);
            text = ReplaceBool(text, "usingTime", before.UsingTime, after.UsingTime);
            text = ReplaceBool(text, "hazards", before.Hazards, after.Hazards);
            text = ReplaceBool(text, "teamDamage", before.TeamDamage, after.TeamDamage);
            text = ReplaceInt(text, "levelData.lives", before.Lives, after.Lives);
            text = ReplaceInt(text, "levelData.time", before.Minutes, after.Minutes);
            if (before.Kind == EventKind.MultiMan)
                text = ReplaceMultiMan(text, before, after);
            else if (before.Kind is EventKind.AllStarBattle or EventKind.AllStarTarget)
                text = ReplaceAllStar(text, before, after);
            else
                text = ReplacePushes(text, before, after);
            return text;
        }

        private static string ReplaceQuoted(string text, string name, string from, string to)
        {
            if (from.Length == 0 || to.Length == 0 || from == to)
                return text;
            return Regex.Replace(
                text,
                "(" + Regex.Escape(name) + "\\s*=\\s*\")" + Regex.Escape(from) + "(\")",
                "$1" + to.Replace("\\", "\\\\").Replace("$", "$$") + "$2");
        }

        private static string ReplaceMusic(string text, string from, string to)
        {
            if (from == to)
                return text;
            if (Regex.IsMatch(text, @"musicOverride\s*=\s*""[^""]*"""))
            {
                if (to.Length == 0)
                    return Regex.Replace(text, @"[ \t]*[\w.]*musicOverride\s*=\s*""[^""]*""\s*;\r?\n?", "");
                return Regex.Replace(
                    text,
                    "(musicOverride\\s*=\\s*\")[^\"]*(\")",
                    "$1" + to.Replace("\\", "\\\\").Replace("$", "$$") + "$2");
            }
            if (to.Length == 0)
                return text;
            var stage = Regex.Match(text, "(?m)^([ \\t]*)((?:[\\w]+\\.)*)(?:levelData\\.stage|stageOverride)\\s*=\\s*[^;\\r\\n]+;");
            if (!stage.Success)
                return text;
            var nl = text.Contains("\r\n") ? "\r\n" : "\n";
            var prefix = stage.Value.Contains("levelData.stage") ? stage.Groups[2].Value + "levelData." : stage.Groups[2].Value;
            var line = stage.Groups[1].Value + prefix + "musicOverride = \"" + to + "\";";
            return text.Insert(stage.Index + stage.Length, nl + line);
        }

        private static string ReplaceBool(string text, string name, bool from, bool to)
        {
            if (from == to)
                return text;
            return Regex.Replace(
                text,
                "(" + Regex.Escape(name) + "\\s*=\\s*)" + (from ? "true" : "false"),
                "$1" + (to ? "true" : "false"));
        }

        private static string ReplaceInt(string text, string name, int from, int to)
        {
            if (from == to)
                return text;
            return Regex.Replace(
                text,
                "(" + Regex.Escape(name) + "\\s*=\\s*)" + from + "\\b",
                "$1" + to);
        }

        private static string ReplacePushes(string text, EventRecipe before, EventRecipe after)
        {
            var index = 0;
            return Regex.Replace(text, @"playerSettings\.push\(\s*\{[\s\S]*?\}\s*\)", match =>
            {
                var block = match.Value;
                if (index < before.Fighters.Count && index < after.Fighters.Count)
                    block = PatchBlock(block, before.Fighters[index], after.Fighters[index]);
                index++;
                return block;
            });
        }

        private static string ReplaceMultiMan(string text, EventRecipe before, EventRecipe after)
        {
            var startEnemy = 0;
            if (before.Fighters.Count > 0 && before.Fighters[0].Human && after.Fighters.Count > 0)
            {
                startEnemy = 1;
                var fromP = before.Fighters[0].Character;
                var toP = after.Fighters[0].Character;
                if (fromP.Length > 0 && toP.Length > 0 && !fromP.Equals(toP, StringComparison.OrdinalIgnoreCase))
                    text = ReplaceQuoted(text, "playerCharOverride", fromP, toP);
            }
            var afterEnemies = new System.Collections.Generic.List<string>();
            for (var i = startEnemy; i < after.Fighters.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(after.Fighters[i].Character))
                    afterEnemies.Add("\"" + after.Fighters[i].Character.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"");
            }
            if (afterEnemies.Count > 0)
            {
                var joined = "[" + string.Join(",", afterEnemies) + "]";
                text = Regex.Replace(text, @"(charArray\s*=\s*)\[[^\]]*\]", "$1" + joined.Replace("$", "$$"));
                text = Regex.Replace(text, @"(charSpawnArray\s*(?::\s*\*\s*)?=\s*)\[[^\]]*\]", "$1" + joined.Replace("$", "$$"));
            }
            return text;
        }

        private static string ReplaceAllStar(string text, EventRecipe before, EventRecipe after)
        {
            var waveIdx = 0;
            text = Regex.Replace(text, @"\{([^{}]*)\}", match =>
            {
                var body = match.Groups[1].Value;
                if (!Regex.IsMatch(body, @"""(?:opponent|targetMC|stage)""\s*:"))
                    return match.Value;
                var updated = match.Value;
                if (waveIdx < before.Fighters.Count && waveIdx < after.Fighters.Count)
                {
                    var fromF = before.Fighters[waveIdx];
                    var toF = after.Fighters[waveIdx];
                    if (fromF.Character.Length > 0 && toF.Character.Length > 0
                        && !fromF.Character.Equals(toF.Character, StringComparison.OrdinalIgnoreCase))
                    {
                        updated = Regex.Replace(
                            updated,
                            @"(""(?:opponent|targetMC)""\s*:\s*"")" + Regex.Escape(fromF.Character) + @"("")",
                            "$1" + toF.Character.Replace("\\", "\\\\").Replace("$", "$$") + "$2",
                            RegexOptions.IgnoreCase);
                    }
                    var targetStage = after.Stage.Length > 0 && !after.Stage.Equals(before.Stage, StringComparison.OrdinalIgnoreCase)
                        ? after.Stage
                        : toF.Stage;
                    if (fromF.Stage.Length > 0 && targetStage.Length > 0
                        && !fromF.Stage.Equals(targetStage, StringComparison.OrdinalIgnoreCase))
                    {
                        updated = Regex.Replace(
                            updated,
                            @"(""stage""\s*:\s*"")" + Regex.Escape(fromF.Stage) + @"("")",
                            "$1" + targetStage.Replace("\\", "\\\\").Replace("$", "$$") + "$2",
                            RegexOptions.IgnoreCase);
                    }
                }
                waveIdx++;
                return updated;
            });
            return text;
        }

        private static string PatchBlock(string block, EventFighter from, EventFighter to)
        {
            if (from.CharacterFromPlayer && !to.CharacterFromPlayer && to.Character.Length > 0)
            {
                block = Regex.Replace(
                    block,
                    @"(""character""\s*:\s*)(?:param1|initSettings)\.playerSettings\[\d+\]\.character",
                    "$1\"" + to.Character.Replace("\\", "\\\\").Replace("$", "$$") + "\"");
            }
            else if (!from.CharacterFromPlayer && to.CharacterFromPlayer && from.Character.Length > 0)
            {
                var paramName = block.Contains("param1.") ? "param1" : "initSettings";
                block = Regex.Replace(
                    block,
                    "(\"character\"\\s*:\\s*)\"" + Regex.Escape(from.Character) + "\"",
                    "$1" + paramName + ".playerSettings[0].character",
                    RegexOptions.IgnoreCase);
            }
            else if (!from.CharacterFromPlayer && !to.CharacterFromPlayer
                && from.Character.Equals("random", StringComparison.OrdinalIgnoreCase)
                && to.Character.Length > 0
                && !to.Character.Equals("random", StringComparison.OrdinalIgnoreCase))
            {
                block = Regex.Replace(
                    block,
                    @"(""character""\s*:\s*)SSF2API\.getRandomCharacterID\(\s*\)",
                    "$1\"" + to.Character.Replace("\\", "\\\\").Replace("$", "$$") + "\"");
            }
            else if (!from.CharacterFromPlayer && !to.CharacterFromPlayer
                && from.Character.Length > 0
                && !from.Character.Equals(to.Character, StringComparison.OrdinalIgnoreCase))
            {
                block = Regex.Replace(
                    block,
                    "(\"character\"\\s*:\\s*\")" + Regex.Escape(from.Character) + "(\")",
                    "$1" + to.Character.Replace("\\", "\\\\").Replace("$", "$$") + "$2",
                    RegexOptions.IgnoreCase);
            }
            if (from.CostumeFromPlayer && to.Costume != -1)
            {
                block = Regex.Replace(
                    block,
                    "\"costume\"\\s*:\\s*(?:param1|initSettings)\\.playerSettings\\[0\\]\\.costume",
                    "\"costume\": " + to.Costume);
            }
            else if (!from.CostumeFromPlayer && from.Costume != to.Costume)
            {
                if (Regex.IsMatch(block, "\"costume\"\\s*:\\s*-?\\d+"))
                    block = Regex.Replace(block, "(\"costume\"\\s*:\\s*)-?\\d+", "${1}" + to.Costume);
                else
                    block = Regex.Replace(block, @"\}\s*\)\s*$", ", \"costume\": " + to.Costume + " })");
            }
            if (from.Human != to.Human)
                block = Regex.Replace(block, "(\"human\"\\s*:\\s*)(true|false)", "${1}" + (to.Human ? "true" : "false"));
            if (from.Level != to.Level)
                block = Regex.Replace(block, "(\"level\"\\s*:\\s*)\\d+", "${1}" + to.Level);
            if (from.Lives != to.Lives)
                block = Regex.Replace(block, "(\"lives\"\\s*:\\s*)\\d+", "${1}" + to.Lives);
            return block;
        }
    }
}

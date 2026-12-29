using System.Text.RegularExpressions;
using GruntWork.Core;

namespace GruntWork.Game;

internal sealed record CastingSuggestion(string Style, CastingVoice? Voice)
{
    public string Label => Voice == null ? Style : $"{Voice.Name}  /  {Style}";

    // Short casting briefs from the recruit bios. A small library can cover multiple roles.
    public static CastingSuggestion For(Recruit recruit, IEnumerable<CastingVoice> voices)
    {
        var (style, preferred, keywords) = recruit.Talent switch
        {
            Talent.Steady => ("Warm baritone", "George", "warm grounded mature baritone calm"),
            Talent.Cute => ("Sweet & bright", "Jessica", "sweet bright cute playful young"),
            Talent.Speedy => ("Fast & cocky", "Liam", "fast energetic young confident lively"),
            Talent.Hauler => ("Cheery bass", "Steve", "deep booming cheerful bass friendly"),
            Talent.Smith => ("Smoky alto", "Sarah", "smoky husky raspy alto expressive"),
            Talent.Medic => ("Soft & brisk", "Matilda", "soft reassuring gentle clear kind"),
            Talent.Scout => ("Light tenor", "Chris", "light clear youthful tenor curious"),
            Talent.Logger => ("Woody drawl", "Bill", "deep southern mature warm drawl"),
            Talent.Miner => ("Gravelly", "Clyde", "gravelly gruff raspy dry old"),
            Talent.Chef => ("Big laugh", "Harry", "booming warm animated jovial energetic"),
            Talent.Fletcher => ("Crisp & bright", "Alice", "precise bright crisp articulate clear"),
            Talent.Sprinter => ("Bouncy", "Laura", "upbeat high cheerful youthful energetic"),
            Talent.Sniper => ("Cool & low", "River", "low cool deadpan calm contralto"),
            Talent.Foreman => ("Gruff & firm", "Brian", "gruff raspy commanding strong authoritative"),
            Talent.Porter => ("Showman", "Charlie", "resonant theatrical charismatic animated bold"),
            Talent.Furnace => ("Cozy rumble", "George", "deep slow warm soothing breathy"),
            Talent.Lucky => ("Sly & quick", "Charlie", "playful witty quick charming cheeky"),
            Talent.Coach => ("Warm rasp", "Bill", "mature warm encouraging raspy weathered"),
            Talent.Trapper => ("Mischievous", "Liam", "mischievous playful young quick energetic"),
            Talent.Royal => ("Regal", "Lily", "elegant refined regal velvety theatrical"),
            Talent.Courier => ("Brisk", "Chris", "friendly fast bright conversational upbeat"),
            Talent.Mason => ("Steady bass", "Adam", "bass deep firm measured grounded"),
            Talent.Ranger => ("Airy & slow", "Bella", "airy soft mellow calm gentle"),
            Talent.Woodcutter => ("Fiery", "Laura", "bright energetic fierce young expressive"),
            Talent.Prospector => ("Creaky drawl", "Bill", "drawl southern old raspy animated"),
            Talent.Armorer => ("Fussy tenor", "Daniel", "precise tenor articulate nervous clear"),
            Talent.Brewer => ("Fizzy", "Jessica", "excited high bubbly playful energetic"),
            Talent.Archer => ("Smooth", "Callum", "smooth charming confident suave lilting"),
            Talent.Captain => ("Booming", "Brian", "loud booming commanding powerful bold"),
            Talent.Guardian => ("Deep & calm", "Adam", "deep quiet slow calm bass"),
            _ => throw new ArgumentOutOfRangeException(nameof(recruit))
        };

        var terms = keywords.Split(' ');
        int Score(CastingVoice voice)
        {
            var words = Regex.Split(voice.Name + " " + voice.Traits, @"[\W_]+");
            if (words[0].Equals(preferred, StringComparison.OrdinalIgnoreCase)) return terms.Length + 1;
            return words.Intersect(terms, StringComparer.OrdinalIgnoreCase).Count();
        }

        var match = voices.Select(voice => (Voice: voice, Score: Score(voice)))
            .Where(candidate => candidate.Score > 0)
            .OrderByDescending(candidate => candidate.Score)
            .ThenByDescending(candidate => candidate.Voice.Example != null)
            .FirstOrDefault();
        return new(style, match.Voice);
    }
}

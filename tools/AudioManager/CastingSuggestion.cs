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
            Talent.Steady => ("Deep orc growl", "Azgar the Cursed", "orc troll deep rough gravelly"),
            Talent.Cute => ("Playful & cheeky", "VALF - Child", "playful young sarcastic cheeky boyish"),
            Talent.Speedy => ("Fast & cocky", "Duchess", "fast commanding sophisticated confident lively"),
            Talent.Hauler => ("Cheery bass", "Steve", "deep booming cheerful bass friendly"),
            Talent.Smith => ("Comic rasp", "Ozzy", "quirky comic raspy animated expressive"),
            Talent.Medic => ("Soft & brisk", "Matilda", "soft reassuring gentle clear kind"),
            Talent.Scout => ("Light & curious", "Yuria", "light clear youthful witty curious"),
            Talent.Logger => ("Woody drawl", "Bill", "deep southern mature warm drawl"),
            Talent.Miner => ("Gravelly", "Clyde", "gravelly gruff raspy dry old"),
            Talent.Chef => ("Big laugh", "Harry", "booming warm animated jovial energetic"),
            Talent.Fletcher => ("Crisp & bright", "Alice", "precise bright crisp articulate clear"),
            Talent.Sprinter => ("Bouncy", "Laura", "upbeat high cheerful youthful energetic"),
            Talent.Sniper => ("Cool & low", "Jessica Anne Bogart", "low cool deadpan calm contralto"),
            Talent.Foreman => ("Gruff & firm", "Brian", "gruff raspy commanding strong authoritative"),
            Talent.Porter => ("Showman", "Charlie", "resonant theatrical charismatic animated bold"),
            Talent.Furnace => ("Viking rumble", "Bjorn", "deep booming gravelly viking warm"),
            Talent.Lucky => ("Sly & playful", "Elowen", "cheeky witty playful charming sly"),
            Talent.Coach => ("Warm rasp", "Bill", "mature warm encouraging raspy weathered"),
            Talent.Trapper => ("Theatrical mischief", "Seraphina", "mischievous playful theatrical sly dramatic"),
            Talent.Royal => ("Haughty & dry", "Lord Alistair", "aristocratic refined regal haughty posh"),
            Talent.Courier => ("Brisk", "Genie", "friendly fast bright comic upbeat"),
            Talent.Mason => ("Gruff Scottish bass", "Fjalar", "scottish dwarf gravelly gruff deep"),
            Talent.Ranger => ("Airy & slow", "Dio", "airy soft mellow calm gentle"),
            Talent.Woodcutter => ("Fiery", "Laura", "bright energetic fierce young expressive"),
            Talent.Prospector => ("Weathered pirate", "Tom - Pirate Character", "pirate gravelly weathered rough animated"),
            Talent.Armorer => ("Wry & gritty", "Emma - Wry, Gritty Hero", "precise gritty wry impatient dry"),
            Talent.Brewer => ("Fizzy", "Alan Ace", "excited quirky scientist playful energetic"),
            Talent.Archer => ("Smooth", "Aurora", "smooth charming confident elegant lilting"),
            Talent.Captain => ("Rallying commander", "Eryn", "military clear commanding powerful bold"),
            Talent.Guardian => ("Deep & calm", "Adam", "deep quiet slow calm bass"),
            _ => throw new ArgumentOutOfRangeException(nameof(recruit))
        };

        var terms = keywords.Split(' ');
        int Score(CastingVoice voice)
        {
            var words = Regex.Split(voice.Name + " " + voice.Traits, @"[\W_]+");
            if (voice.Name.StartsWith(preferred, StringComparison.OrdinalIgnoreCase) &&
                (voice.Name.Length == preferred.Length || !char.IsLetterOrDigit(voice.Name[preferred.Length])))
                return terms.Length + 1;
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

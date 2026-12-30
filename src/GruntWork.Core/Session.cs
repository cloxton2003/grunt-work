using System.Numerics;

namespace GruntWork.Core;

public enum Page { Title, Lobby, Check, Yard, Settings, Pause, Recovery, Results, Cards, Tavern, Achievements }
public enum Mode { Endless, Full, Campaign, Practice }

public sealed partial class Session(Preferences preferences, bool diagnostic = false, int seed = 37, bool preview = false)
{
    public Preferences Settings { get; } = preferences;
    public Party Team { get; } = new();
    public Controls Input { get; } = new();
    public string MenuDevice { get; private set; } = "WASD";
    public Page Page { get; private set; } = diagnostic ? Page.Check : Page.Title;
    public Mode Mode { get; private set; }
    public Keep Map { get; private set; }
    public bool Relaxed { get; private set; }
    public int Cursor { get; private set; }
    public Seat? Leaving { get; private set; }
    public Seat? InspectingBuild { get; private set; }
    public int BuildIndex { get; private set; }
    public bool CanDropOut => InspectingBuild == null && Page == Page.Pause && Team.Members.Count > 1 && Leaving == null;
    public bool Exit, Dirty;
    private Page previous, interrupted, settingsParent;
    private readonly Random seeds = new(seed);
    private static readonly (string Label, string Description)[] TitleEntries =
    [
        ("ENDLESS", "ONE BASE UNTIL IT FALLS"),
        ("FULL SIEGE", "HOLD ONE FORTRESS FOR 20 WAVES AND DEFEAT THE KING."),
        ("CAMPAIGN", "FIGHT THROUGH 20 WAVES AND ESCORT YOUR CART BETWEEN 3 FORTRESSES."),
        ("ACHIEVEMENTS", "EARN MEDALS AND SWITCH ON UNLOCKED CHEATS."),
        ("CONTROLLER CHECK", "TEST BUTTONS AND MOVEMENT ON KEYBOARDS, GAMEPADS AND PHONES."),
        ("SETTINGS", "ADJUST SOUND, MOTION, STICK DEAD ZONE AND DISPLAY."),
        ("QUIT", "EXIT TO DESKTOP.")
    ];
    public static readonly string[] Title = TitleEntries.Select(entry => entry.Label).ToArray();
    public string TitleDescription => Cursor == 0
        ? $"{TitleEntries[Cursor].Description} / BEST: {Settings.EndlessBest} STANDARD  /  {Settings.RelaxedBest} RELAXED"
        : TitleEntries[Cursor].Description;
    public static readonly string[] Pause = ["RESUME", "RESTART", "PASS CROWN", "SETTINGS", "LOBBY", "QUIT"];
    public static readonly string[] Options = ["SFX VOLUME", "MUSIC VOLUME", "MUTE", "REDUCED MOTION", "SHAKE", "DEAD ZONE", "WINDOWED", "DONE"];
    public static readonly string[] Results = ["PLAY AGAIN", "LOBBY", "TITLE"];
    public Command For(Seat seat) => seat.Device is string id ? Input.Frame.GetValueOrDefault(id) : default;
    private static int Wrap(int value, int count) => (value + count) % count;
    private void Go(Page page)
    {
        if (page is Page.Tavern or Page.Title)
        {
            foreach (var seat in Team.Members)
            {
                seat.Ready = seat.Inspecting = false;
                seat.Panel = LobbyPanel.Browse;
            }
        }
        InspectingBuild = null;
        Leaving = null;
        Page = page;
        Cursor = 0;
        Input.Guard();
    }

    public void Blur()
    {
        Input.Guard();
        if (Page is Page.Yard or Page.Cards)
        {
            previous = Page;
            Go(Page.Pause);
        }
    }

    public void Tick(IReadOnlyList<Reading> devices)
    {
        SpecialPicked = false;
        Input.Sample(devices, Settings.DeadZone / 100f);
        if (Team.Disconnect(Input))
        {
            if (Page is Page.Check or Page.Lobby or Page.Tavern or Page.Title or Page.Achievements)
            {
                foreach (var lost in Missing) Team.Drop(lost);
                if (Page == Page.Lobby && Team.Captain == null) Go(Page.Tavern);
            }
            else
            {
                if (Page != Page.Recovery) interrupted = Page;
                Go(Page.Recovery);
                return;
            }
        }
        if (Page == Page.Recovery) { Recover(); return; }
        Command lead;
        if (Team.Captain is Seat captain) lead = For(captain);
        else
        {
            var (device, command) = Input.Frame.FirstOrDefault(pair => pair.Value.Active);
            if (device != null) MenuDevice = device;
            lead = command;
        }
        switch (Page)
        {
            case Page.Title:
                Cursor = Wrap(Cursor + lead.Direction, Title.Length);
                if (!lead.A && !lead.Start) break;
                if (Cursor <= (int)Mode.Campaign)
                {
                    Mode = (Mode)Cursor;
                    Go(Page.Tavern);
                }
                else if (Cursor == 3) Go(Page.Achievements);
                else if (Cursor == 4) Go(Page.Check);
                else if (Cursor == 5) OptionsFrom(Page);
                else Exit = true;
                break;
            case Page.Achievements:
                BrowseAchievements(lead);
                break;
            case Page.Tavern:
            case Page.Lobby:
            case Page.Check:
                Lobby(lead);
                break;
            case Page.Settings:
                Configure(lead);
                break;
            case Page.Pause:
                if (InspectingBuild is Seat inspecting)
                {
                    var input = For(inspecting);
                    if (input.Info || input.Customize || input.B || input.Start || lead.B) InspectingBuild = null;
                    else BuildIndex = Wrap(BuildIndex + input.Direction, BuildCards(inspecting).Length);
                    break;
                }
                if (HandleDropOut(lead)) break;
                InspectingBuild = Team.Members.FirstOrDefault(s => For(s).Info || For(s).Customize);
                if (InspectingBuild != null) { BuildIndex = 0; break; }
                Cursor = Wrap(Cursor + lead.Direction, Pause.Length);
                if (lead.B || lead.Start || lead.A && Cursor == 0) Go(previous);
                else if (lead.A)
                    switch (Cursor)
                    {
                        case 1: Begin(); break;
                        case 2: Team.Pass(); Input.Guard(); break;
                        case 3: OptionsFrom(Page); break;
                        case 4: Go(Page.Tavern); break;
                        case 5: Exit = true; break;
                    }
                break;
            default:
                if (Team.Members.Any(s => For(s).Start) && Page != Page.Results) Blur();
                else Play(lead);
                break;
        }
    }

    public Upgrade[] BuildCards(Seat seat)
    {
        if (World == null) return [];
        var worker = World.Crew.Single(w => w.Seat == seat);
        return Catalog.Perks.Where(p => p.Tier is Tier.Trade or Tier.Mastery || worker.Has(p.Id) || World.BaseRank(p.Id) > 0)
            .OrderByDescending(p => worker.Has(p.Id) || World.BaseRank(p.Id) > 0)
            .ThenBy(p => p.Trade).ThenBy(p => p.Tier).ToArray();
    }

    private bool HandleDropOut(Command lead)
    {
        if (Leaving is Seat seat)
        {
            var answer = For(seat);
            // The captain can dismiss a stalled prompt, but only its owner can leave.
            if (answer.B || lead.B) Go(Page.Pause);
            else if (answer.A)
            {
                Abandon(seat);
                Go(Page.Pause);
            }
            return true;
        }

        if (!CanDropOut) return false;
        Leaving = Team.Members.FirstOrDefault(member => For(member).Setup);
        if (Leaving == null) return false;
        Input.Guard();
        return true;
    }

    public Seat[] Missing => Team.Members.Where(s => s.Device == null).ToArray();
    private void Recover()
    {
        var missing = Missing;
        foreach (var (id, cmd) in Input.Frame)
        {
            if (Team.Find(id) == null)
            {
                Cursor = Wrap(Cursor + cmd.Direction, missing.Length);
                if (cmd.A && Team.Reclaim(id, missing[Cursor]))
                {
                    if (missing.Length == 1) Go(interrupted);
                    else { Cursor = 0; Input.Guard(); }
                    return;
                }
            }
            else if (cmd.Start)
            {
                foreach (var seat in missing) Abandon(seat);
                Go(interrupted);
                return;
            }
        }
    }

    public bool AllReady => Team.Members.Count > 0 && Team.Members.All(s => s.Ready);

    private void Lobby(Command lead)
    {
        if (lead.B && Team.Captain == null) { Go(Page.Title); return; }
        if (Page == Page.Check && lead.Start)
        {
            foreach (var member in Team.Members.ToArray()) Team.Drop(member);
            Go(Page.Title);
            return;
        }
        var captain = Team.Captain;
        if (Page == Page.Tavern && lead.Setup && captain != null)
        {
            Go(Page.Title);
            return;
        }
        if (Page == Page.Lobby && captain is { Panel: LobbyPanel.Setup, Row: 3 } && lead.A && !lead.B)
        {
            Go(Page.Title);
            return;
        }
        if (Page == Page.Lobby && lead.B && captain is { Ready: false, Inspecting: false, Panel: LobbyPanel.Browse })
        {
            Go(Page.Tavern);
            return;
        }
        bool begin = Page == Page.Lobby && AllReady && (lead.A || lead.Start);
        foreach (var (id, cmd) in Input.Frame)
        {
            if (Team.Find(id) is not Seat seat)
            {
                if (Page != Page.Lobby && cmd.A) Team.Join(id);
                continue;
            }
            if (Page == Page.Tavern)
            {
                if (cmd.B) Team.Drop(seat);
                continue;
            }
            if (Page == Page.Lobby && seat.Panel == LobbyPanel.Browse && (cmd.Info || cmd.B && seat.Inspecting))
            {
                seat.Inspecting = seat.Character.IsUnlocked(Settings.Best) && !seat.Inspecting;
                continue;
            }
            if (Page == Page.Lobby && seat == captain && seat.Panel == LobbyPanel.Browse && cmd.Setup)
            {
                seat.Ready = false;
                seat.Panel = LobbyPanel.Setup;
                seat.Row = 0;
                continue;
            }
            if (Page == Page.Lobby && seat.Ready)
            {
                if (cmd.B) seat.Ready = false;
                continue;
            }
            if (Page == Page.Check)
            {
                if (cmd.B) Team.Drop(seat);
                else seat.Position = Vector2.Clamp(seat.Position + cmd.Move * 5, new(90, 506), new(1190, 590));
                continue;
            }
            switch (seat.Panel)
            {
                case LobbyPanel.Colours: EditColours(seat, cmd); break;
                case LobbyPanel.Setup: ConfigureLobby(seat, cmd); break;
                default: Browse(seat, cmd); break;
            }
        }
        if (Page == Page.Tavern && captain != null && captain == Team.Captain && (lead.A || lead.Start))
            Go(Page.Lobby);
        if (begin && captain == Team.Captain && AllReady) Begin();
    }

    private void Browse(Seat seat, Command cmd)
    {
        if (cmd.B) { Team.Drop(seat); return; }
        if (cmd.Direction != 0)
        {
            seat.RecruitIndex = Wrap(seat.RecruitIndex + cmd.X + cmd.Y * Roster.Columns, Roster.All.Length);
            seat.Profile = -1;
            seat.Look = seat.BaseLook;
        }
        if (!seat.Character.IsUnlocked(Settings.Best))
        {
            seat.Inspecting = false;
            return;
        }
        if (cmd.Customize)
        {
            seat.Panel = LobbyPanel.Colours;
            seat.Draft = seat.Look;
            seat.DraftProfile = seat.Profile;
            seat.Row = 0;
        }
        else if (cmd.A || cmd.Start)
        {
            seat.Inspecting = false;
            seat.Ready = true;
        }
    }

    private void EditColours(Seat seat, Command cmd)
    {
        if (cmd.B || cmd.A || cmd.Start)
        {
            seat.Panel = LobbyPanel.Browse;
            if (cmd.B) return;
            seat.Look = seat.Draft;
            seat.Profile = seat.DraftProfile;
            if (seat.Profile >= 0)
            {
                Settings.Profiles[seat.Profile] = seat.Look;
                Dirty = true;
            }
            return;
        }

        seat.Row = Wrap(seat.Row + cmd.Y, 3);
        if (cmd.X == 0) return;
        var look = seat.Draft;
        switch (seat.Row)
        {
            case 0: seat.Draft = look with { Skin = Wrap(look.Skin + cmd.X, 6) }; break;
            case 1: seat.Draft = look with { Coat = Wrap(look.Coat + cmd.X, 6) }; break;
            case 2:
                int next = seat.DraftProfile;
                do next = Wrap(next + 1 + cmd.X, Settings.Profiles.Length + 1) - 1;
                while (next >= 0 && Team.Members.Any(other => other != seat &&
                    (other.Profile == next || other.Panel == LobbyPanel.Colours && other.DraftProfile == next)));
                seat.DraftProfile = next;
                var colours = next < 0 ? seat.BaseLook : Settings.Profiles[next];
                seat.Draft = look with { Skin = colours.Skin, Coat = colours.Coat };
                break;
        }
    }

    private void ConfigureLobby(Seat seat, Command cmd)
    {
        if (cmd.B || cmd.Setup || cmd.A || cmd.Start)
        {
            seat.Panel = LobbyPanel.Browse;
            if (!cmd.B && cmd.A && seat.Row == 2) Team.Pass();
            return;
        }
        seat.Row = Wrap(seat.Row + cmd.Y, 4);
        if (cmd.X == 0) return;
        if (seat.Row == 0) Map = (Keep)Wrap((int)Map + cmd.X, Enum.GetValues<Keep>().Length);
        if (seat.Row == 1) Relaxed = !Relaxed;
    }

    private void OptionsFrom(Page parent) { settingsParent = parent; Go(Page.Settings); }
    private void Configure(Command cmd)
    {
        Cursor = Wrap(Cursor + cmd.Y, Options.Length);
        if (cmd.B || cmd.A && Cursor == Options.Length - 1) { Go(settingsParent); return; }
        int step = cmd.A ? 1 : cmd.X;
        if (step == 0) return;
        switch (Cursor)
        {
            case 0: Settings.Volume = Math.Clamp(Settings.Volume + step, 0, 10); break;
            case 1: Settings.MusicVolume = Math.Clamp(Settings.MusicVolume + step, 0, 10); break;
            case 2: Settings.Quiet = !Settings.Quiet; break;
            case 3: Settings.ReducedMotion = !Settings.ReducedMotion; break;
            case 4:
                int level = Wrap(Settings.ShakeLevel + step, 3);
                Settings.Shake = level > 0;
                Settings.ShakeStrength = Math.Max(1, level);
                break;
            case 5: Settings.DeadZone = Math.Clamp(Settings.DeadZone + step, 5, 40); break;
            case 6: Settings.Windowed = !Settings.Windowed; break;
        }
        Dirty = true;
    }

    public int RewardWave { get; private set; }
    public bool NewRecord { get; private set; }
    public WaveTally? Tally { get; private set; }
    public Siege? World { get; private set; }
    private int campaignClears;
    private void Begin()
    {
        Hands.Clear();
        Voting = false;
        Tally = null;
        RewardWave = 0;
        campaignClears = 0;
        Earned = Cheat.None;
        NewRecord = false;
        World = new(Team, Mode, Relaxed, seeds.Next(), Map, ActiveCheats);
        Go(Page.Yard);
    }
    private void Abandon(Seat seat)
    {
        Hands.Remove(seat.Number);
        World?.Remove(seat);
        Team.Drop(seat);
    }
    private void Play(Command lead)
    {
        if (Page == Page.Results)
        {
            Cursor = Wrap(Cursor + lead.Direction, Results.Length);
            if (lead.B) Go(Page.Tavern);
            else if (lead.A || lead.Start)
            {
                if (Cursor == 0) Begin();
                else if (Cursor == 1) Go(Page.Tavern);
                else
                {
                    foreach (var s in Team.Members.ToArray()) Team.Drop(s);
                    Go(Page.Title);
                }
            }
            return;
        }
        if (World == null) return;
        if (Page == Page.Cards) { Choose(World); return; }
        if (Tally != null)
        {
            World.Events.Clear();
            if (++Tally.Age >= WaveTally.Duration)
            {
                Tally = null;
                FinishWave(World);
            }
            return;
        }
        World.Tick(For);
        if (World.Endless && Ranked && (World.Cleared || World.Health == 0) && World.Score > Settings.Record(Relaxed))
        {
            if (Relaxed) Settings.RelaxedBest = World.Score;
            else Settings.EndlessBest = World.Score;
            NewRecord = Dirty = true;
        }
        if (World.Campaign) World = World.ResolveTerritory(Team, seeds);
        if (World.RetreatDestination != null) return;
        if (World.Health == 0) { Go(Page.Results); return; }
        if (!World.Cleared) return;
        if (World.Campaign)
        {
            // Retaking lost territory must not grant duplicate XP.
            if (World.Wave <= campaignClears) { World.Next(); return; }
            campaignClears = World.Wave;
        }
        RecordClear(World);
        if (!World.MaxLevel)
        {
            World.Throws.Clear();
            Tally = World.CollectOverstock();
        }
        else FinishWave(World);
    }

    private void FinishWave(Siege world)
    {
        if (world.FinalWave) Go(Page.Results);
        else if (world.NeedsCards || world.VoteDue) Cards(world);
        else world.Next();
    }
}

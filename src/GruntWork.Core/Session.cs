using System.Numerics;

namespace GruntWork.Core;

public enum Page { Title, Lobby, Check, Yard, Settings, Pause, Recovery, Results, Cards, Vote }
public enum Mode { Quick, Full, Practice }

public sealed partial class Session(Preferences preferences, bool diagnostic = false, int seed = 37)
{
    public Preferences Settings { get; } = preferences;
    public Party Team { get; } = new();
    public Controls Input { get; } = new();
    public Page Page { get; private set; } = diagnostic ? Page.Check : Page.Title;
    public Mode Mode { get; private set; }
    public Keep Map { get; private set; }
    public bool Relaxed { get; private set; }
    public int Cursor { get; private set; }
    public bool Exit, Dirty;
    private Page previous, interrupted, settingsParent;
    private readonly Random seeds = new(seed);
    public static readonly string[] Title = ["QUICK SIEGE", "FULL SIEGE", "PRACTICE", "CONTROLLER CHECK", "SETTINGS", "QUIT"];
    public static readonly string[] Pause = ["RESUME", "RESTART", "PASS CROWN", "SETTINGS", "LOBBY", "QUIT"];
    public static readonly string[] Options = ["VOLUME", "MUTE", "REDUCED MOTION", "SHAKE", "DEAD ZONE", "WINDOWED", "DONE"];
    public static readonly string[] Results = ["PLAY AGAIN", "LOBBY", "TITLE"];
    public Command For(Seat seat) => seat.Device is string id ? Input.Frame.GetValueOrDefault(id) : default;
    private static int Wrap(int value, int count) => (value + count) % count;
    private void Go(Page page)
    {
        if (page == Page.Lobby)
            foreach (var seat in Team.Members) seat.Ready = false;
        Page = page;
        Cursor = 0;
        Input.Guard();
    }

    public void Blur()
    {
        Input.Guard();
        if (Page is Page.Yard or Page.Cards or Page.Vote)
        {
            previous = Page;
            Go(Page.Pause);
        }
    }

    public void Tick(IReadOnlyList<Reading> devices)
    {
        Input.Sample(devices, Settings.DeadZone / 100f);
        if (Team.Disconnect(Input))
        {
            if (Page is Page.Check or Page.Lobby or Page.Title)
            {
                foreach (var lost in Missing) Team.Drop(lost);
            }
            else
            {
                if (Page != Page.Recovery) interrupted = Page;
                Go(Page.Recovery);
                return;
            }
        }
        if (Page == Page.Recovery) { Recover(); return; }
        Command lead = Team.Captain is Seat captain ? For(captain) : Input.Frame.Values.FirstOrDefault(c => c.Active);
        switch (Page)
        {
            case Page.Title:
                Cursor = Wrap(Cursor + lead.Direction, Title.Length);
                if (!lead.A && !lead.Start) break;
                if (Cursor < 3)
                {
                    Mode = (Mode)Cursor;
                    Go(Page.Lobby);
                }
                else if (Cursor == 3) Go(Page.Check);
                else if (Cursor == 4) OptionsFrom(Page);
                else Exit = true;
                break;
            case Page.Lobby:
            case Page.Check:
                Lobby(lead);
                break;
            case Page.Settings:
                Configure(lead);
                break;
            case Page.Pause:
                Cursor = Wrap(Cursor + lead.Direction, Pause.Length);
                if (lead.B || lead.Start || lead.A && Cursor == 0) Go(previous);
                else if (lead.A)
                    switch (Cursor)
                    {
                        case 1: Begin(); break;
                        case 2: Team.Pass(); Input.Guard(); break;
                        case 3: OptionsFrom(Page); break;
                        case 4: Go(Page.Lobby); break;
                        case 5: Exit = true; break;
                    }
                break;
            default:
                if (Team.Members.Any(s => For(s).Start) && Page != Page.Results) Blur();
                else Play(lead);
                break;
        }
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
                foreach (var seat in missing) { Abandon(seat); Team.Drop(seat); }
                Go(interrupted);
                return;
            }
        }
    }

    public Seat? Browsing { get; private set; }
    public int Preview { get; private set; }

    private void Browse(Seat seat)
    {
        var cmd = For(seat);
        if (!Team.Members.Contains(seat) || cmd.B)
        {
            Browsing = null;
            Input.Guard();
            return;
        }
        Preview = Wrap(Preview + cmd.X + cmd.Y * Roster.Columns, Roster.All.Length);
        if (!cmd.A || Roster.All[Preview].Wave > Settings.Best) return;
        if (Preview != seat.RecruitIndex) RecruitSeat(seat, Preview);
        Browsing = null;
        Input.Guard();
    }

    private static void RecruitSeat(Seat seat, int index)
    {
        seat.RecruitIndex = index;
        seat.Profile = -1;
        seat.Look = seat.Character.Look;
    }

    public bool AllReady => Team.Members.Count > 0 && Team.Members.All(s => s.Ready);

    private void Lobby(Command lead)
    {
        if (Browsing is Seat active) { Browse(active); return; }
        if (lead.B && Team.Captain == null) { Go(Page.Title); return; }
        if (Page == Page.Check && lead.Start)
        {
            foreach (var member in Team.Members.ToArray()) Team.Drop(member);
            Go(Page.Title);
            return;
        }
        var captain = Team.Captain;
        bool begin = Page == Page.Lobby && AllReady && (lead.A || lead.Start);
        foreach (var (id, cmd) in Input.Frame)
        {
            if (Team.Find(id) is not Seat seat)
            {
                if (cmd.A) Team.Join(id);
                continue;
            }
            if (Page == Page.Lobby && seat.Ready)
            {
                if (cmd.B) seat.Ready = false;
                continue;
            }
            if (cmd.B) { Team.Drop(seat); continue; }
            if (Page == Page.Check)
                seat.Position = Vector2.Clamp(seat.Position + cmd.Move * 5, new(90, 506), new(1190, 590));
            else if (cmd.Start || seat.Row == 4 && cmd.A)
                seat.Ready = seat.Character.Wave <= Settings.Best;
            else if (seat.Row == 0 && cmd.A)
            {
                Browsing = seat;
                Preview = seat.RecruitIndex;
                Input.Guard();
                return;
            }
            else Dress(seat, cmd);
        }
        if (begin && captain == Team.Captain && AllReady) Begin();
    }

    private void Dress(Seat seat, Command cmd)
    {
        if (seat != Team.Captain && seat.Row >= 5) seat.Row = 4;
        seat.Row = Wrap(seat.Row + cmd.Y, seat == Team.Captain ? 8 : 5);
        int step = cmd.A ? 1 : cmd.X;
        if (step == 0) return;
        var look = seat.Look;
        switch (seat.Row)
        {
            case 0:
                RecruitSeat(seat, Wrap(seat.RecruitIndex + step, Roster.All.Length));
                return;
            case 1:
                int next = seat.Profile;
                do next = Wrap(next + 1 + step, 7) - 1;
                while (next >= 0 && Team.Members.Any(s => s != seat && s.Profile == next));
                seat.Profile = next;
                var colors = next == -1 ? seat.Character.Look : Settings.Profiles[next];
                seat.Look = seat.Character.Look with { Skin = colors.Skin, Coat = colors.Coat };
                return;
            case 2: look = look with { Skin = Wrap(look.Skin + step, 6) }; break;
            case 3: look = look with { Coat = Wrap(look.Coat + step, 6) }; break;
            case 4: return;
            case 5:
                if (seat == Team.Captain) Map = (Keep)Wrap((int)Map + step, Enum.GetValues<Keep>().Length);
                return;
            case 6: if (seat == Team.Captain) Relaxed = !Relaxed; return;
            case 7: if (seat == Team.Captain) { Team.Pass(); Input.Guard(); } return;
        }
        if (seat.Character.Wave > Settings.Best) return;
        seat.Look = look;
        if (seat.Profile >= 0) { Settings.Profiles[seat.Profile] = look; Dirty = true; }
    }

    private void OptionsFrom(Page parent) { settingsParent = parent; Go(Page.Settings); }
    private void Configure(Command cmd)
    {
        Cursor = Wrap(Cursor + cmd.Y, Options.Length);
        if (cmd.B || cmd.A && Cursor == 6) { Go(settingsParent); return; }
        int step = cmd.A ? 1 : cmd.X;
        if (step == 0) return;
        switch (Cursor)
        {
            case 0: Settings.Volume = Math.Clamp(Settings.Volume + step, 0, 10); break;
            case 1: Settings.Quiet = !Settings.Quiet; break;
            case 2: Settings.ReducedMotion = !Settings.ReducedMotion; break;
            case 3: Settings.Shake = !Settings.Shake; break;
            case 4: Settings.DeadZone = Math.Clamp(Settings.DeadZone + step, 5, 40); break;
            case 5: Settings.Windowed = !Settings.Windowed; break;
        }
        Dirty = true;
    }

    public int RewardWave { get; private set; }
    public Siege? World { get; private set; }
    private void Begin()
    {
        Hands.Clear();
        ballot = [];
        RewardWave = 0;
        World = new(Team, Mode, Relaxed, seeds.Next(), Map);
        Go(Page.Yard);
    }
    private void Abandon(Seat seat)
    {
        Hands.Remove(seat.Number);
        World?.Remove(seat);
    }
    private void Play(Command lead)
    {
        if (Page == Page.Results)
        {
            Cursor = Wrap(Cursor + lead.Direction, Results.Length);
            if (lead.B) Go(Page.Lobby);
            else if (lead.A || lead.Start)
            {
                if (Cursor == 0) Begin();
                else if (Cursor == 1) Go(Page.Lobby);
                else
                {
                    foreach (var s in Team.Members.ToArray()) Team.Drop(s);
                    Go(Page.Title);
                }
            }
            return;
        }
        if (World == null) return;
        if (Page is Page.Cards or Page.Vote) { Choose(World); return; }
        World.Tick(For);
        if (World.Health == 0) { Go(Page.Results); return; }
        if (!World.Cleared) return;
        bool record = Settings.Reward(World.Wave);
        RewardWave = record ? World.Wave : 0;
        Dirty |= record;
        if (World.Wave == World.LastWave) Go(Page.Results);
        else Cards(World);
    }
}

using GruntWork.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GruntWork.Game;

internal sealed partial class Workshop : Microsoft.Xna.Framework.Game
{
    internal Func<Slot, AudioSource> ResolveAudio { get; init; } = new AudioSources(AppContext.BaseDirectory).Resolve;
    private readonly GraphicsDeviceManager display;
    internal const int YardTicksPerSecond = Siege.TickRate;
    private readonly Hardware hardware = new();
    private readonly SaveFile save;
    private readonly SteamAchievements? steam;
    private readonly Session session;
    private Ink? ink;
    private Picture? picture;
    private SpriteBatch? batch;
    private RenderTarget2D? stage;
    private bool windowed, saveFailed;
    private readonly bool capture, captureTrades;
    private int frames;
    private readonly System.Diagnostics.Stopwatch watch = new();
    private int measured;
    private readonly Playback demo;
    private readonly HashSet<string> recorded = [];
    private Foley? audio;
    private readonly SupplyCalls calls = new();
    private readonly SpeechDucking ducking = new();
    private MusicPlayer? music, ambience;
    private VoicePlayer? voices;
    public Workshop(string[] args, SaveFile? saveFile = null, SteamAchievements? steam = null)
    {
        this.steam = steam;
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GruntWork");
        // Never award another Steam account the previous player's local medals on a shared PC.
        if (steam != null) folder = Path.Combine(folder, "Steam", steam.Account);
        save = saveFile ?? new(folder);
        display = new(this) { HardwareModeSwitch = false, SynchronizeWithVerticalRetrace = true };
        capture = args.Contains("--capture");
        captureTrades = capture && args.Contains("--trades");
        bool preview = args.Contains("--preview-cheats");
        demo = new(full: !preview, campaign: args.Contains("--campaign") || args.Contains("--expedition"));
        session = new(capture ? new() : save.Load(), args.Contains("--input-test"), capture ? 19 : Environment.TickCount,
            preview: preview);
        Window.Title = "Grunt Work";
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 60);
        MaxElapsedTime = TimeSpan.FromMilliseconds(100);
        Deactivated += (_, _) => { if (!capture) session.Blur(); };
        Activated += (_, _) => ResetElapsedTime();
    }
    protected override void Initialize()
    {
        Resize();
        base.Initialize();
    }
    private void Resize()
    {
        windowed = session.Settings.Windowed;
        var desktop = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
        Window.IsBorderless = !windowed;
        display.PreferredBackBufferWidth = windowed ? Math.Min(1280, desktop.Width - 64) : desktop.Width;
        display.PreferredBackBufferHeight = windowed ? Math.Min(720, desktop.Height - 100) : desktop.Height;
        display.ApplyChanges();
        Window.Position = windowed ? new(30, 35) : Point.Zero;
    }
    protected override void LoadContent()
    {
        audio = new(ResolveAudio);
        if (!capture)
        {
            music = new(ResolveAudio, Bus.Music);
            ambience = new(ResolveAudio, Bus.Ambience);
            voices = new(ResolveAudio);
        }
        batch = new(GraphicsDevice);
        ink = new(GraphicsDevice);
        picture = new(ink, session);
        stage = new(GraphicsDevice, 1280 * Ink.Resolution, 720 * Ink.Resolution);
    }
    protected override void Update(GameTime gameTime)
    {
        if (captureTrades) return;
        float seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
        float speechGain = ducking.Update(seconds, voices?.Speaking == true);
        music?.Update(session, seconds, speechGain);
        ambience?.Update(session, seconds, speechGain);
        if (!IsActive && !capture) { ResetElapsedTime(); return; }
        if (hardware.Poll(session, capture) && !capture)
        {
            session.Settings.Windowed = !windowed;
            session.Dirty = true;
            session.Input.Guard();
        }
        int ticks = capture && session.Page == Page.Yard && (session.World?.Wave != 4 || session.World.Clock < 600 || measured >= 361) ? 24 : 1;
        if (capture && session.Page == Page.Yard && session.World?.Campaign == true)
            ticks = session.World.Road != null ? 16 : 120;
        for (int i = 0; i < ticks; i++)
        {
            Step(seconds);
            if (session.Page != Page.Yard) break;
            if (capture && TallyFrame() != null) break;
        }
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / (session.Page == Page.Yard ? YardTicksPerSecond : 60));
        if (session.Settings.Windowed != windowed) Resize();
        steam?.Update(session, gameTime.TotalGameTime);
        if (session.Dirty && !capture && !session.Preview)
        {
            saveFailed = !save.Write(session.Settings);
            session.Dirty = false;
        }
        if (session.Exit) Exit();
    }
    private void Step(float seconds)
    {
        audio?.Step();
        var before = session.Page;
        float callSeconds = 0;
        var previousWorld = session.World;
        var previousMedals = session.Settings.Medals;
        picture?.Toasts.Advance(seconds);
        session.Tick(capture && session.Page != Page.Check ? demo.Step(session) : hardware.Devices);
        audio?.UpdateMenu(session);
        // Earned stays set through settlement and card selection. Only announce the award edge.
        var earned = session.Settings.Medals & ~previousMedals;
        if (earned != Cheat.None) picture?.Toasts.Enqueue(earned);
        if (before == Page.Yard && session.World is Siege world && session.Page != Page.Pause && session.Page != Page.Recovery)
        {
            if (previousWorld != world) picture?.ResetEffects();
            picture?.Animate(world);
            if (session.Tally is { } tally && !session.Settings.ReducedMotion)
            {
                for (int i = 0; i < tally.Pickups.Count; i++)
                    if (tally.Age == CollectionTiming.Arrival(tally, i))
                        audio?.Play(Sound.Pickup, session.Settings);
            }
            if (world.Road == null && world.Clock == -599) audio?.Play(Sound.Horn, session.Settings);
            foreach (var fx in world.Events)
            {
                if (fx.Sound != Sound.WaveStart)
                {
                    audio?.Play(fx.Sound, session.Settings, fx.Position.X);
                    continue;
                }
                var warning = audio?.Shout(Slot.Effect(Sound.WaveStart), session.Settings);
                callSeconds = warning?.Seconds ?? 0;
                picture?.ShowWarning(warning?.Caption);
            }
            if (session.Page == Page.Yard && world.Road == null && calls.Step(world) is SupplyCall call)
            {
                float pan = (call.Destination.At.X - 640) / 1500;
                var shout = audio?.Shout(Slot.Call(call.Item), session.Settings, pan);
                callSeconds = Math.Max(callSeconds, shout?.Seconds ?? 0);
                picture?.ShowCall(call, shout?.Caption);
            }
        }
        if (callSeconds > 0) ducking.StartCall(callSeconds);
        voices?.Step(session, before, callSeconds > 0);
        if (before != Page.Yard && session.Page == Page.Yard) picture?.ResetEffects();
        if (session.SpecialPicked || before == Page.Yard && session.Page is Page.Cards or Page.Results && session.World?.Health > 0)
            audio?.Reward(session.Settings);
        else if (before != session.Page || before != Page.Yard && session.Input.Frame.Values.Any(c => c.A || c.Customize || c.Setup || c.Info)) audio?.Play(Sound.Lock, session.Settings);
    }
    protected override void Draw(GameTime gameTime)
    {
        if (stage == null || batch == null || picture == null || ink == null) return;
        if (captureTrades)
        {
            CaptureTrades(ink, stage, batch);
            Exit();
            return;
        }
        GraphicsDevice.SetRenderTarget(stage);
        ink.Begin();
        picture.Draw(hardware.Devices, steam?.Synced);
        hardware.Phones.Draw(ink, session.Page);
        if (saveFailed && session.Page != Page.Yard) ink.Label("SAVE FAILED", 640, 7, 2, Ink.Red);
        ink.End();
        GraphicsDevice.SetRenderTarget(null);
        if (capture && session.Preview && frames == 0)
            SteamMedalExport.Write(GraphicsDevice, ink, picture);
        if (capture) Record(stage, batch);
        GraphicsDevice.Clear(Color.Black);
        var vp = GraphicsDevice.Viewport;
        float scale = Math.Min(vp.Width / 1280f, vp.Height / 720f);
        int w = (int)(1280 * scale), h = (int)(720 * scale);
        batch.Begin(samplerState: SamplerState.LinearClamp);
        int shake = session.Page == Page.Yard && !session.Settings.ReducedMotion
            ? picture.Shake % 3 * session.Settings.ShakeLevel : 0;
        batch.Draw(stage, new Rectangle((vp.Width - w) / 2, (vp.Height - h) / 2 - shake, w, h + shake), Color.White);
        batch.End();

    }
    private string? TallyFrame() => session.Tally switch
    {
        { Age: 45, TotalXp: > 0 } when !recorded.Contains("Overstock") => "Overstock",
        { Age: 90 } tally when session.World?.PickTarget > tally.StartingLevel && !recorded.Contains("LevelUp") => "LevelUp",
        _ => null
    };

    private void Record(RenderTarget2D texture, SpriteBatch renderer)
    {
        frames++;
        string name = session.Page.ToString();
        if (session.Page == Page.Achievements && session.ActiveCheats.HasFlag(Cheat.GiantGoods)) name = "CheatsOn";
        if (session.Page == Page.Tavern && session.Team.Members.Count > 0) name = "TavernCrew";
        if (session.Page == Page.Yard && session.World is Siege yard)
        {
            if (session.Tally != null)
            {
                if (TallyFrame() is string frame && recorded.Add(frame)) SaveFrame(texture, renderer, frame, 720);
                return;
            }
            if (yard.FlightTicks is > 6 and < 31 && recorded.Add("Catapult"))
                SaveFrame(texture, renderer, "Catapult", 720);
            if (yard.Enemies.Any(e => e.SpecialTicks > 0) && recorded.Add("Windup"))
                SaveFrame(texture, renderer, "Windup", 720);
            if (yard.Campaign)
            {
                if (!yard.Rebuilding && !yard.Packing && yard.Road == null && yard.Clock >= 120 &&
                    recorded.Add(yard.Map.ToString()))
                    SaveFrame(texture, renderer, yard.Map.ToString(), 1440);
                if (yard.Road is { } road)
                {
                    string? scene = road.Stop switch
                    {
                        RoadStop.Tree when road.Work >= 2 => "Canyon",
                        RoadStop.Bridge when road.Planks == 1 => "Bridge",
                        _ when road.FallingRock is { Progress: > .45f } => "Rockslide",
                        _ when road.Bridge.Y is > 550 and < 620 => "Crossing",
                        _ when road.Distance > Expedition.Ambush + 28 && road.Escorts.All(e => e.SniperLife > 0) => "Ambush",
                        _ when road.CampInReach && road.Camp.Y > 273 => "Camp",
                        _ => null
                    };
                    if (scene != null && recorded.Add(scene)) SaveFrame(texture, renderer, scene, 1440);
                }
                if (yard.Rebuilding && recorded.Add("Rebuild"))
                    SaveFrame(texture, renderer, "Rebuild", 720);
                if (yard.BaseNumber > 1 && !yard.Rebuilding && recorded.Add("Secured"))
                    SaveFrame(texture, renderer, "Secured", 720);
                if (yard.Packing && recorded.Add("Packing")) SaveFrame(texture, renderer, "Packing", 720);
                if (yard.Enemies.Any(e => e.Type == Foe.King) && recorded.Add("King"))
                    SaveFrame(texture, renderer, "King", 720);
                if (frames > 2000) Exit();
                return;
            }
            name += yard.Wave;
            if (session.Preview && yard.Clock > 600)
            {
                SaveFrame(texture, renderer, "CheatPreview", 720);
                Exit();
                return;
            }
            if (yard.Incoming is { Kind: Missile.Boulder } shot && yard.Clock - shot.Launch >= shot.Flight / 2
                && recorded.Add("Boulder")) SaveFrame(texture, renderer, "Boulder", 720);
            if (yard.Crew.Any(w => w.Repairing != null) && recorded.Add("Repair"))
                SaveFrame(texture, renderer, "Repair", 720);
            if (yard.Wave == 1)
            {
                foreach (var worker in yard.Crew)
                {
                    if (worker.Focus is not { Job: Job.Gather } source || worker.Stroke == 0) continue;
                    string pose = worker.Stroke switch
                    {
                        >= .4f and <= .55f => "Lift",
                        >= Worker.Contact and < .85f => "Strike",
                        _ => ""
                    };
                    string action = source.Item + pose;
                    if (pose.Length > 0 && recorded.Add(action)) SaveFrame(texture, renderer, action, 720);
                }
            }
            if (yard.Wave == 4 && yard.Clock >= 600 && measured <= 360)
            {
                if (measured == 0) watch.Restart();
                if (measured++ == 360)
                {
                    watch.Stop();
                    var vp = GraphicsDevice.Viewport;
                    File.WriteAllText(Path.Combine(Path.GetTempPath(), "grunt-fps.log"),
                        $"{vp.Width}x{vp.Height} 360 draws in {watch.Elapsed.TotalSeconds:F3}s = {360 / watch.Elapsed.TotalSeconds:F2} fps");
                }
            }
            if (yard.Clock < 0) name += "prep";
            else if (yard.Clock < (yard.Wave == 5 ? 910 : 550)) return;
        }
        if (session.Page == Page.Lobby && session.Team.Members.Count < 5) return;
        if (session.Page == Page.Lobby && session.Team.Members.Any(s => s.RecruitIndex == 3)) name = "Gallery";
        if (session.Team.Members.Any(s => s.Panel == LobbyPanel.Colours)) name = "Customize";
        if (session.Page == Page.Lobby && session.AllReady) name = "Ready";
        if (recorded.Add(name))
        {
            SaveFrame(texture, renderer, name, 720);
            if (name is "Lobby" or "Yard4" or "Yard5" or "Cards" or "Results")
            {
                SaveFrame(texture, renderer, name + "-1080", 1080);
                SaveFrame(texture, renderer, name + "-2160", 2160);
            }
        }
        if (session.Page is Page.Results or Page.Check || frames > 2000) Exit();
    }
    private void SaveFrame(Texture2D texture, SpriteBatch renderer, string name, int height)
    {
        int width = height * 16 / 9;
        using var tv = new RenderTarget2D(GraphicsDevice, width, height);
        GraphicsDevice.SetRenderTarget(tv);
        renderer.Begin(samplerState: SamplerState.LinearClamp);
        renderer.Draw(texture, new Rectangle(0, 0, width, height), Color.White);
        renderer.End();
        GraphicsDevice.SetRenderTarget(null);
        using var file = File.Create(Path.Combine(Path.GetTempPath(), $"grunt-{name}.png"));
        tv.SaveAsPng(file, width, height);
    }

    protected override void UnloadContent()
    {
        ambience?.Dispose();
        voices?.Dispose();
        music?.Dispose();
        audio?.Dispose();
        hardware.Phones.Dispose();
        stage?.Dispose();
        ink?.Dispose();
        batch?.Dispose();
    }
}

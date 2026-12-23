using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void WaterBarrel(int x, int y)
    {
        d.Sprite(docks, Barrel, x, y - 13, 31, 35);
        d.Oval(x, y - 25, 11, 5, Black);
        d.Oval(x, y - 25, 10, 4, 0x34bfff);
        d.Oval(x - 2, y - 26, 5, 1, Cream);
    }

    private void GateSplinters(Siege world)
    {
        int missing = world.MaxHealth - world.Health;
        for (int i = 0; i < 3 && missing * 3 > i * world.MaxHealth; i++)
        {
            int x = 614 + i * 26, y = 195 + i % 2 * 13;
            d.Rod(x, y - 23, x - 7, y, 4, 0x421e0e);
            d.Rod(x - 7, y, x + 6, y - 5, 4, 0x421e0e);
            d.Rod(x + 6, y - 5, x, y + 19, 4, 0x421e0e);
            d.Line(x - 10, y, x - 16, y - 14, 3, 0xffc271);
            d.Line(x + 9, y - 5, x + 16, y + 6, 3, Brass);
        }
    }

    private void GatePlank(int age)
    {
        int y = 201 + Math.Max(0, 5 - age) * 10;
        d.Rod(590, y + 7, 690, y - 7, 17, 0xb66931);
        d.Line(590, y + 1, 690, y - 13, 3, 0xffcb78);
        for (int side = -1; side <= 1; side += 2)
            d.Oval(640 + side * 39, y - side * 5, 4, 4, Slate);
        float lift = Math.Abs(MathF.Sin(age * MathF.PI / 9));
        d.Sprite(workshop, Hammer, 689, y - 10 - lift * 23, 44, 48, angle: lift - .7f);
    }

    private void Yard(Siege world)
    {
        if (world.Road is { } road)
        {
            NorthRoad(world, road);
            return;
        }
        DrawTerrain();
        Districts(world);
        YardBand(world);
        if (world.Map != Keep.Mudwall)
        {
            bool ice = world.Map == Keep.Frostfang;
            int cx = (int)world.TerrainCenter.X, cy = (int)world.TerrainCenter.Y;
            d.Opacity = .16f;
            d.Box(0, 0, 1280, 720, ice ? 0x90d9ffu : 0x496711);
            d.Opacity = .72f;
            d.Oval(cx, cy, Siege.TerrainWidth, Siege.TerrainHeight, ice ? 0x98dae9u : 0x56452a);
            for (int i = -4; i <= 4; i++)
            {
                int x = cx + 26 * i, y = cy + i * 17 % 39;
                if (ice) d.Line(x - 17, y + 6, x + 22, y - 7, 3, Cream);
                else d.Oval(x, y, 11, 6 + Wave(2, 13 + i), 0x86753e);
            }
            d.Opacity = 1;
            d.Label(ice ? "ICE" : "MUD", cx, cy - 8, 2);
        }
        if (world.ImpactTicks > 0)
        {
            int x = (int)world.Impact.X, y = (int)world.Impact.Y;
            d.Opacity = .42f;
            d.Oval(x, y, Siege.BlastRadius, Siege.BlastRadius, Black);
            d.Opacity = 1;
            for (int i = -2; i <= 2; i++)
                d.Oval(x + i * 27, y + i * i * 9 - 20, 14, 10, Slate);
        }
        for (int i = 0; i < world.Fort(Fortress.Gate); i++)
        {
            int y = 149 + i * 17;
            d.Rod(586, y, 694, y, 7, Slate);
            d.Oval(591, y, 3, 3, Gold);
            d.Oval(689, y, 3, 3, Gold);
        }
        GateSplinters(world);
        foreach (var tower in world.Towers) Tower(world, tower);
        d.YardAnchor(640, 135);
        if (world.Traps.Count > 0 || world.FireTicks > 0)
        {
            int radius = 26 + 9 * (world.FireTicks > 0 ? world.FireLevel : world.Traps.Peek());
            d.Opacity = .68f;
            d.Oval(640, 135, 144, radius, Red);
            d.Oval(640, 135, 141, radius - 3, 0x512d29);
            d.Opacity = 1;
            if (world.FireTicks > 0)
                for (int i = -6; i <= 6; i++) Flame(640 + i * 21, 132 + Wave(9, 4 + i * i), 17);
        }
        foreach (var enemy in world.Enemies.OrderBy(e => e.Distance)) EnemyArt(enemy);
        foreach (var machine in world.Machines)
            if (world.Wave >= machine.Recipe.Wave || world.HasCaravan) Station(world, machine);
        foreach (var pad in world.Pads) if (world.Active(pad)) Dock(world, pad);
        if (world.Fort(Fortress.Chute) > 0)
        {
            int direction = world.Machines[0].Recipe.Side;
            int source = direction == 1 ? 176 : 1104;
            d.YardAnchor(source + direction * 66, 560);
            d.Rod(source, 560, source + direction * 132, 560, 18, 0x57352b);
            Goods(Item.Ore, source + direction * Math.Max(0, world.ChuteTimer - 480) * 132 / 120, 560);
        }
        if (!world.Rebuilding && world.Wave == 1 && world.Clock < 0 && world.Crew.All(w => w.Delivered == 0))
        {
            float t = game.Settings.ReducedMotion ? .5f : Math.Clamp((world.Clock + 600) % 172 / 112f, 0, 1);
            var start = world.Pads.First(p => p.Job == Job.Output && p.Item == Item.Arrows).At;
            var towerPad = world.Pads.First(p => p.Job == Job.Tower && p.Side == (start.X < 640 ? -1 : 1));
            var at = System.Numerics.Vector2.Lerp(start, towerPad.At, t);
            int x = (int)at.X, y = (int)at.Y;
            d.YardAnchor(x, y);
            d.Opacity = .55f;
            Orc(Outfit.Default(0), x, y, 9, Wave(4, 4));
            Goods(Item.Arrows, x, y - 19, 22);
            d.Opacity = 1;
        }
        foreach (var worker in world.Crew.OrderBy(w => w.Position.Y)) Grunt(world, worker);
        foreach (var worker in world.Crew) PlayerMarker(world, worker);
        Hud(world);
        d.End();
        d.Begin();
        DrawEffects();
        DrawBombardment(world);
        DrawCall();
        foreach (var flight in world.Throws)
        {
            if (flight.Age < 0) continue;
            float t = game.Settings.ReducedMotion ? 1 : flight.Age / 15f;
            float glide = t * t * (3 - 2 * t);
            var at = System.Numerics.Vector2.Lerp(flight.From, flight.To, glide);
            float lift = Math.Min(65, 24 + System.Numerics.Vector2.Distance(flight.From, flight.To) * .16f);
            float height = 48 * (1 - t) + 10 + lift * 4 * t * (1 - t);
            Goods(flight.Item, (int)at.X, (int)(at.Y - height), (int)(20 - 9 * t * t));
        }
        if (world.IncidentTicks > 0)
        {
            d.Panel(443, 678, 394, 38);
            d.Text(world.Incident, 640, 687, 3, Gold, max: 366);
        }
        if (world.Spikes > 0) d.Label($"SPIKES {world.Spikes}", 146, 181, 2, Gold);
        if (world.Rebuilding)
        {
            d.Panel(428, 96, 424, 50);
            d.Text("BRING LOGS OR KITS TO THE GATE", 640, 112, 3, Gold, max: 395);
        }
        else if (world.Crew.Any(world.AtDeparture))
        {
            d.Panel(450, 100, 380, 39);
            ConfirmPrompt("GO NORTH", 618, 120);
        }
        else if (world.Packing)
        {
            d.Panel(415, 96, 450, 50);
            d.Text("STOCK CART / RETURN EMPTY-HANDED", 640, 112, 3, Gold, max: 424);
        }
        else if (world.Practice && world.TutorialHint is string hint)
        {
            d.Panel(305, 24, 670, 46);
            d.Text(hint, 640, 39, 2, Gold, max: 646);
        }
        else if (world.Clock < 0) ConfirmPrompt("THROW", 1120, 115);
    }

    private void Hud(Siege world)
    {
        d.YardAnchor(38, 23);
        d.Panel(38, 23, 240, 65);
        string heading = world.Practice ? "DRILLS" : $"WAVE {world.Wave}/{world.LastWave}";
        string detail = world.Practice ? "PRACTICE" : world.Relaxed ? "RELAXED" : "STANDARD";
        if (world.Campaign)
        {
            heading = world.Map.ToString().ToUpperInvariant();
            detail = world.Rebuilding ? "CAPTURED" : $"BASE {world.BaseNumber}  /  WAVE {world.Wave}/{world.LastWave}";
        }
        d.Text(heading, 158, 36, 3, Gold);
        d.Text(detail, 158, 63, 2);
        d.YardAnchor(1242, 23);
        d.Panel(1002, 23, 240, 65);
        int left = world.Clock < 0 ? -world.Clock : Siege.Duration - world.Clock;
        string title = world.Clock < 0 ? "PREP" : left > 0 ? "HOLD" : "FURY";
        const int rate = Workshop.YardTicksPerSecond;
        bool warning = world.Clock is >= 0 and < 2 * rate;
        string timer = world.Rebuilding ? $"REBUILD {world.Health}/{Siege.RebuildTarget}" :
            $"{title} {Math.Max(0, (left + rate - 1) / rate)}";
        if (world.Packing) timer = $"TO {world.Destination}".ToUpperInvariant();
        d.Text(timer, 1122, warning ? 34 : 44, 3, left < 10 * rate ? Gold : Cream, max: 218);
        if (warning) d.Text("ENEMIES AT THE GATE!", 1122, 61, 2, Gold, max: 212);
        d.YardAnchor(38, 23);
        d.Panel(38, 98, 240, 84);
        d.Text("GATE", 99, 113, 3);
        Meter(158, 146, 202, world.Health / (float)world.MaxHealth, world.Health < 55 ? Red : Teal, 14);
        if (world.Health > world.MaxHealth) Meter(158, 162, 202, (world.Health - world.MaxHealth) / (float)Siege.Armor, Gold, 7);
        d.Text(world.Health.ToString(), 216, 113, 3, world.Health > world.MaxHealth ? Gold : Cream);
    }

    private void Tower(Siege world, Archer tower)
    {
        int x = 640 + tower.Side * 290;
        d.YardAnchor(x, 158);
        int recoil = game.Settings.ReducedMotion ? 0 : tower.Recoil;
        int archer = x + tower.Side * recoil / 2;
        if (!tower.Building.Damaged && tower.Ammo == 0 && tower.Charge == 0) d.Label("AMMO!", x, 62 + Wave(3, 7), 2, Gold);
        for (int i = 0; i < world.Fort(Fortress.Magazine); i++)
            d.Box(x - 42 + 18 * i, 229, 13, 5, Gold);
        Shadow(archer, 158, 36, 10);
        Orc(Outfit.Default(tower.Side > 0 ? 1 : 0), archer, 158, 9, 0, 18, -tower.Side);
        int bow = archer - tower.Side * 26;
        d.Sprite(crew, new(1003, 930, 242, 324), bow, 127, 42, 56, tower.Side < 0, -tower.Side * .58f);
        d.Line(bow, 97, bow + tower.Side * recoil, 127, 1, Cream);
        d.Line(bow + tower.Side * recoil, 127, bow, 157, 1, Cream);
        WaterBarrel(x - tower.Side * 64, 159);
        FireDamage(tower.Building, x, 148);
        d.Panel(x - 51, 166, 102, 60);
        Goods(Item.Arrows, x - 20, 185, 13);
        d.Text(tower.Ammo == 0 ? "!!" : tower.Ammo.ToString(), x + 18, 174, 3, tower.Ammo == 0 ? Red : Cream);
        for (int i = 0; i < 4; i++) d.Box(x - 37 + 19 * i, 204, 16, 7, i < tower.Charge ? Gold : 0x736b5f);
    }

    private void Station(Siege world, Machine m)
    {
        var r = m.Recipe;
        int x = r.X, y = r.Y;
        d.YardAnchor(x, y);
        Shadow(x, y, 107, 19);
        d.Sprite(docks, Pallet, x, y + 11, 108, 49);
        for (int i = 0; i < world.Fort(Fortress.Gears); i++)
            d.Oval(x - 24 + i * 12, y + 12, 4, 4, Gold);
        bool running = !m.Building.Disabled && m.Jammed == 0 && m.Ready && m.Fits(world.Capacity);
        int beat = running ? Wave(7, 6) : 0;
        switch (r.Product)
        {
            case Item.Iron:
                d.Sprite(workshop, Forge, x, y - 37, 110, 94);
                if (!running)
                {
                    d.Opacity = .62f;
                    d.Oval(x, y - 20, 23, 15, Black);
                    d.Opacity = 1;
                    break;
                }
                d.Opacity = .18f + Wave(8, 5) * .01f;
                d.Oval(x, y - 20, 24, 16, Gold);
                for (int i = 0; i < 3; i++)
                {
                    int age = game.Settings.ReducedMotion ? i * 16 : (time + i * 16) % 48;
                    d.Opacity = .52f - age * .01f;
                    d.Oval(x + age / 2, y - 84 - age, 6 + age / 4, 5 + age / 5, Muted);
                }
                d.Opacity = 1;
                break;
            case Item.Arrows:
                d.Sprite(workshop, Rack, x, y - 33, 107, 89);
                if (running) Goods(Item.Arrows, x + 9, y - 37 + beat, 14);
                break;
            case Item.Kit:
                d.Sprite(workshop, Bench, x, y - 32, 112, 82);
                if (running) d.Sprite(workshop, Hammer, x - 12, y - 53 + beat, 37, 39, angle: beat * .09f);
                break;
            case Item.Oil:
                d.Sprite(workshop, Kettle, x, y - 34, 98, 90);
                if (!running) break;
                for (int i = -1; i <= 1; i++)
                    d.Oval(x + i * 10, y - 39 - Math.Abs(Wave(6, i + 4)), 3, 3, Gold);
                break;
        }
        WaterBarrel(x - r.Side * 62, y - 48);
        if (m.Building.Disabled)
        {
            FireDamage(m.Building, x, y - 18);
            return;
        }
        if (m.Jammed > 0)
        {
            for (int i = 0; i < 4; i++)
            {
                int age = game.Settings.ReducedMotion ? i * 12 : (world.Clock + 600 + i * 12) % 48;
                d.Opacity = .83f - age * .015f;
                d.Oval(x + age / 4, y - 61 - age, 6 + age / 4, 6 + age / 4, Black);
            }
            d.Opacity = 1;
            d.Label("JAMMED", x, y - 102, 2, Red);
        }
        if (m.Progress > 0 || !m.Fits(world.Capacity))
            Meter(x, y + 9, 68, m.Progress, m.Fits(world.Capacity) ? Teal : Red, 5);
    }

    private static Pad? Suggested(Siege world, Worker worker)
    {
        var fletcher = world.Machines[1];
        var want = world.Health < 80 && world.Machines[2].Stock[(int)Item.Kit] > 0 ? Item.Kit :
            world.Machines[1].Stock[(int)Item.Arrows] + world.Reserve[(int)Item.Arrows] > 0 ? Item.Arrows :
            fletcher.Stock[(int)Item.Log] == 0 ? Item.Log :
            world.Machines[0].Stock[(int)Item.Iron] + world.Reserve[(int)Item.Iron] > 0 ? Item.Iron :
            world.Machines[0].Stock[(int)Item.Ore] == 0 ? Item.Ore : Item.None;
        return world.Pads.Find(p => p.Item == want && p.Job is Job.Gather or Job.Output);
    }

    private static int DisplayX(Siege world, Worker worker)
    {
        int overlap = world.Crew.Count(w => w.Seat.Number < worker.Seat.Number &&
            Math.Abs(w.Position.X - worker.Position.X) < 42 && Math.Abs(w.Position.Y - worker.Position.Y) < 82);
        int offset = (overlap % 2 == 0 ? -1 : 1) * ((overlap + 1) / 2) * 36;
        return Math.Clamp((int)worker.Position.X + offset, 35, 1245);
    }

    private void Grunt(Siege world, Worker worker)
    {
        bool drumming = world.Road == null && world.Drummer == worker;
        var position = drumming ? world.Band : worker.Position;
        int x = (int)position.X, y = (int)position.Y;
        d.YardAnchor(x, y);
        int n = worker.Seat.Number;
        if (!game.Settings.ReducedMotion && worker.Motion.LengthSquared() > .1f)
        {
            for (int i = 0; i < 3; i++)
            {
                int age = (time + i * 6) % 18;
                d.Opacity = .47f - age * .025f;
                d.Oval(x - (int)(age * 3 * worker.Motion.X), y - (int)(age * 3 * worker.Motion.Y) - age / 2,
                    3 + age / 4, 2 + age / 6, 0xc3925c);
            }
            d.Opacity = 1;
        }
        d.Oval(x, y, 38, 14, Black); d.Oval(x, y, 35, 12, Seats[n]); d.Oval(x, y, 29, 8, Black);
        if (drumming)
        {
            int beat = game.Settings.ReducedMotion ? 0
                : (int)Math.Round(10 * Math.Cos(Math.PI * world.DrumPhase / Siege.DrumInterval));
            Orc(worker.Seat.Look, x, y, worker.Character.Talent == Talent.Cute ? 8 : 10, arm: beat);
            WarDrum(x, y + 20, beat);
            x += 40;
        }
        else
        {
            x = DisplayX(world, worker);
            WorkingOrc(worker, x, y);
        }
        if (worker.Count > 0)
        {
            for (int i = 0; i < worker.Count; i++) Goods(worker.Cargo, x + (2 * i - worker.Count + 1) * 8, y - 11, 18);
            int countX = worker.Stroke > 0 && x < worker.Focus?.At.X ? x - 31 : x + 31;
            d.Oval(countX, y - 14, 14, 14, Black);
            d.Text(worker.Count.ToString(), countX, y - 23, 3);
        }
    }

    // Draw all markers after the crew so another worker's cargo cannot cover one.
    private void PlayerMarker(Siege world, Worker worker)
    {
        bool drumming = world.Road == null && world.Drummer == worker;
        var position = drumming ? world.Band : worker.Position;
        int x = (int)position.X, y = (int)position.Y;
        d.YardAnchor(x, y);
        int n = worker.Seat.Number;
        int markerX = drumming ? x : DisplayX(world, worker);
        if (world.Crew.Any(w => w != worker && Math.Abs(w.Position.X - x) < 45 && Math.Abs(w.Position.Y - y + 54) < 40))
            markerX = Math.Clamp(markerX + 45, 30, 1240);
        d.Mark(n, markerX, y - 100);
        if (worker.NoticeTicks > 0)
            d.Label(worker.Notice, Math.Clamp(markerX, 85, 1195), y - 139, 2, Gold, 164);
        if (worker.Sprint > 0)
            d.Label(">>", x - 38 * worker.Facing, y - 42, 2, Gold);
        if (worker.Progress > 0) Meter(x, y - 81, worker.Stroke > 0 ? 43 : 60, worker.Progress, Seats[n], 6);
        for (int i = 0; i < worker.Capacity; i++)
        {
            int pip = x + (2 * i - worker.Capacity + 1) * 5;
            d.Oval(pip, y + 12, 5, 5, Black);
            d.Oval(pip, y + 12, 3, 3, i < worker.Count ? Seats[n] : Muted);
        }
    }

    private void EnemyArt(Enemy e)
    {
        var position = Battlefield(e.Position);
        int x = (int)position.X, y = (int)position.Y;
        d.YardAnchor(x, y);
        if (e.Boss) { Boss(e, x, y); return; }
        Shadow(x, y, 25, 8);
        int step = Wave(3, 5);
        if (e.Type == Foe.Ogre)
        {
            Orc(new(3, 1, 5, 3), x, y, 10, step, e.Attack / 4);
            d.Sprite(tools, Mace, x + 39, y - 38 - e.Attack / 3, 52, 58);
            Meter(x, y - 90, 63, e.Life / e.Max, Red, 6);
            if (e.Attack > 0) Meter(x, y - 101, 63, (float)e.Attack / e.Windup, Gold, 7);
            return;
        }
        bool hound = e.Type == Foe.Hound;
        var unit = hound ? Wolf : e.Type == Foe.Shield ? Guard : Knight;
        int height = hound ? 45 : 60;
        d.Sprite(workshop, unit, x, y - height / 2 + step, 51, height, e.Lane > 0, step * .019f);
        if (e.Type == Foe.Sapper) d.Sprite(tools, Pick, x + 19, y - 32, 30, 34);
        if (e.Attack > 0) Meter(x, y - 68, 48, (float)e.Attack / e.Windup, Red, 7);
    }

}

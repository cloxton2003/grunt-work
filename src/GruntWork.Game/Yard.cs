using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void Yard(Siege world)
    {
        DrawTerrain();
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
            bool warning = world.ImpactTicks > Siege.TickRate * 5;
            d.Opacity = .54f;
            d.Oval(x, y, 86, 86, warning ? Red : Black);
            d.Opacity = 1;
            if (warning) d.Label("!", x, y - 24 + Wave(4, 4), 6, Gold);
            else for (int i = -2; i <= 2; i++)
                d.Oval(x + i * 27, y + i * i * 9 - 20, 14, 10, Slate);
        }
        for (int i = 0; i < world.Fort(Fortress.Gate); i++)
        {
            int y = 149 + i * 17;
            d.Rod(586, y, 694, y, 7, Slate);
            d.Oval(591, y, 3, 3, Gold);
            d.Oval(689, y, 3, 3, Gold);
        }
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
            if (world.Wave >= machine.Recipe.Wave || world.Practice) Station(world, machine);
        foreach (var pad in world.Pads) if (world.Active(pad)) PadArt(world, pad);
        if (world.Fort(Fortress.Chute) > 0)
        {
            int direction = world.Machines[0].Recipe.Side;
            int source = direction == 1 ? 176 : 1104;
            d.YardAnchor(source + direction * 66, 560);
            d.Rod(source, 560, source + direction * 132, 560, 18, 0x57352b);
            Goods(Item.Ore, source + direction * Math.Max(0, world.ChuteTimer - 480) * 132 / 120, 560);
        }
        if (world.Wave == 1 && world.Clock < 0 && world.Crew.All(w => w.Delivered == 0))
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
        foreach (var flight in world.Throws)
        {
            float t = game.Settings.ReducedMotion ? 1 : flight.Age / 16f;
            var at = System.Numerics.Vector2.Lerp(flight.From, flight.To, t);
            Goods(flight.Item, (int)at.X, (int)(at.Y - 30 - 260 * t * (1 - t)), 19);
        }
        if (world.IncidentTicks > 0)
            d.Label(world.Incident, 640, 687, 3, Gold, 260);
        if (world.Spikes > 0) d.Label($"SPIKES {world.Spikes}", 146, 181, 2, Gold);
        if (world.Clock < 0)
            d.Label("THROW   A / SPACE / ENTER / U", 1120, 108, 2, Cream, 270);
    }

    private void Hud(Siege world)
    {
        d.YardAnchor(38, 23);
        d.Panel(38, 23, 240, 65);
        d.Text(world.Practice ? "DRILLS" : $"WAVE {world.Wave}/{world.LastWave}", 158, 36, 3, Gold);
        d.Text(world.Practice ? "PRACTICE" : world.Relaxed ? "RELAXED" : "STANDARD", 158, 63, 2);
        d.YardAnchor(1242, 23);
        d.Panel(1002, 23, 240, 65);
        int left = world.Clock < 0 ? -world.Clock : Siege.Duration - world.Clock;
        string title = world.Clock < 0 ? "PREP" : left > 0 ? "HOLD" : "FURY";
        const int rate = Workshop.YardTicksPerSecond;
        d.Text($"{title} {Math.Max(0, (left + rate - 1) / rate)}", 1122, 44, 3, left < 10 * rate ? Gold : Cream);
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
        if (tower.Ammo == 0 && tower.Charge == 0) d.Label("AMMO!", x, 62 + Wave(3, 7), 2, Gold);
        for (int i = 0; i < world.Fort(Fortress.Magazine); i++)
            d.Box(x - 42 + 18 * i, 229, 13, 5, Gold);
        Shadow(archer, 158, 36, 10);
        Orc(Outfit.Default(tower.Side > 0 ? 1 : 0), archer, 158, 9, 0, 18, -tower.Side);
        int bow = archer - tower.Side * 26;
        d.Sprite(crew, new(1003, 930, 242, 324), bow, 127, 42, 56, tower.Side < 0, -tower.Side * .58f);
        d.Line(bow, 97, bow + tower.Side * recoil, 127, 1, Cream);
        d.Line(bow + tower.Side * recoil, 127, bow, 157, 1, Cream);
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
        Shadow(x, y, 61, 19);
        for (int i = 0; i < world.Fort(Fortress.Gears); i++)
            d.Oval(x - 24 + i * 12, y + 12, 4, 4, Gold);
        if (m.Jammed > 0) d.Label("JAM / WORK!", x, y - 118, 2, Red);
        int beat = m.Progress > 0 && m.Fits(world.Capacity) ? Wave(7, 6) : 0;
        switch (r.Product)
        {
            case Item.Iron:
                d.Sprite(workshop, Forge, x, y - 37, 110, 94);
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
                if (m.Progress > 0) Goods(Item.Arrows, x + 9, y - 37 + beat, 14);
                break;
            case Item.Kit:
                d.Sprite(workshop, Bench, x, y - 32, 112, 82);
                if (m.Progress > 0) d.Sprite(workshop, Hammer, x - 12, y - 53 + beat, 37, 39, angle: beat * .09f);
                break;
            case Item.Oil:
                d.Sprite(workshop, Kettle, x, y - 34, 98, 90);
                for (int i = -1; i <= 1; i++)
                    d.Oval(x + i * 10, y - 39 - Math.Abs(Wave(6, i + 4)), 3, 3, Gold);
                break;
        }
        Meter(x, y + 9, 78, m.Progress, m.Fits(world.Capacity) ? Teal : Red, 7);
        int n = r.Second == Item.None ? 1 : 2;
        int width = n * 54 + 14;
        d.Panel(x - width / 2, y - 105, width, 37);
        for (int i = 0; i < n; i++)
        {
            int u = x - (n - 1) * 27 + i * 54;
            var item = i == 0 ? r.First : r.Second;
            Goods(item, u - 11, y - 86, 11);
            int count = m.Stock[(int)item];
            d.Text(count == 0 ? "!" : count.ToString(), u + 14, y - 97, 3,
                count == 0 ? Red : count == world.Capacity ? Gold : Cream, max: 22);
        }
    }

    private void Chevron(int x, int y, bool up)
    {
        int sign = up ? -1 : 1;
        uint c = up ? Teal : Gold;
        d.Rod(x - 10, y - 4 * sign, x, y + 4 * sign, 5, c);
        d.Rod(x + 10, y - 4 * sign, x, y + 4 * sign, 5, c);
    }

    private void WorkSymbol(int x, int y) => d.Sprite(workshop, Hammer, x, y, 36, 39);

    private void PadArt(Siege world, Pad p)
    {
        int x = (int)p.At.X, y = (int)p.At.Y;
        d.YardAnchor(x, y);
        uint tint = p.Job switch { Job.Work => 0xc2afe5, Job.Input or Job.Tower or Job.Gate or Job.Trap => Gold, Job.Return => Muted, _ => Teal };
        if (p.Job == Job.Work)
        {
            d.Oval(x, y + 2, 41, 25, Black);
            d.Oval(x, y, 38, 23, tint);
            d.Oval(x, y, 35, 20, 0x51485c);
            WorkSymbol(x, y);
            d.Text(">", x - 26, y - 8, 2, tint);
            d.Text("<", x + 26, y - 8, 2, tint);
        }
        else
        {
            Shadow(x, y + 6, 44, 27);
            d.Oval(x, y + 1, 42, 30, Black);
            d.Oval(x, y, 39, 26, tint);
            d.Oval(x, y, 34, 22, Black);
            d.Oval(x, y, 32, 20, Cream);
            if (p.Job == Job.Input && p.Machine is Machine m && m.Recipe.Second != Item.None)
            {
                Goods(p.Item, x - 13, y, 12); Goods(m.Recipe.Second, x + 14, y, 12);
            }
            else if (p.Job == Job.Return)
            {
                d.Text("UNDO", x, y - 10, 2, Black);
                d.Oval(x, y + 19, 13, 10, Black);
                d.Text("<", x, y + 10, 2, Cream);
            }
            else Goods(p.Item, x, y - 2, 15);
            if (p.Job != Job.Return)
            {
                d.Oval(x, y + 23, 15, 10, Black);
                Chevron(x, y + 23, tint == Teal);
            }
            if (p.Job == Job.Output)
            {
                int amount = world.Available(p);
                d.Oval(x + 27, y - 21, 18, 16, Black);
                d.Text(amount.ToString(), x + 27, y - 30, amount > 9 ? 2 : 3, amount == 0 ? Muted : Teal, true, 29);
            }
            if (p.Job == Job.Trap)
                for (int i = 0; i < 3; i++) d.Oval(x + 18 * i - 18, y - 25, 7, 6, i < world.Traps.Count ? Red : Black);
            if (p.Job == Job.Gather && world.Reserve[(int)p.Item] > 0)
                d.Label("+" + world.Reserve[(int)p.Item], x, y - 48, 2);
        }
        if (p.Job == Job.Return) return;
        int markers = 0;
        foreach (var w in world.Crew)
        {
            bool useful = w.Cargo == Item.None ? Suggested(world, w) == p : world.Accepts(p, w.Cargo);
            if (useful) d.Mark(w.Seat.Number, x - 27 + markers++ * 18, y + 36, 8);
        }
    }

    private static Pad? Suggested(Siege world, Worker worker)
    {
        var fletcher = world.Machines[1];
        var want = world.Health < 80 && world.Machines[2].Stock[(int)Item.Kit] > 0 ? Item.Kit :
            world.Machines[1].Stock[(int)Item.Arrows] + world.Reserve[(int)Item.Arrows] > 0 ? Item.Arrows :
            fletcher.Stock[(int)Item.Log] == 0 ? Item.Log :
            world.Machines[0].Stock[(int)Item.Iron] + world.Reserve[(int)Item.Iron] > 0 ? Item.Iron :
            world.Machines[0].Stock[(int)Item.Ore] == 0 ? Item.Ore : Item.None;
        return world.Pads.Find(p => p.Item == want && (p.Job is Job.Gather or Job.Output ||
            p.Job == Job.Work && p.Machine == (fletcher.Ready ? fletcher : world.Machines[0])));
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
        int x = (int)worker.Position.X, y = (int)worker.Position.Y;
        d.YardAnchor(x, y);
        int n = worker.Seat.Number;
        d.Oval(x, y, 38, 14, Black); d.Oval(x, y, 35, 12, Seats[n]); d.Oval(x, y, 29, 8, Black);
        x = DisplayX(world, worker);
        bool walking = worker.Motion.LengthSquared() > .01f;
        int arm = worker.Focus?.Job == Job.Work ? 13 + Wave(12, 4) : worker.Count > 0 ? 7 : 0;
        if (worker.Focus?.Job == Job.Gather && worker.Progress > 0)
        {
            arm = 14 + Wave(14, 5);
            var tool = worker.Focus.Item switch
            {
                Item.Ore => Pick,
                Item.Tar => Ladle,
                _ => Axe
            };
            float angle = (.65f - arm * .052f) * worker.Facing;
            d.Sprite(tools, tool, x + worker.Facing * 40, y - 19 - arm * 1.3f, 43, 45, worker.Facing < 0, angle);
        }
        int size = worker.Character.Talent == Talent.Cute ? 8 : 10;
        if (worker.Stumble > 0) { arm = 24; size -= 2; }
        Orc(worker.Seat.Look, x, y, size, walking ? Wave(4, 4) : 0, arm, worker.Facing);
        if (worker.Count > 0)
        {
            for (int i = 0; i < worker.Count; i++) Goods(worker.Cargo, x + (2 * i - worker.Count + 1) * 8, y - 11, 18);
            d.Oval(x + 31, y - 14, 14, 14, Black);
            d.Text(worker.Count.ToString(), x + 31, y - 23, 3);
        }
    }

    // Draw all markers after the crew so another worker's cargo cannot cover one.
    private void PlayerMarker(Siege world, Worker worker)
    {
        int x = (int)worker.Position.X, y = (int)worker.Position.Y;
        d.YardAnchor(x, y);
        int n = worker.Seat.Number;
        int markerX = DisplayX(world, worker);
        if (world.Crew.Any(w => w != worker && Math.Abs(w.Position.X - x) < 45 && Math.Abs(w.Position.Y - y + 54) < 40))
            markerX = Math.Clamp(markerX + 45, 30, 1240);
        d.Mark(n, markerX, y - 100);
        if (worker.NoticeTicks > 0)
            d.Label(worker.Notice, Math.Clamp(markerX, 85, 1195), y - 139, 2, Gold, 164);
        if (worker.Sprint > 0)
            d.Label(">>", x - 38 * worker.Facing, y - 42, 2, Gold);
        if (worker.Progress > 0) Meter(x, y - 81, 60, worker.Progress, Seats[n], 6);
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

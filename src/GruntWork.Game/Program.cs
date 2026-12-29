using GruntWork.Game;

using var steam = SteamAchievements.Connect(args);
using var game = new Workshop(args, steam: steam);
game.Run();

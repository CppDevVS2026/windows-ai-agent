using System;

namespace GtaVModTools
{
    /// <summary>
    /// Provides GTA V mod script templates and reference information.
    /// Templates follow ScriptHookVDotNet patterns for immediate modding.
    /// </summary>
    public static class GtaVTemplates
    {
        public static readonly string BasicScript = @"using System;
using System.Windows.Forms;
// If using ScriptHookVDotNet, add these:
// using GTA;
// using GTA.Math;
// using GTA.Native;

/// <summary>
/// Basic GTA V Mod Script Template
/// Place the compiled .dll in your GTA V /scripts/ folder.
/// Requires ScriptHookV + ScriptHookVDotNet installed.
/// </summary>
namespace MyGtaMod
{
    // Inherit from GTA.Script when using ScriptHookVDotNet
    // public class MyMod : Script
    public class MyMod
    {
        // Tick interval in milliseconds
        // public int Interval { get; set; }

        public MyMod()
        {
            // Subscribe to events
            // Tick += OnTick;
            // KeyDown += OnKeyDown;
            // Interval = 100;
        }

        // Called every tick (game frame)
        // void OnTick(object sender, EventArgs e)
        // {
        //     // Your mod logic here
        //     // Example: Display text on screen
        //     // GTA.UI.Screen.ShowSubtitle(""My Mod is running!"");
        // }

        // Called when a key is pressed
        // void OnKeyDown(object sender, KeyEventArgs e)
        // {
        //     if (e.KeyCode == Keys.F10)
        //     {
        //         // Toggle mod feature
        //         // GTA.UI.Notification.Show(""Feature toggled!"");
        //     }
        // }
    }
}
";

        public static readonly string VehicleSpawner = @"using System;
using System.Windows.Forms;
// using GTA;
// using GTA.Math;
// using GTA.Native;

/// <summary>
/// Vehicle Spawner Mod Template
/// Press a key to spawn vehicles at the player's location.
/// </summary>
namespace VehicleSpawnerMod
{
    // public class VehicleSpawner : Script
    public class VehicleSpawner
    {
        public VehicleSpawner()
        {
            // KeyDown += OnKeyDown;
        }

        // void OnKeyDown(object sender, KeyEventArgs e)
        // {
        //     if (e.KeyCode == Keys.F9)
        //     {
        //         // Get player position
        //         var playerPos = Game.Player.Character.Position;
        //         var offset = Game.Player.Character.ForwardVector * 5f;
        //         var spawnPos = playerPos + offset;
        //
        //         // Spawn vehicle
        //         var model = new Model(VehicleHash.Adder);
        //         model.Request(1000);
        //         if (model.IsLoaded)
        //         {
        //             var vehicle = World.CreateVehicle(model, spawnPos);
        //             vehicle.PlaceOnGround();
        //             model.MarkAsNoLongerNeeded();
        //         }
        //     }
        // }
    }
}
";

        public static readonly string TeleportScript = @"using System;
using System.Windows.Forms;
// using GTA;
// using GTA.Math;
// using GTA.Native;

/// <summary>
/// Teleport Mod Template
/// Provides waypoint teleportation and location saving.
/// </summary>
namespace TeleportMod
{
    // public class Teleporter : Script
    public class Teleporter
    {
        // private Vector3 _savedPosition;
        // private bool _hasSavedPosition;

        public Teleporter()
        {
            // KeyDown += OnKeyDown;
            // GTA.UI.Notification.Show(""Teleporter loaded! F7=Waypoint, F8=Save, F9=Load"");
        }

        // void OnKeyDown(object sender, KeyEventArgs e)
        // {
        //     var player = Game.Player.Character;
        //
        //     switch (e.KeyCode)
        //     {
        //         case Keys.F7: // Teleport to waypoint
        //             if (Game.IsWaypointActive)
        //             {
        //                 var wp = World.WaypointPosition;
        //                 player.Position = new Vector3(wp.X, wp.Y, 800f);
        //                 Wait(1000);
        //                 // Ground snap
        //                 float groundZ;
        //                 if (World.GetGroundHeight(player.Position, out groundZ))
        //                     player.Position = new Vector3(wp.X, wp.Y, groundZ + 1f);
        //             }
        //             break;
        //
        //         case Keys.F8: // Save position
        //             _savedPosition = player.Position;
        //             _hasSavedPosition = true;
        //             GTA.UI.Notification.Show(""Position saved!"");
        //             break;
        //
        //         case Keys.F9: // Load position
        //             if (_hasSavedPosition)
        //                 player.Position = _savedPosition;
        //             break;
        //     }
        // }
    }
}
";

        public static readonly string WeaponManager = @"using System;
using System.Windows.Forms;
// using GTA;
// using GTA.Native;

/// <summary>
/// Weapon Manager Mod Template
/// Provides weapon spawning and ammo management.
/// </summary>
namespace WeaponMod
{
    // public class WeaponManager : Script
    public class WeaponManager
    {
        public WeaponManager()
        {
            // KeyDown += OnKeyDown;
        }

        // void OnKeyDown(object sender, KeyEventArgs e)
        // {
        //     var player = Game.Player.Character;
        //
        //     if (e.KeyCode == Keys.F11)
        //     {
        //         // Give all weapons with max ammo
        //         foreach (WeaponHash weapon in Enum.GetValues(typeof(WeaponHash)))
        //         {
        //             player.Weapons.Give(weapon, 9999, false, true);
        //         }
        //         GTA.UI.Notification.Show(""All weapons given!"");
        //     }
        //
        //     if (e.KeyCode == Keys.F12)
        //     {
        //         // Toggle invincibility
        //         player.IsInvincible = !player.IsInvincible;
        //         GTA.UI.Notification.Show(player.IsInvincible
        //             ? ""God mode ON"" : ""God mode OFF"");
        //     }
        // }
    }
}
";

        public static string[] GetTemplateNames()
        {
            return new string[]
            {
                "Basic GTA V Mod Script",
                "Vehicle Spawner",
                "Teleport Script",
                "Weapon Manager"
            };
        }

        public static string GetTemplate(int index)
        {
            switch (index)
            {
                case 0: return BasicScript;
                case 1: return VehicleSpawner;
                case 2: return TeleportScript;
                case 3: return WeaponManager;
                default: return BasicScript;
            }
        }

        public static string GetModdingGuide()
        {
            return @"=== GTA V Modding Quick Reference ===

REQUIREMENTS:
  1. ScriptHookV (core hook) - alexander blade's site
  2. ScriptHookVDotNet (for C# mods) - github.com/scripthookvdotnet
  3. .NET Framework 4.8 (built into Windows 10)

INSTALLATION:
  1. Copy ScriptHookV.dll + dinput8.dll to GTA V root folder
  2. Copy ScriptHookVDotNet3.dll + ScriptHookVDotNet3.asi to GTA V root
  3. Create a 'scripts' folder in GTA V root
  4. Place your compiled .dll mod files in the scripts folder

REFERENCES (for compilation):
  - ScriptHookVDotNet3.dll  (main API)
  - System.dll
  - System.Core.dll
  - System.Drawing.dll
  - System.Windows.Forms.dll

KEY CLASSES:
  GTA.Script          - Base class for all mods
  GTA.Game            - Game state and player access
  GTA.World           - World manipulation (spawn, weather, time)
  GTA.UI              - Screen text, notifications, menus
  GTA.Math.Vector3    - 3D position/direction
  GTA.Native.Function - Direct native function calls
  GTA.Model           - Game model loading

COMMON PATTERNS:
  // Tick handler (runs every frame)
  Tick += (s, e) => { /* logic */ };

  // Key handler
  KeyDown += (s, e) => {
      if (e.KeyCode == Keys.F10) { /* action */ }
  };

  // Native function calls
  Function.Call(Hash.SET_WEATHER_TYPE_NOW, ""CLEAR"");
  Function.Call<bool>(Hash.IS_PLAYER_ONLINE);
";
        }
    }
}

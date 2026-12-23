using System.Collections.Generic;
using System.Text;
using Unity.Netcode;
using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>The janitors you can be. The faces are built in JanitorArt.cs, in the same order.</summary>
    public static class Cast
    {
        public static readonly string[] Names = { "Gus", "Dot", "Pip", "Moe", "Beep", "Zib", "Nan", "Finn" };
    }

    /// <summary>
    /// What one janitor owns, in one int: three bits per upgrade level, then a bit per piece of gear.
    /// Money and secrets are shared by the crew, but these are your own.
    /// </summary>
    public static class Kits
    {
        const int GearShift = 20;

        /// <summary>Set once the host has said what somebody owns.</summary>
        public const int Known = 1 << 30;

        /// <summary>The ship's decorations are everybody's, because the ship is.</summary>
        public static bool IsPersonal(Gear g) => g != Gear.ShipDuck;

        public static int Level(int kit, int upgrade) => (kit >> (upgrade * 3)) & 7;
        public static int WithLevel(int kit, int upgrade, int level) => (kit & ~(7 << (upgrade * 3))) | level << (upgrade * 3);
        public static bool Has(int kit, Gear g) => (kit & (1 << (GearShift + (int)g))) != 0;
        public static int With(int kit, Gear g) => kit | 1 << (GearShift + (int)g);
    }

    /// <summary>
    /// The host's front door: lets in up to six janitors, remembers who is who, and gives everyone a
    /// place to stand, a suit colour and a face nobody else has.
    /// </summary>
    public static class CrewDoor
    {
        public const int MaxCrew = 6;

        /// <summary>Test hook: pretend to be another version of the game.</summary>
        public static string DevVersion;
        static string Version => DevVersion ?? Application.version;

        class Guest { public string id; public int wants, slot = -1, look; }
        static readonly Dictionary<ulong, Guest> guests = new Dictionary<ulong, Guest>();

        /// <summary>Call before starting or joining a session.</summary>
        public static void Prepare(NetworkManager nm)
        {
            nm.NetworkConfig.ConnectionApproval = true;
            nm.ConnectionApprovalCallback = Check;
            nm.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes($"{GameSettings.Look}|{GameSettings.CrewId}|{Version}");
        }

        static void Check(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            var nm = NetworkManager.Singleton;
            bool host = request.ClientNetworkId == NetworkManager.ServerClientId;
            if (host) guests.Clear();
            Forget(nm, request.ClientNetworkId);

            response.CreatePlayerObject = true;
            response.Approved = host || (!GameUI.Solo && guests.Count < MaxCrew);
            if (!response.Approved)
            {
                response.Reason = GameUI.Solo ? "That janitor is working alone." : $"That crew is full. It already has {MaxCrew} janitors.";
                return;
            }

            var card = request.Payload != null && request.Payload.Length <= 100 ? Encoding.UTF8.GetString(request.Payload).Split('|') : new string[0];
            // An older or newer game would misunderstand half of what it's told.
            if (card.Length != 3 || card[2] != Version)
            {
                response.Approved = false;
                response.Reason = $"The host has version {Version} of the game and you have {(card.Length == 3 ? card[2] : "an older one")}. Everyone needs the same version.";
                return;
            }

            var guest = new Guest { id = "?" };
            if (int.TryParse(card[0], out int look)) (guest.wants, guest.id) = (Mathf.Clamp(look, 0, Cast.Names.Length - 1), card[1]);
            // Two copies of the game on one PC would otherwise share one locker.
            string plain = guest.id;
            for (int n = 2; Taken(g => g.id == guest.id); n++) guest.id = $"{plain}#{n}";
            guests[request.ClientNetworkId] = guest;
        }

        static bool Taken(System.Predicate<Guest> by)
        {
            foreach (var g in guests.Values) if (by(g)) return true;
            return false;
        }

        /// <summary>Drops everyone who has left.</summary>
        static void Forget(NetworkManager nm, ulong arriving)
        {
            var gone = new List<ulong>();
            foreach (var id in guests.Keys)
            {
                bool here = false;
                foreach (var c in nm.ConnectedClientsIds) here |= c == id;
                if (!here || id == arriving) gone.Add(id);
            }
            foreach (var id in gone) guests.Remove(id);
        }

        /// <summary>Who this is, the same on every visit.</summary>
        public static string IdOf(ulong client) => guests.TryGetValue(client, out var g) ? g.id : "?";

        /// <summary>Where they stand (also their colour) and which face they get: the one they asked for, unless it's taken.</summary>
        public static (int slot, int look) Seat(ulong client)
        {
            if (!guests.TryGetValue(client, out var g)) guests[client] = g = new Guest { id = "?" };
            if (g.slot >= 0) return (g.slot, g.look);
            int slot = 0, look = g.wants;
            while (Taken(o => o != g && o.slot == slot)) slot++;
            for (int i = 0; i < Cast.Names.Length && Taken(o => o != g && o.slot >= 0 && o.look == look); i++) look = (look + 1) % Cast.Names.Length;
            (g.slot, g.look) = (slot, look);
            return (slot, look);
        }
    }
}

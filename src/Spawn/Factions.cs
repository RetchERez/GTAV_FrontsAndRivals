// Fronts & Rivals: relationship groups. All prefixed FR_ so they never clash with other mods.
// Guards respect you and the police and hate the rival crews. Staff are neutral to everyone.
// Every FR_ group is neutral to the game's ambient gangs, so Grove Street locals don't start fights.
// Game group names verified against SHVDN's RelationshipGroupHash source (main branch).
using GTA;
using GTA.Native;
using FrontsAndRivals.Core;

namespace FrontsAndRivals.Spawn
{
    public static class Factions
    {
        // SET_RELATIONSHIP_BETWEEN_GROUPS values (NativeDB): 0 Companion, 1 Respect, 2 Like, 3 Neutral, 4 Dislike, 5 Hate.
        private const int Respect = 1, Like = 2, Neutral = 3, Hate = 5;

        public static RelationshipGroup Guards = Markers.Hash(Markers.GuardsGroup);
        public static RelationshipGroup Staff = Markers.Hash(Markers.StaffGroup);
        public static RelationshipGroup CrownKings = Markers.Hash(Markers.CrownKingsGroup);
        public static RelationshipGroup Ironside = Markers.Hash(Markers.IronsideGroup);
        public static RelationshipGroup Velvet = Markers.Hash(Markers.VelvetGroup);
        /// <summary>Cops the mod sends to street crime: they go for the crews and treat you and the real police like the police would.</summary>
        public static RelationshipGroup Police = Markers.Hash(Markers.PoliceGroup);
        /// <summary>Crew people at peace with you while you work a job: neutral to everyone, so a real fight somewhere else
        /// never makes your bodyguards and a peaceful crew open fire on each other.</summary>
        public static RelationshipGroup Peace = Markers.Hash(Markers.PeaceGroup);

        private static readonly string[] LawGroups = { "COP", "ARMY", "SECURITY_GUARD", "PRIVATE_SECURITY" };
        private static readonly string[] AmbientGangs =
        {
            "AMBIENT_GANG_LOST", "AMBIENT_GANG_MEXICAN", "AMBIENT_GANG_FAMILY", "AMBIENT_GANG_BALLAS",
            "AMBIENT_GANG_MARABUNTE", "AMBIENT_GANG_CULT", "AMBIENT_GANG_SALVA", "AMBIENT_GANG_WEICHENG",
            "AMBIENT_GANG_HILLBILLY"
        };

        public static void Setup()
        {
            // Create the groups. Their hashes come from the name, so a reload finds the same groups.
            foreach (string name in Markers.AllGroups)
            {
                var outHash = new OutputArgument();
                bool created = Function.Call<bool>(Hash.ADD_RELATIONSHIP_GROUP, name, outHash);
                int got = outHash.GetResult<int>();
                int expected = Markers.Hash(name);
                // The game can report "not created" even on a fresh start, so check the returned hash whenever it gives one.
                string check = got == 0 ? "game returned no hash" : got == expected ? "hash verified" : "HASH MISMATCH, game says " + got;
                Log.Write((got != 0 && got != expected ? "WARNING: " : "") + "Group " + name + (created ? " created" : " exists") + ", hash " + expected + " (" + check + ")");
            }

            _truce = false;
            int player = Markers.Hash("PLAYER");
            int guards = Guards.Hash, staff = Staff.Hash;
            int[] crews = { CrownKings.Hash, Ironside.Hash, Velvet.Hash };

            Both(Respect, guards, player);
            Both(Like, guards, staff);
            foreach (string law in LawGroups) Both(Respect, guards, Markers.Hash(law));

            Both(Neutral, staff, player);
            foreach (string law in LawGroups) Both(Neutral, staff, Markers.Hash(law));

            // The crews are at war with each other too: rival soldiers shoot on sight if their paths cross.
            for (int i = 0; i < crews.Length; i++)
                for (int j = i + 1; j < crews.Length; j++) Both(Hate, crews[i], crews[j]);

            // Street-crime cops: on the law's side, against the crews, neutral to you (your wanted level is the game's business).
            int police = Police.Hash;
            foreach (string law in LawGroups) Both(Like, police, Markers.Hash(law));
            Both(Neutral, police, player);
            Both(Neutral, police, guards);
            Both(Neutral, police, staff);

            foreach (int crew in crews)
            {
                Both(Hate, crew, police);
                Both(Hate, crew, guards);
                Both(Hate, crew, player);
                Both(Neutral, crew, staff);
            }

            foreach (string name in Markers.AllGroups) Both(Neutral, Peace.Hash, Markers.Hash(name));
            foreach (string law in LawGroups) Both(Neutral, Peace.Hash, Markers.Hash(law));
            Both(Neutral, Peace.Hash, player);

            foreach (string name in Markers.AllGroups)
                foreach (string gang in AmbientGangs)
                    Both(Neutral, Markers.Hash(name), Markers.Hash(gang));
        }

        private static bool _truce;

        /// <summary>While you work a job and nobody is fighting, the rival crews are neutral to you and your people, so a
        /// bodyguard never starts something for you. Any fight puts the hate back first (Streamer, Hangouts, LiveDefense).</summary>
        public static void Truce(bool on)
        {
            if (on == _truce) return;
            _truce = on;
            int to = on ? Neutral : Hate, player = Markers.Hash("PLAYER");
            foreach (int crew in new[] { CrownKings.Hash, Ironside.Hash, Velvet.Hash })
            {
                Both(to, crew, Guards.Hash);
                Both(to, crew, player);
            }
            Log.Write("Crews: " + (on ? "truce while you work" : "truce over"));
        }

        /// <summary>Puts someone in this group if they aren't in it already.</summary>
        public static void Join(Ped p, RelationshipGroup group)
        {
            if (p != null && p.Exists() && p.RelationshipGroup.Hash != group.Hash) p.RelationshipGroup = group;
        }

        private static void Both(int relationship, int a, int b)
        {
            Function.Call(Hash.SET_RELATIONSHIP_BETWEEN_GROUPS, relationship, a, b);
            Function.Call(Hash.SET_RELATIONSHIP_BETWEEN_GROUPS, relationship, b, a);
        }

        /// <summary>The FR_ relationship group for a crew id (CK, IR, VS).</summary>
        public static RelationshipGroup CrewGroup(string crewId)
        {
            switch (crewId)
            {
                case "IR": return Ironside;
                case "VS": return Velvet;
                default: return CrownKings;
            }
        }

        public static bool IsOwnGroup(int hash)
        {
            return Markers.IsModGroup(hash);
        }
    }
}

using System.Collections.Generic;

namespace PawfectPark.Data
{
    public enum MissionId
    {
        BuriedBone, BallInTheBushes, SquirrelPatrol,
        LostKeys, PicnicGuard, DuckParade,
        KiteInTheTree, StuckCart, LostPuppy,
        SnowyRescue, TreasureMap, GrandShow,
    }

    /// <summary>One job in a mission: a dog with enough stars in one skill.</summary>
    public sealed class MissionRole
    {
        public string Name;       // "Sniffer"
        public SkillId Skill;
        public int MinStars;
        public string Action;     // what the dog does, shown while the mission plays: "{dog} sniffs around…"
    }

    public sealed class MissionDefinition
    {
        public MissionId Id;
        public int Level;         // mission level 1..4
        public string Title;
        public string Story;
        public long Reward;
        public MissionRole[] Roles;
    }

    /// <summary>
    /// The 12 park missions, 3 per mission level. A mission level opens once the previous level's three missions are
    /// done and the park has reached the dog level in <see cref="LevelGate"/>, so the dogs it needs have had a chance
    /// to join. Tests check that every mission can be done with the dogs unlocked by then.
    /// </summary>
    public static class Missions
    {
        public const int LevelCount = 4;
        public const int PerLevel = 3;
        /// <summary>Dog unlock level the park must have reached for each mission level (index 0 = mission level 1).</summary>
        public static readonly int[] LevelGate = { 2, 4, 7, 11 };
        /// <summary>Replaying a finished mission pays this share of its reward.</summary>
        public const float ReplayShare = 0.25f;
        /// <summary>Each star a team has above what a role needs adds this share of the reward.</summary>
        public const float BonusPerExtraStar = 0.1f;

        static MissionRole R(string name, SkillId skill, int stars, string action) =>
            new MissionRole { Name = name, Skill = skill, MinStars = stars, Action = action };

        public static readonly MissionDefinition[] All =
        {
            // ---------------- Level 1 ----------------
            new MissionDefinition
            {
                Id = MissionId.BuriedBone, Level = 1, Title = "The buried bone", Reward = 60,
                Story = "Somebody buried a bone in the park and forgot where. Sniff it out, dig it up and fetch it from the hole.",
                Roles = new[]
                {
                    R("Sniffer", SkillId.Sniffing, 3, "{dog} sniffs around the park…"),
                    R("Digger", SkillId.Digging, 3, "{dog} digs a hole!"),
                    R("Tunneler", SkillId.Tunneling, 3, "{dog} squeezes into the hole…"),
                },
            },
            new MissionDefinition
            {
                Id = MissionId.BallInTheBushes, Level = 1, Title = "Ball in the bushes", Reward = 80,
                Story = "The best ball in the park rolled into a thorny bush. Follow its trail, crawl in and bring it back.",
                Roles = new[]
                {
                    R("Tracker", SkillId.Tracking, 3, "{dog} follows the ball's trail…"),
                    R("Crawler", SkillId.Tunneling, 3, "{dog} crawls under the bush…"),
                    R("Fetcher", SkillId.Fetching, 3, "{dog} brings the ball home!"),
                },
            },
            new MissionDefinition
            {
                Id = MissionId.SquirrelPatrol, Level = 1, Title = "Squirrel patrol", Reward = 100,
                Story = "A cheeky squirrel keeps stealing picnic snacks. Hear it coming, raise the alarm and chase it up a tree.",
                Roles = new[]
                {
                    R("Listener", SkillId.KeenHearing, 3, "{dog} hears a rustle…"),
                    R("Alarm", SkillId.AlarmBark, 3, "{dog} raises the alarm!"),
                    R("Sprinter", SkillId.Sprinting, 3, "{dog} chases the squirrel away!"),
                },
            },

            // ---------------- Level 2 ----------------
            new MissionDefinition
            {
                Id = MissionId.LostKeys, Level = 2, Title = "The lost keys", Reward = 300,
                Story = "The park keeper dropped the gate keys. Search the park, open the drain cover and carry the keys back without a scratch.",
                Roles = new[]
                {
                    R("Searcher", SkillId.SearchRescue, 3, "{dog} searches every corner…"),
                    R("Thinker", SkillId.PuzzleSolving, 4, "{dog} works out the drain cover…"),
                    R("Carrier", SkillId.GentleMouth, 4, "{dog} carries the keys gently!"),
                },
            },
            new MissionDefinition
            {
                Id = MissionId.PicnicGuard, Level = 2, Title = "Picnic guard", Reward = 400,
                Story = "A big family picnic needs watching: crows are circling. Guard the basket, scare the crows and stay calm until lunch.",
                Roles = new[]
                {
                    R("Guard", SkillId.Guarding, 4, "{dog} stands guard by the basket…"),
                    R("Big voice", SkillId.DeepBark, 4, "{dog} lets out a booming WOOF!"),
                    R("Sitter", SkillId.Patience, 3, "{dog} waits patiently…"),
                },
            },
            new MissionDefinition
            {
                Id = MissionId.DuckParade, Level = 2, Title = "Duck parade", Reward = 500,
                Story = "Three ducklings wandered away from the pond. Round them up, weave around them and fetch the one that paddled off.",
                Roles = new[]
                {
                    R("Herder", SkillId.Herding, 4, "{dog} rounds up the ducklings…"),
                    R("Weaver", SkillId.Agility, 3, "{dog} weaves around the ducklings!"),
                    R("Swimmer", SkillId.Swimming, 4, "{dog} paddles out for the last one!"),
                },
            },

            // ---------------- Level 3 ----------------
            new MissionDefinition
            {
                Id = MissionId.KiteInTheTree, Level = 3, Title = "Kite in the tree", Reward = 1500,
                Story = "A little girl's kite is stuck high in the old oak. Scramble up, knock it loose and catch it before it hits the ground.",
                Roles = new[]
                {
                    R("Climber", SkillId.Climbing, 4, "{dog} scrambles up the trunk…"),
                    R("Jumper", SkillId.Jumping, 4, "{dog} leaps for the string!"),
                    R("Catcher", SkillId.Catching, 4, "{dog} catches the kite!"),
                },
            },
            new MissionDefinition
            {
                Id = MissionId.StuckCart, Level = 3, Title = "The stuck cart", Reward = 2000,
                Story = "The ice cream cart is stuck in the mud. Pull it out, carry the boxes to safety and run for help.",
                Roles = new[]
                {
                    R("Puller", SkillId.Pulling, 4, "{dog} pulls the cart out of the mud!"),
                    R("Carrier", SkillId.Carrying, 4, "{dog} carries the boxes…"),
                    R("Runner", SkillId.Endurance, 3, "{dog} runs to fetch the keeper!"),
                },
            },
            new MissionDefinition
            {
                Id = MissionId.LostPuppy, Level = 3, Title = "The lost puppy", Reward = 2500,
                Story = "A tiny puppy is lost and scared. Follow its trail, find where it is hiding and cheer it up.",
                Roles = new[]
                {
                    R("Tracker", SkillId.Tracking, 4, "{dog} picks up the puppy's trail…"),
                    R("Rescuer", SkillId.SearchRescue, 4, "{dog} finds the puppy!"),
                    R("Comforter", SkillId.Comforting, 4, "{dog} cuddles the puppy!"),
                },
            },

            // ---------------- Level 4 ----------------
            new MissionDefinition
            {
                Id = MissionId.SnowyRescue, Level = 4, Title = "Snowy hill rescue", Reward = 12000,
                Story = "Snow fell overnight and a sledder is stuck on the hill. Trek through the snow, find them and pull the sled home.",
                Roles = new[]
                {
                    R("Snow scout", SkillId.SnowTrekking, 4, "{dog} bounds through the snow…"),
                    R("Rescuer", SkillId.SearchRescue, 5, "{dog} finds the sledder!"),
                    R("Sled dog", SkillId.Pulling, 4, "{dog} pulls the sled home!"),
                },
            },
            new MissionDefinition
            {
                Id = MissionId.TreasureMap, Level = 4, Title = "The treasure map", Reward = 15000,
                Story = "An old map shows treasure buried in the park. Read the map, point at the spot and dig deep.",
                Roles = new[]
                {
                    R("Map reader", SkillId.PuzzleSolving, 5, "{dog} studies the map…"),
                    R("Pointer", SkillId.Pointing, 4, "{dog} points at the spot!"),
                    R("Digger", SkillId.Digging, 5, "{dog} digs deep!"),
                },
            },
            new MissionDefinition
            {
                Id = MissionId.GrandShow, Level = 4, Title = "The grand park show", Reward = 20000,
                Story = "The whole town comes to the yearly park show. Wow them with tricks, a perfect agility run and lots of charm.",
                Roles = new[]
                {
                    R("Trickster", SkillId.TrickMaster, 5, "{dog} shows off its best tricks!"),
                    R("Athlete", SkillId.Agility, 4, "{dog} flies through the course!"),
                    R("Star", SkillId.Charm, 5, "{dog} steals the show!"),
                },
            },
        };

        public static MissionDefinition Get(MissionId id) => All[(int)id];

        public static IEnumerable<MissionDefinition> InLevel(int level)
        {
            foreach (var m in All) if (m.Level == level) yield return m;
        }

        /// <summary>Is this dog good enough for the role?</summary>
        public static bool Fits(BreedDefinition dog, MissionRole role) => dog != null && dog.Stars(role.Skill) >= role.MinStars;

        /// <summary>A team is ready when every role has a different dog that fits it.</summary>
        public static bool TeamReady(MissionDefinition m, IReadOnlyList<BreedDefinition> team)
        {
            if (team == null || team.Count != m.Roles.Length) return false;
            for (int i = 0; i < team.Count; i++)
            {
                if (!Fits(team[i], m.Roles[i])) return false;
                for (int j = 0; j < i; j++) if (team[j] == team[i]) return false;
            }
            return true;
        }

        /// <summary>Points for finishing: base reward (a quarter on replays) plus 10% per extra star in the team.</summary>
        public static long RewardFor(MissionDefinition m, IReadOnlyList<BreedDefinition> team, bool replay)
        {
            int extra = 0;
            for (int i = 0; i < m.Roles.Length && i < team.Count; i++)
                extra += System.Math.Max(0, team[i].Stars(m.Roles[i].Skill) - m.Roles[i].MinStars);
            double v = m.Reward * (replay ? ReplayShare : 1f) * (1.0 + BonusPerExtraStar * extra);
            return System.Math.Max(1L, (long)System.Math.Round(v));
        }

        /// <summary>
        /// Picks the best team from <paramref name="dogs"/>: tries every assignment of different dogs to the roles
        /// and keeps the one where every role fits with the most stars. Null if no team fits.
        /// </summary>
        public static List<BreedDefinition> BestTeam(MissionDefinition m, IReadOnlyList<BreedDefinition> dogs)
        {
            // Only the 6 strongest candidates per role matter, which keeps the search tiny.
            var candidates = new List<BreedDefinition>[m.Roles.Length];
            for (int r = 0; r < m.Roles.Length; r++)
            {
                var role = m.Roles[r];
                var list = new List<BreedDefinition>();
                foreach (var d in dogs) if (Fits(d, role)) list.Add(d);
                list.Sort((a, b) => b.Stars(role.Skill) != a.Stars(role.Skill) ? b.Stars(role.Skill).CompareTo(a.Stars(role.Skill)) : a.Index.CompareTo(b.Index));
                if (list.Count > 6) list.RemoveRange(6, list.Count - 6);
                candidates[r] = list;
            }

            List<BreedDefinition> best = null;
            int bestScore = -1;
            var current = new BreedDefinition[m.Roles.Length];
            void Search(int r, int score)
            {
                if (r == m.Roles.Length)
                {
                    if (score > bestScore) { bestScore = score; best = new List<BreedDefinition>(current); }
                    return;
                }
                foreach (var d in candidates[r])
                {
                    bool used = false;
                    for (int i = 0; i < r; i++) if (current[i] == d) used = true;
                    if (used) continue;
                    current[r] = d;
                    Search(r + 1, score + d.Stars(m.Roles[r].Skill));
                }
            }
            Search(0, 0);
            return best;
        }
    }
}

// Fronts & Rivals: the rival crews' people and cars out in the world, so a new colour picked in the Office reaches all of
// them at once: clothes, paint and map dots. Everyone keeps their face, gender and kind of clothes.
using System;
using System.Collections.Generic;
using GTA;
using FrontsAndRivals.Core;
using FrontsAndRivals.Data;

namespace FrontsAndRivals.Spawn
{
    public static class CrewLooks
    {
        private sealed class Person { public Ped Ped; public string Crew, Colour; public int Seed; public bool Lead, Masked, Dressed, Female; public FaceHint Who; }
        private sealed class Ride { public Vehicle Car; public string Crew, Colour; }

        private static readonly List<Person> _people = new List<Person>();
        private static readonly List<Ride> _rides = new List<Ride>();

        /// <summary>Dresses a rival and remembers them. d is the look chosen for this seed earlier (null: the old ambient
        /// models, which wear their own clothes and only have a map dot to recolour).</summary>
        public static void Dress(Ped ped, string crewId, int seed, bool lead, Dressing d, bool masked = false)
        {
            if (ped == null || !ped.Exists()) return;
            if (d != null) Wardrobe.Apply(ped, d, masked);
            _people.Add(new Person { Ped = ped, Crew = crewId, Seed = seed, Lead = lead, Masked = masked, Dressed = d != null, Female = d != null && d.Female, Who = d != null ? d.Who : null, Colour = d != null ? d.Colour : CrewColors.ForCrew(crewId) });
        }

        /// <summary>Paints a rival crew's car: their colour, with a darker shade of it as the second colour.</summary>
        public static void Paint(Vehicle v, string crewId)
        {
            string colour = CrewColors.ForCrew(crewId);
            Wardrobe.PaintCar(v, colour);
            _rides.Add(new Ride { Car = v, Crew = crewId, Colour = colour });
        }

        /// <summary>Twice a second: forgets whoever is gone, and recolours anyone whose crew has a new colour.</summary>
        public static void Update()
        {
            _people.RemoveAll(p => !p.Ped.Exists() || p.Ped.IsDead);
            _rides.RemoveAll(r => !r.Car.Exists());
            foreach (Person p in _people)
            {
                string now = CrewColors.ForCrew(p.Crew);
                if (p.Colour == now) continue;
                p.Colour = now;
                if (p.Dressed)
                {
                    Dressing d = Wardrobe.ForCrew(p.Crew, p.Seed, p.Lead, p.Who);
                    if (d != null && d.Female == p.Female) Wardrobe.Apply(p.Ped, d, p.Masked);
                }
                Dot(p.Ped.AttachedBlip, now);
            }
            foreach (Ride r in _rides)
            {
                string now = CrewColors.ForCrew(r.Crew);
                if (r.Colour == now) continue;
                r.Colour = now;
                Wardrobe.PaintCar(r.Car, now);
                Dot(r.Car.AttachedBlip, now);
            }
        }

        private static void Dot(Blip b, string colour)
        {
            if (b != null && b.Exists()) b.Color = (BlipColor)CrewColors.Get(colour).Blip;
        }

        /// <summary>For the Full Test: a crew's people and cars out right now.</summary>
        public static List<KeyValuePair<Ped, Dressing>> PeopleOf(string crewId)
        {
            var l = new List<KeyValuePair<Ped, Dressing>>();
            foreach (Person p in _people)
                if (p.Crew == crewId && p.Dressed && p.Ped.Exists() && !p.Ped.IsDead) l.Add(new KeyValuePair<Ped, Dressing>(p.Ped, Wardrobe.ForCrew(p.Crew, p.Seed, p.Lead, p.Who)));
            return l;
        }

        public static List<Vehicle> CarsOf(string crewId)
        {
            var l = new List<Vehicle>();
            foreach (Ride r in _rides) if (r.Crew == crewId && r.Car.Exists()) l.Add(r.Car);
            return l;
        }
    }
}

using System.Collections.Generic;
using PawfectPark.Core;
using PawfectPark.Data;
using UnityEngine;

namespace PawfectPark.Dogs
{
    /// <summary>The dogs currently in the park (max 4) and which one is selected.</summary>
    public sealed class YardManager : MonoBehaviour
    {
        /// <summary>Walkable area in world units.</summary>
        public static readonly Rect Bounds = Rect.MinMaxRect(-8.2f, -3.3f, 8.2f, -1.15f);

        readonly List<DogController> dogs = new List<DogController>();
        public DogController Selected { get; private set; }
        public int Count => dogs.Count;
        public IReadOnlyList<DogController> Dogs => dogs;
        public DogSocial Social { get; private set; }
        public BallPlay Ball { get; private set; }
        public MissionRunner Missions { get; private set; }

        void Awake()
        {
            Social = gameObject.AddComponent<DogSocial>();
            Social.Init(this);
            Ball = gameObject.AddComponent<BallPlay>();
            Ball.Init(this);
            Missions = gameObject.AddComponent<MissionRunner>();
            Missions.Init(this);
        }

        public void SpawnFromSave()
        {
            foreach (int idx in Game.Save.yard) Spawn(BreedCatalog.Get(idx), false);
            if (dogs.Count > 0) Select(dogs[0]);
        }

        public bool Contains(int breedIndex) => dogs.Exists(d => d.Breed.Index == breedIndex);

        public DogController Add(int breedIndex, bool runIn)
        {
            if (Contains(breedIndex) || dogs.Count >= GameBalance.MaxYardDogs) return null;
            var dog = Spawn(BreedCatalog.Get(breedIndex), runIn);
            if (!Game.Save.yard.Contains(breedIndex)) Game.Save.yard.Add(breedIndex);
            Game.Dirty = true;
            if (Selected == null) Select(dog);
            GameEvents.RaiseYardChanged();
            return dog;
        }

        public bool Remove(int breedIndex)
        {
            var dog = dogs.Find(d => d.Breed.Index == breedIndex);
            if (dog == null || dogs.Count <= 1) return false;
            Social.Abort(dog);
            if (Ball.Fetcher == dog) Ball.Abort();
            dogs.Remove(dog);
            Game.Save.yard.Remove(breedIndex);
            Game.Dirty = true;
            if (Selected == dog) Select(dogs[0]);
            Destroy(dog.gameObject);
            GameEvents.RaiseYardChanged();
            return true;
        }

        public void Select(DogController dog)
        {
            if (Selected == dog) return;
            if (Selected != null) Selected.SetSelected(false);
            Selected = dog;
            if (dog != null) dog.SetSelected(true);
            GameEvents.RaiseSelectedDogChanged(dog);
        }

        /// <summary>The front-most dog under a world point, or null.</summary>
        public DogController DogAt(Vector2 world)
        {
            DogController best = null;
            float bestY = float.MaxValue;
            foreach (var hit in Physics2D.OverlapPointAll(world))
            {
                var dog = hit.GetComponent<DogController>();
                if (dog != null && dog.transform.position.y < bestY)
                {
                    best = dog;
                    bestY = dog.transform.position.y;
                }
            }
            return best;
        }

        public void ClearAll()
        {
            Social.Abort();
            Ball.Abort();
            foreach (var d in dogs) if (d != null) Destroy(d.gameObject);
            dogs.Clear();
            Selected = null;
        }

        DogController Spawn(BreedDefinition breed, bool runIn)
        {
            var go = new GameObject();
            go.transform.SetParent(transform, false);
            var dog = go.AddComponent<DogController>();
            var pos = FreeSpot();
            dog.Init(breed, pos, runIn);
            dogs.Add(dog);
            return dog;
        }

        Vector2 FreeSpot()
        {
            Vector2 best = Vector2.zero;
            float bestDist = -1f;
            for (int i = 0; i < 12; i++)
            {
                var p = new Vector2(Random.Range(Bounds.xMin + 1f, Bounds.xMax - 1f), Random.Range(Bounds.yMin, Bounds.yMax));
                float d = float.MaxValue;
                foreach (var dog in dogs) d = Mathf.Min(d, Vector2.Distance(p, dog.transform.position));
                if (d > bestDist) { bestDist = d; best = p; }
            }
            return best;
        }
    }
}

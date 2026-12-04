using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Asylum.FolioPlanner
{
    public readonly struct Elements : IEquatable<Elements>
    {
        public int Red { get; }
        public int Green { get; }
        public int Blue { get; }
        public int Total => Red + Green + Blue;
        public bool IsValid => Red >= 0 && Green >= 0 && Blue >= 0 && Red <= 5 && Green <= 5 && Blue <= 5;

        public Elements(int red, int green, int blue)
        {
            Red = red;
            Green = green;
            Blue = blue;
        }

        public static Elements operator +(Elements a, Elements b)
        {
            return new Elements(a.Red + b.Red, a.Green + b.Green, a.Blue + b.Blue);
        }

        public Elements Missing(Elements target)
        {
            return new Elements(
                Math.Max(0, target.Red - Red),
                Math.Max(0, target.Green - Green),
                Math.Max(0, target.Blue - Blue));
        }

        public bool Equals(Elements other) => Red == other.Red && Green == other.Green && Blue == other.Blue;
        public override bool Equals(object? obj) => obj is Elements other && Equals(other);
        public override int GetHashCode() => (Red * 397 ^ Green) * 397 ^ Blue;
        public override string ToString() => $"R {Red} / G {Green} / B {Blue}";
    }

    public sealed class Ingredient
    {
        public string Id { get; }
        public string Name { get; }
        public Elements Elements { get; }
        public IReadOnlyList<string> EquivalentIds { get; }

        public Ingredient(string id, string name, Elements elements, IEnumerable<string>? equivalentIds = null)
        {
            Id = id;
            Name = Regex.Replace(name, "<[^>]*>", "").Trim();
            Elements = elements;
            EquivalentIds = (equivalentIds ?? new[] { id }).Distinct(StringComparer.Ordinal).ToArray();
        }
    }

    public static class IngredientCatalog
    {
        public static bool IsAlchemicPowder(string id)
        {
            return Regex.IsMatch(id, @"^powder_[rgb](?:_[rgb])*$", RegexOptions.CultureInvariant);
        }

        public static Ingredient[] Normalize(IEnumerable<Ingredient> ingredients)
        {
            return ingredients.Where(item => !IsAlchemicPowder(item.Id))
                .OrderBy(item => item.Id, StringComparer.Ordinal)
                .GroupBy(item => new { item.Name, item.Elements })
                .Select(group => new Ingredient(
                    group.First().Id,
                    group.Key.Name,
                    group.Key.Elements,
                    group.SelectMany(item => item.EquivalentIds)))
                .ToArray();
        }
    }

    public sealed class Plan
    {
        public Ingredient[] Ingredients { get; }
        public Elements Target { get; }
        public Elements Sum { get; }
        public int SlotLimit { get; }
        public Elements Missing => Sum.Missing(Target);
        public Elements Excess => Target.Missing(Sum);
        public int Distance => Missing.Total + Excess.Total;
        public bool IsExact => Sum.Equals(Target);
        public string Key { get; }

        public Plan(Ingredient[] ingredients, Elements target, int slotLimit = 3)
        {
            Ingredients = (Ingredient[])ingredients.Clone();
            Target = target;
            SlotLimit = slotLimit;
            var sum = new Elements();
            foreach (var ingredient in ingredients)
            {
                sum += ingredient.Elements;
            }

            Sum = sum;
            Key = string.Join("|", ingredients.Select(item => item.Id).OrderBy(id => id, StringComparer.Ordinal));
        }
    }

    public sealed class SearchResult
    {
        public List<Plan> Plans { get; } = new List<Plan>();
        public int ExactCount { get; internal set; }
        public int CandidateCount { get; internal set; }
    }

    public static class Planner
    {
        public const int MaximumRunesPerIngredient = 3;

        public static bool ExceedsRuneCapacity(Elements target, int slots, IEnumerable<Ingredient> required)
        {
            if (!target.IsValid || slots < 2 || slots > 3)
            {
                throw new ArgumentOutOfRangeException(nameof(slots));
            }

            var selected = required.ToArray();
            var remaining = slots - selected.Length;
            var sum = new Elements();
            foreach (var item in selected)
            {
                sum += item.Elements;
            }

            return remaining < 0
                || target.Total > sum.Total + remaining * MaximumRunesPerIngredient
                || (remaining == 0 && !sum.Equals(target));
        }

        // Bounded by the game's three slots, not an unbounded coin-change search.
        public static SearchResult Search(
            IEnumerable<Ingredient> discovered,
            Elements target,
            int slots,
            int limit = 100,
            IEnumerable<string>? requiredIds = null)
        {
            if (!target.IsValid || slots < 2 || slots > 3 || limit < 1)
            {
                throw new ArgumentOutOfRangeException("Targets must be 0-5, slots 2-3, and limit positive.");
            }

            var items = IngredientCatalog.Normalize(discovered)
                .OrderBy(item => item.Id, StringComparer.Ordinal)
                .ToArray();
            var result = new SearchResult();
            var required = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var id in requiredIds ?? Array.Empty<string>())
            {
                var item = items.FirstOrDefault(candidate => candidate.EquivalentIds.Contains(id));
                if (item == null)
                {
                    return result; // A stale or undiscovered preference must never be silently ignored.
                }

                required.TryGetValue(item.Id, out var count);
                required[item.Id] = count + 1;
            }

            if (required.Values.Sum() > slots)
            {
                return result;
            }

            var selected = new List<Ingredient>();

            void Visit(int start)
            {
                if (selected.Count > 0 && required.All(pair => selected.Count(item => item.Id == pair.Key) >= pair.Value))
                {
                    var ordered = FindValidOrder(selected.ToArray(), new Elements(), 0);
                    if (ordered != null)
                    {
                        var plan = new Plan(ordered, target, slots);
                        result.CandidateCount++;
                        if (plan.IsExact)
                        {
                            result.ExactCount++;
                        }

                        var index = result.Plans.BinarySearch(plan, PlanComparer.Instance);
                        index = index < 0 ? ~index : index;
                        if (index < limit)
                        {
                            result.Plans.Insert(index, plan);
                            if (result.Plans.Count > limit)
                            {
                                result.Plans.RemoveAt(limit);
                            }
                        }
                    }
                }

                if (selected.Count == slots)
                {
                    return;
                }

                for (var index = start; index < items.Length; index++)
                {
                    selected.Add(items[index]);
                    Visit(index); // Repetition is legal; permutations are not duplicate plans.
                    selected.RemoveAt(selected.Count - 1);
                }
            }

            Visit(0);
            if (result.ExactCount > 0)
            {
                result.Plans.RemoveAll(plan => !plan.IsExact);
            }

            return result;
        }

        private static Ingredient[]? FindValidOrder(Ingredient[] items, Elements sum, int position)
        {
            if (position == items.Length)
            {
                return (Ingredient[])items.Clone();
            }

            for (var index = position; index < items.Length; index++)
            {
                var next = sum + items[index].Elements;
                if (!next.IsValid)
                {
                    continue;
                }

                var swap = items[position];
                items[position] = items[index];
                items[index] = swap;
                var result = FindValidOrder(items, next, position + 1);
                items[index] = items[position];
                items[position] = swap;
                if (result != null)
                {
                    return result;
                }
            }

            return null;
        }

        private sealed class PlanComparer : IComparer<Plan>
        {
            public static readonly PlanComparer Instance = new PlanComparer();

            public int Compare(Plan? a, Plan? b)
            {
                if (a == null || b == null)
                {
                    return a == b ? 0 : a == null ? -1 : 1;
                }

                var comparison = a.Distance.CompareTo(b.Distance);
                if (comparison == 0)
                {
                    comparison = a.Excess.Total.CompareTo(b.Excess.Total);
                }

                if (comparison == 0)
                {
                    comparison = a.Ingredients.Length.CompareTo(b.Ingredients.Length);
                }

                return comparison != 0 ? comparison : string.CompareOrdinal(a.Key, b.Key);
            }
        }
    }
}

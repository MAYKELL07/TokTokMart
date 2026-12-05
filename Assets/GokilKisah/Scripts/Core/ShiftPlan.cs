using UnityEngine;

namespace GokilKisah
{
    internal enum ArrivalPattern { Steady, Pairs, EarlyRush, LateRush, Waves }
    internal enum PracticeTask { None, Checkout, Restock, Cleaning }

    internal readonly struct ShiftPlan
    {
        public readonly string title, hint;
        public readonly ArrivalPattern arrivals;
        public readonly int basketCap, openingSpills, shelfOffset;

        ShiftPlan(string title, string hint, ArrivalPattern arrivals, int basketCap, int openingSpills, int shelfOffset)
        {
            this.title = title;
            this.hint = hint;
            this.arrivals = arrivals;
            this.basketCap = basketCap;
            this.openingSpills = openingSpills;
            this.shelfOffset = shelfOffset;
        }

        static readonly ShiftPlan[] Campaign =
        {
            new("Welcome Shift", "Start with a crate, ring up three shoppers, and mop a spill.", ArrivalPattern.Steady, 2, 1, 0),
            new("Lunch Rush", "Express baskets arrive in pairs. Stay near the till.", ArrivalPattern.Pairs, 2, 1, 2),
            new("Stock Up", "Shelves start low. Refill the busiest aisle first.", ArrivalPattern.EarlyRush, 2, 1, 4),
            new("Mop Up", "Wet aisles slow shoppers. Clear the first two puddles before the rush.", ArrivalPattern.LateRush, 3, 2, 1),
            new("Little Troublemakers", "Open up, then watch the door. The first boss is on its way.", ArrivalPattern.Steady, 2, 1, 5),
            new("After-School Swarm", "Short waves of shoppers leave time to recover between surges.", ArrivalPattern.Waves, 3, 2, 2),
            new("Family Baskets", "Larger receipts take longer. Keep the checkout line moving.", ArrivalPattern.Pairs, 4, 1, 3),
            new("Late Delivery", "Start with thin stock. Refill the aisles before the late rush.", ArrivalPattern.LateRush, 3, 1, 6),
            new("Rain Check", "Puddles spread through the far aisles. Mop while the shop is quiet.", ArrivalPattern.LateRush, 4, 3, 4),
            new("Lights Out", "Deal with the breaker while pairs of shoppers keep coming.", ArrivalPattern.Pairs, 3, 1, 3),
            new("Two Till Waves", "Clear each checkout wave before the next one reaches you.", ArrivalPattern.Waves, 2, 1, 1),
            new("Empty Aisles", "Small baskets fly off sparse shelves. Keep a crate handy.", ArrivalPattern.EarlyRush, 2, 2, 5),
            new("Slippery Shortcut", "Front-aisle puddles cut across the route to checkout.", ArrivalPattern.Pairs, 3, 2, 0),
            new("Last-Minute Shoppers", "Use the quiet opening to prepare for a late rush of big baskets.", ArrivalPattern.LateRush, 5, 1, 4),
            new("Salmah's Visit", "Keep an escape route open and watch for Salmah's rush.", ArrivalPattern.Waves, 3, 2, 5),
            new("Weekend Trolleys", "Big baskets empty shelves quickly. Restock between checkout waves.", ArrivalPattern.Waves, 5, 1, 2),
            new("Breakfast Run", "A fast opening with small receipts. Keep taking payments.", ArrivalPattern.EarlyRush, 2, 1, 0),
            new("Back-Aisle Reset", "Split your trips between shelves and spills in the back aisle.", ArrivalPattern.Pairs, 3, 3, 6),
            new("Closing Crowd", "Prepare early, then make room for the busiest checkout wave.", ArrivalPattern.LateRush, 4, 2, 3),
            new("Bo's Countdown", "Keep the route to the entrance clear for Bo's timed can returns.", ArrivalPattern.Steady, 3, 1, 1),
            new("Payday Double", "Pairs bring full baskets. Clear the till while your partner restocks.", ArrivalPattern.Pairs, 6, 1, 2),
            new("Bare Shelves", "Customers empty the closest aisle fast. Refill across the shop.", ArrivalPattern.EarlyRush, 4, 2, 7),
            new("Rainy Reunion", "Opening puddles cover three aisles. Mop first or shoppers will slow down.", ArrivalPattern.Waves, 3, 3, 3),
            new("Midnight Market", "A quiet start turns into a late surge. Prepare checkout before it hits.", ArrivalPattern.LateRush, 6, 1, 5),
            new("Goblins at Closing", "The Goblins return during a shift with tightly spaced customer pairs.", ArrivalPattern.Pairs, 4, 2, 4),
            new("Quick Change", "Rapid express baskets leave little breathing room at the register.", ArrivalPattern.EarlyRush, 2, 1, 6),
            new("Pantry Run", "Long shopping lists thin out the shelves. Refill during gaps in traffic.", ArrivalPattern.Waves, 6, 2, 0),
            new("Mop Relay", "Three puddles start on the floor. Follow the wet aisles as more appear.", ArrivalPattern.Steady, 4, 3, 7),
            new("Double Booking", "Fast early shoppers and heavier late baskets share the floor.", ArrivalPattern.Waves, 5, 2, 1),
            new("Second Blackout", "Restore the circuits while the closing rush builds.", ArrivalPattern.LateRush, 4, 2, 6),
            new("Festival Queue", "Big baskets in quick waves. Focus on the till and let your partner cover aisles.", ArrivalPattern.Waves, 6, 1, 4),
            new("Sold Out Sunday", "Low starting stock and a strong early rush call for back-to-back crate runs.", ArrivalPattern.EarlyRush, 5, 2, 2)
        };

        public static ShiftPlan For(int level)
        {
            if (level <= Campaign.Length) return Campaign[Mathf.Max(1, level) - 1];
            var plan = Campaign[1 + (level - Campaign.Length - 1) % (Campaign.Length - 1)];
            string hint = plan.arrivals switch
            {
                ArrivalPattern.Pairs => "Watch for pairs of shoppers and clear the till between arrivals.",
                ArrivalPattern.EarlyRush => "Be ready for an early rush, then use the lull to finish side jobs.",
                ArrivalPattern.LateRush => "Set up the shop before the late rush.",
                ArrivalPattern.Waves => "Use gaps between customer waves to refill shelves and mop spills.",
                _ => "Balance the register, the shelves, and the wet aisles."
            };
            return new ShiftPlan(plan.title + " Encore", hint, plan.arrivals, plan.basketCap,
                plan.openingSpills, (plan.shelfOffset + level) % 8);
        }

        public float ArrivalMultiplier(int visitors, float progress)
        {
            switch (arrivals)
            {
                case ArrivalPattern.Pairs: return visitors % 2 == 1 ? .57f : 1.48f;
                case ArrivalPattern.EarlyRush: return Mathf.Lerp(.72f, 1.20f, progress);
                case ArrivalPattern.LateRush: return Mathf.Lerp(1.24f, .62f, progress);
                case ArrivalPattern.Waves: return visitors % 4 == 0 ? 1.86f : .67f;
                default: return 1f;
            }
        }
    }
}

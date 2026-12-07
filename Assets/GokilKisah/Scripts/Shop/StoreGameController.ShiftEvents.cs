using UnityEngine;

namespace GokilKisah
{
    public sealed partial class StoreGameController
    {
        enum ShiftEvent { None, ExpressPickup, LateDelivery }
        const int ExpressBonusCents = 150;
        const int DeliveryBonusCents = 75;
        const float DeliveryReach = 69f;
        static readonly Rect ShiftEventArea = new Rect(525, 82, 550, 62);

        ShiftEvent shiftEvent;
        float eventOpensAt, eventClosesAt;
        bool eventStarted, eventClosed, carryingDelivery;
        int deliveryCrates;
        Shopper expressShopper;

        Vector2 DeliveryPoint => ShopLayout.ToGame(shop.customerEntryTarget.position);

        void ResetShiftEvent()
        {
            shiftEvent = ShiftEvent.None;
            eventStarted = eventClosed = carryingDelivery = false;
            deliveryCrates = 0;
            expressShopper = null;
        }

        void ScheduleShiftEvent()
        {
            shiftEvent = CurrentLevel switch
            {
                7 or 16 or 24 or 29 => ShiftEvent.ExpressPickup,
                8 or 12 or 22 or 32 => ShiftEvent.LateDelivery,
                _ => ShiftEvent.None
            };
            eventOpensAt = 11 + CurrentLevel % 4 * 2;
        }

        void TickShiftEvent()
        {
            if (shiftEvent == ShiftEvent.None || eventClosed) return;
            if (!eventStarted)
            {
                if (shiftTime < eventOpensAt) return;
                if (shiftEvent == ShiftEvent.ExpressPickup)
                {
                    foreach (var customer in customers)
                        if ((customer.position - ShopDoor).sqrMagnitude < 65 * 65) return;

                    expressShopper = SpawnCustomer();
                    expressShopper.expressPickup = true;
                    expressShopper.clumsy = false;
                    expressShopper.items.Add((CurrentLevel + 1) % ReleaseShopArt.ProductCount);
                    expressShopper.basket = expressShopper.wanted = 1;
                    customerArrival = Mathf.Max(customerArrival, 2);
                    eventClosesAt = shiftTime + 32;
                    Toast("Express pickup arriving");
                }
                else
                {
                    deliveryCrates = 2;
                    eventClosesAt = shiftTime + 28;
                    Toast("Delivery crates at the entrance");
                }
                eventStarted = true;
                PlaySound("Confirm", .55f);
            }
            else if (shiftTime >= eventClosesAt)
            {
                deliveryCrates = 0;
                eventClosed = true;
                Toast(shiftEvent == ShiftEvent.ExpressPickup ? "Express bonus expired" : "Delivery window closed");
            }
        }

        void CompleteExpressPickup(Shopper shopper)
        {
            if (!eventStarted || eventClosed || shopper != expressShopper || shiftTime >= eventClosesAt) return;
            eventClosed = true;
            salesCents += ExpressBonusCents;
            Toast("Express pickup served  +" + Ringgit(ExpressBonusCents));
        }

        bool DeliveryInReach()
        {
            if (carryingCrate || deliveryCrates <= 0 || shiftTime >= eventClosesAt) return false;
            Vector2 point = DeliveryPoint;
            return (player - point).sqrMagnitude <= DeliveryReach * DeliveryReach && StaticSegmentClear(player, point);
        }

        bool TryCollectDelivery()
        {
            if (!DeliveryInReach()) return false;
            carryingCrate = carryingDelivery = true;
            deliveryCrates--;
            eventClosed = deliveryCrates == 0;
            PlaySound("Pickup");
            Toast("Delivery crate collected");
            return true;
        }

        void DrawShiftEventHud()
        {
            if (!eventStarted || eventClosed) return;
            using (RuntimeUiScope("ShiftEvent", "Timed shop event"))
            {
                Panel(ShiftEventArea, arcadeNavy, true);
                string name = shiftEvent == ShiftEvent.ExpressPickup ? "EXPRESS PICKUP" : "ENTRANCE DELIVERY";
                string detail = shiftEvent == ShiftEvent.ExpressPickup ? "Serve the pickup for +" + Ringgit(ExpressBonusCents) :
                    deliveryCrates + (deliveryCrates == 1 ? " crate" : " crates") + " · +" + Ringgit(DeliveryBonusCents) + " per restock";
                int seconds = Mathf.CeilToInt(Mathf.Max(0, eventClosesAt - shiftTime));
                ArcadeText(new Rect(541, 86, 514, 27), name + "  /  " + seconds + "s", 21, arcadeGold, TextAnchor.MiddleCenter);
                Text(new Rect(541, 113, 514, 24), detail, 17, arcadeCream, FontStyle.Bold, TextAnchor.MiddleCenter);
            }
        }

        void DrawShopTaskMarkers()
        {
            const float nearby = 178 * 178;
            for (int i = 0; RestockingUnlocked && i < sceneShelves.Length; i++)
            {
                Vector2 point = ShelfPoint(i);
                if (shelfStock[i] <= Mathf.Max(1, ShelfCapacity(i) / 4) && (player - point).sqrMagnitude < nearby)
                    DrawShopMarker(point + Vector2.up * 30, "LOW STOCK", arcadeGold);
            }
            if ((checkout - player).sqrMagnitude < 260 * 260 && CustomerAtRegister() is { } customer)
                DrawShopMarker(checkout, customer == expressShopper && !eventClosed ? "PICKUP READY" : "TILL READY", arcadeGold);
            foreach (var spill in spills)
                if ((spill - player).sqrMagnitude < nearby) DrawShopMarker(spill, "SPILL", arcadeCream);
            if (deliveryCrates > 0)
            {
                Vector2 drop = DeliveryPoint;
                var crate = new Rect(drop.x - 17, drop.y - 27, 34, 34);
                if (WorldOverlayVisible(crate)) ArtImage(crate, "StockIcon01");
                DrawShopMarker(drop, "DELIVERY", arcadeGold);
            }
            if (eventStarted && !eventClosed && expressShopper != null && expressShopper.state == ShopperState.Queuing)
                DrawShopMarker(expressShopper.position + Vector2.up * 10, "PICKUP", arcadeGold);
        }

        void DrawShopMarker(Vector2 point, string label, Color color)
        {
            var rect = new Rect(point.x - 62, point.y - 56, 124, 23);
            if (!WorldOverlayVisible(rect)) return;
            Panel(rect, arcadeNavy);
            ArcadeText(rect, label, 13, color, TextAnchor.MiddleCenter);
        }
    }
}

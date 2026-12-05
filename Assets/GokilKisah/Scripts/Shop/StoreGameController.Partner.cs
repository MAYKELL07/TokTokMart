using System;
using UnityEngine;

namespace GokilKisah
{
    public sealed partial class StoreGameController
    {
        enum PartnerTask { Idle, StepAside, Checkout, Mop, CollectCrate, Restock, PickUp }

        const float PartnerSpeed = 151f;
        const float PartnerCheckoutSeconds = 5.5f;
        const float PartnerTaskDistance = 8f;
        PartnerTask partnerTask;
        Vector2 partnerGoal, partnerProgressPoint, unreachablePartnerGoal;
        ShelfInventory partnerShelf;
        Shopper partnerCustomer;
        DroppedStock partnerDroppedItem;
        float partnerWorkTime, partnerStalled, partnerSearchIn, partnerBreak, partnerAvoidFor;

        void ResetPartner()
        {
            ClearPartnerTask();
            partnerBreak = partnerSearchIn = partnerAvoidFor = 0;
        }

        void ClearPartnerTask()
        {
            partnerTask = PartnerTask.Idle;
            partnerShelf = null;
            partnerCustomer = null;
            partnerDroppedItem = null;
            partnerWorkTime = partnerStalled = 0;
            aiStatus = "Looking for side jobs";
        }

        bool PlayerAtRegister => StationInReach(shop.register) || skillType == 1;

        Vector2 PartnerTill => shop.partnerCheckoutSpot ? ShopLayout.ToGame(shop.partnerCheckoutSpot.position) : checkout;

        Vector2 PartnerStandbySpot => checkout + new Vector2(-145, 65);

        bool PartnerCanRestock(ShiftFocus focus)
        {
            return campaignActive && focus != ShiftFocus.Restock && (focus != ShiftFocus.Warmup || stockActions > 0) &&
                shop.stockroom && shop.stockroom.isActiveAndEnabled;
        }

        bool PartnerCanMop(ShiftFocus focus) => campaignActive && focus != ShiftFocus.Cleanup;

        bool CanPartnerServe(Shopper shopper, ShiftFocus focus)
        {
            return campaignActive && shopper != null && focus != ShiftFocus.Rush &&
                (focus != ShiftFocus.Warmup || served > 0) && !PlayerAtRegister;
        }

        void UpdateAI(float dt)
        {
            if (!sceneInitialized || dt <= 0 || InTraining) return;
            var focus = campaignActive ? Targets.focus : ShiftFocus.Warmup;
            var shopper = CustomerAtRegister();
            partnerSearchIn -= dt;
            partnerBreak -= dt;
            partnerAvoidFor -= dt;

            if (!PartnerTaskAvailable(shopper, focus)) ClearPartnerTask();

            if ((partnerTask == PartnerTask.Idle || partnerTask == PartnerTask.StepAside) && partnerSearchIn <= 0)
            {
                partnerSearchIn = .4f;
                if (partnerBreak <= 0) FindPartnerTask(shopper, focus);
                if (partnerTask == PartnerTask.Idle && (helper - PartnerTill).sqrMagnitude < 145 * 145)
                    TryStartPartnerTask(PartnerTask.StepAside, PartnerStandbySpot);
            }
            if (partnerTask == PartnerTask.Idle) return;

            // Navigate to current task goal
            if ((helper - partnerGoal).sqrMagnitude > PartnerTaskDistance * PartnerTaskDistance)
            {
                helper = Navigate(helper, partnerGoal, PartnerSpeed * dt);
                partnerStalled += dt;
                if ((helper - partnerProgressPoint).sqrMagnitude >= PartnerTaskDistance * PartnerTaskDistance)
                {
                    partnerProgressPoint = helper;
                    partnerStalled = 0;
                }
                if (partnerStalled >= 1.5f)
                {
                    unreachablePartnerGoal = partnerGoal;
                    partnerAvoidFor = 8f;
                    ClearPartnerTask();
                }
                return;
            }

            partnerWorkTime += dt;
            switch (partnerTask)
            {
                case PartnerTask.StepAside:
                    ClearPartnerTask();
                    return;
                case PartnerTask.CollectCrate:
                    if (partnerWorkTime < .85f) return;
                    int shelf = Array.IndexOf(sceneShelves, partnerShelf);
                    if (TryStartPartnerTask(PartnerTask.Restock, ShelfPoint(shelf))) PlaySound("Pickup", .45f);
                    else ClearPartnerTask();
                    return;
                case PartnerTask.Checkout:
                    if (partnerWorkTime < PartnerCheckoutSeconds) return;
                    Speak(shopper, "Okay boss, I got this one.");
                    ServeCustomer();
                    partnerBreak = 3f;
                    break;
                case PartnerTask.Mop:
                    if (partnerWorkTime < 3.4f) return;
                    if (ClearMopPatchAt(partnerGoal))
                    {
                        hazardsCleared++;
                        PlaySound("Mop", .55f);
                        Toast("Partner cleaned a spill");
                    }
                    partnerBreak = 2f;
                    break;
                case PartnerTask.Restock:
                    if (partnerWorkTime < 4f) return;
                    int index = Array.IndexOf(sceneShelves, partnerShelf);
                    shelfStock[index] = ShelfCapacity(index);
                    stockActions++;
                    PlaySound("Stock", .55f);
                    Toast("Partner restocked a shelf");
                    partnerBreak = 3f;
                    break;
                case PartnerTask.PickUp:
                    if (partnerWorkTime < .85f) return;
                    PickUpDroppedItem(droppedStock.IndexOf(partnerDroppedItem), byPartner: true);
                    partnerBreak = 1f;
                    break;
            }
            ClearPartnerTask();
        }

        bool PartnerTaskAvailable(Shopper shopper, ShiftFocus focus)
        {
            switch (partnerTask)
            {
                case PartnerTask.Checkout:
                    return shopper == partnerCustomer && CanPartnerServe(shopper, focus) &&
                        CustomerPatience - shopper.timer >= PartnerCheckoutSeconds - partnerWorkTime;
                case PartnerTask.CollectCrate:
                case PartnerTask.Restock:
                    return PartnerCanRestock(focus) && PartnerShelfNeedsStock(Array.IndexOf(sceneShelves, partnerShelf));
                case PartnerTask.Mop:
                    return PartnerCanMop(focus) && !PlayerMopping(partnerGoal) && spills.Contains(partnerGoal);
                case PartnerTask.PickUp:
                    return droppedStock.Contains(partnerDroppedItem);
                default:
                    return true;
            }
        }

        void FindPartnerTask(Shopper shopper, ShiftFocus focus)
        {
            bool checkoutAvailable = CanPartnerServe(shopper, focus);
            if (checkoutAvailable && served < ServeGoal && FindPartnerCheckout(shopper)) return;
            if (FindPartnerDroppedStock()) return;
            if (PartnerCanMop(focus) && hazardsCleared < CleanGoal && FindPartnerSpill()) return;
            if (PartnerCanRestock(focus) && stockActions < StockGoal && FindPartnerShelf()) return;
            if (checkoutAvailable && FindPartnerCheckout(shopper)) return;
            if (PartnerCanMop(focus) && FindPartnerSpill()) return;
            if (PartnerCanRestock(focus)) FindPartnerShelf();
        }

        bool FindPartnerDroppedStock()
        {
            DroppedStock nearestItem = null;
            float nearestDistance = float.PositiveInfinity;
            foreach (var item in droppedStock)
            {
                float distance = (helper - item.position).sqrMagnitude;
                if (distance >= nearestDistance || !PartnerCanReach(item.position)) continue;
                nearestItem = item;
                nearestDistance = distance;
            }
            if (nearestItem == null || !TryStartPartnerTask(PartnerTask.PickUp, nearestItem.position)) return false;
            partnerDroppedItem = nearestItem;
            return true;
        }

        bool FindPartnerCheckout(Shopper shopper)
        {
            if (!TryStartPartnerCheckout(shopper, PartnerTill) && !TryStartPartnerCheckout(shopper, checkout)) return false;
            partnerCustomer = shopper;
            return true;
        }

        bool TryStartPartnerCheckout(Shopper shopper, Vector2 goal)
        {
            float timeNeeded = PartnerCheckoutSeconds + Vector2.Distance(helper, goal) / PartnerSpeed;
            return CustomerPatience - shopper.timer >= timeNeeded && TryStartPartnerTask(PartnerTask.Checkout, goal);
        }

        bool PlayerMopping(Vector2 position)
        {
            return skillType == 2 && (position - mopTargetPosition).sqrMagnitude <= CleanPatchRadius * CleanPatchRadius;
        }

        bool FindPartnerSpill()
        {
            Vector2 bestSpill = Vector2.zero;
            float nearest = float.PositiveInfinity;
            bool found = false;
            foreach (var spill in spills)
            {
                float distance = (helper - spill).sqrMagnitude;
                if (distance >= nearest || PlayerMopping(spill) || !PartnerCanReach(spill)) continue;
                nearest = distance;
                bestSpill = spill;
                found = true;
            }
            return found && TryStartPartnerTask(PartnerTask.Mop, bestSpill);
        }

        bool PartnerShelfNeedsStock(int shelf)
        {
            return shelf >= 0 && (skillType != 0 || shelf != skillTarget) &&
                shelfStock[shelf] < ShelfCapacity(shelf) && shelfStock[shelf] <= Mathf.Max(1, ShelfCapacity(shelf) / 4);
        }

        bool FindPartnerShelf()
        {
            int bestShelf = -1;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < sceneShelves.Length; i++)
            {
                if (!PartnerShelfNeedsStock(i)) continue;
                var point = ShelfPoint(i);
                float distance = (supply - point).sqrMagnitude;
                if (distance >= nearest || !PartnerCanReach(point)) continue;
                bestShelf = i;
                nearest = distance;
            }
            if (bestShelf < 0 || !TryStartPartnerTask(PartnerTask.CollectCrate, supply)) return false;
            partnerShelf = sceneShelves[bestShelf];
            return true;
        }

        bool TryStartPartnerTask(PartnerTask task, Vector2 goal)
        {
            if (!PartnerCanReach(goal)) return false;
            partnerTask = task;
            partnerGoal = goal;
            partnerProgressPoint = helper;
            partnerWorkTime = partnerStalled = 0;
            aiStatus = task switch
            {
                PartnerTask.Checkout => "Helping at checkout",
                PartnerTask.Mop => "Mopping a spill",
                PartnerTask.CollectCrate => "Collecting a stock crate",
                PartnerTask.Restock => "Restocking a shelf",
                PartnerTask.PickUp => "Picking up fallen stock",
                _ => "Making room at checkout"
            };
            return true;
        }

        bool PartnerCanReach(Vector2 goal)
        {
            if (partnerAvoidFor > 0 && (goal - unreachablePartnerGoal).sqrMagnitude <= 10 * 10) return false;
            if (StaticSegmentClear(helper, goal)) return true;
            if (!SceneWalkable(goal)) return false;
            EnsureNavigationGrid();
            int start = ConnectedNavigationNode(helper), end = ConnectedNavigationNode(goal);
            return start >= 0 && end >= 0 && FlowTo(end)[start] >= 0;
        }

        void ShowPartnerCrate()
        {
            var partner = shop.partnerCharacter;
            bool carrying = partnerTask == PartnerTask.Restock;
            if (carrying && !partner.heldStock && shop.playerCharacter.heldStock)
            {
                partner.heldStock = Instantiate(shop.playerCharacter.heldStock, partner.transform, false);
                partner.heldStock.name = "Partner carried crate";
            }
            if (partner.heldStock && partner.heldStock.gameObject.activeSelf != carrying)
                partner.heldStock.gameObject.SetActive(carrying);
        }
    }
}

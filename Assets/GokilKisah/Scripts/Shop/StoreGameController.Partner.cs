using System;
using UnityEngine;

namespace GokilKisah
{
    public sealed partial class StoreGameController
    {
        enum PartnerTask { Idle, StepAside, Checkout, Mop, CollectCrate, Restock, PickUp }
        enum PartnerOrder { Auto, Checkout, Restock, Mop }

        const float PartnerTalkDistance = 58f;
        bool partnerDialogOpen;
        string partnerSpeech;
        float partnerSpeechUntil;
        PartnerOrder partnerOrder;
        float partnerOrderUntil;

        string PartnerName => zack ? "Sam" : "Zack";

        bool CanTalkToPartner => sceneInitialized && campaignActive && !replay && !verificationRunning &&
            (player - helper).sqrMagnitude <= PartnerTalkDistance * PartnerTalkDistance &&
            StaticSegmentClear(player, helper) && !EncounterInteractionInReach();

        bool OrderMatches(PartnerTask task) => partnerOrder switch
        {
            PartnerOrder.Checkout => task == PartnerTask.Checkout,
            PartnerOrder.Restock => task is PartnerTask.CollectCrate or PartnerTask.Restock,
            PartnerOrder.Mop => task == PartnerTask.Mop,
            _ => false
        };

        void OpenPartnerDialog()
        {
            partnerDialogOpen = true;
            bufferedActionUntil = -1;
            playerVelocity = Vector2.zero;
            ReleaseMobileControls();
            Time.timeScale = 0;
            PlaySound("Click", .55f);
        }

        bool PartnerOrderAvailable(PartnerOrder order) => order switch
        {
            PartnerOrder.Checkout => CampaignLesson != PracticeTask.Checkout,
            PartnerOrder.Mop => CleaningUnlocked && CampaignLesson != PracticeTask.Cleaning,
            PartnerOrder.Restock => RestockingUnlocked && CampaignLesson != PracticeTask.Restock,
            _ => true
        };

        void ChoosePartnerOrder(PartnerOrder order)
        {
            if (!partnerDialogOpen || !PartnerOrderAvailable(order)) return;

            partnerDialogOpen = false;
            partnerOrder = order;
            partnerOrderUntil = shiftTime + 18f;
            if (!OrderMatches(partnerTask)) ClearPartnerTask();
            partnerSearchIn = 0;
            PlaySound("Confirm", .55f);
            SpeakAsPartner(order switch
            {
                PartnerOrder.Checkout => "I'll cover the till.",
                PartnerOrder.Mop => "I'll mop up.",
                _ => "I'll restock the shelves."
            });
        }

        void ReadPartnerOrderKeys(UnityEngine.InputSystem.Keyboard keyboard)
        {
            if (keyboard == null) return;
            if (keyboard.digit1Key.wasPressedThisFrame) ChoosePartnerOrder(PartnerOrder.Checkout);
            else if (keyboard.digit2Key.wasPressedThisFrame) ChoosePartnerOrder(PartnerOrder.Mop);
            else if (keyboard.digit3Key.wasPressedThisFrame) ChoosePartnerOrder(PartnerOrder.Restock);
        }

        void SpeakAsPartner(string line)
        {
            partnerSpeech = line;
            partnerSpeechUntil = Time.time + 3.2f;
        }

        void DrawPartnerDialog(Vector2 anchor)
        {
            using (RuntimeUiScope("PartnerDialog", "Talk to your helper"))
            {
                var speech = SpeechLineArea(anchor);
                speech.y = Mathf.Clamp(speech.y, 92, 538);
                Text(new Rect(speech.x, speech.y, speech.width, 28), PartnerName, 20, arcadeGold,
                    FontStyle.Bold, TextAnchor.MiddleCenter, "Name", outlined: true);
                bool canServe = PartnerOrderAvailable(PartnerOrder.Checkout);
                bool canMop = PartnerOrderAvailable(PartnerOrder.Mop);
                bool canStock = PartnerOrderAvailable(PartnerOrder.Restock);
                string line = canServe || canMop || canStock ? "Need a hand?" : "Try the till first. I'll be here if you need me.";
                Text(new Rect(speech.x, speech.y + 28, speech.width, 36), line, 27, arcadeCream,
                    FontStyle.Bold, TextAnchor.MiddleCenter, "Line", outlined: true);

                bool mobile = MobileInterface;
                if (canServe && DialogueChoice(624, mobile ? "Cover the till" : "1  Cover the till", "Till"))
                    ChoosePartnerOrder(PartnerOrder.Checkout);
                if (canMop && DialogueChoice(676, mobile ? "Mop a spill" : "2  Mop a spill", "Mop"))
                    ChoosePartnerOrder(PartnerOrder.Mop);
                if (canStock && DialogueChoice(728, mobile ? "Restock shelves" : "3  Restock shelves", "Restock"))
                    ChoosePartnerOrder(PartnerOrder.Restock);
                if (DialogueChoice(797, mobile ? "Leave" : "Esc  Leave", "Back", secondary: true))
                    partnerDialogOpen = false;
            }
        }

        bool DialogueChoice(float y, string label, string key, bool secondary = false)
        {
            using (NativeUiScope(key, label))
            {
                var area = new Rect(605, y, 390, 48);
                bool hovered = Application.isPlaying && area.Contains(Event.current.mousePosition);
                var color = hovered ? arcadeGold : secondary ? arcadeLinen : arcadeCream;
                Text(area, label, secondary ? 20 : 25, color, FontStyle.Bold, TextAnchor.MiddleCenter,
                    "Choice", outlined: true);
                return InterfaceButton(area);
            }
        }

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
            partnerDialogOpen = false;
            partnerSpeechUntil = 0;
            partnerOrder = PartnerOrder.Auto;
            partnerOrderUntil = 0;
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
            return campaignActive && PartnerOrderAvailable(PartnerOrder.Restock) && (partnerOrder == PartnerOrder.Restock ||
                focus != ShiftFocus.Restock && (focus != ShiftFocus.Warmup || stockActions > 0)) &&
                shop.stockroom && shop.stockroom.isActiveAndEnabled;
        }

        bool PartnerCanMop(ShiftFocus focus) => campaignActive && PartnerOrderAvailable(PartnerOrder.Mop) &&
            (partnerOrder == PartnerOrder.Mop || focus != ShiftFocus.Cleanup);

        bool CanPartnerServe(Shopper shopper, ShiftFocus focus)
        {
            return campaignActive && PartnerOrderAvailable(PartnerOrder.Checkout) && shopper != null && !PlayerAtRegister &&
                (partnerOrder == PartnerOrder.Checkout || focus != ShiftFocus.Rush && (focus != ShiftFocus.Warmup || served > 0));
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
            if (partnerOrder != PartnerOrder.Auto && !OrderMatches(partnerTask) && shiftTime >= partnerOrderUntil)
            {
                SpeakAsPartner("I couldn't get to that one.");
                partnerOrder = PartnerOrder.Auto;
            }

            if ((partnerTask == PartnerTask.Idle || partnerTask == PartnerTask.StepAside) && partnerSearchIn <= 0)
            {
                partnerSearchIn = .4f;
                if (partnerOrder != PartnerOrder.Auto)
                {
                    switch (partnerOrder)
                    {
                        case PartnerOrder.Checkout:
                            if (CanPartnerServe(shopper, focus)) FindPartnerCheckout(shopper);
                            break;
                        case PartnerOrder.Restock:
                            if (PartnerCanRestock(focus)) FindPartnerShelf();
                            break;
                        case PartnerOrder.Mop:
                            if (PartnerCanMop(focus)) FindPartnerSpill();
                            break;
                    }
                }
                else if (partnerBreak <= 0) FindPartnerTask(shopper, focus);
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
                    SpeakAsPartner("That customer's all sorted.");
                    ServeCustomer();
                    partnerBreak = 3f;
                    break;
                case PartnerTask.Mop:
                    if (partnerWorkTime < 3.4f) return;
                    if (ClearMopPatchAt(partnerGoal))
                    {
                        hazardsCleared++;
                        PlaySound("Mop", .55f);
                        SpeakAsPartner("Spill cleaned up.");
                    }
                    partnerBreak = 2f;
                    break;
                case PartnerTask.Restock:
                    if (partnerWorkTime < 4f) return;
                    int index = Array.IndexOf(sceneShelves, partnerShelf);
                    shelfStock[index] = ShelfCapacity(index);
                    stockActions++;
                    PlaySound("Stock", .55f);
                    SpeakAsPartner("Shelf restocked.");
                    partnerBreak = 3f;
                    break;
                case PartnerTask.PickUp:
                    if (partnerWorkTime < .85f) return;
                    PickUpDroppedItem(droppedStock.IndexOf(partnerDroppedItem), byPartner: true);
                    partnerBreak = 1f;
                    break;
            }
            if (OrderMatches(partnerTask)) partnerOrder = PartnerOrder.Auto;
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
                shelfStock[shelf] < ShelfCapacity(shelf) &&
                (partnerOrder == PartnerOrder.Restock || shelfStock[shelf] <= Mathf.Max(1, ShelfCapacity(shelf) / 4));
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
                if (partnerOrder == PartnerOrder.Restock)
                    distance /= ShelfCapacity(i) - shelfStock[i];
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
                if (partner.TryGetComponent<FootDepthSorter>(out var depth))
                    depth.AttachCarriedArtwork(partner.heldStock.GetComponentInChildren<SpriteRenderer>(true));
            }
            if (partner.heldStock && partner.heldStock.gameObject.activeSelf != carrying)
                partner.heldStock.gameObject.SetActive(carrying);
        }
    }
}

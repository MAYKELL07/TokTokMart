using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GokilKisah
{
    public sealed class RestockPanel : MonoBehaviour
    {
        public const string ResourcePath = "UI/TokMartRestockUI";
        public const int PackCount = 3;

        [SerializeField] Image[] slots = new Image[PackCount], trays = new Image[PackCount];
        [SerializeField] Text[] slotHints = new Text[PackCount];
        [SerializeField] Image[] placed = new Image[PackCount], packArtwork = new Image[PackCount];
        [SerializeField] Button cancelButton;
        [SerializeField] Image crateRow;
        [SerializeField] Text counter, instruction;
        CanvasGroup visibility;
        int activePacks;
        readonly Text[] quantities = new Text[PackCount];
        Sprite openSlotArt, filledSlotArt;
        [SerializeField] Color filledSlot = new Color32(34, 106, 98, 255);

        readonly RestockDragItem[] packs = new RestockDragItem[PackCount];
        readonly Color[] emptySlots = new Color[PackCount];
        RestockDragItem dragging, selectedPack;
        Func<int, int, bool> placePack;
        string readyInstruction;

        public static RestockPanel Create(Transform parent, Func<int, int, bool> place, Action cancel)
        {
            var prefab = Resources.Load<GameObject>(ResourcePath);
            if (!prefab) throw new InvalidOperationException("The authored restock UI prefab is missing.");
            var panel = Instantiate(prefab, parent).GetComponent<RestockPanel>();
            panel.Connect(place, cancel);
            panel.Close();
            return panel;
        }

        void Connect(Func<int, int, bool> place, Action cancel)
        {
            placePack = place;
            readyInstruction = "Drag a pack to an empty slot, or tap the pack and then the slot.";
            visibility = gameObject.AddComponent<CanvasGroup>();
            openSlotArt = GameArtLibrary.ShiftArtwork("StockSlot");
            filledSlotArt = GameArtLibrary.ShiftArtwork("StockDone");
            var rowArt = GameArtLibrary.ShiftArtwork("StockReady");
            if (crateRow && rowArt)
            {
                crateRow.sprite = rowArt;
                crateRow.type = Image.Type.Simple;
                crateRow.color = Color.white;
            }
            var trayArt = GameArtLibrary.ShiftArtwork("StockTray");
            var cancelArt = GameArtLibrary.ShiftArtwork("StockCancel");
            if (cancelArt && cancelButton.image)
            {
                cancelButton.image.sprite = cancelArt;
                cancelButton.image.type = Image.Type.Simple;
                cancelButton.image.color = Color.white;
                cancelButton.image.preserveAspect = true;
                var label = cancelButton.GetComponentInChildren<Text>();
                if (label) label.enabled = false;
            }
            cancelButton.onClick.AddListener(() => cancel());
            for (int i = 0; i < PackCount; i++)
            {
                if (openSlotArt)
                {
                    slots[i].sprite = openSlotArt;
                    slots[i].type = Image.Type.Simple;
                    slots[i].color = Color.white;
                }
                if (trayArt) { trays[i].sprite = trayArt; trays[i].type = Image.Type.Simple; }
                emptySlots[i] = slots[i].color;
                var slot = slots[i].gameObject.AddComponent<EventTrigger>();
                int index = i;
                var tap = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
                tap.callback.AddListener(_ => PlaceSelected(index));
                slot.triggers.Add(tap);
                slots[i].raycastTarget = true;
                packs[i] = trays[i].gameObject.AddComponent<RestockDragItem>();
                packs[i].Bind(this, i, trays[i], packArtwork[i]);
                var count = new GameObject("Pack quantity", typeof(RectTransform), typeof(Text));
                count.transform.SetParent(trays[i].transform, false);
                var rect = (RectTransform)count.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(1, .5f);
                rect.pivot = new Vector2(1, .5f);
                rect.anchoredPosition = new Vector2(-10, 0);
                rect.sizeDelta = new Vector2(50, 40);
                var label = quantities[i] = count.GetComponent<Text>();
                label.font = counter.font;
                label.fontSize = 22;
                label.alignment = TextAnchor.MiddleRight;
                label.color = Color.white;
                label.raycastTarget = false;
            }
        }

        public void Open(int shelf, int firstSlot, int vacancies, bool allowDrag, bool keyboard)
        {
            gameObject.SetActive(true);
            dragging = selectedPack = null;
            visibility.alpha = StoreGameController.ReducedMotion ? 1 : 0;
            activePacks = Mathf.Clamp(vacancies, 1, PackCount);
            readyInstruction = keyboard ? "Drag a pack, or press 1, 2 or 3 to place it." :
                "Drag a pack to an empty slot, or tap the pack and then the slot.";
            int productSlot = firstSlot;
            for (int i = 0; i < PackCount; i++)
            {
                if (openSlotArt) slots[i].sprite = openSlotArt;
                slots[i].color = emptySlots[i];
                bool available = i < activePacks;
                slots[i].gameObject.SetActive(available);
                slotHints[i].gameObject.SetActive(available && !openSlotArt);
                placed[i].gameObject.SetActive(false);
                if (!available)
                {
                    packs[i].gameObject.SetActive(false);
                    continue;
                }
                var product = ReleaseShopArt.Product(ReleaseShopArt.ShelfProduct(shelf, productSlot));
                int units = vacancies / activePacks + (i < vacancies % activePacks ? 1 : 0);
                quantities[i].text = units > 1 ? "x" + units : "";
                packs[i].ResetPack(product, allowDrag);
                productSlot += units;
            }
            SetProgress(0);
            instruction.text = readyInstruction;
        }

        public void ShowPlacement(int pack, int slot)
        {
            if (filledSlotArt) slots[slot].sprite = filledSlotArt;
            slots[slot].color = filledSlotArt ? Color.white : filledSlot;
            if (selectedPack == packs[pack]) selectedPack = null;
            slotHints[slot].gameObject.SetActive(false);
            placed[slot].sprite = packs[pack].Artwork;
            placed[slot].gameObject.SetActive(true);
            packs[pack].gameObject.SetActive(false);
            instruction.text = readyInstruction;
        }

        public void SetProgress(int done) => counter.text = done + " / " + activePacks;

        public void Resume() => gameObject.SetActive(true);

        void Update()
        {
            visibility.alpha = StoreGameController.ReducedMotion ? 1 : Mathf.MoveTowards(visibility.alpha, 1, Time.unscaledDeltaTime * 7);
        }

        void PlaceSelected(int slot)
        {
            if (selectedPack && !placePack(selectedPack.Index, slot))
                instruction.text = "Choose an empty shelf slot.";
        }

        public void Close()
        {
            if (dragging) dragging.ResetDrag();
            dragging = null;
            gameObject.SetActive(false);
        }

        internal bool BeginDrag(RestockDragItem item)
        {
            if (dragging) return false;
            dragging = item;
            return true;
        }

        internal void EndDrag(RestockDragItem item, Vector2 screen, Camera eventCamera)
        {
            if (dragging != item) return;
            dragging = null;
            for (int slot = 0; slot < PackCount; slot++)
            {
                if (slots[slot].gameObject.activeInHierarchy &&
                    RectTransformUtility.RectangleContainsScreenPoint(slots[slot].rectTransform, screen, eventCamera) &&
                    placePack(item.Index, slot)) return;
            }
            selectedPack = item;
            item.Highlight();
            for (int i = 0; i < PackCount; i++)
                if (packs[i] != item && packs[i].isActiveAndEnabled) packs[i].ClearHighlight();
            instruction.text = "Select an empty shelf slot, or drag the pack to it.";
        }
    }

    sealed class RestockDragItem : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        RestockPanel owner;
        RectTransform rect;
        Image art;
        Vector2 home, grabOffset;
        int? pointer;
        Image hitArea;
        Color trayColor;
        public Sprite Artwork => art.sprite;
        public int Index { get; private set; }

        internal void Bind(RestockPanel panel, int index, Image tray, Image artwork)
        {
            owner = panel;
            Index = index;
            rect = tray.rectTransform;
            art = artwork;
            hitArea = tray;
            home = rect.anchoredPosition;
            trayColor = tray.color;
        }

        internal void ResetPack(Sprite sprite, bool allowDrag)
        {
            ResetDrag();
            art.sprite = sprite;
            hitArea.raycastTarget = allowDrag;
            gameObject.SetActive(true);
        }

        public void OnPointerDown(PointerEventData eventData) => CapturePointer(eventData);
        public void OnBeginDrag(PointerEventData eventData) => CapturePointer(eventData);

        void CapturePointer(PointerEventData eventData)
        {
            if (pointer.HasValue || !hitArea.raycastTarget ||
                eventData.button != PointerEventData.InputButton.Left ||
                !PointerPosition(eventData, eventData.pressPosition, out var press) || !owner.BeginDrag(this)) return;
            grabOffset = press - rect.anchoredPosition;
            pointer = eventData.pointerId;
            hitArea.color = Color.clear;
            transform.SetAsLastSibling();
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (pointer != eventData.pointerId) return;
            if (PointerPosition(eventData, eventData.position, out var point))
                rect.anchoredPosition = point - grabOffset;
        }

        bool PointerPosition(PointerEventData data, Vector2 screen, out Vector2 point) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)rect.parent, screen, data.pressEventCamera, out point);

        public void OnPointerUp(PointerEventData eventData) => ReleasePointer(eventData);
        public void OnEndDrag(PointerEventData eventData) => ReleasePointer(eventData);

        void ReleasePointer(PointerEventData eventData)
        {
            if (pointer != eventData.pointerId) return;
            ResetDrag();
            owner.EndDrag(this, eventData.position, eventData.pressEventCamera);
        }

        internal void Highlight() => hitArea.color = new Color(1f,.83f,.41f,1);
        internal void ClearHighlight() => hitArea.color = trayColor;

        internal void ResetDrag()
        {
            pointer = null;
            rect.anchoredPosition = home;
            hitArea.color = trayColor;
        }
    }

    public sealed partial class StoreGameController
    {
        RestockPanel restockPanel;
        bool restockViewNeedsReset;
        readonly int[] restockPackBySlot = new int[RestockPanel.PackCount];
        int restockFirstSlot, restockVacancies, usedRestockPacks;
        int RestockPackLimit => Mathf.Min(restockVacancies, RestockPanel.PackCount);

        void PrepareRestock()
        {
            if (restockPanel) restockPanel.Close();
            restockFirstSlot = shelfStock[skillTarget];
            restockVacancies = ShelfCapacity(skillTarget) - restockFirstSlot;
            usedRestockPacks = 0;
            Array.Fill(restockPackBySlot, -1);
            restockViewNeedsReset = true;
        }

        void RefreshRestockPanel()
        {
            bool visible = skillType == 0 && selected && !mainMenu && !settingsOpen && !autoPaused &&
                !levelResults && !shiftBriefOpen && !scoreGuideOpen && !gameOver;
            if (!visible)
            {
                if (restockPanel && restockPanel.gameObject.activeSelf) restockPanel.Close();
                return;
            }
            if (!restockPanel)
            {
                restockPanel = RestockPanel.Create(transform, TryPlaceRestockPack, CancelCurrentTask);
                if (!restockViewNeedsReset) PrepareRestock();
            }
            if (restockViewNeedsReset)
            {
                restockPanel.Open(skillTarget, restockFirstSlot, restockVacancies, !replay, !MobileInterface);
                for (int slot = 0; slot < RestockPanel.PackCount; slot++)
                    if (restockPackBySlot[slot] >= 0) restockPanel.ShowPlacement(restockPackBySlot[slot], slot);
                restockPanel.SetProgress(taskCombo);
                restockViewNeedsReset = false;
            }
            else if (!restockPanel.gameObject.activeSelf) restockPanel.Resume();
        }

        void HandleRestockKeyboard(UnityEngine.InputSystem.Keyboard keyboard)
        {
            if (keyboard == null || skillType != 0) return;
            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) PlacePackInFirstSlot(0);
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) PlacePackInFirstSlot(1);
            else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) PlacePackInFirstSlot(2);
        }

        bool PlacePackInFirstSlot(int pack)
        {
            int slot = 0;
            while (slot < RestockPackLimit && restockPackBySlot[slot] >= 0) slot++;
            return TryPlaceRestockPack(pack, slot);
        }

        // Scripted replays use the same validation as drag-and-drop.
        bool PlaceRestockPack()
        {
            int pack = 0;
            while (pack < RestockPackLimit && (usedRestockPacks & (1 << pack)) != 0) pack++;
            return PlacePackInFirstSlot(pack);
        }

        bool TryPlaceRestockPack(int pack, int slot)
        {
            if (skillType != 0 || !carryingCrate || pack < 0 || pack >= RestockPackLimit ||
                slot < 0 || slot >= RestockPackLimit || restockPackBySlot[slot] >= 0 ||
                (usedRestockPacks & (1 << pack)) != 0) return false;

            usedRestockPacks |= 1 << pack;
            restockPackBySlot[slot] = pack;
            taskCombo++;
            skillScans = taskCombo;
            PlaySound("Stock");
            if (restockPanel && !restockViewNeedsReset)
            {
                restockPanel.ShowPlacement(pack, slot);
                restockPanel.SetProgress(taskCombo);
            }
            if (taskCombo < RestockPackLimit) return true;

            shelfStock[skillTarget] = Mathf.Min(ShelfCapacity(skillTarget), shelfStock[skillTarget] + restockVacancies);
            carryingCrate = false;
            string restockMessage = carryingDelivery ? "Delivery stocked  +" + Ringgit(DeliveryBonusCents) : "Shelf restocked";
            if (carryingDelivery)
            {
                carryingDelivery = false;
                salesCents += DeliveryBonusCents;
            }
            stockActions++;
            SetStep("03 / CHECKOUT", "Add up the customer's receipt at the till.");
            FinishStoreTask(restockMessage);
            if (restockPanel) restockPanel.Close();
            return true;
        }

        void CancelCurrentTask()
        {
            skillType = -1;
            taskCombo = 0;
            playerVelocity = Vector2.zero;
            Toast("Task cancelled");
        }

        void FinishStoreTask(string feedback)
        {
            skillType = -1;
            chaos = Mathf.Max(0, chaos - (campaignActive && Targets.focus == ShiftFocus.Chaos ? 12 : 6));
            Toast(feedback);
            MobileHaptics.Pulse(35);
            EnsureShiftCleanupWork();
        }
    }
}

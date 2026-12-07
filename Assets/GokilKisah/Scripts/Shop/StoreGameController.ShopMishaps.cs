using System.Collections.Generic;
using UnityEngine;

namespace GokilKisah
{
    public sealed partial class StoreGameController
    {
        const float ShopperCollisionDistance = 30;
        static readonly string[] SpillLines =
        {
            "Alamak! Air satu. On the floor, boss.",
            "Aduh. My drink just resigned.",
            "Eh, free swimming pool ah?",
            "Sorry, boss. That cup was haunted."
        };
        static readonly string[] SlipLines =
        {
            "Adoi! Who waxed the floor with sirap?",
            "Oi! My slippers got hydroplaning now.",
            "Licin lah! This aisle got water park?",
            "Wah, I nearly checked out permanently."
        };

        sealed class DroppedStock
        {
            public Vector2 origin, position;
            public SpriteRenderer view;
            public float start;
        }
        struct Splash
        {
            public Vector2 position;
            public float start;
        }

        readonly List<DroppedStock> droppedStock = new List<DroppedStock>();
        readonly List<Splash> splashes = new List<Splash>();
        int droppedStockPickedUp;

        void ResetShopMishaps()
        {
            foreach (var item in droppedStock) if (item.view) Destroy(item.view.gameObject);
            droppedStock.Clear();
            splashes.Clear();
            droppedStockPickedUp = 0;
        }

        static bool BlocksPlayerStep(Vector2 from, Vector2 to, Vector2 obstruction, float distance)
        {
            float after = (to - obstruction).sqrMagnitude;
            return after < distance * distance && after < (from - obstruction).sqrMagnitude;
        }

        bool PlayerStepClear(Vector2 target)
        {
            if (!Walkable(target)) return false;
            foreach (var customer in customers)
            {
                if (!BlocksPlayerStep(player, target, customer.position, ShopperCollisionDistance)) continue;
                if (customer.state == ShopperState.Picking && customer.timer > 1.4f && Time.time > customer.yieldUntil)
                {
                    Speak(customer, "Sekejap. Comparing price per curse.");
                    customer.yieldUntil = Time.time + 2;
                    customer.timer = 4;
                }
                return false;
            }
            return true;
        }

        bool StationInReach(ShopStation station)
        {
            if (!station || !station.isActiveAndEnabled) return false;
            var approach = station.InteractionPosition;
            float radius = (station.interactionRadius > 0 ? station.interactionRadius : shop.stationInteractionRadius) * 100;
            return (player - approach).sqrMagnitude <= radius * radius && StaticSegmentClear(player, approach);
        }

        void Speak(Shopper customer, string line)
        {
            customer.speech = line;
            customer.speechUntil = Time.time + 3.2f;
        }

        void AddSplash(Vector2 position)
        {
            if (splashes.Count == 8) splashes.RemoveAt(0);
            splashes.Add(new Splash { position = position, start = Time.time });
        }

        void TryDropShelfItem(Shopper customer)
        {
            if (customer.droppedItem || droppedStock.Count >= 3) return;
            var position = customer.position + new Vector2(0, 32);
            if (!StaticSegmentClear(customer.position, position)) position = customer.position;
            foreach (var item in droppedStock)
                if ((item.position - position).sqrMagnitude < 65 * 65) return;

            int index = (customer.id + customer.shelf) % ReleaseShopArt.ProductCount;
            var sprite = ReleaseShopArt.Product(index);
            if (!sprite) return;
            var view = new GameObject("Fallen " + ReleaseShopArt.ProductName(index));
            view.transform.SetParent(runtimeObjects, false);
            var renderer = view.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = (int)position.y + 1;
            renderer.transform.localScale = Vector3.one * .3f;
            var itemDrop = new DroppedStock { origin = customer.position, position = position, view = renderer, start = Time.time };
            droppedStock.Add(itemDrop);
            PresentDroppedStock(itemDrop);
            customer.droppedItem = true;
            chaos = Mathf.Min(100, chaos + 4);
            PlaySound("Clatter");
            Speak(customer, "Eh, barang jatuh! It jumped, I swear.");
        }

        int NearestDroppedItem()
        {
            int result = -1;
            float nearest = 55 * 55;
            for (int i = 0; i < droppedStock.Count; i++)
            {
                var position = droppedStock[i].position;
                float distance = (player - position).sqrMagnitude;
                if (distance >= nearest || !StaticSegmentClear(player, position)) continue;
                nearest = distance;
                result = i;
            }
            return result;
        }

        void PickUpDroppedItem(int index, bool byPartner = false)
        {
            var item = droppedStock[index];
            droppedStock.RemoveAt(index);
            if (item.view) Destroy(item.view.gameObject);
            droppedStockPickedUp++;
            chaos = Mathf.Max(0, chaos - 4);
            PlaySound("Pickup");
            if (byPartner) SpeakAsPartner("I picked up the fallen stock.");
            else Toast("Stock picked up");
        }

        void PresentDroppedStock(DroppedStock item)
        {
            float t = Mathf.Clamp01((Time.time - item.start) / .34f);
            var point = Vector2.Lerp(item.origin, item.position, t);
            point.y -= (1 - t) * 48 + Mathf.Sin(t * Mathf.PI) * 16;
            item.view.transform.position = ShopLayout.ToWorld(point);
            item.view.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(6, -24, t));
        }

        void DrawShopperFeedback()
        {
            if (Event.current.type != EventType.Repaint) return;
            foreach (var item in droppedStock)
            {
                var point = item.position;
                if ((player - point).sqrMagnitude < 240 * 240)
                    ArcadeText(new Rect(point.x - 51, point.y + 6, 102, 24), "PICK UP", 15, arcadeCream, TextAnchor.MiddleCenter, true);
            }

            for (int i = 0; i < splashes.Count; i++)
            {
                var splash = splashes[i];
                float t = (Time.time - splash.start) / .55f;
                if (t >= 1) continue;
                for (int j = 0; j < 7; j++)
                {
                    float angle = j * (Mathf.PI * 2 / 7);
                    Vector2 p = splash.position + new Vector2(Mathf.Cos(angle) * 40, Mathf.Sin(angle) * 15) * t;
                    p.y -= Mathf.Sin(Mathf.PI * t) * (15 + j * 2);
                    Panel(new Rect(p.x, p.y, 6 * (1 - t) + 2, 12 * (1 - t) + 2), new Color(.44f, .86f, 1, 1 - t));
                }
            }

        }

        bool TryGetSpeechAnchor(Vector2 position, out Vector2 anchor)
        {
            var screen = shop.worldCamera.WorldToScreenPoint(ShopLayout.ToWorld(position - new Vector2(0, 90)));
            anchor = interfaceCanvasMatrix.inverse.MultiplyPoint3x4(new Vector3(screen.x, Screen.height - screen.y));
            return screen.z > 0 && anchor.x >= 18 && anchor.x <= 1582 && anchor.y >= 30 && anchor.y <= 870;
        }

        static Rect SpeechLineArea(Vector2 anchor)
        {
            const float width = 420;
            return new Rect(Mathf.Clamp(anchor.x - width / 2, 20, 1580 - width),
                Mathf.Clamp(anchor.y - 60, 94, 776), width, 58);
        }

        void DrawShopSpeech()
        {
            if (Event.current.type != EventType.Repaint) return;

            Rect helperArea = default;
            if (partnerSpeechUntil > Time.time && TryGetSpeechAnchor(helper, out var helperAnchor))
            {
                helperArea = SpeechLineArea(helperAnchor);
                using (RuntimeUiScope("HelperSpeech", "Helper speech"))
                    Text(helperArea, partnerSpeech, 21, arcadeCream, FontStyle.Bold, TextAnchor.LowerCenter,
                        "Line", outlined: true);
            }

            Shopper speaker = null;
            Rect shopperArea = default;
            float closest = 310 * 310;
            foreach (var shopper in customers)
            {
                if (shopper.speechUntil <= Time.time) continue;
                float distance = (player - shopper.position).sqrMagnitude;
                if (distance >= closest || !TryGetSpeechAnchor(shopper.position, out var shopperAnchor)) continue;
                var area = SpeechLineArea(shopperAnchor);
                if (area.Overlaps(helperArea))
                    area.y = helperArea.y >= 160 ? helperArea.y - area.height - 8 : helperArea.yMax + 8;
                closest = distance;
                speaker = shopper;
                shopperArea = area;
            }

            if (speaker != null)
                using (RuntimeUiScope("ShopperSpeech", "Shopper speech"))
                    Text(shopperArea, speaker.speech, 21, arcadeCream, FontStyle.Bold, TextAnchor.LowerCenter,
                        "Line", outlined: true);
        }
    }
}

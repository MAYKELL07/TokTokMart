
using System;
using UnityEngine;

namespace GokilKisah
{
    public sealed partial class StoreGameController
    {
        const int MinimapPixels = 144;
        const float MinimapRadius = 66;
        const float MinimapFloorRadius = 56;
        static readonly Color32 MapBorder = new Color32(152, 193, 183, 255);
        static readonly Color32 MapBackground = new Color32(19, 38, 42, 255);
        static readonly Color32 MapFloor = new Color32(64, 93, 90, 255);
        static readonly Color32 MapPlayer = new Color32(255, 210, 95, 255);
        static readonly Color32 MapAlly = new Color32(114, 224, 207, 255);
        static readonly Color32 MapShopper = new Color32(250, 243, 223, 255);
        static readonly Color32 MapEnemy = new Color32(255, 103, 102, 255);
        static readonly Color32 MapSpill = new Color32(100, 160, 243, 255);
        enum MapMarker { Dot, Diamond, Cross }

        Texture2D minimapTexture;
        Color32[] minimapFloor, minimapPixels;
        Vector2 minimapCenter;
        float minimapScale, minimapNextUpdate;
        bool minimapFloorDirty = true;

        void DrawMinimap(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            using (NativeUiScope("Minimap", "Shop minimap"))
            {
                if (!minimapTexture)
                {
                    minimapTexture = new Texture2D(MinimapPixels, MinimapPixels, TextureFormat.RGBA32, false)
                    {
                        name = "Shop minimap",
                        filterMode = FilterMode.Bilinear,
                        wrapMode = TextureWrapMode.Clamp
                    };
                    minimapFloor = new Color32[MinimapPixels * MinimapPixels];
                    minimapPixels = new Color32[minimapFloor.Length];
                    minimapFloorDirty = true;
                }

                if (!Application.isPlaying || minimapFloorDirty || Time.unscaledTime >= minimapNextUpdate)
                    UpdateMinimap();
                EditableTexture(area, minimapTexture);
            }
        }

        void BuildMinimapFloor()
        {
            bool liveGeometry = Application.isPlaying && sceneInitialized && shop && shop.walkableArea;
            ShopLayout layout = liveGeometry ? shop : FindFirstObjectByType<ShopLayout>();
            bool hasLayout = layout && layout.walkableArea;
            Bounds bounds = hasLayout ? layout.MapBounds : new Bounds(Vector3.zero, new Vector3(17, 11, 0));
            minimapCenter = ShopLayout.ToGame(bounds.center);
            float mapRadius = ((Vector2)bounds.extents).magnitude * 100;
            minimapScale = MinimapFloorRadius / Mathf.Max(1, mapRadius);
            Rect main = hasLayout ? BoundsRect(layout.walkableArea.bounds) : new Rect(-8.5f, -4, 17, 8);
            Rect storage = hasLayout && layout.storageArea ? BoundsRect(layout.storageArea.bounds) : new Rect(-8.5f, -5.5f, 5, 1.5f);

            const float center = (MinimapPixels - 1) * .5f;
            for (int y = 0; y < MinimapPixels; y++)
            for (int x = 0; x < MinimapPixels; x++)
            {
                var fromCenter = new Vector2(x - center, y - center);
                float radius = fromCenter.magnitude;
                if (radius > MinimapRadius + 2) continue;
                Color32 color = MapBorder;
                if (radius <= MinimapRadius)
                {
                    var point = minimapCenter + new Vector2(fromCenter.x, -fromCenter.y) / minimapScale;
                    var world = (Vector2)ShopLayout.ToWorld(point);
                    bool onFloor = liveGeometry ? CachedSceneWalkable(point) : main.Contains(world) || storage.Contains(world);
                    color = onFloor ? MapFloor : MapBackground;
                }
                color.a = (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(MinimapRadius + 2 - radius));
                minimapFloor[y * MinimapPixels + x] = color;
            }
            minimapFloorDirty = false;
        }

        void UpdateMinimap()
        {
            if (minimapFloorDirty) BuildMinimapFloor();
            Array.Copy(minimapFloor, minimapPixels, minimapFloor.Length);

            if (Application.isPlaying && sceneInitialized)
            {
                foreach (var spill in spills) MinimapBlip(spill, 2, MapSpill);
                foreach (var shopper in customers) MinimapBlip(shopper.position, 3, MapShopper);

                if (shop.partnerCharacter && shop.partnerCharacter.gameObject.activeInHierarchy)
                    MinimapBlip(helper, 5, MapAlly, MapMarker.Diamond);

                if (ActiveFight)
                {
                    switch (encounter)
                    {
                        case Encounter.Goblins:
                            for (int i = 0; i < GoblinTotal; i++)
                                if (goblinHealth[i] > 0) MinimapBlip(goblinPositions[i], 4, MapEnemy, MapMarker.Cross);
                            if (rayCalled && rayRemaining <= 0) MinimapBlip(rayPosition, 5, MapAlly, MapMarker.Diamond);
                            break;
                        case Encounter.KKung:
                            for (int i = circuitStep; i < shop.idolSpawns.Length; i++)
                                if (shop.idolSpawns[i])
                                    MinimapBlip(ShopLayout.ToGame(shop.idolSpawns[i].position), 4, MapEnemy, MapMarker.Cross);
                            break;
                        case Encounter.Salmah:
                            MinimapBlip(salmah, 4, MapEnemy, MapMarker.Cross);
                            break;
                        case Encounter.Bo:
                            if (shop.boCarTarget)
                                MinimapBlip(ShopLayout.ToGame(shop.boCarTarget.position), 4, MapEnemy, MapMarker.Cross);
                            break;
                    }
                }

                MinimapBlip(player, 5, MapPlayer);
            }
            else
            {
                MinimapBlip(minimapCenter + new Vector2(-20, 95), 5, MapAlly, MapMarker.Diamond);
                MinimapBlip(minimapCenter + new Vector2(170, 35), 3, MapShopper);
                MinimapBlip(minimapCenter + new Vector2(-130, 10), 3, MapShopper);
                if (ActiveFight) MinimapBlip(minimapCenter + new Vector2(105, -135), 4, MapEnemy, MapMarker.Cross);
                MinimapBlip(minimapCenter + new Vector2(-70, 130), 5, MapPlayer);
            }

            minimapTexture.SetPixels32(minimapPixels);
            minimapTexture.Apply(false);
            minimapNextUpdate = Time.unscaledTime + .08f;
        }

        void MinimapBlip(Vector2 position, int radius, Color32 color, MapMarker marker = MapMarker.Dot)
        {
            var delta = position - minimapCenter;
            var offset = Vector2.ClampMagnitude(new Vector2(delta.x, -delta.y) * minimapScale, MinimapRadius - radius - 2);
            int cx = Mathf.RoundToInt(MinimapPixels * .5f + offset.x);
            int cy = Mathf.RoundToInt(MinimapPixels * .5f + offset.y);
            for (int y = -radius; y <= radius; y++)
            for (int x = -radius; x <= radius; x++)
            {
                int ax = Mathf.Abs(x), ay = Mathf.Abs(y);
                bool inside = marker switch
                {
                    MapMarker.Cross => Mathf.Abs(ax - ay) <= 1,
                    MapMarker.Diamond => ax + ay <= radius,
                    _ => x * x + y * y <= radius * radius
                };
                if (inside) minimapPixels[(cy + y) * MinimapPixels + cx + x] = color;
            }
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace GokilKisah
{
    public sealed partial class StoreGameController
    {
        public void BeginResponsiveVerification(string directory){StartCoroutine(ResponsiveVerification(directory));}
        bool FindWallSlideProbe(out Vector2 start)
        {
            var bounds = shop.walkableArea.bounds;
            float left = bounds.min.x * 100 + FootRadius;
            for (float y = -bounds.min.y * 100 - 45; y > -bounds.max.y * 100 + 140; y -= 20)
                for (float x = left + 2; x < left + 80; x += 8)
                {
                    var point = new Vector2(x, y);
                    if (SceneWalkable(point) && !SceneWalkable(point + Vector2.left * 34) &&
                        StaticSegmentClear(point, point + Vector2.up * 120))
                    {
                        start = point;
                        return true;
                    }
                }
            start = playerStart;
            return false;
        }

        bool FindStockroomInteractionProbe(out Vector2 outside, out Vector2 inside)
        {
            float radius = (shop.stockroom.interactionRadius > 0
                ? shop.stockroom.interactionRadius : shop.stationInteractionRadius) * 100;
            for (int i = 0; i < 24; i++)
            {
                float angle = i * Mathf.PI / 12;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                inside = supply + direction * (radius - 2);
                outside = supply + direction * (radius + 2);
                if (!SceneWalkable(outside) || !StaticSegmentClear(outside, inside) || !StaticSegmentClear(inside, supply))
                    continue;
                player = outside;
                if (!InteractionInReach()) return true;
            }
            inside = outside = supply;
            return false;
        }

        IEnumerator ResponsiveVerification(string directory)
        {
            Directory.CreateDirectory(directory);var checks=new List<string>();int failures=0;
            Action<bool,string> check=(ok,name)=>{checks.Add((ok?"PASS ":"FAIL ")+name);if(!ok)failures++;};
            testing=true;verificationRunning=true;settingsOpen=false;autoPaused=false;mainMenu=false;selected=true;
            BeginCampaignLevel(1,false);noticeUntil=0;
            var camera=shop.worldCamera;var rig=shop.testFollowCamera;
            check(shop.originalWorldCamera&&shop.originalWorldCamera!=camera&&!shop.originalWorldCamera.isActiveAndEnabled,"Original camera retained and inactive");
            check(rig&&rig.isActiveAndEnabled&&rig.GetComponent<Camera>()==camera,"Separate test follow camera active");
            check(UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length==1,"Only one active audio listener");
            bool hasRoute = FindPreviewRoute(out Vector2 open);
            check(hasRoute, "Current shop layout provides a clear movement test aisle");
            if (hasRoute) open += Vector2.right * 155;
            player=open;playerVelocity=Vector2.zero;ApplyResponsiveMovement(Vector2.right,tuning.moveSpeed,1f/60);
            check(player.x>open.x&&playerVelocity.x>0,"Movement starts on the first input frame");
            for(int i=0;i<2;i++)ApplyResponsiveMovement(Vector2.right,tuning.moveSpeed,1f/60);
            check(Mathf.Abs(playerVelocity.x-tuning.moveSpeed)<.01f,"Walking reaches full speed within 50 ms");
            var released=player;ApplyResponsiveMovement(Vector2.zero,tuning.moveSpeed,1f/60);
            check(player==released&&playerVelocity==Vector2.zero,"Releasing movement stops without drifting");
            playerVelocity=Vector2.right*tuning.moveSpeed;
            for(int i=0;i<4;i++)ApplyResponsiveMovement(Vector2.left,tuning.moveSpeed,1f/60);
            check(playerVelocity.x<-.95f*tuning.moveSpeed,"Direction reversal responds within four frames");
            player=open;playerVelocity=Vector2.zero;ApplyResponsiveMovement(Vector2.one,tuning.moveSpeed,1);
            check(playerVelocity.magnitude<=tuning.moveSpeed+.01f,"Diagonal input does not increase top speed");
            var distances=new List<float>();
            foreach(int fps in new[]{30,60,144})
            {
                player=open;playerVelocity=Vector2.zero;
                for(int i=0;i<fps;i++)ApplyResponsiveMovement(Vector2.right,tuning.moveSpeed,1f/fps);
                distances.Add(player.x-open.x);
                check(Walkable(player),"Responsive motion remains walkable at "+fps+" Hz");
            }
            check(Mathf.Abs(distances[0]-distances[2])<5,"Movement distance remains consistent across frame rates");
            bool hasWallRoute = FindWallSlideProbe(out Vector2 wallStart);
            player=wallStart;playerVelocity=Vector2.zero;
            for(int i=0;i<30;i++)ApplyResponsiveMovement(new Vector2(-1,-1),tuning.moveSpeed,1f/60);
            check(hasWallRoute && Walkable(player) && player.y < wallStart.y - 40, "Collision slides along walls without penetrating");
            ResetRun(Encounter.Store);selected=true;mainMenu=false;
            bool hasApproach = FindStockroomInteractionProbe(out Vector2 outside, out Vector2 inside);
            player=outside;actionInputFrame=-1;ActionInput();
            check(hasApproach&&!carryingCrate&&bufferedActionUntil>=0,"Slightly early interaction is buffered");
            player=inside;ProcessBufferedAction();
            check(hasApproach&&carryingCrate&&bufferedActionUntil<0,"Buffered interaction fires as the player enters reach");
            actionInputFrame=-1;player=outside;ActionInput();SetSettingsOpen(true);
            check(bufferedActionUntil<0,"Opening settings clears pending interaction");SetSettingsOpen(false);
            ResetRun(Encounter.Store);selected=true;mainMenu=false;
            camera.orthographicSize=gameplayZoom;
            Vector2 center=shop.walkableArea.bounds.center;
            rig.Follow(camera,center,Vector2.zero,shop.CameraBounds,1f/60,true);var start=camera.transform.position;
            for(int i=0;i<30;i++)rig.Follow(camera,center+Vector2.right*.6f,Vector2.zero,shop.CameraBounds,1f/60,false);
            check(camera.transform.position.x>start.x+.5f,"Follow camera responds to small player movements");
            var stationary=camera.transform.position;
            for(int i=0;i<90;i++)rig.Follow(camera,center+Vector2.right*.6f,Vector2.zero,shop.CameraBounds,1f/60,false);
            check(Vector3.Distance(stationary,camera.transform.position)<.01f,"Stationary camera settles without jitter");
            rig.Follow(camera,center,Vector2.zero,shop.CameraBounds,1f/60,true);
            for(int i=0;i<60;i++)rig.Follow(camera,center,Vector2.right*2.6f,shop.CameraBounds,1f/60,false);
            check(camera.transform.position.x>center.x+.3f,"Camera looks ahead along movement");
            for(int i=0;i<90;i++)rig.Follow(camera,center,Vector2.zero,shop.CameraBounds,1f/60,false);
            check(Mathf.Abs(camera.transform.position.x-center.x)<.01f,"Look-ahead recenters after stopping");
            rig.Follow(camera,new Vector2(-100,100),Vector2.zero,shop.CameraBounds,1f/60,true);
            var cb=shop.CameraBounds;float hx=camera.orthographicSize*camera.aspect;
            check(camera.transform.position.x>=cb.min.x+hx-.001f&&camera.transform.position.y<=cb.max.y-camera.orthographicSize+.001f,"Follow camera clamps its whole viewport");
            var shelf=sceneShelves[2];var fade=shelf.GetComponent<SoftOccluder>();
            player=ShopLayout.ToGame(shelf.transform.position+Vector3.up*.45f);shop.playerCharacter.Apply(player,24,0,Vector2.zero,pulse);
            fade.ResetOpacity();var body=shop.playerCharacter.artwork.bounds;var feet=(Vector2)shop.playerCharacter.transform.position;
            check(fade.DesiredOpacity(feet,body)<.3f,"Shelf detects player occlusion");
            var distantBody=body;distantBody.center+=Vector3.right*10;
            check(fade.DesiredOpacity(feet+Vector2.right*10,distantBody)>.99f,"Shelves outside the player silhouette remain solid");
            fade.Tick(feet,body,true,1f/60);check(fade.silhouette.color.a>.22f&&fade.silhouette.color.a<1,"Shelf fades progressively without an instant pop");
            for(int i=0;i<60;i++)fade.Tick(feet,body,true,1f/60);
            check(fade.silhouette.color.a<.24f,"Shelf becomes transparent enough to see the player");
            var far=feet+Vector2.down*3;
            for(int i=0;i<90;i++)fade.Tick(far,body,true,1f/60);
            check(fade.silhouette.color.a>.995f,"Shelf restores full opacity after leaving");
            var south=Array.Find(softOccluders, item => item && item.kind==SoftOccluder.OccluderKind.SouthWall);
            check(south && south.silhouette,"Scene contains an authored south storage wall occluder");
            if (south && south.silhouette)
            {
                var wall = south.silhouette.bounds;
                Vector2 near = wall.center;
                Vector2 farAbove = new Vector2(wall.center.x, wall.max.y + south.wallReach + 1);
                Vector2 farBelow = new Vector2(wall.center.x, wall.min.y - south.wallReach - 1);
                Bounds nearbyBody = new Bounds(near, body.size);
                check(south.DesiredOpacity(near,nearbyBody)<=south.minimumOpacity+.01f,"South storage wall fades around an occluded keeper");
                check(south.DesiredOpacity(farAbove,new Bounds(farAbove,body.size))>.99f,"South storage wall stays opaque when far away");
                check(south.DesiredOpacity(farBelow,new Bounds(farBelow,body.size))>.99f,"South storage wall restores after exiting to the mart");
                for(int i=0;i<60;i++)south.Tick(near,nearbyBody,true,1f/60);
                check(south.silhouette.color.a<=south.minimumOpacity+.02f,"South wall transparency reaches its target smoothly");
                south.ResetOpacity();check(south.silhouette.color.a>.99f,"Opacity reset clears faded state");
                player=ShopLayout.ToGame(near);playerMotion=Vector2.zero;cameraInitialized=false;
                for(int i=0;i<35;i++)yield return null;
                yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(directory,"storage-wall-near.png"));
                player=ShopLayout.ToGame(farAbove);cameraInitialized=false;
                for(int i=0;i<70;i++)yield return null;
                yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(directory,"storage-wall-restored.png"));
            }
            player=ShopLayout.ToGame(shelf.transform.position+Vector3.up*.45f);cameraInitialized=false;
            for(int i=0;i<35;i++)yield return null;
            yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(directory,"shelf-soft-fade.png"));
            player=playerStart;cameraInitialized=false;
            for(int i=0;i<10;i++)yield return null;
            yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(directory,"follow-gameplay.png"));
            File.WriteAllText(Path.Combine(directory,"responsive-verification.txt"),string.Join("\n",checks)+"\n\n"+checks.Count+" checks; "+failures+" failures.\n");
            testing=false;verificationRunning=false;ReturnToMainMenu();
        }
    }
}

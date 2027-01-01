using MelonLoader;
using HarmonyLib;
using MyBhapticsTactsuit;

using Il2CppBNG;
using Il2CppEmeraldAI;
using UnityEngine;
using Il2CppKnife.RealBlood.SimpleController;
using Il2Cpp;
using Il2CppFIMSpace.BonesStimulation;
using System.Reflection;

[assembly: MelonInfo(typeof(CONVRGENCE_bhaptics.CONVRGENCE_bhaptics), "CONVRGENCE_bhaptics", "1.0.6", "Florian Fahrenberger")]
[assembly: MelonGame("Monkey-With-a-Bomb", "CONVRGENCE")]
// Hooks are applied one by one in PatchAllHooks(), so one broken hook cannot take down the others
[assembly: HarmonyDontPatchAll]


namespace CONVRGENCE_bhaptics
{
    public class CONVRGENCE_bhaptics : MelonMod
    {
        public static TactsuitVR tactsuitVr = null!;
        public static bool isRightHanded = true;
        public static PlayerBase? player = null;

        public override void OnInitializeMelon()
        {
            tactsuitVr = new TactsuitVR();
            PatchAllHooks();
            tactsuitVr.PlaybackHaptics("HeartBeat");
        }

        private void PatchAllHooks()
        {
            // If a game update removes or renames something, only that one effect is lost
            foreach (Type hook in typeof(CONVRGENCE_bhaptics).GetNestedTypes(BindingFlags.Public))
            {
                if (!hook.IsClass) continue;
                try { HarmonyInstance.CreateClassProcessor(hook).Patch(); }
                catch (Exception e)
                {
                    LoggerInstance.Warning("Hook " + hook.Name + " failed, this effect is disabled: " + (e.InnerException ?? e).Message);
                }
            }
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            // Old player is gone (main menu, new level). UpdateHPBar turns the heart beat back on if needed.
            if (player == null) tactsuitVr.StopHeartBeat();
        }

        [HarmonyPatch(typeof(PlayerBase), "Start")]
        public class bhaptics_PlayerStart
        {
            [HarmonyPostfix]
            public static void Postfix(PlayerBase __instance)
            {
                player = __instance;
            }
        }

        #region Weapons

        public struct ShotState
        {
            public float time1;
            public float time2;
            public bool chambered;
        }

        [HarmonyPatch(typeof(RaycastWeapon), "Shoot")]
        public class bhaptics_ShootWeapon
        {
            // Shoot() is also called for dry fire and between two shots of an automatic weapon.
            // After the last round (or with a bolt action) the chamber is already empty again in
            // the Postfix, so compare before and after to see if a shot was really fired.
            [HarmonyPrefix]
            public static void Prefix(RaycastWeapon __instance, out ShotState __state)
            {
                __state = new ShotState
                {
                    time1 = __instance.lastShotTime,
                    time2 = __instance.LastShotTime,
                    chambered = __instance.BulletInChamber
                };
            }

            [HarmonyPostfix]
            public static void Postfix(RaycastWeapon __instance, ShotState __state)
            {
                bool fired = (__instance.lastShotTime != __state.time1)
                    || (__instance.LastShotTime != __state.time2)
                    || (__state.chambered && !__instance.BulletInChamber);
                if (!fired) return;
                // not in the player's hand, e.g. in the vise
                if (__instance.thisGrabber == null) return;

                bool isRight = (__instance.thisGrabber.HandSide == ControllerHand.Right);
                bool twoHanded = (__instance.IsSniper || __instance.PistolSecondHand);
                if (__instance.SecondHandGrabbable != null)
                    twoHanded = (twoHanded || __instance.SecondHandGrabbable.BeingHeld);
                tactsuitVr.GunRecoil(isRight, 1f, twoHanded);
            }
        }

        #endregion

        [HarmonyPatch(typeof(PlayerBase), "DamageTake")]
        public class bhaptics_TakeDamage
        {
            [HarmonyPostfix]
            public static void Postfix()
            {
                tactsuitVr.PlaybackHaptics("Impact");
            }
        }


        [HarmonyPatch(typeof(PlayerBase), "Healing")]
        public class bhaptics_Healing
        {
            [HarmonyPostfix]
            public static void Postfix()
            {
                tactsuitVr.PlaybackLimited("Healing", 0.5f);
            }
        }

        [HarmonyPatch(typeof(PlayerBase), "Healing2")]
        public class bhaptics_Healing2
        {
            [HarmonyPostfix]
            public static void Postfix()
            {
                tactsuitVr.PlaybackLimited("Healing", 0.5f);
            }
        }

        [HarmonyPatch(typeof(PlayerBase), "HealBleeding")]
        public class bhaptics_HealBleeding
        {
            [HarmonyPostfix]
            public static void Postfix()
            {
                tactsuitVr.PlaybackLimited("Healing", 0.5f);
            }
        }

        [HarmonyPatch(typeof(Bandage), "StartBandageProcess")]
        public class bhaptics_Bandaging
        {
            [HarmonyPostfix]
            public static void Postfix()
            {
                tactsuitVr.PlaybackLimited("Healing", 0.5f);
            }
        }

        // Every drink (water, juice, ...) ends up in IncreaseThirst().
        // Drink() and Eat() only handle getting drunk and sobering up again.
        [HarmonyPatch(typeof(PlayerBase), "IncreaseThirst")]
        public class bhaptics_Drinking
        {
            [HarmonyPostfix]
            public static void Postfix()
            {
                tactsuitVr.PlaybackLimited("Drinking", 1.0f);
            }
        }

        [HarmonyPatch(typeof(PlayerBase), "Drink")]
        public class bhaptics_DrinkingAlcohol
        {
            [HarmonyPostfix]
            public static void Postfix()
            {
                tactsuitVr.PlaybackLimited("Drinking", 1.0f);
            }
        }

        [HarmonyPatch(typeof(PlayerBase), "IncreaseHunger")]
        public class bhaptics_Eating
        {
            [HarmonyPostfix]
            public static void Postfix()
            {
                tactsuitVr.PlaybackLimited("Eating", 1.0f);
            }
        }

        [HarmonyPatch(typeof(PlayerBase), "Eat")]
        public class bhaptics_EatingSober
        {
            [HarmonyPostfix]
            public static void Postfix()
            {
                tactsuitVr.PlaybackLimited("Eating", 1.0f);
            }
        }

        [HarmonyPatch(typeof(Mouth), "PlaySmokingLoop")]
        public class bhaptics_Smoking
        {
            [HarmonyPostfix]
            public static void Postfix()
            {
                tactsuitVr.PlaybackHaptics("Smoking");
            }
        }

        [HarmonyPatch(typeof(PlayerBase), "AdrenalineShot")]
        public class bhaptics_AdrenalineShot
        {
            [HarmonyPostfix]
            public static void Postfix()
            {
                tactsuitVr.PlaybackLimited("Healing", 0.5f);
            }
        }

        [HarmonyPatch(typeof(PlayerBase), "HemostatShot")]
        public class bhaptics_HemostatShot
        {
            [HarmonyPostfix]
            public static void Postfix()
            {
                tactsuitVr.PlaybackLimited("Healing", 0.5f);
            }
        }

        [HarmonyPatch(typeof(PlayerBase), "RegenazolShot")]
        public class bhaptics_RegenazolShot
        {
            [HarmonyPostfix]
            public static void Postfix()
            {
                tactsuitVr.PlaybackLimited("Healing", 0.5f);
            }
        }

        [HarmonyPatch(typeof(PlayerBase), "AppetolShot")]
        public class bhaptics_AppetolShot
        {
            [HarmonyPostfix]
            public static void Postfix()
            {
                tactsuitVr.PlaybackLimited("Healing", 0.5f);
            }
        }

        [HarmonyPatch(typeof(PlayerBase), "StrangeSound")]
        public class bhaptics_StrangeSound
        {
            [HarmonyPostfix]
            public static void Postfix()
            {
                tactsuitVr.PlaybackHaptics("NeckTingle");
            }
        }


        private static KeyValuePair<float, float> getAngleAndShift(Vector3 playerPosition, Vector3 hit, Quaternion playerRotation)
        {
            // bhaptics pattern starts in the front, then rotates to the left. 0° is front, 90° is left, 270° is right.
            // y is "up", z is "forward" in local coordinates
            Vector3 patternOrigin = new Vector3(0f, 0f, 1f);
            Vector3 hitPosition = hit - playerPosition;
            Quaternion myPlayerRotation = playerRotation;
            Vector3 playerDir = myPlayerRotation.eulerAngles;
            // get rid of the up/down component to analyze xz-rotation
            Vector3 flattenedHit = new Vector3(hitPosition.x, 0f, hitPosition.z);

            // get angle. .Net < 4.0 does not have a "SignedAngle" function...
            float hitAngle = Vector3.Angle(flattenedHit, patternOrigin);
            // check if cross product points up or down, to make signed angle myself
            Vector3 crossProduct = Vector3.Cross(flattenedHit, patternOrigin);
            if (crossProduct.y > 0f) { hitAngle *= -1f; }
            // relative to player direction
            float myRotation = hitAngle - playerDir.y;
            // switch directions (bhaptics angles are in mathematically negative direction)
            myRotation *= -1f;
            // convert signed angle into [0, 360] rotation
            if (myRotation < 0f) { myRotation = 360f + myRotation; }


            // up/down shift is in y-direction
            // in Shadow Legend, the torso Transform has y=0 at the neck,
            // and the torso ends at roughly -0.5 (that's in meters)
            // so cap the shift to [-0.5, 0]...
            float hitShift = hitPosition.y;
            //tactsuitVr.LOG("HitShift: " + hitShift);
            float upperBound = 0.5f;
            float lowerBound = -0.5f;
            if (hitShift > upperBound) { hitShift = 0.5f; }
            else if (hitShift < lowerBound) { hitShift = -0.5f; }
            // ...and then spread/shift it to [-0.5, 0.5]
            else { hitShift = (hitShift - lowerBound) / (upperBound - lowerBound) - 0.5f; }

            //tactsuitVr.LOG("Relative x-z-position: " + relativeHitDir.x.ToString() + " "  + relativeHitDir.z.ToString());
            //tactsuitVr.LOG("HitAngle: " + hitAngle.ToString());
            //tactsuitVr.LOG("HitShift: " + hitShift.ToString());

            // No tuple returns available in .NET < 4.0, so this is the easiest quickfix
            return new KeyValuePair<float, float>(myRotation, hitShift);
        }


        [HarmonyPatch(typeof(PlayerBase), "takeDamage")]
        public class bhaptics_Damage1
        {
            [HarmonyPostfix]
            public static void Postfix(PlayerBase __instance)
            {
                Vector3 hitPosition = __instance.MobileBlood.transform.position;
                Vector3 playerPosition = __instance.Player.transform.position;
                Quaternion playerRotation = __instance.Player.transform.rotation;
                var angleShift = getAngleAndShift(playerPosition, hitPosition, playerRotation);
                tactsuitVr.PlayBackHit("Impact", angleShift.Key, angleShift.Value);
            }
        }


        [HarmonyPatch(typeof(PlayerBase), "takeDamage2")]
        public class bhaptics_Damage2
        {
            [HarmonyPostfix]
            public static void Postfix(PlayerBase __instance)
            {
                Vector3 hitPosition = __instance.MobileBlood.transform.position;
                Vector3 playerPosition = __instance.Player.transform.position;
                Quaternion playerRotation = __instance.Player.transform.rotation;
                var angleShift = getAngleAndShift(playerPosition, hitPosition, playerRotation);
                tactsuitVr.PlayBackHit("Impact", angleShift.Key, angleShift.Value);
            }
        }

        [HarmonyPatch(typeof(BackpackAutoSorting), "SnapLoot")]
        public class bhaptics_SnapLoot
        {
            [HarmonyPostfix]
            public static void Postfix()
            {
                string pattern = "StoreShoulder";
                if (isRightHanded) pattern += "_L";
                else pattern += "_R";
                // called from OnTriggerStay, so it can repeat for as long as an item is in the trigger
                tactsuitVr.PlaybackDebounced(pattern, "SnapLoot", 0.5f);
            }
        }

        #region Holsters

        private static bool IsSameZone(SnapZone? a, SnapZone b)
        {
            return (a != null) && (a.Pointer == b.Pointer);
        }

        private static bool IsInList(Il2CppSystem.Collections.Generic.List<SnapZone>? zones, SnapZone zone)
        {
            if (zones == null) return false;
            for (int i = 0; i < zones.Count; i++)
                if (IsSameZone(zones[i], zone)) return true;
            return false;
        }

        private static bool IsWorkbench(SnapZone zone)
        {
            if (zone.VerstakSlot) return true;
            if (player == null) return false;
            if ((player.RaidLootTransitionNew != null) && IsSameZone(player.RaidLootTransitionNew.ViseSnapZone, zone)) return true;
            return (player.PurchasedGunBackup != null) && IsSameZone(player.PurchasedGunBackup.Vice, zone);
        }

        private static string SideOfBody(SnapZone zone)
        {
            // The general purpose holsters can be on either side, so check where it is relative to the view
            string side = isRightHanded ? "_R" : "_L";
            if ((player == null) || (player.CentralEyeCamera == null)) return side;
            Transform head = player.CentralEyeCamera.transform;
            float offset = Vector3.Dot(zone.transform.position - head.position, head.right);
            if (offset > 0.05f) return "_R";
            if (offset < -0.05f) return "_L";
            return side;
        }

        private static string GetHolsterPattern(SnapZone zone)
        {
            string leftSuffix = isRightHanded ? "_L" : "_R";
            string rightSuffix = isRightHanded ? "_R" : "_L";
            switch (zone.name)
            {
                case "KnifeHolster":
                    return "HolsterHip" + leftSuffix;
                case "FlashlightHolster":
                    return "HolsterChest" + leftSuffix;
                case "BookHolster":
                    return "HolsterChest" + rightSuffix;
                case "ArtContainerHolster":
                    return "HolsterBack";
                case "BackpackHolster":
                    return "ReceiveShoulder" + leftSuffix;
                case "RevolverHolster":
                case "PistolHolster":
                case "KEDRHolster":
                case "StechkinHolster":
                case "TokarevHolster":
                    return "HolsterHip" + rightSuffix;
                case "HeavyWeaponHolster":
                case "SaigaHolster":
                case "SVDHolster":
                case "PPSHolster":
                case "CrossbowHolster":
                case "ObrezHolster":
                case "MosinHolster":
                case "FlamethrowerHolster":
                case "EnergyRifleHolster":
                    return "ReceiveShoulder" + rightSuffix;
            }
            // General purpose hip and shoulder holsters, no matter what they are called
            if ((player != null) && (player.RaidLootTransitionNew != null))
            {
                if (IsInList(player.RaidLootTransitionNew.HipHolsters, zone)) return "HolsterHip" + SideOfBody(zone);
                if (IsInList(player.RaidLootTransitionNew.ShoulderHolsters, zone)) return "ReceiveShoulder" + SideOfBody(zone);
            }
            return "";
        }

        private static void PlayHolster(SnapZone zone, string action)
        {
            if (IsWorkbench(zone)) return;
            string pattern = GetHolsterPattern(zone);
            if (pattern == "") return;
            tactsuitVr.PlaybackDebounced(pattern, action + " " + zone.name, 0.5f);
        }

        // Taking something out of a holster
        [HarmonyPatch(typeof(SnapZone), "GrabEquipped")]
        public class bhaptics_GrabEquipped
        {
            [HarmonyPostfix]
            public static void Postfix(SnapZone __instance)
            {
                if (__instance == null) return;
                PlayHolster(__instance, "GrabEquipped");
            }
        }

        // Putting something into a holster
        [HarmonyPatch(typeof(SnapZone), "GrabGrabbable")]
        public class bhaptics_GrabGrabbable
        {
            [HarmonyPostfix]
            public static void Postfix(SnapZone __instance)
            {
                if (__instance == null) return;
                // A holster can keep trying to grab something it cannot have, e.g. a gun that
                // is already in the vise. Only react if there is really something in it now.
                if (__instance.HeldItem == null) return;
                PlayHolster(__instance, "GrabGrabbable");
            }
        }

        #endregion

        [HarmonyPatch(typeof(BonesStimulator), "Vibrate_ExplosionShake")]
        public class bhaptics_Explosion
        {
            [HarmonyPostfix]
            public static void Postfix(BonesStimulator __instance)
            {
                // called once for every stimulator nearby
                tactsuitVr.PlaybackDebounced("Explosion", "Explosion", 0.3f);
            }
        }

        [HarmonyPatch(typeof(Mouth), "StartWhistle")]
        public class bhaptics_Whistle
        {
            [HarmonyPostfix]
            public static void Postfix(Mouth __instance)
            {
                tactsuitVr.PlaybackHaptics("WhistleShort");
            }
        }
        [HarmonyPatch(typeof(Mouth), "StartLongWhistle")]
        public class bhaptics_Whistle2
        {
            [HarmonyPostfix]
            public static void Postfix(Mouth __instance)
            {
                tactsuitVr.PlaybackHaptics("WhistleLong");
            }
        }


        [HarmonyPatch(typeof(PlayerBase), "UpdateHPBar")]
        public class bhaptics_UpdateHealth
        {
            [HarmonyPostfix]
            public static void Postfix(PlayerBase __instance)
            {
                if ((__instance.HP > 0f) && (__instance.HP <= 25.0f)) tactsuitVr.StartHeartBeat();
                else tactsuitVr.StopHeartBeat();
            }
        }

        // The menu hooks below only fire when the option is changed, so read the saved setting, too
        [HarmonyPatch(typeof(InventorySwapForLeftHanded), "Start")]
        public class bhaptics_InventorySide
        {
            [HarmonyPostfix]
            public static void Postfix(InventorySwapForLeftHanded __instance)
            {
                isRightHanded = (__instance.lefthanded != 1);
            }
        }

        [HarmonyPatch(typeof(InGameMenu), "LeftHanded")]
        public class bhaptics_LeftHandedInGame
        {
            [HarmonyPostfix]
            public static void Postfix()
            {
                isRightHanded = false;
            }
        }

        [HarmonyPatch(typeof(InGameMenu), "RightHanded")]
        public class bhaptics_RightHandedInGame
        {
            [HarmonyPostfix]
            public static void Postfix()
            {
                isRightHanded = true;
            }
        }

        [HarmonyPatch(typeof(MainMenu), "LeftHanded")]
        public class bhaptics_LeftHanded
        {
            [HarmonyPostfix]
            public static void Postfix()
            {
                isRightHanded = false;
            }
        }

        [HarmonyPatch(typeof(MainMenu), "RightHanded")]
        public class bhaptics_RightHanded
        {
            [HarmonyPostfix]
            public static void Postfix()
            {
                isRightHanded = true;
            }
        }

    }
}
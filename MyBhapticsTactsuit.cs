using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Resources;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Bhaptics.SDK2;
using MelonLoader;

namespace MyBhapticsTactsuit
{
    public class TactsuitVR
    {
        public bool suitDisabled = true;
        private static ManualResetEvent HeartBeat_mrse = new ManualResetEvent(false);


        public void HeartBeatFunc()
        {
            while (true)
            {
                HeartBeat_mrse.WaitOne();
                BhapticsSDK2.Play("HeartBeat".ToLower());
                Thread.Sleep(1000);
            }
        }

        public TactsuitVR()
        {
            LOG("Initializing suit");

            var res = BhapticsSDK2.Initialize("6629f373639b746687a23124", "q6w48tuIbvks4N3U8U4V");

            suitDisabled = res != 0;
            LOG("Starting HeartBeat and NeckTingle thread... " + res);
            Thread HeartBeatThread = new Thread(HeartBeatFunc);
            HeartBeatThread.IsBackground = true;
            HeartBeatThread.Start();
        }

        public void LOG(string logStr)
        {
            MelonLogger.Msg(logStr);
        }


        public void PlaybackHaptics(String key, float intensity = 1.0f, float duration = 1.0f)
        {
            BhapticsSDK2.Play(key.ToLower(), intensity, duration, 0f, 0f);
        }

        private class RepeatInfo
        {
            public DateTime last = DateTime.MinValue;
            public int suppressed = 0;
            public bool logged = false;
        }
        private readonly Dictionary<string, RepeatInfo> repeats = new Dictionary<string, RepeatInfo>();

        private RepeatInfo GetRepeatInfo(string id)
        {
            if (!repeats.TryGetValue(id, out var info)) { info = new RepeatInfo(); repeats[id] = info; }
            return info;
        }

        // For things that go on for a while: play again, but not more often than every "interval" seconds
        public void PlaybackLimited(String key, float interval)
        {
            if (IsAllowed(key, interval)) PlaybackHaptics(key);
        }

        // True at most once every "interval" seconds
        public bool IsAllowed(String id, float interval)
        {
            var info = GetRepeatInfo(id);
            DateTime now = DateTime.UtcNow;
            if ((now - info.last).TotalSeconds < interval) return false;
            info.last = now;
            return true;
        }

        // For single events: play once, then stay quiet until "source" has not called for "pause" seconds.
        // If the game gets stuck calling something every frame, this can't keep the vest vibrating.
        public void PlaybackDebounced(String key, String source, float pause)
        {
            var info = GetRepeatInfo(source);
            DateTime now = DateTime.UtcNow;
            bool repeated = (now - info.last).TotalSeconds < pause;
            info.last = now;
            if (!repeated) { info.suppressed = 0; PlaybackHaptics(key); return; }
            info.suppressed++;
            if ((info.suppressed >= 50) && (!info.logged))
            {
                info.logged = true;
                LOG("Suppressed repeating effect " + key + " from: " + source);
            }
        }

        public void PlayBackHit(String key, float xzAngle, float yShift)
        {
            // two parameters can be given to the pattern to move it on the vest:
            // 1. An angle in degrees [0, 360] to turn the pattern to the left
            // 2. A shift [-0.5, 0.5] in y-direction (up and down) to move it up or down
            BhapticsSDK2.Play(key.ToLower(), 1f, 1f, xzAngle, yShift);
        }

        public void GunRecoil(bool isRightHand, float intensity = 1.0f, bool twoHanded = false)
        {
            float duration = 1.0f;
            string postfix = "_L";
            string otherPostfix = "_R";
            if (isRightHand) { postfix = "_R"; otherPostfix = "_L"; }
            string keyArm = "RecoilArms" + postfix;
            string keyVest = "RecoilVest" + postfix;
            string keyHands = "RecoilHands" + postfix;
            string keyArmOther = "RecoilArms" + otherPostfix;
            string keyHandsOther = "RecoilHands" + otherPostfix;
            BhapticsSDK2.Play(keyHands.ToLower(), intensity, duration, 0f, 0f);
            BhapticsSDK2.Play(keyArm.ToLower(), intensity, duration, 0f, 0f);
            BhapticsSDK2.Play(keyVest.ToLower(), intensity, duration, 0f, 0f);

            if (twoHanded)
            {
                BhapticsSDK2.Play(keyHandsOther.ToLower(), intensity, duration, 0f, 0f);
                BhapticsSDK2.Play(keyArmOther.ToLower(), intensity, duration, 0f, 0f);
            }
        }

        public void CastSpell(bool isRightHand, float intensity = 1.0f)
        {
            float duration = 1.0f;
            string postfix = "_L";
            if (isRightHand) { postfix = "_R"; }

            string keyHand = "SpellHand" + postfix;
            string keyArm = "SpellArm" + postfix;
            string keyVest = "SpellVest" + postfix;

            BhapticsSDK2.Play(keyHand.ToLower(), intensity, duration, 0f, 0f);
            BhapticsSDK2.Play(keyArm.ToLower(), intensity, duration, 0f, 0f);
            BhapticsSDK2.Play(keyVest.ToLower(), intensity, duration, 0f, 0f);
        }

        public void ShootBow(bool isRightHand, float intensity = 1.0f)
        {
            float duration = 1.0f;
            string postfix = "_L";
            if (isRightHand) { postfix = "_R"; }

            string keyVest = "ShootBowVest" + postfix;

            BhapticsSDK2.Play(keyVest.ToLower(), intensity, duration, 0f, 0f);
        }


        public void SwordRecoil(bool isRightHand, float intensity = 1.0f)
        {
            float duration = 1.0f;
            string postfix = "_L";
            if (isRightHand) { postfix = "_R"; }
            string keyArm = "SwordArms" + postfix;
            string keyVest = "SwordVest" + postfix;
            string keyHands = "RecoilHands" + postfix;

            BhapticsSDK2.Play(keyHands.ToLower(), intensity, duration, 0f, 0f);
            BhapticsSDK2.Play(keyArm.ToLower(), intensity, duration, 0f, 0f);
            BhapticsSDK2.Play(keyVest.ToLower(), intensity, duration, 0f, 0f);
        }

        public void HeadShot(float hitAngle)
        {
            if (BhapticsSDK2.IsDeviceConnected(PositionType.Head))
            {
                if ((hitAngle < 45f) | (hitAngle > 315f)) { PlaybackHaptics("Headshot_F"); }
                if ((hitAngle > 45f) && (hitAngle < 135f)) { PlaybackHaptics("Headshot_L"); }
                if ((hitAngle > 135f) && (hitAngle < 225f)) { PlaybackHaptics("Headshot_B"); }
                if ((hitAngle > 225f) && (hitAngle < 315f)) { PlaybackHaptics("Headshot_R"); }
            }
            else { PlayBackHit("BulletHit", hitAngle, 0.5f); }
        }

        public void FootStep(bool isRightFoot)
        {
            if (!BhapticsSDK2.IsDeviceConnected(PositionType.FootL)) { return; }
            string postfix = "_L";
            if (isRightFoot) { postfix = "_R"; }
            string key = "FootStep" + postfix;
            PlaybackHaptics(key);
        }

        public void StartHeartBeat()
        {
            HeartBeat_mrse.Set();
        }

        public void StopHeartBeat()
        {
            HeartBeat_mrse.Reset();
        }

        public bool IsPlaying(String effect)
        {
            return BhapticsSDK2.IsPlaying(effect.ToLower());
        }

        public void StopHapticFeedback(String effect)
        {
            BhapticsSDK2.Stop(effect.ToLower());
        }

        public void StopAllHapticFeedback()
        {
            StopThreads();
            BhapticsSDK2.StopAll();
        }

        public void StopThreads()
        {
            StopHeartBeat();
        }


    }
}